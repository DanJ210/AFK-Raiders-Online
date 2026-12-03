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
        Assert.Equal(1, page.NextSequence);
        Assert.False(page.HasMore);
        Assert.Equal(original.SourceEventId, Assert.Single(page.Entries).SourceEventId);
        Assert.Equal(1, store.PrivateEvents.Cursor("raider-1").LastSequence);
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
}

public sealed class InMemoryGameStateStoreContractTests : GameStateStoreContractTests
{
    protected override object CreateStoreInstance() => new InMemoryGameStateStore();
}
