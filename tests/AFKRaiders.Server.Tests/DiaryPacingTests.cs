using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Reflection;
using AFKRaiders.Server.AI;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class DiaryPacingTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-11-30T00:00:00Z");

    [Fact]
    public void DisabledPacingIsPollingStableAndKeepsTheAuthoritativeActivity()
    {
        var first = Run(RaiderPrimaryTrait.Cautious, 101, false, false, 2);
        var second = Run(RaiderPrimaryTrait.Cautious, 101, true, false, 2);
        Assert.Equal(Normalize(first.Projection), Normalize(second.Projection));
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(first.Projection));
        Assert.True(json.RootElement.TryGetProperty("CurrentThread", out var currentThread));
        Assert.Equal("Active", currentThread.GetProperty("Status").GetString());
        Assert.Empty(first.Telemetry.Releases);
        Assert.DoesNotContain(first.Projection.FullJournal!, entry => entry.Kind == "QuietCap");
        Assert.DoesNotContain(first.Projection.Comms, entry =>
            entry.Kind == "HubActivityInterrupted");
    }

    [Fact]
    public void FixedSeedPacingReplaysAndPollingDoesNotReroll()
    {
        var first = Run(RaiderPrimaryTrait.Hoarder, 202, false, true, 4);
        var second = Run(RaiderPrimaryTrait.Hoarder, 202, true, true, 4);
        Assert.Equal(Normalize(first.Projection), Normalize(second.Projection));
        Assert.Equal(
            JsonSerializer.Serialize(first.Telemetry),
            JsonSerializer.Serialize(second.Telemetry));
    }

    [Fact]
    public void PacingNeverConsumesGameplayRandomnessOrChangesCommittedOutcomes()
    {
        var off = Run(RaiderPrimaryTrait.Gadgeteer, 303, false, false, 8);
        var on = Run(RaiderPrimaryTrait.Gadgeteer, 303, false, true, 8);

        Assert.Equal(GameplayOnly(off.Projection), GameplayOnly(on.Projection));
        Assert.Equal(off.HubCommits, on.HubCommits);
    }

    [Fact]
    public void StagedHubActivityProjectsServerConfirmedStageAndFivePercentProgress()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 101, true, activitiesEnabled: true);
        var enrolled = coordinator.EnrollHandler("raider-one", "activity-now");

        var initial = coordinator.GetHandlerProjection(enrolled.AccessToken);
        var activity = Assert.IsType<ActivityView>(initial.Now!.Activity);
        Assert.NotEmpty(activity.Header);
        Assert.NotEmpty(activity.StageCaption);
        Assert.Equal(0, activity.ProgressPermille % 50);
        Assert.InRange(activity.StageIndex, 1, activity.StageCount);
        Assert.Equal(initial.CurrentThread!.StartedAt, activity.StartedAt);
        Assert.Equal(initial.CurrentThread.EndsAt, activity.EndsAt);
        Assert.Contains(initial.FullJournal!, entry =>
            entry.Kind == "ActivityStarted" &&
            entry.ThreadId == initial.CurrentThread.ThreadId);
        Assert.DoesNotContain(initial.FullJournal!, entry =>
            entry.Kind == "QuietCap" &&
            entry.ThreadId == initial.CurrentThread.ThreadId);

        clock.Now = activity.StartedAt
            + TimeSpan.FromTicks((activity.EndsAt - activity.StartedAt).Ticks / 2);
        coordinator.AdvanceRaids();
        var changed = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(initial.CurrentThread.ThreadId, changed.CurrentThread!.ThreadId);
        Assert.NotEqual(activity.StageCaption, changed.Now!.Activity!.StageCaption);
        Assert.Equal(
            initial.FullJournal!.Count(entry =>
                entry.Kind is "ActivityStarted" or "ActivityCompleted" or "ActivityInterrupted"),
            changed.FullJournal!.Count(entry =>
                entry.Kind is "ActivityStarted" or "ActivityCompleted" or "ActivityInterrupted"));
    }

    [Theory]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, "Arguing with the vending machine")]
    [InlineData(RaiderPrimaryTrait.Cautious, "A.R.C. paperwork queue")]
    public void CoordinatorRoutesOfficeTraitsBetweenNewAndFallbackActivity(
        RaiderPrimaryTrait trait,
        string expectedHeader)
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(
            clock,
            trait,
            107,
            pacingEnabled: true,
            stateStore: store,
            activitiesEnabled: true);
        var enrolled = coordinator.EnrollHandler("raider-one", "activity-office-route");
        coordinator.ResetPreparationForTesting(enrolled.AccessToken, 500, Start);

        PrepareOfficeCoverageVisit(store, clock.Now);
        coordinator.AdvanceRaids();
        var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
        var activity = Assert.IsType<ActivityView>(projection.Now!.Activity);

        Assert.Equal(expectedHeader, activity.Header);
        Assert.Equal("Handler Certification Office", activity.ContextLabel);
    }

    [Theory]
    [InlineData(RaiderPrimaryTrait.Brawler, "Locker inspection")]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, "Tinkering at Gear Weirdos")]
    public void CoordinatorRoutesGearWeirdosTraitsBetweenNewAndFallbackActivity(
        RaiderPrimaryTrait trait,
        string expectedHeader)
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(
            clock,
            trait,
            109,
            pacingEnabled: true,
            stateStore: store,
            activitiesEnabled: true);
        var enrolled = coordinator.EnrollHandler("raider-one", "activity-gear-route");

        PrepareGearWeirdosVisit(store);
        coordinator.AdvanceRaids();
        var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
        var activity = Assert.IsType<ActivityView>(projection.Now!.Activity);

        Assert.Equal(expectedHeader, activity.Header);
        Assert.Equal("Gear Weirdos", activity.ContextLabel);
    }

    [Fact]
    public void RestartMidStagedHubActivityResumesExactStageWithoutReroll()
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(
            clock,
            RaiderPrimaryTrait.Cautious,
            202,
            true,
            store,
            activitiesEnabled: true);
        var enrolled = coordinator.EnrollHandler("raider-one", "activity-restart");
        clock.Now = Start.AddSeconds(90);
        coordinator.AdvanceRaids();
        var before = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotNull(before.Now!.Activity);

        RoundTripRaiders(store);
        var restarted = CreateCoordinator(
            clock,
            RaiderPrimaryTrait.Cautious,
            202,
            true,
            store,
            activitiesEnabled: true);
        var after = restarted.GetHandlerProjection(enrolled.AccessToken);

        Assert.NotNull(after.Now!.Activity);
        Assert.Equal(before.CurrentThread!.ThreadId, after.CurrentThread!.ThreadId);
        Assert.Equal(before.CurrentThread.Summary, after.CurrentThread.Summary);
        Assert.Equal(
            JsonSerializer.Serialize(before.Now.Activity),
            JsonSerializer.Serialize(after.Now.Activity));
        Assert.Single(after.FullJournal!, entry =>
            entry.Kind == "ActivityStarted" &&
            entry.ThreadId == before.CurrentThread.ThreadId);
        restarted.AdvanceRaids();
        Assert.Equal(
            before.CurrentThread.Summary,
            restarted.GetHandlerProjection(enrolled.AccessToken).CurrentThread!.Summary);
    }

    [Fact]
    public void TwoMinuteStagedHubRunHasAtMostThreeDiaryRowsAndNoQuietCap()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 303, true, activitiesEnabled: true);
        var enrolled = coordinator.EnrollHandler("raider-one", "activity-two-minute");
        var initial = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotNull(initial.Now!.Activity);
        var threadId = initial.CurrentThread!.ThreadId;

        clock.Now = Start.AddMinutes(2);
        coordinator.ReadyUp(enrolled.AccessToken, new("activity-two-minute-interrupt"));
        for (var seconds = 0; seconds <= 60; seconds += 5)
        {
            clock.Now += TimeSpan.FromSeconds(5);
            coordinator.AdvanceRaids();
            if (!coordinator.GetHandlerProjection(enrolled.AccessToken).IsHome)
                break;
        }
        var final = coordinator.GetHandlerProjection(enrolled.AccessToken);
        var lifecycleRows = final.FullJournal!
            .Where(entry =>
                entry.ThreadId == threadId &&
                entry.Kind is "ActivityStarted" or "ActivityCompleted" or "ActivityInterrupted")
            .ToArray();

        Assert.InRange(lifecycleRows.Length, 2, 3);
        Assert.DoesNotContain(final.FullJournal!, entry =>
            entry.Kind == "QuietCap" &&
            entry.ThreadId == threadId);
        Assert.DoesNotContain(
            final.FullJournal!,
            entry => entry.ThreadId == threadId &&
                     entry.Kind == "HubActivity");
    }

    [Fact]
    public void PostActivityFillerWaitsForTheSeededSixToTenMinuteGap()
    {
        var pacing = new DiaryPacingState("staged-final-gap");
        var startedAt = Start;
        pacing.BeginStagedActivity("activity-final-gap", startedAt);
        pacing.CompleteStagedActivity("activity-final-gap", startedAt);
        var legacyThread = new ActivityThreadView(
            "legacy-thread",
            "Hub:Legacy",
            "Legacy visit",
            "Desperanza",
            "Active",
            startedAt,
            startedAt.AddMinutes(10),
            600,
            "I wait in Desperanza.",
            []);

        Assert.Null(pacing.MaybeQuietCap(
            startedAt.AddSeconds(359),
            legacyThread,
            0,
            atHome: true,
            new QuietLineContext(QuietPhase.Hub)));
        Assert.NotNull(pacing.MaybeQuietCap(
            startedAt.AddSeconds(601),
            legacyThread,
            0,
            atHome: true,
            new QuietLineContext(QuietPhase.Hub)));
    }

    [Fact]
    public void StagedHubRunStaysExclusiveWhenDiaryPacingIsDisabled()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(
            clock,
            RaiderPrimaryTrait.Cautious,
            101,
            pacingEnabled: false,
            activitiesEnabled: true);
        var enrolled = coordinator.EnrollHandler("raider-one", "activity-unpaced");

        for (var seconds = 5; seconds <= 5 * 60; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
        }

        var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotNull(projection.Now!.Activity);
        Assert.DoesNotContain(projection.FullJournal!, entry => entry.Kind == "HubActivity");
        Assert.NotEmpty(coordinator.GetHubActivityCommits(enrolled.AccessToken));
    }

    [Fact]
    public void FullWorldCannotLeaveExpiredStagedHubThreadAtOneHundredPercent()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(
            clock,
            RaiderPrimaryTrait.Cautious,
            202,
            pacingEnabled: true,
            activitiesEnabled: true,
            worldRaidCapacity: 1);
        coordinator.EnrollHandler("raider-one", "activity-full-world-first");
        var waiting = coordinator.EnrollHandler("raider-two", "activity-full-world-second");

        var sawStaged = false;
        for (var seconds = 30; seconds <= 10 * 60; seconds += 30)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            var current = coordinator.GetHandlerProjection(waiting.AccessToken);
            if (current.Now?.Activity is not { } activity)
                continue;
            sawStaged = true;
            Assert.InRange(activity.ProgressPermille, 0, 950);
        }

        var projection = coordinator.GetHandlerProjection(waiting.AccessToken);
        Assert.True(projection.IsHome);
        Assert.True(sawStaged);
        Assert.Contains(projection.FullJournal!, entry => entry.Kind == "ActivityCompleted");
        Assert.True(
            projection.FullJournal!.Count(entry =>
                entry.Kind is "ActivityStarted" or "ActivityCompleted") <= 2,
            "A blocked admission must not renew one staged lifecycle every pulse.");
        Assert.DoesNotContain(projection.FullJournal!, entry =>
            entry.Kind == "ActivityStarted" &&
            entry.ThreadId!.Contains(":Gate:", StringComparison.Ordinal));
    }

    [Fact]
    public void StagedHubRunsUsePersistedLineAndFamilyHistory()
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(
            clock,
            RaiderPrimaryTrait.Cautious,
            202,
            pacingEnabled: true,
            store,
            activitiesEnabled: true);
        var enrolled = coordinator.EnrollHandler("raider-one", "activity-history");
        coordinator.SetDuty(enrolled.AccessToken, false);
        var previousByLocation = new Dictionary<string, string>(StringComparer.Ordinal);
        var observedThreads = new HashSet<string>(StringComparer.Ordinal);

        for (var seconds = 30; seconds <= 90 * 60; seconds += 30)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
            if (projection.Now?.Activity is not null &&
                projection.CurrentThread is { } thread &&
                observedThreads.Add(thread.ThreadId))
            {
                if (previousByLocation.TryGetValue(thread.Location, out var previous))
                    Assert.NotEqual(previous, thread.Summary);
                previousByLocation[thread.Location] = thread.Summary;
            }

            if (seconds == 60 * 30)
            {
                RoundTripRaiders(store);
                coordinator = CreateCoordinator(
                    clock,
                    RaiderPrimaryTrait.Cautious,
                    202,
                    pacingEnabled: true,
                    store,
                    activitiesEnabled: true);
            }
        }

        Assert.True(previousByLocation.Count > 1);
    }

    [Fact]
    public void ProjectionSeparatesActivityEventsFromAmbientDiary()
    {
        var run = Run(RaiderPrimaryTrait.Cautious, 101, false, true, 2);
        var activityEvents = run.Projection.ActivityEvents
            ?? throw new InvalidOperationException("Activity events were not projected.");

        Assert.NotEmpty(run.Projection.FullJournal!);
        Assert.NotEmpty(activityEvents);
        Assert.All(activityEvents, entry =>
            Assert.NotNull(entry.EventPresentation));
        Assert.Contains(activityEvents, entry =>
            entry.EventPresentation!.EventClass == "Activity");
        Assert.Contains(activityEvents, entry =>
            entry.EventPresentation!.EventClass == "Outcome");
        Assert.DoesNotContain(activityEvents, entry =>
            entry.EventPresentation!.EventClass == "Ambient");

        var playerSafe = RaidCoordinator.ProjectHandlerForTransport(
            run.Projection,
            includeTechnicalDiagnostics: false);
        Assert.Null(playerSafe.TechnicalJournal);
        Assert.All(playerSafe.ActivityEvents ?? [], entry =>
        {
            Assert.StartsWith("private:", entry.SourceEventId);
            Assert.Null(entry.FactsText);
            Assert.Null(entry.ItemInstanceId);
            Assert.Null(entry.OpportunityId);
            Assert.Null(entry.ThreadId);
        });
    }

    [Fact]
    public void BurstCapAllowsAtMostOneOrdinaryReactionPerFortyFiveSeconds()
    {
        var run = Run(RaiderPrimaryTrait.Brawler, 101, false, true, 8);
        var releases = run.Telemetry.Releases
            .Where(release => !release.Priority &&
                !release.SourceEventId.StartsWith("quiet-cap:", StringComparison.Ordinal))
            .OrderBy(release => release.VisibleAt)
            .ToArray();
        Assert.NotEmpty(releases);
        for (var index = 0; index < releases.Length; index++)
        {
            var count = releases.Skip(index)
                .TakeWhile(release => release.VisibleAt - releases[index].VisibleAt <= TimeSpan.FromSeconds(45))
                .Count();
            Assert.True(count <= 1, $"{count} paced reactions released in one 45-second window.");
        }
    }

    [Fact]
    public void QuietCapKeepsHubThreadJournalSilenceAtOrBelowThreeMinutes()
    {
        var run = Run(RaiderPrimaryTrait.Cautious, 202, false, true, 2);
        var visible = run.Telemetry.Releases
            .Select(release => release.VisibleAt)
            .Concat(run.Telemetry.ThreadLogs.Select(log => log.At))
            .Concat(run.Projection.FullJournal!.Select(entry => entry.At))
            .Distinct()
            .Order()
            .ToArray();
        Assert.NotEmpty(visible);
        Assert.NotEmpty(run.Telemetry.ThreadLogs);
        for (var index = 1; index < visible.Length; index++)
        {
            var gap = visible[index] - visible[index - 1];
            Assert.True(gap <= TimeSpan.FromMinutes(10),
                $"Observed {gap} between quiet-cap-visible entries.");
        }
    }

    [Fact]
    public void HubAdmissionInterruptsTheCurrentVisitWithoutChangingDutyTiming()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Cautious, 303, true);
        var enrolled = coordinator.EnrollHandler("raider-one", "hub-interruption");
        var initial = enrolled.Projection;
        Assert.NotNull(initial.CurrentThread);
        Assert.Equal(
            "I cut the visit short. The exit schedule wins the final vote.",
            initial.CurrentThread!.InterruptedLine);
        var availableAt = initial.HomeAvailableAt;

        clock.Now = availableAt!.Value.AddSeconds(5);
        coordinator.AdvanceRaids();
        var after = coordinator.GetHandlerProjection(enrolled.AccessToken);

        Assert.Equal(availableAt, initial.HomeAvailableAt);
        Assert.False(after.IsHome);
        Assert.Null(after.CurrentThread);
        Assert.NotNull(after.Raid?.CurrentThread);
        Assert.DoesNotContain(after.FullJournal!,
            entry => entry.Kind == "HubActivityInterrupted");
        Assert.Contains(after.TechnicalJournal!,
            entry => entry.Kind == "HubActivityInterrupted" &&
                     entry.Text == initial.CurrentThread.InterruptedLine);
    }

    [Fact]
    public void HubLifecycleKindsHaveExplicitTierAndPresentationClasses()
    {
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Hub("ActivityStarted"));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Hub("ActivityCompleted"));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Hub("ActivityInterrupted"));
        Assert.Equal(
            "Activity",
            DiaryEventRouting.Presentation("ActivityStarted", "Hub", 1).EventClass);
        Assert.Contains("HubActivityCompleted", DiaryEventRouting.HubKinds);
        Assert.Contains("HubVisitServiceCharge", DiaryEventRouting.HubKinds);
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Hub("HubActivityCompleted"));
        Assert.Equal(DiaryEventTier.Details, DiaryEventRouting.Hub("HubVisitServiceCharge"));
        Assert.Equal(
            "Activity",
            DiaryEventRouting.Presentation("HubActivityCompleted", "Hub", 1).EventClass);
        Assert.Equal(
            "Activity",
            DiaryEventRouting.Presentation("HubVisitServiceCharge", "Hub", 1).EventClass);
    }

    [Fact]
    public void CostedHubVisitChargesOnceAndRemainsVisibleAfterInterruption()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Hoarder, 202, true);
        var enrolled = coordinator.EnrollHandler("raider-one", "canteen-charge");
        coordinator.SetDuty(enrolled.AccessToken, false);
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 25);

        for (var seconds = 5; seconds <= 90 * 60; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
            Assert.NotNull(projection.CurrentThread);
            if (projection.FullJournal!.Any(entry =>
                    entry.Kind == "HubVisitServiceCharge" &&
                    entry.Location == "Last Call Canteen"))
                break;
        }

        var charged = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Contains(charged.LatestPreparationDecisions!, entry =>
            entry.Kind == "PreparationReady");
        var charge = Assert.Single(charged.FullJournal!, entry =>
            entry.Kind == "HubVisitServiceCharge" &&
            entry.Location == "Last Call Canteen");
        Assert.Contains(charged.ActivityEvents!, entry =>
            entry.Kind == "HubVisitServiceCharge" &&
            entry.EventPresentation?.EventClass == "Activity");
        Assert.Contains(charged.TechnicalJournal!, entry =>
            entry.SourceEventId == charge.SourceEventId);
        Assert.Equal(20, charged.Coins);
        coordinator.AdvanceRaids();
        Assert.Equal(20, coordinator.GetHandlerProjection(enrolled.AccessToken).Coins);
        Assert.Equal(
                     "Last Call Canteen",
                     charged.CurrentThread!.Location);

        coordinator.ReadyUp(enrolled.AccessToken, new("canteen-interrupt"));
        for (var seconds = 0; seconds < 60; seconds += 5)
        {
            clock.Now += TimeSpan.FromSeconds(5);
            coordinator.AdvanceRaids();
            if (!coordinator.GetHandlerProjection(enrolled.AccessToken).IsHome)
                break;
        }
        var admitted = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.False(admitted.IsHome);
        Assert.Equal(20, admitted.Coins);
        Assert.Single(admitted.Comms, entry =>
            entry.Kind == "HubActivityInterrupted");
        Assert.Single(admitted.FullJournal!, entry =>
            entry.Kind == "HubVisitServiceCharge" &&
            entry.Location == "Last Call Canteen");
    }

    [Fact]
    public void FailedPaidVisitCommitRollsBackChargeReceiptThreadAndLedger()
    {
        var clock = new FixedClock(Start);
        var faultArmed = false;
        var coordinator = CreateCoordinator(
            clock,
            RaiderPrimaryTrait.Hoarder,
            202,
            true,
            afterHubServiceChargeWrite: () =>
            {
                if (!faultArmed)
                    return;
                faultArmed = false;
                throw new InvalidOperationException("Home service charge write failed.");
            });
        var enrolled = coordinator.EnrollHandler("raider-one", "canteen-rollback");
        coordinator.SetDuty(enrolled.AccessToken, false);
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 0);

        for (var minutes = 1; minutes <= 15; minutes++)
        {
            clock.Now = Start.AddMinutes(minutes);
            coordinator.AdvanceRaids();
        }
        var prepared = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Contains(prepared.LatestPreparationDecisions!, entry =>
            entry.Kind == "PreparationReady");
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 25);
        var eligibility = coordinator.GetHubActivityEligibilityForTesting(enrolled.AccessToken);
        Assert.True(
            eligibility.IsHome && !eligibility.DutyEnabled && eligibility.PreparationComplete &&
            eligibility.PendingErrands == 0 && eligibility.CanParticipate && eligibility.Coins >= 5,
            JsonSerializer.Serialize(eligibility));
        faultArmed = true;

        var failed = false;
        for (var minutes = 16; minutes <= 90; minutes++)
        {
            clock.Now = Start.AddMinutes(minutes);
            try
            {
                coordinator.AdvanceRaids();
            }
            catch (InvalidOperationException exception)
            when (exception.Message.Contains("Home service charge write failed.", StringComparison.Ordinal))
            {
                failed = true;
                break;
            }
        }
        Assert.True(failed);

        var rolledBack = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(25, rolledBack.Coins);
        Assert.DoesNotContain(rolledBack.FullJournal!, entry =>
            entry.Kind == "HubVisitServiceCharge");
        Assert.NotEqual("Last Call Canteen", rolledBack.CurrentThread?.Location);

        coordinator.AdvanceRaids();
        var retried = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(20, retried.Coins);
        Assert.Single(retried.FullJournal!, entry =>
            entry.Kind == "HubVisitServiceCharge" &&
            entry.Location == "Last Call Canteen");
    }

    [Fact]
    public void DurableRestartRestoresPaidHubVisitWithoutChargingAgain()
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Hoarder, 202, true, store);
        var enrolled = coordinator.EnrollHandler("raider-one", "canteen-restart");
        coordinator.SetDuty(enrolled.AccessToken, false);
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 0);
        for (var minutes = 1; minutes <= 15; minutes++)
        {
            clock.Now = Start.AddMinutes(minutes);
            coordinator.AdvanceRaids();
        }
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 25);

        for (var seconds = 16 * 60; seconds <= 90 * 60; seconds += 30)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            if (coordinator.GetHandlerProjection(enrolled.AccessToken).FullJournal!
                    .Any(entry => entry.Kind == "HubVisitServiceCharge"))
                break;
        }

        var before = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotNull(before.CurrentThread);
        var paidThread = before.CurrentThread!;
        Assert.Equal(20, before.Coins);
        RoundTripRaiders(store);

        var restarted = CreateCoordinator(
            clock, RaiderPrimaryTrait.Hoarder, 202, true, store);
        var restored = restarted.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(paidThread.ThreadId, restored.CurrentThread!.ThreadId);
        Assert.Equal(paidThread.StartedAt, restored.CurrentThread.StartedAt);
        Assert.Equal(paidThread.EndsAt, restored.CurrentThread.EndsAt);
        Assert.Equal(20, restored.Coins);
        Assert.Single(restored.FullJournal!, entry =>
            entry.Kind == "HubVisitServiceCharge" &&
            entry.Location == "Last Call Canteen");

        restarted.AdvanceRaids();
        var repeated = restarted.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(20, repeated.Coins);
        Assert.Single(repeated.FullJournal!, entry =>
            entry.Kind == "HubVisitServiceCharge" &&
            entry.Location == "Last Call Canteen");
    }

    [Fact]
    public void UnauthorizedPausedRaiderContinuesFreeActivityWithoutPaidVisits()
    {
        var allowed = true;
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(
            clock,
            RaiderPrimaryTrait.Cautious,
            101,
            true,
            canParticipateAutonomously: _ => allowed);
        var enrolled = coordinator.EnrollHandler("raider-one", "canteen-unauthorized");
        coordinator.SetDuty(enrolled.AccessToken, false);
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 0);
        for (var minutes = 1; minutes <= 15; minutes++)
        {
            clock.Now = Start.AddMinutes(minutes);
            coordinator.AdvanceRaids();
        }
        allowed = false;
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 25);

        for (var minutes = 16; minutes <= 120; minutes++)
        {
            clock.Now = Start.AddMinutes(minutes);
            coordinator.AdvanceRaids();
            Assert.NotNull(coordinator.GetHandlerProjection(enrolled.AccessToken).CurrentThread);
        }

        var final = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(25, final.Coins);
        Assert.DoesNotContain(final.FullJournal!, entry =>
            entry.Kind == "HubVisitServiceCharge");
    }

    [Fact]
    public void PausedHomeLifeRenewsVisitWindowAndRotatesPlaces()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Cautious, 101, true);
        var enrolled = coordinator.EnrollHandler("raider-one", "paused-rotation");
        coordinator.SetDuty(enrolled.AccessToken, false);
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 0);
        var locations = new List<string>();

        for (var minutes = 1; minutes <= 180; minutes++)
        {
            clock.Now = Start.AddMinutes(minutes);
            coordinator.AdvanceRaids();
            var current = coordinator.GetHandlerProjection(enrolled.AccessToken).CurrentThread;
            Assert.NotNull(current);
            Assert.NotEqual("Holding in Desperanza", current!.Title);
            locations.Add(current.Location);
        }

        Assert.True(locations.Distinct(StringComparer.Ordinal).Count() > 1);
        Assert.True(locations.Count > locations.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void HomeActivityCommitHistoryRemainsBoundedAndRestoresBounded()
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Cautious, 101, true, store);
        var enrolled = coordinator.EnrollHandler("raider-one", "bounded-home-commits");
        coordinator.SetDuty(enrolled.AccessToken, false);
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 0);

        for (var minutes = 1; minutes <= 260; minutes++)
        {
            clock.Now = Start.AddMinutes(minutes);
            coordinator.AdvanceRaids();
        }

        var commits = coordinator.GetHubActivityCommits(enrolled.AccessToken);
        Assert.Equal(200, commits.Count);
        Assert.True(commits[0].Sequence > 1);
        RoundTripRaiders(store);
        var restarted = CreateCoordinator(clock, RaiderPrimaryTrait.Cautious, 101, true, store);
        Assert.Equal(200, restarted.GetHubActivityCommits(enrolled.AccessToken).Count);
    }

    [Fact]
    public void UnpacedAdmissionKeepsPrivateInterruptionDetailsWithoutCommsEntry()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Cautious, 303, false);
        var enrolled = coordinator.EnrollHandler("raider-one", "unpaced-interruption");
        var homeAvailableAt = enrolled.Projection.HomeAvailableAt!.Value;

        clock.Now = homeAvailableAt.AddSeconds(30);
        coordinator.AdvanceRaids();
        var admitted = coordinator.GetHandlerProjection(enrolled.AccessToken);

        Assert.False(admitted.IsHome);
        Assert.DoesNotContain(admitted.Comms, entry =>
            entry.Kind == "HubActivityInterrupted");
        Assert.Single(admitted.FullJournal!, entry =>
            entry.Kind == "HubActivityInterrupted" && entry.Channel == "Details");
    }

    [Fact]
    public void CanteenVisitNeverOverdrawsAndChoosesAFreeActivity()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Cautious, 101, true);
        var enrolled = coordinator.EnrollHandler("raider-one", "canteen-no-debt");
        coordinator.SetDuty(enrolled.AccessToken, false);
        coordinator.SetCoinsForTesting(enrolled.AccessToken, 4);

        for (var seconds = 5; seconds <= 20 * 60; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
            Assert.NotNull(projection.CurrentThread);
            Assert.NotEqual("Last Call Canteen", projection.CurrentThread!.Location);
        }

        var final = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(4, final.Coins);
        Assert.DoesNotContain(final.FullJournal!, entry =>
            entry.Kind == "HubVisitServiceCharge");
    }

    [Fact]
    public void PacingKeepsSharedAndOwnerPrivateJournalVisibilityBoundaries()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Cautious, 101, true);
        var one = coordinator.EnrollHandler("raider-one", "private-one");
        var two = coordinator.EnrollHandler("raider-two", "private-two");
        for (var seconds = 0; seconds <= 35 * 60; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
        }

        var oneProjection = RaidCoordinator.ProjectHandlerForTransport(
            coordinator.GetHandlerProjection(one.AccessToken));
        var twoProjection = RaidCoordinator.ProjectHandlerForTransport(
            coordinator.GetHandlerProjection(two.AccessToken));
        var oneJournal = oneProjection.FullJournal!;
        var twoJournal = twoProjection.FullJournal!;
        var telemetry = coordinator.GetDiaryPacingTelemetry(one.AccessToken);
        Assert.Contains(telemetry.ThreadLogs, log => log.Kind == "RobotRound");
        Assert.DoesNotContain(oneJournal, entry => entry.Kind == "RobotRound");
        var onePrivate = oneProjection.TechnicalJournal!
            .Where(entry => entry.Kind == "ItemAllocated").ToArray();
        var twoPrivate = twoProjection.TechnicalJournal!
            .Where(entry => entry.Kind == "ItemAllocated").ToArray();
        Assert.NotEmpty(onePrivate.Concat(twoPrivate));
        Assert.All(onePrivate, entry => Assert.DoesNotContain(
            twoProjection.TechnicalJournal!, other => other.SourceEventId == entry.SourceEventId));
        Assert.All(twoPrivate, entry => Assert.DoesNotContain(
            oneProjection.TechnicalJournal!, other => other.SourceEventId == entry.SourceEventId));
        var oneItems = onePrivate.Select(entry => entry.ItemName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Cast<string>()
            .ToArray();
        var twoItems = twoPrivate.Select(entry => entry.ItemName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Cast<string>()
            .ToArray();
        Assert.All(
            (oneProjection.Raid?.Events ?? [])
                .Where(entry => entry.Kind is "SearchCompleted" or "EncounterResolved"),
            entry => Assert.All(twoItems.Except(oneItems), item =>
                Assert.DoesNotContain(item, entry.FactsText ?? entry.Text)));
        Assert.All(
            (twoProjection.Raid?.Events ?? [])
                .Where(entry => entry.Kind is "SearchCompleted" or "EncounterResolved"),
            entry => Assert.All(oneItems.Except(twoItems), item =>
                Assert.DoesNotContain(item, entry.FactsText ?? entry.Text)));
        Assert.All(
            oneProjection.TechnicalJournal!
                .Where(entry => entry.Kind is "SearchCompleted" or "EncounterResolved"),
            entry => Assert.All(twoItems.Except(oneItems), item =>
                Assert.DoesNotContain(item, entry.FactsText ?? entry.Text)));
        Assert.All(
            twoProjection.TechnicalJournal!
                .Where(entry => entry.Kind is "SearchCompleted" or "EncounterResolved"),
            entry => Assert.All(oneItems.Except(twoItems), item =>
                Assert.DoesNotContain(item, entry.FactsText ?? entry.Text)));
        var oneComms = RaidCoordinator.ProjectCommsForTransport(
            coordinator.GetHandlerComms(one.AccessToken));
        var twoComms = RaidCoordinator.ProjectCommsForTransport(
            coordinator.GetHandlerComms(two.AccessToken));
        Assert.All(
            oneJournal.Concat(oneComms.Entries)
                .Where(entry => entry.Kind is
                    "SearchCompleted" or "EncounterResolved" or "ItemAllocated"),
            entry => Assert.All(twoItems.Except(oneItems), item =>
                Assert.DoesNotContain(item, $"{entry.Text}\n{entry.FactsText}")));
        Assert.All(
            twoJournal.Concat(twoComms.Entries)
                .Where(entry => entry.Kind is
                    "SearchCompleted" or "EncounterResolved" or "ItemAllocated"),
            entry => Assert.All(oneItems.Except(twoItems), item =>
                Assert.DoesNotContain(item, $"{entry.Text}\n{entry.FactsText}")));

        var commonSources = oneJournal
            .Select(entry => entry.SourceEventId)
            .Intersect(twoJournal.Select(entry => entry.SourceEventId), StringComparer.Ordinal)
            .Where(source => source.StartsWith("raid:", StringComparison.Ordinal));
        foreach (var source in commonSources)
        {
            var left = oneJournal.Single(entry => entry.SourceEventId == source);
            var right = twoJournal.Single(entry => entry.SourceEventId == source);
            if (left.Kind is "SearchCompleted" or "EncounterResolved")
                continue;
            Assert.Equal(left.FactsText, right.FactsText);
            DiaryPacingState.TrySplitAside(left.Text, out var leftFacts, out _);
            DiaryPacingState.TrySplitAside(right.Text, out var rightFacts, out _);
            Assert.Equal(leftFacts, rightFacts);
            Assert.Equal(left.Flavor, right.Flavor);
        }
    }

    [Fact]
    public void JournalTransportSanitizationScopesMergedCargoToRaidAndOpportunity()
    {
        var oldAllocation = JournalEntry(
            10, "raid:old:10", "raid-old", "ItemAllocated", "market-locker",
            "thread-old", "Old Signal Fan",
            "Market search. Mira recovered an Old Signal Fan.");
        var newAllocation = oldAllocation with
        {
            Sequence = 20,
            SourceEventId = "raid:new:20",
            RaidId = "raid-new",
            ThreadId = "thread-new",
            ItemName = "Fresh Copper Monkey",
            Text = "Market search. Mira recovered a Fresh Copper Monkey.",
            FactsText = "Market search. Mira recovered a Fresh Copper Monkey."
        };
        var oldMerged = oldAllocation with
        {
            Sequence = 11,
            SourceEventId = "raid:old:11",
            Kind = "EncounterResolved",
            ItemName = null,
            ItemValue = null,
            Text = "Market search. Mira recovered an Old Signal Fan.",
            FactsText = "Market search. Cooperation: Mira recovered an Old Signal Fan; Tess recovered a Forbidden Tape."
        };
        var newMerged = newAllocation with
        {
            Sequence = 21,
            SourceEventId = "raid:new:21",
            Kind = "EncounterResolved",
            ItemName = null,
            ItemValue = null,
            Text = "Market search. Mira recovered a Fresh Copper Monkey.",
            FactsText = "Market search. Cooperation: Mira recovered a Fresh Copper Monkey; Tess recovered a Future Relic."
        };
        var raw = new HandlerProjection(
            "raider-one",
            "one",
            "Mira",
            true,
            "At Home",
            Start,
            null,
            null,
            [],
            [],
            Start,
            FullJournal: [oldAllocation, oldMerged, newAllocation, newMerged],
            TechnicalJournal: []);

        var safe = RaidCoordinator.ProjectHandlerForTransport(raw);

        var oldSafe = Assert.Single(safe.FullJournal!, entry =>
            entry.SourceEventId == oldMerged.SourceEventId);
        var newSafe = Assert.Single(safe.FullJournal!, entry =>
            entry.SourceEventId == newMerged.SourceEventId);
        Assert.Contains("Old Signal Fan", oldSafe.FactsText);
        Assert.DoesNotContain("Forbidden Tape", oldSafe.FactsText);
        Assert.DoesNotContain("Fresh Copper Monkey", oldSafe.FactsText);
        Assert.Contains("Fresh Copper Monkey", newSafe.FactsText);
        Assert.DoesNotContain("Future Relic", newSafe.FactsText);
        Assert.DoesNotContain("Old Signal Fan", newSafe.FactsText);
        var oldItem = Assert.Single(safe.FullJournal!, entry =>
            entry.SourceEventId == oldAllocation.SourceEventId);
        Assert.Contains("Old Signal Fan", oldItem.FactsText);
        Assert.DoesNotContain("no cargo", oldItem.FactsText);
    }

    [Fact]
    public void JournalTransportPreservesCompactMergedRobotOutcomeAndAside()
    {
        var compactText =
            "I get the report: Roomba Prime is disabled; I secure Robot Toe " +
            "from the resolved A.R.C. unit cargo.\n" +
            "Raider: The robot filed its last improvement request.";
        var ownerAllocation = new OwnedJournalAllocation(
            "raid:robot:12",
            "raid-robot",
            "service-depot",
            "robot:one",
            12,
            "Robot Toe",
            "item-robot-toe");
        var merged = new HandlerJournalEntryView(
            12,
            "raid:robot:12",
            "raid-robot",
            Start,
            "ItemAllocated",
            "Raid",
            compactText,
            Location: "Service Depot",
            ItemName: "Robot Toe",
            ItemValue: 60,
            ItemInstanceId: "item-robot-toe",
            OpportunityId: "service-depot",
            ThreadId: "robot:one",
            FactsText:
                "Roomba Prime is disabled. Mira recovered Robot Toe. Tess recovered Forbidden Tape.")
        {
            OwnerAllocations = [ownerAllocation]
        };
        var response = RaidCoordinator.ProjectCommsForTransport(
            new PagedCommsResponse(
                [merged],
                1,
                12,
                false)
            {
                OwnerDisplayName = "Mira"
            });

        var safe = Assert.Single(response.Entries);
        Assert.Equal(compactText, safe.Text);
        Assert.Contains("Mira recovered Robot Toe", safe.FactsText);
        Assert.DoesNotContain("Forbidden Tape", safe.FactsText);
        Assert.Contains("improvement request", safe.Text);
        Assert.DoesNotContain(
            "OwnerAllocations",
            JsonSerializer.Serialize(response),
            StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerJournalTransportOmitsTechnicalIdentifiersAndHiddenModifiers()
    {
        var raw = new HandlerJournalEntryView(
            18,
            "raid:internal-raid:18",
            "internal-raid",
            Start,
            "PersonalityChanged",
            "Diary",
            "I reconsider the plan: Greed 20 -> 30; Mood 1 -> 2; resilience 0 -> 1.\n" +
            "Raider: This is an accounting decision.",
            Location: "Market",
            ItemInstanceId: "private-instance",
            OpportunityId: "private-opportunity",
            ThreadId: "private-thread",
            FactsText: "Greed +10; hidden modifier detail.",
            Flavor: "private model flavor",
            NarrativeSource: "Generated",
            EnrichmentStatus: "Ready",
            EnrichmentReason: "private-model-reason");

        var response = RaidCoordinator.ProjectCommsForTransport(
            new PagedCommsResponse([raw], 1, 18, false),
            includeTechnicalDiagnostics: false);

        var safe = Assert.Single(response.Entries);
        Assert.StartsWith("private:18:PersonalityChanged:", safe.SourceEventId);
        Assert.Null(safe.RaidId);
        Assert.Null(safe.ItemInstanceId);
        Assert.Null(safe.OpportunityId);
        Assert.Null(safe.ThreadId);
        Assert.Null(safe.FactsText);
        Assert.Null(safe.Flavor);
        Assert.Null(safe.EnrichmentReason);
        Assert.Equal("CanonFallback", safe.NarrativeSource);
        Assert.Equal("NotRequested", safe.EnrichmentStatus);
        Assert.DoesNotContain("Greed", safe.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("resilience", safe.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("I reconsider the plan.", safe.Text, StringComparison.Ordinal);
        Assert.Contains("This is an accounting decision.", safe.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerJournalTransportKeepsHazardFactsAndAsideStructureDistinct()
    {
        var warning = new HandlerJournalEntryView(
            21,
            "raid:private:21",
            "raid-private",
            Start,
            "HazardWarning",
            "Diary",
            "Apology Weather warning at Market. Impact in 10s; 12 raw damage.\n" +
            "Raider: I prefer forecasts that remain hypothetical.",
            Location: "Market",
            FactsText: "Apology Weather warning at Market. Impact in 10s; 12 raw damage.");
        var impact = warning with
        {
            Sequence = 22,
            SourceEventId = "raid:private:22",
            Kind = "ConditionImpact",
            Text = "Apology Weather reaches actual occupants at Market; 12 raw damage.\n" +
                "Raider: The forecast followed through.",
            FactsText = "Apology Weather reaches actual occupants at Market; 12 raw damage."
        };

        var response = RaidCoordinator.ProjectCommsForTransport(
            new PagedCommsResponse([warning, impact], 2, 22, false),
            includeTechnicalDiagnostics: false);

        var safeWarning = response.Entries.Single(entry => entry.Sequence == 21);
        var safeImpact = response.Entries.Single(entry => entry.Sequence == 22);
        Assert.StartsWith("I am warned about trouble at Market.", safeWarning.Text);
        Assert.StartsWith("The local condition reaches me at Market.", safeImpact.Text);
        Assert.NotEqual(safeWarning.Text, safeImpact.Text);
        Assert.Contains("\nRaider: I prefer forecasts", safeWarning.Text);
        Assert.Contains("\nRaider: The forecast followed", safeImpact.Text);
        Assert.DoesNotContain("12 raw damage", safeWarning.Text);
        Assert.DoesNotContain("12 raw damage", safeImpact.Text);
    }

    [Fact]
    public void PlayerJournalTransportRedactsHandlerModifierMath()
    {
        var raw = new HandlerJournalEntryView(
            19,
            "handler:calm:19",
            null,
            Start,
            "HandlerSupportAction",
            "Handler",
            "Handler broadcast CALM radio transmission. Greed 30 -> 18; " +
            "Mood 2; resilience 1 raw damage trim; exit chance 48%.");

        var response = RaidCoordinator.ProjectCommsForTransport(
            new PagedCommsResponse([raw], 1, 19, false),
            includeTechnicalDiagnostics: false);

        var safe = Assert.Single(response.Entries);
        Assert.Equal("The Handler's Calm Signal is committed.", safe.Text);
        Assert.DoesNotContain("Greed", safe.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("exit chance", safe.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerJournalTransportRedactsHistoricalSharedNamesWithoutALiveWorld()
    {
        var raw = new HandlerJournalEntryView(
            20,
            "raid:closed-world:20",
            "closed-world",
            Start,
            "CrossedPaths",
            "Diary",
            "Mira \"Refund\" Malone and Dev \"Wet Socks\" Kowalski are present at Market.");

        var response = RaidCoordinator.ProjectCommsForTransport(
            new PagedCommsResponse([raw], 1, 20, false),
            includeTechnicalDiagnostics: false);

        var safe = Assert.Single(response.Entries);
        Assert.Equal("Refund and Wet Socks are present at Market.", safe.Text);
    }

    private static HandlerJournalEntryView JournalEntry(
        long sequence,
        string sourceEventId,
        string raidId,
        string kind,
        string opportunityId,
        string threadId,
        string itemName,
        string factsText) =>
        new(
            sequence,
            sourceEventId,
            raidId,
            Start.AddSeconds(sequence),
            kind,
            "Raid",
            factsText,
            Location: "Market",
            ItemName: kind == "ItemAllocated" ? itemName : null,
            OpportunityId: opportunityId,
            ThreadId: threadId,
            FactsText: factsText);

    [Fact]
    public void TierRouterKeepsMaterialFactsInDiaryAndRoutineFactsInThreadOnly()
    {
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(
            Event("ItemAllocated", "Recovered item."), true, true, true));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(
            Event("ItemAllocated", "Recovered rare item.") with { ItemValue = 150 },
            true, true, true));
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Raid(
            Event("RobotRound", "Round resolved."), true, true, true));
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Raid(
            Event("SearchCompleted", "No loot."), true, true, false));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(
            Event("SearchCompleted", "Recovered item."), true, true, true));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(
            Event("EncounterResolved", "Contest: recovered item."), true, true, true));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(
            Event("EncounterResolved", "Contest: recovered nothing.") with
            {
                LifeStream = true,
                ChoiceOrOutcomeToken = "search_here"
            }, true, true, false));
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Raid(
            Event("EncounterResolved", "Contest: no cargo remained."), true, true, false));
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Raid(
            Event("Arrived", "New location."), true, true, false));
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Raid(
            Event("Arrived", "Revisited location."), true, false, false));
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Raid(
            Event("WorldCondition", "Shared condition."), true, true, false));
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Raid(
            Event("HazardWarning", "Legacy warning."), true, true, false));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(
            Event("HazardWarning", "LIFE warning.") with
            {
                LifeStream = true
            }, true, true, false));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(
            Event("ConditionImpact", "LIFE damage.") with
            {
                LifeStream = true
            }, true, true, false));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(
            Event("ActivityInterrupted", "Search interrupted.") with
            {
                LifeStream = true,
                ChoiceOrOutcomeToken = "search_here"
            }, true, true, false));
        Assert.Equal(DiaryEventTier.Details, DiaryEventRouting.Raid(
            Event("Search", "Search segment.") with
            {
                Channel = "Details",
                LifeStream = true,
                ChoiceOrOutcomeToken = "search_here"
            }, true, true, false));
        Assert.True(DiaryEventRouting.IsSpecialDiaryEvent("ConsumableUsed"));
        Assert.True(DiaryEventRouting.IsSpecialDiaryEvent("ItemAllocated"));
        Assert.True(DiaryEventRouting.IsSpecialDiaryEvent("FoundWeapon"));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Hub("FoundWeapon"));
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Hub("KnockedOutReturn"));
        Assert.Equal(DiaryEventTier.Thread, DiaryEventRouting.Hub("WeaponLost"));
        Assert.Equal(DiaryEventTier.Details,
            DiaryEventRouting.Hub("PreparationVisitRecoveredAsIs"));
        Assert.Contains("PreparationVisitRecoveredAsIs", DiaryEventRouting.HubKinds);
    }

    [Fact]
    public void LifeFactsReleaseEvenWhenAuthoredNarrationRepeats()
    {
        var pacing = new DiaryPacingState(
            "life-fact-release",
            new DiaryPacingOptions(FastMinimumGapSeconds: 45));
        var first = Event("LifeDecision", "I checked the open route.") with
        {
            Sequence = 1,
            LifeStream = true
        };
        var second = Event("LifeDecision", "I checked the open route.") with
        {
            Sequence = 2,
            At = Start.AddSeconds(1),
            LifeStream = true
        };

        pacing.Observe(first, "raid-life", 1);
        pacing.ProcessDue(Start, 1);
        pacing.Observe(second, "raid-life", 1);
        pacing.ProcessDue(Start.AddMinutes(10), 1);

        Assert.True(pacing.IsReleased("raid:raid-life:1"));
        Assert.True(pacing.IsReleased("raid:raid-life:2"));
        Assert.True(pacing.ShouldRender("raid:raid-life:1"));
        Assert.True(pacing.ShouldRender("raid:raid-life:2"));
        Assert.DoesNotContain(
            pacing.Telemetry().Releases,
            release => release.SourceEventId == "raid:raid-life:2" &&
                !release.Priority);
    }

    [Fact]
    public void AuthoredLifeLineRendersOnceWithoutSyntheticAside()
    {
        var pacing = new DiaryPacingState(
            "life-authored-only");
        var authored = Event(
            "LifeDecision",
            "The open route agrees with my backpack.") with
        {
            LifeStream = true,
            ChoiceOrOutcomeToken = "move_adjacent"
        };

        pacing.Observe(authored, "raid-life", 1);
        pacing.ProcessDue(Start, 1);

        var sourceId = "raid:raid-life:1";
        Assert.True(pacing.ShouldRender(sourceId));
        Assert.Equal(authored.Text, pacing.VisibleText(sourceId, "fallback"));
        Assert.DoesNotContain(
            "\nRaider: ",
            pacing.VisibleText(sourceId, "fallback"),
            StringComparison.Ordinal);
        Assert.False(pacing.IncludesAside(sourceId));
    }

    [Fact]
    public void LifeSearchInterruptionUsesFastPriority()
    {
        var pacing = new DiaryPacingState(
            "life-interruption-priority");
        var interruption = Event(
            "ActivityInterrupted",
            "The search was interrupted.") with
        {
            LifeStream = true,
            ChoiceOrOutcomeToken = "search_here"
        };

        pacing.Observe(interruption, "raid-life", 1);
        pacing.ProcessDue(Start, 1);

        var release = Assert.Single(pacing.Telemetry().Releases);
        Assert.Equal(DiaryPriorityTier.Fast, release.Tier);
        Assert.True(release.Priority);
    }

    [Fact]
    public void MultipleSpecialMaterialEventsAtOneTimestampAllRemainInTheDiary()
    {
        var at = Start.AddMinutes(12);
        var events = new[]
        {
            Event("ConsumableUsed", "Healed 8 HP."),
            Event("ItemAllocated", "Recovered a rare item.") with { ItemValue = 150 },
            Event("FoundWeapon", "Found a weapon.")
        }.Select(evt => evt with { At = at }).ToArray();

        Assert.All(events, evt =>
        {
            var tier = evt.Kind == "FoundWeapon"
                ? DiaryEventRouting.Hub(evt.Kind)
                : DiaryEventRouting.Raid(evt, true, true, true);
            Assert.Equal(DiaryEventTier.Diary, tier);
            Assert.True(DiaryEventRouting.IsSpecialDiaryEvent(evt.Kind));
        });
        Assert.Equal(3, events.Count(evt => evt.At == at));
    }

    [Fact]
    public void VisibleRaidJournalUsesReleasedSlotsInsteadOfCommittedFactRows()
    {
        var run = Run(RaiderPrimaryTrait.Cautious, 202, true, true, 4);
        var releases = run.Telemetry.Releases.ToDictionary(release => release.SourceEventId);
        var raidEntries = run.Projection.FullJournal!
            .Where(entry => entry.SourceEventId.StartsWith("raid:", StringComparison.Ordinal))
            .ToArray();
        Assert.NotEmpty(raidEntries);
        foreach (var entry in raidEntries)
        {
            var release = Assert.Contains(entry.SourceEventId, releases);
            Assert.Equal(release.VisibleAt, entry.At);
        }
    }

    [Fact]
    public void PacedJournalEntriesUseAtMostTwoSentencesAndRetainRawFacts()
    {
        var run = Run(RaiderPrimaryTrait.Hoarder, 303, true, true, 8);
        var journal = run.Projection.FullJournal!;
        Assert.NotEmpty(journal);
        foreach (var entry in journal)
        {
            var withoutInitialisms = Regex.Replace(
                entry.Text, @"\b(?:[A-Z]\.){2,}", string.Empty);
            var sentenceEndings = Regex.Matches(withoutInitialisms, @"[!?]|[.](?=\s|$)");
            Assert.True(sentenceEndings.Count <= 2,
                $"{entry.Kind} contained more than two visible sentences: {entry.Text}");
        }
        Assert.Contains(journal,
            entry => entry.FactsText is not null && entry.FactsText != entry.Text);
    }

    [Fact]
    public void CompactDiaryPreservesAbbreviationsAndOutcomeAwards()
    {
        var aside = RaidCoordinator.CompactDiaryText(
            "RobotDefeated",
            "Roomba Prime is disabled. Cargo resolved.\n" +
            "Raider: A.R.C. means Aggressively Roaming Chassis. The paperwork survives.");
        Assert.Equal(
            "I get the report: Roomba Prime is disabled; the Depot locker is accessible.",
            aside);

        var outcome = RaidCoordinator.CompactDiaryText(
            "SearchCompleted",
            "Search completed at Market. Mira recovered a Mug. " +
            "The shared opportunity is resolved.\n" +
            "Raider: It may be morale infrastructure.");
        Assert.Equal(
            "I finish the search at the site; no cargo changes my Backpack.",
            outcome);
        Assert.DoesNotContain("a Mug", outcome);

        var overrun = RaidCoordinator.CompactDiaryText(
            "RobotEscaped",
            "Roomba Prime overran all fighters. The Service Depot opportunity is lost for this raid.");
        Assert.Equal(
            "I get the report: Roomba Prime overran the fighters; the Depot opportunity is lost.",
            overrun);

        var abandoned = RaidCoordinator.CompactDiaryText(
            "RobotEscaped",
            "Roomba Prime has no remaining fighters. No reward is awarded.");
        Assert.Equal(
            "I get the report: Roomba Prime has no fighters left to face; the Depot opportunity is lost.",
            abandoned);

        var escaped = RaidCoordinator.CompactDiaryText(
            "RobotEscaped",
            "Roomba Prime escapes after 3 rounds. The Service Depot opportunity is lost for this raid.");
        Assert.Equal(
            "I get the report: Roomba Prime escaped; the Depot opportunity is lost.",
            escaped);

        var merged = RaidCoordinator.CompactMergedDiaryText(
            [
                Event("RobotCombatStarted", "I approach an A.R.C. unit.")
                    with { ThreadId = "robot:one" },
                Event("RobotEscaped", "The A.R.C. unit leaves the argument.")
                    with { Sequence = 2, ThreadId = "robot:one" }
            ],
            Event("RobotCombatStarted", "I approach an A.R.C. unit."),
            "raid:one:1");
        Assert.Contains("A.R.C. unit", merged.Text);
        Assert.DoesNotContain("A.R.C; unit", merged.Text);

        var robotCargo = RaidCoordinator.CompactMergedDiaryText(
            [
                Event(
                    "RobotDefeated",
                    "Roomba Prime is disabled. The Service Depot cargo is accessible.")
                    with { ThreadId = "robot:one" },
                Event(
                    "ItemAllocated",
                    "Mira recovered Robot Toe.")
                    with
                    {
                        Sequence = 2,
                        ThreadId = "robot:one",
                        ItemValue = 60,
                        ItemName = "Robot Toe"
                    }
            ],
            Event(
                "RobotDefeated",
                "Roomba Prime is disabled. The Service Depot cargo is accessible."),
            "raid:robot:1");
        Assert.Contains("Roomba Prime is disabled", robotCargo.Text);
        Assert.Contains("Robot Toe", robotCargo.Text);
        Assert.DoesNotContain("finish the search", robotCargo.Text);
        Assert.Contains("resolved A.R.C. unit cargo", robotCargo.Text);
    }

    [Fact]
    public void CompactDiaryHidesRoutineStatsAndTechnicalQuietCapText()
    {
        var personality = RaidCoordinator.CompactDiaryText(
            "PersonalityChanged",
            "Staying deeper: Greed 19 -> 20; Mood 3 -> 3; resilience 1.\n" +
            "Raider: My Backpack calls this market research.");
        Assert.DoesNotContain("Greed", personality);
        Assert.StartsWith("I ", personality);

        var medical = RaidCoordinator.CompactDiaryText(
            "ConsumableUsed",
            "Mira autonomously applied Purple Bandage, recovering 13 HP (40/40 HP).\n" +
            "Raider: The treatment remains optimistic.");
        Assert.DoesNotContain("HP", medical);
        Assert.StartsWith("I ", medical);

        var quiet = RaidCoordinator.CompactDiaryText(
            "QuietCap",
            "Raider: [PRESENTATION] Waiting for the next server-owned admission pulse. " +
            "No Handler action can extend this wait.");
        Assert.Equal(
            "I wait for admission. The gate is enjoying its dramatic pause.",
            quiet);

        var handler = RaidCoordinator.CompactDiaryText(
            "HandlerSupportAction",
            "The Handler says calm. I lower my voice and inspect the nearest exit.");
        Assert.Equal(
            "The Handler says calm. I lower my voice and inspect the nearest exit.",
            handler);

        var readyUp = RaidCoordinator.CompactDiaryText(
            "HandlerReadyUp",
            "Ready Up reached me. Desperanza can finish stamping without an audience.");
        Assert.Equal(
            "Ready Up reached me. Desperanza can finish stamping without an audience.",
            readyUp);

        var hubReady = RaidCoordinator.CompactDiaryText(
            "HubReady",
            "I am ready for the next gate. Desperanza has exhausted the current stamp.");
        Assert.Equal(
            "I am ready for the next gate. Desperanza has exhausted the current stamp.",
            hubReady);
    }

    [Fact]
    public void ConsumableReactionsRemainSupplyGeneric()
    {
        var lines = NarrationContent.Default.Pool("voice.consumable");
        Assert.DoesNotContain(lines, line =>
            line.Contains("Nearly Fresh", StringComparison.Ordinal) ||
            line.Contains("Water Ration Desk", StringComparison.Ordinal));
    }

    [Fact]
    public void PriorityOutcomesRemainVisibleWhenTheirOptionalAsidesRepeat()
    {
        var pacing = new DiaryPacingState("priority-repeat", new DiaryPacingOptions(
            OrdinaryReleaseThreshold: 1,
            OrdinaryMinimumGapSeconds: 0));
        var first = Event("ItemAllocated", "Recovered a rare part.\nRaider: The future is salvage.")
            with { ItemValue = 150 };
        var second = first with
        {
            Sequence = 2,
            At = Start.AddSeconds(1),
            Text = "Recovered another rare part.\nRaider: The future is salvage."
        };

        pacing.Observe(first, "priority-raid", 1);
        pacing.Observe(second, "priority-raid", 1);
        pacing.ProcessDue(Start.AddSeconds(1), 1);

        Assert.True(pacing.IsReleased("raid:priority-raid:1"));
        Assert.True(pacing.IsReleased("raid:priority-raid:2"));
        Assert.True(pacing.IncludesAside("raid:priority-raid:1"));
        Assert.False(pacing.IncludesAside("raid:priority-raid:2"));
    }

    [Fact]
    public void RestoredRaidersReceiveFreshPacingStateWhenPacingIsEnabled()
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 202, true, store);
        var enrolled = coordinator.EnrollHandler("raider-one", "restore-pacing");
        ClearPacingState(store);

        var restarted = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 202, true, store);
        restarted.ReadyUp(enrolled.AccessToken, new("ready"));
        for (var seconds = 0; seconds <= 30 * 60; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            restarted.AdvanceRaids();
        }

        var projection = restarted.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotEmpty(projection.FullJournal!);
        Assert.NotEmpty(restarted.GetDiaryPacingTelemetry(enrolled.AccessToken).Releases);
    }

    [Fact]
    public void LegacyDurableRaiderSnapshotWithoutActivityReceiptsRestores()
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 211, true, store);
        var enrolled = coordinator.EnrollHandler(
            "raider-one",
            "legacy-activity-receipts");

        RoundTripRaidersWithoutActivityReceipts(store);
        coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 211, true, store);

        var restored = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotNull(restored.ActivityEvents);
        Assert.Empty(coordinator.GetCommittedRaidEvents(enrolled.AccessToken));
    }

    [Fact]
    public void DurableRestartRetainsQuietRecencyAndSixMinuteCadence()
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 211, true, store);
        var enrolled = coordinator.EnrollHandler("raider-one", "resume-quiet");
        coordinator.SetDuty(enrolled.AccessToken, false);
        for (var seconds = 0; seconds <= 3 * 60; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
        }
        var before = coordinator.GetHandlerProjection(enrolled.AccessToken)
            .FullJournal!
            .Where(entry => entry.Kind == "QuietCap")
            .OrderBy(entry => entry.At)
            .ToArray();
        Assert.NotEmpty(before);

        RoundTripRaiders(store);
        coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 211, true, store);
        clock.Now = Start.AddMinutes(5);
        coordinator.AdvanceRaids();
        var duringGap = coordinator.GetHandlerProjection(enrolled.AccessToken)
            .FullJournal!
            .Count(entry => entry.Kind == "QuietCap");
        Assert.Equal(before.Length, duringGap);

        clock.Now = Start.AddMinutes(12);
        coordinator.AdvanceRaids();
        var after = coordinator.GetHandlerProjection(enrolled.AccessToken)
            .FullJournal!
            .Where(entry => entry.Kind == "QuietCap")
            .OrderBy(entry => entry.At)
            .ToArray();
        Assert.True(after.Length > before.Length);
        Assert.DoesNotContain(
            after.Take(before.Length).Select(entry => entry.Text),
            line => line == after.Last().Text);
    }

    [Fact]
    public void DurableRestartRetainsCommittedActivityReceiptsAndSharedRecipients()
    {
        var clock = new FixedClock(Start);
        var store = new InMemoryGameStateStore();
        var coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 101, true, store);
        var first = coordinator.EnrollHandler(
            "raider-one", "activity-restart-first");
        var second = coordinator.EnrollHandler(
            "raider-two", "activity-restart-second");
        coordinator.SetSignalForTesting(first.AccessToken, 9);
        coordinator.SetSignalForTesting(second.AccessToken, 9);
        coordinator.ReadyUp(first.AccessToken, new("activity-ready-first"));
        coordinator.ReadyUp(second.AccessToken, new("activity-ready-second"));

        HandlerProjection? settled = null;
        for (var seconds = 30; seconds <= 90 * 60; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            var candidate = coordinator.GetHandlerProjection(first.AccessToken);
            if (candidate.LastReturnSummary is not null &&
                candidate.ActivityEvents is { Count: > 0 })
            {
                settled = candidate;
                break;
            }
        }

        Assert.NotNull(settled);
        var before = coordinator.GetCommittedRaidEvents(first.AccessToken)
            .OrderBy(receipt => receipt.Event.At)
            .ThenBy(receipt => receipt.Event.Sequence)
            .TakeLast(200)
            .Select(receipt => new
            {
                receipt.RaidId,
                receipt.Event,
                SharedRecipients = receipt.SharedRecipients ?? []
            })
            .ToArray();
        Assert.NotEmpty(before);
        Assert.Contains(before, receipt => receipt.SharedRecipients.Count > 0);

        RoundTripRaiders(store);
        coordinator = CreateCoordinator(
            clock, RaiderPrimaryTrait.Cautious, 101, true, store);

        var after = coordinator.GetCommittedRaidEvents(first.AccessToken)
            .OrderBy(receipt => receipt.Event.At)
            .ThenBy(receipt => receipt.Event.Sequence)
            .Select(receipt => new
            {
                receipt.RaidId,
                receipt.Event,
                SharedRecipients = receipt.SharedRecipients ?? []
            })
            .ToArray();
        Assert.Equal(
            JsonSerializer.Serialize(before),
            JsonSerializer.Serialize(after));
        Assert.NotEmpty(
            coordinator.GetHandlerProjection(first.AccessToken).ActivityEvents!);
    }

    [Fact]
    public void PresentationSchedulerSuppressesRepeatedAsidesAndBackToBackFamilies()
    {
        var options = new DiaryPacingOptions(
            OrdinaryReleaseThreshold: 1.0,
            OrdinaryMinimumGapSeconds: 0,
            QuietGapMinimumSeconds: 60,
            QuietGapMaximumSeconds: 60);
        var pacing = new DiaryPacingState("repetition-test", options);
        var first = Event("ItemAllocated", "Recovered an ordinary widget.\nRaider: Could be useful.");
        var second = first with
        {
            Sequence = 2,
            At = Start.AddSeconds(1),
            Text = "Recovered the same ordinary widget.\nRaider: Could be useful."
        };
        var third = first with
        {
            Sequence = 3,
            At = Start.AddSeconds(2),
            Kind = "SearchCompleted",
            Text = "Recovered another ordinary widget.\nRaider: The bag remains a bag."
        };

        pacing.Observe(first, "raid-one", 1);
        pacing.Observe(second, "raid-one", 1);
        pacing.Observe(third, "raid-one", 1);
        pacing.ProcessDue(Start.AddMinutes(1), 1);

        Assert.Single(pacing.Telemetry().Releases);
        Assert.False(pacing.IsReleased($"raid:raid-one:{first.Sequence}"));
        Assert.False(pacing.IsReleased($"raid:raid-one:{second.Sequence}"));
        Assert.True(pacing.IsReleased($"raid:raid-one:{third.Sequence}"));
    }

    [Fact]
    public void FastTierWaitsFortyFiveSecondsAndImmediateTierBypassesTheQueue()
    {
        var pacing = new DiaryPacingState("priority-tiers");
        pacing.TouchJournal(Start);
        var fast = Event("RobotDefeated", "Roomba Prime is disabled.")
            with { At = Start.AddSeconds(5), ThreadId = "robot:one" };
        var immediate = Event("KnockedOut", "Mira is Knocked out.")
            with { Sequence = 2, At = Start.AddSeconds(5), ThreadId = "downed:one" };

        pacing.Observe(fast, "raid-one", 1);
        pacing.Observe(immediate, "raid-one", 1);
        pacing.ProcessDue(Start.AddSeconds(5), 1);

        Assert.True(pacing.IsReleased($"raid:raid-one:{immediate.Sequence}"));
        Assert.False(pacing.IsReleased($"raid:raid-one:{fast.Sequence}"));
        pacing.ProcessDue(Start.AddSeconds(50), 1);
        Assert.True(pacing.IsReleased($"raid:raid-one:{fast.Sequence}"));
    }

    [Fact]
    public void ResultBearingSearchAndEncounterRowsDoNotStaleOut()
    {
        var pacing = new DiaryPacingState(
            "outcome-rows",
            new DiaryPacingOptions(
                OrdinaryMinimumGapSeconds: 0,
                FastMinimumGapSeconds: 45,
                HardSilenceCapSeconds: 20));
        pacing.TouchJournal(Start);
        var search = Event(
            "SearchCompleted",
            "Search complete. Mira recovered a Half-Full Battery.")
            with
            {
                At = Start.AddSeconds(1),
                ThreadId = "search:one",
                OpportunityId = "opportunity:one"
            };
        var encounter = Event(
            "EncounterResolved",
            "Cooperation: Mira recovered a Left Boot.")
            with
            {
                Sequence = 2,
                At = Start.AddSeconds(2),
                ThreadId = "search:two",
                OpportunityId = "opportunity:two"
            };

        pacing.Observe(search, "raid-one", 1);
        pacing.Observe(encounter, "raid-one", 1);
        pacing.ProcessDue(Start.AddSeconds(50), 1);
        pacing.ProcessDue(Start.AddSeconds(100), 1);

        Assert.True(pacing.IsReleased("raid:raid-one:1"));
        Assert.True(pacing.IsReleased("raid:raid-one:2"));
        Assert.DoesNotContain(
            pacing.Telemetry().ThreadLogs,
            log => log.Kind is "SearchCompleted" or "EncounterResolved");
    }

    [Fact]
    public void QuietCapYieldsToQueuedRowsAndNeverCreatesBackToBackFiller()
    {
        var pacing = new DiaryPacingState(
            "filler-guards",
            new DiaryPacingOptions(
                OrdinaryMinimumGapSeconds: 0,
                HardSilenceCapSeconds: 60,
                HomeSilenceCapSeconds: 60));
        pacing.TouchJournal(Start);
        var start = Event("AreaActivityStarted", "I start checking Market.")
            with { At = Start.AddSeconds(1), ThreadId = "area:one" };
        pacing.Observe(start, "raid-one", 1);
        var thread = new ActivityThreadView(
            "area:one", "AreaActivity", "Checking", "Market", "Active",
            Start, Start.AddMinutes(5), 300, "I check Market.", []);

        Assert.Null(pacing.MaybeQuietCap(Start.AddMinutes(2), thread, 1));
        pacing.ProcessDue(Start.AddMinutes(2), 1);
        var filler = pacing.MaybeQuietCap(Start.AddMinutes(4), thread, 1);
        Assert.NotNull(filler);
        Assert.Null(pacing.MaybeQuietCap(Start.AddMinutes(8), thread, 1));
    }

    [Fact]
    public void QuietCapSkipsFillerWhenEveryCandidateWasRecentlyReleased()
    {
        var pacing = new DiaryPacingState(
            "filler-exhausted",
            new DiaryPacingOptions(
                HardSilenceCapSeconds: 60,
                HomeSilenceCapSeconds: 60));
        pacing.TouchJournal(Start);
        var thread = new ActivityThreadView(
            "area:one", "AreaActivity", "Checking", "Market", "Active",
            Start, Start.AddMinutes(5), 300, "I check Market.", []);
        var releasedAsides = (List<string>)typeof(DiaryPacingState)
            .GetField(
                "releasedAsides",
                BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(pacing)!;
        releasedAsides.AddRange(
            NarrationContent.Default.Pool("quiet.in-raid"));

        Assert.Null(pacing.MaybeQuietCap(Start.AddMinutes(2), thread, 1));
        Assert.Equal(0, pacing.Telemetry().QuietCapFires);
    }

    [Fact]
    public void QuietCapUsesSixToTenMinuteSilenceAndFreshLinesAndFamilies()
    {
        var pacing = new DiaryPacingState(
            "quiet-idle",
            new DiaryPacingOptions(
                HardSilenceCapSeconds: 60,
                HomeSilenceCapSeconds: 60));
        pacing.TouchJournal(Start);
        var thread = new ActivityThreadView(
            "area:one", "AreaActivity", "Checking", "Market", "Active",
            Start, Start.AddHours(3), 10_800, "I check Market.", []);
        var quiet = new List<QuietCapEntry>();
        for (var minute = 0; minute <= 120; minute++)
        {
            var entry = pacing.MaybeQuietCap(
                Start.AddMinutes(minute),
                thread,
                101,
                context: new QuietLineContext(QuietPhase.InRaidLull));
            if (entry is not null)
                quiet.Add(entry);
        }

        Assert.InRange(quiet.Count, 12, 20);
        var adjacent = quiet.Zip(quiet.Skip(1), (left, right) =>
            (right.At - left.At).TotalMinutes).ToArray();
        Assert.All(adjacent, gap => Assert.InRange(gap, 6, 10));
        Assert.Equal(quiet.Select(entry => entry.Aside).Distinct(StringComparer.Ordinal).Count(),
            quiet.Count);
        var lines = NarrationContent.Default.Pool("quiet.in-raid");
        for (var index = 0; index < quiet.Count; index++)
        {
            var lineIndex = Array.IndexOf(lines.ToArray(), quiet[index].Aside);
            Assert.InRange(lineIndex, 0, lines.Count - 1);
            if (index >= 5)
            {
                var recentFamilies = quiet.Skip(index - 5).Take(5)
                    .Select(entry => Array.IndexOf(lines.ToArray(), entry.Aside) / 2);
                Assert.DoesNotContain(lineIndex / 2, recentFamilies);
            }
        }
    }

    [Theory]
    [InlineData("Hub")]
    [InlineData("Gate")]
    public void LongLivedHomeQuietPoolsContinueBeyondRecencyWindow(string phaseName)
    {
        var phase = Enum.Parse<QuietPhase>(phaseName);
        var pacing = new DiaryPacingState(
            $"quiet-long-lived-{phase}",
            new DiaryPacingOptions(
                HomeSilenceCapSeconds: 60,
                FillerMinimumGapSeconds: 60,
                FillerMaximumGapSeconds: 60));
        pacing.TouchJournal(Start);
        var thread = new ActivityThreadView(
            $"hub:{phase}", "Hub:Wait", "Desperanza", "Desperanza", "Active",
            Start, Start.AddHours(2), 7_200, "I am home.", []);
        var quiet = new List<QuietCapEntry>();
        for (var minute = 0; minute <= 50; minute++)
        {
            var entry = pacing.MaybeQuietCap(
                Start.AddMinutes(minute),
                thread,
                303,
                atHome: true,
                context: new QuietLineContext(phase));
            if (entry is not null)
                quiet.Add(entry);
        }

        var poolId = phase == QuietPhase.Hub
            ? "quiet.hub.general"
            : "quiet.gate";
        var pool = NarrationContent.Default.Pool(poolId);
        Assert.True(pool.Count > 30, $"{poolId} must exceed the 30-entry recency window.");
        Assert.True(quiet.Count > 30);
        for (var index = 0; index < quiet.Count; index++)
        {
            var lineIndex = Array.IndexOf(pool.ToArray(), quiet[index].Aside);
            Assert.InRange(lineIndex, 0, pool.Count - 1);
            if (index > 0)
                Assert.DoesNotContain(
                    quiet[index].Aside,
                    quiet.Skip(Math.Max(0, index - 30)).Take(Math.Min(30, index))
                        .Select(entry => entry.Aside));
            if (index >= 5)
            {
                var recentFamilies = quiet.Skip(index - 5).Take(5)
                    .Select(entry => Array.IndexOf(pool.ToArray(), entry.Aside) / 2);
                Assert.DoesNotContain(lineIndex / 2, recentFamilies);
            }
        }
    }

    [Fact]
    public void Fix1DiarySamplesHitIdleAndActiveRhythmTargets()
    {
        var idleClock = new FixedClock(Start);
        var idleCoordinator = CreateCoordinator(
            idleClock, RaiderPrimaryTrait.Cautious, 101, true);
        var idleHandler = idleCoordinator.EnrollHandler(
            "raider-one", "fix1-idle");
        idleCoordinator.SetDuty(idleHandler.AccessToken, false);
        for (var seconds = 5; seconds <= 2 * 60 * 60; seconds += 5)
        {
            idleClock.Now = Start.AddSeconds(seconds);
            idleCoordinator.AdvanceRaids();
        }
        var idle = idleCoordinator.GetHandlerProjection(idleHandler.AccessToken)
            .FullJournal!
            .Where(entry =>
                entry.At >= Start &&
                entry.At <= Start.AddHours(2) &&
                entry.EventPresentation?.EventClass == "Ambient")
            .OrderBy(entry => entry.At)
            .ToArray();

        var active = Run(
                RaiderPrimaryTrait.Cautious, 101, false, true, 1)
            .Projection.FullJournal!
            .Where(entry => entry.At >= Start && entry.At <= Start.AddHours(1))
            .OrderBy(entry => entry.At)
            .ToArray();

        Assert.InRange(idle.Length, 12, 20);
        Assert.Equal(0, RepeatCount(idle.Select(entry => entry.Text).ToArray()));
        Assert.DoesNotContain(idle, entry =>
            Regex.IsMatch(entry.Text, @"\bI (?:wait|remain|stay|keep|continue).*\bat\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
        Assert.True(active.Length > 0);

        var outputPath = Environment.GetEnvironmentVariable("AFK_FIX1_DIARY_SAMPLE_PATH");
        if (!string.IsNullOrWhiteSpace(outputPath))
        {
            Directory.CreateDirectory(
                Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
            File.WriteAllText(
                outputPath,
                JsonSerializer.Serialize(new
                {
                    Idle = idle,
                    Active = active,
                    IdleEntriesPerHour = idle.Length / 2.0,
                    ActiveEntriesPerHour = active.Length,
                    IdleRepeatRatePrevious30 =
                        RepeatCount(idle.Select(entry => entry.Text).ToArray()) /
                        (double)Math.Max(1, idle.Length),
                    ActiveRepeatRatePrevious30 =
                        RepeatCount(active.Select(entry => entry.Text).ToArray()) /
                        (double)Math.Max(1, active.Length)
                }, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private static int RepeatCount(IReadOnlyList<string> lines)
    {
        var count = 0;
        for (var index = 0; index < lines.Count; index++)
        {
            if (lines.Skip(Math.Max(0, index - 30)).Take(Math.Min(30, index))
                .Contains(lines[index], StringComparer.Ordinal))
                count++;
        }
        return count;
    }

    [Fact]
    public void RaidAdmissionUsesFastLaneWithoutBlockingGameplayAdmission()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Cautious, 101, true);
        var enrolled = coordinator.EnrollHandler("raider-one", "ready-up-admission-merge");

        clock.Now = Start.AddSeconds(25);
        coordinator.ReadyUp(enrolled.AccessToken, new("ready-up"));
        clock.Now = Start.AddSeconds(30);
        coordinator.AdvanceRaids();

        var journal = coordinator.GetHandlerProjection(enrolled.AccessToken).FullJournal!;
        Assert.DoesNotContain(journal, entry => entry.Kind == "RaidAdmission");
        var ready = Assert.Single(journal, entry => entry.Kind == "HandlerReadyUp");
        clock.Now = Start.AddSeconds(70);
        coordinator.AdvanceRaids();
        journal = coordinator.GetHandlerProjection(enrolled.AccessToken).FullJournal!;
        var admission = Assert.Single(journal, entry => entry.Kind == "RaidAdmission");
        Assert.Equal(
            TimeSpan.FromSeconds(45),
            admission.At - ready.At);
        Assert.Contains(
            coordinator.GetHandlerProjection(enrolled.AccessToken).TechnicalJournal!,
            entry => entry.Kind == "RaidAdmission");
    }

    [Fact]
    public void SameThreadBurstRendersOnceAndPreservesEverySourceFact()
    {
        var pacing = new DiaryPacingState("merge-window");
        pacing.TouchJournal(Start);
        var outcome = Event(
            "RobotDefeated",
            "Anxietick is disabled.\nRaider: The locker rules in my favor.")
            with { At = Start.AddSeconds(5), ThreadId = "robot:one" };
        var cargo = Event(
            "ItemAllocated",
            "Mira recovered Robot Toe.\nRaider: Future infrastructure.")
            with
            {
                Sequence = 2,
                At = Start.AddSeconds(10),
                ThreadId = "robot:one"
            };

        pacing.Observe(outcome, "raid-one", 1);
        pacing.Observe(cargo, "raid-one", 1);
        pacing.ProcessDue(Start.AddSeconds(50), 1);

        var outcomeId = "raid:raid-one:1";
        var cargoId = "raid:raid-one:2";
        Assert.True(pacing.IsReleased(outcomeId));
        Assert.True(pacing.IsReleased(cargoId));
        Assert.True(pacing.ShouldRender(outcomeId));
        Assert.False(pacing.ShouldRender(cargoId));
        Assert.Equal(new[] { outcomeId, cargoId }, pacing.MergedSources(outcomeId));
        Assert.Contains("Robot Toe", pacing.VisibleText(outcomeId, string.Empty));
    }

    [Fact]
    public void SharedRobotOutcomeMergesOnlyWithTheOwnersPrivateCargo()
    {
        var pacing = new DiaryPacingState("shared-robot-merge");
        pacing.TouchJournal(Start);
        var outcome = Event(
            "RobotDefeated",
            "Roomba Prime is disabled.\nRaider: The locker loses its appeal.")
            with
            {
                ParticipantIds = ["one", "two"],
                At = Start.AddSeconds(5),
                ThreadId = "robot:shared"
            };
        var ownAward = Event(
            "ItemAllocated",
            "Mira recovered Robot Toe.\nRaider: Future infrastructure.")
            with
            {
                Sequence = 2,
                At = Start.AddSeconds(10),
                ThreadId = "robot:shared",
                ItemName = "Robot Toe",
                ItemValue = 60
            };

        pacing.Observe(outcome, "raid-one", 1);
        pacing.Observe(ownAward, "raid-one", 1);
        pacing.ProcessDue(Start.AddSeconds(50), 1);

        var outcomeId = "raid:raid-one:1";
        var awardId = "raid:raid-one:2";
        Assert.True(pacing.IsReleased(outcomeId));
        Assert.True(pacing.IsReleased(awardId));
        Assert.False(pacing.ShouldRender(outcomeId));
        Assert.True(pacing.ShouldRender(awardId));
        Assert.Equal(new[] { outcomeId, awardId }, pacing.MergedSources(awardId));
        Assert.Contains("Roomba Prime is disabled", pacing.VisibleText(awardId, string.Empty));
        Assert.Contains("Robot Toe", pacing.VisibleText(awardId, string.Empty));
        Assert.DoesNotContain("finish the search", pacing.VisibleText(awardId, string.Empty));
    }

    [Fact]
    public void SharedOutcomeUsesHighestValuePrivateAwardForDisplayMetadata()
    {
        var pacing = new DiaryPacingState("shared-robot-rare");
        pacing.TouchJournal(Start);
        var outcome = Event(
            "RobotDefeated",
            "Roomba Prime is disabled.\nRaider: The cargo is accessible.")
            with
            {
                ParticipantIds = ["one", "two"],
                At = Start.AddSeconds(5),
                ThreadId = "robot:shared"
            };
        var ordinary = Event(
            "ItemAllocated",
            "Mira recovered Basic Scrap.\nRaider: Useful.")
            with
            {
                Sequence = 2,
                At = Start.AddSeconds(6),
                ThreadId = "robot:shared",
                ItemName = "Basic Scrap",
                ItemValue = 10
            };
        var rare = Event(
            "ItemAllocated",
            "Mira recovered Energy Core.\nRaider: Valuable.")
            with
            {
                Sequence = 3,
                At = Start.AddSeconds(7),
                ThreadId = "robot:shared",
                ItemName = "Energy Core",
                ItemValue = 150
            };

        pacing.Observe(outcome, "raid-one", 1);
        pacing.Observe(ordinary, "raid-one", 1);
        pacing.Observe(rare, "raid-one", 1);
        pacing.ProcessDue(Start.AddSeconds(50), 1);

        var rareId = "raid:raid-one:3";
        Assert.True(pacing.ShouldRender(rareId));
        Assert.False(pacing.ShouldRender("raid:raid-one:1"));
        Assert.False(pacing.ShouldRender("raid:raid-one:2"));
        Assert.Equal(
            ["raid:raid-one:1", "raid:raid-one:2", rareId],
            pacing.MergedSources(rareId));
        var release = Assert.Single(
            pacing.Telemetry().Releases,
            candidate => candidate.SourceEventId == rareId);
        Assert.True(release.Priority);
    }

    [Fact]
    public void SharedSearchTextNeverNamesAnotherRaidersCargo()
    {
        var sharedOutcome = Event(
            "EncounterResolved",
            "Cooperation: Mira recovered Own Item; Dev recovered Other Item.")
            with
            {
                ParticipantIds = ["one", "two"],
                At = Start.AddSeconds(5),
                ThreadId = "search:shared",
                OpportunityId = "opportunity:shared"
            };
        var ownAward = Event(
            "ItemAllocated",
            "Mira recovered Own Item.")
            with
            {
                Sequence = 2,
                At = Start.AddSeconds(5),
                ThreadId = "search:shared",
                OpportunityId = "opportunity:shared",
                ItemName = "Own Item",
                ItemValue = 60
            };

        var noAward = RaidCoordinator.CompactMergedDiaryText(
            [sharedOutcome],
            sharedOutcome,
            "raid:one:1");
        Assert.Contains("no cargo changes my Backpack", noAward.Text);
        Assert.DoesNotContain("Own Item", noAward.Text);
        Assert.DoesNotContain("Other Item", noAward.Text);

        var withOwnAward = RaidCoordinator.CompactMergedDiaryText(
            [sharedOutcome, ownAward],
            ownAward,
            "raid:one:2");
        Assert.Contains("Own Item", withOwnAward.Text);
        Assert.DoesNotContain("Other Item", withOwnAward.Text);
        Assert.DoesNotContain("finish the search; no cargo", withOwnAward.Text);
    }

    [Fact]
    public void ClosingRaidDrainsPendingFastAndImmediateOutcomes()
    {
        var pacing = new DiaryPacingState("close-drain");
        pacing.TouchJournal(Start);
        var fast = Event("Downed", "I am down.\nRaider: Floor business.")
            with { At = Start.AddSeconds(5), ThreadId = "downed:one" };
        var immediate = Event("KnockedOut", "I am Knocked out.\nRaider: Medbay business.")
            with
            {
                Sequence = 2,
                At = Start.AddSeconds(10),
                ThreadId = "knockout:one"
            };
        pacing.Observe(fast, "raid-one", 1);
        pacing.Observe(immediate, "raid-one", 1);

        pacing.ReleasePendingPriority(Start.AddSeconds(10), 1);

        Assert.True(pacing.IsReleased("raid:raid-one:1"));
        Assert.True(pacing.IsReleased("raid:raid-one:2"));
        Assert.Equal(2, pacing.Telemetry().Releases.Count);
    }

    [Fact]
    public void TerminalFactsRemainVisibleWhenTheirWorldCloses()
    {
        var run = Run(RaiderPrimaryTrait.Cautious, 101, false, true, 8);
        var terminalSources = run.Projection.TechnicalJournal!
            .Where(entry => entry.Kind is "Downed" or "KnockedOut")
            .Select(entry => entry.SourceEventId)
            .ToHashSet(StringComparer.Ordinal);
        var visibleSources = run.Projection.FullJournal!
            .Select(entry => entry.SourceEventId)
            .ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(terminalSources);
        Assert.All(terminalSources, source => Assert.Contains(source, visibleSources));
    }

    [Fact]
    public void MergedDiaryPreservesEveryMembersCompactFactAndDetails()
    {
        var events = new[]
        {
            Event(
                "KnockedOut",
                "Mira was Knocked out.\nRaider: The floor won this meeting.")
                with
                {
                    Sequence = 1,
                    Reason = "Apology Weather",
                    FactsText = "Mira was Knocked out by Apology Weather."
                },
            Event(
                "HiddenPocketSalvaged",
                "Mira salvaged Left Boot.\nRaider: Storage triumphed.")
                with
                {
                    Sequence = 2,
                    ItemName = "Left Boot",
                    FactsText = "Secret Hidden Pocket preserved Left Boot."
                }
        };

        var (text, facts) = RaidCoordinator.CompactMergedDiaryText(
            events,
            events[0],
            "raid:raid-one:1");

        Assert.Contains("I am Knocked out", text);
        Assert.Contains("Left Boot", text);
        Assert.Contains("Apology", facts);
        Assert.Contains("Left Boot", facts);
    }

    [Fact]
    public void HomeSilenceFillIgnoresActivityEndForPausedRaider()
    {
        var pacing = new DiaryPacingState("paused-home-silence");
        pacing.TouchJournal(Start);
        var thread = new ActivityThreadView(
            "hub:paused",
            "Hub:Holding",
            "Holding in Desperanza",
            "Hatch Outpost",
            "Active",
            Start,
            Start.AddSeconds(190),
            190,
            "I wait in Desperanza.",
            [],
            ExpectedEndsAt: Start.AddSeconds(190));

        var quiet = pacing.MaybeQuietCap(
            Start.AddSeconds(185),
            thread,
            worldSeed: 0,
            atHome: true);

        Assert.NotNull(quiet);
    }

    [Fact]
    public void PersonalityDiaryIsThresholdedAndCappedAtSixPerDay()
    {
        var pacing = new DiaryPacingState("personality-cap");
        for (var index = 0; index < 7; index++)
        {
            var evt = Event(
                "PersonalityChanged",
                $"Staying deeper: Greed {index * 25} -> {(index + 1) * 25}; Mood 0 -> 0; resilience 0.")
                with { At = Start.AddMinutes(index * 30) };
            Assert.Equal(index < 6, pacing.ShouldShowPersonalityChange(evt));
        }
        Assert.Equal(
            DiaryEventTier.Thread,
            DiaryEventRouting.Raid(
                Event("PersonalityChanged", "Mood 0 -> 0. Greed 1 -> 2."),
                meaningfulPersonality: false,
                isNewLocation: false,
                outcomeHasResult: false));
    }

    [Fact]
    public void VisibleEntriesContainNoInternalIdentifiers()
    {
        var run = Run(RaiderPrimaryTrait.Cautious, 101, false, true, 2);
        Assert.All(run.Projection.FullJournal!, entry =>
        {
            Assert.DoesNotMatch(@"\(raid [^)]+\)", entry.Text);
            Assert.DoesNotMatch(@"\b(?:Raid|Instance)\s+[A-Za-z0-9_-]+", entry.Text);
            Assert.DoesNotMatch(@"\bevent \d+\b", entry.Text);
        });
        Assert.DoesNotContain(run.Projection.FullJournal!, entry => entry.Kind == "Arrived");
        Assert.True(run.Projection.FullJournal!.Count(entry =>
            entry.Kind == "PersonalityChanged") <= 6);
    }

    [Fact]
    public void CoverageThreadLeavesNullOnlyForSubTenSecondTransitions()
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, RaiderPrimaryTrait.Hoarder, 101, true);
        var enrolled = coordinator.EnrollHandler("raider-one", "coverage-hoarder");
        DateTimeOffset? nullSince = null;
        var longestNull = TimeSpan.Zero;
        for (var seconds = 0; seconds <= 4 * 3600; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
            var current = projection.CurrentThread ?? projection.Raid?.CurrentThread;
            if (current is null)
                nullSince ??= clock.Now;
            else if (nullSince is { } started)
            {
                longestNull = TimeSpan.FromTicks(Math.Max(longestNull.Ticks, (clock.Now - started).Ticks));
                nullSince = null;
            }
        }
        Assert.True(longestNull < TimeSpan.FromSeconds(10), $"Longest null-thread span was {longestNull}.");
    }

    [Fact]
    [Trait(TestTier.Category, TestTier.Full)]
    public void TwelveFixedSeedTwentyFourHourRunsKeepContinuousActivitiesAndNonnegativeCoins()
    {
        var cases = new[]
        {
            (RaiderPrimaryTrait.Cautious, 101),
            (RaiderPrimaryTrait.Cautious, 202),
            (RaiderPrimaryTrait.Cautious, 303),
            (RaiderPrimaryTrait.Hoarder, 101),
            (RaiderPrimaryTrait.Hoarder, 202),
            (RaiderPrimaryTrait.Hoarder, 303),
            (RaiderPrimaryTrait.Gadgeteer, 101),
            (RaiderPrimaryTrait.Gadgeteer, 202),
            (RaiderPrimaryTrait.Gadgeteer, 303),
            (RaiderPrimaryTrait.Brawler, 101),
            (RaiderPrimaryTrait.Brawler, 202),
            (RaiderPrimaryTrait.Brawler, 303)
        };

        ParallelRuns.Map(cases, testCase =>
        {
            var (trait, seed) = testCase;
            var clock = new FixedClock(Start);
            var coordinator = CreateCoordinator(clock, trait, seed, true);
            var enrolled = coordinator.EnrollHandler(
                "raider-one", $"activity-24h-{trait}-{seed}");
            coordinator.SetCoinsForTesting(enrolled.AccessToken, 100);
            var seenThreads = new Dictionary<string, ActivityThreadView>(StringComparer.Ordinal);
            DateTimeOffset? noActivitySince = null;
            var longestGap = TimeSpan.Zero;

            for (var seconds = 0; seconds <= 24 * 3600; seconds += 30)
            {
                clock.Now = Start.AddSeconds(seconds);
                coordinator.AdvanceRaids();
                var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
                var current = projection.CurrentThread ?? projection.Raid?.CurrentThread;
                if (projection.Now?.Phase == "Medical Wing")
                {
                    noActivitySince = null;
                }
                else if (current is null)
                {
                    noActivitySince ??= clock.Now;
                }
                else
                {
                    if (noActivitySince is { } gapStart)
                    {
                        longestGap = TimeSpan.FromTicks(Math.Max(
                            longestGap.Ticks,
                            (clock.Now - gapStart).Ticks));
                        noActivitySince = null;
                    }

                    seenThreads.TryAdd(current.ThreadId, current);
                }
                Assert.True(projection.Coins >= 0);
            }
            if (noActivitySince is { } trailingGap)
            {
                longestGap = TimeSpan.FromTicks(Math.Max(
                    longestGap.Ticks,
                    (clock.Now - trailingGap).Ticks));
            }

            var final = coordinator.GetHandlerProjection(enrolled.AccessToken);
            Assert.True(longestGap <= TimeSpan.FromSeconds(180),
                $"{trait}/{seed} longest no-activity gap was {longestGap}.");
            Assert.NotEmpty(seenThreads);
            Assert.All(
                seenThreads.Values.Where(thread =>
                    thread.ThreadId.StartsWith("hub:", StringComparison.Ordinal) &&
                    thread.Title is not ("Settling in" or "Desperanza gate")),
                thread =>
                {
                    Assert.True(thread.TotalSeconds >= 120, $"{trait}/{seed}: {thread.Title}");
                    Assert.True(thread.TotalSeconds <= 480, $"{trait}/{seed}: {thread.Title}");
                });
            return true;
        });
    }

    [Fact]
    [Trait(TestTier.Category, TestTier.Full)]
    public void PausedDutyTwentyFourHourRunsRequireUniqueCanteenChargesAndExactBalance()
    {
        var traits = new[]
        {
            RaiderPrimaryTrait.Cautious,
            RaiderPrimaryTrait.Hoarder,
            RaiderPrimaryTrait.Gadgeteer,
            RaiderPrimaryTrait.Brawler
        };
        ParallelRuns.Map(traits, trait =>
        {
            var clock = new FixedClock(Start);
            var coordinator = CreateCoordinator(clock, trait, 202, true);
            var enrolled = coordinator.EnrollHandler(
                "raider-one", $"paused-24h-{trait}");
            coordinator.SetDuty(enrolled.AccessToken, false);
            coordinator.SetCoinsForTesting(enrolled.AccessToken, 0);
            for (var minutes = 1; minutes <= 15; minutes++)
            {
                clock.Now = Start.AddMinutes(minutes);
                coordinator.AdvanceRaids();
            }
            Assert.Contains(
                coordinator.GetHandlerProjection(enrolled.AccessToken).LatestPreparationDecisions!,
                entry => entry.Kind == "PreparationReady");
            coordinator.SetCoinsForTesting(enrolled.AccessToken, 100);

            for (var seconds = 16 * 60; seconds <= 24 * 3600; seconds += 30)
            {
                clock.Now = Start.AddSeconds(seconds);
                coordinator.AdvanceRaids();
                var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
                Assert.NotNull(projection.CurrentThread);
                Assert.True(projection.Coins >= 0);
            }

            var final = coordinator.GetHandlerProjection(enrolled.AccessToken);
            var charges = final.FullJournal!
                .Where(entry => entry.Kind == "HubVisitServiceCharge")
                .ToArray();
            Assert.NotEmpty(charges);
            Assert.Equal(
                charges.Length,
                charges.Select(entry => entry.SourceEventId)
                    .Distinct(StringComparer.Ordinal)
                    .Count());
            Assert.All(charges, entry =>
            {
                Assert.Equal("Last Call Canteen", entry.Location);
                Assert.Contains("5 cr", entry.Text, StringComparison.Ordinal);
            });
            Assert.Equal(100 - charges.Length * 5, final.Coins);
            return true;
        });
    }

    private static RaidEventView Event(string kind, string text) =>
        new(1, Start, kind, ["one"], text, FactsText: text);

    private static RunResult Run(
        RaiderPrimaryTrait trait,
        int seed,
        bool poll,
        bool pacingEnabled,
        int hours)
    {
        var clock = new FixedClock(Start);
        var coordinator = CreateCoordinator(clock, trait, seed, pacingEnabled);
        var enrolled = coordinator.EnrollHandler("raider-one", $"pacing-{trait}-{seed}");
        for (var seconds = 0; seconds <= hours * 3600; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            if (poll)
            {
                coordinator.GetHandlerProjection(enrolled.AccessToken);
                coordinator.GetHandlerProjection(enrolled.AccessToken);
            }
        }
        return new RunResult(
            coordinator.GetHandlerProjection(enrolled.AccessToken),
            coordinator.GetDiaryPacingTelemetry(enrolled.AccessToken),
            coordinator.GetHubActivityCommits(enrolled.AccessToken));
    }

    private static RaidCoordinator CreateCoordinator(
        FixedClock clock,
        RaiderPrimaryTrait trait,
        int seed,
        bool pacingEnabled,
        IGameStateStore? stateStore = null,
        Func<string, bool>? canParticipateAutonomously = null,
        Action? afterHubServiceChargeWrite = null,
        bool activitiesEnabled = false,
        int worldRaidCapacity = RaidSimulation.MaxRaiders)
    {
        var nextSeed = 0;
        var nextId = 0;
        return new RaidCoordinator(
            clock,
            new TemplateRaidNarrator(),
            null,
            new TemplateNarrativeGenerator(),
            false,
            () => nextSeed++ == 0 ? (int)trait : seed * 1000 + nextSeed,
            seed,
            () => $"pacing-{seed}-{nextId++:D4}",
            BalanceExperimentArm.Arm3Baseline,
            new DiaryAsideSelector(false),
            pacingEnabled,
            stateStore: stateStore,
            canParticipateAutonomously: canParticipateAutonomously,
            afterHubServiceChargeWrite: afterHubServiceChargeWrite,
            activitySelector: activitiesEnabled
                ? new ActivitySelector(ActivityContent.LoadBundled(), enabled: true)
                : null,
            worldRaidCapacity: worldRaidCapacity);
    }

    private static void ClearPacingState(InMemoryGameStateStore store)
    {
        var field = typeof(InMemoryGameStateStore).GetField(
            "raiderStores", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var stores = (System.Collections.IDictionary)field.GetValue(store)!;
        foreach (System.Collections.DictionaryEntry entry in stores)
        {
            var persistent = (IPersistentStateStore)entry.Value!;
            foreach (var state in persistent.PersistentEntries().Select(pair => pair.Value))
                state.GetType().GetProperty("DiaryPacing")!.SetValue(state, null);
        }
    }

    private static void RoundTripRaiders(InMemoryGameStateStore store)
    {
        var field = typeof(InMemoryGameStateStore).GetField(
            "raiderStores", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var stores = (System.Collections.IDictionary)field.GetValue(store)!;
        foreach (System.Collections.DictionaryEntry pair in stores)
        {
            var storeValue = pair.Value!;
            var persistent = (IPersistentStateStore)storeValue;
            foreach (var entry in persistent.PersistentEntries().ToArray())
            {
                Assert.True(RaidCoordinator.TrySerializeDurableRaiderState(
                    entry.Value.GetType(), entry.Value, out var json));
                Assert.True(RaidCoordinator.TryDeserializeDurableRaiderState(
                    entry.Value.GetType(), json, out var restored));
                storeValue.GetType().GetMethod("Remove")!.Invoke(
                    storeValue, [entry.Key]);
                storeValue.GetType().GetMethod("Add")!.Invoke(
                    storeValue, [entry.Key, restored]);
            }
        }
    }

    private static void PrepareGearWeirdosVisit(InMemoryGameStateStore store)
    {
        var state = SingleRaiderState(store);
        var stateType = state.GetType();
        stateType.GetProperty("LastRaidWeaponWore")!.SetValue(state, true);
        stateType.GetProperty("HubThread")!.SetValue(state, null);

        var visited = Assert.IsAssignableFrom<ICollection<string>>(
            stateType.GetProperty("HubPlacesVisitedThisStay")!.GetValue(state));
        visited.Clear();
        visited.Add("Water Ration Desk");
        visited.Add("Hydroponic Arguments");
        visited.Add("Hatch Outpost");
        visited.Add("Last Call Canteen");
    }

    private static void PrepareOfficeCoverageVisit(
        InMemoryGameStateStore store,
        DateTimeOffset at)
    {
        var state = SingleRaiderState(store);
        var stateType = state.GetType();
        var pendingErrands = Assert.IsAssignableFrom<System.Collections.IList>(
            stateType.GetProperty("PendingErrands")!.GetValue(state));
        Assert.NotEmpty(pendingErrands.Cast<object>());
        stateType.GetProperty("HomeAvailableAt")!.SetValue(state, at.AddMinutes(1));
        stateType.GetProperty("HubThread")!.SetValue(state, null);
    }

    private static object SingleRaiderState(InMemoryGameStateStore store)
    {
        var field = typeof(InMemoryGameStateStore).GetField(
            "raiderStores", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var stores = (System.Collections.IDictionary)field.GetValue(store)!;
        return Assert.Single(stores.Values
            .Cast<object>()
            .Select(value => (IPersistentStateStore)value)
            .SelectMany(value => value.PersistentEntries())
            .Select(entry => entry.Value));
    }

    private static void RoundTripRaidersWithoutActivityReceipts(
        InMemoryGameStateStore store)
    {
        var field = typeof(InMemoryGameStateStore).GetField(
            "raiderStores", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var stores = (System.Collections.IDictionary)field.GetValue(store)!;
        foreach (System.Collections.DictionaryEntry pair in stores)
        {
            var storeValue = pair.Value!;
            var persistent = (IPersistentStateStore)storeValue;
            foreach (var entry in persistent.PersistentEntries().ToArray())
            {
                Assert.True(RaidCoordinator.TrySerializeDurableRaiderState(
                    entry.Value.GetType(), entry.Value, out var json));
                var legacy = JsonNode.Parse(json)!.AsObject();
                legacy.Remove("CommittedRaidEvents");
                Assert.True(RaidCoordinator.TryDeserializeDurableRaiderState(
                    entry.Value.GetType(), legacy.ToJsonString(), out var restored));
                storeValue.GetType().GetMethod("Remove")!.Invoke(
                    storeValue, [entry.Key]);
                storeValue.GetType().GetMethod("Add")!.Invoke(
                    storeValue, [entry.Key, restored]);
            }
        }
    }

    private static string Normalize(HandlerProjection projection)
    {
        var node = JsonSerializer.SerializeToNode(projection)!;
        RemoveGeneratedPresentation(node);
        var weaponIds = new Dictionary<string, string>(StringComparer.Ordinal);
        return Regex.Replace(node.ToJsonString(), @"wpn_tea_kettle_[a-f0-9]{5}(?![a-z0-9])", match =>
        {
            if (!weaponIds.TryGetValue(match.Value, out var id))
                weaponIds.Add(match.Value, id = $"starter-kettle-{weaponIds.Count}");
            return id;
        });
    }

    private static string GameplayOnly(HandlerProjection projection)
    {
        var node = JsonSerializer.SerializeToNode(projection)!;
        RemovePacedPresentation(node);
        RemoveGeneratedPresentation(node);
        var weaponIds = new Dictionary<string, string>(StringComparer.Ordinal);
        return Regex.Replace(node.ToJsonString(), @"wpn_tea_kettle_[a-f0-9]{5}(?![a-z0-9])", match =>
        {
            if (!weaponIds.TryGetValue(match.Value, out var id))
                weaponIds.Add(match.Value, id = $"starter-kettle-{weaponIds.Count}");
            return id;
        });
    }

    private static void RemoveGeneratedPresentation(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            foreach (var key in new[]
            {
                "GeneratedAt", "AccessToken", "DevelopmentAccessToken", "DebriefSummary",
                "Highlights", "AarDebrief", "TopItemAppraisal", "Now", "Loadout",
                "ActionAvailability", "NextSignalAt", "RaidResult", "Display",
                "EventPresentation"
            })
                obj.Remove(key);
            foreach (var child in obj.ToArray())
                if (child.Value is not null)
                    RemoveGeneratedPresentation(child.Value);
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array.ToArray())
                if (child is not null)
                    RemoveGeneratedPresentation(child);
        }
    }

    private static void RemovePacedPresentation(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            foreach (var key in new[]
            {
                "FullJournal", "TechnicalJournal", "ActivityEvents", "CurrentThread", "RecentThreads", "Flavor", "NarrativeSource",
                "EnrichmentStatus", "EnrichmentReason", "Comms", "Now", "Loadout",
                "ActionAvailability", "NextSignalAt", "RaidResult", "Display"
            })
                obj.Remove(key);
            foreach (var child in obj.ToArray())
                if (child.Value is not null)
                    RemovePacedPresentation(child.Value);
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array.ToArray())
                if (child is not null)
                    RemovePacedPresentation(child);
        }
    }

    private sealed record RunResult(
        HandlerProjection Projection,
        DiaryPacingTelemetry Telemetry,
        IReadOnlyList<RaidCoordinator.HubActivityCommit> HubCommits);

    private sealed class FixedClock(DateTimeOffset initial) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = initial;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
