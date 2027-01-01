using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.IO.Compression;
using AFKRaiders.Server.Domain;
using Microsoft.EntityFrameworkCore;

namespace AFKRaiders.Server.Persistence;

internal enum SqlCommitPhase
{
    BeforeTransaction,
    AfterTransactionOpened,
    AfterAggregateLock,
    BeforeSave,
    AfterSave,
    AfterCommit
}

internal enum SqlCommitKind
{
    Other,
    Admission,
    Checkpoint,
    Settlement
}

internal interface ISqlCommitFaultInjector
{
    void BeforePhase(SqlCommitPhase phase, SqlCommitKind kind);
}

internal sealed class SqlGameStateStore :
    IGameStateStore,
    IActiveRaidRecoveryStore,
    IRulesVersionedStateStore,
    IDurableWorldCheckpointStore,
    IDurableJournalStore
{
    private static readonly JsonSerializerOptions JsonOptions = new();
    private readonly IDbContextFactory<AfkDbContext> databaseFactory;
    private readonly InMemoryGameStateStore inner = new();
    private readonly SqlPrivateEventStore privateEvents;
    private readonly HashSet<Type> raiderStateTypes = [];
    private readonly HashSet<Type> worldStateTypes = [];
    private readonly HashSet<(Type Key, Type Value)> stockTypes = [];
    private readonly Dictionary<string, string> persistedAccounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> persistedInventory = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BalanceStateEntity> persistedBalances = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Type, string Key), string> persistedRaiderStates = [];
    private readonly Dictionary<string, DurableWorldCheckpoint> persistedWorldStates =
        new(StringComparer.Ordinal);
    private readonly Dictionary<(string StockType, string KeyType, string KeyJson), string> persistedStocks = [];
    private readonly Dictionary<(string AccountId, string Kind, string RequestId), string> persistedReceipts = [];
    private readonly Dictionary<string, byte[]> persistedRaiderVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedInventoryVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedBalanceVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedAccountVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<(string, string, string), byte[]> persistedReceiptVersions = [];
    private readonly Dictionary<string, byte[]> persistedRecoveryVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedWorldVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> persistedStockVersions = new(StringComparer.Ordinal);
    private readonly HashSet<string> persistedLedgerEntryIds = new(StringComparer.Ordinal);
    private List<ActiveRaidRecovery> pendingRaidRecoveries = [];
    private List<DurableWorldCheckpoint> worldCheckpoints = [];
    private StorageCheckpoint transactionCheckpoint;
    private IReadOnlyDictionary<string, int> transactionLedgerStreamLengths =
        new Dictionary<string, int>(StringComparer.Ordinal);
    private readonly ISqlCommitFaultInjector? faultInjector;
    private readonly string? isolationNamespace;
    private int transactionDepth;
    private string rulesVersion = RaidSimulation.LegacyRulesVersion;

    public SqlGameStateStore(
        IDbContextFactory<AfkDbContext> databaseFactory,
        ISqlCommitFaultInjector? faultInjector = null,
        string? isolationNamespace = null)
    {
        this.databaseFactory = databaseFactory;
        this.faultInjector = faultInjector;
        this.isolationNamespace = string.IsNullOrWhiteSpace(isolationNamespace)
            ? null
            : isolationNamespace.Trim();
        if (this.isolationNamespace?.Length > 96)
            throw new ArgumentException(
                "The SQL isolation namespace cannot exceed 96 characters.",
                nameof(isolationNamespace));
        privateEvents = new SqlPrivateEventStore(
            databaseFactory, inner.PrivateEventStorage, TryResolveAccountId,
            isolationNamespace);
        Load();
    }

    public string PersistenceName => "SqlServer";
    private string IsolationPrefix =>
        isolationNamespace is null ? string.Empty : $"{isolationNamespace}-";
    public IAccountStore Accounts => inner.Accounts;
    public IInventoryStore Inventory => inner.Inventory;
    public IBalanceStore Balances => inner.Balances;
    public IDomainLedgerStore Ledger => inner.Ledger;
    public IRequestReceiptStore RequestReceipts => inner.RequestReceipts;
    public IPrivateEventStore PrivateEvents => privateEvents;
    public IReadOnlyList<ActiveRaidRecovery> PendingRaidRecoveries => pendingRaidRecoveries;
    public IReadOnlyList<DurableWorldCheckpoint> WorldCheckpoints => worldCheckpoints;
    public void UseRulesVersion(string rulesVersion)
    {
        if (string.IsNullOrWhiteSpace(rulesVersion))
            throw new ArgumentException(
                "The rules version is required.",
                nameof(rulesVersion));
        this.rulesVersion = rulesVersion;
    }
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
        if (checkpoint.HasFlag(StorageCheckpoint.Balances)
            || checkpoint.HasFlag(StorageCheckpoint.Inventory)
            || checkpoint.HasFlag(StorageCheckpoint.WorldState))
            checkpoint |= StorageCheckpoint.Ledger;
        var underlying = inner.BeginUnitOfWork(captureRollback, checkpoint);
        var owner = transactionDepth++ == 0;
        if (owner)
        {
            transactionCheckpoint = checkpoint;
            transactionLedgerStreamLengths = inner.LedgerStorage.StreamLengths();
        }
        else
        {
            transactionCheckpoint |= checkpoint;
        }
        return new SqlUnitOfWork(this, underlying, owner);
    }

    public void CaptureUnitOfWorkSnapshot(StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
        inner.CaptureUnitOfWorkSnapshot(checkpoint);

    public IRaidWorldStateStore<TState> Worlds<TState>()
    {
        worldStateTypes.Add(typeof(TState));
        return inner.Worlds<TState>();
    }

    private void Load()
    {
        using var database = databaseFactory.CreateDbContext();
        var accountRows = database.Accounts.AsNoTracking();
        if (isolationNamespace is not null)
            accountRows = accountRows.Where(row =>
                row.RaiderId.StartsWith(IsolationPrefix));
        else
            accountRows = accountRows.Where(row =>
                !row.RaiderId.StartsWith("s1load-"));
        foreach (var row in accountRows.OrderBy(row => row.AccountId))
        {
            var account = ToAccount(row);
            inner.Accounts.Add(account);
            persistedAccounts[account.AccountId] = JsonSerializer.Serialize(account, JsonOptions);
            persistedAccountVersions[account.AccountId] = row.RowVersion;
        }

        var balanceRows = database.BalanceStates.AsNoTracking();
        if (isolationNamespace is not null)
            balanceRows = balanceRows.Where(row =>
                row.RaiderId.StartsWith(IsolationPrefix));
        else
            balanceRows = balanceRows.Where(row =>
                !row.RaiderId.StartsWith("s1load-"));
        foreach (var row in balanceRows)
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

        var inventoryRows = database.InventoryStates.AsNoTracking();
        if (isolationNamespace is not null)
            inventoryRows = inventoryRows.Where(row =>
                row.RaiderId.StartsWith(IsolationPrefix));
        else
            inventoryRows = inventoryRows.Where(row =>
                !row.RaiderId.StartsWith("s1load-"));
        foreach (var row in inventoryRows)
        {
            RestoreInventory(row.RaiderId, row.StateJson);
            persistedInventory[row.RaiderId] = row.StateJson;
            persistedInventoryVersions[row.RaiderId] = row.RowVersion;
        }

        var raiderRows = database.RaiderStates.AsNoTracking();
        if (isolationNamespace is not null)
            raiderRows = raiderRows.Where(row =>
                row.RaiderId.StartsWith(IsolationPrefix));
        else
            raiderRows = raiderRows.Where(row =>
                !row.RaiderId.StartsWith("s1load-"));
        foreach (var row in raiderRows)
        {
            var type = ResolveType(row.StateType);
            LoadRaiderState(type, row);
        }

        var stockRows = database.SharedStockStates.AsNoTracking();
        if (isolationNamespace is not null)
            stockRows = stockRows.Where(row =>
                row.IsolationNamespace == isolationNamespace);
        else
            stockRows = stockRows.Where(row => row.IsolationNamespace == null);
        foreach (var row in stockRows)
            LoadStockState(ResolveType(row.KeyType), ResolveType(row.StockType), row);

        var receiptRows = database.RequestReceipts.AsNoTracking();
        if (isolationNamespace is not null)
            receiptRows = receiptRows.Where(row =>
                row.AccountId.StartsWith(IsolationPrefix));
        else
            receiptRows = receiptRows.Where(row =>
                !row.AccountId.StartsWith("s1load-"));
        foreach (var row in receiptRows)
        {
            var key = (row.AccountId, row.RequestKind, row.RequestId);
            persistedReceipts.Add(key, row.ResultJson);
            persistedReceiptVersions[key] = row.RowVersion;
        }
        RestoreReceiptEntries();

        var ledgerRows = database.DomainLedgerEntries.AsNoTracking();
        if (isolationNamespace is not null)
            ledgerRows = ledgerRows.Where(row =>
                row.RaiderId != null && row.RaiderId.StartsWith(IsolationPrefix));
        else
            ledgerRows = ledgerRows.Where(row =>
                row.RaiderId == null && !row.TransactionId.Contains("s1load-")
                || row.RaiderId != null && !row.RaiderId.StartsWith("s1load-"));
        foreach (var row in ledgerRows.OrderBy(row => row.AtUtc))
        {
            var entry = ToLedgerEntry(row);
            inner.LedgerStorage.Import(entry);
            persistedLedgerEntryIds.Add(entry.EntryId);
        }

        var checkpointQuery = database.WorldCheckpoints.AsNoTracking();
        if (isolationNamespace is not null)
            checkpointQuery = checkpointQuery.Where(row =>
                row.RaidId.StartsWith(IsolationPrefix));
        else
            checkpointQuery = checkpointQuery.Where(row =>
                !row.RaidId.StartsWith("s1load-"));
        var checkpointRows = checkpointQuery.OrderBy(row => row.StartedAtUtc)
            .ToArray();
        foreach (var row in checkpointRows)
        {
            var checkpoint = new DurableWorldCheckpoint(
                row.RaidId,
                row.InviteHash,
                row.StateType,
                row.Seed,
                row.StartedAtUtc,
                row.RulesVersion,
                (BalanceExperimentArm)row.BalanceExperimentArm,
                row.UseTableBackedLoot,
                row.FastPacing,
                row.RiskReward,
                row.Danger,
                row.StateJson,
                row.Revision,
                row.IsActive);
            persistedWorldStates[row.RaidId] = checkpoint;
            persistedWorldVersions[row.RaidId] = row.RowVersion;
        }
        worldCheckpoints = checkpointRows.Select(row => persistedWorldStates[row.RaidId]).ToList();

        var recoveryQuery = database.ActiveRaidRecoveries.AsNoTracking();
        if (isolationNamespace is not null)
            recoveryQuery = recoveryQuery.Where(row =>
                row.RaiderId.StartsWith(IsolationPrefix));
        else
            recoveryQuery = recoveryQuery.Where(row =>
                !row.RaiderId.StartsWith("s1load-"));
        var recoveryRows = recoveryQuery.OrderBy(row => row.StartedAtUtc)
            .ToArray();
        foreach (var row in recoveryRows)
            persistedRecoveryVersions[row.RaiderId] = row.RowVersion;
        pendingRaidRecoveries = recoveryRows.Select(row => new ActiveRaidRecovery(
            row.RaiderId,
            row.RaidId,
            row.RecoveryToken,
            row.StartedAtUtc,
            row.DutyEnabled,
            row.PreAdmissionRaiderStateType,
            row.PreAdmissionRaiderStateJson,
            row.PreAdmissionInventoryJson,
            row.PreAdmissionBalanceJson)).ToList();
        privateEvents.Load();
    }

    private string? TryResolveAccountId(string raiderId) =>
        inner.Accounts.All()
            .SingleOrDefault(account => account.RaiderId == raiderId)?.AccountId;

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
                Persist(transactionCheckpoint);
                unit.Underlying.Commit();
            }
            else unit.Underlying.Rollback();
        }
        catch (SqlCommittedFaultException exception)
        {
            unit.Underlying.Commit();
            throw exception.InnerException!;
        }
        catch
        {
            unit.Underlying.Rollback();
            throw;
        }
        finally
        {
            transactionDepth = 0;
            transactionCheckpoint = StorageCheckpoint.None;
            transactionLedgerStreamLengths = new Dictionary<string, int>(StringComparer.Ordinal);
        }
    }

    private void Persist(StorageCheckpoint checkpoint)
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
        var previousWorlds = new Dictionary<string, DurableWorldCheckpoint>(
            persistedWorldStates, StringComparer.Ordinal);
        var newlyIndexedLedgerIds = Array.Empty<string>();
        var committed = false;
        try
        {
            AppendMaterializedLedgerEntries(checkpoint);
            var pendingLedgerEntries = inner.LedgerStorage.EntriesAfter(
                transactionLedgerStreamLengths);
            var activeRecoveries = ActiveRecoveries();
            var commitKind = ClassifyCommit(checkpoint, pendingLedgerEntries, activeRecoveries);
            using var database = databaseFactory.CreateDbContext();
            faultInjector?.BeforePhase(SqlCommitPhase.BeforeTransaction, commitKind);
            using var transaction = database.Database.BeginTransaction();
            faultInjector?.BeforePhase(SqlCommitPhase.AfterTransactionOpened, commitKind);
            database.StoreMetadata
                .FromSqlRaw("SELECT * FROM StoreMetadata WITH (UPDLOCK, ROWLOCK) WHERE Id = 1")
                .Single();
            faultInjector?.BeforePhase(SqlCommitPhase.AfterAggregateLock, commitKind);
            if (checkpoint.HasFlag(StorageCheckpoint.RaiderState))
                PersistRaiderStates(database, activeRecoveries);
            if (checkpoint.HasFlag(StorageCheckpoint.Accounts))
                PersistAccounts(database);
            if (checkpoint.HasFlag(StorageCheckpoint.Inventory))
                PersistInventory(database);
            if (checkpoint.HasFlag(StorageCheckpoint.Balances))
                PersistBalances(database);
            if (checkpoint.HasFlag(StorageCheckpoint.Receipts))
                PersistReceipts(database);
            if (checkpoint.HasFlag(StorageCheckpoint.Events))
                privateEvents.Persist(database);
            if (checkpoint.HasFlag(StorageCheckpoint.SharedStock))
                PersistStocks(database);
            if (checkpoint.HasFlag(StorageCheckpoint.WorldState))
                PersistWorldStates(database);
            newlyIndexedLedgerIds = PersistLedger(database, pendingLedgerEntries);
            var trackedChanges = database.ChangeTracker.Entries()
                .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .Select(entry => new TrackedEntityChange(
                    entry.Entity, entry.State == EntityState.Deleted))
                .ToArray();
            faultInjector?.BeforePhase(SqlCommitPhase.BeforeSave, commitKind);
            database.SaveChanges();
            faultInjector?.BeforePhase(SqlCommitPhase.AfterSave, commitKind);
            var versionChanges = VersionChanges.From(trackedChanges);
            var checkpointSnapshot = CurrentCheckpoints();
            transaction.Commit();
            committed = true;
            versionChanges.Apply(
                persistedAccountVersions,
                persistedInventoryVersions,
                persistedBalanceVersions,
                persistedRaiderVersions,
                persistedReceiptVersions,
                persistedRecoveryVersions,
                persistedWorldVersions,
                persistedStockVersions);
            pendingRaidRecoveries = activeRecoveries;
            worldCheckpoints = checkpointSnapshot;
            if (checkpoint.HasFlag(StorageCheckpoint.Events))
                privateEvents.Commit();
            faultInjector?.BeforePhase(SqlCommitPhase.AfterCommit, commitKind);
        }
        catch (Exception exception)
        {
            if (committed)
                throw new SqlCommittedFaultException(exception);
            ReplaceDictionary(persistedAccounts, previousAccounts);
            ReplaceDictionary(persistedInventory, previousInventory);
            ReplaceDictionary(persistedBalances, previousBalances);
            ReplaceDictionary(persistedRaiderStates, previousRaiderStates);
            ReplaceDictionary(persistedStocks, previousStocks);
            ReplaceDictionary(persistedReceipts, previousReceipts);
            ReplaceDictionary(persistedWorldStates, previousWorlds);
            foreach (var entryId in newlyIndexedLedgerIds)
                persistedLedgerEntryIds.Remove(entryId);
            throw;
        }
    }

    private void PersistRaiderStates(
        AfkDbContext database,
        IReadOnlyList<ActiveRaidRecovery> activeRecoveries)
    {
        var current = new Dictionary<(string Type, string Key), (object Value, string Json)>();
        foreach (var type in raiderStateTypes)
        {
            foreach (var entry in ((IPersistentStateStore)inner.RaiderStorage(type)).PersistentEntries())
            {
                var key = entry.Key.ToString()!;
                var json = SerializeState(type, entry.Value);
                current[(type.FullName!, key)] = (entry.Value, json);
            }
        }

        var changed = current.Where(entry =>
            persistedRaiderStates.GetValueOrDefault(entry.Key) != entry.Value.Json)
            .ToArray();
        var obsoleteKeys = persistedRaiderStates.Keys
            .Where(key => !current.ContainsKey(key))
            .ToArray();
        var affectedRaiderIds = changed.Select(entry => entry.Key.Key)
            .Concat(obsoleteKeys.Select(key => key.Key))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var rows = affectedRaiderIds.Length == 0
            ? []
            : database.RaiderStates
                .Where(row => affectedRaiderIds.Contains(row.RaiderId))
                .ToList();
        foreach (var entry in changed)
        {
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
        {
            database.RaiderStates.Remove(obsolete);
            persistedRaiderStates.Remove((obsolete.StateType, obsolete.RaiderId));
        }
        PersistRaidRecoveries(database, activeRecoveries);
    }

    private void PersistRaidRecoveries(
        AfkDbContext database,
        IReadOnlyList<ActiveRaidRecovery> recoveries)
    {
        var active = recoveries.ToDictionary(recovery => recovery.RaiderId, StringComparer.Ordinal);
        var affected = active.Keys.Concat(persistedRecoveryVersions.Keys)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var rows = affected.Length == 0
            ? []
            : database.ActiveRaidRecoveries.Where(row => affected.Contains(row.RaiderId)).ToList();
        foreach (var entry in active)
        {
            var existing = rows.SingleOrDefault(candidate => candidate.RaiderId == entry.Key);
            var row = existing;
            if (row is null)
                database.ActiveRaidRecoveries.Add(new ActiveRaidRecoveryEntity
                {
                    RaiderId = entry.Key,
                    RaidId = entry.Value.RaidId,
                    RecoveryToken = entry.Value.RecoveryToken,
                    StartedAtUtc = entry.Value.StartedAtUtc,
                    DutyEnabled = entry.Value.DutyEnabled,
                    PreAdmissionRaiderStateType = entry.Value.PreAdmissionRaiderStateType,
                    PreAdmissionRaiderStateJson = entry.Value.PreAdmissionRaiderStateJson,
                    PreAdmissionInventoryJson = entry.Value.PreAdmissionInventoryJson,
                    PreAdmissionBalanceJson = entry.Value.PreAdmissionBalanceJson
                });
            else
            {
                EnsureExpectedVersion(row, persistedRecoveryVersions, entry.Key);
                row.RaidId = entry.Value.RaidId;
                row.DutyEnabled = entry.Value.DutyEnabled;
                row.PreAdmissionRaiderStateType ??= entry.Value.PreAdmissionRaiderStateType;
                row.PreAdmissionRaiderStateJson ??= entry.Value.PreAdmissionRaiderStateJson;
                row.PreAdmissionInventoryJson ??= entry.Value.PreAdmissionInventoryJson;
                row.PreAdmissionBalanceJson ??= entry.Value.PreAdmissionBalanceJson;
            }
        }
        foreach (var row in rows.Where(row => !active.ContainsKey(row.RaiderId)))
            database.ActiveRaidRecoveries.Remove(row);
    }

    private void PersistAccounts(AfkDbContext database)
    {
        var current = inner.AccountStorage.Snapshot().Values.ToDictionary(
            account => account.AccountId, StringComparer.Ordinal);
        var changed = current.Where(entry =>
            persistedAccounts.GetValueOrDefault(entry.Key) != JsonSerializer.Serialize(entry.Value, JsonOptions))
            .ToArray();
        var removed = persistedAccounts.Keys.Where(key => !current.ContainsKey(key)).ToArray();
        var affectedIds = changed.Select(entry => entry.Key)
            .Concat(removed)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var rows = affectedIds.Length == 0
            ? []
            : database.Accounts.Where(row => affectedIds.Contains(row.AccountId)).ToList();
        foreach (var (accountId, account) in changed)
        {
            var json = JsonSerializer.Serialize(account, JsonOptions);
            var row = rows.SingleOrDefault(row => row.AccountId == accountId);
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

    private void PersistInventory(AfkDbContext database)
    {
        var current = inner.InventoryStorage.Snapshot();
        var changed = current.Where(entry =>
            persistedInventory.GetValueOrDefault(entry.Key) != SerializeInventory(entry.Value)).ToArray();
        var removed = persistedInventory.Keys.Where(key => !current.ContainsKey(key)).ToArray();
        var affectedIds = changed.Select(entry => entry.Key)
            .Concat(removed)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var rows = affectedIds.Length == 0
            ? []
            : database.InventoryStates.Where(row => affectedIds.Contains(row.RaiderId)).ToList();
        foreach (var (raiderId, state) in changed)
        {
            var json = SerializeInventory(state);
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

    private void PersistBalances(AfkDbContext database)
    {
        var current = inner.BalanceStorage.Snapshot();
        var changed = current.Where(entry =>
            !persistedBalances.TryGetValue(entry.Key, out var previous) || !Equal(previous, entry.Value))
            .ToArray();
        var removed = persistedBalances.Keys.Where(key => !current.ContainsKey(key)).ToArray();
        var affectedIds = changed.Select(entry => entry.Key)
            .Concat(removed)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var rows = affectedIds.Length == 0
            ? []
            : database.BalanceStates.Where(row => affectedIds.Contains(row.RaiderId)).ToList();
        foreach (var (raiderId, state) in changed)
        {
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
        var changed = current.Where(entry =>
            persistedReceipts.GetValueOrDefault(entry.Key) != entry.Value).ToArray();
        var removed = persistedReceipts.Keys.Where(key => !current.ContainsKey(key)).ToArray();
        var affectedAccountIds = changed.Select(entry => entry.Key.AccountId)
            .Concat(removed.Select(key => key.AccountId))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var rows = affectedAccountIds.Length == 0
            ? []
            : database.RequestReceipts
                .Where(row => affectedAccountIds.Contains(row.AccountId))
                .ToList();
        foreach (var (key, json) in changed)
        {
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
        var current = new Dictionary<(string StockType, string KeyType, string KeyJson), string>();
        foreach (var (keyType, stockType) in stockTypes)
            foreach (var entry in ((IPersistentStateStore)inner.StockStorage(keyType, stockType))
                         .PersistentEntries())
            {
                var keyJson = JsonSerializer.Serialize(entry.Key, entry.Key.GetType(), JsonOptions);
                var stateJson = SerializeStock(stockType, entry.Value);
                current[(stockType.FullName!, keyType.FullName!, keyJson)] = stateJson;
            }
        var changed = current.Where(entry =>
            persistedStocks.GetValueOrDefault(entry.Key) != entry.Value).ToArray();
        var removed = persistedStocks.Keys.Where(key => !current.ContainsKey(key)).ToArray();
        var affectedHashes = changed.Select(entry =>
                StockHash(entry.Key.StockType, entry.Key.KeyType, entry.Key.KeyJson))
            .Concat(removed.Select(key =>
                StockHash(key.StockType, key.KeyType, key.KeyJson)))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var rows = affectedHashes.Length == 0
            ? []
            : database.SharedStockStates.Where(row => affectedHashes.Contains(row.KeyHash)).ToList();
        foreach (var entry in changed)
        {
            var row = rows.SingleOrDefault(candidate =>
                candidate.StockType == entry.Key.StockType
                && candidate.KeyType == entry.Key.KeyType
                && candidate.KeyJson == entry.Key.KeyJson
                && candidate.IsolationNamespace == isolationNamespace);
            if (row is null)
                database.SharedStockStates.Add(new SharedStockStateEntity
                {
                    StockType = entry.Key.StockType,
                    KeyType = entry.Key.KeyType,
                    KeyJson = entry.Key.KeyJson,
                    KeyHash = StockHash(
                        entry.Key.StockType, entry.Key.KeyType, entry.Key.KeyJson),
                    IsolationNamespace = isolationNamespace,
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
        {
            database.SharedStockStates.Remove(row);
            persistedStocks.Remove((row.StockType, row.KeyType, row.KeyJson));
        }
    }

    private string StockHash(
        string stockType,
        string keyType,
        string keyJson) =>
        Hash(isolationNamespace is null
            ? $"{stockType}\0{keyType}\0{keyJson}"
            : $"{isolationNamespace}\0{stockType}\0{keyType}\0{keyJson}");

    private void PersistWorldStates(AfkDbContext database)
    {
        var current = new Dictionary<string, DurableWorldCheckpoint>(StringComparer.Ordinal);
        foreach (var type in worldStateTypes)
        {
            var worldStore = inner.WorldStorage(type);
            var activeId = ((IWorldStateMetadata)worldStore).ActiveAutonomousRaidId;
            foreach (var entry in worldStore.PersistentEntries())
            {
                if (!RaidCoordinator.TrySerializeDurableWorldState(type, entry.Value, out var checkpoint))
                    continue;
                current[checkpoint.RaidId] = checkpoint with
                {
                    IsActive = checkpoint.RaidId == activeId
                };
            }
        }

        var changed = current.Where(entry =>
            !persistedWorldStates.TryGetValue(entry.Key, out var previous)
            || previous != entry.Value).ToArray();
        var removed = persistedWorldStates.Keys.Where(key => !current.ContainsKey(key)).ToArray();
        var affectedIds = changed.Select(entry => entry.Key)
            .Concat(removed)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var rows = affectedIds.Length == 0
            ? []
            : database.WorldCheckpoints.Where(row => affectedIds.Contains(row.RaidId)).ToList();
        foreach (var (raidId, checkpoint) in changed)
        {
            var row = rows.SingleOrDefault(candidate => candidate.RaidId == raidId);
            if (row is null)
            {
                database.WorldCheckpoints.Add(ToEntity(checkpoint));
            }
            else
            {
                EnsureExpectedVersion(row, persistedWorldVersions, raidId);
                Apply(row, checkpoint);
            }
            persistedWorldStates[raidId] = checkpoint;
        }
        foreach (var row in rows.Where(row => !current.ContainsKey(row.RaidId)))
        {
            EnsureExpectedVersion(row, persistedWorldVersions, row.RaidId);
            database.WorldCheckpoints.Remove(row);
            persistedWorldStates.Remove(row.RaidId);
        }
    }

    private string[] PersistLedger(
        AfkDbContext database,
        IReadOnlyList<DomainLedgerEntry> pendingEntries)
    {
        var newEntries = pendingEntries
            .GroupBy(entry => entry.EntryId, StringComparer.Ordinal)
            .Select(group => group.Single())
            .ToArray();
        if (newEntries.Length == 0) return [];

        var transactionIds = newEntries.Select(entry => entry.TransactionId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var existingTransactions = database.DomainTransactions
            .Where(row => transactionIds.Contains(row.TransactionId))
            .ToDictionary(row => row.TransactionId, StringComparer.Ordinal);
        foreach (var transactionGroup in newEntries.GroupBy(
                     entry => entry.TransactionId, StringComparer.Ordinal))
        {
            var aggregate = SelectTransactionAggregate(transactionGroup);
            if (existingTransactions.TryGetValue(transactionGroup.Key, out var existing))
            {
                if (existing.AggregateType != aggregate.Type
                    || existing.AggregateId != aggregate.Id)
                    throw new InvalidOperationException(
                        $"Domain transaction '{transactionGroup.Key}' is already assigned to another aggregate.");
                continue;
            }
            database.DomainTransactions.Add(new DomainTransactionEntity
            {
                TransactionId = transactionGroup.Key,
                AggregateType = aggregate.Type,
                AggregateId = aggregate.Id,
                OperationType = transactionGroup.MinBy(entry => entry.At)!.Kind,
                RulesVersion = ResolveLedgerRulesVersion(transactionGroup),
                Author = "system",
                CommittedAtUtc = transactionGroup.Min(entry => entry.At)
            });
        }

        var entryIds = newEntries.Select(entry => entry.EntryId).ToArray();
        var existingEntries = database.DomainLedgerEntries
            .Where(row => entryIds.Contains(row.EntryId))
            .ToDictionary(row => row.EntryId, StringComparer.Ordinal);
        var newlyIndexed = newEntries
            .Where(entry => !persistedLedgerEntryIds.Contains(entry.EntryId))
            .Select(entry => entry.EntryId)
            .ToArray();
        foreach (var entry in newEntries)
        {
            if (existingEntries.TryGetValue(entry.EntryId, out var existing))
            {
                if (existing.RaiderId != entry.RaiderId
                    || existing.TransactionId != entry.TransactionId
                    || existing.Kind != entry.Kind)
                    throw new InvalidOperationException(
                        $"Domain ledger entry '{entry.EntryId}' is already committed with different data.");
                persistedLedgerEntryIds.Add(entry.EntryId);
                continue;
            }
            database.DomainLedgerEntries.Add(ToEntity(entry));
            persistedLedgerEntryIds.Add(entry.EntryId);
        }

        var settlementEntries = newEntries.Where(entry =>
            entry.Kind == "RaidSettlementStarted").ToArray();
        if (settlementEntries.Length == 0) return newlyIndexed;
        var settlementIds = settlementEntries.Select(entry => entry.TransactionId).ToArray();
        var existingSettlements = database.RaidSettlementReceipts
            .Where(row => settlementIds.Contains(row.SettlementId))
            .Select(row => row.SettlementId)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var entry in settlementEntries)
        {
            if (existingSettlements.Contains(entry.TransactionId))
                continue;
            var pieces = entry.TransactionId.Split(':', 4, StringSplitOptions.None);
            if (pieces.Length != 3 || entry.RaiderId is null)
                throw new InvalidOperationException(
                    $"Settlement transaction '{entry.TransactionId}' is malformed.");
            database.RaidSettlementReceipts.Add(new RaidSettlementReceiptEntity
            {
                SettlementId = entry.TransactionId,
                RaidId = pieces[1],
                RaiderId = entry.RaiderId,
                SettledAtUtc = entry.At
            });
        }
        return newlyIndexed;
    }

    private static (string Type, string Id) SelectTransactionAggregate(
        IEnumerable<DomainLedgerEntry> entries)
    {
        var batch = entries.ToArray();
        if (batch[0].TransactionId.StartsWith("world-custody:", StringComparison.Ordinal))
        {
            var custodyRaiderIds = batch.Select(entry => entry.RaiderId)
                .Where(raiderId => raiderId is not null)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            return custodyRaiderIds.Length == 1
                ? ("Raider", custodyRaiderIds[0]!)
                : ("Batch", batch[0].TransactionId);
        }
        var itemIds = batch.Select(entry => entry.ItemInstanceId)
            .Where(itemId => itemId is not null)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (itemIds.Length == 1)
            return ("Item", itemIds[0]!);

        var raiderIds = batch.Select(entry => entry.RaiderId)
            .Where(raiderId => raiderId is not null)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (raiderIds.Length == 1)
            return ("Raider", raiderIds[0]!);

        var transactionId = batch[0].TransactionId;
        return ("Batch", transactionId);
    }

    private void AppendMaterializedLedgerEntries(StorageCheckpoint checkpoint)
    {
        var at = DateTimeOffset.UtcNow;
        var pendingBeforeMaterialization =
            inner.LedgerStorage.EntriesAfter(transactionLedgerStreamLengths);
        if (checkpoint.HasFlag(StorageCheckpoint.Balances))
            AppendBalanceLedgerEntries(at, pendingBeforeMaterialization);
        if (checkpoint.HasFlag(StorageCheckpoint.Inventory))
            AppendInventoryLedgerEntries(at, pendingBeforeMaterialization);
        if (checkpoint.HasFlag(StorageCheckpoint.WorldState))
            AppendWorldItemLedgerEntries(at);
    }

    private SqlCommitKind ClassifyCommit(
        StorageCheckpoint checkpoint,
        IReadOnlyList<DomainLedgerEntry> pendingEntries,
        IReadOnlyList<ActiveRaidRecovery> activeRecoveries)
    {
        if (pendingEntries.Any(entry => entry.Kind == "RaidSettlementStarted"))
            return SqlCommitKind.Settlement;
        if (checkpoint.HasFlag(StorageCheckpoint.WorldState)
            && activeRecoveries.Any(recovery =>
                !pendingRaidRecoveries.Any(existing =>
                    existing.RaiderId == recovery.RaiderId
                    && existing.RaidId == recovery.RaidId)))
            return SqlCommitKind.Admission;
        return checkpoint.HasFlag(StorageCheckpoint.WorldState)
            ? SqlCommitKind.Checkpoint
            : SqlCommitKind.Other;
    }

    private void AppendBalanceLedgerEntries(
        DateTimeOffset at,
        IReadOnlyList<DomainLedgerEntry> pendingEntries)
    {
        foreach (var (raiderId, state) in inner.BalanceStorage.Snapshot())
        {
            if (persistedBalances.TryGetValue(raiderId, out var previous) && Equal(previous, state))
                continue;
            var transactionId = $"balance:{raiderId}:{MaterializedRevision(
                persistedBalanceVersions.GetValueOrDefault(raiderId), SerializeBalance(state))}";
            inner.LedgerStorage.TryAppend(new DomainLedgerEntry(
                $"ledger:{transactionId}",
                raiderId,
                $"account:{raiderId}",
                transactionId,
                "BalanceMaterialized",
                at,
                state.Coins - (previous?.Coins ?? 0),
                state.FreeSignal - (previous?.FreeSignal ?? 0),
                state.BankedSignal - (previous?.BankedSignal ?? 0),
                Detail: SerializeBalance(state),
                RulesVersion: RulesVersionForRaider(
                    raiderId,
                    pendingEntries)));
        }
    }

    private void AppendInventoryLedgerEntries(
        DateTimeOffset at,
        IReadOnlyList<DomainLedgerEntry> pendingEntries)
    {
        foreach (var (raiderId, state) in inner.InventoryStorage.Snapshot())
        {
            var currentJson = SerializeInventory(state);
            if (persistedInventory.GetValueOrDefault(raiderId) == currentJson)
                continue;
            var previous = persistedInventory.GetValueOrDefault(raiderId) is { } previousJson
                ? JsonSerializer.Deserialize<InventorySnapshot>(previousJson, JsonOptions)
                    ?? throw new InvalidOperationException($"Raider inventory '{raiderId}' is unreadable.")
                : null;
            var transactionId = $"inventory:{raiderId}:{MaterializedRevision(
                persistedInventoryVersions.GetValueOrDefault(raiderId), currentJson)}";
            var changes = InventoryCustodyChanges(previous, JsonSerializer.Deserialize<InventorySnapshot>(
                currentJson, JsonOptions)!);
            foreach (var change in changes)
                inner.LedgerStorage.TryAppend(new DomainLedgerEntry(
                    $"custody:{transactionId}:{change.ItemInstanceId}:{change.Location}",
                    raiderId,
                    $"account:{raiderId}",
                    transactionId,
                    "ItemCustodyChanged",
                    at,
                    ItemInstanceId: change.ItemInstanceId,
                    Detail: change.Location,
                    RulesVersion: RulesVersionForRaider(
                        raiderId,
                        pendingEntries)));
        }
    }

    private void AppendWorldItemLedgerEntries(DateTimeOffset at)
    {
        foreach (var type in worldStateTypes)
        foreach (var entry in inner.WorldStorage(type).PersistentEntries())
        foreach (var custody in RaidCoordinator.DurableWorldItemCustody(type, entry.Value))
        {
            var stateHash = Hash($"{custody.RaiderId ?? "shared"}\0{custody.Location}");
            var transactionId = $"world-custody:{custody.RaidId}:{stateHash}";
            inner.LedgerStorage.TryAppend(new DomainLedgerEntry(
                $"world-item:{custody.RaidId}:{custody.ItemInstanceId}:{stateHash}",
                custody.RaiderId,
                custody.RaiderId is null ? null : $"account:{custody.RaiderId}",
                transactionId,
                "WorldItemCustodyChanged",
                at,
                ItemInstanceId: custody.ItemInstanceId,
                Detail: custody.Location,
                RulesVersion: custody.RulesVersion));
        }
    }

    internal static string ResolveLedgerRulesVersion(
        IEnumerable<DomainLedgerEntry> entries)
    {
        var versions = entries
            .Select(entry => entry.RulesVersion)
            .Where(version => version is not null)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (versions.Length > 1)
            throw new InvalidOperationException(
                "A domain transaction cannot mix rules versions.");
        return versions.SingleOrDefault() ??
            RaidSimulation.LegacyRulesVersion;
    }

    private string RulesVersionForRaider(
        string raiderId,
        IReadOnlyList<DomainLedgerEntry> pendingEntries)
        => ResolveLedgerRulesVersionForRaider(
            raiderId,
            pendingEntries,
            rulesVersion);

    internal static string ResolveLedgerRulesVersionForRaider(
        string raiderId,
        IReadOnlyList<DomainLedgerEntry> pendingEntries,
        string fallbackRulesVersion)
    {
        var versions = pendingEntries
            .Where(entry => entry.RaiderId == raiderId)
            .Select(entry => entry.RulesVersion)
            .Where(version => version is not null)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (versions.Length > 1)
            throw new InvalidOperationException(
                $"Pending ledger entries for Raider '{raiderId}' mix rules versions.");
        return versions.SingleOrDefault() ?? fallbackRulesVersion;
    }

    private static IReadOnlyList<InventoryCustodyChange> InventoryCustodyChanges(
        InventorySnapshot? previous,
        InventorySnapshot current)
    {
        IReadOnlyDictionary<string, string> before = previous is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : ItemLocations(previous);
        var after = ItemLocations(current);
        return before.Keys.Concat(after.Keys)
            .Distinct(StringComparer.Ordinal)
            .Select(itemId => new InventoryCustodyChange(
                itemId,
                $"{before.GetValueOrDefault(itemId) ?? "absent"}->{after.GetValueOrDefault(itemId) ?? "absent"}"))
            .Where(change =>
                before.GetValueOrDefault(change.ItemInstanceId)
                    != after.GetValueOrDefault(change.ItemInstanceId))
            .ToArray();
    }

    private static IReadOnlyDictionary<string, string> ItemLocations(InventorySnapshot snapshot)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var weapon in snapshot.OwnedWeapons)
            result[weapon.InstanceId] = weapon.InstanceId == snapshot.EquippedWeaponInstanceId
                ? $"equipped:{weapon.CurrentDurability}/{weapon.MaxDurability}"
                : $"owned:{weapon.CurrentDurability}/{weapon.MaxDurability}";
        foreach (var item in snapshot.StashItems)
            result[item.InstanceId] = "stash";
        foreach (var supply in snapshot.SupplyStock)
            result[$"supply:{supply.Key}"] = $"supply:{supply.Value}";
        foreach (var supply in snapshot.StagedSupplies)
            result[$"supply:{supply.Key}"] = result.GetValueOrDefault($"supply:{supply.Key}") +
                $";staged:{supply.Value}";
        if (snapshot.Shield.HasShield)
            result[$"shield:{snapshot.Shield.Tier}"] =
                $"shield:{snapshot.Shield.DurabilityCenti}";
        return result;
    }

    private static string MaterializedRevision(byte[]? previousVersion, string stateJson) =>
        Hash($"{Convert.ToHexString(previousVersion ?? [])}\0{stateJson}");

    private List<ActiveRaidRecovery> ActiveRecoveries()
    {
        var result = new List<ActiveRaidRecovery>();
        foreach (var type in raiderStateTypes)
        foreach (var entry in ((IPersistentStateStore)inner.RaiderStorage(type)).PersistentEntries())
        {
            if (!RaidCoordinator.TryGetDurableRaiderIdentity(
                    entry.Value, out var raiderId, out _, out var isHome, out var raidId)
                || isHome || raidId is null)
                continue;
            RaidCoordinator.TryGetDurableRaiderDuty(entry.Value, out var dutyEnabled);
            var existing = pendingRaidRecoveries.FirstOrDefault(recovery =>
                recovery.RaiderId == raiderId && recovery.RaidId == raidId);
            var stateKey = (type.FullName!, raiderId);
            var inventoryJson = existing?.PreAdmissionInventoryJson
                ?? persistedInventory.GetValueOrDefault(raiderId)
                ?? throw new InvalidOperationException(
                    $"Raider '{raiderId}' has no pre-admission inventory snapshot.");
            var balanceJson = existing?.PreAdmissionBalanceJson
                ?? SerializeBalance(persistedBalances.TryGetValue(raiderId, out var balance)
                    ? balance
                    : throw new InvalidOperationException(
                        $"Raider '{raiderId}' has no pre-admission balance snapshot."));
            result.Add(new ActiveRaidRecovery(
                raiderId,
                raidId,
                $"raid:{raiderId}:{raidId}",
                existing?.StartedAtUtc ?? DateTimeOffset.UtcNow,
                dutyEnabled,
                existing?.PreAdmissionRaiderStateType
                    ?? type.FullName,
                existing?.PreAdmissionRaiderStateJson
                    ?? persistedRaiderStates.GetValueOrDefault(stateKey)
                    ?? throw new InvalidOperationException(
                        $"Raider '{raiderId}' has no pre-admission state snapshot."),
                inventoryJson,
                balanceJson));
        }
        return result.OrderBy(row => row.StartedAtUtc).ToList();
    }

    public void RestorePreAdmissionState(ActiveRaidRecovery recovery)
    {
        if (recovery.PreAdmissionRaiderStateType is null
            || recovery.PreAdmissionRaiderStateJson is null
            || recovery.PreAdmissionInventoryJson is null
            || recovery.PreAdmissionBalanceJson is null)
            throw new InvalidOperationException(
                $"Recovery '{recovery.RecoveryToken}' does not contain a complete pre-admission snapshot.");
        var stateType = ResolveType(recovery.PreAdmissionRaiderStateType);
        var current = ((IPersistentStateStore)inner.RaiderStorage(stateType))
            .PersistentEntries()
            .Single(entry => entry.Key.Equals(recovery.RaiderId))
            .Value;
        RaidCoordinator.RestoreDurableRaiderState(
            current,
            stateType,
            recovery.PreAdmissionRaiderStateJson);
        RestoreInventory(recovery.RaiderId, recovery.PreAdmissionInventoryJson);
        var balanceSnapshot = JsonSerializer.Deserialize<BalanceSnapshot>(
            recovery.PreAdmissionBalanceJson, JsonOptions)
            ?? throw new InvalidOperationException(
                $"Raider '{recovery.RaiderId}' has an empty pre-admission balance snapshot.");
        var balance = inner.BalanceStorage.Get(recovery.RaiderId);
        balance.Coins = balanceSnapshot.Coins;
        balance.FreeSignal = balanceSnapshot.FreeSignal;
        balance.BankedSignal = balanceSnapshot.BankedSignal;
        balance.SignalMax = balanceSnapshot.SignalMax;
        balance.LastSignalRegenAt = balanceSnapshot.LastSignalRegenAt;
        RaidCoordinator.AttachDurableRaiderState(current, inner.Inventory, inner.Balances);
    }

    private List<DurableWorldCheckpoint> CurrentCheckpoints() =>
        persistedWorldStates.Values.OrderBy(checkpoint => checkpoint.StartedAtUtc).ToList();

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
        private readonly Dictionary<string, byte[]?> worlds = [];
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
                    case WorldCheckpointEntity entity:
                        result.worlds[entity.RaidId] = change.Deleted ? null : entity.RowVersion;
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
            Dictionary<string, byte[]> worldVersions,
            Dictionary<string, byte[]> stockVersions)
        {
            Apply(accounts, accountVersions);
            Apply(inventory, inventoryVersions);
            Apply(balances, balanceVersions);
            Apply(raiders, raiderVersions);
            Apply(receipts, receiptVersions);
            Apply(recoveries, recoveryVersions);
            Apply(worlds, worldVersions);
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

    private static WorldCheckpointEntity ToEntity(DurableWorldCheckpoint checkpoint) => new()
    {
        RaidId = checkpoint.RaidId,
        InviteHash = checkpoint.InviteHash,
        StateType = checkpoint.StateType,
        Seed = checkpoint.Seed,
        StartedAtUtc = checkpoint.StartedAtUtc,
        RulesVersion = checkpoint.RulesVersion,
        BalanceExperimentArm = (int)checkpoint.BalanceExperimentArm,
        UseTableBackedLoot = checkpoint.UseTableBackedLoot,
        FastPacing = checkpoint.FastPacing,
        RiskReward = checkpoint.RiskReward,
        Danger = checkpoint.Danger,
        StateJson = checkpoint.StateJson,
        Revision = checkpoint.Revision,
        IsActive = checkpoint.IsActive
    };

    private static DomainLedgerEntryEntity ToEntity(DomainLedgerEntry entry) => new()
    {
        EntryId = entry.EntryId,
        RaiderId = entry.RaiderId,
        AccountId = entry.AccountId,
        TransactionId = entry.TransactionId,
        Kind = entry.Kind,
        AtUtc = entry.At,
        CoinDelta = entry.CoinDelta,
        FreeSignalDelta = entry.FreeSignalDelta,
        BankedSignalDelta = entry.BankedSignalDelta,
        ItemInstanceId = entry.ItemInstanceId,
        Detail = entry.Detail
    };

    private static DomainLedgerEntry ToLedgerEntry(DomainLedgerEntryEntity row) => new(
        row.EntryId,
        row.RaiderId,
        row.AccountId,
        row.TransactionId,
        row.Kind,
        row.AtUtc,
        row.CoinDelta,
        row.FreeSignalDelta,
        row.BankedSignalDelta,
        row.ItemInstanceId,
        row.Detail);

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

    private static void Apply(WorldCheckpointEntity row, DurableWorldCheckpoint checkpoint)
    {
        row.InviteHash = checkpoint.InviteHash;
        row.StateType = checkpoint.StateType;
        row.Seed = checkpoint.Seed;
        row.StartedAtUtc = checkpoint.StartedAtUtc;
        row.RulesVersion = checkpoint.RulesVersion;
        row.BalanceExperimentArm = (int)checkpoint.BalanceExperimentArm;
        row.UseTableBackedLoot = checkpoint.UseTableBackedLoot;
        row.FastPacing = checkpoint.FastPacing;
        row.RiskReward = checkpoint.RiskReward;
        row.Danger = checkpoint.Danger;
        row.StateJson = checkpoint.StateJson;
        row.Revision = checkpoint.Revision;
        row.IsActive = checkpoint.IsActive;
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

    private static string SerializeBalance(RaiderBalanceState state) =>
        JsonSerializer.Serialize(new BalanceSnapshot(
            state.Coins,
            state.FreeSignal,
            state.BankedSignal,
            state.SignalMax,
            state.LastSignalRegenAt), JsonOptions);

    private static string SerializeBalance(BalanceStateEntity state) =>
        JsonSerializer.Serialize(new BalanceSnapshot(
            state.Coins,
            state.FreeSignal,
            state.BankedSignal,
            state.SignalMax,
            state.LastSignalRegenAt), JsonOptions);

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

    private sealed class SqlPrivateEventStore(
        IDbContextFactory<AfkDbContext> databaseFactory,
        InMemoryPrivateEventStore staging,
        Func<string, string?> resolveAccountId,
        string? isolationNamespace) : IPrivateEventStore
    {
        private const int MaximumCommittedLookupEntries = 20_000;
        private readonly Dictionary<
            (string RaiderId, string SourceEventId),
            HandlerJournalEntryView> committedLookup = [];

        public bool IncludeFullJournalInProjection => false;

        public void Load()
        {
            using var database = databaseFactory.CreateDbContext();
            var rows = database.PrivateEventCursors.AsNoTracking();
            if (isolationNamespace is not null)
                rows = rows.Where(row =>
                    row.RaiderId.StartsWith($"{isolationNamespace}-"));
            else
                rows = rows.Where(row =>
                    !row.RaiderId.StartsWith("s1load-"));
            foreach (var row in rows)
                staging.InitializeCursor(
                    row.RaiderId, row.LastSequence, row.RetentionFloorSequence);
        }

        public int Count(string raiderId)
        {
            var accountId = resolveAccountId(raiderId);
            if (accountId is null) return staging.Read(raiderId).Count;
            var staged = staging.Read(raiderId);
            using var database = databaseFactory.CreateDbContext();
            var committedCount = database.PrivateEventOutbox.Count(
                row => row.AccountId == accountId);
            if (staged.Count == 0) return committedCount;
            var stagedSources = staged.Select(entry => entry.SourceEventId).ToArray();
            var stagedCommittedCount = database.PrivateEventOutbox.Count(
                row => row.AccountId == accountId
                    && stagedSources.Contains(row.SourceEventId));
            return committedCount + staged.Count - stagedCommittedCount;
        }

        public PrivateJournalCursor Cursor(string raiderId) => staging.Cursor(raiderId);

        public IReadOnlyList<HandlerJournalEntryView> Read(string raiderId)
        {
            var accountId = resolveAccountId(raiderId);
            if (accountId is null) return staging.Read(raiderId);
            using var database = databaseFactory.CreateDbContext();
            var committed = database.PrivateEventOutbox.AsNoTracking()
                .Where(row => row.AccountId == accountId)
                .OrderBy(row => row.Sequence)
                .Select(row => row.Payload)
                .AsEnumerable()
                .Select(Deserialize)
                .ToArray();
            return MergeBySource(committed, staging.Read(raiderId));
        }

        public PagedCommsResponse Page(
            string raiderId,
            long? sinceSequence,
            int limit)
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

            var accountId = resolveAccountId(raiderId);
            using var database = databaseFactory.CreateDbContext();
            var pending = staging.Read(raiderId)
                .Where(entry => entry.Sequence > pageStart.Value)
                .ToArray();
            var pendingSourceIds = pending
                .Select(entry => entry.SourceEventId)
                .ToArray();
            var committedQuery = database.PrivateEventOutbox.AsNoTracking()
                .Where(row => row.AccountId == accountId
                    && row.Sequence > pageStart.Value);
            if (pendingSourceIds.Length > 0)
                committedQuery = committedQuery.Where(
                    row => !pendingSourceIds.Contains(row.SourceEventId));
            var rows = committedQuery
                .OrderBy(row => row.Sequence)
                .Select(row => row.Payload)
                .Take(Math.Clamp(limit, 1, 200))
                .AsEnumerable()
                .Select(Deserialize)
                .ToArray();
            var entries = MergeBySource(rows, pending)
                .Where(entry => entry.Sequence > pageStart.Value)
                .OrderBy(entry => entry.Sequence)
                .Take(Math.Clamp(limit, 1, 200))
                .ToArray();
            var next = entries.Length == 0
                ? pageStart.Value
                : entries.Max(entry => entry.Sequence);
            var hasMore = cursor.LastSequence > next;
            return new PagedCommsResponse(
                entries,
                Count(raiderId),
                next,
                hasMore,
                cursor,
                snapshotReset);
        }

        public bool Upsert(string raiderId, HandlerJournalEntryView entry)
        {
            var accountId = resolveAccountId(raiderId);
            if (accountId is null)
                throw new InvalidOperationException(
                    $"Raider '{raiderId}' has no durable account for its private journal.");
            if (staging.TryRead(raiderId, entry.SourceEventId, out var staged)
                && staged with { Sequence = entry.Sequence } == entry)
                return false;
            var lookupKey = (raiderId, entry.SourceEventId);
            if (!committedLookup.TryGetValue(lookupKey, out var committed))
            {
                using var database = databaseFactory.CreateDbContext();
                var payload = database.PrivateEventOutbox.AsNoTracking()
                    .Where(row => row.AccountId == accountId
                        && row.SourceEventId == entry.SourceEventId)
                    .Select(row => row.Payload)
                    .SingleOrDefault();
                if (payload is not null)
                {
                    committed = Deserialize(payload);
                    RememberCommitted(lookupKey, committed);
                }
            }
            if (committed is not null)
            {
                var committedWithoutOwnership = committed with
                {
                    Sequence = entry.Sequence,
                    OwnerAllocations = null
                };
                var entryWithoutOwnership = entry with { OwnerAllocations = null };
                if (committedWithoutOwnership == entryWithoutOwnership)
                {
                    if ((committed.OwnerAllocations ?? [])
                        .SequenceEqual(entry.OwnerAllocations ?? []))
                        return false;
                    return staging.UpsertCommitted(
                        raiderId,
                        entry with { Sequence = committed.Sequence });
                }
            }
            return staging.Upsert(raiderId, entry);
        }

        public void Remove(string raiderId)
        {
            staging.Remove(raiderId);
            foreach (var key in committedLookup.Keys
                         .Where(key => key.RaiderId == raiderId)
                         .ToArray())
                committedLookup.Remove(key);
        }

        public void Persist(AfkDbContext database)
        {
            foreach (var (raiderId, entries) in staging.Snapshot().Streams)
            {
                var accountId = resolveAccountId(raiderId)
                    ?? throw new InvalidOperationException(
                        $"Raider '{raiderId}' has no durable account for its private journal.");
                if (entries.Count == 0) continue;
                var cursor = database.PrivateEventCursors
                    .SingleOrDefault(row => row.AccountId == accountId);
                if (cursor is null)
                {
                    cursor = new PrivateEventCursorEntity
                    {
                        AccountId = accountId,
                        RaiderId = raiderId
                    };
                    database.PrivateEventCursors.Add(cursor);
                }
                var sourceIds = entries.Select(entry => entry.SourceEventId).ToArray();
                var existing = database.PrivateEventOutbox
                    .Where(row => row.AccountId == accountId
                        && sourceIds.Contains(row.SourceEventId))
                    .ToDictionary(row => row.SourceEventId, StringComparer.Ordinal);
                foreach (var entry in entries.OrderBy(entry => entry.Sequence))
                {
                    if (!existing.TryGetValue(entry.SourceEventId, out var row))
                    {
                        row = new PrivateEventOutboxEntity
                        {
                            AccountId = accountId,
                            SourceEventId = entry.SourceEventId
                        };
                        database.PrivateEventOutbox.Add(row);
                    }
                    row.Sequence = entry.Sequence;
                    row.OccurredAtUtc = entry.At;
                    row.ExpiresAtUtc = entry.At.AddDays(30);
                    row.Payload = Serialize(entry);
                }
                cursor.LastSequence = Math.Max(
                    cursor.LastSequence,
                    entries.Max(entry => entry.Sequence));
            }
        }

        public void Commit()
        {
            foreach (var (raiderId, entries) in staging.Snapshot().Streams)
            {
                if (entries.Count > 0)
                {
                    foreach (var entry in entries)
                        RememberCommitted((raiderId, entry.SourceEventId), entry);
                    staging.InitializeCursor(
                        raiderId,
                        entries.Max(entry => entry.Sequence),
                        staging.Cursor(raiderId).RetentionFloorSequence);
                }
            }
            staging.ClearAll();
        }

        public int Prune(DateTimeOffset cutoffUtc)
        {
            using var database = databaseFactory.CreateDbContext();
            using var transaction = database.Database.BeginTransaction();
            var expiresBy = cutoffUtc.AddDays(30);
            var expired = database.PrivateEventOutbox
                .Where(row => row.ExpiresAtUtc <= expiresBy
                    && (isolationNamespace != null
                        ? row.AccountId.StartsWith($"account:{isolationNamespace}-")
                        : !row.AccountId.StartsWith("account:s1load-")))
                .GroupBy(row => row.AccountId)
                .Select(group => new
                {
                    AccountId = group.Key,
                    Floor = group.Max(row => row.Sequence),
                    Count = group.Count()
                })
                .ToArray();
            foreach (var group in expired)
            {
                var cursor = database.PrivateEventCursors
                    .SingleOrDefault(row => row.AccountId == group.AccountId);
                if (cursor is null) continue;
                cursor.RetentionFloorSequence = Math.Max(
                    cursor.RetentionFloorSequence, group.Floor);
                cursor.LastPrunedAtUtc = cutoffUtc.AddDays(30);
            }
            var removed = database.PrivateEventOutbox
                .Where(row => row.ExpiresAtUtc <= expiresBy
                    && (isolationNamespace != null
                        ? row.AccountId.StartsWith($"account:{isolationNamespace}-")
                        : !row.AccountId.StartsWith("account:s1load-")))
                .ExecuteDelete();
            database.SaveChanges();
            transaction.Commit();
            foreach (var group in expired)
            {
                var cursor = database.PrivateEventCursors
                    .Single(row => row.AccountId == group.AccountId);
                staging.InitializeCursor(
                    cursor.RaiderId,
                    cursor.LastSequence,
                    cursor.RetentionFloorSequence);
            }
            committedLookup.Clear();
            staging.Prune(cutoffUtc);
            return removed;
        }

        private void RememberCommitted(
            (string RaiderId, string SourceEventId) key,
            HandlerJournalEntryView entry)
        {
            if (committedLookup.Count >= MaximumCommittedLookupEntries)
                committedLookup.Clear();
            committedLookup[key] = entry;
        }

        private static IReadOnlyList<HandlerJournalEntryView> MergeBySource(
            IEnumerable<HandlerJournalEntryView> existing,
            IEnumerable<HandlerJournalEntryView> incoming)
        {
            var merged = existing.Concat(incoming)
                .GroupBy(entry => entry.SourceEventId, StringComparer.Ordinal)
                .Select(group => group.MaxBy(entry => entry.Sequence)!)
                .OrderBy(entry => entry.Sequence)
                .ToArray();
            return merged;
        }

        private static byte[] Serialize(HandlerJournalEntryView entry) =>
            PrivateEventJournalPayload.Serialize(entry);

        private static HandlerJournalEntryView Deserialize(byte[] payload) =>
            PrivateEventJournalPayload.Deserialize(payload);
    }

    private sealed record BalanceSnapshot(
        int Coins,
        int FreeSignal,
        int BankedSignal,
        int SignalMax,
        DateTimeOffset LastSignalRegenAt);

    private sealed record InventoryCustodyChange(string ItemInstanceId, string Location);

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

    private sealed class SqlCommittedFaultException(Exception innerException)
        : Exception("SQL committed before the persistence phase failed.", innerException);
}

internal static class PrivateEventJournalPayload
{
    public static byte[] Serialize(HandlerJournalEntryView entry)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Version = 1,
            Entry = entry,
            entry.OwnerAllocations
        });
        using var output = new MemoryStream();
        using (var compressor = new BrotliStream(
                   output, CompressionLevel.Fastest, leaveOpen: true))
            compressor.Write(json);
        return output.ToArray();
    }

    public static HandlerJournalEntryView Deserialize(byte[] payload)
    {
        using var input = new MemoryStream(payload);
        using var decompressor = new BrotliStream(input, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(decompressor);
        if (!document.RootElement.TryGetProperty("Entry", out var entryJson))
        {
            return document.RootElement.Deserialize<HandlerJournalEntryView>()
                ?? throw new InvalidOperationException(
                    "A durable private event payload is unreadable.");
        }
        var entry = entryJson.Deserialize<HandlerJournalEntryView>()
            ?? throw new InvalidOperationException(
                "A durable private event payload is unreadable.");
        if (!document.RootElement.TryGetProperty(
                "OwnerAllocations", out var allocationsJson) ||
            allocationsJson.ValueKind is JsonValueKind.Null)
        {
            return entry;
        }
        var allocations = allocationsJson.Deserialize<OwnedJournalAllocation[]>();
        return allocations is null
            ? entry
            : entry with { OwnerAllocations = allocations };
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
