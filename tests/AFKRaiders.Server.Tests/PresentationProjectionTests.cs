using AFKRaiders.Server.Domain;
using System.Text.Json;

namespace AFKRaiders.Server.Tests;

public sealed class PresentationProjectionTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-10T00:00:00Z");

    [Fact]
    public void HomeProjectionProvidesNowSignalReasonsAndNoLoadout()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var handler = coordinator.EnrollHandler("raider-one", "presentation-home");
        coordinator.SetSignalForTesting(handler.AccessToken, 1);

        var projection = coordinator.GetHandlerProjection(handler.AccessToken);

        Assert.NotNull(projection.Now);
        Assert.Equal("Hub", projection.Now.Phase);
        Assert.DoesNotContain(". ", projection.Now.Sentence);
        Assert.NotNull(projection.Now.StartedAt);
        Assert.Equal("time", projection.Now.ProgressKind);
        Assert.NotNull(projection.NextSignalAt);
        Assert.Null(projection.Loadout);
        var availability = projection.ActionAvailability!;
        Assert.Equal("insufficient_signal", availability
            .Single(action => action.Action == "ReadyUp").ReasonCode);
        Assert.All(
            availability.Where(action =>
                action.Action is "Calm" or "Pressure" or "CallExtract"),
            action =>
            {
                Assert.False(action.Available);
                Assert.Equal("field_only", action.ReasonCode);
            });
    }

    [Fact]
    public void NowShowsActualHubAndSameWorldRaidersByCallsignOnly()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var first = coordinator.EnrollHandler("raider-one", "presence-first");
        var second = coordinator.EnrollHandler("raider-two", "presence-second");

        var home = coordinator.GetHandlerProjection(first.AccessToken);
        Assert.Contains("Wet Socks", home.Now!.Sentence);
        Assert.DoesNotContain("Kowalski", home.Now.Sentence);

        coordinator.SetSignalForTesting(first.AccessToken, 9);
        coordinator.SetSignalForTesting(second.AccessToken, 9);
        coordinator.ReadyUp(first.AccessToken, new("presence-ready-first"));
        coordinator.ReadyUp(second.AccessToken, new("presence-ready-second"));
        clock.Now = Start.AddSeconds(30);
        coordinator.AdvanceRaids();

        var raid = coordinator.GetHandlerProjection(first.AccessToken);
        Assert.NotNull(raid.Raid);
        Assert.Equal(2, raid.Raid.Players.Count);
        Assert.DoesNotContain("Wet Socks", raid.Now!.Sentence);
        Assert.DoesNotContain("Kowalski", raid.Now.Sentence);
        clock.Now = Start.AddSeconds(90);
        coordinator.AdvanceRaids();
        var arrived = coordinator.GetHandlerProjection(first.AccessToken);
        Assert.Contains("Wet Socks", arrived.Now!.Sentence);
        foreach (var line in new[]
        {
            arrived.Now.Sentence,
            arrived.Raid!.Robot.Name,
            arrived.Raid.Players.Select(player => player.Location).Aggregate(
                string.Empty, (left, right) => $"{left} {right}")
        })
            Assert.DoesNotMatch(@"\b[a-z0-9]+(?:_[a-z0-9]+)+\b", line);
    }

    [Fact]
    public void TransitExcludesCoPresenceAndCompanyForEitherProjectionSide()
    {
        var stationary = new PlayerView(
            "stationary", "Desperanza Raider 001", "Cautious",
            "Entry Tunnel", "Ready", null, null);
        var traveling = stationary with
        {
            PlayerId = "traveling",
            DisplayName = "Desperanza Raider 002",
            Activity = "Traveling"
        };

        Assert.False(PlayerPresentation.IsCoPresent(stationary, traveling));
        Assert.False(PlayerPresentation.IsCoPresent(traveling, stationary));

        var simulation = new RaidSimulation("transit-presence", Start, 1);
        simulation.AddRaider("stationary", "raider-one", Start);
        simulation.Advance(Start.AddSeconds(RaidSimulation.AdmissionWindow.TotalSeconds));
        simulation.AddAutonomousRaider(
            "traveling", "raider-two", Start.AddSeconds(20));

        Assert.Equal(0, simulation.OtherActiveRaidersAt("Entry Tunnel", "traveling"));
        Assert.Equal(0, simulation.OtherActiveRaidersAt("Entry Tunnel", "stationary"));
    }

    [Fact]
    public void CallsignProjectionFailsClosedForUntrustedDisplayNames()
    {
        Assert.Equal("Refund", RaidCoordinator.CallsignFromDisplayName(
            "Mira \"Refund\" Malone"));
        Assert.Equal("Raider 003", RaidCoordinator.CallsignFromDisplayName(
            "Desperanza Raider 003"));
        Assert.Equal("Raider", RaidCoordinator.CallsignFromDisplayName(
            "account:private@example.test"));
        Assert.Equal("Raider", RaidCoordinator.CallsignFromDisplayName(
            "Unsafe \"bad\nname\" Person"));
        Assert.Equal("Raider", RaidCoordinator.CallsignFromDisplayName(
            "Full \"this is far too long to be a callsign\" Name"));
    }

    [Fact]
    public void ProductionJsonProjectionHidesSimulationModifiersAndOtherRaiderTiming()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var first = coordinator.EnrollHandler("raider-one", "production-projection-first");
        var second = coordinator.EnrollHandler("raider-two", "production-projection-second");
        var homeJson = RaidCoordinator.ProjectHandlerForJsonTransport(
            coordinator.GetHandlerProjection(first.AccessToken),
            includeTechnicalDiagnostics: false);
        var otherResident = homeJson.GetProperty("hubResidents").EnumerateArray()
            .Single(resident => resident.GetProperty("slot").GetString() != "raider-one");
        Assert.StartsWith("nearby:", otherResident.GetProperty("slot").GetString());
        Assert.Equal("Wet Socks", otherResident.GetProperty("displayName").GetString());
        Assert.Equal(JsonValueKind.Null, otherResident.GetProperty("homeAvailableAt").ValueKind);
        coordinator.SetSignalForTesting(first.AccessToken, 9);
        coordinator.SetSignalForTesting(second.AccessToken, 9);
        coordinator.ReadyUp(first.AccessToken, new("production-ready-first"));
        coordinator.ReadyUp(second.AccessToken, new("production-ready-second"));
        clock.Now = Start.AddSeconds(30);
        coordinator.AdvanceRaids();
        clock.Now = Start.AddSeconds(90);
        coordinator.AdvanceRaids();

        var projection = coordinator.GetHandlerProjection(first.AccessToken);
        var json = RaidCoordinator.ProjectHandlerForJsonTransport(
            projection,
            includeTechnicalDiagnostics: false);
        var raid = json.GetProperty("raid");

        foreach (var hidden in new[]
        {
            "myGreed", "myMood", "myResilience", "myExtractChance",
            "myAppetite", "exposure", "myShieldMitigationPermille",
            "deadlineAt", "departsAt", "nextActivityAt"
        })
            Assert.False(raid.TryGetProperty(hidden, out _), hidden);

        var other = raid.GetProperty("players").EnumerateArray()
            .Single(player => player.GetProperty("playerId").GetString() != projection.PlayerId);
        Assert.StartsWith("nearby:", other.GetProperty("playerId").GetString());
        Assert.Equal("Wet Socks", other.GetProperty("displayName").GetString());
        Assert.Equal("Undisclosed", other.GetProperty("primaryTrait").GetString());
        Assert.False(other.TryGetProperty("activityEndsAt", out _));
        Assert.False(other.TryGetProperty("destination", out _));
        Assert.False(raid.GetProperty("robot").TryGetProperty("nextRoundAt", out _));
        Assert.Empty(raid.GetProperty("encounters").EnumerateArray()
            .SelectMany(encounter => encounter.GetProperty("factors").EnumerateArray()));
        Assert.False(raid.TryGetProperty("events", out _));
        Assert.All(json.GetProperty("activityEvents").EnumerateArray(), raidEvent =>
        {
            Assert.False(raidEvent.TryGetProperty("factsText", out _));
            Assert.False(raidEvent.TryGetProperty("reason", out _));
            Assert.False(raidEvent.TryGetProperty("enrichmentStatus", out _));
            Assert.DoesNotContain("Mira \"Refund\" Malone",
                raidEvent.GetProperty("text").GetString()!,
                StringComparison.Ordinal);
            Assert.DoesNotContain("Dev \"Wet Socks\" Kowalski",
                raidEvent.GetProperty("text").GetString()!,
                StringComparison.Ordinal);
        });

        HandlerJournalEntryView? attackEvent = null;
        for (var tickSecond = 95;
             tickSecond <= 1500 && attackEvent is null;
             tickSecond += 5)
        {
            clock.Now = Start.AddSeconds(tickSecond);
            coordinator.AdvanceRaids();
            attackEvent = coordinator
                .GetHandlerProjection(first.AccessToken)
                .ActivityEvents?
                .FirstOrDefault(entry =>
                    entry.RobotAttackName is not null);
        }
        Assert.NotNull(attackEvent);
        var attackJson = RaidCoordinator.ProjectHandlerForJsonTransport(
            coordinator.GetHandlerProjection(first.AccessToken),
            includeTechnicalDiagnostics: false)
            .GetProperty("activityEvents")
            .EnumerateArray()
            .Single(entry =>
                entry.GetProperty("sequence").GetInt32() ==
                attackEvent.Sequence);
        Assert.Equal(
            attackEvent.RobotAttackName,
            attackJson.GetProperty("robotAttackName").GetString());
        Assert.Equal(
            attackEvent.RobotAttackRawDamage,
            attackJson.GetProperty("robotAttackRawDamage").GetInt32());
        foreach (var hidden in new[]
        {
            "attackId", "selectionRoll", "selectionWeight",
            "profileKey", "seed"
        })
            Assert.False(attackJson.TryGetProperty(hidden, out _), hidden);
    }

    [Fact]
    public void TerminalAttackReceiptSurvivesTheWorldReturn()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var first = coordinator.EnrollHandler(
            "raider-one",
            "terminal-receipt-first");
        var second = coordinator.EnrollHandler(
            "raider-two",
            "terminal-receipt-second");
        coordinator.SetSignalForTesting(first.AccessToken, 9);
        coordinator.SetSignalForTesting(second.AccessToken, 9);
        coordinator.ReadyUp(first.AccessToken, new("terminal-ready-first"));
        coordinator.ReadyUp(second.AccessToken, new("terminal-ready-second"));

        HandlerJournalEntryView? terminal = null;
        for (var secondTick = 5;
             secondTick <= 5000 && terminal is null;
             secondTick += 5)
        {
            clock.Now = Start.AddSeconds(secondTick);
            coordinator.AdvanceRaids();
            var projection = coordinator.GetHandlerProjection(
                first.AccessToken);
            if (projection.CurrentRaidId is not null)
                continue;
            terminal = projection.FullJournal?.FirstOrDefault(entry =>
                entry.Kind is "RobotDefeated" or "RobotEscaped");
        }

        Assert.NotNull(terminal);
        Assert.False(string.IsNullOrWhiteSpace(
            terminal.RobotAttackName));
        Assert.NotNull(terminal.RobotAttackRawDamage);
        Assert.NotNull(terminal.RobotRemainingHealth);
        if (terminal.Kind == "RobotDefeated")
        {
            Assert.Equal(0, terminal.RobotDamageTaken);
            Assert.Equal(0, terminal.RobotRemainingHealth);
        }
    }

    [Fact]
    public void InRaidProjectionSurvivesReconnectAndUsesRoundsForFights()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var handler = coordinator.EnrollHandler("raider-one", "presentation-raid");
        coordinator.SetSignalForTesting(handler.AccessToken, 9);
        coordinator.ReadyUp(handler.AccessToken, new("ready-presentation"));
        clock.Now = Start.AddSeconds(30);
        coordinator.AdvanceRaids();

        var deployed = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.False(deployed.IsHome);
        Assert.NotNull(deployed.Loadout);
        Assert.NotNull(deployed.Now);
        Assert.Equal("time", deployed.Now.ProgressKind);
        Assert.True(deployed.Loadout!.WeaponConditionPermille > 0);
        Assert.NotNull(deployed.Loadout.ShieldName);
        Assert.Equal(deployed.Loadout, coordinator.GetHandlerProjection(handler.AccessToken).Loadout);
        Assert.True(deployed.ActionAvailability!
            .Single(action => action.Action == "Calm").Available);

        var applied = coordinator.ExecuteSupportAction(
            handler.AccessToken, new("calm-presentation", "Calm"));
        Assert.Equal("applied", applied.Outcome);

        HandlerProjection? fight = null;
        for (var elapsed = 30; elapsed <= 20 * 60; elapsed += 5)
        {
            clock.Now = Start.AddSeconds(elapsed);
            coordinator.AdvanceRaids();
            var candidate = coordinator.GetHandlerProjection(handler.AccessToken);
            var me = candidate.Raid?.Players.Single(player =>
                player.PlayerId == candidate.PlayerId);
            if (me?.Activity == "FightingRobot")
            {
                fight = candidate;
                break;
            }
        }

        Assert.NotNull(fight);
        Assert.StartsWith("Encounter · Anxietick · round", fight.Now!.Phase);
        Assert.Equal("rounds", fight.Now.ProgressKind);
        Assert.NotNull(fight.Now.EndsAt);
        Assert.NotNull(fight.Now.StartedAt);
        Assert.NotNull(fight.Now.Encounter);
        Assert.Equal("Anxietick", fight.Now.Encounter!.RobotName);
        Assert.InRange(fight.Now.Encounter.RobotConditionPermille, 1, 1000);
        Assert.InRange(fight.Now.Encounter.RaiderConditionPermille, 0, 1000);

        clock.Now += TimeSpan.FromSeconds(5);
        coordinator.AdvanceRaids();
        var nextRound = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.NotNull(nextRound.Now?.Encounter);
        Assert.True(nextRound.Now.ProgressPermille > fight.Now.ProgressPermille);
        Assert.True(
            nextRound.Now.Encounter.RobotConditionPermille
                < fight.Now.Encounter.RobotConditionPermille);
    }

    [Fact]
    public void UnshieldedAndEmptySupplyRaidUsesExplicitCommittedLoadoutState()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var handler = coordinator.EnrollHandler("raider-one", "presentation-unshielded");
        coordinator.SetShieldForTesting(handler.AccessToken, ShieldLoadout.Unshielded);
        coordinator.SetSignalForTesting(handler.AccessToken, 9);
        coordinator.ReadyUp(handler.AccessToken, new("ready-unshielded"));
        clock.Now = Start.AddSeconds(30);
        coordinator.AdvanceRaids();

        var loadout = coordinator.GetHandlerProjection(handler.AccessToken).Loadout!;
        Assert.Null(loadout.ShieldName);
        Assert.Null(loadout.ChargePermille);
        Assert.Null(loadout.ShieldConditionPermille);
        Assert.Empty(loadout.Supplies);
    }

    [Fact]
    public void SettlementProjectsInlineResultAndAvailabilityFromCommittedState()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var handler = coordinator.EnrollHandler("raider-one", "presentation-settlement");
        coordinator.SetSignalForTesting(handler.AccessToken, 9);
        coordinator.ReadyUp(handler.AccessToken, new("ready-settlement"));
        HandlerProjection? settled = null;
        for (var elapsed = 30; elapsed <= 60 * 60; elapsed += 5)
        {
            clock.Now = Start.AddSeconds(elapsed);
            coordinator.AdvanceRaids();
            var candidate = coordinator.GetHandlerProjection(handler.AccessToken);
            if (candidate.IsHome && candidate.LastReturnSummary is not null)
            {
                settled = candidate;
                break;
            }
        }

        Assert.NotNull(settled);
        var summary = Assert.IsType<ReturnSummaryView>(settled.LastReturnSummary);
        var result = Assert.IsType<RaidResultView>(summary.RaidResult);
        Assert.Equal("Returning", settled.Now!.Phase);
        Assert.Equal(summary.Outcome, result.Outcome);
        Assert.NotNull(summary.TerminalCondition);
        Assert.NotNull(summary.MaxCondition);
        Assert.InRange(summary.TerminalCondition.Value, 0, summary.MaxCondition.Value);
        Assert.Equal(
            summary.Outcome == "KnockedOut",
            summary.TerminalCondition.Value == 0);
        Assert.True(result.Highlights.Count <= 2);
        Assert.NotNull(result.FunnyLineId);
        Assert.NotNull(result.FunnyLine);
        Assert.Null(settled.Loadout);
        var settlementEntry = Assert.Single(
            settled.FullJournal!,
            entry => entry.Kind is "ReturnedHome" or "KnockedOutReturn");
        Assert.Equal("settlement", settlementEntry.Display!.Category);
        Assert.Equal(result, settlementEntry.RaidResult);
    }

    [Fact]
    public void LegacyReturnSummaryWithoutTerminalConditionFailsClosed()
    {
        foreach (var terminal in new[]
        {
            (Outcome: "KnockedOut", Condition: 0),
            (Outcome: "Extracted", Condition: 31)
        })
        {
            var current = new ReturnSummaryView(
                "current-raid",
                Start,
                0,
                0,
                [],
                "Current summary",
                [],
                Outcome: terminal.Outcome,
                TerminalCondition: terminal.Condition,
                MaxCondition: 40);
            var restored = JsonSerializer.Deserialize<ReturnSummaryView>(
                JsonSerializer.Serialize(current));

            Assert.NotNull(restored);
            Assert.Equal(terminal.Condition, restored.TerminalCondition);
            Assert.Equal(40, restored.MaxCondition);
        }

        var json = """
            {
              "RaidId": "legacy-raid",
              "ExtractedAt": "2026-12-10T00:10:00Z",
              "SecuredLootCount": 0,
              "TotalValue": 0,
              "Items": [],
              "DebriefSummary": "Legacy summary",
              "Highlights": []
            }
            """;

        var summary = JsonSerializer.Deserialize<ReturnSummaryView>(json);

        Assert.NotNull(summary);
        Assert.Null(summary.TerminalCondition);
        Assert.Null(summary.MaxCondition);
    }

    [Fact]
    public void PresentationClassificationUsesTheFrozenRareProxyAndConditionWords()
    {
        Assert.Equal("rare", PlayerPresentation.DiaryDisplay("ItemAllocated", 150).Category);
        Assert.Equal("loot", PlayerPresentation.DiaryDisplay("ItemAllocated", 149).Category);
        Assert.Equal("handler", PlayerPresentation.DiaryDisplay("HandlerReadyUp").Category);
        Assert.Equal("danger", PlayerPresentation.DiaryDisplay("RobotEscaped").Category);
        Assert.Equal("extraction", PlayerPresentation.DiaryDisplay("ExtractionStarted").Category);
        Assert.Equal("knockedout", PlayerPresentation.DiaryDisplay("KnockedOut").Category);
        Assert.Equal("settlement", PlayerPresentation.DiaryDisplay("ReturnedHome").Category);
        Assert.Equal("Suspiciously sound", PlayerPresentation.ConditionWord(810));
        Assert.Equal("Mostly present", PlayerPresentation.ConditionWord(800));
        Assert.Equal("Held together by optimism", PlayerPresentation.ConditionWord(410));
        Assert.Equal("Audibly concerned", PlayerPresentation.ConditionWord(210));
        Assert.Equal("One bad afternoon away", PlayerPresentation.ConditionWord(1));
        Assert.Equal("Broken, still owned", PlayerPresentation.ConditionWord(0));
    }

    [Fact]
    public void HandlerAvailabilityCoversPendingAndRejectedSignalStates()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var handler = coordinator.EnrollHandler("raider-one", "presentation-actions");
        coordinator.SetSignalForTesting(handler.AccessToken, 9);

        var pending = coordinator.ExecuteSupportAction(
            handler.AccessToken, new("pending-spend", "Spend"));
        Assert.Equal("pending", pending.Outcome);
        Assert.False(coordinator.GetHandlerProjection(handler.AccessToken).ActionAvailability!
            .Single(action => action.Action == "Spend").Available);
        Assert.Equal(
            "economy_pending",
            coordinator.GetHandlerProjection(handler.AccessToken).ActionAvailability!
                .Single(action => action.Action == "Save").ReasonCode);

        coordinator.ReadyUp(handler.AccessToken, new("ready-actions"));
        clock.Now = Start.AddSeconds(30);
        coordinator.AdvanceRaids();
        coordinator.SetSignalForTesting(handler.AccessToken, 0);
        Assert.Throws<RaidCommandException>(() =>
            coordinator.ExecuteSupportAction(
                handler.AccessToken, new("rejected-calm", "Calm")));
        var calm = coordinator.GetHandlerProjection(handler.AccessToken).ActionAvailability!
            .Single(action => action.Action == "Calm");
        Assert.False(calm.Available);
        Assert.Equal("insufficient_signal", calm.ReasonCode);
    }

    [Fact]
    public void RaidResultHandlesEmptyLootAndUnavailableWearWithoutInventingFields()
    {
        var extracted = RaidCoordinator.ProjectRaidResult(
            "raid-empty",
            "raider-empty",
            "Extracted",
            [],
            0,
            null,
            null,
            null,
            ShieldLoadout.Unshielded,
            0,
            false);
        Assert.Equal(0, extracted.SecuredCount);
        Assert.Empty(extracted.Wear);
        Assert.Single(extracted.Highlights);
        Assert.NotNull(extracted.FunnyLineId);

        var convertedAndSold = RaidCoordinator.ProjectRaidResult(
            "raid-converted",
            "raider-converted",
            "Extracted",
            [
                new("one", "one", "One", 10, "One"),
                new("two", "two", "Two", 20, "Two"),
                new("three", "vernerider", "Vernerider", 140, "Three"),
                new("four", "four", "Four", 30, "Four")
            ],
            35,
            null,
            null,
            null,
            ShieldLoadout.Unshielded,
            0,
            false);
        Assert.Equal(35, convertedAndSold.CreditsDelta);
        Assert.Equal(4, convertedAndSold.SecuredCount);
        Assert.DoesNotContain(
            convertedAndSold.Highlights,
            line => line.Contains("Stash", StringComparison.Ordinal));

        var knockedOut = RaidCoordinator.ProjectRaidResult(
            "raid-ko",
            "raider-ko",
            "KnockedOut",
            [],
            0,
            "Apology Weather",
            null,
            null,
            ShieldLoadout.Unshielded,
            0,
            false);
        Assert.Equal("KnockedOut", knockedOut.Outcome);
        Assert.Equal(2, knockedOut.Highlights.Count);
        Assert.Empty(knockedOut.Wear);
    }

    [Fact]
    public void NowPhaseMappingCoversEveryPlayerPhaseWithoutFalseFightTime()
    {
        var phases = new Dictionary<string, string>
        {
            ["Preparing"] = "Pod ride",
            ["Traveling"] = "Travel",
            ["Surveying"] = "Area activity",
            ["Searching"] = "Search",
            ["Packing"] = "Packing",
            ["Recovering"] = "Recovery",
            ["WaitingForVehicle"] = "Extraction",
            ["Downed"] = "Recovery",
            ["Extracted"] = "Settled",
            ["KnockedOut"] = "Settled"
        };
        foreach (var (activity, expected) in phases)
        {
            var player = new PlayerView(
                "player", "Raider", "Cautious",
                activity == "Preparing" ? "Entry Tunnel" : "Market",
                activity, null, null);
            var threadKind = activity == "Searching" ? "Search"
                : activity == "Packing" ? "Packing"
                : activity == "Recovering" ? "Recovery"
                : null;
            var thread = threadKind is null
                ? null
                : new ActivityThreadView(
                    "thread", threadKind, "title", "Market", "Active",
                    Start, Start.AddMinutes(1), 60, "summary", []);
            Assert.Equal(expected, PlayerPresentation.RaidPhase(player, thread));
        }
    }

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = Start;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
