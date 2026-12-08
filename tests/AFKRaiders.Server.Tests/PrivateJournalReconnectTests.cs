using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class PrivateJournalReconnectTests
{
    [Fact]
    public void ExpiredCursorReturnsReplacementSnapshotAndResetSequence()
    {
        var clock = new JournalClock(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var store = new InMemoryGameStateStore();
        var coordinator = new RaidCoordinator(
            clock, null, null, null, false,
            () => 104729, 8675309, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: store);
        var handler = coordinator.EnrollHandler("raider-one");
        var oldSequence = store.PrivateEvents.Cursor(
            handler.Projection.PlayerId).LastSequence + 1;
        store.PrivateEvents.Upsert(
            handler.Projection.PlayerId,
            new HandlerJournalEntryView(
                oldSequence,
                "expired:source",
                null,
                clock.Now.AddDays(-31),
                "ExpiredPrivateEvent",
                "Diary",
                "expired private entry"));

        Assert.Equal(1, coordinator.CleanupPrivateEventRetention());
        var response = coordinator.GetHandlerComms(
            handler.AccessToken, sinceSequence: 0, limit: 200);

        Assert.Equal("cursor_expired", response.SnapshotReset);
        Assert.Equal(handler.Projection.PlayerId, response.Snapshot!.PlayerId);
        Assert.Equal(oldSequence, response.Cursor!.RetentionFloorSequence);
        Assert.Equal(oldSequence, response.NextSequence);
    }

    [Fact]
    public void RetentionPrunesCopiedCommsFromReplacementSnapshots()
    {
        var clock = new JournalClock(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var coordinator = new RaidCoordinator(
            clock, null, null, null, false,
            () => 104729, 8675309, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new InMemoryGameStateStore());
        var handler = coordinator.EnrollHandler("raider-one");
        coordinator.SetDuty(handler.AccessToken, false);
        clock.Now += TimeSpan.FromMinutes(11);
        coordinator.AdvanceRaids();
        Assert.Contains(
            coordinator.GetHandlerProjection(handler.AccessToken).Comms,
            entry => entry.Kind is "HubReady" or "HubActivity");

        clock.Now += TimeSpan.FromDays(31);
        Assert.True(coordinator.CleanupPrivateEventRetention() > 0);
        var response = coordinator.GetHandlerComms(
            handler.AccessToken, sinceSequence: 0, limit: 200);

        Assert.NotNull(response.SnapshotReset);
        Assert.Empty(response.Snapshot!.Comms);
    }

    private sealed class JournalClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
