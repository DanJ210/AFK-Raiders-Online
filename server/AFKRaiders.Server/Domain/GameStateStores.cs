using System.Text.Json;

namespace AFKRaiders.Server.Domain;

internal interface IStorageUnitOfWork : IDisposable
{
    void Commit();
    void Rollback();
}

internal interface IRulesVersionedStateStore
{
    void UseRulesVersion(string rulesVersion);
}

internal interface IAccountStore
{
    AccountRecord? FindBySlot(string slot);
    AccountRecord? FindByAccountId(string accountId);
    AccountRecord? FindByAccessTokenHash(string accessTokenHash);
    AccountRecord? FindByProviderIdentity(string issuer, string subjectHash);
    IReadOnlyList<AccountRecord> All();
    void Add(AccountRecord account);
    void Replace(AccountRecord account);
    void Remove(string accountId);
}

internal interface IRaiderStateStore<TState>
{
    TState? Find(string raiderId);
    TState? FindBySlot(string slot);
    IEnumerable<TState> All();
    void Add(string raiderId, TState state);
    void Remove(string raiderId);
}

internal interface IRaidWorldStateStore<TState>
{
    TState? Find(string raidId);
    IEnumerable<TState> All();
    string? ActiveAutonomousRaidId { get; set; }
    void Add(string raidId, TState state);
    void Remove(string raidId);
}

internal interface ISharedStockStore<TKey, TStock> where TKey : notnull
{
    TStock? Find(TKey key);
    void Add(TKey key, TStock stock);
}

internal interface IInventoryStore
{
    RaiderInventoryState Ensure(string raiderId, Func<OwnedWeapon> starterWeapon);
    RaiderInventoryState Get(string raiderId);
    void Remove(string raiderId);
}

internal interface IBalanceStore
{
    RaiderBalanceState Ensure(string raiderId);
    RaiderBalanceState Get(string raiderId);
    void Remove(string raiderId);
}

internal interface IDomainLedgerStore
{
    bool TryAppend(DomainLedgerEntry entry);
    bool Contains(string raiderId, string entryId);
    IReadOnlyList<DomainLedgerEntry> Read(string raiderId);
    void Remove(string raiderId);
}

internal interface IRequestReceiptStore
{
    bool TryGet<TResult>(string accountId, string requestKind, string requestId, out TResult result);
    void Store<TResult>(
        string accountId,
        string requestKind,
        string requestId,
        TResult result);
    void Remove(string accountId);
}

internal interface IPrivateEventStore
{
    bool IncludeFullJournalInProjection { get; }
    int Count(string raiderId);
    PrivateJournalCursor Cursor(string raiderId);
    IReadOnlyList<HandlerJournalEntryView> Read(string raiderId);
    PagedCommsResponse Page(string raiderId, long? sinceSequence, int limit);
    bool Upsert(string raiderId, HandlerJournalEntryView entry);
    void Remove(string raiderId);
    int Prune(DateTimeOffset cutoffUtc);
}

internal interface IGameStateStore
{
    IAccountStore Accounts { get; }
    IRaiderStateStore<TState> Raiders<TState>();
    IRaidWorldStateStore<TState> Worlds<TState>();
    ISharedStockStore<TKey, TStock> SharedStock<TKey, TStock>() where TKey : notnull;
    IInventoryStore Inventory { get; }
    IBalanceStore Balances { get; }
    IDomainLedgerStore Ledger { get; }
    IRequestReceiptStore RequestReceipts { get; }
    IPrivateEventStore PrivateEvents { get; }
    IStorageUnitOfWork BeginUnitOfWork(
        bool captureRollback = true,
        StorageCheckpoint checkpoint = StorageCheckpoint.All);
    void CaptureUnitOfWorkSnapshot(
        StorageCheckpoint checkpoint = StorageCheckpoint.All);
}

internal interface IActiveRaidRecoveryStore
{
    IReadOnlyList<ActiveRaidRecovery> PendingRaidRecoveries { get; }
    string PersistenceName { get; }
    void RestorePreAdmissionState(ActiveRaidRecovery recovery);
}

internal interface IDurableJournalStore
{
}

internal interface IDurableWorldCheckpointStore
{
    IReadOnlyList<DurableWorldCheckpoint> WorldCheckpoints { get; }
}

internal sealed record ActiveRaidRecovery(
    string RaiderId,
    string RaidId,
    string RecoveryToken,
    DateTimeOffset StartedAtUtc,
    bool DutyEnabled,
    string? PreAdmissionRaiderStateType = null,
    string? PreAdmissionRaiderStateJson = null,
    string? PreAdmissionInventoryJson = null,
    string? PreAdmissionBalanceJson = null);

internal sealed record DurableWorldCheckpoint(
    string RaidId,
    string? InviteHash,
    string StateType,
    int Seed,
    DateTimeOffset StartedAtUtc,
    string RulesVersion,
    BalanceExperimentArm BalanceExperimentArm,
    bool UseTableBackedLoot,
    bool FastPacing,
    bool RiskReward,
    string Danger,
    string StateJson,
    int Revision,
    bool IsActive);

internal sealed record DurableItemCustody(
    string RaidId,
    string? RaiderId,
    string ItemInstanceId,
    string Location,
    string RulesVersion);

[Flags]
internal enum StorageCheckpoint
{
    None = 0,
    Accounts = 1 << 0,
    Inventory = 1 << 1,
    Balances = 1 << 2,
    Ledger = 1 << 3,
    Receipts = 1 << 4,
    Events = 1 << 5,
    RaiderState = 1 << 6,
    WorldState = 1 << 7,
    SharedStock = 1 << 8,
    LedgerRemovedEntries = 1 << 9,
    All = Accounts | Inventory | Balances | Ledger | Receipts | Events
        | RaiderState | WorldState | SharedStock
}

internal interface ITransactionalStateStore
{
    object Snapshot();
    void Restore(object snapshot);
    void Clear();
}

internal interface IPersistentStateStore
{
    IReadOnlyList<PersistentStateEntry> PersistentEntries();
}

internal interface IWorldStateMetadata
{
    string? ActiveAutonomousRaidId { get; }
}

internal sealed record PersistentStateEntry(object Key, object Value);

internal interface ITransactionalAggregate
{
    object SnapshotState();
    void RestoreState(object snapshot);
}

internal sealed record AccountRecord(
    string AccountId,
    string Slot,
    string AccessTokenHash,
    string RaiderId,
    string? LegacyRaidId = null,
    string? LegacyPlayerId = null,
    string? ProviderIssuer = null,
    string? ProviderSubjectHash = null,
    DateTimeOffset? AgeConfirmedAt = null,
    DateTimeOffset? DeletedAt = null,
    long SessionGeneration = 0);

internal sealed class RaiderInventoryState
{
    public RaiderInventoryState(OwnedWeapon starterWeapon)
    {
        OwnedWeapons = [starterWeapon];
        Stash = new HomeStash();
        EquippedWeaponInstanceId = starterWeapon.InstanceId;
    }

    private RaiderInventoryState(
        IReadOnlyList<OwnedWeapon> ownedWeapons,
        string? equippedWeaponInstanceId,
        string? deployedWeaponCatalogId,
        IReadOnlyList<ItemView> stashItems,
        IReadOnlyDictionary<string, int> supplyStock,
        IReadOnlyDictionary<string, int> stagedSupplies,
        ShieldLoadout shield,
        ShieldLoadout deployedShield,
        int shieldDecisionVisit)
    {
        OwnedWeapons = ownedWeapons.ToList();
        EquippedWeaponInstanceId = equippedWeaponInstanceId;
        DeployedWeaponCatalogId = deployedWeaponCatalogId;
        Stash = new HomeStash(stashItems);
        SupplyStock = new Dictionary<string, int>(supplyStock, StringComparer.OrdinalIgnoreCase);
        StagedSupplies = new Dictionary<string, int>(stagedSupplies, StringComparer.OrdinalIgnoreCase);
        Shield = shield;
        DeployedShield = deployedShield;
        ShieldDecisionVisit = shieldDecisionVisit;
    }

    public List<OwnedWeapon> OwnedWeapons { get; }
    public string? EquippedWeaponInstanceId { get; set; }
    public string? DeployedWeaponCatalogId { get; set; }
    public HomeStash Stash { get; }
    public ShieldLoadout Shield { get; set; } = ShieldRules.InitialLoadout;
    public ShieldLoadout DeployedShield { get; set; } = ShieldRules.InitialLoadout;
    public int ShieldDecisionVisit { get; set; } = -1;
    public Dictionary<string, int> SupplyStock { get; } =
        new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> StagedSupplies { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    public RaiderInventoryState Clone() => new(
        OwnedWeapons,
        EquippedWeaponInstanceId,
        DeployedWeaponCatalogId,
        Stash.Items,
        SupplyStock,
        StagedSupplies,
        Shield,
        DeployedShield,
        ShieldDecisionVisit);

    public void RestoreFrom(RaiderInventoryState snapshot)
    {
        OwnedWeapons.Clear();
        OwnedWeapons.AddRange(snapshot.OwnedWeapons);
        EquippedWeaponInstanceId = snapshot.EquippedWeaponInstanceId;
        DeployedWeaponCatalogId = snapshot.DeployedWeaponCatalogId;
        Stash.ReplaceItems(snapshot.Stash.Items);
        Shield = snapshot.Shield;
        DeployedShield = snapshot.DeployedShield;
        ShieldDecisionVisit = snapshot.ShieldDecisionVisit;
        SupplyStock.Clear();
        foreach (var supply in snapshot.SupplyStock) SupplyStock.Add(supply.Key, supply.Value);
        StagedSupplies.Clear();
        foreach (var supply in snapshot.StagedSupplies) StagedSupplies.Add(supply.Key, supply.Value);
    }
}

internal sealed class RaiderBalanceState
{
    public int Coins { get; set; }
    public int FreeSignal { get; set; } = 3;
    public int BankedSignal { get; set; }
    public int SignalMax { get; set; } = 9;
    public int SignalCurrent
    {
        get => FreeSignal + BankedSignal;
        set
        {
            var clamped = Math.Clamp(value, 0, SignalMax);
            FreeSignal = Math.Clamp(clamped - BankedSignal, 0, SignalMax);
        }
    }
    public DateTimeOffset LastSignalRegenAt { get; set; }

    public void SpendSignal(int amount)
    {
        if (amount < 0 || amount > SignalCurrent)
            throw new InvalidOperationException("Signal spend exceeds the committed balance.");
        var freeSpent = Math.Min(FreeSignal, amount);
        FreeSignal -= freeSpent;
        BankedSignal -= amount - freeSpent;
    }

    public void CreditFreeSignal(int amount)
    {
        FreeSignal = Math.Clamp(FreeSignal + Math.Max(0, amount), 0, SignalMax - BankedSignal);
    }

    public RaiderBalanceState Clone() => new()
    {
        Coins = Coins,
        FreeSignal = FreeSignal,
        BankedSignal = BankedSignal,
        SignalMax = SignalMax,
        LastSignalRegenAt = LastSignalRegenAt
    };

    public void RestoreFrom(RaiderBalanceState snapshot)
    {
        Coins = snapshot.Coins;
        FreeSignal = snapshot.FreeSignal;
        BankedSignal = snapshot.BankedSignal;
        SignalMax = snapshot.SignalMax;
        LastSignalRegenAt = snapshot.LastSignalRegenAt;
    }
}

internal sealed record DomainLedgerEntry(
    string EntryId,
    string? RaiderId,
    string? AccountId,
    string TransactionId,
    string Kind,
    DateTimeOffset At,
    int CoinDelta = 0,
    int FreeSignalDelta = 0,
    int BankedSignalDelta = 0,
    string? ItemInstanceId = null,
    string? Detail = null,
    string? RulesVersion = null);

public sealed record PrivateJournalCursor(
    string RaiderId,
    long LastSequence,
    long RetentionFloorSequence = 0);

internal sealed class InMemoryGameStateStore : IGameStateStore
{
    private readonly object gate = new();
    private readonly InMemoryAccountStore accounts = new();
    private readonly Dictionary<Type, object> raiderStores = [];
    private readonly Dictionary<Type, object> worldStores = [];
    private readonly Dictionary<(Type Key, Type Value), object> stockStores = [];
    private readonly InMemoryInventoryStore inventory = new();
    private readonly InMemoryBalanceStore balances = new();
    private readonly InMemoryLedgerStore ledger = new();
    private readonly InMemoryRequestReceiptStore receipts = new();
    private readonly InMemoryPrivateEventStore events = new();
    private InMemoryGameStateSnapshot? transactionSnapshot;
    private int transactionDepth;

    public IAccountStore Accounts => accounts;
    public IInventoryStore Inventory => inventory;
    public IBalanceStore Balances => balances;
    public IDomainLedgerStore Ledger => ledger;
    public IRequestReceiptStore RequestReceipts => receipts;
    public IPrivateEventStore PrivateEvents => events;
    internal InMemoryAccountStore AccountStorage => accounts;
    internal InMemoryInventoryStore InventoryStorage => inventory;
    internal InMemoryBalanceStore BalanceStorage => balances;
    internal InMemoryRequestReceiptStore ReceiptStorage => receipts;
    internal InMemoryLedgerStore LedgerStorage => ledger;
    internal InMemoryPrivateEventStore PrivateEventStorage => events;
    internal IPersistentStateStore RaiderStorage<TState>() =>
        (IPersistentStateStore)Raiders<TState>();
    internal IPersistentStateStore RaiderStorage(Type stateType) =>
        (IPersistentStateStore)raiderStores[stateType];
    internal IPersistentStateStore StockStorage<TKey, TStock>()
        where TKey : notnull =>
        (IPersistentStateStore)SharedStock<TKey, TStock>();
    internal IPersistentStateStore StockStorage(Type keyType, Type stockType) =>
        (IPersistentStateStore)stockStores[(keyType, stockType)];
    internal IPersistentStateStore WorldStorage(Type stateType) =>
        (IPersistentStateStore)worldStores[stateType];

    public IRaiderStateStore<TState> Raiders<TState>()
    {
        lock (gate)
        {
            if (!raiderStores.TryGetValue(typeof(TState), out var store))
            {
                store = new InMemoryRaiderStateStore<TState>();
                raiderStores.Add(typeof(TState), store);
            }
            return (IRaiderStateStore<TState>)store;
        }
    }

    public IRaidWorldStateStore<TState> Worlds<TState>()
    {
        lock (gate)
        {
            if (!worldStores.TryGetValue(typeof(TState), out var store))
            {
                store = new InMemoryWorldStateStore<TState>();
                worldStores.Add(typeof(TState), store);
            }
            return (IRaidWorldStateStore<TState>)store;
        }
    }

    public ISharedStockStore<TKey, TStock> SharedStock<TKey, TStock>()
        where TKey : notnull
    {
        var key = (typeof(TKey), typeof(TStock));
        lock (gate)
        {
            if (!stockStores.TryGetValue(key, out var store))
            {
                store = new InMemorySharedStockStore<TKey, TStock>();
                stockStores.Add(key, store);
            }
            return (ISharedStockStore<TKey, TStock>)store;
        }
    }

    public IStorageUnitOfWork BeginUnitOfWork(
        bool captureRollback = true,
        StorageCheckpoint checkpoint = StorageCheckpoint.All)
    {
        lock (gate)
        {
            var owner = transactionDepth++ == 0;
            if (captureRollback && transactionSnapshot is null)
            {
                CaptureUnitOfWorkSnapshot(checkpoint);
            }
            return new UnitOfWork(this, owner);
        }
    }

    public void CaptureUnitOfWorkSnapshot(
        StorageCheckpoint checkpoint = StorageCheckpoint.All)
    {
        lock (gate)
        {
            if (transactionDepth == 0) return;
            transactionSnapshot ??= new InMemoryGameStateSnapshot(
                checkpoint.HasFlag(StorageCheckpoint.Accounts) ? accounts.Snapshot() : null,
                checkpoint.HasFlag(StorageCheckpoint.Inventory) ? inventory.Snapshot() : null,
                checkpoint.HasFlag(StorageCheckpoint.Balances) ? balances.Snapshot() : null,
                checkpoint.HasFlag(StorageCheckpoint.Ledger)
                    ? ledger.Snapshot(checkpoint.HasFlag(StorageCheckpoint.LedgerRemovedEntries)) : null,
                checkpoint.HasFlag(StorageCheckpoint.Receipts) ? receipts.Snapshot() : null,
                checkpoint.HasFlag(StorageCheckpoint.Events) ? events.Snapshot() : null,
                checkpoint.HasFlag(StorageCheckpoint.RaiderState) ? SnapshotStores(raiderStores) : null,
                checkpoint.HasFlag(StorageCheckpoint.WorldState) ? SnapshotStores(worldStores) : null,
                checkpoint.HasFlag(StorageCheckpoint.SharedStock) ? SnapshotStores(stockStores) : null);
        }
    }

    private static IReadOnlyDictionary<Type, StateStoreSnapshot> SnapshotStores(
        IReadOnlyDictionary<Type, object> values) =>
        values.ToDictionary(
            entry => entry.Key,
            entry => new StateStoreSnapshot(
                (ITransactionalStateStore)entry.Value,
                ((ITransactionalStateStore)entry.Value).Snapshot()));

    private static IReadOnlyDictionary<
        (Type Key, Type Value), StateStoreSnapshot> SnapshotStores(
        IReadOnlyDictionary<(Type Key, Type Value), object> values) =>
        values.ToDictionary(
            entry => entry.Key,
            entry => new StateStoreSnapshot(
                (ITransactionalStateStore)entry.Value,
                ((ITransactionalStateStore)entry.Value).Snapshot()));

    private void Complete(UnitOfWork unitOfWork, bool commit)
    {
        if (!unitOfWork.Owner || unitOfWork.Completed) return;
        lock (gate)
        {
            if (!commit)
            {
                if (transactionSnapshot is { } snapshot)
                {
                        if (snapshot.Accounts is { } accountSnapshot)
                            accounts.Restore(accountSnapshot);
                        if (snapshot.Inventory is { } inventorySnapshot)
                            inventory.Restore(inventorySnapshot);
                        if (snapshot.Balances is { } balanceSnapshot)
                            balances.Restore(balanceSnapshot);
                        if (snapshot.Ledger is { } ledgerSnapshot)
                            ledger.Restore(ledgerSnapshot);
                        if (snapshot.Receipts is { } receiptSnapshot)
                            receipts.Restore(receiptSnapshot);
                        if (snapshot.Events is { } eventSnapshot)
                            events.Restore(eventSnapshot);
                        if (snapshot.RaiderStores is { } raiderSnapshots)
                        {
                            foreach (var stateStore in raiderSnapshots.Values)
                                stateStore.Store.Restore(stateStore.Snapshot);
                            foreach (var stateStore in raiderStores
                                         .Where(entry => !raiderSnapshots.ContainsKey(entry.Key)))
                                ((ITransactionalStateStore)stateStore.Value).Clear();
                        }
                        if (snapshot.WorldStores is { } worldSnapshots)
                        {
                            foreach (var stateStore in worldSnapshots.Values)
                                stateStore.Store.Restore(stateStore.Snapshot);
                            foreach (var stateStore in worldStores
                                         .Where(entry => !worldSnapshots.ContainsKey(entry.Key)))
                                ((ITransactionalStateStore)stateStore.Value).Clear();
                        }
                        if (snapshot.StockStores is { } stockSnapshots)
                        {
                            foreach (var stateStore in stockSnapshots.Values)
                                stateStore.Store.Restore(stateStore.Snapshot);
                            foreach (var stateStore in stockStores
                                         .Where(entry => !stockSnapshots.ContainsKey(entry.Key)))
                                ((ITransactionalStateStore)stateStore.Value).Clear();
                        }
                }
            }
            transactionSnapshot = null;
            transactionDepth = 0;
        }
    }

    private sealed class UnitOfWork(InMemoryGameStateStore store, bool owner) : IStorageUnitOfWork
    {
        public bool Owner { get; } = owner;
        public bool Completed { get; private set; }

        public void Commit()
        {
            if (Completed) return;
            store.Complete(this, commit: true);
            Completed = true;
        }

        public void Rollback()
        {
            if (Completed) return;
            store.Complete(this, commit: false);
            Completed = true;
        }

        public void Dispose()
        {
            if (!Completed) Rollback();
        }
    }
}

internal sealed record InMemoryGameStateSnapshot(
    IReadOnlyDictionary<string, AccountRecord>? Accounts,
    IReadOnlyDictionary<string, RaiderInventoryState>? Inventory,
    IReadOnlyDictionary<string, RaiderBalanceState>? Balances,
    InMemoryLedgerCheckpoint? Ledger,
    IReadOnlyDictionary<(string AccountId, string Kind, string RequestId), string>? Receipts,
    InMemoryEventCheckpoint? Events,
    IReadOnlyDictionary<Type, StateStoreSnapshot>? RaiderStores,
    IReadOnlyDictionary<Type, StateStoreSnapshot>? WorldStores,
    IReadOnlyDictionary<(Type Key, Type Value), StateStoreSnapshot>? StockStores);

internal sealed record StateStoreSnapshot(
    ITransactionalStateStore Store,
    object Snapshot);

internal sealed record InMemoryRaiderStateCheckpoint<TState>(
    IReadOnlyDictionary<string, TState> States,
    IReadOnlyDictionary<string, string> Slots,
    IReadOnlyList<TState> Ordered,
    IReadOnlyDictionary<string, object> AggregateSnapshots);

internal sealed record InMemoryWorldStateCheckpoint<TState>(
    IReadOnlyDictionary<string, TState> States,
    string? ActiveAutonomousRaidId,
    IReadOnlyDictionary<string, object> AggregateSnapshots);

internal sealed record InMemoryStockCheckpoint<TKey, TStock>(
    IReadOnlyDictionary<TKey, TStock> Stocks,
    IReadOnlyDictionary<TKey, object> AggregateSnapshots)
    where TKey : notnull;

internal sealed class InMemoryAccountStore : IAccountStore
{
    private readonly Dictionary<string, AccountRecord> accountsBySlot =
        new(StringComparer.Ordinal);
    private readonly Dictionary<string, AccountRecord> accountsByToken =
        new(StringComparer.Ordinal);
    private readonly Dictionary<(string Issuer, string SubjectHash), AccountRecord> accountsByProvider = [];

    public AccountRecord? FindBySlot(string slot) =>
        accountsBySlot.GetValueOrDefault(slot);

    public AccountRecord? FindByAccountId(string accountId) =>
        accountsBySlot.Values.FirstOrDefault(account => account.AccountId == accountId);

    public AccountRecord? FindByAccessTokenHash(string accessTokenHash) =>
        accountsByToken.GetValueOrDefault(accessTokenHash);

    public AccountRecord? FindByProviderIdentity(string issuer, string subjectHash) =>
        accountsByProvider.GetValueOrDefault((issuer, subjectHash));

    public IReadOnlyList<AccountRecord> All() => accountsBySlot.Values.ToArray();

    public void Add(AccountRecord account)
    {
        if (accountsBySlot.ContainsKey(account.Slot)
            || accountsByToken.ContainsKey(account.AccessTokenHash)
            || (account.ProviderIssuer is not null
                && account.ProviderSubjectHash is not null
                && accountsByProvider.ContainsKey(
                    (account.ProviderIssuer, account.ProviderSubjectHash))))
            throw new InvalidOperationException("Account identity is already registered.");
        accountsBySlot.Add(account.Slot, account);
        accountsByToken.Add(account.AccessTokenHash, account);
        if (account.ProviderIssuer is not null && account.ProviderSubjectHash is not null)
            accountsByProvider.Add(
                (account.ProviderIssuer, account.ProviderSubjectHash), account);
    }

    public void Replace(AccountRecord account)
    {
        var existing = FindByAccountId(account.AccountId)
            ?? throw new InvalidOperationException("Account does not exist.");
        if (existing.Slot != account.Slot)
            throw new InvalidOperationException("Account slot cannot be changed.");
        if (account.ProviderIssuer is not null && account.ProviderSubjectHash is not null
            && accountsByProvider.TryGetValue((account.ProviderIssuer, account.ProviderSubjectHash), out var owner)
            && owner.AccountId != account.AccountId)
            throw new InvalidOperationException("Provider identity is already registered.");
        if (existing.ProviderIssuer is not null && existing.ProviderSubjectHash is not null)
            accountsByProvider.Remove((existing.ProviderIssuer, existing.ProviderSubjectHash));
        accountsBySlot[account.Slot] = account;
        accountsByToken.Remove(existing.AccessTokenHash);
        accountsByToken.Add(account.AccessTokenHash, account);
        if (account.ProviderIssuer is not null && account.ProviderSubjectHash is not null)
            accountsByProvider[(account.ProviderIssuer, account.ProviderSubjectHash)] = account;
    }

    public void Remove(string accountId)
    {
        var account = FindByAccountId(accountId);
        if (account is null) return;
        accountsBySlot.Remove(account.Slot);
        accountsByToken.Remove(account.AccessTokenHash);
        if (account.ProviderIssuer is not null && account.ProviderSubjectHash is not null)
            accountsByProvider.Remove((account.ProviderIssuer, account.ProviderSubjectHash));
    }

    public IReadOnlyDictionary<string, AccountRecord> Snapshot() =>
        new Dictionary<string, AccountRecord>(accountsBySlot, StringComparer.Ordinal);

    public void Restore(IReadOnlyDictionary<string, AccountRecord> snapshot)
    {
        accountsBySlot.Clear();
        accountsByToken.Clear();
        accountsByProvider.Clear();
        foreach (var account in snapshot.Values)
        {
            accountsBySlot.Add(account.Slot, account);
            accountsByToken.Add(account.AccessTokenHash, account);
            if (account.ProviderIssuer is not null && account.ProviderSubjectHash is not null)
                accountsByProvider.Add(
                    (account.ProviderIssuer, account.ProviderSubjectHash), account);
        }
    }
}

internal sealed class InMemoryRaiderStateStore<TState>
    : IRaiderStateStore<TState>, ITransactionalStateStore, IPersistentStateStore
{
    private readonly Dictionary<string, TState> states = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> slots = new(StringComparer.Ordinal);
    private readonly List<TState> ordered = [];

    public TState? Find(string raiderId) => states.GetValueOrDefault(raiderId);
    public TState? FindBySlot(string slot) =>
        slots.TryGetValue(slot, out var raiderId) ? states.GetValueOrDefault(raiderId) : default;
    public IEnumerable<TState> All() => ordered;

    public void Add(string raiderId, TState state)
    {
        states.Add(raiderId, state);
        ordered.Add(state);
        var slot = state switch
        {
            { } candidate => candidate.GetType().GetProperty("Slot")?.GetValue(candidate) as string,
            _ => null
        };
        if (slot is not null) slots.Add(slot, raiderId);
    }

    public void Remove(string raiderId)
    {
        if (!states.Remove(raiderId, out var state)) return;
        ordered.Remove(state);
        foreach (var slot in slots.Where(entry => entry.Value == raiderId).Select(entry => entry.Key).ToArray())
            slots.Remove(slot);
    }

    public object Snapshot() => new InMemoryRaiderStateCheckpoint<TState>(
        new Dictionary<string, TState>(states, StringComparer.Ordinal),
        new Dictionary<string, string>(slots, StringComparer.Ordinal),
        ordered.ToArray(),
        states
            .Where(entry => entry.Value is ITransactionalAggregate)
            .ToDictionary(
                entry => entry.Key,
                entry => ((ITransactionalAggregate)entry.Value!).SnapshotState(),
                StringComparer.Ordinal));

    public void Restore(object snapshot)
    {
        var value = (InMemoryRaiderStateCheckpoint<TState>)snapshot;
        foreach (var aggregate in value.AggregateSnapshots)
            ((ITransactionalAggregate)value.States[aggregate.Key]!).RestoreState(aggregate.Value);
        states.Clear();
        slots.Clear();
        ordered.Clear();
        foreach (var state in value.States) states.Add(state.Key, state.Value);
        foreach (var slot in value.Slots) slots.Add(slot.Key, slot.Value);
        ordered.AddRange(value.Ordered);
    }

    public void Clear()
    {
        states.Clear();
        slots.Clear();
        ordered.Clear();
    }

    public IReadOnlyList<PersistentStateEntry> PersistentEntries() =>
        states.Select(entry => new PersistentStateEntry(entry.Key, entry.Value!)).ToArray();
}

internal sealed class InMemoryWorldStateStore<TState>
    : IRaidWorldStateStore<TState>, ITransactionalStateStore, IPersistentStateStore, IWorldStateMetadata
{
    private readonly Dictionary<string, TState> states = new(StringComparer.Ordinal);
    public TState? Find(string raidId) => states.GetValueOrDefault(raidId);
    public IEnumerable<TState> All() => states.Values;
    public string? ActiveAutonomousRaidId { get; set; }
    string? IWorldStateMetadata.ActiveAutonomousRaidId => ActiveAutonomousRaidId;
    public void Add(string raidId, TState state) => states.Add(raidId, state);
    public void Remove(string raidId) => states.Remove(raidId);

    public object Snapshot() => new InMemoryWorldStateCheckpoint<TState>(
        new Dictionary<string, TState>(states, StringComparer.Ordinal),
        ActiveAutonomousRaidId,
        states
            .Where(entry => entry.Value is ITransactionalAggregate)
            .ToDictionary(
                entry => entry.Key,
                entry => ((ITransactionalAggregate)entry.Value!).SnapshotState(),
                StringComparer.Ordinal));

    public void Restore(object snapshot)
    {
        var value = (InMemoryWorldStateCheckpoint<TState>)snapshot;
        foreach (var aggregate in value.AggregateSnapshots)
            ((ITransactionalAggregate)value.States[aggregate.Key]!).RestoreState(aggregate.Value);
        states.Clear();
        foreach (var state in value.States) states.Add(state.Key, state.Value);
        ActiveAutonomousRaidId = value.ActiveAutonomousRaidId;
    }

    public void Clear()
    {
        states.Clear();
        ActiveAutonomousRaidId = null;
    }

    public IReadOnlyList<PersistentStateEntry> PersistentEntries() =>
        states.Select(entry => new PersistentStateEntry(entry.Key, entry.Value!)).ToArray();
}

internal sealed class InMemorySharedStockStore<TKey, TStock>
    : ISharedStockStore<TKey, TStock>, ITransactionalStateStore, IPersistentStateStore
    where TKey : notnull
{
    private readonly Dictionary<TKey, TStock> stocks = [];
    public TStock? Find(TKey key) => stocks.GetValueOrDefault(key);
    public void Add(TKey key, TStock stock) => stocks.Add(key, stock);

    public object Snapshot() => new InMemoryStockCheckpoint<TKey, TStock>(
        new Dictionary<TKey, TStock>(stocks),
        stocks
            .Where(entry => entry.Value is ITransactionalAggregate)
            .ToDictionary(
                entry => entry.Key,
                entry => ((ITransactionalAggregate)entry.Value!).SnapshotState()));

    public void Restore(object snapshot)
    {
        var checkpoint = (InMemoryStockCheckpoint<TKey, TStock>)snapshot;
        foreach (var aggregate in checkpoint.AggregateSnapshots)
            ((ITransactionalAggregate)checkpoint.Stocks[aggregate.Key]!).RestoreState(aggregate.Value);
        stocks.Clear();
        foreach (var stock in checkpoint.Stocks)
            stocks.Add(stock.Key, stock.Value);
    }

    public void Clear() => stocks.Clear();

    public IReadOnlyList<PersistentStateEntry> PersistentEntries() =>
        stocks.Select(entry => new PersistentStateEntry(entry.Key, entry.Value!)).ToArray();
}

internal sealed class InMemoryInventoryStore : IInventoryStore
{
    private readonly Dictionary<string, RaiderInventoryState> states =
        new(StringComparer.Ordinal);

    public RaiderInventoryState Ensure(string raiderId, Func<OwnedWeapon> starterWeapon)
    {
        if (!states.TryGetValue(raiderId, out var state))
        {
            state = new RaiderInventoryState(starterWeapon());
            states.Add(raiderId, state);
        }
        return state;
    }

    public RaiderInventoryState Get(string raiderId) =>
        states.TryGetValue(raiderId, out var state)
            ? state
            : throw new InvalidOperationException($"Raider inventory '{raiderId}' is not initialized.");

    public void Remove(string raiderId) => states.Remove(raiderId);

    public IReadOnlyDictionary<string, RaiderInventoryState> Snapshot() =>
        states.ToDictionary(entry => entry.Key, entry => entry.Value.Clone(), StringComparer.Ordinal);

    public void Restore(IReadOnlyDictionary<string, RaiderInventoryState> snapshot)
    {
        foreach (var key in states.Keys.Except(snapshot.Keys, StringComparer.Ordinal).ToArray())
            states.Remove(key);
        foreach (var entry in snapshot)
        {
            if (states.TryGetValue(entry.Key, out var current))
                current.RestoreFrom(entry.Value);
            else
                states.Add(entry.Key, entry.Value.Clone());
        }
    }
}

internal sealed class InMemoryBalanceStore : IBalanceStore
{
    private readonly Dictionary<string, RaiderBalanceState> states =
        new(StringComparer.Ordinal);

    public RaiderBalanceState Ensure(string raiderId)
    {
        if (!states.TryGetValue(raiderId, out var state))
        {
            state = new RaiderBalanceState();
            states.Add(raiderId, state);
        }
        return state;
    }

    public RaiderBalanceState Get(string raiderId) =>
        states.TryGetValue(raiderId, out var state)
            ? state
            : throw new InvalidOperationException($"Raider balance '{raiderId}' is not initialized.");

    public void Remove(string raiderId) => states.Remove(raiderId);

    public IReadOnlyDictionary<string, RaiderBalanceState> Snapshot() =>
        states.ToDictionary(entry => entry.Key, entry => entry.Value.Clone(), StringComparer.Ordinal);

    public void Restore(IReadOnlyDictionary<string, RaiderBalanceState> snapshot)
    {
        foreach (var key in states.Keys.Except(snapshot.Keys, StringComparer.Ordinal).ToArray())
            states.Remove(key);
        foreach (var entry in snapshot)
        {
            if (states.TryGetValue(entry.Key, out var current))
                current.RestoreFrom(entry.Value);
            else
                states.Add(entry.Key, entry.Value.Clone());
        }
    }
}

internal sealed class InMemoryLedgerStore : IDomainLedgerStore
{
    private readonly Dictionary<string, List<DomainLedgerEntry>> entries =
        new(StringComparer.Ordinal);
    private readonly HashSet<(string RaiderId, string EntryId)> entryIndexes = [];

    public bool TryAppend(DomainLedgerEntry entry)
    {
        var raiderId = entry.RaiderId ?? string.Empty;
        if (!entries.TryGetValue(raiderId, out var stream))
        {
            stream = [];
            entries.Add(raiderId, stream);
        }
        if (!entryIndexes.Add((raiderId, entry.EntryId)))
            return false;
        stream.Add(entry);
        return true;
    }

    public bool Contains(string raiderId, string entryId) =>
        entryIndexes.Contains((raiderId, entryId));

    public IReadOnlyList<DomainLedgerEntry> Read(string raiderId) =>
        entries.TryGetValue(raiderId, out var stream) ? stream.ToArray() : [];

    public void Remove(string raiderId)
    {
        if (!entries.Remove(raiderId, out var stream)) return;
        foreach (var entry in stream) entryIndexes.Remove((raiderId, entry.EntryId));
    }

    internal void Import(DomainLedgerEntry entry) =>
        TryAppend(entry);

    internal IReadOnlyList<DomainLedgerEntry> AllEntries() =>
        entries.Values.SelectMany(stream => stream).ToArray();

    internal IReadOnlyDictionary<string, int> StreamLengths() =>
        entries.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.Count,
            StringComparer.Ordinal);

    internal IReadOnlyList<DomainLedgerEntry> EntriesAfter(
        IReadOnlyDictionary<string, int> streamLengths) =>
        entries
            .SelectMany(entry =>
            {
                var start = streamLengths.GetValueOrDefault(entry.Key, 0);
                return entry.Value.Skip(start);
            })
            .ToArray();

    public InMemoryLedgerCheckpoint Snapshot(bool includeRemovedEntries = false) =>
        new(StreamLengths(),
            includeRemovedEntries
                ? entries.ToDictionary(entry => entry.Key,
                    entry => (IReadOnlyList<DomainLedgerEntry>)entry.Value.ToArray(), StringComparer.Ordinal)
                : null);

    public void Restore(
        InMemoryLedgerCheckpoint checkpoint)
    {
        if (checkpoint.RemovedEntries is { } saved)
        {
            entries.Clear();
            foreach (var stream in saved) entries.Add(stream.Key, stream.Value.ToList());
        }
        foreach (var key in entries.Keys.Except(checkpoint.StreamLengths.Keys, StringComparer.Ordinal).ToArray())
            entries.Remove(key);
        foreach (var stream in checkpoint.StreamLengths)
        {
            if (entries.TryGetValue(stream.Key, out var entriesForRaider)
                && entriesForRaider.Count > stream.Value)
                entriesForRaider.RemoveRange(stream.Value, entriesForRaider.Count - stream.Value);
        }
        entryIndexes.Clear();
        foreach (var stream in entries)
        foreach (var entry in stream.Value)
            entryIndexes.Add((stream.Key, entry.EntryId));
    }
}

internal sealed record InMemoryLedgerCheckpoint(
    IReadOnlyDictionary<string, int> StreamLengths,
    IReadOnlyDictionary<string, IReadOnlyList<DomainLedgerEntry>>? RemovedEntries);

internal sealed class InMemoryRequestReceiptStore : IRequestReceiptStore
{
    private readonly Dictionary<
        (string AccountId, string Kind, string RequestId), string> receipts = [];

    public bool TryGet<TResult>(
        string accountId,
        string requestKind,
        string requestId,
        out TResult result)
    {
        if (receipts.TryGetValue((accountId, requestKind, requestId), out var json))
        {
            result = JsonSerializer.Deserialize<TResult>(json)!;
            return true;
        }
        result = default!;
        return false;
    }

    public void Store<TResult>(
        string accountId,
        string requestKind,
        string requestId,
        TResult result) =>
        receipts[(accountId, requestKind, requestId)] = JsonSerializer.Serialize(result);

    public void Remove(string accountId)
    {
        foreach (var key in receipts.Keys.Where(key => key.AccountId == accountId).ToArray())
            receipts.Remove(key);
    }

    internal void Import(
        string accountId,
        string requestKind,
        string requestId,
        string json) =>
        receipts[(accountId, requestKind, requestId)] = json;

    public IReadOnlyDictionary<
        (string AccountId, string Kind, string RequestId), string> Snapshot() =>
        new Dictionary<(string, string, string), string>(receipts);

    public void Restore(
        IReadOnlyDictionary<
            (string AccountId, string Kind, string RequestId), string> snapshot)
    {
        receipts.Clear();
        foreach (var receipt in snapshot)
            receipts.Add(receipt.Key, receipt.Value);
    }
}

internal sealed class InMemoryPrivateEventStore : IPrivateEventStore
{
    private readonly Dictionary<string, List<HandlerJournalEntryView>> events =
        new(StringComparer.Ordinal);
    private readonly Dictionary<(string RaiderId, string SourceId), int> indexes = [];
    private readonly Dictionary<string, long> lastSequences = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> retentionFloors = new(StringComparer.Ordinal);

    public bool IncludeFullJournalInProjection => true;
    public int Count(string raiderId) =>
        events.TryGetValue(raiderId, out var stream) ? stream.Count : 0;

    public PrivateJournalCursor Cursor(string raiderId) =>
        new(raiderId, lastSequences.GetValueOrDefault(raiderId),
            retentionFloors.GetValueOrDefault(raiderId));

    public IReadOnlyList<HandlerJournalEntryView> Read(string raiderId) =>
        events.TryGetValue(raiderId, out var stream)
            ? stream.OrderBy(entry => entry.Sequence).ToArray()
            : [];

    public PagedCommsResponse Page(string raiderId, long? sinceSequence, int limit)
    {
        var cursor = Cursor(raiderId);
        string? snapshotReset = null;
        var pageStart = sinceSequence;
        if (pageStart is null)
        {
            snapshotReset = "initial_snapshot";
            pageStart = cursor.RetentionFloorSequence;
        }
        else if (pageStart.Value < cursor.RetentionFloorSequence
            || pageStart.Value > cursor.LastSequence)
        {
            snapshotReset = pageStart.Value > cursor.LastSequence
                ? "cursor_ahead_of_stream"
                : "cursor_expired";
            pageStart = cursor.RetentionFloorSequence;
        }
        var stream = events.GetValueOrDefault(raiderId) ?? [];
        var entries = stream
            .Where(entry => entry.Sequence > pageStart.Value)
            .OrderBy(entry => entry.Sequence)
            .Take(Math.Clamp(limit, 1, 200))
            .ToArray();
        var next = entries.Length == 0 ? pageStart.Value : entries.Max(entry => entry.Sequence);
        return new PagedCommsResponse(
            entries,
            stream.Count,
            next,
            stream.Any(entry => entry.Sequence > next),
            cursor,
            snapshotReset);
    }

    public bool Upsert(string raiderId, HandlerJournalEntryView entry)
    {
        if (!events.TryGetValue(raiderId, out var stream))
        {
            stream = [];
            events.Add(raiderId, stream);
        }
        if (indexes.TryGetValue((raiderId, entry.SourceEventId), out var index))
        {
            var previous = stream[index];
            var previousWithoutOwnership = previous with
            {
                Sequence = entry.Sequence,
                OwnerAllocations = null
            };
            var entryWithoutOwnership = entry with { OwnerAllocations = null };
            if (previousWithoutOwnership == entryWithoutOwnership)
            {
                if ((previous.OwnerAllocations ?? [])
                    .SequenceEqual(entry.OwnerAllocations ?? []))
                    return false;
                stream[index] = entry with { Sequence = previous.Sequence };
                return true;
            }
            var sequence = Math.Max(entry.Sequence, lastSequences.GetValueOrDefault(raiderId) + 1);
            lastSequences[raiderId] = sequence;
            stream[index] = entry with { Sequence = sequence };
            return true;
        }
        var nextSequence = Math.Max(entry.Sequence, lastSequences.GetValueOrDefault(raiderId) + 1);
        entry = entry with { Sequence = nextSequence };
        lastSequences[raiderId] = nextSequence;
        indexes.Add((raiderId, entry.SourceEventId), stream.Count);
        stream.Add(entry);
        return true;
    }

    internal bool TryRead(
        string raiderId,
        string sourceEventId,
        out HandlerJournalEntryView entry)
    {
        if (events.TryGetValue(raiderId, out var stream)
            && indexes.TryGetValue((raiderId, sourceEventId), out var index))
        {
            entry = stream[index];
            return true;
        }
        entry = null!;
        return false;
    }

    internal bool UpsertCommitted(
        string raiderId,
        HandlerJournalEntryView entry)
    {
        if (!events.TryGetValue(raiderId, out var stream))
        {
            stream = [];
            events.Add(raiderId, stream);
        }
        if (indexes.TryGetValue((raiderId, entry.SourceEventId), out var index))
        {
            var previous = stream[index];
            if (previous with { OwnerAllocations = null } ==
                    entry with { OwnerAllocations = null } &&
                (previous.OwnerAllocations ?? [])
                    .SequenceEqual(entry.OwnerAllocations ?? []))
                return false;
            stream[index] = entry;
            return true;
        }
        indexes.Add((raiderId, entry.SourceEventId), stream.Count);
        stream.Add(entry);
        lastSequences[raiderId] = Math.Max(
            lastSequences.GetValueOrDefault(raiderId),
            entry.Sequence);
        return true;
    }

    public void Remove(string raiderId)
    {
        events.Remove(raiderId);
        foreach (var key in indexes.Keys.Where(key => key.RaiderId == raiderId).ToArray())
            indexes.Remove(key);
        lastSequences.Remove(raiderId);
        retentionFloors.Remove(raiderId);
    }

    public int Prune(DateTimeOffset cutoffUtc)
    {
        var removed = 0;
        foreach (var (raiderId, stream) in events.ToArray())
        {
            var expired = stream.Where(entry => entry.At <= cutoffUtc).ToArray();
            if (expired.Length == 0) continue;
            retentionFloors[raiderId] = Math.Max(
                retentionFloors.GetValueOrDefault(raiderId),
                expired.Max(entry => entry.Sequence));
            foreach (var entry in expired)
            {
                stream.Remove(entry);
                indexes.Remove((raiderId, entry.SourceEventId));
                removed++;
            }
            Reindex(raiderId, stream);
        }
        return removed;
    }

    private void Reindex(string raiderId, IReadOnlyList<HandlerJournalEntryView> stream)
    {
        for (var index = 0; index < stream.Count; index++)
            indexes[(raiderId, stream[index].SourceEventId)] = index;
    }

    public InMemoryEventCheckpoint Snapshot() =>
        new(
            events.ToDictionary(
                entry => entry.Key,
                entry => (IReadOnlyList<HandlerJournalEntryView>)entry.Value.ToArray(),
                StringComparer.Ordinal),
            new Dictionary<(string RaiderId, string SourceId), int>(indexes),
            new Dictionary<string, long>(lastSequences, StringComparer.Ordinal),
            new Dictionary<string, long>(retentionFloors, StringComparer.Ordinal));

    public void Restore(
        InMemoryEventCheckpoint checkpoint)
    {
        events.Clear();
        foreach (var stream in checkpoint.Streams)
        {
            events.Add(stream.Key, stream.Value.ToList());
        }
        indexes.Clear();
        foreach (var index in checkpoint.Indexes) indexes.Add(index.Key, index.Value);
        lastSequences.Clear();
        foreach (var sequence in checkpoint.LastSequences)
            lastSequences.Add(sequence.Key, sequence.Value);
        retentionFloors.Clear();
        foreach (var floor in checkpoint.RetentionFloors)
            retentionFloors.Add(floor.Key, floor.Value);
    }

    internal void InitializeCursor(
        string raiderId,
        long lastSequence,
        long retentionFloorSequence)
    {
        lastSequences[raiderId] = Math.Max(
            lastSequences.GetValueOrDefault(raiderId), lastSequence);
        retentionFloors[raiderId] = Math.Max(
            retentionFloors.GetValueOrDefault(raiderId), retentionFloorSequence);
    }

    internal void ClearAll()
    {
        events.Clear();
        indexes.Clear();
    }
}

internal sealed record InMemoryEventCheckpoint(
    IReadOnlyDictionary<string, IReadOnlyList<HandlerJournalEntryView>> Streams,
    IReadOnlyDictionary<(string RaiderId, string SourceId), int> Indexes,
    IReadOnlyDictionary<string, long> LastSequences,
    IReadOnlyDictionary<string, long> RetentionFloors);
