using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class StorageTransactionIntegrationTests
{
    [Fact]
    public void FailedExistingWorldAdmissionRestoresRaiderAndSimulation()
    {
        var clock = new ManualTime();
        var store = new ThrowingGameStateStore();
        var coordinator = CreateCoordinator(clock, store);
        var handler = coordinator.EnrollHandler("raider-one", "enroll");
        var before = coordinator.GetHandlerProjection(handler.AccessToken);
        coordinator.ReadyUp(handler.AccessToken, new("ready"));
        clock.Now += TimeSpan.FromSeconds(30);
        store.PrivateEvents.ThrowNext("RaidAdmission");

        Assert.Throws<InvalidOperationException>(coordinator.AdvanceRaids);

        var rolledBack = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.True(rolledBack.IsHome);
        Assert.Null(rolledBack.CurrentRaidId);
        Assert.Equal(before.OwnedWeapons, rolledBack.OwnedWeapons);
        Assert.Equal(before.SupplyStock, rolledBack.SupplyStock);
        Assert.Equal(before.StagedSupplies, rolledBack.StagedSupplies);

        coordinator.AdvanceRaids();
        var admitted = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.False(admitted.IsHome);
        Assert.NotNull(admitted.Raid);
        Assert.Single(admitted.Raid.Players);
    }

    [Fact]
    public void FailedSupportActionRestoresRaiderWorldAndBalancesTogether()
    {
        var clock = new ManualTime();
        var store = new ThrowingGameStateStore();
        var coordinator = CreateCoordinator(clock, store);
        var handler = coordinator.EnrollHandler("raider-one", "enroll");
        coordinator.ReadyUp(handler.AccessToken, new("ready"));
        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        var before = coordinator.GetHandlerProjection(handler.AccessToken);
        store.PrivateEvents.ThrowNext("HandlerSupportAction");

        Assert.Throws<InvalidOperationException>(() =>
            coordinator.ExecuteSupportAction(handler.AccessToken, new("calm", "Calm")));

        var rolledBack = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.Equal(before.SignalCurrent, rolledBack.SignalCurrent);
        Assert.Equal(before.Raid!.Revision, rolledBack.Raid!.Revision);
        Assert.Equal(before.Raid.MyGreed, rolledBack.Raid.MyGreed);
        Assert.Equal(before.Raid.MyMood, rolledBack.Raid.MyMood);

        var retried = coordinator.ExecuteSupportAction(
            handler.AccessToken, new("calm", "Calm"));
        Assert.True(retried.Success);
        Assert.True(
            coordinator.GetHandlerProjection(handler.AccessToken).Raid!.Revision
            > before.Raid.Revision);
    }

    private static RaidCoordinator CreateCoordinator(
        TimeProvider clock,
        IGameStateStore store) =>
        new(
            clock,
            null,
            null,
            null,
            fastPacing: false,
            nextSeed: () => 0,
            traderSeed: null,
            nextId: null,
            balanceExperimentArm: BalanceExperimentArm.Arm3Baseline,
            stateStore: store);

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-10-16T12:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class ThrowingGameStateStore : IGameStateStore
    {
        private readonly InMemoryGameStateStore inner = new();
        private readonly ThrowingPrivateEventStore privateEvents;

        public ThrowingGameStateStore()
        {
            privateEvents = new(inner.PrivateEvents);
        }

        public ThrowingPrivateEventStore PrivateEvents => privateEvents;
        public IAccountStore Accounts => inner.Accounts;
        public IInventoryStore Inventory => inner.Inventory;
        public IBalanceStore Balances => inner.Balances;
        public IDomainLedgerStore Ledger => inner.Ledger;
        public IRequestReceiptStore RequestReceipts => inner.RequestReceipts;
        IPrivateEventStore IGameStateStore.PrivateEvents => privateEvents;
        public IRaiderStateStore<TState> Raiders<TState>() => inner.Raiders<TState>();
        public IRaidWorldStateStore<TState> Worlds<TState>() => inner.Worlds<TState>();
        public ISharedStockStore<TKey, TStock> SharedStock<TKey, TStock>()
            where TKey : notnull => inner.SharedStock<TKey, TStock>();
        public IStorageUnitOfWork BeginUnitOfWork(
            bool captureRollback = true,
            StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
            inner.BeginUnitOfWork(captureRollback, checkpoint);
        public void CaptureUnitOfWorkSnapshot(
            StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
            inner.CaptureUnitOfWorkSnapshot(checkpoint);
    }

    private sealed class ThrowingPrivateEventStore(IPrivateEventStore inner) : IPrivateEventStore
    {
        private string? failureKind;

        public void ThrowNext(string kind) => failureKind = kind;
        public int Count(string raiderId) => inner.Count(raiderId);
        public PrivateJournalCursor Cursor(string raiderId) => inner.Cursor(raiderId);
        public IReadOnlyList<HandlerJournalEntryView> Read(string raiderId) => inner.Read(raiderId);
        public PagedCommsResponse Page(string raiderId, int sinceSequence, int limit) =>
            inner.Page(raiderId, sinceSequence, limit);
        public bool Upsert(string raiderId, HandlerJournalEntryView entry)
        {
            if (entry.Kind == failureKind)
            {
                failureKind = null;
                throw new InvalidOperationException("Injected private-event failure.");
            }
            return inner.Upsert(raiderId, entry);
        }
    }
}
