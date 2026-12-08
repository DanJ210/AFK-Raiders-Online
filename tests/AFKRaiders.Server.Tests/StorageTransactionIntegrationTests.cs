using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class StorageTransactionIntegrationTests
{
    [Fact]
    public void DelayedSupportDoesNotCommitAnActionAfterAutonomousRaidTermination()
    {
        var clock = new ManualTime();
        var coordinator = CreateCoordinator(clock, new InMemoryGameStateStore());
        var handler = coordinator.EnrollHandler("raider-one", "enroll");
        coordinator.ReadyUp(handler.AccessToken, new("ready"));
        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        Assert.False(coordinator.GetHandlerProjection(handler.AccessToken).IsHome);
        coordinator.SetDuty(handler.AccessToken, false);
        coordinator.SetSignalForTesting(handler.AccessToken, 9);

        clock.Now += TimeSpan.FromMinutes(30);
        var error = Assert.Throws<RaidCommandException>(() =>
            coordinator.ExecuteSupportAction(handler.AccessToken, new("late-calm", "Calm")));
        Assert.Equal("RaiderNotInRaid", error.Reason);
        var projection = coordinator.GetHandlerProjection(handler.AccessToken);
        Assert.True(projection.IsHome);
        Assert.Equal(9, projection.SignalCurrent);
        Assert.NotNull(projection.LastReturnSummary);
        Assert.DoesNotContain(projection.FullJournal!, entry =>
            entry.Kind == "HandlerSupportAction" && entry.SourceEventId.Contains("late-calm"));
        var settlements = coordinator.GetSettlementTelemetry(handler.AccessToken).Records.Count;
        Assert.Throws<RaidCommandException>(() =>
            coordinator.ExecuteSupportAction(handler.AccessToken, new("late-calm", "Calm")));
        coordinator.AdvanceRaids();
        Assert.Equal(settlements, coordinator.GetSettlementTelemetry(handler.AccessToken).Records.Count);
    }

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

    [Fact]
    public void FailedHardDeletionRestoresAccountAndAllPrivateStoresBeforeRetry()
    {
        var clock = new ManualTime();
        var store = new ThrowingGameStateStore();
        var coordinator = CreateCoordinator(clock, store);
        var account = coordinator.CreateIdentityAccount("provider", "subject");
        var entry = new DomainLedgerEntry("entry", account.RaiderId, account.AccountId,
            "transaction", "test", clock.Now, CoinDelta: 1);
        Assert.True(store.Ledger.TryAppend(entry));
        store.RequestReceipts.Store(account.RaiderId, "test", "request", "receipt");
        coordinator.DeleteIdentityAccount(account.AccountId, account.SessionGeneration);
        var eventCount = store.PrivateEvents.Count(account.RaiderId);
        var ledgerBefore = store.Ledger.Read(account.RaiderId).ToArray();
        Assert.True(eventCount > 0);
        clock.Now += TimeSpan.FromDays(30);
        store.PrivateEvents.ThrowOnNextRemove();

        Assert.Throws<InvalidOperationException>(coordinator.CleanupDeletedIdentityAccounts);

        Assert.NotNull(coordinator.FindIdentityAccount("provider", "subject"));
        Assert.Equal(ledgerBefore, store.Ledger.Read(account.RaiderId));
        Assert.True(store.Ledger.Contains(account.RaiderId, "entry"));
        Assert.True(store.RequestReceipts.TryGet<string>(account.RaiderId, "test", "request", out var receipt));
        Assert.Equal("receipt", receipt);
        Assert.Equal(eventCount, store.PrivateEvents.Count(account.RaiderId));
        Assert.NotNull(store.Inventory.Get(account.RaiderId));
        Assert.NotNull(store.Balances.Get(account.RaiderId));

        coordinator.CleanupDeletedIdentityAccounts();
        coordinator.CleanupDeletedIdentityAccounts();
        Assert.Null(coordinator.FindIdentityAccount("provider", "subject"));
        Assert.Empty(store.Ledger.Read(account.RaiderId));
        Assert.False(store.Ledger.Contains(account.RaiderId, "entry"));
        Assert.False(store.RequestReceipts.TryGet<string>(account.RaiderId, "test", "request", out _));
        Assert.Equal(0, store.PrivateEvents.Count(account.RaiderId));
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
        private bool failRemove;

        public void ThrowNext(string kind) => failureKind = kind;
        public void ThrowOnNextRemove() => failRemove = true;
        public bool IncludeFullJournalInProjection => inner.IncludeFullJournalInProjection;
        public int Count(string raiderId) => inner.Count(raiderId);
        public PrivateJournalCursor Cursor(string raiderId) => inner.Cursor(raiderId);
        public IReadOnlyList<HandlerJournalEntryView> Read(string raiderId) => inner.Read(raiderId);
        public PagedCommsResponse Page(string raiderId, long? sinceSequence, int limit) =>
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
        public void Remove(string raiderId)
        {
            inner.Remove(raiderId);
            if (!failRemove) return;
            failRemove = false;
            throw new InvalidOperationException("Injected private-event removal failure.");
        }
        public int Prune(DateTimeOffset cutoffUtc) => inner.Prune(cutoffUtc);
    }
}
