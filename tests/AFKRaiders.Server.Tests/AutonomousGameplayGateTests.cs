using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class AutonomousGameplayGateTests
{
    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-07T12:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static RaidCoordinator CreateCoordinator(
        ManualTime clock, HashSet<string> allowed, IGameStateStore? store = null)
    {
        var id = 0;
        return new RaidCoordinator(clock, null, null, null, false, () => 0, 0,
            () => $"{++id:x32}", BalanceExperimentArm.Arm3Baseline,
            stateStore: store,
            canParticipateAutonomously: allowed.Contains);
    }

    [Fact]
    public void IdentityEnrollmentWaitsForAccessBeforePreparingOrJoining()
    {
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var coordinator = CreateCoordinator(clock, allowed);
        var denied = coordinator.CreateIdentityAccount("issuer", "denied");
        var permitted = coordinator.CreateIdentityAccount("issuer", "permitted");
        var deniedToken = coordinator.GetIdentityAccessToken(denied.AccountId, denied.SessionGeneration);
        var permittedToken = coordinator.GetIdentityAccessToken(permitted.AccountId, permitted.SessionGeneration);
        allowed.Add(permitted.AccountId);

        clock.Now += TimeSpan.FromMinutes(11);
        coordinator.AdvanceRaids();
        var deniedView = coordinator.GetHandlerProjection(deniedToken);
        var permittedView = coordinator.GetHandlerProjection(permittedToken);
        Assert.True(deniedView.IsHome);
        Assert.Null(deniedView.CurrentRaidId);
        Assert.Empty(deniedView.LatestPreparationDecisions!);
        Assert.False(permittedView.IsHome);
        Assert.NotEmpty(permittedView.LatestPreparationDecisions!);
        Assert.Single(permittedView.Raid!.Players);

        allowed.Add(denied.AccountId);
        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        deniedView = coordinator.GetHandlerProjection(deniedToken);
        Assert.NotEmpty(deniedView.LatestPreparationDecisions!);
        Assert.False(deniedView.IsHome);
    }

    [Fact]
    public void RevokedParticipantSettlesOnceButDoesNotPrepareOrReadmitUntilAllowed()
    {
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var coordinator = CreateCoordinator(clock, allowed);
        var account = coordinator.CreateIdentityAccount("issuer", "participant");
        var token = coordinator.GetIdentityAccessToken(account.AccountId, account.SessionGeneration);
        allowed.Add(account.AccountId);
        clock.Now += TimeSpan.FromMinutes(11);
        coordinator.AdvanceRaids();
        var active = coordinator.GetHandlerProjection(token);
        Assert.False(active.IsHome);
        var raidId = active.CurrentRaidId;
        allowed.Clear();

        clock.Now += TimeSpan.FromMinutes(40);
        coordinator.AdvanceRaids();
        var settled = coordinator.GetHandlerProjection(token);
        Assert.True(settled.IsHome);
        Assert.Null(settled.CurrentRaidId);
        Assert.Equal(raidId, settled.LastReturnSummary!.RaidId);
        Assert.DoesNotContain(settled.LatestPreparationDecisions!,
            decision => decision.At >= settled.LastReturnSummary.ExtractedAt
                && decision.Kind != "FoundWeapon");
        var coins = settled.Coins;
        var stash = settled.StashCount;
        coordinator.AdvanceRaids();
        var repeated = coordinator.GetHandlerProjection(token);
        Assert.Equal(coins, repeated.Coins);
        Assert.Equal(stash, repeated.StashCount);
        Assert.Equal(raidId, repeated.LastReturnSummary!.RaidId);

        allowed.Add(account.AccountId);
        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        var resumed = coordinator.GetHandlerProjection(token);
        Assert.NotEmpty(resumed.LatestPreparationDecisions!);
        Assert.False(resumed.IsHome);
        Assert.NotEqual(raidId, resumed.CurrentRaidId);
    }

    [Fact]
    public void RevokedPendingErrandsCannotCommitViaAnotherRaidersTraderPriority()
    {
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var coordinator = CreateCoordinator(clock, allowed);
        var first = coordinator.CreateIdentityAccount("issuer", "first");
        var second = coordinator.CreateIdentityAccount("issuer", "second");
        var firstToken = coordinator.GetIdentityAccessToken(first.AccountId, first.SessionGeneration);
        var secondToken = coordinator.GetIdentityAccessToken(second.AccountId, second.SessionGeneration);
        allowed.Add(first.AccountId);
        allowed.Add(second.AccountId);
        coordinator.ResetPreparationForTesting(firstToken, 500, clock.Now);
        coordinator.ResetPreparationForTesting(secondToken, 500, clock.Now.AddSeconds(1));
        allowed.Remove(first.AccountId);

        clock.Now += TimeSpan.FromMinutes(5);
        coordinator.AdvanceRaids();
        var blocked = coordinator.GetHandlerProjection(firstToken);
        var active = coordinator.GetHandlerProjection(secondToken);
        Assert.Empty(blocked.LatestPreparationDecisions!);
        Assert.Equal(500, blocked.Coins);
        Assert.NotEmpty(active.LatestPreparationDecisions!);
        Assert.Contains(active.LatestPreparationDecisions!,
            decision => decision.Kind is "PreparationWeaponPurchase" or "PreparationSupplyPurchase");

        allowed.Add(first.AccountId);
        coordinator.AdvanceRaids();
        var resumed = coordinator.GetHandlerProjection(firstToken);
        Assert.NotEmpty(resumed.LatestPreparationDecisions!);
        var count = resumed.LatestPreparationDecisions!.Count;
        coordinator.AdvanceRaids();
        Assert.Equal(count, coordinator.GetHandlerProjection(firstToken).LatestPreparationDecisions!.Count);
    }

    [Fact]
    public void RestoredPacedErrandsWaitForAccessBeforeCommitting()
    {
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var store = new RecoverableStore();
        var coordinator = CreateCoordinator(clock, allowed, store);
        var account = coordinator.CreateIdentityAccount("issuer", "restored");
        var token = coordinator.GetIdentityAccessToken(account.AccountId, account.SessionGeneration);
        allowed.Add(account.AccountId);
        coordinator.ResetPreparationForTesting(token, 500, clock.Now);
        store.RoundTripRaiders();
        allowed.Clear();

        coordinator = CreateCoordinator(clock, allowed, store);
        clock.Now += TimeSpan.FromMinutes(5);
        coordinator.AdvanceRaids();
        var blocked = coordinator.GetHandlerProjection(token);
        Assert.Empty(blocked.LatestPreparationDecisions!);
        Assert.Equal(500, blocked.Coins);
        Assert.True(blocked.IsHome);

        allowed.Add(account.AccountId);
        clock.Now += TimeSpan.FromMinutes(4);
        coordinator.AdvanceRaids();
        var resumed = coordinator.GetHandlerProjection(token);
        Assert.Contains(resumed.LatestPreparationDecisions!,
            decision => decision.Kind == "PreparationReady");
        var count = resumed.LatestPreparationDecisions!.Count;
        var coins = resumed.Coins;
        coordinator.AdvanceRaids();
        var repeated = coordinator.GetHandlerProjection(token);
        Assert.Equal(count, repeated.LatestPreparationDecisions!.Count);
        Assert.Equal(coins, repeated.Coins);
    }

    [Fact]
    public void AdmissionWatchdogReportsAnEmptyPreparationQueueAcrossRestartWithoutForcingAdmission()
    {
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var store = new RecoverableStore();
        var coordinator = CreateCoordinator(clock, allowed, store);
        var account = coordinator.CreateIdentityAccount("issuer", "orphaned");
        var token = coordinator.GetIdentityAccessToken(account.AccountId, account.SessionGeneration);
        allowed.Add(account.AccountId);
        coordinator.ResetPreparationForTesting(token, 500, clock.Now);
        coordinator.DropPreparationErrandsForTesting(token);
        var before = coordinator.GetHandlerProjection(token);

        clock.Now += TimeSpan.FromMinutes(10)
            + RaidCoordinator.AdmissionWatchdogLimit
            + TimeSpan.FromMinutes(1);
        coordinator.AdvanceRaids();
        var warned = coordinator.GetHandlerProjection(token);
        Assert.True(warned.IsHome);
        Assert.Null(warned.CurrentRaidId);
        Assert.Equal("Gate delayed", warned.Now!.Phase);
        Assert.Contains("ready stamp", warned.Now.Sentence);
        Assert.Equal(before.Coins, warned.Coins);
        Assert.Equal(before.StashCount, warned.StashCount);
        Assert.Equal(before.StagedSupplies, warned.StagedSupplies);
        Assert.Equal(before.SupplyStock, warned.SupplyStock);
        Assert.Equal(before.OwnedWeapons, warned.OwnedWeapons);

        store.RoundTripRaiders();
        coordinator = CreateCoordinator(clock, allowed, store);
        coordinator.AdvanceRaids();
        var restarted = coordinator.GetHandlerProjection(token);
        Assert.True(restarted.IsHome);
        Assert.Null(restarted.CurrentRaidId);
        Assert.Equal("Gate delayed", restarted.Now!.Phase);
    }

    private sealed class RecoverableStore : IGameStateStore, IActiveRaidRecoveryStore
    {
        private readonly InMemoryGameStateStore inner = new();
        private Action? roundTripRaiders;
        public IAccountStore Accounts => inner.Accounts;
        public IInventoryStore Inventory => inner.Inventory;
        public IBalanceStore Balances => inner.Balances;
        public IDomainLedgerStore Ledger => inner.Ledger;
        public IRequestReceiptStore RequestReceipts => inner.RequestReceipts;
        public IPrivateEventStore PrivateEvents => inner.PrivateEvents;
        public IReadOnlyList<ActiveRaidRecovery> PendingRaidRecoveries => [];
        public string PersistenceName => "Test";
        public void RestorePreAdmissionState(ActiveRaidRecovery recovery) =>
            throw new InvalidOperationException("No raid recovery is expected.");

        public IRaiderStateStore<TState> Raiders<TState>()
        {
            var store = inner.Raiders<TState>();
            roundTripRaiders = () =>
            {
                var entries = ((IPersistentStateStore)store).PersistentEntries();
                foreach (var entry in entries)
                {
                    if (!RaidCoordinator.TrySerializeDurableRaiderState(typeof(TState), entry.Value, out var json)
                        || !RaidCoordinator.TryDeserializeDurableRaiderState(typeof(TState), json, out var restored))
                        throw new InvalidOperationException("Could not round-trip the Raider state.");
                    store.Remove((string)entry.Key);
                    store.Add((string)entry.Key, (TState)restored!);
                }
            };
            return store;
        }

        public void RoundTripRaiders() => roundTripRaiders!();
        public IRaidWorldStateStore<TState> Worlds<TState>() => inner.Worlds<TState>();
        public ISharedStockStore<TKey, TStock> SharedStock<TKey, TStock>() where TKey : notnull =>
            inner.SharedStock<TKey, TStock>();
        public IStorageUnitOfWork BeginUnitOfWork(
            bool captureRollback = true, StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
            inner.BeginUnitOfWork(captureRollback, checkpoint);
        public void CaptureUnitOfWorkSnapshot(StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
            inner.CaptureUnitOfWorkSnapshot(checkpoint);
    }
}
