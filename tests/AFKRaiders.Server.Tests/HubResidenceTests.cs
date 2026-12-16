using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class HubResidenceTests
{
    [Fact]
    public void OneEligibleRaiderStartsAndJoinsASoloWorldWithoutWaitingForASecondRaider()
    {
        var clock = new ManualTime();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 101);
        var one = coordinator.EnrollHandler("raider-one", "solo");
        coordinator.ReadyUp(one.AccessToken, new("ready-solo"));

        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();

        var admitted = coordinator.GetHandlerProjection(one.AccessToken);
        Assert.NotNull(admitted.CurrentRaidId);
        Assert.NotNull(admitted.Raid);
        Assert.Single(admitted.Raid.Players);
        Assert.Equal(one.Projection.PlayerId, admitted.Raid.Players[0].PlayerId);
        Assert.Equal(2, RaidSimulation.MaxRaiders);
    }

    [Fact]
    public void LiveTestCoordinatorCanAdmitSevenRaidersToOneWorld()
    {
        var clock = new ManualTime();
        var coordinator = new RaidCoordinator(
            clock,
            nextSeed: () => 101,
            worldRaidCapacity: 7);
        var handlers = Enumerable.Range(1, 7)
            .Select(ordinal => ordinal switch
            {
                1 => coordinator.EnrollHandler("raider-one", "seven-one"),
                2 => coordinator.EnrollHandler("raider-two", "seven-two"),
                _ => coordinator.EnrollHandler($"raider-{ordinal:000}", $"seven-{ordinal}")
            })
            .ToArray();

        foreach (var handler in handlers)
            coordinator.ReadyUp(handler.AccessToken, new($"seven-ready-{handler.Projection.Slot}"));

        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();

        Assert.Equal(7, handlers.Count(handler =>
            coordinator.GetHandlerProjection(handler.AccessToken).Raid?.Players.Count == 7));
        Assert.All(handlers, handler =>
        {
            var projection = coordinator.GetHandlerProjection(handler.AccessToken);
            Assert.NotNull(projection.CurrentRaidId);
            Assert.NotNull(projection.Raid);
            Assert.Equal(7, projection.Raid!.Players.Count);
        });
        Assert.Equal(2, RaidSimulation.MaxRaiders);
    }

    [Fact]
    public void LiveTestCoordinatorRejectsAnEighthRaiderAndDefaultCoordinatorRejectsAThird()
    {
        var clock = new ManualTime();
        var liveCoordinator = new RaidCoordinator(
            clock,
            nextSeed: () => 101,
            worldRaidCapacity: 7);
        var liveHandlers = Enumerable.Range(1, 7)
            .Select(ordinal => liveCoordinator.EnrollHandler(
                $"raider-{ordinal:000}", $"seven-{ordinal:000}"))
            .ToArray();
        foreach (var handler in liveHandlers)
            liveCoordinator.ReadyUp(handler.AccessToken, new($"seven-ready-{handler.Projection.Slot}"));

        clock.Now += TimeSpan.FromSeconds(30);
        liveCoordinator.AdvanceRaids();
        Assert.Equal(7, liveCoordinator.GetHandlerProjection(liveHandlers[0].AccessToken).Raid!.Players.Count);

        var eighth = liveCoordinator.EnrollHandler("raider-008", "seven-eighth");
        liveCoordinator.ReadyUp(eighth.AccessToken, new("seven-ready-eighth"));
        clock.Now += TimeSpan.FromSeconds(30);
        liveCoordinator.AdvanceRaids();
        Assert.Null(liveCoordinator.GetHandlerProjection(eighth.AccessToken).CurrentRaidId);

        var defaultClock = new ManualTime();
        var defaultCoordinator = new RaidCoordinator(defaultClock, nextSeed: () => 101);
        var first = defaultCoordinator.EnrollHandler("raider-one", "default-one");
        var second = defaultCoordinator.EnrollHandler("raider-two", "default-two");
        defaultCoordinator.ReadyUp(first.AccessToken, new("default-ready-one"));
        defaultCoordinator.ReadyUp(second.AccessToken, new("default-ready-two"));
        defaultClock.Now += TimeSpan.FromSeconds(30);
        defaultCoordinator.AdvanceRaids();

        var third = defaultCoordinator.EnrollHandler("raider-003", "default-three");
        defaultCoordinator.ReadyUp(third.AccessToken, new("default-ready-three"));
        defaultClock.Now += TimeSpan.FromSeconds(30);
        defaultCoordinator.AdvanceRaids();
        Assert.Null(defaultCoordinator.GetHandlerProjection(third.AccessToken).CurrentRaidId);
        Assert.Equal(2, defaultCoordinator.GetHandlerProjection(first.AccessToken).Raid!.Players.Count);
    }

    [Fact]
    public void ThreeRaiderFastCycleKeepsOwnershipPrivateAndSettlementIdempotent()
    {
        var clock = new ManualTime();
        var coordinator = new RaidCoordinator(
            clock,
            fastPacing: true,
            nextSeed: () => 101,
            worldRaidCapacity: 3);
        var handlers = Enumerable.Range(1, 3)
            .Select(ordinal => coordinator.EnrollHandler(
                $"raider-{ordinal:000}", $"cycle-{ordinal:000}"))
            .ToArray();

        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();

        for (var index = 0; index < 240; index++)
        {
            clock.Now += TimeSpan.FromSeconds(1);
            coordinator.AdvanceRaids();
            if (handlers.All(handler =>
                coordinator.GetHandlerProjection(handler.AccessToken).LastReturnSummary is not null))
                break;
        }

        var projections = handlers
            .Select(handler => coordinator.GetHandlerProjection(handler.AccessToken))
            .ToArray();
        Assert.All(projections, projection =>
        {
            Assert.NotNull(projection.LastReturnSummary);
            Assert.Equal(projection.MyLastExtractedLoot.Count,
                projection.MyLastExtractedLoot.Select(item => item.InstanceId).Distinct().Count());
        });

        var extractedIds = projections
            .SelectMany(projection => projection.MyLastExtractedLoot)
            .Select(item => item.InstanceId)
            .ToArray();
        Assert.Equal(extractedIds.Length, extractedIds.Distinct().Count());
        Assert.Equal(3, projections.Length);

        var balances = projections.Select(projection => projection.Coins).ToArray();
        coordinator.AdvanceRaids();
        var repeated = handlers
            .Select(handler => coordinator.GetHandlerProjection(handler.AccessToken))
            .ToArray();
        Assert.Equal(balances, repeated.Select(projection => projection.Coins).ToArray());
        Assert.Equal(
            projections.Select(projection => projection.MyLastExtractedLoot.Count),
            repeated.Select(projection => projection.MyLastExtractedLoot.Count));
    }

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-10-16T12:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public void EnrollmentStaysHomeForExactlyTenMinutesThenQueuesWithoutHandlerInput()
    {
        var clock = new ManualTime();
        var start = clock.Now;
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var handler = coordinator.EnrollHandler("raider-one", "enroll");
        Assert.Null(handler.Projection.CurrentRaidId);
        Assert.True(handler.Projection.IsHome);
        Assert.True(handler.Projection.CanReadyUp);
        Assert.Equal(start.AddMinutes(10), handler.Projection.HomeAvailableAt);

        clock.Now = start.AddSeconds(599);
        coordinator.AdvanceRaids();
        Assert.Null(coordinator.GetHandlerProjection(handler.AccessToken).CurrentRaidId);
        clock.Now = start.AddMinutes(10);
        Assert.Null(coordinator.GetHandlerProjection(handler.AccessToken).CurrentRaidId);
        coordinator.AdvanceRaids();
        var admitted = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.NotNull(admitted.CurrentRaidId);
        Assert.False(admitted.IsHome);
        Assert.False(admitted.CanReadyUp);
        Assert.Single(admitted.Comms, e => e.Kind == "RaidAdmission" && e.At == clock.Now);
        var count = admitted.FullJournal!.Count;
        coordinator.AdvanceRaids();
        Assert.Equal(count, coordinator.GetHandlerProjection(handler.AccessToken).FullJournal!.Count);
    }

    [Fact]
    public void PausedOfflineResidentsHavePrivateDeterministicCommsWithoutRewardsOrReadDrivenEvents()
    {
        var clock = new ManualTime();
        var start = clock.Now;
        var coordinator = new RaidCoordinator(clock);
        var one = coordinator.EnrollHandler("raider-one", "one");
        var two = coordinator.EnrollHandler("raider-two", "two");
        coordinator.SetDuty(one.AccessToken, false);
        coordinator.SetDuty(two.AccessToken, false);
        clock.Now = start.AddMinutes(11);
        Assert.DoesNotContain(coordinator.GetHandlerProjection(one.AccessToken).FullJournal!, e => e.Kind == "HubActivity");
        coordinator.AdvanceRaids();
        var view = coordinator.GetHandlerProjection(one.AccessToken);
        var activities = view.FullJournal!.Where(e => e.Kind == "HubActivity").ToArray();
        Assert.Equal(11, activities.Length);
        Assert.Equal(10, activities.Take(10).Select(e => e.Text).Distinct().Count());
        Assert.Equal(Enumerable.Range(1, 11).Select(i => start.AddMinutes(i)), activities.Select(e => e.At));
        Assert.All(activities, e =>
        {
            Assert.Null(e.RaidId);
            Assert.Equal("Hub", e.Channel);
            Assert.Equal("Desperanza", e.Location);
            Assert.Null(e.ItemInstanceId);
            Assert.Null(e.HealthDelta);
            Assert.Null(e.Flavor);
            Assert.Equal("CanonFallback", e.NarrativeSource);
        });
        Assert.Equal(0, view.Coins);
        Assert.Empty(view.Stash!);
        Assert.Null(view.CurrentRaidId);
        Assert.Equal(2, view.HubResidents!.Count);
        var otherJournal = coordinator.GetHandlerProjection(two.AccessToken).FullJournal!;
        Assert.DoesNotContain(otherJournal, e => activities.Any(a => a.SourceEventId == e.SourceEventId));
        coordinator.AdvanceRaids();
        Assert.Equal(view.FullJournal!.Count, coordinator.GetHandlerProjection(one.AccessToken).FullJournal!.Count);
    }

    [Fact]
    public void ReadyUpResumesDutyQueuesOnPulseAndRetriesCannotSkipANewStay()
    {
        var clock = new ManualTime();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var one = coordinator.EnrollHandler("raider-one", "one");
        var two = coordinator.EnrollHandler("raider-two", "two");
        coordinator.SetDuty(one.AccessToken, false);
        clock.Now += TimeSpan.FromSeconds(7);
        var ready = coordinator.ReadyUp(one.AccessToken, new("ready-one"));
        Assert.True(ready.DutyEnabled);
        Assert.False(ready.CanReadyUp);
        Assert.Null(ready.CurrentRaidId);
        Assert.Equal(clock.Now, ready.HomeAvailableAt);
        Assert.Equal(0, ready.Coins);
        Assert.Equal(2, ready.ReadyUpSignalCost);
        Assert.Equal(one.Projection.SignalCurrent - 2, ready.SignalCurrent);
        var retry = coordinator.ReadyUp(one.AccessToken, new("ready-one"));
        Assert.Single(retry.Comms, e => e.Kind == "HandlerReadyUp");
        Assert.Equal(ready.SignalCurrent, retry.SignalCurrent);
        Assert.Throws<RaidCommandException>(() => coordinator.ReadyUp(one.AccessToken, new("already-queued")));
        Assert.True(coordinator.GetHandlerProjection(two.AccessToken).CanReadyUp);
        coordinator.ReadyUp(two.AccessToken, new("ready-two"));
        clock.Now += TimeSpan.FromSeconds(23);
        coordinator.AdvanceRaids();
        var admitted = coordinator.GetHandlerProjection(one.AccessToken);
        Assert.Equal(admitted.CurrentRaidId, coordinator.GetHandlerProjection(two.AccessToken).CurrentRaidId);
        Assert.Equal(2, admitted.Raid!.Players.Count);
        Assert.Throws<RaidCommandException>(() => coordinator.ReadyUp(one.AccessToken, new("active")));
        coordinator.SetDuty(one.AccessToken, false);

        HandlerProjection returned = admitted;
        for (var i = 0; i < 1500 && !returned.IsHome; i++)
        {
            clock.Now += TimeSpan.FromSeconds(1);
            coordinator.AdvanceRaids();
            returned = coordinator.GetHandlerProjection(one.AccessToken);
        }
        Assert.True(returned.IsHome);
        Assert.Equal(returned.LastReturnSummary!.ExtractedAt.AddMinutes(10), returned.HomeAvailableAt);
        var deadline = returned.HomeAvailableAt;
        Assert.Equal(deadline, coordinator.ReadyUp(one.AccessToken, new("ready-one")).HomeAvailableAt);
        Assert.False(coordinator.GetHandlerProjection(one.AccessToken).DutyEnabled);
        clock.Now = deadline!.Value.AddSeconds(-1);
        coordinator.AdvanceRaids();
        Assert.True(coordinator.GetHandlerProjection(one.AccessToken).IsHome);
        Assert.DoesNotContain(coordinator.GetHandlerProjection(one.AccessToken).FullJournal!,
            e => e.Kind == "HubActivity" && e.At > admitted.ServerTime && e.At < returned.LastReturnSummary.ExtractedAt);
        coordinator.SetDuty(one.AccessToken, true);
        clock.Now = deadline.Value;
        coordinator.AdvanceRaids();
        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        Assert.False(coordinator.GetHandlerProjection(one.AccessToken).IsHome);
    }

    [Fact]
    public void ReadyUpAtAdmissionDeadlineKeepsSchedulerCommitWhenCommandIsRejected()
    {
        var clock = new ManualTime();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var handler = coordinator.EnrollHandler("raider-one", "one");
        coordinator.ReadyUp(handler.AccessToken, new("ready"));

        clock.Now += TimeSpan.FromSeconds(30);
        var failure = Assert.Throws<RaidCommandException>(() =>
            coordinator.ReadyUp(handler.AccessToken, new("too-late")));

        Assert.Equal("RaiderNotAtHome", failure.Reason);
        var admitted = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.False(admitted.IsHome);
        Assert.NotNull(admitted.CurrentRaidId);
        Assert.NotNull(admitted.Raid);
        Assert.Contains(admitted.Raid.Players, player => player.PlayerId == admitted.PlayerId);

        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        Assert.Equal(
            admitted.CurrentRaidId,
            coordinator.GetHandlerProjection(handler.AccessToken).CurrentRaidId);
    }

    [Fact]
    public void InsufficientSignalDoesNotChangeDutyOrDeadlineAndRegenerationAllowsRetry()
    {
        var clock = new ManualTime();
        var coordinator = new RaidCoordinator(clock);
        var handler = coordinator.EnrollHandler("raider-one", "one");
        coordinator.SetDuty(handler.AccessToken, false);
        coordinator.SetSignalForTesting(handler.AccessToken, 1);
        var deadline = handler.Projection.HomeAvailableAt;
        var failure = Assert.Throws<RaidCommandException>(() =>
            coordinator.ReadyUp(handler.AccessToken, new("cost")));
        Assert.Equal("InsufficientSignal", failure.Reason);
        var rejected = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.Equal(1, rejected.SignalCurrent);
        Assert.False(rejected.DutyEnabled);
        Assert.Equal(deadline, rejected.HomeAvailableAt);
        Assert.DoesNotContain(rejected.Comms, e => e.Kind == "HandlerReadyUp");

        clock.Now += TimeSpan.FromMinutes(60);
        var ready = coordinator.ReadyUp(handler.AccessToken, new("cost"));
        Assert.Equal(0, ready.SignalCurrent);
        Assert.True(ready.DutyEnabled);
        Assert.Equal(clock.Now, ready.HomeAvailableAt);
        Assert.Equal(0, coordinator.ReadyUp(handler.AccessToken, new("cost")).SignalCurrent);
        Assert.Equal("RaiderAlreadyQueued", Assert.Throws<RaidCommandException>(() =>
            coordinator.ReadyUp(handler.AccessToken, new("second"))).Reason);
    }

    [Fact]
    public void ConcurrentRetriesSpendSignalOnlyOnce()
    {
        var coordinator = new RaidCoordinator(new ManualTime());
        var handler = coordinator.EnrollHandler("raider-one", "one");
        Parallel.For(0, 10, _ => coordinator.ReadyUp(handler.AccessToken, new("same")));
        var result = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.Equal(1, result.SignalCurrent);
        Assert.Single(result.Comms, e => e.Kind == "HandlerReadyUp");
    }

    [Fact]
    public void ReadyUpRejectsInvalidCredentialsAndCommandIds()
    {
        var coordinator = new RaidCoordinator(new ManualTime());
        var handler = coordinator.EnrollHandler("raider-one", "one");
        Assert.Throws<RaidAccessException>(() => coordinator.ReadyUp("invalid", new("ready")));
        Assert.Throws<RaidCommandException>(() => coordinator.ReadyUp(handler.AccessToken, new("")));
        Assert.Throws<RaidCommandException>(() => coordinator.ReadyUp(handler.AccessToken, new(new string('x', 101))));
        Assert.True(coordinator.GetHandlerProjection(handler.AccessToken).CanReadyUp);
    }
}
