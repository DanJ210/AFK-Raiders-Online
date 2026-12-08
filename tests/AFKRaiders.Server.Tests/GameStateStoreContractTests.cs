using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public abstract class GameStateStoreContractTests
{
    protected abstract object CreateStoreInstance();

    private IGameStateStore CreateStore() =>
        (IGameStateStore)CreateStoreInstance();

    private sealed record RaiderState(string RaiderId, string Slot);
    private sealed record WorldState(string RaidId);
    private sealed record RequestReceipt(string Value);

    [Fact]
    public void AccountsAndStateRepositoriesRoundTrip()
    {
        var store = CreateStore();
        var raider = new RaiderState("raider-1", "raider-one");
        var world = new WorldState("raid-1");
        store.Accounts.Add(new AccountRecord(
            "account-1",
            "raider-one",
            "token-hash",
            raider.RaiderId,
            ProviderIssuer: "https://issuer.example",
            ProviderSubjectHash: "subject-hash"));
        store.Raiders<RaiderState>().Add(raider.RaiderId, raider);
        store.Worlds<WorldState>().Add(world.RaidId, world);
        store.Worlds<WorldState>().ActiveAutonomousRaidId = world.RaidId;

        Assert.Equal("raider-1", store.Accounts.FindByAccessTokenHash("token-hash")?.RaiderId);
        Assert.Equal("account-1", store.Accounts.FindByProviderIdentity(
            "https://issuer.example", "subject-hash")?.AccountId);
        Assert.Equal(raider, store.Raiders<RaiderState>().FindBySlot("raider-one"));
        Assert.Equal(world, store.Worlds<WorldState>().Find("raid-1"));
        Assert.Equal("raid-1", store.Worlds<WorldState>().ActiveAutonomousRaidId);
        Assert.Throws<InvalidOperationException>(() => store.Accounts.Add(
            new AccountRecord(
                "account-2",
                "raider-two",
                "token-hash-2",
                "raider-2",
                ProviderIssuer: "https://issuer.example",
                ProviderSubjectHash: "subject-hash")));
    }

    [Fact]
    public void InventoryBalancesLedgerAndStockRoundTrip()
    {
        var store = CreateStore();
        var starter = ShopCatalog.CreateWeaponInstance(
            ShopCatalog.GetStarterWeapon(), "weapon-1");
        var inventory = store.Inventory.Ensure("raider-1", () => starter);
        inventory.SupplyStock["supply-1"] = 2;
        inventory.Stash.ReplaceItems([
            new ItemView("item-1", "catalog-1", "Item", 10, "Flavor")
        ]);
        inventory.EquippedWeaponInstanceId = "weapon-1";

        var balance = store.Balances.Ensure("raider-1");
        balance.Coins = 42;
        balance.FreeSignal = 4;
        balance.BankedSignal = 2;

        var stock = store.SharedStock<long, StockRecord>();
        stock.Add(123, new StockRecord("item", 1));
        var ledgerEntry = new DomainLedgerEntry(
            "ledger-1", "raider-1", "account-1", "transaction-1",
            "CoinsCredited", DateTimeOffset.UnixEpoch, CoinDelta: 42);
        Assert.True(store.Ledger.TryAppend(ledgerEntry));

        Assert.Same(inventory, store.Inventory.Get("raider-1"));
        Assert.Equal(2, inventory.SupplyStock["supply-1"]);
        Assert.Single(inventory.Stash.Items);
        Assert.Equal(42, store.Balances.Get("raider-1").Coins);
        Assert.Equal(2, store.Balances.Get("raider-1").BankedSignal);
        Assert.Equal(1, stock.Find(123)?.Quantity);
        Assert.Equal(ledgerEntry, Assert.Single(store.Ledger.Read("raider-1")));
        Assert.False(store.Ledger.TryAppend(ledgerEntry));
    }

    [Fact]
    public void RequestReceiptIsStoredAndReturned()
    {
        var store = CreateStore();
        var expected = new RequestReceipt("accepted");
        store.RequestReceipts.Store("account-1", "support-action", "request-1", expected);

        Assert.True(store.RequestReceipts.TryGet<RequestReceipt>(
            "account-1", "support-action", "request-1", out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SignalSpendUsesFreeBalanceBeforeBanked()
    {
        var balance = CreateStore().Balances.Ensure("raider-1");
        balance.FreeSignal = 2;
        balance.BankedSignal = 4;

        balance.SpendSignal(3);

        Assert.Equal(0, balance.FreeSignal);
        Assert.Equal(3, balance.BankedSignal);
    }

    [Fact]
    public void PrivateEventsUseAStableCursorAndUpdateBySourceId()
    {
        var store = CreateStore();
        using (var accountSeed = store.BeginUnitOfWork())
        {
            store.Accounts.Add(new AccountRecord(
                "account-1", "raider-one", "token-1", "raider-1"));
            accountSeed.Commit();
        }
        var original = Entry("event-1", sequence: 1, text: "original");
        var enrichment = original with
        {
            Text = "enriched",
            Flavor = "aside",
            NarrativeSource = "Generated",
            EnrichmentStatus = "Ready"
        };

        Assert.True(store.PrivateEvents.Upsert("raider-1", original));
        Assert.True(store.PrivateEvents.Upsert("raider-1", enrichment));
        Assert.Equal(1, store.PrivateEvents.Count("raider-1"));
        Assert.Equal("enriched", Assert.Single(store.PrivateEvents.Read("raider-1")).Text);

        var page = store.PrivateEvents.Page("raider-1", sinceSequence: 0, limit: 50);
        Assert.Equal(2, page.NextSequence);
        Assert.False(page.HasMore);
        Assert.Equal(original.SourceEventId, Assert.Single(page.Entries).SourceEventId);
        Assert.Equal(2, store.PrivateEvents.Cursor("raider-1").LastSequence);
    }

    [Fact]
    public void PrivateEventsDoNotAdvanceAfterRepeatingACommittedSource()
    {
        var store = CreateStore();
        var original = Entry("event-deduplicated", sequence: 1, text: "committed");
        using (var accountSeed = store.BeginUnitOfWork())
        {
            store.Accounts.Add(new AccountRecord(
                "account-deduplicated", "raider-deduplicated",
                "token-deduplicated", "raider-deduplicated"));
            store.PrivateEvents.Upsert("raider-deduplicated", original);
            accountSeed.Commit();
        }

        using (var repeat = store.BeginUnitOfWork(checkpoint: StorageCheckpoint.Events))
        {
            Assert.False(store.PrivateEvents.Upsert(
                "raider-deduplicated",
                original with { Sequence = 2 }));
            repeat.Commit();
        }

        Assert.Equal(1, store.PrivateEvents.Count("raider-deduplicated"));
        Assert.Equal(1, store.PrivateEvents.Cursor("raider-deduplicated").LastSequence);
        Assert.Equal(1, Assert.Single(store.PrivateEvents.Page(
            "raider-deduplicated", sinceSequence: 0, limit: 200).Entries).Sequence);
    }

    [Fact]
    public void PrivateEventPagingExcludesSupersededCommittedSourcesBeforeTheLimit()
    {
        var store = CreateStore();
        using (var seed = store.BeginUnitOfWork())
        {
            store.Accounts.Add(new AccountRecord(
                "account-paging", "raider-paging", "token-paging", "raider-paging"));
            for (var sequence = 1; sequence <= 300; sequence++)
                store.PrivateEvents.Upsert(
                    "raider-paging",
                    Entry($"event-{sequence}", sequence, $"event {sequence}"));
            seed.Commit();
        }

        store.PrivateEvents.Upsert(
            "raider-paging",
            Entry("event-1", 301, "enriched event 1"));

        var page = store.PrivateEvents.Page(
            "raider-paging", sinceSequence: 0, limit: 200);
        var reset = store.PrivateEvents.Page(
            "raider-paging", sinceSequence: null, limit: 200);

        Assert.Equal(200, page.Entries.Count);
        Assert.Equal(
            Enumerable.Range(2, 200).Select(value => (long)value),
            page.Entries.Select(entry => entry.Sequence));
        Assert.Equal(201, page.NextSequence);
        Assert.True(page.HasMore);
        Assert.Equal("initial_snapshot", reset.SnapshotReset);
        Assert.Equal(page.Entries, reset.Entries);
        Assert.Equal(page.NextSequence, reset.NextSequence);
    }

    [Fact]
    public void PrivateEventReconnectHonorsGapsAndExplicitRetentionReset()
    {
        var store = CreateStore();
        var now = DateTimeOffset.Parse("2026-12-07T12:00:00Z");
        using (var seed = store.BeginUnitOfWork())
        {
            store.Accounts.Add(new AccountRecord(
                "account-reconnect", "raider-reconnect", "token-reconnect", "raider-reconnect"));
            foreach (var (index, occurred) in new[]
                     {
                         now.AddMinutes(-1),
                         now.AddHours(-1),
                         now.AddDays(-1),
                         now.AddDays(-31)
                     }.Select((at, index) => (index, at)))
            {
                store.PrivateEvents.Upsert(
                    "raider-reconnect",
                    Entry($"event-{index}", index + 1, $"event {index}") with { At = occurred });
            }
            seed.Commit();
        }

        Assert.Equal(4, store.PrivateEvents.Page(
            "raider-reconnect", sinceSequence: 0, limit: 200).Entries.Count);
        Assert.Equal(
            new long[] { 2, 3, 4 },
            store.PrivateEvents.Page(
                "raider-reconnect", sinceSequence: 1, limit: 200)
                .Entries.Select(entry => entry.Sequence));
        Assert.Equal(
            new long[] { 3, 4 },
            store.PrivateEvents.Page(
                "raider-reconnect", sinceSequence: 2, limit: 200)
                .Entries.Select(entry => entry.Sequence));
        Assert.Equal(
            new long[] { 4 },
            store.PrivateEvents.Page(
                "raider-reconnect", sinceSequence: 3, limit: 200)
                .Entries.Select(entry => entry.Sequence));

        using (var recent = store.BeginUnitOfWork())
        {
            store.PrivateEvents.Upsert(
                "raider-reconnect",
                Entry("event-recent", 5, "recent") with { At = now });
            recent.Commit();
        }
        Assert.Equal(1, store.PrivateEvents.Prune(now.AddDays(-30)));
        var expired = store.PrivateEvents.Page(
            "raider-reconnect", sinceSequence: 0, limit: 200);
        Assert.Equal("cursor_expired", expired.SnapshotReset);
        Assert.Equal(4, expired.Cursor!.RetentionFloorSequence);
        Assert.Equal(5, Assert.Single(store.PrivateEvents.Page(
            "raider-reconnect", sinceSequence: 4, limit: 200).Entries).Sequence);
    }

    [Fact]
    public void UnitOfWorkRollbackLeavesNoPartialState()
    {
        var store = CreateStore();
        var transaction = store.BeginUnitOfWork();

        store.Accounts.Add(new AccountRecord(
            "account-rollback", "raider-one", "token-rollback", "raider-rollback"));
        store.Raiders<RaiderState>().Add(
            "raider-rollback", new RaiderState("raider-rollback", "raider-one"));
        store.Worlds<WorldState>().Add("raid-rollback", new WorldState("raid-rollback"));
        store.Worlds<WorldState>().ActiveAutonomousRaidId = "raid-rollback";
        store.SharedStock<long, StockRecord>().Add(9, new StockRecord("item", 1));
        store.Inventory.Ensure(
            "raider-rollback",
            () => ShopCatalog.CreateWeaponInstance(
                ShopCatalog.GetStarterWeapon(), "weapon-rollback"))
            .SupplyStock["supply-rollback"] = 1;
        store.Balances.Ensure("raider-rollback").Coins = 10;
        store.Ledger.TryAppend(new DomainLedgerEntry(
            "entry-rollback", "raider-rollback", "account-rollback",
            "transaction-rollback", "CoinsCredited", DateTimeOffset.UnixEpoch, CoinDelta: 10));
        store.RequestReceipts.Store(
            "account-rollback", "support", "request-rollback", new RequestReceipt("accepted"));
        store.PrivateEvents.Upsert(
            "raider-rollback", Entry("event-rollback", sequence: 1, text: "not committed"));

        transaction.Rollback();

        Assert.Null(store.Accounts.FindBySlot("raider-one"));
        Assert.Null(store.Raiders<RaiderState>().Find("raider-rollback"));
        Assert.Null(store.Worlds<WorldState>().Find("raid-rollback"));
        Assert.Null(store.Worlds<WorldState>().ActiveAutonomousRaidId);
        Assert.Null(store.SharedStock<long, StockRecord>().Find(9));
        Assert.Empty(store.Ledger.Read("raider-rollback"));
        Assert.Empty(store.PrivateEvents.Read("raider-rollback"));
        Assert.False(store.RequestReceipts.TryGet<RequestReceipt>(
            "account-rollback", "support", "request-rollback", out _));
        Assert.Throws<InvalidOperationException>(() => store.Inventory.Get("raider-rollback"));
        Assert.Throws<InvalidOperationException>(() => store.Balances.Get("raider-rollback"));
    }

    [Fact]
    public void UnitOfWorkRollbackRestoresExistingMutableAggregates()
    {
        var store = CreateStore();
        var raider = new MutableState("raider-existing", "raider-one", 1);
        var world = new MutableState("world-existing", "world-slot", 2);
        var stock = new MutableStock(4);
        store.Raiders<MutableState>().Add(raider.Id, raider);
        store.Worlds<MutableState>().Add(world.Id, world);
        store.SharedStock<long, MutableStock>().Add(42, stock);

        var transaction = store.BeginUnitOfWork();
        raider.Value = 10;
        world.Value = 20;
        stock.TryBuy(3);
        transaction.Rollback();

        Assert.Same(raider, store.Raiders<MutableState>().Find(raider.Id));
        Assert.Same(world, store.Worlds<MutableState>().Find(world.Id));
        Assert.Same(stock, store.SharedStock<long, MutableStock>().Find(42));
        Assert.Equal(1, raider.Value);
        Assert.Equal(2, world.Value);
        Assert.Equal(4, stock.Quantity);
    }

    [Fact]
    public void UnitOfWorkRollbackRestoresExistingWorldSimulation()
    {
        var store = CreateStore();
        var at = DateTimeOffset.UnixEpoch;
        var simulation = new RaidSimulation(
            "raid-existing", at, 7, fastPacing: true, useTableBackedLoot: false);
        simulation.AddRaider("player-one", "raider-one", at);
        store.Worlds<RaidSimulation>().Add(simulation.RaidId, simulation);

        var transaction = store.BeginUnitOfWork(checkpoint: StorageCheckpoint.WorldState);
        simulation.AddAutonomousRaider("player-two", "raider-two", at);
        Assert.Equal(2, simulation.ParticipantCount);
        transaction.Rollback();

        Assert.Same(simulation, store.Worlds<RaidSimulation>().Find(simulation.RaidId));
        Assert.Equal(1, simulation.ParticipantCount);
        Assert.Single(simulation.Project("player-one", at).Players);
    }

    [Fact]
    public void UnitOfWorkRollbackRestoresEventUpsertAndLedgerIndex()
    {
        var store = CreateStore();
        var original = Entry("event-existing", sequence: 1, text: "original");
        var committed = new DomainLedgerEntry(
            "ledger-existing", "raider-existing", "account-existing", "transaction-existing",
            "CoinsCredited", DateTimeOffset.UnixEpoch);
        using (var accountSeed = store.BeginUnitOfWork())
        {
            store.Accounts.Add(new AccountRecord(
                "account-existing", "raider-existing-slot", "token-existing", "raider-existing"));
            accountSeed.Commit();
        }
        store.PrivateEvents.Upsert("raider-existing", original);
        Assert.True(store.Ledger.TryAppend(committed));

        var transaction = store.BeginUnitOfWork(
            checkpoint: StorageCheckpoint.Events | StorageCheckpoint.Ledger);
        store.PrivateEvents.Upsert(
            "raider-existing", original with { Text = "changed during transaction" });
        store.Ledger.TryAppend(committed with { EntryId = "ledger-new" });
        transaction.Rollback();

        Assert.Equal("original", Assert.Single(
            store.PrivateEvents.Read("raider-existing")).Text);
        Assert.False(store.Ledger.Contains("raider-existing", "ledger-new"));
        Assert.True(store.Ledger.TryAppend(committed with { EntryId = "ledger-new" }));
    }

    private static HandlerJournalEntryView Entry(
        string sourceEventId,
        int sequence,
        string text) =>
        new(
            sequence,
            sourceEventId,
            null,
            DateTimeOffset.UnixEpoch,
            "TestEvent",
            "Hub",
            text);

    private sealed record StockRecord(string CatalogId, int Quantity);

    private sealed class MutableState(
        string id,
        string slot,
        int value) : ITransactionalAggregate
    {
        public string Id { get; } = id;
        public string Slot { get; } = slot;
        public int Value { get; set; } = value;

        public object SnapshotState() => Value;
        public void RestoreState(object snapshot) => Value = (int)snapshot;
    }

    private sealed class MutableStock(int quantity) : ITransactionalAggregate
    {
        public int Quantity { get; private set; } = quantity;

        public bool TryBuy(int count)
        {
            if (count <= 0 || count > Quantity) return false;
            Quantity -= count;
            return true;
        }

        public object SnapshotState() => Quantity;
        public void RestoreState(object snapshot) => Quantity = (int)snapshot;
    }
}

public sealed class InMemoryGameStateStoreContractTests : GameStateStoreContractTests
{
    protected override object CreateStoreInstance() => new InMemoryGameStateStore();
}
