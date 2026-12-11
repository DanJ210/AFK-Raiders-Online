using AFKRaiders.Server.Domain;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AFKRaiders.Server.Tests;

public sealed class AutonomousGameplayGateTests
{
    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-07T12:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static RaidCoordinator CreateCoordinator(
        ManualTime clock,
        HashSet<string> allowed,
        IGameStateStore? store = null,
        Action<PreparationVisitWriteStep>? afterPreparationVisitWrite = null,
        Func<int>? nextSeed = null,
        Func<string>? nextId = null,
        bool pacingEnabled = false,
        ILogger<RaidCoordinator>? logger = null)
    {
        var id = 0;
        return new RaidCoordinator(
            clock, null, null, null, false, nextSeed ?? (() => 0), 0,
            nextId ?? (() => $"{++id:x32}"), BalanceExperimentArm.Arm3Baseline,
            pacingEnabled: pacingEnabled,
            stateStore: store,
            canParticipateAutonomously: allowed.Contains,
            logger: logger,
            afterPreparationVisitWrite: afterPreparationVisitWrite);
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
        Assert.DoesNotContain(resumed.FullJournal!,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");
        var count = resumed.LatestPreparationDecisions!.Count;
        var coins = resumed.Coins;
        coordinator.AdvanceRaids();
        var repeated = coordinator.GetHandlerProjection(token);
        Assert.Equal(count, repeated.LatestPreparationDecisions!.Count);
        Assert.Equal(coins, repeated.Coins);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void PreparationWriteInterruptionsRollbackAndAdmitWithinOneNormalCycle(
        int stepValue)
    {
        var step = (PreparationVisitWriteStep)stepValue;
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var store = new RecoverableStore();
        var fault = new OneShotWriteFault(step);
        var coordinator = CreateCoordinator(
            clock, allowed, store, afterPreparationVisitWrite: fault.After);
        var account = coordinator.CreateIdentityAccount("issuer", $"interrupted-{step}");
        var token = coordinator.GetIdentityAccessToken(account.AccountId, account.SessionGeneration);
        allowed.Add(account.AccountId);
        fault.Arm();
        clock.Now += TimeSpan.FromMinutes(10);

        Assert.Throws<InvalidOperationException>(() => coordinator.AdvanceRaids());

        store.RoundTripRaiders();
        coordinator = CreateCoordinator(clock, allowed, store);
        coordinator.AdvanceRaids();
        var prepared = coordinator.GetHandlerProjection(token);
        Assert.True(prepared.IsHome);
        Assert.Null(prepared.CurrentRaidId);
        Assert.Contains(prepared.LatestPreparationDecisions!,
            decision => decision.Kind == "PreparationReady");

        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        var admitted = coordinator.GetHandlerProjection(token);
        Assert.False(admitted.IsHome);
        Assert.NotNull(admitted.CurrentRaidId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void PacedPreparationWriteInterruptionsRollbackTheWholeVisit(
        int stepValue)
    {
        var step = (PreparationVisitWriteStep)stepValue;
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var store = new RecoverableStore();
        var fault = new OneShotWriteFault(step);
        var coordinator = CreateCoordinator(
            clock, allowed, store, afterPreparationVisitWrite: fault.After);
        var account = coordinator.CreateIdentityAccount("issuer", $"paced-{step}");
        var token = coordinator.GetIdentityAccessToken(account.AccountId, account.SessionGeneration);
        allowed.Add(account.AccountId);
        fault.Arm();

        Assert.Throws<InvalidOperationException>(() =>
            coordinator.ResetPreparationForTesting(token, 500, clock.Now));

        store.RoundTripRaiders();
        clock.Now += TimeSpan.FromMinutes(10);
        coordinator = CreateCoordinator(clock, allowed, store);
        coordinator.AdvanceRaids();
        var prepared = coordinator.GetHandlerProjection(token);
        Assert.True(prepared.IsHome);
        Assert.Contains(prepared.LatestPreparationDecisions!,
            decision => decision.Kind == "PreparationReady");
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void OrphanRecoveryWriteInterruptionsRollbackMarkerAndPrivateFact(
        int stepValue)
    {
        var step = (PreparationVisitWriteStep)stepValue;
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var store = CreateOrphanStore(clock, allowed, $"recovery-{step}", out var token);
        var fault = new OneShotWriteFault(step);
        fault.Arm();

        Assert.Throws<InvalidOperationException>(() => CreateCoordinator(
            clock, allowed, store, afterPreparationVisitWrite: fault.After));
        Assert.DoesNotContain(store.PrivateEvents.Read(token.RaiderId),
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");

        var coordinator = CreateCoordinator(clock, allowed, store);
        var recovered = coordinator.GetHandlerProjection(token.AccessToken);
        Assert.True(recovered.IsHome);
        Assert.Single(recovered.FullJournal!,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");

        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        Assert.False(coordinator.GetHandlerProjection(token.AccessToken).IsHome);
    }

    [Fact]
    public void RecoveryRollbackPreservesAnotherRaidersRestoredErrandsOnSameStoreRetry()
    {
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var store = new RecoverableStore();
        var coordinator = CreateCoordinator(clock, allowed, store);
        var valid = coordinator.CreateIdentityAccount("issuer", "valid-restored");
        var orphan = coordinator.CreateIdentityAccount("issuer", "later-orphan");
        var validToken = coordinator.GetIdentityAccessToken(
            valid.AccountId, valid.SessionGeneration);
        var orphanToken = coordinator.GetIdentityAccessToken(
            orphan.AccountId, orphan.SessionGeneration);
        allowed.Add(valid.AccountId);
        allowed.Add(orphan.AccountId);
        coordinator.ResetPreparationForTesting(validToken, 500, clock.Now);
        coordinator.ResetPreparationForTesting(orphanToken, 500, clock.Now);
        coordinator.DropPreparationErrandsForTesting(orphanToken);
        store.RoundTripRaiders();
        var fault = new OneShotWriteFault(
            PreparationVisitWriteStep.OrphanFactStored);
        fault.Arm();

        Assert.Throws<InvalidOperationException>(() => CreateCoordinator(
            clock, allowed, store, afterPreparationVisitWrite: fault.After));

        coordinator = CreateCoordinator(clock, allowed, store);
        var validBeforeDue = coordinator.GetHandlerProjection(validToken);
        var orphanBeforeAdmission = coordinator.GetHandlerProjection(orphanToken);
        Assert.Empty(validBeforeDue.LatestPreparationDecisions!);
        Assert.DoesNotContain(validBeforeDue.FullJournal!,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");
        Assert.Single(orphanBeforeAdmission.FullJournal!,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");

        clock.Now += TimeSpan.FromMinutes(10);
        coordinator.AdvanceRaids();
        var validAfterDue = coordinator.GetHandlerProjection(validToken);
        Assert.Contains(validAfterDue.LatestPreparationDecisions!,
            decision => decision.Kind == "PreparationReady");
        Assert.DoesNotContain(validAfterDue.FullJournal!,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");
    }

    [Fact]
    public void OrphanRecoveryDrawsNoRngChangesNoOwnedStateAndPersistsOnePrivateDetail()
    {
        var clock = new ManualTime();
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var logger = new RecordingLogger<RaidCoordinator>();
        var store = CreateOrphanStore(clock, allowed, "owned-state", out var token);
        var beforeState = token.OwnedState;
        var seedDraws = 0;
        var idDraws = 0;

        var coordinator = CreateCoordinator(
            clock,
            allowed,
            store,
            nextSeed: () =>
            {
                seedDraws++;
                return 101;
            },
            nextId: () =>
            {
                idDraws++;
                return $"unexpected-{idDraws}";
            },
            pacingEnabled: true,
            logger: logger);
        var recovered = coordinator.GetHandlerProjection(token.AccessToken);

        Assert.Equal(beforeState, OwnedStateJson(recovered));
        Assert.Equal(0, seedDraws);
        Assert.Equal(0, idDraws);
        var detail = Assert.Single(recovered.FullJournal!,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");
        Assert.Equal("Details", detail.Channel);
        Assert.Equal("preparation_orphan_completed_as_is", detail.Reason);
        Assert.Contains(logger.Messages, message =>
            message.Contains("Admission watchdog recovery", StringComparison.Ordinal)
            && message.Contains("EconomyActionsReplayed=false", StringComparison.Ordinal));
        Assert.DoesNotContain(
            coordinator.GetHandlerComms(
                coordinator.GetIdentityAccessToken(
                    token.Observer.AccountId, token.Observer.SessionGeneration),
                sinceSequence: 0,
                limit: 200).Entries,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");

        store.RoundTripRaiders();
        coordinator = CreateCoordinator(clock, allowed, store, pacingEnabled: true);
        var repeated = coordinator.GetHandlerProjection(token.AccessToken);
        Assert.Single(repeated.FullJournal!,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");

        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        var admitted = coordinator.GetHandlerProjection(token.AccessToken);
        Assert.False(admitted.IsHome);
        Assert.NotNull(admitted.CurrentRaidId);
    }

    private static RecoverableStore CreateOrphanStore(
        ManualTime clock,
        HashSet<string> allowed,
        string subject,
        out OrphanAccess access)
    {
        var store = new RecoverableStore();
        var coordinator = CreateCoordinator(clock, allowed, store);
        var account = coordinator.CreateIdentityAccount("issuer", subject);
        var token = coordinator.GetIdentityAccessToken(
            account.AccountId, account.SessionGeneration);
        var other = coordinator.CreateIdentityAccount("issuer", $"{subject}-observer");
        allowed.Add(account.AccountId);
        coordinator.ResetPreparationForTesting(token, 500, clock.Now);
        coordinator.DropPreparationErrandsForTesting(token);
        clock.Now += TimeSpan.FromMinutes(10);
        var ownedState = OwnedStateJson(
            coordinator.GetHandlerProjection(token));
        store.RoundTripRaiders();
        access = new OrphanAccess(account.RaiderId, token, other, ownedState);
        return store;
    }

    private static string OwnedStateJson(HandlerProjection projection) =>
        JsonSerializer.Serialize(new
        {
            projection.Coins,
            projection.SignalCurrent,
            projection.SignalMax,
            projection.Stash,
            projection.StashValue,
            projection.StashCount,
            projection.EquippedWeapon,
            projection.OwnedWeapons,
            projection.SupplyStock,
            projection.StagedSupplies,
            projection.Shield,
            projection.TraderStock,
            projection.Stats,
            projection.LatestPreparationDecisions,
            projection.PendingEconomyNudge
        });

    private sealed record OrphanAccess(
        string RaiderId,
        string AccessToken,
        AccountRecord Observer,
        string OwnedState);

    private sealed class OneShotWriteFault(PreparationVisitWriteStep target)
    {
        private bool armed;

        public void Arm() => armed = true;

        public void After(PreparationVisitWriteStep step)
        {
            if (!armed || step != target) return;
            armed = false;
            throw new InvalidOperationException($"Simulated interruption after {step}.");
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull =>
            null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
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
