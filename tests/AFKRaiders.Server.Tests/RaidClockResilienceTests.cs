using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Realtime;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;

namespace AFKRaiders.Server.Tests;

public sealed class RaidClockResilienceTests
{
    [Fact]
    public async Task OneTickFailureDoesNotStopLaterAdmission()
    {
        var time = new ManualClock();
        var store = new FailOnceGameStateStore();
        var coordinator = new RaidCoordinator(
            time,
            null,
            null,
            null,
            fastPacing: true,
            nextSeed: () => 1,
            traderSeed: null,
            nextId: null,
            balanceExperimentArm: BalanceExperimentArm.Arm3Baseline,
            stateStore: store);
        var first = coordinator.EnrollHandler("raider-one", "clock-first");
        var second = coordinator.EnrollHandler("raider-two", "clock-second");
        time.Now = time.Now.AddSeconds(30);
        store.ThrowNextUnitOfWork();
        var clock = new RaidClock(
            coordinator,
            new NoopHubContext(),
            TimeProvider.System,
            NullLogger<RaidClock>.Instance);

        await clock.StartAsync(CancellationToken.None);
        try
        {
            for (var attempt = 0; attempt < 30; attempt++)
            {
                await Task.Delay(100);
                if (coordinator.GetHandlerProjection(second.AccessToken).CurrentRaidId is not null)
                    break;
            }

            Assert.NotNull(coordinator.GetHandlerProjection(first.AccessToken).CurrentRaidId);
            Assert.NotNull(coordinator.GetHandlerProjection(second.AccessToken).CurrentRaidId);
            Assert.Equal(
                coordinator.GetHandlerProjection(first.AccessToken).CurrentRaidId,
                coordinator.GetHandlerProjection(second.AccessToken).CurrentRaidId);
        }
        finally
        {
            await clock.StopAsync(CancellationToken.None);
        }
    }

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-11T12:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FailOnceGameStateStore : IGameStateStore
    {
        private readonly InMemoryGameStateStore inner = new();
        private bool fail;

        public IAccountStore Accounts => inner.Accounts;
        public IInventoryStore Inventory => inner.Inventory;
        public IBalanceStore Balances => inner.Balances;
        public IDomainLedgerStore Ledger => inner.Ledger;
        public IRequestReceiptStore RequestReceipts => inner.RequestReceipts;
        public IPrivateEventStore PrivateEvents => inner.PrivateEvents;
        public string PersistenceName => "FailOnce";

        public void ThrowNextUnitOfWork() => fail = true;

        public IRaiderStateStore<TState> Raiders<TState>() => inner.Raiders<TState>();
        public IRaidWorldStateStore<TState> Worlds<TState>() => inner.Worlds<TState>();
        public ISharedStockStore<TKey, TStock> SharedStock<TKey, TStock>()
            where TKey : notnull => inner.SharedStock<TKey, TStock>();

        public IStorageUnitOfWork BeginUnitOfWork(
            bool captureRollback = true,
            StorageCheckpoint checkpoint = StorageCheckpoint.All)
        {
            if (fail)
            {
                fail = false;
                throw new InvalidOperationException("Injected clock tick fault.");
            }
            return inner.BeginUnitOfWork(captureRollback, checkpoint);
        }

        public void CaptureUnitOfWorkSnapshot(StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
            inner.CaptureUnitOfWorkSnapshot(checkpoint);
    }

    private sealed class NoopHubContext : IHubContext<RaidHub>
    {
        public IHubClients Clients { get; } = new NoopHubClients();
        public IGroupManager Groups { get; } = new NoopGroupManager();
    }

    private sealed class NoopHubClients : IHubClients
    {
        private readonly IClientProxy proxy = new NoopClientProxy();
        public IClientProxy All => proxy;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => proxy;
        public IClientProxy Client(string connectionId) => proxy;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => proxy;
        public IClientProxy Group(string groupName) => proxy;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => proxy;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => proxy;
        public IClientProxy User(string userId) => proxy;
        public IClientProxy Users(IReadOnlyList<string> userIds) => proxy;
    }

    private sealed class NoopClientProxy : IClientProxy
    {
        public Task SendCoreAsync(
            string method,
            object?[] args,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class NoopGroupManager : IGroupManager
    {
        public Task AddToGroupAsync(
            string connectionId,
            string groupName,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public Task RemoveFromGroupAsync(
            string connectionId,
            string groupName,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
