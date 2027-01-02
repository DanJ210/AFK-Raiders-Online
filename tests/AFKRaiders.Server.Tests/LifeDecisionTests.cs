using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Persistence;

using System.Text.Json;

namespace AFKRaiders.Server.Tests;

[Trait("Category", "Fast")]
public sealed class LifeDecisionTests
{
    private static readonly DateTimeOffset Start =
        new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(8, 16, "Stay", true)]
    [InlineData(8, 15, "Stay", false)]
    [InlineData(8, 15, "Go", true)]
    [InlineData(8, 16, "Go", true)]
    [InlineData(8, 17, "Go", true)]
    public void HysteresisUsesEightPointBoundary(
        int stay,
        int go,
        string previous,
        bool expected)
    {
        Assert.Equal(
            expected,
            RaidSimulation.GoWinsHysteresis(go, stay, previous));
    }

    [Fact]
    public void FlagOffProjectionAndReplayRemainByteIdentical()
    {
        var implicitOff = Create(101);
        var explicitOff = Create(101, new LifeDecisionOptions(false, false));
        implicitOff.AddAutonomousRaider("a", "raider-one", Start);
        explicitOff.AddAutonomousRaider("a", "raider-one", Start);
        while (implicitOff.NextActivityAt is { } next &&
               next < Start.AddHours(2))
        {
            implicitOff.Advance(next);
            explicitOff.Advance(next);
        }
        Assert.Equal(
            implicitOff.CaptureDurableState(),
            explicitOff.CaptureDurableState());
        Assert.DoesNotContain(
            implicitOff.Project("a", Start.AddHours(2)).Events,
            evt => evt.Kind == "LifeDecision");
        Assert.Equal(
            RaidSimulation.LegacyRulesVersion,
            implicitOff.Project("a", Start.AddHours(2)).RulesVersion);
        Assert.DoesNotContain(
            "LifeEnabled",
            implicitOff.CaptureDurableState());
        Assert.DoesNotContain(
            "\"lifeEnabled\"",
            JsonSerializer.Serialize(
                implicitOff.Project("a", Start.AddHours(2))));
    }

    [Fact]
    public void LifeRejectsFastPacingWithoutRiskReward()
    {
        Assert.Throws<ArgumentException>(() => new RaidSimulation(
            "life-invalid-pacing",
            Start,
            1,
            fastPacing: true,
            riskReward: false,
            lifeOptions: new LifeDecisionOptions(true, false)));
        Assert.Throws<ArgumentException>(() => new RaidSimulation(
            "life-invalid-implicit",
            Start,
            1,
            fastPacing: true,
            lifeOptions: new LifeDecisionOptions(true, false)));
    }

    [Fact]
    public void ReplayFromCheckpointDoesNotRerollLifeDecision()
    {
        var original = Create(
            202,
            new LifeDecisionOptions(true, false));
        original.AddAutonomousRaider("a", "raider-one", Start);
        original.Advance(Start.AddMinutes(6));
        var checkpoint = original.CaptureDurableState();
        var restored = Create(
            202,
            new LifeDecisionOptions(true, false));
        restored.RestoreDurableState(checkpoint);

        var before = original.Project("a", Start.AddMinutes(6));
        var restoredBefore = restored.Project("a", Start.AddMinutes(6));
        Assert.Equal(
            JsonSerializer.Serialize(before.Events),
            JsonSerializer.Serialize(restoredBefore.Events));

        original.Advance(Start.AddMinutes(8));
        restored.Advance(Start.AddMinutes(8));
        Assert.Equal(
            JsonSerializer.Serialize(
                original.Project("a", Start.AddMinutes(8)).Events),
            JsonSerializer.Serialize(
                restored.Project("a", Start.AddMinutes(8)).Events));
    }

    [Fact]
    public void RestoreEnabledCheckpointRehydratesLifeContent()
    {
        var original = Create(
            203,
            new LifeDecisionOptions(true, false));
        original.AddAutonomousRaider("a", "raider-one", Start);
        original.Advance(Start.AddMinutes(6));
        var restored = Create(203, LifeDecisionOptions.Default);

        restored.RestoreDurableState(original.CaptureDurableState());
        restored.Advance(Start.AddMinutes(8));

        Assert.Contains(
            restored.Project("a", Start.AddMinutes(8)).Events,
            evt => evt.ChoiceOrOutcomeToken == "search_here" ||
                evt.ChoiceOrOutcomeToken == "move_adjacent");
    }

    [Fact]
    public void DecisionsUseOnlyConnectedDestinationsAndCommittedMetadata()
    {
        var simulation = Create(
            303,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        simulation.Advance(Start.AddMinutes(18));
        var projection = simulation.Project("a", Start.AddMinutes(18));
        var decisions = projection.Events
            .Where(evt => evt.ChoiceOrOutcomeToken is
                "search_here" or "move_adjacent" or "join_nearby" or
                "begin_extraction")
            .ToArray();
        Assert.NotEmpty(decisions);
        foreach (var decision in decisions)
        {
            Assert.False(string.IsNullOrWhiteSpace(
                decision.ChoiceOrOutcomeToken));
            Assert.NotEmpty(decision.ReasonTokens!);
            if (decision.ChoiceOrOutcomeToken != "move_adjacent")
                continue;
            var origin = projection.Locations.Single(location =>
                location.Name == decision.Location);
            Assert.Contains(decision.Destination, origin.Neighbors);
        }
        Assert.All(
            decisions.Where(decision =>
                decision.ChoiceOrOutcomeToken == "join_nearby"),
            decision => Assert.Equal(projection.Robot.Location, decision.Location));
        Assert.All(
            projection.Events
                .Where(evt =>
                    evt.ChoiceOrOutcomeToken is "begin_extraction" or
                        "stay_after_failed_extraction")
                .GroupBy(evt => evt.At),
            group => Assert.Single(group));
        Assert.All(
            decisions.Where(decision =>
                decision.ChoiceOrOutcomeToken is
                    "search_here" or "move_adjacent" or "join_nearby"),
            decision =>
            {
                var family = LifeDecisionContent.Default.Families.Single(candidate =>
                    candidate.ChoiceOrOutcomeToken ==
                    decision.ChoiceOrOutcomeToken);
                Assert.True(
                    family.Lines.Count(line =>
                        line.ReasonTokens.All(
                            decision.ReasonTokens!.Contains)) > 1,
                    $"'{decision.ChoiceOrOutcomeToken}' reason metadata " +
                    "should leave varied authored lines eligible.");
            });
    }

    [Fact]
    public void CommittedEmergencyExtractionCannotBeOverwrittenByLifeChoice()
    {
        var simulation = Create(
            403,
            new LifeDecisionOptions(true, true));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        var raider = Raider(simulation, "a");
        SetProperty(raider, "Activity", "Ready");
        SetProperty(raider, "EmergencyExtract", true);
        SetProperty(raider, "Destination", "Extraction Platform");
        var route = (Queue<string>)raider.GetType()
            .GetProperty("Route")!
            .GetValue(raider)!;
        route.Enqueue("Extraction Platform");

        InvokeLifeDecisions(simulation, Start.AddSeconds(30));

        Assert.True(route.SequenceEqual(["Extraction Platform"]));
        Assert.DoesNotContain(
            simulation.Project("a", Start.AddSeconds(30)).Events,
            evt => evt.Kind == "LifeDecision");
    }

    [Fact]
    public void NukeGuardPrecedesBelow10Attempt()
    {
        var simulation = Create(
            405,
            new LifeDecisionOptions(true, true));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        var raider = Raider(simulation, "a");
        SetProperty(raider, "Activity", "Ready");
        SetProperty(raider, "EmergencyExtract", false);
        SetProperty(raider, "Health", 1);
        var at = simulation.DeadlineAt.AddSeconds(-1);

        InvokeLifeDecisions(simulation, at);

        var events = simulation.Project("a", at).Events;
        Assert.Contains(
            events,
            evt => evt.Kind == "LifeDecision" &&
                evt.ChoiceOrOutcomeToken == "begin_extraction" &&
                evt.Reason == "nuke_guard");
        Assert.DoesNotContain(
            events,
            evt => evt.Kind == "ExtractionAttemptFailed" &&
                evt.Reason == "below_10_guard");
    }

    [Fact]
    public void Below10BypassUsesOrdinaryNonurgentExtractionChance()
    {
        var at = Start.AddSeconds(600);
        var chances = new List<double>();
        foreach (var below10 in new[] { false, true })
        {
            var simulation = Create(
                below10 ? 407 : 406,
                new LifeDecisionOptions(true, below10));
            simulation.AddAutonomousRaider("a", "raider-one", Start);
            var raider = Raider(simulation, "a");
            SetProperty(raider, "Activity", "Ready");
            SetProperty(raider, "Location", "Service Depot");
            SetProperty(raider, "Greed", 20);
            SetProperty(raider, "Health", 3);
            SetProperty(raider, "AdmittedAt", Start);
            SetProperty(raider, "AreaVisit", 1);
            ((System.Collections.IList)raider.GetType()
                    .GetProperty("Backpack")!
                    .GetValue(raider)!)
                .Add(new ItemView(
                    "bag-item",
                    "catalog-item",
                    "Bag Item",
                    20,
                    "Committed."));

            chances.Add(
                (double)typeof(RaidSimulation).GetMethod(
                    "CurrentExtractChance",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(simulation, [raider, at])!);
        }

        Assert.Equal(chances[0], chances[1], 10);
        Assert.Equal(0.49, chances[1], 10);
    }

    [Fact]
    public void LifeLineRecencySurvivesVoiceStateAdmissionHandoff()
    {
        var first = Create(
            408,
            new LifeDecisionOptions(true, false));
        first.AddAutonomousRaider("a", "raider-one", Start);
        var firstRaider = Raider(first, "a");
        var lineUses = (Dictionary<string, DateTimeOffset>)firstRaider
            .GetType()
            .GetProperty("LifeLineUses")!
            .GetValue(firstRaider)!;
        lineUses["move-route-01"] = Start;

        var serialized = JsonSerializer.Serialize(first.VoiceState("a"));
        var restored = JsonSerializer.Deserialize<RaiderVoiceState>(
            serialized);
        var next = new RaidSimulation(
            "life-409",
            Start.AddMinutes(10),
            409,
            fastPacing: false,
            riskReward: true,
            danger: "Low",
            lifeOptions: new LifeDecisionOptions(true, false));
        next.AddAutonomousRaider(
            "a",
            "raider-one",
            Start.AddMinutes(10),
            voiceState: restored);
        var nextRaider = Raider(next, "a");
        var restoredUses =
            (Dictionary<string, DateTimeOffset>)nextRaider
                .GetType()
                .GetProperty("LifeLineUses")!
                .GetValue(nextRaider)!;

        Assert.Equal(Start, restoredUses["move-route-01"]);
    }

    [Fact]
    public void ExtractionAttemptRollOccursAtMostOncePerDeadline()
    {
        foreach (var seed in new[] { 101, 202, 303, 404 })
        {
            var simulation = Create(
                seed,
                new LifeDecisionOptions(true, false));
            simulation.AddAutonomousRaider("a", "raider-one", Start);
            simulation.Advance(Start.AddMinutes(22));
            var attempts = simulation.Project("a", Start.AddMinutes(22)).Events
                .Where(evt =>
                    evt.Kind == "ExtractionAttemptFailed" ||
                    evt.ChoiceOrOutcomeToken == "begin_extraction")
                .GroupBy(evt => evt.At);
            Assert.All(
                attempts,
                group => Assert.Single(group));
        }
    }

    [Fact]
    public void FailedPlatformAttemptAdvancesTheNextReadyDeadline()
    {
        foreach (var seed in Enumerable.Range(1, 64))
        {
            var simulation = Create(
                seed,
                new LifeDecisionOptions(true, false));
            simulation.AddAutonomousRaider("a", "raider-one", Start);
            var raider = Raider(simulation, "a");
            var at = Start.AddMinutes(19).AddSeconds(30);
            SetProperty(raider, "Activity", "WaitingForExitDecision");
            SetProperty(raider, "Location", "Extraction Platform");
            SetProperty(raider, "ActivityEndsAt", at);
            SetProperty(raider, "AdmittedAt", Start);
            SetProperty(raider, "Greed", 100);
            typeof(RaidSimulation).GetField(
                "nextDecisionAt",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
                .SetValue(simulation, at.AddSeconds(30));
            InvokeLifeDecisions(simulation, at);
            if (simulation.Project("a", at).Events.Any(evt =>
                    evt.Kind == "ExtractionAttemptFailed" &&
                    evt.At == at))
            {
                var activityEndsAt = (DateTimeOffset?)raider.GetType()
                    .GetProperty("ActivityEndsAt")!
                    .GetValue(raider);
                Assert.Equal(at.AddSeconds(30), activityEndsAt);
                return;
            }
        }
        throw new InvalidOperationException(
            "No deterministic seed produced a failed platform attempt.");
    }

    [Fact]
    public void Below10AbandonClearsStaleTravelRoute()
    {
        var simulation = Create(
            204,
            new LifeDecisionOptions(true, true));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        var raider = Raider(simulation, "a");
        SetProperty(raider, "Activity", "Traveling");
        var route = (Queue<string>)raider.GetType()
            .GetProperty("Route")!
            .GetValue(raider)!;
        route.Clear();
        route.Enqueue("Service Depot");
        route.Enqueue("Extraction Platform");

        typeof(RaidSimulation).GetMethod(
            "AbandonTaskForBelow10Attempt",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)!
            .Invoke(simulation, [raider, Start.AddMinutes(2)]);

        Assert.Empty(route);
        Assert.Equal(
            "Ready",
            raider.GetType().GetProperty("Activity")!.GetValue(raider));
    }

    [Fact]
    public void ResidenceTimeUsesAdmissionRatherThanLatestActivityBeat()
    {
        var simulation = Create(
            406,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        var raider = Raider(simulation, "a");
        SetProperty(raider, "AdmittedAt", Start);
        SetProperty(raider, "ActivityStartedAt", Start.AddMinutes(19));
        var method = typeof(RaidSimulation).GetMethod(
            "TimeInZoneNorm",
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Static)!;

        var score = (double)method.Invoke(
            null, [raider, Start.AddMinutes(20)])!;

        Assert.Equal(1, score);
    }

    [Fact]
    public void CurrentActionExcludesGroupsTheOwnerDoesNotBelongTo()
    {
        var simulation = Create(
            407,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        simulation.AddAutonomousRaider("b", "raider-two", Start);
        var projection = simulation.Project("a", Start);
        var owner = projection.Players.Single(player => player.PlayerId == "a") with
        {
            Location = "Service Depot",
            Activity = "Ready"
        };
        var other = projection.Players.Single(player => player.PlayerId == "b") with
        {
            Location = "Extraction Platform",
            Activity = "WaitingForVehicle"
        };
        var extractionElsewhere = projection with
        {
            Players = [owner, other],
            ActiveExtractionParticipantIds = ["b"]
        };
        Assert.Equal(
            "1 Raider present",
            ProjectCurrentAction(extractionElsewhere, "a").Participants);

        var departedFighter = other with
        {
            Location = "Service Depot",
            Activity = "Extracted"
        };
        var fighting = owner with { Activity = "FightingRobot" };
        var departedRobotGroup = extractionElsewhere with
        {
            Players = [fighting, departedFighter],
            Robot = extractionElsewhere.Robot with
            {
                Location = "Service Depot",
                Status = "Active",
                ParticipantIds = ["a", "b"]
            },
            ActiveExtractionParticipantIds = null
        };
        Assert.Equal(
            "1 Raider present",
            ProjectCurrentAction(departedRobotGroup, "a").Participants);

        var wrongLocationFighter = departedFighter with
        {
            Location = "Market",
            Activity = "FightingRobot"
        };
        var wrongLocationGroup = departedRobotGroup with
        {
            Players = [fighting, wrongLocationFighter]
        };
        Assert.Equal(
            "1 Raider present",
            ProjectCurrentAction(wrongLocationGroup, "a").Participants);
    }

    [Fact]
    public void NukeGuardForcesExtractionBeforeUnsafeMovement()
    {
        var simulation = Create(
            404,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        simulation.Advance(simulation.DeadlineAt);
        var events = simulation.Project("a", simulation.DeadlineAt).Events;
        var last = events.Last(evt =>
            evt.Kind is "LifeDecision" or "DeadlineExpired");
        Assert.True(
            last.Kind == "DeadlineExpired" ||
            last.ChoiceOrOutcomeToken == "begin_extraction");
        Assert.DoesNotContain(
            events.Where(evt =>
                evt.At > simulation.DeadlineAt.AddMinutes(-3)),
            evt => evt.Kind == "LifeDecision" &&
                   evt.ChoiceOrOutcomeToken is "move_adjacent" or
                       "search_here" or "join_nearby");
    }

    [Fact]
    public void SearchUsesThreeBeatsAndEmitsOneCommittedResultLine()
    {
        var simulation = Create(
            403,
            new LifeDecisionOptions(true, false),
            danger: "Medium");
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        simulation.AddAutonomousRaider("b", "raider-two", Start);
        simulation.Advance(Start.AddMinutes(20));
        var projection = simulation.Project("a", Start.AddMinutes(20));
        var marketSearch = projection.Events
            .Where(evt =>
                evt.ChoiceOrOutcomeToken == "search_here" &&
                evt.Location == "Market")
            .ToArray();
        Assert.True(
            marketSearch.Length == 4,
            "Three detail-only search-beat observations plus one result are expected.");
        Assert.Equal(
            3,
            marketSearch.Count(evt => evt.Kind == "Search"));
        Assert.All(
            marketSearch.Where(evt => evt.Kind == "Search"),
            evt => Assert.Equal("Details", evt.Channel));
        var result = Assert.Single(
            marketSearch,
            evt => evt.Kind == "SearchCompleted");
        Assert.Contains("Market", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(
            projection.Events,
            evt => evt.Kind == "AreaActivityStarted" &&
                evt.Location == "Market");
        Assert.All(
            projection.Events.Where(evt =>
                evt.Kind == "ItemAllocated" &&
                evt.Location == "Market"),
            evt => Assert.Equal("Details", evt.Channel));
        Assert.True(
            projection.Events
                .Where(evt =>
                    evt.Location == "Market" &&
                    evt.At >= marketSearch[0].At &&
                    evt.At <= result.At &&
                    evt.ChoiceOrOutcomeToken == "move_adjacent")
                .Count() == 0,
            "Movement must not occur while the Market search is active.");
    }

    [Fact]
    public void MovementPrefersUnsearchedLootAndNeverPingPongsAtExhaustion()
    {
        var simulation = Create(
            409,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        var raider = Raider(simulation, "a");
        SetProperty(raider, "Activity", "Ready");
        SetProperty(raider, "Location", "Market");
        var adjacent = typeof(RaidSimulation).GetMethod(
            "AdjacentDestinations",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)!
            .Invoke(simulation, [raider])!;
        var destinations = ((IReadOnlyList<string>)adjacent).ToArray();
        Assert.Contains("Salvage Yard", destinations);
        Assert.Contains("Service Depot", destinations);
        var scoreMethod = typeof(RaidSimulation).GetMethod(
            "MoveAdjacentScore",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)!;
        Assert.True(
            (int)scoreMethod.Invoke(
                simulation, [raider, "Salvage Yard", Start])! >
            (int)scoreMethod.Invoke(
                simulation, [raider, "Extraction Platform", Start])!,
            "Direct unsearched loot must score above an extraction-platform move.");

        var opportunities = (System.Collections.IList)typeof(RaidSimulation)
            .GetField(
                "opportunities",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
            .GetValue(simulation)!;
        var visited = (HashSet<string>)raider.GetType()
            .GetProperty("Visited")!
            .GetValue(raider)!;
        foreach (var opportunity in opportunities.Cast<object>())
            visited.Add(
                (string)opportunity.GetType().GetProperty("Id")!
                    .GetValue(opportunity)!);
        SetProperty(raider, "Location", "Extraction Platform");
        Assert.Equal(
            0,
            (double)typeof(RaidSimulation).GetMethod(
                "MovementLootNorm",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
                .Invoke(simulation, [raider, "Market"])!);
        SetProperty(raider, "Location", "Extraction Platform");
        var atPlatform = ((IReadOnlyList<string>)typeof(RaidSimulation)
            .GetMethod(
                "AdjacentDestinations",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
            .Invoke(simulation, [raider])!)
            .ToArray();
        Assert.Empty(atPlatform);
        SetProperty(raider, "Location", "Market");
        Assert.Empty(
            ((IReadOnlyList<string>)typeof(RaidSimulation)
                .GetMethod(
                    "AdjacentDestinations",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic)!
                .Invoke(simulation, [raider])!)
            .ToArray());
    }

    [Fact]
    public void RecentSearchPenaltyUsesFifteenMinuteBoundary()
    {
        var simulation = Create(
            410,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        var raider = Raider(simulation, "a");
        var recent = (Dictionary<string, DateTimeOffset>)raider.GetType()
            .GetProperty("LastSearchedAt")!
            .GetValue(raider)!;
        recent["Market"] = Start;
        var method = typeof(RaidSimulation).GetMethod(
            "RecentSearchPenaltyNorm",
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Static)!;

        var before = (double)method.Invoke(
            null, [raider, "Market", Start.AddSeconds(899)])!;
        var boundary = (double)method.Invoke(
            null, [raider, "Market", Start.AddSeconds(900)])!;
        var after = (double)method.Invoke(
            null, [raider, "Market", Start.AddSeconds(901)])!;

        Assert.True(before > 0);
        Assert.Equal(0, boundary);
        Assert.Equal(0, after);
    }

    [Fact]
    public void DurableLedgerUsesTheEffectiveWorldRulesVersion()
    {
        var at = Start;
        var legacy = SqlGameStateStore.ResolveLedgerRulesVersion(
            [new DomainLedgerEntry(
                "off", "a", "account:a", "off", "WorldItem", at)]);
        var enabled = SqlGameStateStore.ResolveLedgerRulesVersion(
            [new DomainLedgerEntry(
                "on", "a", "account:a", "on", "WorldItem", at,
                RulesVersion: RaidSimulation.LifeRulesVersion)]);

        Assert.Equal(RaidSimulation.LegacyRulesVersion, legacy);
        Assert.Equal(RaidSimulation.LifeRulesVersion, enabled);
        var pendingLegacy = SqlGameStateStore.ResolveLedgerRulesVersionForRaider(
            "a",
            [
                new DomainLedgerEntry(
                    "legacy-world",
                    "a",
                    "account:a",
                    "legacy-world",
                    "RaidSettlementStarted",
                    at,
                    RulesVersion: RaidSimulation.LegacyRulesVersion)
            ],
            RaidSimulation.LifeRulesVersion);
        var pendingLife = SqlGameStateStore.ResolveLedgerRulesVersionForRaider(
            "a",
            [
                new DomainLedgerEntry(
                    "life-world",
                    "a",
                    "account:a",
                    "life-world",
                    "RaidSettlementStarted",
                    at,
                    RulesVersion: RaidSimulation.LifeRulesVersion)
            ],
            RaidSimulation.LegacyRulesVersion);
        Assert.Equal(RaidSimulation.LegacyRulesVersion, pendingLegacy);
        Assert.Equal(RaidSimulation.LifeRulesVersion, pendingLife);
        var mixed = SqlGameStateStore.ResolveLedgerRulesVersionForRaider(
            "a",
            [
                new DomainLedgerEntry(
                    "legacy-first",
                    "a",
                    "account:a",
                    "legacy-first",
                    "Settlement",
                    at,
                    RulesVersion: RaidSimulation.LegacyRulesVersion),
                new DomainLedgerEntry(
                    "life-latest",
                    "a",
                    "account:a",
                    "life-latest",
                    "FoundWeapon",
                    at.AddSeconds(1),
                    RulesVersion: RaidSimulation.LifeRulesVersion)
            ],
            RaidSimulation.LegacyRulesVersion);
        Assert.Equal(RaidSimulation.LifeRulesVersion, mixed);
    }

    [Fact]
    public void SearchNearbyReasonRequiresAnotherActualRaider()
    {
        var simulation = Create(
            411,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        var owner = Raider(simulation, "a");
        SetProperty(owner, "Activity", "Ready");
        SetProperty(owner, "Location", "Market");
        var method = typeof(RaidSimulation).GetMethod(
            "LifeReasons",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)!;
        var candidate = typeof(RaidSimulation).GetMethod(
            "ChooseReadyAction",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)!
            .Invoke(simulation, [owner, Start])!;
        var solo = (IReadOnlyList<string>)method.Invoke(
            simulation, [owner, Start, candidate])!;
        Assert.DoesNotContain("nearby", solo);

        simulation.AddAutonomousRaider("b", "raider-two", Start);
        var other = Raider(simulation, "b");
        SetProperty(other, "Activity", "Ready");
        SetProperty(other, "Location", "Market");
        var opportunities = (System.Collections.IList)typeof(RaidSimulation)
            .GetField(
                "opportunities",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
            .GetValue(simulation)!;
        var market = opportunities.Cast<object>().Single(opportunity =>
            (string)opportunity.GetType().GetProperty("Location")!
                .GetValue(opportunity)! == "Market");
        market.GetType().GetMethod("Admit")!.Invoke(
            market,
            [other.GetType().GetProperty("PlayerId")!.GetValue(other)!, Start, null]);
        var shared = (IReadOnlyList<string>)method.Invoke(
            simulation, [owner, Start, candidate])!;
        Assert.Contains("nearby", shared);

        var robot = (object)typeof(RaidSimulation)
            .GetField(
                "robot",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
            .GetValue(simulation)!;
        SetProperty(owner, "Location", "Service Depot");
        SetProperty(robot, "Status", "Dormant");
        SetProperty(other, "Activity", "Extracted");
        var robotOnly = (IReadOnlyList<string>)method.Invoke(
            simulation, [owner, Start, candidate])!;
        Assert.DoesNotContain("nearby", robotOnly);
        Assert.False(
            (bool)typeof(RaidSimulation).GetMethod(
                "CanJoinNearby",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
                .Invoke(simulation, [owner])!);
    }

    [Fact]
    public void SurfaceReadyPhaseIsAnOngoingRaidDecisionWait()
    {
        var player = new PlayerView(
            "a",
            "Mira",
            "Hoarder",
            "Market",
            "Ready",
            null,
            Start.AddSeconds(30));

        Assert.Equal(
            "Raid activity",
            PlayerPresentation.RaidPhase(player, null));
    }

    [Fact]
    public void TransportedSearchResultPreservesOwnerLifeNarration()
    {
        var clock = new ManualClock { Now = Start };
        var coordinator = new RaidCoordinator(
            clock,
            narrator: null,
            catalog: null,
            narrativeGenerator: null,
            fastPacing: false,
            nextSeed: () => 101,
            traderSeed: 101,
            nextId: () => Guid.NewGuid().ToString("N"),
            balanceExperimentArm: BalanceExperimentArm.Arm3Baseline,
            lifeOptions: new LifeDecisionOptions(true, false));
        var enrolled = coordinator.EnrollHandler(
            "raider-one",
            "life-transport");
        for (var elapsed = 0; elapsed <= 20 * 60; elapsed += 30)
        {
            clock.Now = Start.AddSeconds(elapsed);
            coordinator.AdvanceRaids();
            coordinator.GetHandlerProjection(enrolled.AccessToken);
        }
        var projection = coordinator.GetHandlerProjection(
            enrolled.AccessToken);
        var result = projection.FullJournal!.First(evt =>
            evt.ChoiceOrOutcomeToken == "search_here" &&
            evt.Kind is "SearchCompleted" or "EncounterResolved");
        var transported = RaidCoordinator.ProjectCommsForTransport(
            new PagedCommsResponse([result], 1, result.Sequence, false),
            includeTechnicalDiagnostics: false);

        Assert.Equal(
            result.Text,
            Assert.Single(transported.Entries).Text);
    }

    [Fact]
    public void DownedAndTerminalRaidersProduceNoLaterDecision()
    {
        var simulation = Create(
            505,
            new LifeDecisionOptions(true, true),
            danger: "High");
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        simulation.Advance(Start.AddHours(1));
        var raider = Raider(simulation, "a");
        SetProperty(raider, "Activity", "Downed");
        var at = Start.AddHours(1).AddMinutes(1);
        InvokeLifeDecisions(simulation, at);
        var events = simulation.Project("a", at).Events;
        Assert.DoesNotContain(
            events,
            evt => evt.ChoiceOrOutcomeToken is
                "search_here" or "move_adjacent" or "join_nearby" &&
                evt.At > Start.AddHours(1));
    }

    [Fact]
    public void LifeChoicesCannotDuplicateLootOrSettlement()
    {
        var simulation = Create(
            606,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        simulation.Advance(Start.AddMinutes(45));
        var first = simulation.Project("a", Start.AddMinutes(45));
        var itemIds = first.MyInventory
            .Concat(first.MyExtractedLoot)
            .Select(item => item.InstanceId)
            .ToArray();
        Assert.Equal(itemIds.Length, itemIds.Distinct().Count());
        Assert.True(
            first.Events.Count(evt => evt.Kind == "Extracted") <= 1);
        Assert.False(simulation.Advance(Start.AddMinutes(45)));
        Assert.Equal(
            JsonSerializer.Serialize(first.Events),
            JsonSerializer.Serialize(
                simulation.Project("a", Start.AddMinutes(45)).Events));
    }

    private static RaidSimulation Create(
        int seed,
        LifeDecisionOptions? options = null,
        string? danger = "Low") =>
        new(
            $"life-{seed}",
            Start,
            seed,
            fastPacing: false,
            riskReward: true,
            danger: danger,
            lifeOptions: options);

    private static object Raider(RaidSimulation simulation, string playerId)
    {
        var roster = (System.Collections.IList)typeof(RaidSimulation)
            .GetField(
                "raiders",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
            .GetValue(simulation)!;
        return roster.Cast<object>().Single(candidate =>
            candidate.GetType().GetProperty("PlayerId")!
                .GetValue(candidate)!.Equals(playerId));
    }

    private static void SetProperty(object target, string property, object value) =>
        target.GetType().GetProperty(property)!.SetValue(target, value);

    private static void InvokeLifeDecisions(
        RaidSimulation simulation,
        DateTimeOffset at) =>
        typeof(RaidSimulation).GetMethod(
            "ProcessLifeDecisions",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)!
            .Invoke(simulation, [at]);

    private static RaidCurrentActionView ProjectCurrentAction(
        RaidProjection raid,
        string ownerPlayerId) =>
        (RaidCurrentActionView)typeof(RaidCoordinator).GetMethod(
            "ProjectRaidCurrentAction",
            System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.NonPublic)!
            .Invoke(null, [raid, ownerPlayerId, "Ready"])!;

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
