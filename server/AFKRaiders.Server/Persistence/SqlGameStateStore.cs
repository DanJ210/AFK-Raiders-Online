using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using Microsoft.EntityFrameworkCore;

namespace AFKRaiders.Server.Persistence;

internal sealed class SqlGameStateStore : IGameStateStore, IActiveRaidRecoveryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new();
    private readonly IDbContextFactory<AfkDbContext> databaseFactory;
    private readonly InMemoryGameStateStore inner = new();
    private readonly HashSet<Type> raiderStateTypes = [];
    private readonly HashSet<(Type Key, Type Value)> stockTypes = [];
    private readonly Dictionary<string, string> persistedAccounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> persistedInventory = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BalanceStateEntity> persistedBalances = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Type, string Key), string> persistedRaiderStates = [];
    private readonly Dictionary<(string StockType, string KeyType, string KeyJson), string> persistedStocks = [];
    private readonly Dictionary<(string AccountId, string Kind, string RequestId), string> persistedReceipts = [];
    private readonly Dictionary<string, byte[]> persistedRaiderVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedInventoryVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedBalanceVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedAccountVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<(string, string, string), byte[]> persistedReceiptVersions = [];
    private readonly Dictionary<string, byte[]> persistedRecoveryVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedStockVersions = new(StringComparer.Ordinal);
    private List<ActiveRaidRecovery> pendingRaidRecoveries = [];
    private int transactionDepth;

    public SqlGameStateStore(IDbContextFactory<AfkDbContext> databaseFactory)
    {
        this.databaseFactory = databaseFactory;
        Load();
    }

    public string PersistenceName => "SqlServer";
    public IAccountStore Accounts => inner.Accounts;
    public IInventoryStore Inventory => inner.Inventory;
    public IBalanceStore Balances => inner.Balances;
    public IDomainLedgerStore Ledger => inner.Ledger;
    public IRequestReceiptStore RequestReceipts => inner.RequestReceipts;
    public IPrivateEventStore PrivateEvents => inner.PrivateEvents;
    public IReadOnlyList<ActiveRaidRecovery> PendingRaidRecoveries => pendingRaidRecoveries;
    internal bool ContainsRaider(string raiderId) =>
        raiderStateTypes.Any(type => inner.RaiderStorage(type).PersistentEntries()
            .Any(entry => entry.Key.Equals(raiderId)));

    public IRaiderStateStore<TState> Raiders<TState>()
    {
        raiderStateTypes.Add(typeof(TState));
        var store = inner.Raiders<TState>();
        foreach (var entry in ((IPersistentStateStore)store).PersistentEntries())
            RaidCoordinator.AttachDurableRaiderState(entry.Value, Inventory, Balances);
        return store;
    }

    public IRaidWorldStateStore<TState> Worlds<TState>() => inner.Worlds<TState>();

    public ISharedStockStore<TKey, TStock> SharedStock<TKey, TStock>()
        where TKey : notnull
    {
        stockTypes.Add((typeof(TKey), typeof(TStock)));
        return inner.SharedStock<TKey, TStock>();
    }

    public IStorageUnitOfWork BeginUnitOfWork(
        bool captureRollback = true,
        StorageCheckpoint checkpoint = StorageCheckpoint.All)
    {
        var underlying = inner.BeginUnitOfWork(captureRollback, checkpoint);
        var owner = transactionDepth++ == 0;
        return new SqlUnitOfWork(this, underlying, owner);
    }

    public void CaptureUnitOfWorkSnapshot(StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
        inner.CaptureUnitOfWorkSnapshot(checkpoint);

    private void Load()
    {
        using var database = databaseFactory.CreateDbContext();
        foreach (var row in database.Accounts.AsNoTracking().OrderBy(row => row.AccountId))
        {
            var account = ToAccount(row);
            inner.Accounts.Add(account);
            persistedAccounts[account.AccountId] = JsonSerializer.Serialize(account, JsonOptions);
            persistedAccountVersions[account.AccountId] = row.RowVersion;
        }

        foreach (var row in database.BalanceStates.AsNoTracking())
        {
            var balance = BalanceStorage(row.RaiderId);
            balance.Coins = row.Coins;
            balance.FreeSignal = row.FreeSignal;
            balance.BankedSignal = row.BankedSignal;
            balance.SignalMax = row.SignalMax;
            balance.LastSignalRegenAt = row.LastSignalRegenAt;
            persistedBalances[row.RaiderId] = Clone(row);
            persistedBalanceVersions[row.RaiderId] = row.RowVersion;
        }

        foreach (var row in database.InventoryStates.AsNoTracking())
        {
            RestoreInventory(row.RaiderId, row.StateJson);
            persistedInventory[row.RaiderId] = row.StateJson;
            persistedInventoryVersions[row.RaiderId] = row.RowVersion;
        }

        foreach (var row in database.RaiderStates.AsNoTracking())
        {
            var type = ResolveType(row.StateType);
            LoadRaiderState(type, row);
        }

        foreach (var row in database.SharedStockStates.AsNoTracking())
            LoadStockState(ResolveType(row.KeyType), ResolveType(row.StockType), row);

        foreach (var row in database.RequestReceipts.AsNoTracking())
        {
            var key = (row.AccountId, row.RequestKind, row.RequestId);
            persistedReceipts.Add(key, row.ResultJson);
            persistedReceiptVersions[key] = row.RowVersion;
        }
        RestoreReceiptEntries();

        var recoveryRows = database.ActiveRaidRecoveries.AsNoTracking()
            .OrderBy(row => row.StartedAtUtc)
            .ToArray();
        foreach (var row in recoveryRows)
            persistedRecoveryVersions[row.RaiderId] = row.RowVersion;
        pendingRaidRecoveries = recoveryRows.Select(row => new ActiveRaidRecovery(
            row.RaiderId, row.RaidId, row.RecoveryToken, row.StartedAtUtc, row.DutyEnabled)).ToList();
    }

    private RaiderBalanceState BalanceStorage(string raiderId) =>
        inner.BalanceStorage.Ensure(raiderId);

    private void RestoreReceiptEntries()
    {
        foreach (var ((accountId, kind, requestId), json) in persistedReceipts)
            inner.ReceiptStorage.Import(accountId, kind, requestId, json);
    }

    private void LoadRaiderState(Type type, RaiderStateEntity row)
    {
        var value = DeserializeState(type, row.StateJson)
            ?? throw new InvalidOperationException($"Raider state '{row.RaiderId}' deserialized to null.");
        InvokeGeneric(nameof(LoadRaiderStateCore), [type], row.RaiderId, value);
        raiderStateTypes.Add(type);
        var key = (type.FullName!, row.RaiderId);
        persistedRaiderStates[key] = row.StateJson;
        persistedRaiderVersions[VersionKey(key)] = row.RowVersion;
    }

    private void LoadRaiderStateCore<TState>(string raiderId, object value) =>
        inner.Raiders<TState>().Add(raiderId, (TState)value);

    private void LoadStockState(Type keyType, Type stockType, SharedStockStateEntity row)
    {
        var key = JsonSerializer.Deserialize(row.KeyJson, keyType, JsonOptions)
            ?? throw new InvalidOperationException($"Shared stock key '{row.KeyJson}' deserialized to null.");
        var value = DeserializeStock(stockType, row.StateJson);
        InvokeGeneric(nameof(LoadStockStateCore), [keyType, stockType], key, value);
        stockTypes.Add((keyType, stockType));
        var stateKey = (stockType.FullName!, keyType.FullName!, row.KeyJson);
        persistedStocks[stateKey] = row.StateJson;
        persistedStockVersions[VersionKey(stateKey)] = row.RowVersion;
    }

    private void LoadStockStateCore<TKey, TStock>(object key, object value)
        where TKey : notnull =>
        inner.SharedStock<TKey, TStock>().Add((TKey)key, (TStock)value);

    private void InvokeGeneric(string method, Type[] genericArguments, params object[] arguments)
    {
        var definition = typeof(SqlGameStateStore).GetMethod(
            method, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"Persistence loader '{method}' is missing.");
        definition.MakeGenericMethod(genericArguments).Invoke(this, arguments);
    }

    private static Type ResolveType(string name) =>
        AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, throwOnError: false))
            .FirstOrDefault(type => type is not null)
        ?? throw new InvalidOperationException($"Durable state type '{name}' is unavailable.");

    private void Complete(SqlUnitOfWork unit, bool commit)
    {
        if (!unit.Owner || unit.Completed) return;
        try
        {
            if (commit)
            {
                Persist();
                unit.Underlying.Commit();
            }
            else unit.Underlying.Rollback();
        }
        catch
        {
            unit.Underlying.Rollback();
            throw;
        }
        finally
        {
            transactionDepth = 0;
        }
    }

    private void Persist()
    {
        var previousAccounts = new Dictionary<string, string>(persistedAccounts, StringComparer.Ordinal);
        var previousInventory = new Dictionary<string, string>(persistedInventory, StringComparer.Ordinal);
        var previousBalances = persistedBalances.ToDictionary(entry => entry.Key, entry => Clone(entry.Value),
            StringComparer.Ordinal);
        var previousRaiderStates = new Dictionary<(string Type, string Key), string>(persistedRaiderStates);
        var previousStocks = new Dictionary<(string StockType, string KeyType, string KeyJson), string>(
            persistedStocks);
        var previousReceipts = new Dictionary<(string AccountId, string Kind, string RequestId), string>(
            persistedReceipts);
        try
        {
            using var database = databaseFactory.CreateDbContext();
            using var transaction = database.Database.BeginTransaction();
            database.StoreMetadata
                .FromSqlRaw("SELECT * FROM StoreMetadata WITH (UPDLOCK, ROWLOCK) WHERE Id = 1")
                .Single();
            var activeRaiderIds = PersistRaiderStates(database);
            PersistAccounts(database);
            PersistInventory(database, activeRaiderIds);
            PersistBalances(database, activeRaiderIds);
            PersistReceipts(database);
            PersistStocks(database);
            var trackedChanges = database.ChangeTracker.Entries()
                .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .Select(entry => new TrackedEntityChange(
                    entry.Entity, entry.State == EntityState.Deleted))
                .ToArray();
            database.SaveChanges();
            var versionChanges = VersionChanges.From(trackedChanges);
            var recoverySnapshot = database.ActiveRaidRecoveries.AsNoTracking()
                .Select(row => new ActiveRaidRecovery(
                    row.RaiderId, row.RaidId, row.RecoveryToken, row.StartedAtUtc, row.DutyEnabled))
                .ToList();
            transaction.Commit();
            versionChanges.Apply(
                persistedAccountVersions,
                persistedInventoryVersions,
                persistedBalanceVersions,
                persistedRaiderVersions,
                persistedReceiptVersions,
                persistedRecoveryVersions,
                persistedStockVersions);
            pendingRaidRecoveries = recoverySnapshot;
        }
        catch
        {
            ReplaceDictionary(persistedAccounts, previousAccounts);
            ReplaceDictionary(persistedInventory, previousInventory);
            ReplaceDictionary(persistedBalances, previousBalances);
            ReplaceDictionary(persistedRaiderStates, previousRaiderStates);
            ReplaceDictionary(persistedStocks, previousStocks);
            ReplaceDictionary(persistedReceipts, previousReceipts);
            throw;
        }
    }

    private HashSet<string> PersistRaiderStates(AfkDbContext database)
    {
        var active = new HashSet<string>(StringComparer.Ordinal);
        var rows = database.RaiderStates.ToList();
        var current = new Dictionary<(string Type, string Key), (object Value, string Json)>();
        foreach (var type in raiderStateTypes)
        {
            foreach (var entry in ((IPersistentStateStore)inner.RaiderStorage(type)).PersistentEntries())
            {
                var key = entry.Key.ToString()!;
                var json = SerializeState(type, entry.Value);
                current[(type.FullName!, key)] = (entry.Value, json);
                if (RaidCoordinator.TryGetDurableRaiderIdentity(
                        entry.Value, out _, out _, out var isHome, out _)
                    && !isHome)
                    active.Add(key);
            }
        }

        foreach (var entry in current)
        {
            var stored = persistedRaiderStates.GetValueOrDefault(entry.Key);
            if (active.Contains(entry.Key.Key)) continue;
            if (stored == entry.Value.Json) continue;
            var row = rows.SingleOrDefault(row =>
                row.StateType == entry.Key.Type && row.RaiderId == entry.Key.Key);
            if (row is null)
            {
                row = new RaiderStateEntity
                {
                    StateType = entry.Key.Type,
                    StateTypeHash = Hash(entry.Key.Type),
                    RaiderId = entry.Key.Key,
                    StateJson = entry.Value.Json
                };
                database.RaiderStates.Add(row);
            }
            else
            {
                EnsureExpectedVersion(row, persistedRaiderVersions, VersionKey(entry.Key));
                row.StateJson = entry.Value.Json;
            }
            if (RaidCoordinator.TryGetDurableRaiderIdentity(
                    entry.Value.Value, out _, out var slot, out var isHome, out var raidId))
            {
                row.Slot = slot;
                row.IsHome = isHome;
                row.CurrentRaidId = raidId;
            }
            persistedRaiderStates[entry.Key] = entry.Value.Json;
        }
        foreach (var obsolete in rows.Where(row =>
                     !current.ContainsKey((row.StateType, row.RaiderId))))
            database.RaiderStates.Remove(obsolete);
        PersistRaidRecoveries(database, current);
        return active;
    }

    private void PersistRaidRecoveries(
        AfkDbContext database,
        IReadOnlyDictionary<(string Type, string Key), (object Value, string Json)> states)
    {
        var rows = database.ActiveRaidRecoveries.ToList();
        var active = new Dictionary<string, (string RaidId, DateTimeOffset StartedAt, bool DutyEnabled)>(
            StringComparer.Ordinal);
        foreach (var state in states.Values)
        {
            if (!RaidCoordinator.TryGetDurableRaiderIdentity(
                    state.Value, out var raiderId, out _, out var isHome, out var raidId)
                || isHome || raidId is null)
                continue;
            if (!RaidCoordinator.TryGetDurableRaiderDuty(state.Value, out var dutyEnabled))
                throw new InvalidOperationException($"Raider '{raiderId}' has no durable duty state.");
            active[raiderId] = (raidId, DateTimeOffset.UtcNow, dutyEnabled);
        }
        foreach (var entry in active)
        {
            var row = rows.SingleOrDefault(candidate => candidate.RaiderId == entry.Key);
            if (row is null)
                database.ActiveRaidRecoveries.Add(new ActiveRaidRecoveryEntity
                {
                    RaiderId = entry.Key,
                    RaidId = entry.Value.RaidId,
                    RecoveryToken = $"raid:{entry.Key}:{entry.Value.RaidId}",
                    StartedAtUtc = entry.Value.StartedAt,
                    DutyEnabled = entry.Value.DutyEnabled
                });
            else
            {
                EnsureExpectedVersion(row, persistedRecoveryVersions, entry.Key);
                row.RaidId = entry.Value.RaidId;
                row.DutyEnabled = entry.Value.DutyEnabled;
            }
        }
        foreach (var row in rows.Where(row => !active.ContainsKey(row.RaiderId)))
            database.ActiveRaidRecoveries.Remove(row);
    }

    private void PersistAccounts(AfkDbContext database)
    {
        var current = inner.AccountStorage.Snapshot().Values.ToDictionary(
            account => account.AccountId, StringComparer.Ordinal);
        var rows = database.Accounts.ToList();
        foreach (var account in current.Values)
        {
            var json = JsonSerializer.Serialize(account, JsonOptions);
            if (persistedAccounts.GetValueOrDefault(account.AccountId) == json) continue;
            var row = rows.SingleOrDefault(row => row.AccountId == account.AccountId);
            if (row is null)
            {
                database.Accounts.Add(ToEntity(account));
            }
            else
            {
                EnsureExpectedVersion(row, persistedAccountVersions, account.AccountId);
                Apply(row, account);
            }
            persistedAccounts[account.AccountId] = json;
        }
        foreach (var row in rows.Where(row => !current.ContainsKey(row.AccountId)))
        {
            EnsureExpectedVersion(row, persistedAccountVersions, row.AccountId);
            database.Accounts.Remove(row);
            persistedAccounts.Remove(row.AccountId);
        }
    }

    private void PersistInventory(AfkDbContext database, HashSet<string> activeRaiderIds)
    {
        var current = inner.InventoryStorage.Snapshot();
        var rows = database.InventoryStates.ToList();
        foreach (var (raiderId, state) in current)
        {
            if (activeRaiderIds.Contains(raiderId)) continue;
            var json = SerializeInventory(state);
            if (persistedInventory.GetValueOrDefault(raiderId) == json) continue;
            var row = rows.SingleOrDefault(candidate => candidate.RaiderId == raiderId);
            if (row is null)
                database.InventoryStates.Add(new InventoryStateEntity
                {
                    RaiderId = raiderId,
                    StateJson = json
                });
            else
            {
                EnsureExpectedVersion(row, persistedInventoryVersions, raiderId);
                row.StateJson = json;
            }
            persistedInventory[raiderId] = json;
        }
        foreach (var row in rows.Where(row => !current.ContainsKey(row.RaiderId)))
        {
            EnsureExpectedVersion(row, persistedInventoryVersions, row.RaiderId);
            database.InventoryStates.Remove(row);
            persistedInventory.Remove(row.RaiderId);
        }
    }

    private void PersistBalances(AfkDbContext database, HashSet<string> activeRaiderIds)
    {
        var current = inner.BalanceStorage.Snapshot();
        var rows = database.BalanceStates.ToList();
        foreach (var (raiderId, state) in current)
        {
            if (activeRaiderIds.Contains(raiderId)) continue;
            if (persistedBalances.TryGetValue(raiderId, out var previous)
                && Equal(previous, state))
                continue;
            var row = rows.SingleOrDefault(candidate => candidate.RaiderId == raiderId);
            if (row is null)
            {
                row = new BalanceStateEntity { RaiderId = raiderId };
                database.BalanceStates.Add(row);
            }
            else EnsureExpectedVersion(row, persistedBalanceVersions, raiderId);
            Apply(row, state);
            persistedBalances[raiderId] = Clone(row);
        }
        foreach (var row in rows.Where(row => !current.ContainsKey(row.RaiderId)))
        {
            EnsureExpectedVersion(row, persistedBalanceVersions, row.RaiderId);
            database.BalanceStates.Remove(row);
            persistedBalances.Remove(row.RaiderId);
        }
    }

    private void PersistReceipts(AfkDbContext database)
    {
        var current = inner.ReceiptStorage.Snapshot();
        var rows = database.RequestReceipts.ToList();
        foreach (var (key, json) in current)
        {
            if (persistedReceipts.GetValueOrDefault(key) == json) continue;
            var row = rows.SingleOrDefault(candidate =>
                candidate.AccountId == key.AccountId
                && candidate.RequestKind == key.Kind
                && candidate.RequestId == key.RequestId);
            if (row is null)
            {
                database.RequestReceipts.Add(new RequestReceiptEntity
                {
                    AccountId = key.AccountId,
                    RequestKind = key.Kind,
                    RequestId = key.RequestId,
                    ResultJson = json
                });
            }
            else
            {
                EnsureExpectedVersion(row, persistedReceiptVersions, (key.AccountId, key.Kind, key.RequestId));
                row.ResultJson = json;
            }
            persistedReceipts[key] = json;
        }
        foreach (var row in rows.Where(row =>
                     !current.ContainsKey((row.AccountId, row.RequestKind, row.RequestId))))
        {
            EnsureExpectedVersion(row, persistedReceiptVersions,
                (row.AccountId, row.RequestKind, row.RequestId));
            database.RequestReceipts.Remove(row);
            persistedReceipts.Remove((row.AccountId, row.RequestKind, row.RequestId));
        }
    }

    private void PersistStocks(AfkDbContext database)
    {
        var rows = database.SharedStockStates.ToList();
        var current = new Dictionary<(string StockType, string KeyType, string KeyJson), string>();
        foreach (var (keyType, stockType) in stockTypes)
            foreach (var entry in ((IPersistentStateStore)inner.StockStorage(keyType, stockType))
                         .PersistentEntries())
            {
                var keyJson = JsonSerializer.Serialize(entry.Key, entry.Key.GetType(), JsonOptions);
                var stateJson = SerializeStock(stockType, entry.Value);
                current[(stockType.FullName!, keyType.FullName!, keyJson)] = stateJson;
            }
        foreach (var entry in current)
        {
            if (persistedStocks.GetValueOrDefault(entry.Key) == entry.Value) continue;
            var row = rows.SingleOrDefault(candidate =>
                candidate.StockType == entry.Key.StockType
                && candidate.KeyType == entry.Key.KeyType
                && candidate.KeyJson == entry.Key.KeyJson);
            if (row is null)
                database.SharedStockStates.Add(new SharedStockStateEntity
                {
                    StockType = entry.Key.StockType,
                    KeyType = entry.Key.KeyType,
                    KeyJson = entry.Key.KeyJson,
                    KeyHash = Hash($"{entry.Key.StockType}\0{entry.Key.KeyType}\0{entry.Key.KeyJson}"),
                    StateJson = entry.Value
                });
            else
            {
                EnsureExpectedVersion(row, persistedStockVersions, VersionKey(entry.Key));
                row.StateJson = entry.Value;
            }
            persistedStocks[entry.Key] = entry.Value;
        }
        foreach (var row in rows.Where(row =>
                     !current.ContainsKey((row.StockType, row.KeyType, row.KeyJson))))
            database.SharedStockStates.Remove(row);
    }

    private static void EnsureExpectedVersion<TEntity>(
        TEntity entity,
        IReadOnlyDictionary<string, byte[]> versions,
        string key)
        where TEntity : class
    {
        if (!versions.TryGetValue(key, out var expected))
            return;
        var current = entity.GetType().GetProperty("RowVersion")!.GetValue(entity) as byte[];
        if (current is null || !current.AsSpan().SequenceEqual(expected))
            throw new DbUpdateConcurrencyException($"Durable state '{key}' changed concurrently.");
    }

    private static void EnsureExpectedVersion<TEntity>(
        TEntity entity,
        IReadOnlyDictionary<(string, string, string), byte[]> versions,
        (string, string, string) key)
        where TEntity : class
    {
        if (!versions.TryGetValue(key, out var expected))
            return;
        var current = (byte[])entity.GetType().GetProperty("RowVersion")!.GetValue(entity)!;
        if (!current.AsSpan().SequenceEqual(expected))
            throw new DbUpdateConcurrencyException($"Durable state changed concurrently.");
    }

    private static string VersionKey((string Type, string Key) key) => $"{key.Type}\n{key.Key}";
    private static string VersionKey((string StockType, string KeyType, string KeyJson) key) =>
        $"{key.StockType}\n{key.KeyType}\n{key.KeyJson}";

    private sealed record TrackedEntityChange(object Entity, bool Deleted);

    private sealed class VersionChanges
    {
        private readonly Dictionary<string, byte[]?> accounts = [];
        private readonly Dictionary<string, byte[]?> inventory = [];
        private readonly Dictionary<string, byte[]?> balances = [];
        private readonly Dictionary<string, byte[]?> raiders = [];
        private readonly Dictionary<(string, string, string), byte[]?> receipts = [];
        private readonly Dictionary<string, byte[]?> recoveries = [];
        private readonly Dictionary<string, byte[]?> stocks = [];

        public static VersionChanges From(IEnumerable<TrackedEntityChange> changes)
        {
            var result = new VersionChanges();
            foreach (var change in changes)
            {
                switch (change.Entity)
                {
                    case AccountStateEntity entity:
                        result.accounts[entity.AccountId] = change.Deleted ? null : entity.RowVersion;
                        break;
                    case InventoryStateEntity entity:
                        result.inventory[entity.RaiderId] = change.Deleted ? null : entity.RowVersion;
                        break;
                    case BalanceStateEntity entity:
                        result.balances[entity.RaiderId] = change.Deleted ? null : entity.RowVersion;
                        break;
                    case RaiderStateEntity entity:
                        result.raiders[VersionKey((entity.StateType, entity.RaiderId))] =
                            change.Deleted ? null : entity.RowVersion;
                        break;
                    case RequestReceiptEntity entity:
                        result.receipts[(entity.AccountId, entity.RequestKind, entity.RequestId)] =
                            change.Deleted ? null : entity.RowVersion;
                        break;
                    case ActiveRaidRecoveryEntity entity:
                        result.recoveries[entity.RaiderId] = change.Deleted ? null : entity.RowVersion;
                        break;
                    case SharedStockStateEntity entity:
                        result.stocks[VersionKey((entity.StockType, entity.KeyType, entity.KeyJson))] =
                            change.Deleted ? null : entity.RowVersion;
                        break;
                }
            }
            return result;
        }

        public void Apply(
            Dictionary<string, byte[]> accountVersions,
            Dictionary<string, byte[]> inventoryVersions,
            Dictionary<string, byte[]> balanceVersions,
            Dictionary<string, byte[]> raiderVersions,
            Dictionary<(string, string, string), byte[]> receiptVersions,
            Dictionary<string, byte[]> recoveryVersions,
            Dictionary<string, byte[]> stockVersions)
        {
            Apply(accounts, accountVersions);
            Apply(inventory, inventoryVersions);
            Apply(balances, balanceVersions);
            Apply(raiders, raiderVersions);
            Apply(receipts, receiptVersions);
            Apply(recoveries, recoveryVersions);
            Apply(stocks, stockVersions);
        }

        private static void Apply<TKey>(
            IReadOnlyDictionary<TKey, byte[]?> changes,
            Dictionary<TKey, byte[]> versions)
            where TKey : notnull
        {
            foreach (var change in changes)
            {
                if (change.Value is null) versions.Remove(change.Key);
                else versions[change.Key] = change.Value;
            }
        }
    }

    private static string SerializeState(Type type, object state) =>
        RaidCoordinator.TrySerializeDurableRaiderState(type, state, out var json)
            ? json
            : JsonSerializer.Serialize(state, type, JsonOptions);

    private static object? DeserializeState(Type type, string json) =>
        RaidCoordinator.TryDeserializeDurableRaiderState(type, json, out var state)
            ? state
            : JsonSerializer.Deserialize(json, type, JsonOptions);

    private static string SerializeStock(Type type, object stock) =>
        RaidCoordinator.TrySerializeDurableStock(type, stock, out var json)
            ? json
            : JsonSerializer.Serialize(stock, type, JsonOptions);

    private static object DeserializeStock(Type type, string json) =>
        RaidCoordinator.TryDeserializeDurableStock(type, json, out var stock)
            ? stock!
            : JsonSerializer.Deserialize(json, type, JsonOptions)
                ?? throw new InvalidOperationException("The durable stock snapshot is empty.");

    private static AccountRecord ToAccount(AccountStateEntity row) => new(
        row.AccountId, row.Slot, row.AccessTokenHash, row.RaiderId,
        row.LegacyRaidId, row.LegacyPlayerId, row.ProviderIssuer, row.ProviderSubjectHash,
        row.AgeConfirmedAt, row.DeletedAt, row.SessionGeneration);

    private static AccountStateEntity ToEntity(AccountRecord account) => new()
    {
        AccountId = account.AccountId,
        Slot = account.Slot,
        AccessTokenHash = account.AccessTokenHash,
        RaiderId = account.RaiderId,
        LegacyRaidId = account.LegacyRaidId,
        LegacyPlayerId = account.LegacyPlayerId,
        ProviderIssuer = account.ProviderIssuer,
        ProviderSubjectHash = account.ProviderSubjectHash,
        ProviderIdentityHash = ProviderIdentityHash(account),
        AgeConfirmedAt = account.AgeConfirmedAt,
        DeletedAt = account.DeletedAt,
        SessionGeneration = account.SessionGeneration
    };

    private static void Apply(AccountStateEntity row, AccountRecord account)
    {
        row.Slot = account.Slot;
        row.AccessTokenHash = account.AccessTokenHash;
        row.RaiderId = account.RaiderId;
        row.LegacyRaidId = account.LegacyRaidId;
        row.LegacyPlayerId = account.LegacyPlayerId;
        row.ProviderIssuer = account.ProviderIssuer;
        row.ProviderSubjectHash = account.ProviderSubjectHash;
        row.ProviderIdentityHash = ProviderIdentityHash(account);
        row.AgeConfirmedAt = account.AgeConfirmedAt;
        row.DeletedAt = account.DeletedAt;
        row.SessionGeneration = account.SessionGeneration;
    }

    private void RestoreInventory(string raiderId, string json)
    {
        var snapshot = JsonSerializer.Deserialize<InventorySnapshot>(json, JsonOptions)
            ?? throw new InvalidOperationException($"Raider inventory '{raiderId}' is empty.");
        var starter = snapshot.OwnedWeapons.FirstOrDefault()
            ?? ShopCatalog.CreateWeaponInstance(ShopCatalog.GetStarterWeapon());
        var state = inner.InventoryStorage.Ensure(raiderId, () => starter);
        state.OwnedWeapons.Clear();
        state.OwnedWeapons.AddRange(snapshot.OwnedWeapons);
        state.EquippedWeaponInstanceId = snapshot.EquippedWeaponInstanceId;
        state.DeployedWeaponCatalogId = snapshot.DeployedWeaponCatalogId;
        state.Stash.ReplaceItems(snapshot.StashItems);
        state.Shield = snapshot.Shield;
        state.DeployedShield = snapshot.DeployedShield;
        state.ShieldDecisionVisit = snapshot.ShieldDecisionVisit;
        state.SupplyStock.Clear();
        foreach (var entry in snapshot.SupplyStock) state.SupplyStock.Add(entry.Key, entry.Value);
        state.StagedSupplies.Clear();
        foreach (var entry in snapshot.StagedSupplies) state.StagedSupplies.Add(entry.Key, entry.Value);
    }

    private static string SerializeInventory(RaiderInventoryState state) =>
        JsonSerializer.Serialize(new InventorySnapshot(
            state.OwnedWeapons,
            state.EquippedWeaponInstanceId,
            state.DeployedWeaponCatalogId,
            state.Stash.Items,
            state.SupplyStock,
            state.StagedSupplies,
            state.Shield,
            state.DeployedShield,
            state.ShieldDecisionVisit), JsonOptions);

    private static void Apply(BalanceStateEntity row, RaiderBalanceState state)
    {
        row.Coins = state.Coins;
        row.FreeSignal = state.FreeSignal;
        row.BankedSignal = state.BankedSignal;
        row.SignalMax = state.SignalMax;
        row.LastSignalRegenAt = state.LastSignalRegenAt;
    }

    private static bool Equal(BalanceStateEntity row, RaiderBalanceState state) =>
        row.Coins == state.Coins
        && row.FreeSignal == state.FreeSignal
        && row.BankedSignal == state.BankedSignal
        && row.SignalMax == state.SignalMax
        && row.LastSignalRegenAt == state.LastSignalRegenAt;

    private static BalanceStateEntity Clone(BalanceStateEntity state) => new()
    {
        RaiderId = state.RaiderId,
        Coins = state.Coins,
        FreeSignal = state.FreeSignal,
        BankedSignal = state.BankedSignal,
        SignalMax = state.SignalMax,
        LastSignalRegenAt = state.LastSignalRegenAt,
        RowVersion = state.RowVersion
    };

    private static string? ProviderIdentityHash(AccountRecord account) =>
        account.ProviderIssuer is null || account.ProviderSubjectHash is null
            ? null
            : Hash($"{account.ProviderIssuer}\0{account.ProviderSubjectHash}");

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static void ReplaceDictionary<TKey, TValue>(
        Dictionary<TKey, TValue> target,
        IReadOnlyDictionary<TKey, TValue> source)
        where TKey : notnull
    {
        target.Clear();
        foreach (var entry in source) target.Add(entry.Key, entry.Value);
    }

    private sealed record InventorySnapshot(
        IReadOnlyList<OwnedWeapon> OwnedWeapons,
        string? EquippedWeaponInstanceId,
        string? DeployedWeaponCatalogId,
        IReadOnlyList<ItemView> StashItems,
        IReadOnlyDictionary<string, int> SupplyStock,
        IReadOnlyDictionary<string, int> StagedSupplies,
        ShieldLoadout Shield,
        ShieldLoadout DeployedShield,
        int ShieldDecisionVisit);

    private sealed class SqlUnitOfWork(
        SqlGameStateStore store,
        IStorageUnitOfWork underlying,
        bool owner) : IStorageUnitOfWork
    {
        public IStorageUnitOfWork Underlying { get; } = underlying;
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

file static class DictionaryExtensions
{
    public static void AddRange<TKey, TValue>(
        this Dictionary<TKey, TValue> target,
        IEnumerable<KeyValuePair<TKey, TValue>> values)
        where TKey : notnull
    {
        foreach (var value in values) target.Add(value.Key, value.Value);
    }
}
