using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Content;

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
    public void DecisionsUseOnlyConnectedDestinationsAndCommittedMetadata()
    {
        var simulation = Create(
            303,
            new LifeDecisionOptions(true, false));
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        simulation.Advance(Start.AddMinutes(18));
        var projection = simulation.Project("a", Start.AddMinutes(18));
        var decisions = projection.Events
            .Where(evt => evt.Kind == "LifeDecision")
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
    public void DownedAndTerminalRaidersProduceNoLaterDecision()
    {
        var simulation = Create(
            505,
            new LifeDecisionOptions(true, true),
            danger: "High");
        simulation.AddAutonomousRaider("a", "raider-one", Start);
        simulation.Advance(Start.AddHours(1));
        var events = simulation.Project("a", Start.AddHours(1)).Events;
        var terminal = events.FirstOrDefault(evt =>
            evt.Kind is "Downed" or "KnockedOut");
        Assert.NotNull(terminal);
        Assert.DoesNotContain(
            events,
            evt => evt.Kind == "LifeDecision" &&
                   evt.At > terminal.At);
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
}
