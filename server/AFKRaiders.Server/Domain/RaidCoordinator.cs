using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AFKRaiders.Server.AI;
using AFKRaiders.Server.Content;

namespace AFKRaiders.Server.Domain;

internal enum PreparationVisitWriteStep
{
    Started,
    PlanStored,
    ErrandsStored,
    ErrandsCommitted,
    OrphanCompleted,
    OrphanFactStored
}

public sealed class RaidCoordinator
{
    private static readonly JsonSerializerOptions PlayerTransportJsonOptions =
        new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> ProductionHiddenJsonFields =
        new(StringComparer.Ordinal)
        {
            "departsAt",
            "nextActivityAt",
            "deadlineAt",
            "myGreed",
            "myMood",
            "myResilience",
            "myExtractChance",
            "myAppetite",
            "exposure",
            "myShieldMitigationPermille",
            "events",
            "rawDamage",
            "nextRoundAt",
            "closesAt",
            "destination",
            "activityEndsAt",
            "durationSeconds",
            "factsText",
            "comms",
            "threadId",
            "flavor",
            "narrativeSource",
            "enrichmentStatus",
            "enrichmentReason",
            "reason"
        };
    private static readonly TimeSpan AdmissionPulse = TimeSpan.FromSeconds(30);
    internal static readonly TimeSpan AdmissionWatchdogLimit = TimeSpan.FromMinutes(30);
    private const int RetainedCommittedRaidEvents = 200;
    private const int RetainedHubActivityCommits = 200;
    private static readonly TimeSpan HomeInterval = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan HubActivityInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ErrandRecovery = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ErrandStopDuration = TimeSpan.FromSeconds(45);
    private static readonly TimeSpan ErrandRestMargin = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan SignalRegenerationInterval = TimeSpan.FromMinutes(60);
    public static readonly TimeSpan MedicalWingRecoveryDuration = TimeSpan.FromHours(1);
    private static readonly string[] SaleDesks = ["Pawn Desk", "Coupon Barons", "OopsAll Claims Window"];
    private const int ReadyUpSignalCost = 2;
    private const int DischargeSignalCost = 3;
    private const int EconomyNudgeSignalCost = 3;
    private const int EconomyNudgeReserveShiftPercent = 20;
    private readonly TimeProvider time;
    private readonly IRaidNarrator narrator;
    private readonly INarrativeGenerator narrativeGenerator;
    private readonly object gate = new();
    private readonly IGameStateStore stateStore;
    private readonly IAccountStore accounts;
    private readonly IRaiderStateStore<HandlerState> handlers;
    private readonly IRaidWorldStateStore<RaidState> raids;
    private readonly ISharedStockStore<long, TraderCycleStock> traderStocks;
    private readonly IInventoryStore inventory;
    private readonly IBalanceStore balances;
    private readonly IDomainLedgerStore ledger;
    private readonly IRequestReceiptStore requestReceipts;
    private readonly IPrivateEventStore privateEvents;
    private readonly ILootCatalog catalog;
    private readonly Microsoft.Extensions.Logging.ILogger<RaidCoordinator> logger;
    private readonly TraderStockGenerator traderStockGenerator;
    private readonly bool fastPacing;
    private bool committingPriorityPredecessors;
    private readonly Func<int> nextSeed;
    private readonly Func<string> nextId;
    private readonly BalanceExperimentArm balanceExperimentArm;
    private readonly DiaryAsideSelector diaryAsideSelector;
    private readonly ActivitySelector? activitySelector;
    private readonly bool pacingEnabled;
    private readonly DiaryPacingOptions diaryPacingOptions;
    private readonly int liveRaiderCapacity;
    private readonly int worldRaidCapacity;
    private readonly int lastCallCanteenVisitCost;
    private readonly LifeDecisionOptions lifeOptions;
    private readonly Action<string, string, string, int, DateTimeOffset>? beforeAutonomousEconomyDecision;
    private readonly Action<PreparationVisitWriteStep>? afterPreparationVisitWrite;
    private readonly Action? afterHubServiceChargeWrite;
    private readonly Func<string, bool> canParticipateAutonomously;
    private DateTimeOffset nextAdmissionAt;

    public RaidCoordinator(TimeProvider time, IRaidNarrator? narrator = null, ILootCatalog? catalog = null, INarrativeGenerator? narrativeGenerator = null, bool fastPacing = false, Func<int>? nextSeed = null, int? traderSeed = null, Func<string>? nextId = null, int worldRaidCapacity = RaidSimulation.MaxRaiders)
        : this(time, narrator, catalog, narrativeGenerator, fastPacing, nextSeed, traderSeed, nextId,
            BalanceExperimentArm.Arm3Baseline, null, false, null, null, 200, null, null, null, null,
            worldRaidCapacity)
    {
    }

    internal RaidCoordinator(
        TimeProvider time,
        IRaidNarrator? narrator,
        ILootCatalog? catalog,
        INarrativeGenerator? narrativeGenerator,
        bool fastPacing,
        Func<int>? nextSeed,
        int? traderSeed,
        Func<string>? nextId,
        BalanceExperimentArm balanceExperimentArm,
        DiaryAsideSelector? diaryAsideSelector = null,
        bool pacingEnabled = false,
        Action<string, string, string, int, DateTimeOffset>? beforeAutonomousEconomyDecision = null,
        IGameStateStore? stateStore = null,
        int liveRaiderCapacity = 200,
        Func<string, bool>? canParticipateAutonomously = null,
        DiaryPacingOptions? diaryPacingOptions = null,
        Microsoft.Extensions.Logging.ILogger<RaidCoordinator>? logger = null,
        Action<PreparationVisitWriteStep>? afterPreparationVisitWrite = null,
        int worldRaidCapacity = RaidSimulation.MaxRaiders,
        int lastCallCanteenVisitCost = 5,
        Action? afterHubServiceChargeWrite = null,
        ActivitySelector? activitySelector = null,
        LifeDecisionOptions? lifeOptions = null)
    {
        this.time = time;
        this.narrator = narrator ?? new TemplateRaidNarrator();
        this.catalog = catalog ?? LootCatalog.Default;
        traderStockGenerator = new TraderStockGenerator(traderSeed ?? RandomNumberGenerator.GetInt32(int.MaxValue), time);
        this.fastPacing = fastPacing;
        this.balanceExperimentArm = balanceExperimentArm;
        this.diaryAsideSelector = diaryAsideSelector ?? new DiaryAsideSelector(false);
        this.activitySelector = activitySelector;
        this.pacingEnabled = pacingEnabled;
        this.diaryPacingOptions = diaryPacingOptions ?? DiaryPacingOptions.Default;
        ValidateDiaryPacingOptions(this.diaryPacingOptions);
        this.beforeAutonomousEconomyDecision = beforeAutonomousEconomyDecision;
        this.afterPreparationVisitWrite = afterPreparationVisitWrite;
        this.afterHubServiceChargeWrite = afterHubServiceChargeWrite;
        this.canParticipateAutonomously = canParticipateAutonomously ?? (_ => true);
        this.logger = logger
            ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<RaidCoordinator>.Instance;
        this.stateStore = stateStore ?? new InMemoryGameStateStore();
        if (liveRaiderCapacity < 1)
            throw new ArgumentOutOfRangeException(nameof(liveRaiderCapacity));
        this.liveRaiderCapacity = liveRaiderCapacity;
        if (worldRaidCapacity < 1)
            throw new ArgumentOutOfRangeException(nameof(worldRaidCapacity));
        this.worldRaidCapacity = worldRaidCapacity;
        if (lastCallCanteenVisitCost < 0)
            throw new ArgumentOutOfRangeException(nameof(lastCallCanteenVisitCost));
        this.lastCallCanteenVisitCost = lastCallCanteenVisitCost;
        this.lifeOptions = lifeOptions ?? LifeDecisionOptions.Default;
        if (this.stateStore is IRulesVersionedStateStore rulesVersionedStore)
            rulesVersionedStore.UseRulesVersion(
                RaidSimulation.RulesVersionFor(
                    this.balanceExperimentArm,
                    this.lifeOptions));
        accounts = this.stateStore.Accounts;
        handlers = this.stateStore.Raiders<HandlerState>();
        raids = this.stateStore.Worlds<RaidState>();
        traderStocks = this.stateStore.SharedStock<long, TraderCycleStock>();
        inventory = this.stateStore.Inventory;
        balances = this.stateStore.Balances;
        ledger = this.stateStore.Ledger;
        requestReceipts = this.stateStore.RequestReceipts;
        privateEvents = this.stateStore.PrivateEvents;
        this.nextSeed = nextSeed ?? (() => RandomNumberGenerator.GetInt32(int.MaxValue));
        this.nextId = nextId ?? (() => Guid.NewGuid().ToString("N"));
        this.narrativeGenerator = narrativeGenerator ?? new TemplateNarrativeGenerator();
        nextAdmissionAt = time.GetUtcNow() + AdmissionPulse;
        RecoverDurableState();
    }

    private RaiderInventoryState Inventory(HandlerState handler) =>
        inventory.Get(handler.PlayerId);

    private static void ValidateDiaryPacingOptions(DiaryPacingOptions options)
    {
        if (options.OrdinaryReleaseThreshold <= 0 ||
            options.OrdinaryMinimumGapSeconds < 0 ||
            options.QuietGapMinimumSeconds < 0 ||
            options.QuietGapMaximumSeconds < options.QuietGapMinimumSeconds ||
            options.HardSilenceCapSeconds <= 0 ||
            options.BigFollowUpMinimumSeconds < 0 ||
            options.BigFollowUpMaximumSeconds < options.BigFollowUpMinimumSeconds ||
            options.BurstWindowSeconds <= 0 ||
            options.MaximumBurstEntries < 1 ||
            options.FastMinimumGapSeconds < 0 ||
            options.HomeSilenceCapSeconds <= 0 ||
            options.MergeWindowSeconds < 0 ||
            options.FillerMinimumGapSeconds < 360 ||
            options.FillerMaximumGapSeconds < options.FillerMinimumGapSeconds ||
            options.FillerMaximumGapSeconds > 600)
        {
            throw new InvalidOperationException("DiaryVariety:Pacing contains invalid cadence values.");
        }
    }

    private RaiderBalanceState Balance(HandlerState handler) =>
        balances.Get(handler.PlayerId);

    internal static bool TrySerializeDurableRaiderState(
        Type stateType, object state, out string json)
    {
        if (stateType != typeof(HandlerState))
        {
            json = string.Empty;
            return false;
        }
        json = JsonSerializer.Serialize(HandlerDurableSnapshot.Capture((HandlerState)state));
        return true;
    }

    internal static bool TryDeserializeDurableRaiderState(
        Type stateType, string json, out object? state)
    {
        if (stateType != typeof(HandlerState))
        {
            state = null;
            return false;
        }
        var snapshot = JsonSerializer.Deserialize<HandlerDurableSnapshot>(json)
            ?? throw new InvalidOperationException("The durable Raider snapshot is empty.");
        state = snapshot.Restore();
        return true;
    }

    internal static bool TryGetDurableRaiderIdentity(
        object state, out string raiderId, out string slot, out bool isHome, out string? currentRaidId)
    {
        if (state is not HandlerState handler)
        {
            raiderId = string.Empty;
            slot = string.Empty;
            isHome = true;
            currentRaidId = null;
            return false;
        }
        raiderId = handler.PlayerId;
        slot = handler.Slot;
        isHome = handler.IsHome;
        currentRaidId = handler.CurrentRaidId;
        return true;
    }

    internal static bool TryGetDurableRaiderDuty(object state, out bool dutyEnabled)
    {
        if (state is not HandlerState handler)
        {
            dutyEnabled = false;
            return false;
        }
        dutyEnabled = handler.DutyEnabled;
        return true;
    }

    internal static void AttachDurableRaiderState(
        object state,
        IInventoryStore inventoryStore,
        IBalanceStore balanceStore)
    {
        if (state is not HandlerState handler) return;
        handler.InventoryState = inventoryStore.Get(handler.PlayerId);
        handler.BalanceState = balanceStore.Get(handler.PlayerId);
    }

    internal static void RestoreDurableRaiderState(
        object target,
        Type stateType,
        string json)
    {
        if (!TryDeserializeDurableRaiderState(stateType, json, out var restored)
            || restored is null
            || target is not ITransactionalAggregate aggregate
            || restored is not ITransactionalAggregate restoredAggregate)
            throw new InvalidOperationException(
                $"The pre-admission Raider state type '{stateType.FullName}' cannot be restored.");
        aggregate.RestoreState(restoredAggregate.SnapshotState());
    }

    internal static bool TrySerializeDurableStock(
        Type stockType, object stock, out string json)
    {
        if (stockType != typeof(TraderCycleStock))
        {
            json = string.Empty;
            return false;
        }
        json = JsonSerializer.Serialize(((TraderCycleStock)stock).CaptureDurable());
        return true;
    }

    internal static bool TryDeserializeDurableStock(
        Type stockType, string json, out object? stock)
    {
        if (stockType != typeof(TraderCycleStock))
        {
            stock = null;
            return false;
        }
        var snapshot = JsonSerializer.Deserialize<TraderStockSnapshot>(json)
            ?? throw new InvalidOperationException("The durable trader stock snapshot is empty.");
        stock = new TraderCycleStock(snapshot);
        return true;
    }

    private TResult InTransaction<TResult>(
        Func<TResult> action,
        bool captureRollback = true,
        StorageCheckpoint checkpoint = StorageCheckpoint.All)
    {
        using var transaction = stateStore.BeginUnitOfWork(captureRollback, checkpoint);
        try
        {
            var result = action();
            transaction.Commit();
            return result;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private void InTransaction(
        Action action,
        bool captureRollback = true,
        StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
        InTransaction(() =>
        {
            action();
            return true;
        }, captureRollback, checkpoint);

    private void RecoverDurableState()
    {
        foreach (var handler in handlers.All())
        {
            handler.InventoryState = inventory.Get(handler.PlayerId);
            handler.BalanceState = balances.Get(handler.PlayerId);
        }
        if (pacingEnabled)
        {
            foreach (var handler in handlers.All().Where(handler => handler.DiaryPacing is null))
            {
                handler.DiaryPacing = new DiaryPacingState(
                    $"diary-pacing-v2:{handler.PlayerId}:{handler.TraitSeed}:narration-epoch-1",
                    diaryPacingOptions);
                if (handler.RestoredDiaryPacing is { } restoredPacing)
                {
                    handler.DiaryPacing.RestoreResumeState(restoredPacing);
                    handler.RestoredDiaryPacing = null;
                }
            }
        }
        var recoveredRaids = new HashSet<string>(StringComparer.Ordinal);
        var unreadableCheckpoints = new HashSet<string>(StringComparer.Ordinal);
        if (stateStore is IDurableWorldCheckpointStore checkpoints)
        {
            foreach (var checkpoint in checkpoints.WorldCheckpoints.OrderBy(checkpoint => checkpoint.StartedAtUtc))
            {
                try
                {
                    var world = RestoreDurableWorldState(checkpoint);
                    raids.Add(world.Simulation.RaidId, world);
                    if (checkpoint.IsActive)
                        raids.ActiveAutonomousRaidId = world.Simulation.RaidId;
                    recoveredRaids.Add(world.Simulation.RaidId);
                }
                catch (WorldCheckpointCorruptionException)
                {
                    unreadableCheckpoints.Add(checkpoint.RaidId);
                }
            }
        }

        if (recoveredRaids.Count > 0)
        {
            var recoveryTime = time.GetUtcNow();
            var revisions = new Dictionary<string, RaidRevision>(StringComparer.Ordinal);
            AdvanceWorlds(recoveryTime, revisions);
            RefreshAutonomousMembership(recoveryTime);
            TryCloseAutonomousWorld(recoveryTime);
        }

        var recoveryStore = stateStore as IActiveRaidRecoveryStore;
        var now = time.GetUtcNow();
        var pendingByRaider = recoveryStore?.PendingRaidRecoveries.ToDictionary(
            pending => pending.RaiderId, StringComparer.Ordinal)
            ?? new Dictionary<string, ActiveRaidRecovery>(StringComparer.Ordinal);
        var needsRecovery = pendingByRaider.Count > 0
            || unreadableCheckpoints.Count > 0
            || handlers.All().Any(handler => handler.RestoredPendingErrands.Count > 0)
            || handlers.All().Any(handler => handler.IsHome && handler.CurrentRaidId is not null)
            || handlers.All().Any(IsOrphanedPreparationVisit);
        if (!needsRecovery) return;
        var recoveredOrphans = new List<(string Slot, int Visit)>();
        InTransaction(() =>
        {
            foreach (var handler in handlers.All()
                .OrderBy(handler => handler.Slot, StringComparer.Ordinal)
                .ThenBy(handler => handler.PlayerId, StringComparer.Ordinal)
                .ToArray())
            {
                pendingByRaider.TryGetValue(handler.PlayerId, out var pending);
                if (pending is not null
                    && !recoveredRaids.Contains(pending.RaidId)
                    && recoveryStore is not null)
                {
                    recoveryStore.RestorePreAdmissionState(pending);
                }
                handler.InventoryState = inventory.Get(handler.PlayerId);
                handler.BalanceState = balances.Get(handler.PlayerId);
                if (handler.IsHome && handler.CurrentRaidId is not null)
                    handler.CurrentRaidId = null;
                if (handler.PreparationStartedVisit == handler.HomeVisit
                    && handler.PreparationCompletedVisit != handler.HomeVisit
                    && handler.PreparationPlan is not null
                    && handler.RestoredPendingErrands.Count > 0)
                {
                    ScheduleArrivalErrands(
                        handler,
                        handler.PreparationPaced,
                        handler.PreparationReserveShiftPercent,
                        handler.PreparationPlan,
                        handler.RestoredPendingErrands,
                        recordPlanningDiagnostics: false);
                    handler.RestoredPendingErrands = [];
                }
                if (TryRecoverOrphanedPreparationVisit(handler, now))
                {
                    recoveredOrphans.Add((handler.Slot, handler.HomeVisit));
                }
                if (recoveredRaids.Contains(handler.CurrentRaidId ?? string.Empty)
                    && raids.Find(handler.CurrentRaidId!) is { } recoveredWorld
                    && recoveredWorld.Simulation.HasRaider(handler.PlayerId))
                    continue;
                if (pending is null && handler.IsHome)
                    continue;
                handler.IsHome = true;
                handler.CurrentRaidId = null;
                handler.DutyEnabled = pending?.DutyEnabled ?? handler.DutyEnabled;
                handler.HomeAvailableAt = now + HomeInterval;
                handler.HubErrandLabel = null;
                var raidId = pending?.RaidId ?? "unknown";
                var recoveryToken = pending?.RecoveryToken ?? $"checkpoint:{handler.PlayerId}";
                var message = pending is null
                    ? $"Raid {raidId} checkpoint was unavailable after a server restart; committed home inventory and balances were restored."
                    : $"Raid {raidId} was voided after a server restart because its checkpoint was unavailable; committed home inventory and balances were restored.";
                handler.Events.Add(new HandlerEventView(
                    handler.Events.Count + 1, now, "RestartRaidCheckpointFallback", message));
                AddJournalEntry(
                    handler, null, now, "RestartRaidCheckpointFallback", "Hub", message,
                    $"recovery:fallback:{recoveryToken}");
            }
        }, checkpoint: StorageCheckpoint.Inventory
            | StorageCheckpoint.Balances
            | StorageCheckpoint.Events
            | StorageCheckpoint.RaiderState
            | StorageCheckpoint.WorldState);
        foreach (var (slot, visit) in recoveredOrphans)
        {
            logger.LogWarning(
                "Admission watchdog recovery: Raider {Slot} visit {Visit} was orphaned after restart; "
                + "Action=complete_as_is; EconomyActionsReplayed=false.",
                slot,
                visit);
        }
    }

    private static bool IsOrphanedPreparationVisit(HandlerState handler) =>
        handler.IsHome
        && handler.CurrentRaidId is null
        && handler.PreparationStartedVisit == handler.HomeVisit
        && handler.PreparationCompletedVisit != handler.HomeVisit
        && handler.PendingErrands.Count == 0
        && handler.RestoredPendingErrands.Count == 0;

    private bool TryRecoverOrphanedPreparationVisit(
        HandlerState handler,
        DateTimeOffset at)
    {
        if (!IsOrphanedPreparationVisit(handler))
            return false;
        handler.PreparationCompletedVisit = handler.HomeVisit;
        afterPreparationVisitWrite?.Invoke(PreparationVisitWriteStep.OrphanCompleted);
        var message =
            $"Preparation visit {handler.HomeVisit} was closed complete-as-is after a server restart. "
            + "Its errand queue was already empty; no economy action was replayed.";
        AddJournalEntry(
            handler,
            null,
            at,
            "PreparationVisitRecoveredAsIs",
            "Details",
            message,
            $"hub:preparation:{handler.HomeVisit}:completed-as-is",
            factsText: message,
            reason: "preparation_orphan_completed_as_is");
        afterPreparationVisitWrite?.Invoke(PreparationVisitWriteStep.OrphanFactStored);
        return true;
    }

    public EnrolledHandler EnrollHandler(string slot)
        => EnrollHandler(slot, CreateSecret(24));

    internal AccountRecord? FindIdentityAccount(string issuer, string subjectHash)
    {
        lock (gate)
            return accounts.FindByProviderIdentity(issuer, subjectHash);
    }

    internal bool IdentityCapacityFull()
    {
        lock (gate)
            return accounts.All().Count >= liveRaiderCapacity;
    }

    internal AccountRecord CreateIdentityAccount(string issuer, string subjectHash, string? preferredSlot = null)
    {
        lock (gate)
        {
            return InTransaction(() =>
            {
                var existing = accounts.FindByProviderIdentity(issuer, subjectHash);
                if (existing?.DeletedAt is not null)
                    throw new RaidCommandException("RecoveryRequired");
                if (existing is not null)
                {
                    if (handlers.Find(existing.RaiderId) is not null)
                        return existing;
                    EnrollHandler(existing.Slot, $"reset:{existing.AccountId}");
                    return accounts.FindByAccountId(existing.AccountId)
                        ?? throw new InvalidOperationException(
                            "The retained identity account was not restored.");
                }
                var slot = preferredSlot ?? Enumerable.Range(1, liveRaiderCapacity + accounts.All().Count)
                    .Select(OrdinalSlot)
                    .FirstOrDefault(candidate => accounts.FindBySlot(candidate) is null);
                if (slot is null || accounts.FindBySlot(slot) is not null)
                    throw new RaidCommandException("IdentityCapacityReached");
                if (IdentityCapacityFull()) throw new RaidCommandException("IdentityCapacityReached");
                var enrolled = EnrollHandler(slot);
                var account = accounts.FindByAccessTokenHash(Hash(enrolled.AccessToken))
                    ?? throw new InvalidOperationException("Enrolled account is missing.");
                account = account with
                {
                    ProviderIssuer = issuer,
                    ProviderSubjectHash = subjectHash,
                    AgeConfirmedAt = time.GetUtcNow()
                };
                accounts.Replace(account);
                return account;
            });
        }
    }

    internal string GetIdentityAccessToken(string accountId, long sessionGeneration)
    {
        lock (gate)
        {
            var account = accounts.FindByAccountId(accountId);
            if (account is null || account.DeletedAt is not null || account.SessionGeneration != sessionGeneration
                || handlers.Find(account.RaiderId) is not { } handler)
                throw new RaidAccessException("Unauthorized");
            return handler.AccessToken;
        }
    }

    internal T ExecuteForIdentity<T>(string accountId, long sessionGeneration, Func<string, T> action)
    {
        lock (gate)
            return action(GetIdentityAccessToken(accountId, sessionGeneration));
    }

    internal void DeleteIdentityAccount(string accountId, long sessionGeneration)
    {
        lock (gate)
        {
            InTransaction(() =>
            {
                var account = accounts.FindByAccountId(accountId)
                    ?? throw new RaidAccessException("Unauthorized");
                if (account.DeletedAt is not null || account.SessionGeneration != sessionGeneration)
                    throw new RaidAccessException("Unauthorized");
                var handler = handlers.Find(account.RaiderId)
                    ?? throw new InvalidOperationException("Account Raider is missing.");
                SetDuty(handler.AccessToken, false);
                accounts.Replace(account with
                {
                    DeletedAt = time.GetUtcNow(),
                    SessionGeneration = checked(account.SessionGeneration + 1)
                });
            });
        }
    }

    internal void RevokeIdentitySessions(string accountId, long sessionGeneration)
    {
        lock (gate)
        {
            var account = accounts.FindByAccountId(accountId);
            if (account is null || account.DeletedAt is not null || account.SessionGeneration != sessionGeneration)
                throw new RaidAccessException("Unauthorized");
            InTransaction(() =>
                accounts.Replace(account with
                {
                    SessionGeneration = checked(account.SessionGeneration + 1)
                }), checkpoint: StorageCheckpoint.Accounts);
        }
    }

    internal AccountRecord RecoverIdentityAccount(string issuer, string subjectHash)
    {
        lock (gate)
        {
            var account = accounts.FindByProviderIdentity(issuer, subjectHash)
                ?? throw new RaidAccessException("Unauthorized");
            if (account.DeletedAt is not { } deletedAt
                || time.GetUtcNow() >= deletedAt.AddDays(30))
                throw new RaidCommandException("RecoveryUnavailable");
            return InTransaction(() =>
            {
                if (handlers.Find(account.RaiderId) is null)
                {
                    EnrollHandler(account.Slot, $"recovery-reset:{account.AccountId}");
                    account = accounts.FindByAccountId(account.AccountId)
                        ?? throw new InvalidOperationException(
                            "Recovered account is missing after Raider reprovisioning.");
                }
                account = account with { DeletedAt = null };
                accounts.Replace(account);
                return account;
            }, checkpoint: StorageCheckpoint.All);
        }
    }

    internal void CleanupDeletedIdentityAccounts()
    {
        lock (gate)
        {
            var now = time.GetUtcNow();
            var expired = accounts.All()
                .Where(account => account.DeletedAt is { } deletedAt && now >= deletedAt.AddDays(30))
                .ToArray();
            if (expired.Length == 0) return;
            if (expired.Any(account => handlers.Find(account.RaiderId) is { IsHome: false }))
                AdvanceRaidsAt(now);
            foreach (var account in expired)
            {
                if (handlers.Find(account.RaiderId) is { IsHome: false })
                    throw new InvalidOperationException("A deleted Raider still has an unsettled raid.");
                InTransaction(() =>
                {
                    handlers.Remove(account.RaiderId);
                    inventory.Remove(account.RaiderId);
                    balances.Remove(account.RaiderId);
                    ledger.Remove(account.RaiderId);
                    requestReceipts.Remove(account.RaiderId);
                    privateEvents.Remove(account.RaiderId);
                    accounts.Remove(account.AccountId);
                    return true;
                }, checkpoint: StorageCheckpoint.All | StorageCheckpoint.LedgerRemovedEntries);
            }
        }
    }

    public EnrolledHandler EnrollHandler(string slot, string requestId)
    {
        ValidateSlot(slot);
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 100)
        {
            throw new RaidCommandException("InvalidEnrollmentRequest");
        }
        lock (gate)
        {
            return InTransaction(() =>
            {
                var existingAccount = accounts.FindBySlot(slot);
                if (existingAccount is not null && handlers.Find(existingAccount.RaiderId) is { } existing)
                {
                    if (!string.Equals(existing.EnrollmentRequestId, requestId, StringComparison.Ordinal))
                    {
                        throw new RaidAccessException("HandlerAlreadyEnrolled");
                    }
                    return new EnrolledHandler(existing.AccessToken, ProjectHandler(existing, time.GetUtcNow()));
                }

                var accessToken = CreateSecret(32);
                var state = new HandlerState(slot, nextId(), requestId, accessToken)
                {
                    TraitSeed = nextSeed(),
                    // The Raider age clock: deterministic, server-owned creation time.
                    EnrolledAt = time.GetUtcNow()
                };
                if (pacingEnabled)
                    state.DiaryPacing = new DiaryPacingState(
                        $"diary-pacing-v2:{state.PlayerId}:{state.TraitSeed}:narration-epoch-1",
                        diaryPacingOptions);
                var inventoryState = inventory.Ensure(
                    state.PlayerId,
                    () => Domain.ShopCatalog.CreateWeaponInstance(Domain.ShopCatalog.GetStarterWeapon()));
                var balanceState = balances.Ensure(state.PlayerId);
                state.InventoryState = inventoryState;
                state.BalanceState = balanceState;
                balanceState.LastSignalRegenAt = time.GetUtcNow();
                state.Stats.Start(time.GetUtcNow());
                state.Stats.RecordInitialAssets(CurrentAssetValue(state), inventoryState.OwnedWeapons.Count);
                BeginHomeStay(state, time.GetUtcNow(), initial: true);
                handlers.Add(state.PlayerId, state);
                var newAccount = new AccountRecord(
                    $"account:{state.PlayerId}", slot, Hash(accessToken), state.PlayerId);
                if (existingAccount is null)
                    accounts.Add(newAccount);
                else
                    accounts.Replace(existingAccount with
                    {
                        AccessTokenHash = newAccount.AccessTokenHash,
                        RaiderId = newAccount.RaiderId
                    });
                var initMsg = $"{DisplayName(slot)} starts autonomous duty from Desperanza. Standard-issue {inventoryState.OwnedWeapons[0].Name} assigned.";
                state.Events.Add(new HandlerEventView(1, time.GetUtcNow(), "DutyEnabled", initMsg));
                AddJournalEntry(state, null, time.GetUtcNow(), "DutyEnabled", "Hub", initMsg, $"hub:enroll:{state.Slot}");
                PrepareForArrival(state);
                TryStartAutonomousWorld(time.GetUtcNow());
                if (state.IsHome)
                    AdvanceHubActivity(state, time.GetUtcNow());
                return new EnrolledHandler(accessToken, ProjectHandler(state, time.GetUtcNow()));
            });
        }
    }

    public HandlerProjection GetHandlerProjection(string accessToken)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            var at = time.GetUtcNow();
            if (!ProjectionNeedsPersistence(state, at))
                return ProjectHandler(state, at);
            return InTransaction(() =>
            {
                return ProjectHandler(state, at);
            }, checkpoint: StorageCheckpoint.Balances | StorageCheckpoint.SharedStock);
        }
    }

    private bool ProjectionNeedsPersistence(HandlerState handler, DateTimeOffset at) =>
        SignalRegenerationIsDue(handler, at)
        || traderStocks.Find(traderStockGenerator.CycleIndexAt(at)) is null;

    /// <summary>
    /// Measurement-only per-settlement telemetry (true terminal timestamps and post-settlement snapshots).
    /// Reading never mutates committed outcomes.
    /// </summary>
    public RaiderRunTelemetry GetSettlementTelemetry(string accessToken)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            return new RaiderRunTelemetry(
                state.Stats.SettledRaids.ToArray(),
                state.Stats.InitialAssetValue,
                state.Stats.InitialWeaponCount,
                CurrentAssetValue(state),
                state.OwnedWeapons.Count,
                state.Coins,
                state.Shield.Tier.ToString(),
                state.EnrolledAt,
                state.OfferedHighRaidIds.Count,
                state.HighAdmissionsStarted,
                state.GateBlockedHighRaidIds.Count,
                state.AgeBlockedHighRaidIds.Count,
                state.HighAdmissionEvents.ToArray());
        }
    }

    /// <summary>
    /// Measurement-only committed-KO snapshot. Signal is regenerated to the committed terminal
    /// timestamp so a counterfactual request observed by a later coordinator sweep is timed exactly.
    /// </summary>
    internal KnockoutMeasurementSnapshot? GetKnockoutMeasurementSnapshot(string accessToken)
    {
        lock (gate)
        {
            return InTransaction(() =>
            {
                var state = GetAuthorizedHandler(accessToken);
                if (state.LastReturnSummary is not { Outcome: "KnockedOut" } summary)
                    return null;
                RegenerateSignal(state, summary.ExtractedAt);
                return new KnockoutMeasurementSnapshot(
                    state.PlayerId,
                    state.Slot,
                    state.PrimaryTrait.ToString(),
                    summary,
                    state.SignalCurrent,
                    state.SignalCurrent < state.SignalMax
                        ? state.LastSignalRegenAt + SignalRegenerationInterval
                        : null,
                    state.Stats.Economy);
            }, checkpoint: StorageCheckpoint.Balances);
        }
    }

    /// <summary>
    /// Measurement-only transition from a counterfactual knockout lockout back to paced Home
    /// preparation at the exact recovery timestamp.
    /// </summary>
    internal KnockoutResumeMeasurementSnapshot ResumeAfterKnockoutForMeasurement(
        string accessToken,
        DateTimeOffset at)
    {
        lock (gate)
        {
            return InTransaction(() =>
            {
                var state = GetAuthorizedHandler(accessToken);
                if (!state.IsHome)
                {
                    throw new InvalidOperationException(
                        "Only a Raider at Home can resume from measurement lockout.");
                }

                BeginHomeStay(state, at);
                PrepareForArrivalCore(state, paced: true);
                return new KnockoutResumeMeasurementSnapshot(
                    state.HomeArrivedAt!.Value,
                    state.HomeAvailableAt,
                    state.PreparationPaced);
            }, checkpoint: StorageCheckpoint.Balances);
        }
    }

    internal IReadOnlyList<EconomyNudgeTelemetry> GetEconomyNudgeTelemetry(string accessToken)
    {
        lock (gate)
        {
            return GetAuthorizedHandler(accessToken).EconomyNudgeOutcomes.ToArray();
        }
    }

    internal DiaryPacingTelemetry GetDiaryPacingTelemetry(string accessToken)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            return state.DiaryPacing?.Telemetry() ?? new(0, [], [], 0, 0);
        }
    }

    internal IReadOnlyList<HubActivityCommit> GetHubActivityCommits(string accessToken)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            return state.HubActivityCommits.ToArray();
        }
    }

    internal IReadOnlyList<CommittedRaidEvent> GetCommittedRaidEvents(string accessToken)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            return state.CommittedRaidEvents.Values
                .OrderBy(evt => evt.Event.At)
                .ThenBy(evt => evt.RaidId, StringComparer.Ordinal)
                .ThenBy(evt => evt.Event.Sequence)
                .ToArray();
        }
    }

    /// <summary>
    /// Owned asset value at shop/catalog marking: coins, ordinary stash, owned weapons and shield at
    /// catalog price and owned supplies at unit cost. Durability is reported separately by callers;
    /// catalog marking is not a damaged-sale estimate.
    /// </summary>
    private static int CurrentAssetValue(HandlerState handler)
        => handler.Coins + handler.Stash.TotalValue + CurrentWeaponCatalogValue(handler)
            + CurrentSupplyValue(handler) + CurrentShieldValue(handler);

    private static int CurrentWeaponCatalogValue(HandlerState handler) =>
        handler.OwnedWeapons.Sum(weapon =>
            ShopCatalog.TryGetWeapon(weapon.CatalogId, out var definition) && definition is not null
                ? definition.Value
                : throw new InvalidOperationException($"Owned weapon '{weapon.CatalogId}' has no catalog definition."));

    private static int CurrentSupplyValue(HandlerState handler) =>
        handler.SupplyStock.Sum(stock =>
            ShopCatalog.TryGetSupply(stock.Key, out var definition) && definition is not null
                ? definition.Value * stock.Value
                : throw new InvalidOperationException($"Owned supply '{stock.Key}' has no catalog definition."));

    private static int CurrentShieldValue(HandlerState handler) =>
        handler.Shield.HasShield ? ShopCatalog.GetShield(handler.Shield.Tier).Value : 0;

    private static int CurrentWeaponDurabilityCenti(HandlerState handler) =>
        handler.OwnedWeapons.Sum(weapon => weapon.CurrentDurability * 100 / Math.Max(1, weapon.MaxDurability));

    private static int CurrentShieldDurabilityCenti(HandlerState handler) =>
        handler.Shield.HasShield ? handler.Shield.DurabilityCenti : 0;

    internal static RaidResultView ProjectRaidResult(
        string raidId,
        string playerId,
        string outcome,
        IReadOnlyList<ItemView> securedItems,
        int creditsDelta,
        string? cause,
        OwnedWeapon? lostWeapon,
        OwnedWeapon? settledWeapon,
        ShieldLoadout deployedShield,
        int shieldWearCenti,
        bool shieldLost)
    {
        var highlights = new List<string>(2);
        if (outcome == "KnockedOut")
        {
            if (securedItems.Count > 0)
                highlights.Add($"{securedItems[0].Name} survived in the hidden pocket.");
            else
                highlights.Add("Nothing from the Backpack made it home.");
            if (!string.IsNullOrWhiteSpace(cause))
                highlights.Add($"{cause} ended the raid.");
        }
        else
        {
            var bestItems = securedItems
                .OrderByDescending(item => item.Value)
                .ThenBy(item => item.Name, StringComparer.Ordinal)
                .Take(2)
                .Select(item => item.Name)
                .ToArray();
            highlights.Add(bestItems.Length == 0
                ? "The Raider made it home with no secured loot."
                : $"Secured {string.Join(" and ", bestItems)}.");
            if (securedItems.Count > bestItems.Length)
                highlights.Add($"{securedItems.Count - bestItems.Length} more items were secured in the raid.");
        }

        var wear = new List<string>(2);
        if (lostWeapon is not null)
            wear.Add($"{lostWeapon.Name} — lost in the raid");
        else if (settledWeapon is not null)
            wear.Add($"{settledWeapon.Name} — 1 condition lost");
        if (deployedShield.HasShield)
        {
            var shieldName = Domain.ShopCatalog.GetShield(deployedShield.Tier).Name;
            if (shieldLost)
                wear.Add($"{shieldName} — lost in the raid");
            else if (shieldWearCenti > 0)
                wear.Add($"{shieldName} — {(shieldWearCenti + 99) / 100} condition lost");
        }

        var poolId = outcome == "KnockedOut"
            ? "settlement.knocked-out"
            : "settlement.extracted";
        var lines = NarrationContent.Default.Pool(poolId);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{raidId}:{playerId}:{outcome}"));
        var index = (int)(BitConverter.ToUInt32(hash, 0) % (uint)lines.Count);
        return new RaidResultView(
            outcome,
            creditsDelta,
            securedItems.Count,
            highlights,
            wear,
            $"{poolId}:{index + 1:D2}",
            lines[index]);
    }

    public HandlerProjection SetDuty(string accessToken, bool enabled)
    {
        lock (gate)
        {
            return InTransaction(() =>
            {
                var state = GetAuthorizedHandler(accessToken);
                if (state.MedicalWingRecovery is { RecoveredAt: null } recovery)
                    state.MedicalWingRecovery = recovery with
                    {
                        DutyEnabledBeforeRecovery = enabled
                    };
                if (state.DutyEnabled != enabled)
                {
                    state.DutyEnabled = enabled;
                    var text = enabled
                        ? "Autonomous duty is enabled. The Raider will join an eligible raid without a Handler deployment."
                        : "Duty paused. The Raider will finish any current raid and skip future admissions.";
                    var kind = enabled ? "DutyEnabled" : "DutyPaused";
                    state.Events.Add(new HandlerEventView(state.Events.Count + 1, time.GetUtcNow(), kind, text));
                    AddJournalEntry(state, null, time.GetUtcNow(), kind, "Hub", text, $"hub:duty:{state.Slot}:{state.Events.Count}");
                }
                return ProjectHandler(state, time.GetUtcNow());
            });
        }
    }

    public HandlerSupportActionResponse Discharge(
        string accessToken,
        DischargeRequest request)
    {
        lock (gate)
        {
            if (string.IsNullOrWhiteSpace(request.CommandId) || request.CommandId.Length > 100)
                throw new RaidCommandException("InvalidCommandId");

            var state = GetAuthorizedHandler(accessToken);
            if (requestReceipts.TryGet<HandlerSupportActionResponse>(
                    state.PlayerId, "discharge", request.CommandId, out var replay))
            {
                if (replay.Outcome == "InsufficientSignal")
                    throw new RaidCommandException("InsufficientSignal");
                if (replay.Outcome == "RecoveryTimedOut")
                    throw new RaidCommandException("RecoveryTimedOut");
                return replay;
            }

            var now = time.GetUtcNow();
            var timedOut = false;
            var insufficient = false;
            var response = InTransaction(() =>
            {
                state = GetAuthorizedHandler(accessToken);
                if (requestReceipts.TryGet<HandlerSupportActionResponse>(
                        state.PlayerId, "discharge", request.CommandId, out replay))
                {
                    if (replay.Outcome == "InsufficientSignal")
                        throw new RaidCommandException("InsufficientSignal");
                    if (replay.Outcome == "RecoveryTimedOut")
                        throw new RaidCommandException("RecoveryTimedOut");
                    return replay;
                }

                var recovery = state.MedicalWingRecovery;
                if (recovery is null)
                    throw new RaidCommandException("RaiderNotInMedicalWing");
                if (recovery.RecoveredAt is not null)
                    throw new RaidCommandException("AlreadyRecovered");
                if (recovery.DeadlineAt <= now)
                {
                    CompleteMedicalWing(state, recovery.DeadlineAt, "timeout");
                    timedOut = true;
                    var timeoutResponse = new HandlerSupportActionResponse(
                        request.CommandId,
                        "Discharge",
                        false,
                        state.SignalCurrent,
                        "RecoveryTimedOut",
                        "RecoveryTimedOut");
                    requestReceipts.Store(
                        state.PlayerId, "discharge", request.CommandId, timeoutResponse);
                    return timeoutResponse;
                }

                RegenerateSignal(state, now);
                var authoritativeBalance = Balance(state);
                if (authoritativeBalance.SignalCurrent < DischargeSignalCost)
                {
                    insufficient = true;
                    var insufficientResponse = new HandlerSupportActionResponse(
                        request.CommandId,
                        "Discharge",
                        false,
                        authoritativeBalance.SignalCurrent,
                        "InsufficientSignal",
                        "InsufficientSignal");
                    requestReceipts.Store(
                        state.PlayerId, "discharge", request.CommandId, insufficientResponse);
                    return insufficientResponse;
                }

                authoritativeBalance.SpendSignal(DischargeSignalCost);
                CompleteMedicalWing(state, now, "discharge");
                var response = new HandlerSupportActionResponse(
                    request.CommandId,
                    "Discharge",
                    true,
                    authoritativeBalance.SignalCurrent,
                    "Discharge applied (3 Signal spent). The Raider leaves the Medical Wing and resumes paced preparation.",
                    "applied");
                requestReceipts.Store(
                    state.PlayerId, "discharge", request.CommandId, response);
                state.Events.Add(new HandlerEventView(
                    state.Events.Count + 1,
                    now,
                    "HandlerSupportAction",
                    "Discharge applied (3 Signal spent)."));
                AddJournalEntry(
                    state,
                    null,
                    now,
                    "HandlerSupportAction",
                    "Hub",
                    "I discharge from the Medical Wing.",
                    $"medical-wing:discharge:{recovery.RecoveryId}:{request.CommandId}",
                    factsText: "Discharge applied for 3 Signal.",
                    correlationId: request.CommandId,
                    actionType: "Discharge",
                    receiptOutcome: "applied");
                return response;
            }, checkpoint: StorageCheckpoint.Balances
                | StorageCheckpoint.Receipts
                | StorageCheckpoint.Events
                | StorageCheckpoint.RaiderState
                | StorageCheckpoint.Inventory
                | StorageCheckpoint.SharedStock
                | StorageCheckpoint.Ledger);
            if (timedOut)
                throw new RaidCommandException("RecoveryTimedOut");
            if (insufficient)
                throw new RaidCommandException("InsufficientSignal");
            return response;
        }
    }

    public HandlerProjection ReadyUp(string accessToken, ReadyUpRequest request)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            if (string.IsNullOrWhiteSpace(request.CommandId) || request.CommandId.Length > 100)
                throw new RaidCommandException("InvalidCommandId");
            if (requestReceipts.TryGet<HandlerProjection>(
                    state.PlayerId, "ready-up", request.CommandId, out _))
                return ProjectHandler(state, time.GetUtcNow());

            AdvanceRaids();

            return InTransaction(() =>
            {
                state = GetAuthorizedHandler(accessToken);
                if (requestReceipts.TryGet<HandlerProjection>(
                        state.PlayerId, "ready-up", request.CommandId, out _))
                    return ProjectHandler(state, time.GetUtcNow());

                if (state.MedicalWingRecovery is { RecoveredAt: null })
                    throw new RaidCommandException("MedicalWingRecoveryActive");
                if (!state.IsHome)
                    throw new RaidCommandException("RaiderNotAtHome");
                if (state.PreparationCompletedVisit != state.HomeVisit && state.PendingErrands.Count == 0)
                    throw new RaidCommandException("PreparationIncomplete");

                var now = time.GetUtcNow();
                if (state.DutyEnabled && state.HomeAvailableAt <= now)
                    throw new RaidCommandException("RaiderAlreadyQueued");
                RegenerateSignal(state, now);
                if (state.SignalCurrent < ReadyUpSignalCost)
                    throw new RaidCommandException("InsufficientSignal");
                if (state.PreparationCompletedVisit != state.HomeVisit)
                    HurryRemainingErrands(state, now);
                Balance(state).SpendSignal(ReadyUpSignalCost);
                state.DutyEnabled = true;
                state.HomeAvailableAt = now;
                state.HomeReadinessLogged = true;
                var message = $"{DisplayName(state.Slot)} readies up in Desperanza for {ReadyUpSignalCost} Signal. Queued for the next eligible admission; Hatch Authority has misplaced the waiting form.";
                state.Events.Add(new HandlerEventView(state.Events.Count + 1, now, "HandlerReadyUp", message));
                AddJournalEntry(state, null, now, "HandlerReadyUp", "Hub",
                    RaiderCommsContent.HandlerLine("ReadyUp", state.Events.Count),
                    $"hub:ready-up:{request.CommandId}",
                    location: "Desperanza",
                    factsText: message,
                    correlationId: request.CommandId,
                    actionType: "ReadyUp",
                    receiptOutcome: "applied");
                var projection = ProjectHandler(state, now);
                requestReceipts.Store(
                    state.PlayerId, "ready-up", request.CommandId, projection);
                return projection;
            });
        }
    }

    public CreatedRaid CreateRaid(string slot)
    {
        ValidateSlot(slot);
        lock (gate)
        {
            var now = time.GetUtcNow();
            var raidId = Guid.NewGuid().ToString("N");
            var inviteCode = CreateSecret(9);
            var playerId = Guid.NewGuid().ToString("N");
            var accessToken = CreateSecret(32);
            var simulation = new RaidSimulation(
                raidId, now, nextSeed(), narrator, catalog, useTableBackedLoot: false,
                fastPacing: fastPacing, riskReward: null, danger: null, conditionMomentum: 0,
                balanceExperimentArm: BalanceExperimentArm.Arm3Baseline,
                diaryAsideSelector: diaryAsideSelector,
                maxRaiders: worldRaidCapacity,
                lifeOptions: lifeOptions);
            simulation.AddRaider(playerId, slot, now);
            raids.Add(raidId, new RaidState(Hash(inviteCode), simulation));
            accounts.Add(new AccountRecord(
                $"legacy-account:{playerId}",
                $"legacy:{raidId}:{playerId}",
                Hash(accessToken),
                playerId,
                raidId,
                playerId));
            return new CreatedRaid(
                raidId,
                inviteCode,
                playerId,
                accessToken,
                simulation.Project(playerId, now));
        }
    }

    public JoinedRaid JoinRaid(string inviteCode, string slot)
    {
        ValidateSlot(slot);
        if (string.IsNullOrWhiteSpace(inviteCode))
        {
            throw new RaidAccessException("InvalidInvite");
        }
        lock (gate)
        {
            var inviteHash = Hash(inviteCode.Trim().ToUpperInvariant());
            var state = raids.All().SingleOrDefault(raid => raid.InviteHash is not null
                && FixedTimeEquals(raid.InviteHash, inviteHash));
            if (state is null)
            {
                throw new RaidAccessException("InvalidInvite");
            }
            var now = time.GetUtcNow();
            var playerId = Guid.NewGuid().ToString("N");
            var accessToken = CreateSecret(32);
            state.Simulation.AddRaider(playerId, slot, now);
            accounts.Add(new AccountRecord(
                $"legacy-account:{playerId}",
                $"legacy:{state.Simulation.RaidId}:{playerId}",
                Hash(accessToken),
                playerId,
                state.Simulation.RaidId,
                playerId));
            return new JoinedRaid(
                state.Simulation.RaidId,
                playerId,
                accessToken,
                state.Simulation.Project(playerId, now));
        }
    }

    public RaidProjection GetProjection(
        string raidId,
        string accessToken,
        bool includeTechnicalDiagnostics = true)
    {
        lock (gate)
        {
            var (state, playerId) = GetAuthorizedPlayer(raidId, accessToken);
            return SanitizeRaidProjectionForPlayer(
                state.Simulation.Project(playerId, time.GetUtcNow()),
                playerId,
                includeTechnicalDiagnostics);
        }
    }

    public JsonElement GetProjectionForJsonTransport(
        string raidId,
        string accessToken,
        bool includeTechnicalDiagnostics)
    {
        lock (gate)
        {
            var (state, playerId) = GetAuthorizedPlayer(raidId, accessToken);
            var projection = state.Simulation.Project(playerId, time.GetUtcNow());
            return ProjectRaidForJsonTransport(
                projection,
                playerId,
                includeTechnicalDiagnostics);
        }
    }

    public IReadOnlyList<RaidRevision> AdvanceRaids()
    {
        lock (gate)
        {
            return AdvanceRaidsAt(time.GetUtcNow());
        }
    }

    internal IReadOnlyList<AdmissionProbeSnapshot> GetAdmissionProbeSnapshot()
    {
        lock (gate)
        {
            return handlers.All()
                .Select(handler => new AdmissionProbeSnapshot(
                    handler.PlayerId,
                    handler.LastAdmittedAt,
                    handler.CurrentRaidId,
                    handler.IsHome))
                .ToArray();
        }
    }

    private IReadOnlyList<RaidRevision> AdvanceRaidsAt(DateTimeOffset now)
    {
        var revisions = new Dictionary<string, RaidRevision>(StringComparer.Ordinal);
        while (nextAdmissionAt <= now)
        {
            AdvanceMedicalWingEventsThrough(nextAdmissionAt, revisions);
            AdvanceWorlds(nextAdmissionAt, revisions);
            AdvanceMedicalWingEventsThrough(nextAdmissionAt, revisions);
            RefreshAutonomousMembership(nextAdmissionAt);
            PrepareUncompletedHomeVisits();
            ProcessDueErrands(nextAdmissionAt);
            TryCloseAutonomousWorld(nextAdmissionAt);
            RecordCommittedHomeEvents(nextAdmissionAt);
            AdmitEligibleRaiders(nextAdmissionAt, revisions);
            ObserveAdmissionWatchdog(nextAdmissionAt);
            AdvancePacedPresentation(nextAdmissionAt);
            nextAdmissionAt += AdmissionPulse;
        }
        AdvanceMedicalWingEventsThrough(now, revisions);
        AdvanceWorlds(now, revisions);
        AdvanceMedicalWingEventsThrough(now, revisions);
        RefreshAutonomousMembership(now);
        PrepareUncompletedHomeVisits();
        ProcessDueErrands(now);
        TryCloseAutonomousWorld(now);
        RecordCommittedHomeEvents(now);
        ObserveAdmissionWatchdog(now);
        AdvancePacedPresentation(now);
        return revisions.Values.OrderBy(revision => revision.RaidId, StringComparer.Ordinal).ToArray();
    }

    private void AdvanceMedicalWingEventsThrough(
        DateTimeOffset through,
        Dictionary<string, RaidRevision> revisions)
    {
        while (true)
        {
            var eventAt = handlers.All()
                .Select(handler => handler.MedicalWingRecovery)
                .OfType<MedicalWingRecoveryState>()
                .Where(recovery => recovery.RecoveredAt is null)
                .SelectMany(recovery => new[]
                {
                    recovery.DeadlineAt,
                    recovery.NextDiaryAt
                })
                .Where(at => at is not null)
                .Select(at => at!.Value)
                .Where(at => at <= through)
                .DefaultIfEmpty()
                .Min();

            if (eventAt == default)
                return;

            AdvanceWorlds(eventAt, revisions);
            InTransaction(
                () => AdvanceMedicalWingAt(eventAt),
                checkpoint: StorageCheckpoint.All);
        }
    }

    private static string MedicalWingStageId(
        MedicalWingRecoveryState recovery,
        DateTimeOffset at)
    {
        var elapsed = Math.Max(0, (at - recovery.StartedAt).TotalSeconds);
        var duration = Math.Max(1, (recovery.DeadlineAt - recovery.StartedAt).TotalSeconds);
        var progress = (int)Math.Clamp(elapsed * 1000 / duration, 0, 1000);
        return progress < 333
            ? "medical-wing-check-in"
            : progress < 667
                ? "medical-wing-monitoring"
                : "medical-wing-discharge-window";
    }

    private static IReadOnlyList<ActivitySelectionHistoryEntry>? BuildRecoverySelectionHistory(
        MedicalWingRecoveryState recovery)
    {
        if (recovery.DiarySelectionLines is not { } lines)
            return null;
        var families = recovery.DiarySelectionFamilies ?? [];
        return lines
            .Select((text, index) => new ActivitySelectionHistoryEntry(
                text,
                index < families.Count ? families[index] : ""))
            .Take(5)
            .ToArray();
    }

    private void AdvanceMedicalWingAt(DateTimeOffset at)
    {
        foreach (var handler in handlers.All()
            .Where(handler => handler.MedicalWingRecovery is { RecoveredAt: null })
            .OrderBy(handler => handler.Slot, StringComparer.Ordinal))
        {
            var recovery = handler.MedicalWingRecovery!;
            if (recovery.DeadlineAt <= at)
            {
                CompleteMedicalWing(handler, at, "timeout");
                continue;
            }

            if (recovery.NextDiaryAt is { } nextAt && nextAt <= at)
            {
                var sequence = recovery.DiarySequence + 1;
                var remainingSeconds = (int)Math.Max(0,
                    (recovery.DeadlineAt - at).TotalSeconds);
                var stageId = MedicalWingStageId(recovery, at);
                var selected = activitySelector?.TrySelect(new ActivitySelectionRequest(
                    $"{recovery.RecoveryId}:diary:{sequence}",
                    "KNOCKED_OUT",
                    Subphase: "medical-wing",
                    PrimaryTrait: handler.PrimaryTrait.ToString(),
                    RemainingSeconds: remainingSeconds,
                    RecentLines: BuildRecoverySelectionHistory(recovery),
                    RecentActivityFamilies: recovery.DiarySelectionFamilies?
                        .Take(5)
                        .ToArray() ?? [],
                    StageId: stageId));
                var diaryText = selected?.Line.Text
                    ?? "I am too weak to leave the Medical Wing.";
                AddJournalEntry(
                    handler,
                    null,
                    at,
                    "AreaDiary",
                    "Hub",
                    diaryText,
                    $"medical-wing:diary:{recovery.RecoveryId}:{sequence}",
                    factsText: "The Raider remains too weak to leave the Medical Wing.",
                    receiptOutcome: "ongoing",
                    presentationRelease: true);
                var step = TimeSpan.FromMinutes(6 +
                    (StableHash(recovery.RecoveryId) + (uint)sequence) % 4);
                handler.MedicalWingRecovery = recovery with
                {
                    DiarySequence = sequence,
                    NextDiaryAt = at + step,
                    DiarySelectionLines = selected is null
                        ? recovery.DiarySelectionLines
                        : new[] { selected.Line.Text }
                            .Concat(recovery.DiarySelectionLines ?? [])
                            .Take(5)
                            .ToArray(),
                    DiarySelectionFamilies = selected is null
                        ? recovery.DiarySelectionFamilies
                        : new[] { selected.Line.Family }
                            .Concat(recovery.DiarySelectionFamilies ?? [])
                            .Take(5)
                            .ToArray()
                };
            }
        }
    }

    private void CompleteMedicalWing(
        HandlerState handler,
        DateTimeOffset at,
        string exitReason)
    {
        var recovery = handler.MedicalWingRecovery;
        if (recovery is null || recovery.RecoveredAt is not null)
            return;

        var completed = recovery with
        {
            RecoveredAt = at,
            ExitReason = exitReason,
            NextDiaryAt = null
        };
        handler.MedicalWingRecovery = completed;
        handler.DutyEnabled = recovery.DutyEnabledBeforeRecovery;
        handler.HomeAvailableAt = null;
        handler.NextHubActivityAt = null;
        BeginHomeStay(handler, at);
        handler.PreparationPaced = true;
        PrepareForArrivalCore(handler, paced: true);

        var endText = exitReason == "discharge"
            ? "I leave the Medical Wing by Discharge and resume paced preparation."
            : "I leave the Medical Wing by timeout and resume paced preparation.";
        handler.Events.Add(new HandlerEventView(
            handler.Events.Count + 1, at, "RecoveryCompleted", endText));
        AddJournalEntry(
            handler,
            null,
            at,
            "RecoveryCompleted",
            "Hub",
            endText,
            $"medical-wing:end:{recovery.RecoveryId}:{exitReason}",
            factsText: endText,
            receiptOutcome: exitReason,
            presentationRelease: true);
    }

    public string GetRaidForConnection(string accessToken, string raidId)
    {
        lock (gate)
        {
            GetAuthorizedPlayer(raidId, accessToken);
            return raidId;
        }
    }

    private (RaidState State, string PlayerId) GetAuthorizedPlayer(string raidId, string accessToken)
    {
        if (string.IsNullOrWhiteSpace(raidId) || string.IsNullOrWhiteSpace(accessToken))
        {
            throw new RaidAccessException("Unauthorized");
        }
        var tokenHash = Hash(accessToken);
        var account = accounts.FindByAccessTokenHash(tokenHash);
        if (account is { LegacyRaidId: not null, LegacyPlayerId: not null }
            && string.Equals(account.LegacyRaidId, raidId, StringComparison.Ordinal)
            && raids.Find(raidId) is { } legacyState)
        {
            return (legacyState, account.LegacyPlayerId);
        }
        if (account is not null
            && handlers.Find(account.RaiderId) is { } handler
            && string.Equals(handler.CurrentRaidId, raidId, StringComparison.Ordinal)
            && raids.Find(raidId) is { } autonomousState
            && autonomousState.Simulation.Project(handler.PlayerId, time.GetUtcNow()).Players
                .Any(player => player.PlayerId == handler.PlayerId))
        {
            return (autonomousState, handler.PlayerId);
        }
        throw new RaidAccessException("Unauthorized");
    }

    private HandlerState GetAuthorizedHandler(string accessToken)
    {
        var account = string.IsNullOrWhiteSpace(accessToken)
            ? null
            : accounts.FindByAccessTokenHash(Hash(accessToken));
        if (account is null || handlers.Find(account.RaiderId) is not { } state)
        {
            throw new RaidAccessException("Unauthorized");
        }
        return state;
    }

    private void AdvanceWorlds(DateTimeOffset at, Dictionary<string, RaidRevision> revisions)
    {
        foreach (var raid in raids.All().OrderBy(raid => raid.Simulation.RaidId, StringComparer.Ordinal))
        {
            using var transaction = stateStore.BeginUnitOfWork(
                checkpoint: StorageCheckpoint.Events
                    | StorageCheckpoint.WorldState
                    | StorageCheckpoint.RaiderState);
            try
            {
                if (!raid.Simulation.Advance(at))
                {
                    transaction.Rollback();
                    continue;
                }
                foreach (var handler in handlers.All().Where(handler =>
                             handler.CurrentRaidId == raid.Simulation.RaidId && !handler.IsHome))
                    SyncRaidEventsToHandlerJournal(handler, raid.Simulation);
                revisions[raid.Simulation.RaidId] =
                    new RaidRevision(raid.Simulation.RaidId, raid.Simulation.Revision);
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }

    private void AdmitEligibleRaiders(DateTimeOffset at, Dictionary<string, RaidRevision> revisions)
    {
        var eligibleHandlers = EligibleHandlers(at).ToArray();
        if (eligibleHandlers.Length == 0) return;
        InTransaction(() =>
        {
            foreach (var handler in eligibleHandlers)
            {
                if (raids.ActiveAutonomousRaidId is null)
                    CreateAutonomousWorldCore(at);
                if (raids.ActiveAutonomousRaidId is null) return;

                var world = raids.Find(raids.ActiveAutonomousRaidId)
                    ?? throw new InvalidOperationException("The active autonomous raid is missing.");
                if (!world.Simulation.CanAdmit(at)) return;
                var participantCount = world.Simulation.ParticipantCount;
                if (participantCount >= worldRaidCapacity) return;
                if (world.Simulation.Condition.Danger == "High")
                {
                    if (IsBlockedFromHigh(handler, at))
                    {
                        RecordHighBlock(handler, world.Simulation.RaidId, at);
                        continue;
                    }
                    RecordHighOffer(handler, world.Simulation.RaidId, at);
                }
                AdmitToAutonomousWorldCore(handler, world, at);
                revisions[world.Simulation.RaidId] =
                    new RaidRevision(world.Simulation.RaidId, world.Simulation.Revision);
            }
        });
    }

    private void ObserveAdmissionWatchdog(DateTimeOffset at)
    {
        var overdue = handlers.All()
            .Where(handler =>
                handler.IsHome
                && handler.CurrentRaidId is null
                && handler.DutyEnabled
                && CanParticipateAutonomously(handler)
                && handler.HomeAvailableAt is { } readyAt
                && at - readyAt >= AdmissionWatchdogLimit
                && handler.AdmissionWatchdogWarnedAt is null)
            .OrderBy(handler => handler.Slot, StringComparer.Ordinal)
            .ToArray();
        if (overdue.Length == 0)
            return;

        InTransaction(() =>
        {
            foreach (var handler in overdue)
            {
                if (!handler.IsHome || handler.AdmissionWatchdogWarnedAt is not null)
                    continue;
                handler.AdmissionWatchdogWarnedAt = at;
                var reason = handler.PreparationCompletedVisit != handler.HomeVisit
                    ? handler.PendingErrands.Count == 0
                        ? "preparation_incomplete_empty_errands"
                        : "preparation_incomplete_pending_errands"
                    : "eligible_not_admitted";
                var activeWorld = raids.ActiveAutonomousRaidId is { } activeRaidId
                    ? raids.Find(activeRaidId)?.Simulation
                    : null;
                logger.LogWarning(
                    "Admission watchdog: Raider {Slot} has waited {WaitMinutes} minutes "
                    + "after home readiness. Reason={Reason}; ActiveWorld={ActiveWorld}; "
                    + "ActiveWorldAgeMinutes={ActiveWorldAgeMinutes}; Participants={Participants}.",
                    handler.Slot,
                    Math.Floor((at - handler.HomeAvailableAt!.Value).TotalMinutes),
                    reason,
                    activeWorld?.RaidId ?? "none",
                    activeWorld is null
                        ? 0
                        : Math.Floor((at - activeWorld.StartsAt).TotalMinutes),
                    activeWorld?.ParticipantCount ?? 0);
            }
        }, checkpoint: StorageCheckpoint.RaiderState);
    }

    private void TryStartAutonomousWorld(DateTimeOffset at)
    {
        if (raids.ActiveAutonomousRaidId is not null) return;
        var first = EligibleHandlers(at).FirstOrDefault();
        if (first is null) return;
        CreateAutonomousWorld(at);
        var world = raids.Find(raids.ActiveAutonomousRaidId!)
            ?? throw new InvalidOperationException("The active autonomous raid is missing.");
        if (world.Simulation.Condition.Danger == "High")
        {
            if (IsBlockedFromHigh(first, at))
            {
                RecordHighBlock(first, world.Simulation.RaidId, at);
                // Defensive: CreateAutonomousWorld only rolls High when an eligible ungated Raider exists.
                var next = EligibleHandlers(at).FirstOrDefault(handler => !IsBlockedFromHigh(handler, at));
                if (next is null)
                    throw new InvalidOperationException(
                        "A High world was created without an eligible Raider despite the creation clamp.");
                first = next;
            }
            RecordHighOffer(first, world.Simulation.RaidId, at);
        }
        AdmitToAutonomousWorld(first, world, at);
    }

    private void CreateAutonomousWorld(DateTimeOffset at)
    {
        InTransaction(() => CreateAutonomousWorldCore(at));
    }

    private void CreateAutonomousWorldCore(DateTimeOffset at)
    {
        var raidId = nextId();
        var eligible = EligibleHandlers(at).ToArray();
        var momentum = eligible.Select(h => h.Personality?.Greed ?? 0).DefaultIfEmpty(0).Max();
        // Never create a High world when all eligible Raiders are gated; preserve Low/Medium as fallback.
        if (eligible.Length > 0 && eligible.All(handler => IsBlockedFromHigh(handler, at)))
            momentum = Math.Min(momentum, 29);
        var simulation = new RaidSimulation(
            raidId, at, nextSeed(), narrator, catalog, useTableBackedLoot: false,
            fastPacing: fastPacing, riskReward: null, danger: null, conditionMomentum: momentum,
            balanceExperimentArm: balanceExperimentArm, diaryAsideSelector: diaryAsideSelector,
            maxRaiders: worldRaidCapacity,
            lifeOptions: lifeOptions);
        raids.Add(raidId, new RaidState(null, simulation));
        raids.ActiveAutonomousRaidId = raidId;
    }

    /// <summary>
    /// BAL-4 admission rules use the Raider's deterministic, server-owned enrollment clock.
    /// Arm 3 gates unready High deployments for the first 24 hours. Arm 5 blocks all High offers
    /// under 8 hours, then applies the same readiness gate until 24 hours. Blocked Raiders retain
    /// normal Low/Medium eligibility; High-world creation is clamped when no eligible Raider can join.
    /// </summary>
    private bool IsBlockedFromHigh(HandlerState handler, DateTimeOffset at) =>
        BalanceExperimentRules.BlocksHigh(
            balanceExperimentArm, at - handler.EnrolledAt, IsHighReady(handler));

    private void RecordHighBlock(HandlerState handler, string raidId, DateTimeOffset at)
    {
        var age = at - handler.EnrolledAt;
        if (balanceExperimentArm == BalanceExperimentArm.Arm5 && age < TimeSpan.FromHours(8))
        {
            if (handler.AgeBlockedHighRaidIds.Add(raidId))
                handler.HighAdmissionEvents.Add(new HighAdmissionEvent(at, raidId, "AgeBlocked"));
            return;
        }

        RecordHighOffer(handler, raidId, at);
        if (handler.GateBlockedHighRaidIds.Add(raidId))
            handler.HighAdmissionEvents.Add(new HighAdmissionEvent(at, raidId, "ReadinessBlocked"));
    }

    private static void RecordHighOffer(HandlerState handler, string raidId, DateTimeOffset at)
    {
        if (handler.OfferedHighRaidIds.Add(raidId))
            handler.HighAdmissionEvents.Add(new HighAdmissionEvent(at, raidId, "Offered"));
    }

    internal static bool IsHighReadyForTesting(bool usableWeapon, bool carriesMedical, bool unbrokenShield) =>
        usableWeapon && carriesMedical && unbrokenShield;

    private static bool IsHighReady(HandlerState handler)
    {
        var equipped = handler.OwnedWeapons.FirstOrDefault(weapon =>
            weapon.InstanceId == handler.EquippedWeaponInstanceId);
        var usableWeapon = equipped is not null && !equipped.IsBroken;
        var carriesMedical = handler.StagedSupplies.Any(entry =>
            Math.Min(entry.Value, handler.SupplyStock.GetValueOrDefault(entry.Key, 0)) > 0
            && Domain.ShopCatalog.TryGetSupply(entry.Key, out var definition)
            && definition is not null
            && definition.Category == "Medical");
        var unbrokenShield = handler.Shield.HasShield && handler.Shield.DurabilityCenti > 0;
        return IsHighReadyForTesting(usableWeapon, carriesMedical, unbrokenShield);
    }

    private void AdmitToAutonomousWorld(HandlerState handler, RaidState world, DateTimeOffset at)
    {
        InTransaction(() => AdmitToAutonomousWorldCore(handler, world, at));
    }

    private void AdmitToAutonomousWorldCore(
        HandlerState handler,
        RaidState world,
        DateTimeOffset at)
    {
        var equipped = handler.OwnedWeapons.SingleOrDefault(w => w.InstanceId == handler.EquippedWeaponInstanceId);
        if (equipped is null || equipped.IsBroken
            || !Domain.ShopCatalog.TryGetWeapon(equipped.CatalogId, out var weapon) || weapon is null)
            throw new InvalidOperationException("Autonomous admission requires a usable equipped catalog weapon.");

        var staged = handler.StagedSupplies.Select(kv => new StagedSupplyItem(
            kv.Key,
            Domain.ShopCatalog.TryGetSupply(kv.Key, out var def) && def is not null ? def.Name : kv.Key,
            def?.Category ?? "Medical",
            Math.Min(kv.Value, handler.SupplyStock.GetValueOrDefault(kv.Key, 0))
        )).Where(s => s.Quantity > 0).ToList();

        foreach (var item in staged)
        {
            handler.SupplyStock[item.CatalogId] = Math.Max(0, handler.SupplyStock.GetValueOrDefault(item.CatalogId, 0) - item.Quantity);
        }

        world.Simulation.AddAutonomousRaider(handler.PlayerId, handler.Slot, at, staged, handler.Personality,
            handler.VoiceState, handler.PrimaryTrait, weapon, handler.Shield);
        handler.LastAdmittedAt = at;
        if (world.Simulation.Condition.Danger == "High")
        {
            RecordHighOffer(handler, world.Simulation.RaidId, at);
            handler.HighAdmissionsStarted++;
            handler.HighAdmissionEvents.Add(
                new HighAdmissionEvent(at, world.Simulation.RaidId, "Started"));
        }
        handler.DeployedShield = handler.Shield;
        handler.DeployedWeaponCatalogId = equipped.CatalogId;
        handler.AdmissionWatchdogWarnedAt = null;
        handler.CurrentRaidId = world.Simulation.RaidId;
        InterruptHubActivity(handler, at);
        handler.IsHome = false;
        ExpirePendingEconomyNudge(handler, world.Simulation.RaidId, at);
        handler.HomeAvailableAt = null;
        handler.NextHubActivityAt = null;
        handler.HubErrandLabel = null;
        handler.PendingErrands.Clear();
        world.Simulation.Advance(at);
        var msg = "I join another raid. Desperanza stamps me away with suspicious speed.";
        handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, at, "RaidAdmission", msg));
        AddJournalEntry(handler, world.Simulation.RaidId, at, "RaidAdmission", "Hub",
            $"{msg} Raid {ShortRaidId(world.Simulation.RaidId)}.",
            $"hub:admit:{world.Simulation.RaidId}:{handler.Slot}");
    }

    private IEnumerable<HandlerState> EligibleHandlers(DateTimeOffset at) =>
        handlers.All()
            .Where(handler => handler.DutyEnabled && handler.IsHome && handler.CurrentRaidId is null
                && handler.MedicalWingRecovery is not { RecoveredAt: null }
                && CanParticipateAutonomously(handler)
                && handler.PreparationCompletedVisit == handler.HomeVisit
                && (!handler.HomeAvailableAt.HasValue || handler.HomeAvailableAt.Value <= at))
            .OrderBy(handler => handler.Slot, StringComparer.Ordinal);

    private void PrepareUncompletedHomeVisits()
    {
        foreach (var handler in handlers.All()
            .Where(handler => handler.IsHome && handler.PreparationCompletedVisit != handler.HomeVisit)
            .OrderBy(handler => handler.Slot, StringComparer.Ordinal))
        {
            PrepareForArrival(handler);
        }
    }

    private void RefreshAutonomousMembership(DateTimeOffset at)
    {
        var activeRaidId = raids.ActiveAutonomousRaidId;
        if (activeRaidId is null || raids.Find(activeRaidId) is not { } world) return;
        foreach (var handler in handlers.All().Where(handler =>
            handler.CurrentRaidId == activeRaidId && !handler.IsHome))
        {
            var projection = world.Simulation.Project(handler.PlayerId, at);
            SyncRaidEventsToHandlerJournal(handler, world.Simulation);
            var playerActivity = projection.Players.Single(player => player.PlayerId == handler.PlayerId).Activity;
            if (playerActivity != "Extracted" && playerActivity != "KnockedOut")
                continue;

            var isKnockedOut = playerActivity == "KnockedOut";
            handler.VoiceState = world.Simulation.VoiceState(handler.PlayerId);
            if (!fastPacing)
            {
                var personality = world.Simulation.Personality(handler.PlayerId);
                handler.Personality = isKnockedOut ? new(0, 0) : new((int)(personality.Greed * 0.65), Math.Max(0, personality.Mood));
            }
            var terminalEvent = projection.Events.Last(item => item.Kind == "Extracted" || item.Kind == "KnockedOut");
            var extractedAt = terminalEvent.At;
            InTransaction(() =>
            {
                handler.IsHome = true;
                BeginHomeStay(handler, extractedAt);
                handler.LastExtractedLoot = projection.MyExtractedLoot.ToArray();

                if (isKnockedOut && balanceExperimentArm == BalanceExperimentArm.Arm3Baseline)
                {
                    var recoveryId = $"medical-wing:{world.Simulation.RaidId}:{handler.PlayerId}:{extractedAt.ToUnixTimeSeconds()}";
                    handler.MedicalWingRecovery = new MedicalWingRecoveryState(
                        recoveryId,
                        extractedAt,
                        extractedAt + MedicalWingRecoveryDuration,
                        handler.DutyEnabled,
                        NextDiaryAt: extractedAt + TimeSpan.FromMinutes(7));
                    handler.DutyEnabled = false;
                    handler.HomeAvailableAt = null;
                    handler.NextHubActivityAt = null;
                    handler.PendingErrands.Clear();
                    handler.HubErrandLabel = null;
                    handler.HubThread = null;
                    var startText = $"{DisplayName(handler.Slot)} enters the Desperanza Medical Wing after knockout.";
                    handler.Events.Add(new HandlerEventView(
                        handler.Events.Count + 1, extractedAt, "RecoveryStarted", startText));
                    AddJournalEntry(
                        handler,
                        world.Simulation.RaidId,
                        extractedAt,
                        "RecoveryStarted",
                        "Hub",
                        "I am in the Medical Wing; I am too weak to leave.",
                        $"medical-wing:start:{recoveryId}",
                        factsText: startText,
                        receiptOutcome: "started",
                        presentationRelease: true);
                }

                var settlementId = $"settlement:{world.Simulation.RaidId}:{handler.PlayerId}";
                if (!ledger.TryAppend(new DomainLedgerEntry(
                        settlementId,
                        handler.PlayerId,
                        $"account:{handler.PlayerId}",
                        settlementId,
                        "RaidSettlementStarted",
                        extractedAt,
                        RulesVersion: world.Simulation.EffectiveRulesVersion)))
                    return;

                OwnedWeapon? lostWeapon = null;
                OwnedWeapon? settledWeapon = null;
                handler.LastRaidWeaponWore = !isKnockedOut && handler.EquippedWeaponInstanceId is not null;
                if (handler.EquippedWeaponInstanceId is not null)
                {
                    var wIdx = handler.OwnedWeapons.FindIndex(w => w.InstanceId == handler.EquippedWeaponInstanceId);
                    if (wIdx >= 0)
                    {
                        var w = handler.OwnedWeapons[wIdx];
                        if (isKnockedOut)
                        {
                            lostWeapon = w;
                            handler.OwnedWeapons.RemoveAt(wIdx);
                            handler.EquippedWeaponInstanceId = null;
                            var lossMessage =
                                $"I lost {w.Name} in the raid. The Backpack has opened a vacancy.";
                            handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, extractedAt, "WeaponLost", lossMessage));
                            AddJournalEntry(handler, world.Simulation.RaidId, extractedAt, "WeaponLost", "Hub",
                                lossMessage, $"hub:weapon-lost:{world.Simulation.RaidId}:{handler.Slot}");
                        }
                        else
                        {
                            settledWeapon = w;
                            handler.OwnedWeapons[wIdx] = w with { CurrentDurability = Math.Max(0, w.CurrentDurability - 1) };
                        }
                    }
                }

                var deployedShield = handler.DeployedShield;
                var shieldAfterRaid = world.Simulation.ShieldState(handler.PlayerId);
                var shieldWearCenti = deployedShield.HasShield
                    ? Math.Max(0, deployedShield.DurabilityCenti - shieldAfterRaid.DurabilityCenti)
                    : 0;
                var shieldLost = isKnockedOut && deployedShield.HasShield;
                if (shieldLost)
                {
                    handler.Shield = ShieldLoadout.Unshielded;
                    var shieldName = Domain.ShopCatalog.GetShield(deployedShield.Tier).Name;
                    var shieldLossMessage = Content.NarrationContent.Default.Format("hub.shield-lost", shieldName);
                    handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, extractedAt, "ShieldLost", shieldLossMessage));
                    AddJournalEntry(handler, world.Simulation.RaidId, extractedAt, "ShieldLost", "Hub",
                        shieldLossMessage,
                        $"hub:shield-lost:{world.Simulation.RaidId}:{handler.Slot}");
                }
                else if (deployedShield.HasShield)
                {
                    handler.Shield = deployedShield with { DurabilityCenti = shieldAfterRaid.DurabilityCenti };
                }

                // Return unused staged supplies if extracted safely
                if (!isKnockedOut && projection.MyFieldSupplies is not null)
                {
                    foreach (var supply in projection.MyFieldSupplies)
                    {
                        handler.SupplyStock[supply.CatalogId] = handler.SupplyStock.GetValueOrDefault(supply.CatalogId, 0) + supply.Quantity;
                    }
                }
                foreach (var key in handler.StagedSupplies.Keys.ToArray())
                {
                    handler.StagedSupplies[key] = Math.Min(handler.StagedSupplies[key], handler.SupplyStock.GetValueOrDefault(key, 0));
                }

                var previousStashValue = handler.Stash.TotalValue;
                var coinsBeforeSettlement = handler.Coins;
                var settledItems = FoundWeaponSettlement.Separate(
                    handler.LastExtractedLoot, handler.OwnedWeapons, catalog);
                handler.OwnedWeapons.AddRange(settledItems.WeaponsToKeep);
                NormalizeAndLiquidateOverflow(
                    handler,
                    extractedAt,
                    $"settlement:{world.Simulation.RaidId}",
                    raidId: world.Simulation.RaidId,
                    rulesVersion: world.Simulation.EffectiveRulesVersion);
                var transfer = handler.Stash.TransferHaul(settledItems.StashItems);
                handler.Coins += transfer.OverflowCoinsGained;
                var settlementCreditsDelta = handler.Coins - coinsBeforeSettlement;
                var sample = RaidStatsSample.FromProjection(
                    projection, world.Simulation.StartsAt, handler.PlayerId, isKnockedOut,
                    settledItems.WeaponsToKeep.Count, lostWeapon is not null,
                    deployedShield, shieldWearCenti, shieldLost)
                    with { RobotJackpotAwarded = world.Simulation.RobotDefeatAwardedJackpot };
                handler.Stats.RecordRaid(sample);
                handler.Stats.RecordSettlementTelemetry(new SettledRaidRecord(
                    RaidId: world.Simulation.RaidId,
                    SettledAt: extractedAt,
                    PrimaryTrait: RaiderEconomyPolicy.TraitFromSeed(handler.TraitSeed).ToString(),
                    Sample: sample,
                    CoinsAfter: handler.Coins,
                    AssetValueAfter: CurrentAssetValue(handler),
                    StashValueAfter: handler.Stash.TotalValue,
                    SuppliesValueAfter: CurrentSupplyValue(handler),
                    OwnedWeaponCatalogValue: CurrentWeaponCatalogValue(handler),
                    OwnedWeaponDurabilityCenti: CurrentWeaponDurabilityCenti(handler),
                    OwnedShieldDurabilityCenti: CurrentShieldDurabilityCenti(handler),
                    UsableWeaponsOwned: handler.OwnedWeapons.Count(weapon => !weapon.IsBroken),
                    BrokenWeaponsOwned: handler.OwnedWeapons.Count(weapon => weapon.IsBroken),
                    OwnedWeaponsAfter: handler.OwnedWeapons.Count,
                    OwnedShieldTierAfter: handler.Shield.Tier.ToString(),
                    DeployedWeaponCatalogId: handler.DeployedWeaponCatalogId
                        ?? throw new InvalidOperationException("Settled raid has no recorded deployed weapon."),
                    WeaponsBoughtCumulative: handler.Stats.Economy.WeaponsBought,
                    LoanerKettlesCumulative: handler.Stats.Economy.LoanerKettles,
                    WeaponsLostCumulative: handler.Stats.Project().Total.WeaponsLost,
                    EconomyAfter: handler.Stats.Economy,
                    AdmittedAt: handler.LastAdmittedAt));

                var payoff = new HaulPayoffView(
                    SettlementId: settlementId,
                    GrossSecuredCount: handler.LastExtractedLoot.Count,
                    GrossSecuredValue: handler.LastExtractedLoot.Sum(i => i.Value),
                    SecuredItems: handler.LastExtractedLoot,
                    UnitsRetainedInStash: transfer.IncomingRetainedCount,
                    UnitsAutoSold: transfer.AutoSoldItems.Count,
                    AutoSoldItems: transfer.AutoSoldItems,
                    OverflowCoinsEarned: transfer.OverflowCoinsGained,
                    NetStashValueChange: handler.Stash.TotalValue - previousStashValue,
                    StashUnitsAfter: handler.Stash.Count,
                    StashValueAfter: handler.Stash.TotalValue,
                    CoinsBalanceAfter: handler.Coins
                );

                var totalValue = handler.LastExtractedLoot.Sum(item => item.Value);
                var highlights = new List<string>();
                var damageTaken = Math.Max(0, projection.MyMaxHealth - projection.MyHealth);
                var robotRes = projection.RobotEncounter?.Resolution;
                var playerView = projection.Players.FirstOrDefault(p => p.PlayerId == handler.PlayerId);
                var finalGreed = playerView?.PrimaryTrait == "Hoarder" ? 35 : 15;

                if (isKnockedOut)
                {
                    var cause = projection.MyCauseOfDefeat ?? "Combat trauma";
                    highlights.Add($"TERMINAL DEFEAT: {cause}");
                    if (lostWeapon is not null)
                        highlights.Add($"Equipped weapon lost: {lostWeapon.Name}");
                    var pocketItem = handler.LastExtractedLoot.FirstOrDefault();
                    if (pocketItem is not null)
                    {
                        highlights.Add($"Secret Hidden Pocket salvaged: {pocketItem.Name} (Val: {pocketItem.Value})");
                    }
                    else
                    {
                        highlights.Add($"All field salvage lost ({projection.MyLostHaulCount} items, {projection.MyLostHaulValue} value)");
                    }
                    if (transfer.AutoSoldItems.Count > 0)
                    {
                        highlights.Add($"Stash overflow: Auto-sold {transfer.AutoSoldItems.Count} items for {transfer.OverflowCoinsGained} coins");
                    }

                    var debrief = $"{DisplayName(handler.Slot)} was KNOCKED OUT in Sector 4 ({cause}). {(pocketItem is not null ? $"Secret Hidden Pocket preserved {pocketItem.Name}." : "All field salvage lost.")}";

                    var aarContext = new AarDebriefContext(
                        RaidId: world.Simulation.RaidId,
                        RaiderName: DisplayName(handler.Slot),
                        Outcome: "KnockedOut",
                        SecuredItemCount: handler.LastExtractedLoot.Count,
                        TotalValue: totalValue,
                        TopItem: pocketItem,
                        DamageTaken: damageTaken,
                        RobotEncounterResolution: robotRes,
                        FinalGreed: finalGreed,
                        JournalHighlights: highlights,
                        CauseOfDefeat: cause,
                        PocketSalvagedItem: pocketItem,
                        LostHaulValue: projection.MyLostHaulValue
                    );

                    var aarDebrief = narrativeGenerator.GenerateAarDebrief(aarContext);

                    handler.LastReturnSummary = new ReturnSummaryView(
                        world.Simulation.RaidId,
                        extractedAt,
                        handler.LastExtractedLoot.Count,
                        totalValue,
                        handler.LastExtractedLoot,
                        debrief,
                        highlights,
                        payoff,
                        aarDebrief,
                        null,
                        "KnockedOut",
                        cause,
                        projection.MyLostHaulValue,
                        pocketItem,
                        ProjectRaidResult(
                            world.Simulation.RaidId,
                            handler.PlayerId,
                            "KnockedOut",
                            handler.LastExtractedLoot,
                            settlementCreditsDelta,
                            cause,
                            lostWeapon,
                            settledWeapon,
                            deployedShield,
                            shieldWearCenti,
                            shieldLost),
                        projection.MyHealth,
                        projection.MyMaxHealth,
                        ThreadSummary: projection.ThreadSummary is null
                            ? null
                            : projection.ThreadSummary with
                            {
                                LootCount = handler.LastExtractedLoot.Count,
                                CurrentStage = "Knocked out"
                            }
                    );

                    var raidIdForCallback = world.Simulation.RaidId;
                    _ = narrator.EnqueueEnrichmentAsync(new NarrativeEnrichmentRequest(
                        RaidId: raidIdForCallback,
                        RaiderId: handler.PlayerId,
                        EventSequence: privateEvents.Count(handler.PlayerId),
                        EventType: "AarDebrief",
                        EventPayload: aarContext,
                        OnGenerated: text => ApplyAarResult(handler, raidIdForCallback, new(text, "ArchivalLog"))
                    ) with { OnResult = result => ApplyAarResult(handler, raidIdForCallback, result) });

                    var msg = $"{DisplayName(handler.Slot)} chassis recovered by medbay drones. Cause: {cause}. Secured salvage: {(pocketItem is not null ? pocketItem.Name : "None")}.";
                    handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, extractedAt, "KnockedOutReturn", msg));
                    AddJournalEntry(handler, world.Simulation.RaidId, extractedAt, "KnockedOutReturn",
                        "Hub",
                        $"{DisplayName(handler.Slot)} chassis recovered by medbay drones after " +
                        $"{cause}; secured salvage: {(pocketItem is not null ? pocketItem.Name : "None")}. " +
                        $"Raid {ShortRaidId(world.Simulation.RaidId)} closed for this Raider.",
                        $"hub:ko:{world.Simulation.RaidId}:{handler.Slot}");
                }
                else
                {
                    foreach (var item in handler.LastExtractedLoot)
                    {
                        highlights.Add($"Secured {item.Name} (Val: {item.Value})");
                    }
                    if (projection.RobotEncounter is not null)
                    {
                        highlights.Add($"Robot Encounter: {projection.RobotEncounter.Resolution} ({projection.RobotEncounter.Location})");
                    }
                    if (transfer.AutoSoldItems.Count > 0)
                    {
                        highlights.Add($"Stash overflow: Auto-sold {transfer.AutoSoldItems.Count} items for {transfer.OverflowCoinsGained} coins");
                    }
                    var debrief = $"{DisplayName(handler.Slot)} returned to Desperanza with {handler.LastExtractedLoot.Count} secured items (Val: {totalValue}). Paperwork awaiting Handler stamp.";
                    
                    var topItem = handler.LastExtractedLoot.OrderByDescending(i => i.Value).FirstOrDefault();
                    ItemAppraisalView? topAppraisal = null;
                    if (topItem is not null)
                    {
                        var rarity = catalog.TryGetItem(topItem.CatalogId, out var catItem) && catItem is not null ? catItem.Rarity : 1;
                        topAppraisal = narrativeGenerator.GenerateItemAppraisal(new ItemAppraisalContext(
                            CatalogId: topItem.CatalogId,
                            ItemName: topItem.Name,
                            ItemValue: topItem.Value,
                            Rarity: rarity,
                            Category: "Scrap",
                            ItemFlavor: topItem.Flavor,
                            RaiderName: DisplayName(handler.Slot)
                        ));
                        highlights.Add($"Appraisal: {topAppraisal.StrategicClassification} - \"{topAppraisal.Appraisal}\"");
                    }

                    var aarContext = new AarDebriefContext(
                        RaidId: world.Simulation.RaidId,
                        RaiderName: DisplayName(handler.Slot),
                        Outcome: "Extracted",
                        SecuredItemCount: handler.LastExtractedLoot.Count,
                        TotalValue: totalValue,
                        TopItem: topItem,
                        DamageTaken: damageTaken,
                        RobotEncounterResolution: robotRes,
                        FinalGreed: finalGreed,
                        JournalHighlights: highlights
                    );

                    var aarDebrief = narrativeGenerator.GenerateAarDebrief(aarContext);

                    handler.LastReturnSummary = new ReturnSummaryView(
                        world.Simulation.RaidId,
                        extractedAt,
                        handler.LastExtractedLoot.Count,
                        totalValue,
                        handler.LastExtractedLoot,
                        debrief,
                        highlights,
                        payoff,
                        aarDebrief,
                        topAppraisal,
                        "Extracted",
                        RaidResult: ProjectRaidResult(
                            world.Simulation.RaidId,
                            handler.PlayerId,
                            "Extracted",
                            handler.LastExtractedLoot,
                            settlementCreditsDelta,
                            null,
                            lostWeapon,
                            settledWeapon,
                            deployedShield,
                            shieldWearCenti,
                            shieldLost),
                        TerminalCondition: projection.MyHealth,
                        MaxCondition: projection.MyMaxHealth,
                        ThreadSummary: projection.ThreadSummary is null
                            ? null
                            : projection.ThreadSummary with
                            {
                                LootCount = handler.LastExtractedLoot.Count,
                                CurrentStage = "Extracted"
                            }
                    );

                    var raidIdForCallback = world.Simulation.RaidId;
                    _ = narrator.EnqueueEnrichmentAsync(new NarrativeEnrichmentRequest(
                        RaidId: raidIdForCallback,
                        RaiderId: handler.PlayerId,
                        EventSequence: privateEvents.Count(handler.PlayerId),
                        EventType: "AarDebrief",
                        EventPayload: aarContext,
                        OnGenerated: text => ApplyAarResult(handler, raidIdForCallback, new(text, "ArchivalLog"))
                    ) with { OnResult = result => ApplyAarResult(handler, raidIdForCallback, result) });
                    var msg = "I return to Desperanza. The Stash can reopen negotiations.";
                    handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, extractedAt, "ReturnedHome", msg));
                    var facts = $"{msg} Raid {ShortRaidId(world.Simulation.RaidId)} closed for this Raider.";
                    AddJournalEntry(handler, world.Simulation.RaidId, extractedAt, "ReturnedHome", "Hub",
                        $"{facts}\nRaider: {RaiderCommsContent.Line(
                            "ReturnedHome", null, handler.Events.Count, handler.PrimaryTrait.ToString())}",
                        $"hub:returned:{world.Simulation.RaidId}:{handler.Slot}");
                }

                if (transfer.AutoSoldItems.Count > 0)
                {
                    var overflowFacts =
                        $"Home Stash exceeded {HomeStash.MaxCapacity}-unit capacity. Auto-sold " +
                        $"{transfer.AutoSoldItems.Count} lowest-value items for " +
                        $"{transfer.OverflowCoinsGained} spendable coins.";
                    var overflowDiary =
                        $"I sold {transfer.AutoSoldItems.Count} Stash overflow items for " +
                        $"{transfer.OverflowCoinsGained} cr. The shelves call that breathing room.";
                    handler.Events.Add(new HandlerEventView(
                        handler.Events.Count + 1, extractedAt, "StashOverflow", overflowFacts));
                    AddJournalEntry(
                        handler,
                        world.Simulation.RaidId,
                        extractedAt,
                        "StashOverflow",
                        "Hub",
                        overflowDiary,
                        $"hub:overflow:{world.Simulation.RaidId}:{handler.Slot}");
                }

                if (!isKnockedOut)
                    PrepareForArrival(handler, paced: true);
                foreach (var weapon in settledItems.WeaponsToKeep)
                {
                    var text = Content.NarrationContent.Default.Format(
                        "hub.economy-found-weapon", weapon.Name);
                    RecordPreparationDecision(handler, extractedAt, "FoundWeapon",
                        $"found-weapon:{weapon.InstanceId}",
                        text,
                        rulesVersion: world.Simulation.EffectiveRulesVersion);
                }
            });
        }
    }

    private void TryCloseAutonomousWorld(DateTimeOffset at)
    {
        var activeRaidId = raids.ActiveAutonomousRaidId;
        if (activeRaidId is null || raids.Find(activeRaidId) is not { } world
            || !world.Simulation.Completed) return;
        InTransaction(() =>
        {
            var closedRaidId = activeRaidId;
            foreach (var handler in handlers.All().Where(handler =>
                         handler.CurrentRaidId == closedRaidId))
            {
                handler.DiaryPacing?.ReleasePendingPriority(
                    at, world.Simulation.PacingWorldSeed);
                SyncRaidEventsToHandlerJournal(handler, world.Simulation);
                handler.CurrentRaidId = null;
                var msg = "I watch the raid close behind me. Desperanza reopens its paperwork.";
                handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, at, "RaidWorldClosed", msg));
                AddJournalEntry(handler, closedRaidId, at, "RaidWorldClosed", "Hub", msg, $"hub:closed:{closedRaidId}:{handler.Slot}");
            }
            raids.Remove(closedRaidId);
            raids.ActiveAutonomousRaidId = null;
        });
    }

    private void PrepareForArrival(HandlerState handler, bool paced = false)
    {
        if (!CanParticipateAutonomously(handler)
            || handler.PreparationCompletedVisit == handler.HomeVisit)
            return;

        if (handler.PreparationStartedVisit == handler.HomeVisit
            && (handler.PendingErrands.Count == 0 || handler.PendingErrands[0].Paced))
            return;

        InTransaction(() => PrepareForArrivalCore(handler, paced));
    }

    private void PrepareForArrivalCore(HandlerState handler, bool paced)
    {
        if (handler.PreparationStartedVisit != handler.HomeVisit)
        {
            var arrivedAt = handler.HomeArrivedAt
                ?? throw new InvalidOperationException("A home visit must have an arrival time before preparation.");
            beforeAutonomousEconomyDecision?.Invoke(
                handler.AccessToken, handler.Slot, handler.PlayerId, handler.HomeVisit, arrivedAt);
            handler.PreparationStartedVisit = handler.HomeVisit;
            afterPreparationVisitWrite?.Invoke(PreparationVisitWriteStep.Started);
            handler.LatestPreparationDecisions.Clear();
            handler.PendingErrands.Clear();
            handler.HubErrandLabel = null;
            var reserveShiftPercent = ApplyPendingEconomyNudge(handler, arrivedAt);
            NormalizeAndLiquidateOverflow(
                handler,
                arrivedAt,
                $"preparation:{handler.HomeVisit}");
            ScheduleArrivalErrands(handler, paced && !fastPacing, reserveShiftPercent);
        }

        if (handler.PendingErrands.Count > 0 && !handler.PendingErrands[0].Paced)
        {
            CommitDueErrands(handler, DateTimeOffset.MaxValue);
            afterPreparationVisitWrite?.Invoke(PreparationVisitWriteStep.ErrandsCommitted);
        }
    }

    private RaiderPreparationPlan DecidePreparation(
        HandlerState handler,
        DateTimeOffset at,
        int? reserveFloorOverride = null,
        IReadOnlyDictionary<string, int>? availableStock = null,
        int reserveShiftPercent = 0)
    {
        var currentStaging = handler.StagedSupplies.Select(entry =>
        {
            var definition = Domain.ShopCatalog.Supplies.FirstOrDefault(supply =>
                supply.Id.Equals(entry.Key, StringComparison.OrdinalIgnoreCase));
            return new StagedSupplyItem(entry.Key, definition?.Name ?? entry.Key,
                definition?.Category ?? "Consumable", entry.Value);
        }).Where(item => item.Quantity > 0).ToArray();
        return RaiderEconomyPolicy.Decide(
            handler.PlayerId,
            handler.HomeVisit,
            handler.TraitSeed,
            at,
            handler.Coins,
            handler.Stash.Items,
            handler.OwnedWeapons,
            handler.EquippedWeaponInstanceId,
            handler.SupplyStock,
            currentStaging,
            catalog,
            Domain.ShopCatalog.Weapons,
            Domain.ShopCatalog.Supplies,
            availableStock ?? TraderStockAt(at).AvailableQuantities,
            reserveFloorOverride,
            handler.Shield,
            reserveShiftPercent);
    }

    private int ApplyPendingEconomyNudge(HandlerState handler, DateTimeOffset at)
    {
        if (handler.PendingEconomyNudge is not { } pending)
            return 0;

        handler.PendingEconomyNudge = null;
        var shift = pending.ActionType == "Spend"
            ? -EconomyNudgeReserveShiftPercent
            : EconomyNudgeReserveShiftPercent;
        RecordEconomyNudgeOutcome(handler, pending, "applied", at, null);
        return shift;
    }

    private void ExpirePendingEconomyNudge(HandlerState handler, string raidId, DateTimeOffset at)
    {
        if (handler.PendingEconomyNudge is not { } pending)
            return;

        handler.PendingEconomyNudge = null;
        var refundedSignal = Math.Min(
            EconomyNudgeSignalCost,
            handler.SignalMax - handler.SignalCurrent);
        Balance(handler).CreditFreeSignal(refundedSignal);
        RecordEconomyNudgeOutcome(
            handler, pending, "expired: no decision before raid", at, raidId, refundedSignal);
    }

    private void RecordEconomyNudgeOutcome(
        HandlerState handler,
        PendingEconomyNudge pending,
        string outcome,
        DateTimeOffset at,
        string? raidId,
        int refundedSignal = 0)
    {
        var message = outcome switch
        {
            "applied" => $"{pending.ActionType} nudge applied to this economy pass: reserve shifted {(pending.ActionType == "Spend" ? -EconomyNudgeReserveShiftPercent : EconomyNudgeReserveShiftPercent)} percentage points.",
            "expired: no decision before raid" =>
                $"expired: no decision before raid. Refunded {refundedSignal} Signal.",
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown economy nudge outcome.")
        };
        handler.EconomyNudgeOutcomes.Add(new EconomyNudgeTelemetry(
            pending.CommandId, pending.ActionType, outcome, at));
        handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, at, "HandlerSupportAction", message));
        var diaryText = outcome switch
        {
            "expired: no decision before raid" =>
                NarrationContent.Default.Format("diary.handler-economy-expired"),
            "applied" => pending.ActionType switch
            {
                "Spend" or "Save" => RaiderCommsContent.HandlerLine(
                    pending.ActionType, handler.Events.Count),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(pending), pending.ActionType, "Unknown economy nudge action.")
            },
            _ => throw new ArgumentOutOfRangeException(
                nameof(outcome), outcome, "Unknown economy nudge outcome.")
        };
        AddJournalEntry(handler, raidId, at, "HandlerSupportAction", "Support", diaryText,
            $"hub:economy-nudge:{pending.CommandId}:{outcome}",
            factsText: message,
            correlationId: pending.CommandId,
            actionType: pending.ActionType,
            receiptOutcome: outcome == "applied" ? "applied" : "expired");
    }

    private void CommitShieldDecision(HandlerState handler, DateTimeOffset at, ShieldPreparationPlan decision)
    {
        if (decision.Action == ShieldPlanAction.None || handler.ShieldDecisionVisit == handler.HomeVisit)
            return;
        handler.ShieldDecisionVisit = handler.HomeVisit;
        var current = handler.Shield;
        if (decision.Action == ShieldPlanAction.DeployUnshielded)
        {
            if (current.HasShield)
                throw new InvalidOperationException("A shielded Raider cannot be planned to deploy unshielded.");
            var light = Domain.ShopCatalog.GetShield(ShieldTier.Light);
            if (RecordPreparationDecision(handler, at, "PreparationShieldUnaffordable", "shield:unshielded",
                    Content.NarrationContent.Default.Format("hub.economy-shield-unaffordable",
                        light.Value - handler.Coins, light.Name)))
                handler.Stats.RecordEconomy(e => e with { UnshieldedDeployDecisions = e.UnshieldedDeployDecisions + 1 });
            return;
        }

        if (decision.Cost < 0 || handler.Coins < decision.Cost)
            throw new InvalidOperationException(
                $"Shield {decision.Action} failed coordinator validation: coins {handler.Coins}, cost {decision.Cost}.");
        var definition = Domain.ShopCatalog.GetShield(decision.Tier);
        switch (decision.Action)
        {
            case ShieldPlanAction.Buy or ShieldPlanAction.EmergencyBuy or ShieldPlanAction.Upgrade:
            {
                if (decision.Tier <= current.Tier || decision.Cost != definition.Value)
                    throw new InvalidOperationException(
                        $"Shield {decision.Action} to {decision.Tier} is not valid from {current.Tier}.");
                var action = $"shield:buy:{decision.Tier}";
                handler.Coins -= decision.Cost;
                handler.Shield = new ShieldLoadout(decision.Tier, ShieldRules.MaxDurabilityCenti);
                var text = decision.Action switch
                {
                    ShieldPlanAction.Upgrade => Content.NarrationContent.Default.Format("hub.economy-shield-upgraded",
                        definition.Name, definition.Color, decision.Cost, Domain.ShopCatalog.GetShield(current.Tier).Name, handler.Coins),
                    ShieldPlanAction.EmergencyBuy => Content.NarrationContent.Default.Format("hub.economy-shield-emergency",
                        definition.Name, decision.Cost),
                    _ => Content.NarrationContent.Default.Format("hub.economy-shield-bought",
                        definition.Name, definition.Color, decision.Cost)
                };
                RecordPreparationDecision(handler, at, "PreparationShieldPurchase", action, text);
                handler.Stats.RecordEconomy(e => e with
                {
                    LightShieldsBought = e.LightShieldsBought + (decision.Tier == ShieldTier.Light ? 1 : 0),
                    MediumShieldsBought = e.MediumShieldsBought + (decision.Tier == ShieldTier.Medium ? 1 : 0),
                    HeavyShieldsBought = e.HeavyShieldsBought + (decision.Tier == ShieldTier.Heavy ? 1 : 0),
                    EmergencyShieldsBought = e.EmergencyShieldsBought + (decision.Action == ShieldPlanAction.EmergencyBuy ? 1 : 0),
                    ShieldUpgrades = e.ShieldUpgrades + (decision.Action == ShieldPlanAction.Upgrade ? 1 : 0),
                    CoinsOnShields = e.CoinsOnShields + decision.Cost
                });
                break;
            }
            case ShieldPlanAction.Repair:
            {
                if (decision.Tier != current.Tier || decision.RepairPoints <= 0
                    || decision.Cost != ShieldRules.RepairCost(definition.Value, decision.RepairPoints)
                    || decision.DurabilityCentiAfter != ShieldRules.ApplyRepair(current.DurabilityCenti, decision.RepairPoints))
                    throw new InvalidOperationException("Shield repair failed coordinator validation.");
                handler.Coins -= decision.Cost;
                handler.Shield = current with { DurabilityCenti = decision.DurabilityCentiAfter };
                RecordPreparationDecision(handler, at, "PreparationShieldRepair", "shield:repair",
                    Content.NarrationContent.Default.Format("hub.economy-shield-repaired",
                        definition.Name, decision.RepairPoints, decision.Cost,
                        (decision.DurabilityCentiAfter / 100.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                        handler.Coins));
                handler.Stats.RecordEconomy(e => e with
                {
                    ShieldRepairs = e.ShieldRepairs + 1,
                    CoinsOnShieldRepairs = e.CoinsOnShieldRepairs + decision.Cost,
                    ShieldPointsRepaired = e.ShieldPointsRepaired + decision.RepairPoints
                });
                break;
            }
            default:
                throw new InvalidOperationException($"Unsupported shield action {decision.Action}.");
        }
    }

    private TraderCycleStock TraderStockAt(DateTimeOffset at)
    {
        var cycleIndex = traderStockGenerator.CycleIndexAt(at);
        var stock = traderStocks.Find(cycleIndex);
        if (stock is not null) return stock;
        stock = new TraderCycleStock(traderStockGenerator.Generate(
            at, Domain.ShopCatalog.Weapons, Domain.ShopCatalog.Supplies));
        traderStocks.Add(cycleIndex, stock);
        return stock;
    }

    private static bool CanBuyWeapon(
        HandlerState handler,
        TraderCycleStock stock,
        string catalogId,
        int reserveFloor) =>
        Domain.ShopCatalog.TryGetWeapon(catalogId, out var definition)
        && definition is not null
        && definition.Value > 0
        && stock.Remaining(catalogId) > 0
        && handler.Coins >= definition.Value
        && handler.Coins - definition.Value >= reserveFloor;

    private static bool CanBuySupply(
        HandlerState handler,
        TraderCycleStock stock,
        string catalogId,
        int reserveFloor) =>
        Domain.ShopCatalog.TryGetSupply(catalogId, out var definition)
        && definition is not null
        && stock.Remaining(catalogId) > 0
        && handler.Coins >= definition.Value
        && handler.Coins - definition.Value >= reserveFloor;

    private void EnsureTeaKettleFallback(HandlerState handler, DateTimeOffset at)
    {
        if (RaiderEconomyPolicy.BestUsableWeapon(handler.OwnedWeapons, Domain.ShopCatalog.Weapons) is not null)
            return;
        var fallbackId = RaiderEconomyPolicy.CreateWeaponInstanceId(
            handler.PlayerId, handler.HomeVisit, "tea_kettle", "fallback");
        if (!handler.OwnedWeapons.Any(weapon => weapon.InstanceId == fallbackId))
        {
            handler.OwnedWeapons.Add(Domain.ShopCatalog.CreateWeaponInstance(
                Domain.ShopCatalog.GetStarterWeapon(), fallbackId));
            handler.Stats.RecordEconomy(e => e with { LoanerKettles = e.LoanerKettles + 1 });
        }
        var usableFallbackId = handler.OwnedWeapons.Any(weapon =>
            weapon.InstanceId == fallbackId && weapon.CurrentDurability > 0)
            ? fallbackId
            : null;
        NormalizeAndLiquidateOverflow(
            handler, at, $"fallback:{handler.HomeVisit}:{fallbackId}", usableFallbackId);
        RecordPreparationDecision(handler, at, "PreparationWeaponFallback", "fallback",
            "I accept a free Tea Kettle. Hatch Authority calls it an emotional-support appliance.");
    }

    private void NormalizeAndLiquidateOverflow(
        HandlerState handler,
        DateTimeOffset at,
        string transactionId,
        string? neededFallbackInstanceId = null,
        string? raidId = null,
        string? rulesVersion = null)
    {
        var result = WeaponInventoryCap.Normalize(
            handler.OwnedWeapons,
            handler.EquippedWeaponInstanceId,
            neededFallbackInstanceId,
            Domain.ShopCatalog.Weapons);
        if (result.LiquidatedWeapons.Count == 0)
        {
            handler.OwnedWeapons.Clear();
            handler.OwnedWeapons.AddRange(result.RetainedWeapons);
            return;
        }

        var totalCoins = result.LiquidatedWeapons.Aggregate(
            0,
            (total, item) => checked(total + item.CoinsReceived));
        var coinsAfter = checked(handler.Coins + totalCoins);
        var economyAfter = handler.Stats.Economy with
        {
            WeaponInstancesLiquidated = checked(
                handler.Stats.Economy.WeaponInstancesLiquidated + result.LiquidatedWeapons.Count),
            CoinsFromWeaponLiquidations = checked(
                handler.Stats.Economy.CoinsFromWeaponLiquidations + totalCoins)
        };
        var raiderTransactionId = $"{transactionId}:{handler.PlayerId}";
        var sourceEventIds = result.LiquidatedWeapons.Select(item =>
            $"hub:weapon-liquidation:{transactionId}:{item.Weapon.InstanceId}").ToArray();
        var ledgerEventIds = sourceEventIds
            .Select(sourceEventId => $"{handler.PlayerId}:{sourceEventId}")
            .ToArray();
        if (ledgerEventIds.Any(entryId => ledger.Contains(handler.PlayerId, entryId)))
            throw new InvalidOperationException($"Weapon liquidation transaction '{transactionId}' was already recorded.");

        handler.OwnedWeapons.Clear();
        handler.OwnedWeapons.AddRange(result.RetainedWeapons);
        handler.Coins = coinsAfter;
        handler.Stats.RecordEconomy(_ => economyAfter);

        foreach (var (liquidation, eventIds) in result.LiquidatedWeapons.Zip(sourceEventIds.Zip(ledgerEventIds)))
        {
            var (sourceEventId, ledgerEventId) = eventIds;
            var weapon = liquidation.Weapon;
            var text = Content.NarrationContent.Default.Format(
                "hub.economy-weapon-liquidated",
                weapon.Name,
                liquidation.CoinsReceived);
            var receipt =
                $"{weapon.Name} ({weapon.CurrentDurability}/{weapon.MaxDurability} Condition) " +
                $"was liquidated from owned overflow at " +
                $"{WeaponInventoryCap.SellBackPermille / 10}% of catalog value " +
                $"{liquidation.CatalogValue} for {liquidation.CoinsReceived} coins. " +
                $"Owned stock: {handler.OwnedWeapons.Count}; balance: {handler.Coins}.";
            if (!ledger.TryAppend(new DomainLedgerEntry(
                    ledgerEventId,
                    handler.PlayerId,
                    $"account:{handler.PlayerId}",
                    raiderTransactionId,
                    "WeaponLiquidated",
                    at,
                    ItemInstanceId: weapon.InstanceId,
                    RulesVersion: rulesVersion ??
                        RaidSimulation.RulesVersionFor(
                            balanceExperimentArm,
                            lifeOptions))))
                throw new InvalidOperationException($"Weapon liquidation event '{sourceEventId}' is duplicated.");
            handler.Events.Add(new HandlerEventView(
                handler.Events.Count + 1, at, "WeaponLiquidated", receipt));
            handler.LatestPreparationDecisions.Add(
                new PreparationDecisionView(at, "WeaponLiquidated", receipt));
            AddJournalEntry(
                handler,
                raidId,
                at,
                "WeaponLiquidated",
                "Hub",
                text,
                sourceEventId,
                location: "Desperanza",
                itemName: weapon.Name,
                itemValue: liquidation.CoinsReceived,
                itemInstanceId: weapon.InstanceId,
                reason: $"catalog-value:{liquidation.CatalogValue}");
        }
    }

    private void RecordUnavailablePurchase(
        HandlerState handler,
        DateTimeOffset at,
        string catalogId,
        bool soldOut,
        string? action = null)
    {
        var name = Domain.ShopCatalog.TryGetWeapon(catalogId, out var weapon) && weapon is not null
            ? weapon.Name
            : Domain.ShopCatalog.TryGetSupply(catalogId, out var supply) && supply is not null
                ? supply.Name
                : catalogId;
        if (soldOut)
        {
            var text = Content.NarrationContent.Default.Format("hub.economy-sold-out", name);
            RecordPreparationDecision(handler, at, "PreparationPurchaseUnavailable",
                action ?? $"unavailable:{catalogId}", text);
        }
    }

    private void RecordSubstitutePurchase(
        HandlerState handler,
        DateTimeOffset at,
        string requestedCatalogId,
        string purchasedCatalogId,
        string desk)
    {
        var requestedName = CatalogItemName(requestedCatalogId);
        var purchasedName = CatalogItemName(purchasedCatalogId);
        var text = Content.NarrationContent.Default.Format(
            "hub.economy-substitute", requestedName, purchasedName, desk);
        RecordPreparationDecision(handler, at, "PreparationPurchaseSubstitute",
            $"substitute:{requestedCatalogId}:{purchasedCatalogId}", text);
    }

    private static string CatalogItemName(string catalogId) =>
        Domain.ShopCatalog.TryGetWeapon(catalogId, out var weapon) && weapon is not null
            ? weapon.Name
            : Domain.ShopCatalog.TryGetSupply(catalogId, out var supply) && supply is not null
                ? supply.Name
                : catalogId;

    private void ScheduleArrivalErrands(
        HandlerState handler,
        bool paced,
        int reserveShiftPercent = 0,
        RaiderPreparationPlan? planOverride = null,
        IReadOnlyList<PreparationErrandDurableState>? restoredPending = null,
        bool recordPlanningDiagnostics = true)
    {
        var arrivedAt = handler.HomeArrivedAt
            ?? throw new InvalidOperationException("A home visit must have an arrival time before preparation.");
        var plan = planOverride
            ?? DecidePreparation(handler, arrivedAt, reserveShiftPercent: reserveShiftPercent);
        if (recordPlanningDiagnostics && plan.RepairSkippedUnaffordable)
            handler.Stats.RecordEconomy(e => e with { FailedRepairs = e.FailedRepairs + 1 });
        handler.PreparationPlan = plan;
        handler.PreparationReserveShiftPercent = reserveShiftPercent;
        handler.PreparationPaced = paced;
        afterPreparationVisitWrite?.Invoke(PreparationVisitWriteStep.PlanStored);

        var stops = new List<(string Label, Action<DateTimeOffset> Commit)>();

        if (plan.ItemInstanceIdsToSell.Count > 0)
        {
            var chunkCount = Math.Min(SaleDesks.Length, plan.ItemInstanceIdsToSell.Count);
            var chunkSize = (plan.ItemInstanceIdsToSell.Count + chunkCount - 1) / chunkCount;
            var chunks = plan.ItemInstanceIdsToSell.Chunk(chunkSize).ToArray();
            for (var index = 0; index < chunks.Length; index++)
            {
                var chunk = chunks[index];
                var desk = SaleDesks[index];
                var action = chunks.Length == 1 ? "sale" : $"sale:{index}";
                stops.Add(($"Selling salvage at the {desk}", at =>
                {
                    var sale = handler.Stash.SellByInstanceIds(chunk);
                    handler.Coins = checked(handler.Coins + sale.CoinsGained);
                    handler.Stats.RecordEconomy(e => e with
                    {
                        ItemsSold = e.ItemsSold + sale.SoldItems.Count,
                        CoinsFromSales = e.CoinsFromSales + sale.CoinsGained
                    });
                    var receipt =
                        $"Sold {sale.SoldItems.Count} Home Stash items at the {desk} for " +
                        $"{sale.CoinsGained} coins. Balance: {handler.Coins}.";
                    var diaryText =
                        $"I sold {sale.SoldItems.Count} Stash items at {desk} for " +
                        $"{sale.CoinsGained} cr. The desk called the dust collectible.";
                    RecordPreparationDecision(
                        handler, at, "PreparationSale", action, receipt, diaryText);
                }));
            }
        }

        if (plan.WeaponInstanceIdToRepair is { } repairId)
        {
            stops.Add(("At the Gear Weirdos repair bench", at =>
            {
                var index = handler.OwnedWeapons.FindIndex(weapon => weapon.InstanceId == repairId);
                if (index < 0)
                    throw new InvalidOperationException("Preparation selected a weapon the Raider does not own.");
                var weapon = handler.OwnedWeapons[index];
                if (weapon.CurrentDurability >= weapon.MaxDurability
                    || handler.Coins < weapon.RepairCost
                    || handler.Coins - weapon.RepairCost < plan.RepairReserveFloor)
                    throw new InvalidOperationException(
                        $"Preparation repair failed coordinator validation for {weapon.CatalogId}: " +
                        $"durability {weapon.CurrentDurability}/{weapon.MaxDurability}, " +
                        $"coins {handler.Coins}, repair cost {weapon.RepairCost}, reserve {plan.RepairReserveFloor}.");
                handler.Coins -= weapon.RepairCost;
                var repaired = weapon with { CurrentDurability = weapon.MaxDurability };
                handler.OwnedWeapons[index] = repaired;
                handler.Stats.RecordEconomy(e => e with
                {
                    Repairs = e.Repairs + 1,
                    CoinsOnRepairs = e.CoinsOnRepairs + weapon.RepairCost
                });
                RecordPreparationDecision(handler, at, "PreparationRepair", $"repair:{repairId}",
                    $"I repaired {repaired.Name} for {weapon.RepairCost} cr. Gear Weirdos called the old dents folklore.");
            }));
        }

        if (plan.WeaponCatalogIdToBuy is { } weaponCatalogId
            && plan.WeaponInstanceIdToBuy is not null)
        {
            stops.Add(("Browsing the Gear Weirdos weapon counter", at =>
            {
                CommitEarlierPriorityTraderErrands(handler, at);
                var stock = TraderStockAt(at);
                var selectedId = CanBuyWeapon(handler, stock, weaponCatalogId, plan.ReserveFloor)
                    ? weaponCatalogId
                    : DecidePreparation(handler, at, plan.ReserveFloor, stock.AvailableQuantities,
                        reserveShiftPercent)
                        .WeaponCatalogIdToBuy;
                if (selectedId is null
                    || !CanBuyWeapon(handler, stock, selectedId, plan.ReserveFloor))
                {
                    handler.Stats.RecordEconomy(e => e with
                    {
                        FailedWeaponPurchases = e.FailedWeaponPurchases + 1
                    });
                    RecordUnavailablePurchase(handler, at, weaponCatalogId,
                        stock.Remaining(weaponCatalogId) == 0);
                    EnsureTeaKettleFallback(handler, at);
                    return;
                }

                var definition = Domain.ShopCatalog.Weapons.Single(weapon =>
                    weapon.Id.Equals(selectedId, StringComparison.OrdinalIgnoreCase));
                var purchased = Domain.ShopCatalog.CreateWeaponInstance(definition,
                    RaiderEconomyPolicy.CreateWeaponInstanceId(handler.PlayerId, handler.HomeVisit, selectedId));
                if (!stock.TryBuy(selectedId, 1))
                    throw new InvalidOperationException("Trader weapon stock changed during a serialized purchase.");
                handler.Coins -= definition.Value;
                handler.OwnedWeapons.Add(purchased);
                NormalizeAndLiquidateOverflow(
                    handler, at, $"purchase:{handler.HomeVisit}:{purchased.InstanceId}");
                handler.Stats.RecordEconomy(e => e with
                {
                    WeaponsBought = e.WeaponsBought + 1,
                    CoinsOnWeapons = e.CoinsOnWeapons + definition.Value
                });
                RecordPreparationDecision(handler, at, "PreparationWeaponPurchase", $"weapon:{selectedId}",
                    $"I bought {purchased.Name} for {definition.Value} cr. The counter called it an investment in louder opinions.");
                if (!selectedId.Equals(weaponCatalogId, StringComparison.OrdinalIgnoreCase))
                    RecordSubstitutePurchase(handler, at, weaponCatalogId, selectedId, "Gear Weirdos");
            }));
        }

        if (plan.CreateTeaKettleFallback)
        {
            stops.Add(("At the Hatch Authority loaner desk", at =>
            {
                EnsureTeaKettleFallback(handler, at);
            }));
        }

        if (plan.WeaponInstanceIdToEquip is { } equipId)
        {
            stops.Add(("Checking gear at the locker", at =>
            {
                var equipped = RaiderEconomyPolicy.BestUsableWeapon(
                    handler.OwnedWeapons, Domain.ShopCatalog.Weapons)
                    ?? throw new InvalidOperationException("Preparation has no usable owned weapon after fallback.");
                handler.EquippedWeaponInstanceId = equipped.InstanceId;
                RecordPreparationDecision(handler, at, "PreparationWeaponEquipped", $"equip:{equipped.InstanceId}",
                    $"I equipped {equipped.Name}. We agreed to blame the wind first.");
            }));
        }

        if (plan.Shield is { Action: not ShieldPlanAction.None })
        {
            stops.Add(("At the Gear Weirdos shield desk", at =>
            {
                // Standing offers are unlimited, so re-deciding against current coins is deterministic and never touches cycle stock.
                var decision = RaiderEconomyPolicy.DecideShield(plan.PrimaryTrait, handler.Coins, plan.ReserveFloor, handler.Shield);
                CommitShieldDecision(handler, at, decision);
                // Diagnostic: emergency shield actions may legally dip below the trait reserve.
                if (decision.Action is not ShieldPlanAction.None and not ShieldPlanAction.DeployUnshielded
                    && handler.Coins < plan.ReserveFloor)
                    handler.Stats.RecordEconomy(e => e with { ReserveViolations = e.ReserveViolations + 1 });
            }));
        }

        foreach (var (purchase, purchaseIndex) in plan.SupplyPurchases.Select((purchase, index) => (purchase, index)))
        {
            if (!Domain.ShopCatalog.TryGetSupply(purchase.CatalogId, out var definition) || definition is null
                || purchase.Quantity <= 0)
                throw new InvalidOperationException("Preparation selected an invalid supply purchase.");
            var desk = SupplyDesk(definition.Category);
            stops.Add(($"Shopping at the {desk}", at =>
            {
                CommitEarlierPriorityTraderErrands(handler, at);
                var stock = TraderStockAt(at);
                var acquired = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (var unit = 0; unit < purchase.Quantity; unit++)
                {
                    var selectedId = CanBuySupply(handler, stock, purchase.CatalogId, plan.ReserveFloor)
                        ? purchase.CatalogId
                        : DecidePreparation(handler, at, plan.ReserveFloor, stock.AvailableQuantities,
                            reserveShiftPercent)
                            .SupplyPurchases.FirstOrDefault()?.CatalogId;
                    if (selectedId is null || !CanBuySupply(handler, stock, selectedId, plan.ReserveFloor))
                        break;

                    var selected = Domain.ShopCatalog.Supplies.Single(supply =>
                        supply.Id.Equals(selectedId, StringComparison.OrdinalIgnoreCase));
                    if (!stock.TryBuy(selectedId, 1))
                        throw new InvalidOperationException("Trader supply stock changed during a serialized purchase.");
                    handler.Coins -= selected.Value;
                    handler.SupplyStock[selected.Id] = checked(
                        handler.SupplyStock.GetValueOrDefault(selected.Id) + 1);
                    acquired[selected.Id] = acquired.GetValueOrDefault(selected.Id) + 1;
                    handler.Stats.RecordEconomy(e => e with
                    {
                        SuppliesBought = e.SuppliesBought + 1,
                        CoinsOnSupplies = e.CoinsOnSupplies + selected.Value
                    });
                    if (!selectedId.Equals(purchase.CatalogId, StringComparison.OrdinalIgnoreCase))
                        RecordSubstitutePurchase(handler, at, purchase.CatalogId, selectedId, desk);
                }

                foreach (var (catalogId, quantity) in acquired)
                {
                    var bought = Domain.ShopCatalog.Supplies.Single(supply =>
                        supply.Id.Equals(catalogId, StringComparison.OrdinalIgnoreCase));
                    var totalCost = checked(bought.Value * quantity);
                    RecordPreparationDecision(handler, at, "PreparationSupplyPurchase",
                        $"supply:{purchaseIndex}:{catalogId}",
                        $"I bought {quantity}x {bought.Name} for {totalCost} cr. The packaging promises to be nearby when things go wrong.");
                }
                var purchasedCount = acquired.Values.Sum();
                if (purchasedCount < purchase.Quantity)
                {
                    handler.Stats.RecordEconomy(e => e with
                    {
                        FailedSupplyPurchases = e.FailedSupplyPurchases + (purchase.Quantity - purchasedCount)
                    });
                    RecordUnavailablePurchase(handler, at, purchase.CatalogId,
                        stock.Remaining(purchase.CatalogId) == 0,
                        $"supply:{purchaseIndex}");
                }
                if (handler.Coins < plan.ReserveFloor)
                    handler.Stats.RecordEconomy(e => e with { ReserveViolations = e.ReserveViolations + 1 });
            }));
        }

        if (plan.UpdateStagedSupplies || plan.SupplyPurchases.Count > 0)
        {
            stops.Add(("Packing supplies at the Field Depot Counter", at =>
            {
                var actualStaging = DecidePreparation(handler, at, plan.ReserveFloor,
                    new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase), reserveShiftPercent);
                var medicalCount = 0;
                var rechargerCount = 0;
                foreach (var item in actualStaging.StagedSupplies)
                {
                    if (item.Quantity <= 0
                        || !Domain.ShopCatalog.TryGetSupply(item.CatalogId, out var definition)
                        || definition is null
                        || handler.SupplyStock.GetValueOrDefault(definition.Id) < item.Quantity)
                        throw new InvalidOperationException("Preparation staging failed coordinator validation.");
                    if (definition.Category == "Medical")
                        medicalCount += item.Quantity;
                    else if (definition.Category == "ShieldRecharger")
                        rechargerCount += item.Quantity;
                }
                if (medicalCount > ShopCatalog.MaxStagedMedicalCount
                    || rechargerCount > ShopCatalog.MaxStagedRechargerCount)
                    throw new InvalidOperationException("Preparation staging exceeded a category limit.");

                handler.StagedSupplies.Clear();
                foreach (var item in actualStaging.StagedSupplies)
                    handler.StagedSupplies[item.CatalogId] = item.Quantity;
                RecordPreparationDecision(handler, at, "PreparationSuppliesStaged", "stage",
                    $"I staged my field supplies. The Backpack has not approved their seating.");
            }));
        }

        stops.Add(("Wrapping up errands", at =>
        {
            RecordPreparationDecision(handler, at, "PreparationReady", "ready",
                $"I am ready in Desperanza. My {plan.PrimaryTrait} plan includes exits and plausible blame.");
            handler.PreparationCompletedVisit = handler.HomeVisit;
        }));

        if (!paced)
        {
            var scheduled = stops.Select((stop, index) =>
                new PreparationErrand(
                    $"stop:{index}", arrivedAt, stop.Label, stop.Commit,
                    Paced: false, Optional: false)).ToList();
            RestorePendingErrands(handler, scheduled, restoredPending);
            afterPreparationVisitWrite?.Invoke(PreparationVisitWriteStep.ErrandsStored);
            return;
        }

        var recoverAt = arrivedAt + ErrandRecovery;
        var restIndex = (int)(StableHash($"{handler.Slot}:{handler.HomeVisit}:rest") % 2);
        var restPool = restIndex == 0 ? "hub.errand-rest-canteen" : "hub.errand-rest-outpost";
        var restPlace = restIndex == 0 ? "Last Call Canteen" : "Hatch Outpost";
        var budget = HomeInterval - ErrandRecovery - ErrandRestMargin;
        var stopDuration = TimeSpan.FromTicks(Math.Min(ErrandStopDuration.Ticks, budget.Ticks / (stops.Count + 1)));

        var scheduledErrands = new List<PreparationErrand>
        {
            new("recover", recoverAt, "Collecting themselves after the raid", at =>
            {
                var lines = Content.NarrationContent.Default.Pool("hub.errand-recover");
                RecordPreparationDecision(handler, at, "PreparationRecover", "recover",
                    lines[handler.HomeVisit % lines.Count]);
            }, Paced: true, Optional: false)
        };
        for (var index = 0; index < stops.Count; index++)
        {
            scheduledErrands.Add(new PreparationErrand(
                $"stop:{index}", recoverAt + stopDuration * (index + 1),
                stops[index].Label, stops[index].Commit, Paced: true, Optional: false));
        }
        var restAt = recoverAt + stopDuration * (stops.Count + 1);
        scheduledErrands.Add(new PreparationErrand(
            "rest", restAt, $"Resting at the {restPlace}", at =>
            {
                var lines = Content.NarrationContent.Default.Pool(restPool);
                RecordPreparationDecision(handler, at, "PreparationRest", "rest",
                    lines[handler.HomeVisit % lines.Count]);
            }, Paced: true, Optional: true));
        RestorePendingErrands(handler, scheduledErrands, restoredPending);
        afterPreparationVisitWrite?.Invoke(PreparationVisitWriteStep.ErrandsStored);
        handler.NextHubActivityAt = restAt + HubActivityInterval;
    }

    private static void RestorePendingErrands(
        HandlerState handler,
        IReadOnlyList<PreparationErrand> scheduled,
        IReadOnlyList<PreparationErrandDurableState>? restored)
    {
        handler.PendingErrands.Clear();
        if (restored is null)
        {
            handler.PendingErrands.AddRange(scheduled);
            return;
        }
        var byKey = scheduled.ToDictionary(errand => errand.Key, StringComparer.Ordinal);
        foreach (var snapshot in restored)
        {
            if (!byKey.TryGetValue(snapshot.Key, out var template))
                throw new InvalidOperationException(
                    $"Durable preparation errand '{snapshot.Key}' cannot be restored.");
            handler.PendingErrands.Add(template with
            {
                DueAt = snapshot.DueAt,
                Label = snapshot.Label,
                Paced = snapshot.Paced,
                Optional = snapshot.Optional
            });
        }
    }

    private void CommitDueErrands(HandlerState handler, DateTimeOffset upTo)
    {
        while (handler.PendingErrands.Count > 0 && handler.PendingErrands[0].DueAt <= upTo)
        {
            var errand = handler.PendingErrands[0];
            handler.PendingErrands.RemoveAt(0);
            errand.Commit(errand.DueAt);
            handler.HubErrandLabel = errand.Paced ? errand.Label : null;
        }
    }

    private void CommitEarlierPriorityTraderErrands(HandlerState current, DateTimeOffset at)
    {
        if (committingPriorityPredecessors)
            return;
        committingPriorityPredecessors = true;
        try
        {
            foreach (var earlier in handlers.All()
                .Where(handler => handler != current
                    && handler.IsHome
                    && CanParticipateAutonomously(handler)
                    && handler.HomeArrivedAt <= current.HomeArrivedAt
                    && (handler.HomeArrivedAt < current.HomeArrivedAt
                        || string.CompareOrdinal(handler.PlayerId, current.PlayerId) < 0)
                    && handler.PendingErrands.Any(IsTraderPurchaseErrand))
                .OrderBy(handler => handler.HomeArrivedAt)
                .ThenBy(handler => handler.PlayerId, StringComparer.Ordinal))
            {
                while (earlier.PendingErrands.Count > 0 && !earlier.PendingErrands[0].Optional)
                {
                    var errand = earlier.PendingErrands[0];
                    earlier.PendingErrands.RemoveAt(0);
                    errand.Commit(at);
                    earlier.HubErrandLabel = errand.Paced ? errand.Label : null;
                }
            }
        }
        finally
        {
            committingPriorityPredecessors = false;
        }
    }

    private static bool IsTraderPurchaseErrand(PreparationErrand errand) =>
        errand.Label == "Browsing the Gear Weirdos weapon counter"
        || errand.Label.StartsWith("Shopping at the ", StringComparison.Ordinal);

    private void HurryRemainingErrands(HandlerState handler, DateTimeOffset at)
    {
        handler.PendingErrands.RemoveAll(errand => errand.Optional);
        while (handler.PendingErrands.Count > 0)
        {
            var errand = handler.PendingErrands[0];
            handler.PendingErrands.RemoveAt(0);
            errand.Commit(errand.DueAt < at ? errand.DueAt : at);
        }
        handler.HubErrandLabel = "Hurrying to the Hatch";
    }

    private void ProcessDueErrands(DateTimeOffset at)
    {
        foreach (var handler in handlers.All()
            .Where(handler => handler.IsHome && handler.PendingErrands.Count > 0
                && CanParticipateAutonomously(handler))
            .OrderBy(handler => handler.HomeArrivedAt)
            .ThenBy(handler => handler.PlayerId, StringComparer.Ordinal)
            .ThenBy(handler => handler.PendingErrands[0].DueAt))
        {
            if (handler.PendingErrands[0].DueAt <= at)
                InTransaction(() => CommitDueErrands(handler, at));
            else
                CommitDueErrands(handler, at);
        }
    }

    private bool CanParticipateAutonomously(HandlerState handler)
    {
        var account = accounts.FindBySlot(handler.Slot);
        return account is not null && account.RaiderId == handler.PlayerId
            && canParticipateAutonomously(account.AccountId)
            && handler.MedicalWingRecovery is not { RecoveredAt: null };
    }

    private static string SupplyDesk(string category) => category switch
    {
        "Medical" => "Stitch-It Aid Window",
        "ShieldRecharger" => "Bravado Battery Kiosk",
        _ => "Field Depot Counter"
    };

    private static uint StableHash(string value) =>
        BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(value)), 0);

    private bool RecordPreparationDecision(
        HandlerState handler,
        DateTimeOffset at,
        string kind,
        string action,
        string factsText,
        string? diaryText = null,
        string? rulesVersion = null)
    {
        var sourceEventId = $"hub:preparation:{handler.HomeVisit}:{action}";
        var ledgerTransactionId =
            $"hub:preparation:{handler.PlayerId}:{handler.HomeVisit}:{action}";
        if (!ledger.TryAppend(new DomainLedgerEntry(
                ledgerTransactionId,
                handler.PlayerId,
                $"account:{handler.PlayerId}",
                ledgerTransactionId,
                kind,
                at,
                RulesVersion: rulesVersion ??
                    RaidSimulation.RulesVersionFor(
                        balanceExperimentArm,
                        lifeOptions))))
            return false;
        handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, at, kind, factsText));
        handler.LatestPreparationDecisions.Add(new PreparationDecisionView(at, kind, factsText));
        AddJournalEntry(
            handler,
            null,
            at,
            kind,
            "Hub",
            diaryText ?? factsText,
            sourceEventId,
            location: "Desperanza");
        return true;
    }

    private void BeginHomeStay(HandlerState handler, DateTimeOffset at, bool initial = false)
    {
        handler.HomeVisit++;
        handler.PreparationPlan = null;
        handler.PreparationReserveShiftPercent = 0;
        handler.PreparationPaced = false;
        handler.RestoredPendingErrands = [];
        handler.HomeArrivedAt = at;
        handler.AdmissionWatchdogWarnedAt = null;
        handler.HomeAvailableAt = at + (fastPacing
            ? initial ? TimeSpan.Zero : TimeSpan.FromSeconds(60)
            : HomeInterval);
        handler.HomeReadinessLogged = false;
        handler.NextHubActivityAt = at + HubActivityInterval;
        handler.HubThread = null;
        handler.HubPlacesVisitedThisStay.Clear();
    }

    private void RecordHubActivities(DateTimeOffset at)
    {
        foreach (var handler in handlers.All().Where(handler => handler.IsHome)
            .OrderBy(handler => handler.Slot, StringComparer.Ordinal))
        {
            AdvanceHubActivity(handler, at);
            while (handler.NextHubActivityAt is { } activityAt && activityAt <= at)
            {
                var lines = Content.NarrationContent.Default.Pool("hub.activities");
                var memory = new Content.NarrationSelectionMemory();
                if (handler.VoiceState is not null) memory.Restore(handler.VoiceState);
                var flavor = Content.NarrationSelectionMemory.Select(lines, [memory]);
                handler.VoiceState = memory.Snapshot() with
                {
                    LifeLineUses = handler.VoiceState?.LifeLineUses
                };
                handler.HubActivitySequence++;
                handler.NextHubActivityAt = activityAt + HubActivityInterval;
                var sourceEventId = $"hub:activity:{handler.Slot}:{handler.HubActivitySequence}";
                const string facts = "Spending time in Desperanza. No gameplay effects.";
                handler.HubActivityCommits.Add(new HubActivityCommit(
                    handler.HubActivitySequence, activityAt, sourceEventId, flavor, facts));
                if (handler.HubActivityCommits.Count > RetainedHubActivityCommits)
                    handler.HubActivityCommits.RemoveRange(
                        0, handler.HubActivityCommits.Count - RetainedHubActivityCommits);
                if (pacingEnabled || handler.HubThread?.StagedActivity is not null)
                {
                    if (handler.HubThread is { } thread && thread.StartedAt <= activityAt &&
                        activityAt < thread.ExpectedEndsAt)
                    {
                        thread.Logs.Add(new HubThreadLog(activityAt, flavor));
                        handler.DiaryPacing?.TouchThreadLog(sourceEventId, "HubActivity", activityAt);
                    }
                }

                else
                {
                    AddJournalEntry(handler, null, activityAt, "HubActivity", "Hub", flavor,
                        sourceEventId, location: "Desperanza", activity: "HangingOut",
                        factsText: facts);
                }
            }
        }
    }

    private void RecordCommittedHomeEvents(DateTimeOffset at)
    {
        if (!handlers.All().Any(handler =>
                handler.IsHome
                && handler.MedicalWingRecovery is not { RecoveredAt: null }
                && (handler.HubThread is null
                    || handler.HubThread.ExpectedEndsAt <= at
                    || handler.NextHubActivityAt is { } activityAt && activityAt <= at
                    || !handler.HomeReadinessLogged
                    && handler.HomeAvailableAt is { } readyAt
                    && readyAt <= at)))
            return;
        InTransaction(
            () =>
            {
                RecordHubActivities(at);
                RecordHomeReadiness(at);
            },
            checkpoint: StorageCheckpoint.Balances
                | StorageCheckpoint.Ledger
                | StorageCheckpoint.Events
                | StorageCheckpoint.RaiderState);
    }

    private void AdvancePacedPresentation(DateTimeOffset at)
    {
        if (!pacingEnabled)
            return;
        foreach (var handler in handlers.All().OrderBy(handler => handler.Slot, StringComparer.Ordinal))
        {
            if (handler.DiaryPacing is not { } pacing)
                continue;
            pacing.ProcessDue(at, 0);
            FlushReleasedHubEntries(handler, pacing);
            if (handler.IsHome && handler.CurrentRaidId is { } raidId &&
                raids.Find(raidId) is { } completedWorld)
            {
                SyncRaidEventsToHandlerJournal(handler, completedWorld.Simulation);
            }

            if (!handler.IsHome)
                continue;
            var currentThread = ProjectHubActivity(handler, at);
            if (currentThread is null)
                continue;
            pacing.Touch(at);
            pacing.ProcessDue(at, 0);
            if (pacing.MaybeQuietCap(
                at,
                currentThread,
                0,
                atHome: true,
                BuildQuietLineContext(handler, null, currentThread, at)) is not { } quietCap)
                continue;
            AddJournalEntry(
                handler,
                handler.CurrentRaidId,
                quietCap.At,
                "QuietCap",
                "Hub",
                $"Raider: {quietCap.Aside}",
                quietCap.SourceEventId,
                location: quietCap.Location,
                threadId: quietCap.ThreadId,
                narrativeSource: "PacedReuse");
        }
    }

    private void AdvanceHubActivity(HandlerState handler, DateTimeOffset at)
    {
        if (!handler.IsHome)
            return;
        while (handler.HubThread is { } completed &&
               completed.ExpectedEndsAt <= at)
        {
            var startNextAt = completed.ExpectedEndsAt;
            if (completed.StagedActivity is not null &&
                handler.DutyEnabled &&
                handler.HomeAvailableAt is { } admissionAt &&
                admissionAt == at)
                return;
            if (completed.StagedActivity is not null ||
                completed.ActivityId.Contains(":Gate:", StringComparison.Ordinal) is false &&
                completed.ActivityId.Contains(":Settling:", StringComparison.Ordinal) is false &&
                completed.ActivityId.Contains(":Holding:", StringComparison.Ordinal) is false)
            {
                if (completed.StagedActivity is { } completedActivity)
                {
                    handler.DiaryPacing?.CompleteStagedActivity(
                        completed.ActivityId, startNextAt);
                    handler.Events.Add(new HandlerEventView(
                        handler.Events.Count + 1,
                        startNextAt,
                        "ActivityCompleted",
                        completedActivity.CompletionLine));
                    AddJournalEntry(
                        handler,
                        null,
                        startNextAt,
                        "ActivityCompleted",
                        "Hub",
                        completedActivity.CompletionLine,
                        $"activity:completed:{handler.Slot}:{handler.HomeVisit}:{completed.ActivityId}",
                        location: completed.Location,
                        activity: completed.Name,
                        threadId: completed.ActivityId,
                        factsText: $"{completed.Name} completed at {completed.Location}. No gameplay effects.");
                }
                else
                {
                    handler.Events.Add(new HandlerEventView(
                        handler.Events.Count + 1,
                        startNextAt,
                        "HubActivityCompleted",
                        completed.EndingLine));
                    AddJournalEntry(
                        handler,
                        null,
                        startNextAt,
                        "HubActivityCompleted",
                        "Hub",
                        completed.EndingLine,
                        $"hub:activity-completed:{handler.Slot}:{handler.HomeVisit}:{completed.ActivityId}",
                        location: completed.Location,
                        activity: completed.Name,
                        threadId: completed.ActivityId,
                        factsText: $"{completed.Name} completed at {completed.Location}.");
                }
            }
            handler.HubThread = null;
            StartHubActivity(handler, startNextAt);
        }
        if (handler.HubThread is null)
            StartHubActivity(handler, at);
    }

    private void InterruptHubActivity(HandlerState handler, DateTimeOffset at)
    {
        if (handler.HubThread is not { } thread)
            return;
        if (thread.StagedActivity is { } activity)
        {
            handler.DiaryPacing?.CompleteStagedActivity(thread.ActivityId, at);
            handler.Events.Add(new HandlerEventView(
                handler.Events.Count + 1,
                at,
                "ActivityInterrupted",
                activity.InterruptionLine));
            AddJournalEntry(
                handler,
                handler.CurrentRaidId,
                at,
                "ActivityInterrupted",
                "Hub",
                activity.InterruptionLine,
                $"activity:interrupted:{handler.Slot}:{handler.HomeVisit}:{thread.ActivityId}",
                location: thread.Location,
                activity: thread.Name,
                threadId: thread.ActivityId,
                factsText:
                    $"Raid admission interrupted {thread.Name} at {thread.Location}. No gameplay effects.");
        }
        else if (pacingEnabled)
        {
            handler.Events.Add(new HandlerEventView(
                handler.Events.Count + 1, at, "HubActivityInterrupted", thread.InterruptedLine));
        }
        else
        {
            AddJournalEntry(
                handler,
                handler.CurrentRaidId,
                at,
                "HubActivityInterrupted",
                "Details",
                thread.InterruptedLine,
                $"hub:activity-interrupted:{handler.Slot}:{handler.HomeVisit}:{thread.ActivityId}",
                location: thread.Location,
                activity: thread.Name,
                threadId: thread.ActivityId,
                factsText: $"Raid admission interrupted {thread.Name} at {thread.Location}. No gameplay effects.");
        }
        handler.HubThread = null;
    }

    private void StartHubActivity(HandlerState handler, DateTimeOffset at)
    {
        if (handler.HomeAvailableAt is not { } availableAt)
            return;

        var trait = handler.PrimaryTrait;
        var mood = handler.Personality?.Mood ?? 0;
        var greed = handler.Personality?.Greed ?? 0;
        var recent = handler.LastReturnSummary;
        var recentKnockout = recent?.Outcome == "KnockedOut";
        var recentPoorExtraction = recent is not null &&
            recent.Outcome == "Extracted" &&
            (recent.SecuredLootCount == 0 || recent.TotalValue < 100);
        var longRaid = handler.LastAdmittedAt is { } admittedAt &&
            handler.HomeArrivedAt is { } arrivedAt &&
            arrivedAt - admittedAt >= TimeSpan.FromMinutes(15);
        var candidates = new List<HubActivityCandidate>();
        var preparationComplete = handler.PendingErrands.Count == 0
            && handler.PreparationCompletedVisit == handler.HomeVisit;

        if (!handler.DutyEnabled
            && preparationComplete
            && CanParticipateAutonomously(handler)
            && (mood <= 0 || recentKnockout || recentPoorExtraction))
            candidates.Add(new(
                "Pub", "Visiting the pub", "Last Call Canteen", 4, 8,
                4 + (trait == RaiderPrimaryTrait.Brawler ? 3 : 0) +
                (trait == RaiderPrimaryTrait.Hoarder ? 2 : 0),
                lastCallCanteenVisitCost));
        if (greed >= 35 && trait is RaiderPrimaryTrait.Hoarder or RaiderPrimaryTrait.Gadgeteer &&
            recentPoorExtraction)
            candidates.Add(new(
                "Trader", "Browsing a trader",
                trait == RaiderPrimaryTrait.Hoarder ? "Coupon Barons" : "Gear Weirdos",
                3, 6, 8));
        if (mood <= 1 || recentKnockout || trait == RaiderPrimaryTrait.Cautious && longRaid)
            candidates.Add(new(
                "Rest", "Resting", "Hatch Outpost", 2, 5, mood <= 0 ? 6 : 4));
        if (handler.LastRaidWeaponWore &&
            trait is RaiderPrimaryTrait.Gadgeteer or RaiderPrimaryTrait.Brawler)
            candidates.Add(new(
                "GearUpkeep", "Gear upkeep", "Gear Weirdos", 3, 6, 8));
        candidates.AddRange(
        [
            new("WaterRation", "Waiting at the ration desk", "Water Ration Desk", 2, 4, 3),
            new("Hydroponics", "Watching Hydroponic Arguments", "Hydroponic Arguments", 3, 5,
                trait is RaiderPrimaryTrait.Gadgeteer or RaiderPrimaryTrait.Hoarder ? 6 : 3),
            new("HatchBoard", "Studying the departure board", "Hatch Outpost", 3, 6,
                handler.DutyEnabled ? 6 : 4)
        ]);

        var activityHorizon = handler.DutyEnabled ? availableAt : at + HomeInterval;
        var remaining = activityHorizon - at;
        var eligible = EligibleHubActivities(handler, candidates, remaining);
        if (eligible.Length == 0 && !handler.DutyEnabled &&
            handler.HubPlacesVisitedThisStay.Count > 0)
        {
            handler.HubPlacesVisitedThisStay.Clear();
            eligible = EligibleHubActivities(handler, candidates, remaining);
        }
        if (eligible.Length == 0)
        {
            StartHubCoverageThread(handler, at, activityHorizon);
            return;
        }

        var choice = eligible[(int)(StableHash(
            $"hub:{handler.Slot}:{handler.HomeVisit}:{at.ToUnixTimeSeconds()}") % (uint)Math.Min(2, eligible.Length))];
        var availableMinutes = Math.Floor(remaining.TotalMinutes);
        var minutes = Math.Max(choice.MinimumMinutes, Math.Min(choice.MaximumMinutes, (int)availableMinutes));
        var expectedEndsAt = at.AddMinutes(minutes);
        var threadId = $"hub:{handler.Slot}:{handler.HomeVisit}:{choice.Key}:{at.ToUnixTimeSeconds()}";
        var stagedActivity = CreateHubStagedActivity(
            handler,
            choice.Key,
            choice.Place,
            threadId,
            minutes * 60);
        if (choice.Cost > 0)
        {
            var transactionId =
                $"hub:visit-cost:{handler.PlayerId}:{handler.HomeVisit}:{threadId}";
            if (!ledger.TryAppend(new DomainLedgerEntry(
                    transactionId,
                    handler.PlayerId,
                    $"account:{handler.PlayerId}",
                    transactionId,
                    "HubVisitServiceCharge",
                    at,
                    RulesVersion: RaidSimulation.RulesVersionFor(
                        balanceExperimentArm,
                        lifeOptions))))
                throw new InvalidOperationException(
                    $"Hub visit service charge '{transactionId}' could not be committed.");
            if (handler.Coins < choice.Cost)
                throw new InvalidOperationException(
                    $"Hub visit '{threadId}' no longer has enough credits.");
            handler.Coins -= choice.Cost;
        }
        var thread = new HubActivityThreadState(
            threadId,
            stagedActivity?.Header ?? choice.Name,
            stagedActivity?.ContextLabel ?? choice.Place,
            at,
            expectedEndsAt,
            (int)Math.Ceiling((expectedEndsAt - at).TotalMinutes),
            choice.Cost,
            stagedActivity?.Stages[0].Line ?? DraftHubLine(handler.PrimaryTrait, choice.Key),
            stagedActivity?.CompletionLine
                ?? $"I finish {choice.Name.ToLowerInvariant()} at {choice.Place}. The chair asks no further questions.",
            stagedActivity?.InterruptionLine ?? DraftInterruptionLine(handler.PrimaryTrait),
            stagedActivity);
        thread.Logs.Add(new HubThreadLog(at, thread.Summary));
        if (choice.Cost > 0)
            thread.Logs.Add(new HubThreadLog(
                at,
                $"I spent {choice.Cost} cr at {choice.Place}. The receipt is more committed than I am."));
        handler.HubThread = thread;
        handler.HubPlacesVisitedThisStay.Add(choice.Place);
        if (stagedActivity is not null)
        {
            handler.DiaryPacing?.BeginStagedActivity(thread.ActivityId, at);
            AddJournalEntry(
                handler,
                null,
                at,
                "ActivityStarted",
                "Hub",
                thread.Summary,
                $"activity:started:{handler.Slot}:{handler.HomeVisit}:{thread.ActivityId}",
                location: thread.Location,
                activity: thread.Name,
                threadId: thread.ActivityId,
                factsText: $"{thread.Name} started at {thread.Location}. No gameplay effects.");
        }
        else
        {
            handler.DiaryPacing?.TouchThreadLog(thread.ActivityId, "HubVisitStarted", at);
            AddJournalEntry(
                handler,
                null,
                at,
                "HubVisitStarted",
                "Hub",
                thread.Summary,
                $"hub:visit:{handler.Slot}:{handler.HomeVisit}:{thread.ActivityId}",
                location: thread.Location,
                activity: thread.Name,
                threadId: thread.ActivityId,
                factsText: choice.Cost > 0
                    ? $"{thread.Name} started at {thread.Location}; {choice.Cost} cr was charged for the service."
                    : $"{thread.Name} started at {thread.Location}. No gameplay effects.");
        }
        if (choice.Cost > 0)
        {
            AddJournalEntry(
                handler,
                null,
                at,
                "HubVisitServiceCharge",
                "Details",
                $"I spent {choice.Cost} cr at {choice.Place}. The receipt is part of my civic record.",
                $"hub:visit-cost:{handler.Slot}:{handler.HomeVisit}:{thread.ActivityId}",
                location: choice.Place,
                activity: thread.Name,
                threadId: thread.ActivityId,
                factsText: $"{choice.Cost} cr service charge committed at {choice.Place}.");
            afterHubServiceChargeWrite?.Invoke();
        }
    }

    private static HubActivityCandidate[] EligibleHubActivities(
        HandlerState handler,
        IEnumerable<HubActivityCandidate> candidates,
        TimeSpan remaining) => candidates
            .Where(candidate => !handler.HubPlacesVisitedThisStay.Contains(candidate.Place) &&
                remaining >= TimeSpan.FromMinutes(candidate.MinimumMinutes) &&
                handler.Coins >= candidate.Cost)
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Key, StringComparer.Ordinal)
            .ToArray();

    private void StartHubCoverageThread(
        HandlerState handler,
        DateTimeOffset at,
        DateTimeOffset availableAt)
    {
        var remaining = availableAt - at;
        var settling = handler.PendingErrands.Count > 0;
        var waiting = handler.DutyEnabled;
        var key = settling ? "Settling" : waiting ? "Gate" : "Holding";
        var title = settling
            ? "Settling in"
            : waiting
                ? "Desperanza gate"
                : "Holding in Desperanza";
        var location = settling
            ? handler.HubErrandLabel ?? "Desperanza"
            : "Hatch Outpost";
        var expectedEndsAt = remaining > TimeSpan.Zero
            ? (settling && handler.PendingErrands[0].DueAt > at
                ? handler.PendingErrands[0].DueAt < availableAt
                    ? handler.PendingErrands[0].DueAt
                    : availableAt
                : availableAt)
            : at.Add(handler.DutyEnabled
                ? TimeSpan.FromSeconds(30)
                : TimeSpan.FromMinutes(5));
        var summary = settling
            ? $"I settle in after the return. {handler.PendingErrands[0].Label} can find me without applause."
            : waiting
                ? "I have the papers for the next departure. Desperanza can finish the final stamp."
                : "I rest in Desperanza. Paused duty still has a chair.";
        var threadId =
            $"hub:{handler.Slot}:{handler.HomeVisit}:{key}:{at.ToUnixTimeSeconds()}";
        var stagedActivity = CreateHubStagedActivity(
            handler,
            key,
            location,
            threadId,
            Math.Max(0, (int)Math.Ceiling((expectedEndsAt - at).TotalSeconds)));
        var thread = new HubActivityThreadState(
            threadId,
            stagedActivity?.Header ?? title,
            stagedActivity?.ContextLabel ?? location,
            at,
            expectedEndsAt,
            Math.Max(1, (int)Math.Ceiling((expectedEndsAt - at).TotalMinutes)),
            0,
            stagedActivity?.Stages[0].Line ?? summary,
            stagedActivity?.CompletionLine
                ?? $"I finish {title.ToLowerInvariant()} in {location}. The paperwork can stop hovering.",
            stagedActivity?.InterruptionLine ?? DraftInterruptionLine(handler.PrimaryTrait),
            stagedActivity);
        thread.Logs.Add(new HubThreadLog(at, thread.Summary));
        handler.HubThread = thread;
        if (stagedActivity is not null)
        {
            handler.DiaryPacing?.BeginStagedActivity(thread.ActivityId, at);
            AddJournalEntry(
                handler,
                null,
                at,
                "ActivityStarted",
                "Hub",
                thread.Summary,
                $"activity:started:{handler.Slot}:{handler.HomeVisit}:{thread.ActivityId}",
                location: thread.Location,
                activity: thread.Name,
                threadId: thread.ActivityId,
                factsText:
                    $"{thread.Name} started at {thread.Location}. No gameplay effects.");
        }
        else
        {
            handler.DiaryPacing?.TouchThreadLog(
                thread.ActivityId,
                key == "Settling" ? "SettlingIn" : "HubGateWait",
                at);
        }
    }

    private HubStagedActivityState? CreateHubStagedActivity(
        HandlerState handler,
        string sourceKey,
        string sourcePlace,
        string runId,
        int remainingSeconds)
    {
        if (activitySelector is null)
            return null;

        var hubPlaceId = sourceKey switch
        {
            "Rest" => "medbay",
            "GearUpkeep" => "gear-weirdos",
            "Trader" when sourcePlace == "Coupon Barons" => "coupon-barons",
            "Trader" => "gear-weirdos",
            "HatchBoard" => "rumor-board",
            "Settling" or "Holding" => "handler-certification-office",
            "Gate" => "gate-queue",
            _ => null
        };
        if (hubPlaceId is null)
            return null;
        if (remainingSeconds <= 30)
            return null;

        var recentLines = handler.HubActivitySelectionHistory.ToArray();
        var selected = activitySelector.TrySelect(new ActivitySelectionRequest(
            $"{runId}:start",
            "HUB",
            HubPlaceId: hubPlaceId,
            PrimaryTrait: handler.PrimaryTrait.ToString(),
            GearNeeds: ["any"],
            RemainingSeconds: remainingSeconds,
            RecentLines: recentLines,
            RecentActivityFamilies: recentLines
                .Select(entry => entry.Family)
                .Take(5)
                .ToArray()));
        if (selected is null)
            return null;

        var selectionHistory = recentLines.ToList();
        var stages = selected.Activity.Stages.Select(stage =>
        {
            var line = ActivitySelector.SelectLine(
                stage.Lines,
                selectionHistory,
                selectionHistory.Take(5).Select(entry => entry.Family).ToArray(),
                $"activity-v1:{runId}:line:{stage.Id}");
            selectionHistory.Insert(0, new ActivitySelectionHistoryEntry(
                line.Text,
                line.Family));
            return new HubStagedStageState(
                stage.Id,
                stage.Caption,
                stage.ProgressFromPermille,
                stage.ProgressToPermille,
                line.Id,
                line.Text,
                line.Family);
        }).ToArray();
        var completionLine = ActivitySelector.SelectLine(
            selected.Activity.Outcomes.Completed.Lines,
            selectionHistory,
            selectionHistory.Take(5).Select(entry => entry.Family).ToArray(),
            $"activity-v1:{runId}:completion");
        selectionHistory.Insert(0, new ActivitySelectionHistoryEntry(
            completionLine.Text,
            completionLine.Family));
        var interruptionLines = selected.Activity.Outcomes.Interrupted
            .Single(outcome => outcome.Reason == "raid-admission")
            .Outcome.Lines;
        var interruptionLine = ActivitySelector.SelectLine(
            interruptionLines,
            selectionHistory,
            selectionHistory.Take(5).Select(entry => entry.Family).ToArray(),
            $"activity-v1:{runId}:interrupted:raid-admission");
        selectionHistory.Insert(0, new ActivitySelectionHistoryEntry(
            interruptionLine.Text,
            interruptionLine.Family));
        handler.HubActivitySelectionHistory.Clear();
        handler.HubActivitySelectionHistory.AddRange(
            selectionHistory.Take(30));

        return new HubStagedActivityState(
            activitySelector.ContentVersion,
            selected.Activity.Id,
            selected.Activity.DisplayName,
            HubPlaceLabel(hubPlaceId),
            stages,
            completionLine.Text,
            interruptionLine.Text);
    }

    private static string HubPlaceLabel(string hubPlaceId) => hubPlaceId switch
    {
        "medbay" => "Hub Medbay",
        "coupon-barons" => "Coupon Barons",
        "gear-weirdos" => "Gear Weirdos",
        "handler-certification-office" => "Handler Certification Office",
        "rumor-board" => "Rumor Board",
        "gate-queue" => "Desperanza gate queue",
        _ => "Desperanza"
    };

    private ActivityThreadView? ProjectHubActivity(HandlerState handler, DateTimeOffset at)
    {
        if (!handler.IsHome)
            return null;
        if (handler.HubThread is not { } thread)
            return null;

        var completedTicks = thread.Logs
            .Count(log => log.At >= thread.StartedAt && log.At < thread.ExpectedEndsAt &&
                (log.At - thread.StartedAt).TotalSeconds >= HubActivityInterval.TotalSeconds);
        var elapsedTicks = (int)Math.Floor(Math.Max(0, (at - thread.StartedAt).TotalMinutes));
        var progressTicks = Math.Clamp(Math.Max(completedTicks, elapsedTicks), 0, thread.TotalTicks);
        var staged = ProjectStagedHubActivity(thread, at);
        return new ActivityThreadView(
            thread.ActivityId,
            $"Hub:{thread.Name}",
            thread.Name,
            thread.Location,
            "Active",
            thread.StartedAt,
            thread.ExpectedEndsAt,
            (int)(thread.ExpectedEndsAt - thread.StartedAt).TotalSeconds,
            staged?.Line ?? thread.Summary,
            thread.Logs.OrderBy(log => log.At).Select(log => log.Text).ToArray(),
            ExpectedEndsAt: thread.ExpectedEndsAt,
            ProgressTicks: progressTicks,
            TotalTicks: thread.TotalTicks,
            EndingLine: thread.EndingLine,
            InterruptedLine: thread.InterruptedLine,
            Activity: staged?.View);
    }

    private static (ActivityView View, string Line)? ProjectStagedHubActivity(
        HubActivityThreadState thread,
        DateTimeOffset at)
    {
        if (thread.StagedActivity is not { } staged)
            return null;
        var durationSeconds = Math.Max(
            1,
            (long)(thread.ExpectedEndsAt - thread.StartedAt).TotalSeconds);
        var elapsedSeconds = Math.Clamp(
            (long)Math.Floor((at - thread.StartedAt).TotalSeconds),
            0,
            durationSeconds);
        var rawProgress = Math.Clamp(
            (int)(elapsedSeconds * 1000 / durationSeconds),
            0,
            1000);
        var stage = staged.Stages.FirstOrDefault(candidate =>
                        rawProgress >= candidate.ProgressFromPermille
                        && rawProgress < candidate.ProgressToPermille)
                    ?? staged.Stages[^1];
        var stageIndex = Array.IndexOf(staged.Stages.ToArray(), stage) + 1;
        var progress = rawProgress / 50 * 50;
        return (
            new ActivityView(
                staged.Header,
                stage.Caption,
                staged.ContextLabel,
                progress,
                stageIndex,
                staged.Stages.Count,
                thread.StartedAt,
                thread.ExpectedEndsAt),
            stage.Line);
    }

    private static string DraftHubLine(RaiderPrimaryTrait trait, string activity) =>
        (trait, activity) switch
        {
            (RaiderPrimaryTrait.Brawler, "Pub") => "I accept the Canteen chair's challenge. It has more support than I expected.",
            (RaiderPrimaryTrait.Cautious, "Pub") => "I take a Canteen seat with two exits in view. The stool counts as planning.",
            (RaiderPrimaryTrait.Gadgeteer, "Pub") => "I monitor one Canteen kettle serving three tables. The load is mostly gossip.",
            (RaiderPrimaryTrait.Hoarder, "Pub") => "I investigate the Canteen's missing spoon. Custody talks remain productive.",
            (RaiderPrimaryTrait.Brawler, "Trader") => "I browse Gear Weirdos. None of the shelves has shown enough confidence.",
            (RaiderPrimaryTrait.Cautious, "Trader") => "I inspect the Gear Weirdos display. Its claims remain under advisement.",
            (RaiderPrimaryTrait.Gadgeteer, "Trader") => "I study Gear Weirdos' batteries. They are arranged by confidence, not specification.",
            (RaiderPrimaryTrait.Hoarder, "Trader") => "I call Coupon Barons a browse. My inventory calls it preliminary custody.",
            (RaiderPrimaryTrait.Brawler, "Rest") => "I rest at Hatch Outpost. The bench is unlikely to start anything.",
            (RaiderPrimaryTrait.Cautious, "Rest") => "I take the Hatch Outpost bench. It has a clear view and no plan.",
            (RaiderPrimaryTrait.Gadgeteer, "Rest") => "I find one stable seat at Hatch Outpost. The theories remain unstable.",
            (RaiderPrimaryTrait.Hoarder, "Rest") => "I rest at Hatch Outpost. Nothing in my bag becomes less promising.",
            (RaiderPrimaryTrait.Brawler, "GearUpkeep") => "I inspect the weapon's wear. Gear Weirdos admire the evidence of confidence.",
            (RaiderPrimaryTrait.Cautious, "GearUpkeep") => "I inspect the weapon's wear. I admire the problem without inventing a fix.",
            (RaiderPrimaryTrait.Gadgeteer, "GearUpkeep") => "I study the weapon's durability mark. It is useful evidence and a poor diagnosis.",
            (_, "WaterRation") => "I wait at the Water Ration Desk. The cup has a longer queue than a rescue plan.",
            (_, "Hydroponics") => "I watch Hydroponic Arguments negotiate lettuce custody. The lettuce has representation.",
            (_, "HatchBoard") => "I study the Hatch Outpost board. One departure has been promoted to theoretically imminent.",
            _ => "I finish gear upkeep. Worn equipment remains equipment, which helps my position."
        };

    private static string DraftInterruptionLine(RaiderPrimaryTrait trait) => trait switch
    {
        RaiderPrimaryTrait.Brawler => "Duty calls. I leave while the visit is still forming its argument.",
        RaiderPrimaryTrait.Cautious => "I cut the visit short. The exit schedule wins the final vote.",
        RaiderPrimaryTrait.Gadgeteer => "Duty interrupts before my next useful check. The clock has acquired ownership.",
        _ => "I leave the visit with nothing newly acquired. That feels administratively clean."
    };

    private void RecordHomeReadiness(DateTimeOffset at)
    {
        foreach (var handler in handlers.All().Where(handler =>
            handler.IsHome && !handler.HomeReadinessLogged &&
            handler.HomeAvailableAt is { } availableAt && availableAt <= at))
        {
            var readyAt = handler.HomeAvailableAt!.Value;
            handler.HomeReadinessLogged = true;
            var message = "I am ready for the next gate. Desperanza has exhausted the current stamp.";
            handler.Events.Add(new HandlerEventView(handler.Events.Count + 1, readyAt, "HubReady", message));
            AddJournalEntry(handler, null, readyAt, "HubReady", "Hub", message,
                $"hub:ready:{handler.LastReturnSummary?.RaidId}:{handler.Slot}");
        }
    }

    private HubResidentView[] GetHubResidents(DateTimeOffset at) =>
        handlers.All()
            .Where(handler => handler.IsHome)
            .OrderBy(handler => handler.Slot, StringComparer.Ordinal)
            .Select(handler => new HubResidentView(
                handler.Slot,
                DisplayName(handler.Slot),
                handler.HomeAvailableAt is { } availableAt && availableAt > at
                    ? handler.HubErrandLabel ?? "Hanging out in Desperanza"
                    : handler.DutyEnabled
                        ? "Ready for duty in Desperanza"
                        : "At home in Desperanza / duty paused",
                handler.HomeAvailableAt))
            .ToArray();

    private HandlerProjection ProjectHandler(HandlerState handler, DateTimeOffset at)
    {
        RaidProjection? raidProjection = null;
        RaidProjection? authoritativeRaidProjection = null;
        if (handler.CurrentRaidId is { } raidId && raids.Find(raidId) is { } world)
        {
            raidProjection = ProjectRaidForPlayer(world.Simulation, handler.PlayerId, at);
            authoritativeRaidProjection = world.Simulation.Project(handler.PlayerId, at);
            if (pacingEnabled && handler.IsHome)
            {
                raidProjection = raidProjection with { CurrentThread = null };
            }
            else if (pacingEnabled && raidProjection.CurrentThread is { } raidThread)
            {
                raidProjection = raidProjection with
                {
                    CurrentThread = ProjectPacedRaidThread(handler, raidProjection, raidThread, at)
                };
            }
        }
        var status = !handler.IsHome ? "In Raid"
            : handler.CurrentRaidId is not null ? "Returned to Desperanza"
            : !handler.DutyEnabled ? "At Home / Paused"
            : handler.HomeAvailableAt > at ? "At Home / Hanging Out"
            : handler.DutyEnabled ? "At Home / On Duty" : "At Home / Paused";

        var equippedWeapon = handler.OwnedWeapons.FirstOrDefault(w => w.InstanceId == handler.EquippedWeaponInstanceId)
                             ?? handler.OwnedWeapons.FirstOrDefault();

        var supplyList = Domain.ShopCatalog.Supplies.Select(s => new OwnedSupplyStack(
            CatalogId: s.Id,
            Name: s.Name,
            Category: s.Category,
            Quantity: handler.SupplyStock.GetValueOrDefault(s.Id, 0),
            CostPerUnit: s.Value,
            HealAmount: s.HealAmount,
            ReviveAmount: s.ReviveAmount,
            ChargeAmount: s.ChargeAmount,
            Rarity: s.Rarity,
            Flavor: s.Flavor
        )).Where(s => s.Quantity > 0).ToArray();

        var stagedList = handler.StagedSupplies.Select(kv =>
        {
            var def = Domain.ShopCatalog.Supplies.FirstOrDefault(s => s.Id.Equals(kv.Key, StringComparison.OrdinalIgnoreCase));
            return new StagedSupplyItem(
                CatalogId: kv.Key,
                Name: def?.Name ?? kv.Key,
                Category: def?.Category ?? "Consumable",
                Quantity: kv.Value
            );
        }).Where(s => s.Quantity > 0).ToArray();

        var shopCatalogView = new ShopCatalogView(
            Weapons: Domain.ShopCatalog.Weapons,
            Supplies: Domain.ShopCatalog.Supplies,
            Shields: Domain.ShopCatalog.Shields
        );
        var traderStockView = TraderStockAt(at).Project();

        RegenerateSignal(handler, at);

        ActivityThreadView? currentThread = null;
        if (handler.IsHome)
            currentThread = ProjectHubActivity(handler, at);

        var nextSignalAt = handler.SignalCurrent < handler.SignalMax
            ? handler.LastSignalRegenAt + SignalRegenerationInterval
            : (DateTimeOffset?)null;
        var hubResidents = GetHubResidents(at);
        var nowView = ProjectNow(
            handler, raidProjection, currentThread, hubResidents, activitySelector, at);
        var loadoutView = ProjectLoadout(handler, raidProjection, equippedWeapon);
        var actionAvailability = ProjectActionAvailability(
            handler, raidProjection, nextSignalAt, at);
        var technicalJournal = ProjectTechnicalJournal(
            handler,
            raidProjection,
            privateEvents.Read(handler.PlayerId));
        var activityEvents = technicalJournal
            .Where(entry => entry.EventPresentation?.EventClass is
                "Activity" or "SharedEvent" or "Outcome")
            .TakeLast(200)
            .ToArray();

        var handlerRaidProjection = authoritativeRaidProjection is null
            ? null
            : authoritativeRaidProjection with
            {
                CurrentThread = raidProjection?.CurrentThread
            };
        return new HandlerProjection(handler.Slot, handler.PlayerId, DisplayName(handler.Slot), handler.DutyEnabled,
            status, handler.HomeAvailableAt, handler.CurrentRaidId, handlerRaidProjection,
            handler.LastExtractedLoot, handler.Events.ToArray(), at,
            handler.LastReturnSummary,
            privateEvents.IncludeFullJournalInProjection
                ? privateEvents.Read(handler.PlayerId)
                : null,
            handler.Coins, handler.Stash.TotalValue, handler.Stash.Count, HomeStash.MaxCapacity,
            handler.Stash.Items, handler.Stash.GetGroups(),
            equippedWeapon, handler.OwnedWeapons.ToArray(), supplyList, stagedList, shopCatalogView,
            handler.SignalCurrent, handler.SignalMax, raidProjection?.MyHiddenPocketInstanceId,
            hubResidents, handler.IsHome,
            handler.IsHome && (!handler.DutyEnabled || handler.HomeAvailableAt > at), ReadyUpSignalCost,
            handler.PrimaryTrait.ToString(), handler.LatestPreparationDecisions.ToArray(),
            handler.IsHome ? handler.HubErrandLabel : null,
            traderStockView,
            handler.Stats.Project(),
            ShieldRules.Project(handler.Shield),
            currentThread,
            handler.PendingEconomyNudge?.ActionType,
            technicalJournal,
            activityEvents,
            nowView,
            loadoutView,
            actionAvailability,
            nextSignalAt);
    }

    internal static RaidProjection ProjectRaidForPlayer(
        RaidSimulation simulation,
        string playerId,
        DateTimeOffset at)
    {
        return SanitizeRaidProjectionForPlayer(
            simulation.Project(playerId, at),
            playerId);
    }

    internal static HandlerProjection ProjectHandlerForTransport(
        HandlerProjection projection,
        bool includeTechnicalDiagnostics = true)
    {
        var knownDisplayNames = projection.Raid?.Players
            .Select(player => player.DisplayName)
            .ToArray() ?? [];
        var safeRaid = projection.Raid is null
            ? null
            : SanitizeRaidProjectionForPlayer(
                projection.Raid,
                projection.PlayerId,
                includeTechnicalDiagnostics);
        var ownershipSource = (projection.TechnicalJournal ?? [])
            .Concat(projection.FullJournal ?? [])
            .ToArray();
        return projection with
        {
            Raid = safeRaid,
            Comms = includeTechnicalDiagnostics ? projection.Comms : [],
            CurrentThread = includeTechnicalDiagnostics || projection.CurrentThread is null
                ? projection.CurrentThread
                : ProjectPlayerSafeThread(projection.CurrentThread),
            FullJournal = projection.FullJournal is null
                ? null
                : SanitizeJournalEntries(
                    projection.FullJournal,
                    projection.DisplayName,
                    ownershipSource,
                    includeTechnicalDiagnostics,
                    knownDisplayNames),
            TechnicalJournal = !includeTechnicalDiagnostics || projection.TechnicalJournal is null
                ? null
                : SanitizeJournalEntries(
                    projection.TechnicalJournal,
                    projection.DisplayName,
                    ownershipSource,
                    includeTechnicalDiagnostics: true,
                    knownDisplayNames: knownDisplayNames),
            ActivityEvents = projection.ActivityEvents is null
                ? null
                : SanitizeJournalEntries(
                    projection.ActivityEvents,
                    projection.DisplayName,
                    ownershipSource,
                    includeTechnicalDiagnostics: false,
                    knownDisplayNames: knownDisplayNames),
            HubResidents = projection.HubResidents is null
                ? null
                : projection.HubResidents
                    .Select((resident, index) =>
                        includeTechnicalDiagnostics || resident.Slot == projection.Slot
                            ? resident
                            : resident with
                            {
                                Slot = $"nearby:{index + 1}",
                                DisplayName = CallsignFromDisplayName(resident.DisplayName),
                                HomeAvailableAt = null
                            })
                    .ToArray()
        };
    }

    internal static PagedCommsResponse ProjectCommsForTransport(
        PagedCommsResponse response,
        bool includeTechnicalDiagnostics = true) =>
        response with
        {
            Entries = SanitizeJournalEntries(
                response.Entries,
                response.OwnerDisplayName ?? "Raider",
                includeTechnicalDiagnostics: includeTechnicalDiagnostics,
                knownDisplayNames: response.Snapshot?.Raid?.Players
                    .Select(player => player.DisplayName)
                    .ToArray() ?? []),
            Snapshot = response.Snapshot is null
                ? null
                : ProjectHandlerForTransport(
                    response.Snapshot,
                    includeTechnicalDiagnostics)
        };

    internal static JsonElement ProjectHandlerForJsonTransport(
        HandlerProjection projection,
        bool includeTechnicalDiagnostics = true) =>
        ProjectPlayerJson(
            ProjectHandlerForTransport(projection, includeTechnicalDiagnostics),
            includeTechnicalDiagnostics);

    internal static JsonElement ProjectCommsForJsonTransport(
        PagedCommsResponse response,
        bool includeTechnicalDiagnostics = true) =>
        ProjectPlayerJson(
            ProjectCommsForTransport(response, includeTechnicalDiagnostics),
            includeTechnicalDiagnostics);

    internal static JsonElement ProjectRaidForJsonTransport(
        RaidProjection projection,
        string playerId,
        bool includeTechnicalDiagnostics = true) =>
        ProjectPlayerJson(
            SanitizeRaidProjectionForPlayer(
                projection,
                playerId,
                includeTechnicalDiagnostics),
            includeTechnicalDiagnostics);

    private static JsonElement ProjectPlayerJson<T>(
        T projection,
        bool includeTechnicalDiagnostics)
    {
        var node = JsonSerializer.SerializeToNode(
                projection,
                PlayerTransportJsonOptions)
            ?? throw new InvalidOperationException("A player projection could not be serialized.");
        if (!includeTechnicalDiagnostics)
            RemoveProductionHiddenJson(node);
        return JsonSerializer.SerializeToElement(
            node,
            PlayerTransportJsonOptions);
    }

    private static void RemoveProductionHiddenJson(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            var isNarrativeRecord = obj.ContainsKey("narrativeSource");
            foreach (var key in ProductionHiddenJsonFields)
                if (key != "flavor" || isNarrativeRecord)
                    obj.Remove(key);
            foreach (var child in obj.ToArray())
                if (child.Value is not null)
                    RemoveProductionHiddenJson(child.Value);
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array.ToArray())
                if (child is not null)
                    RemoveProductionHiddenJson(child);
        }
    }

    private static IReadOnlyList<HandlerJournalEntryView> SanitizeJournalEntries(
        IReadOnlyList<HandlerJournalEntryView> entries,
        string ownerName,
        IReadOnlyList<HandlerJournalEntryView>? ownershipSource = null,
        bool includeTechnicalDiagnostics = true,
        IReadOnlyList<string>? knownDisplayNames = null)
    {
        var source = (ownershipSource ?? [])
            .Concat(entries)
            .ToArray();
        var ownedItems = new Dictionary<
            (string? RaidId, string? OpportunityId, string? ThreadId),
            Dictionary<string, (long Sequence, string ItemName)>>();
        var ownedItemsByOpportunity = new Dictionary<
            (string? RaidId, string? OpportunityId),
            Dictionary<string, (long Sequence, string ItemName)>>();
        var completeOwnership = new HashSet<
            (string? RaidId, string? OpportunityId, string? ThreadId)>();
        var completeOpportunityOwnership = new HashSet<
            (string? RaidId, string? OpportunityId)>();

        foreach (var sourceEntry in source.Where(entry => entry.OpportunityId is not null))
        {
            var exactKey = (
                sourceEntry.RaidId,
                sourceEntry.OpportunityId,
                sourceEntry.ThreadId);
            var opportunityKey = (
                sourceEntry.RaidId,
                sourceEntry.OpportunityId);
            if (sourceEntry.OwnerAllocations is { } allocations)
            {
                completeOwnership.Add(exactKey);
                completeOpportunityOwnership.Add(opportunityKey);
                foreach (var allocation in allocations)
                {
                    AddOwnedItem(
                        ownedItems, (
                            allocation.RaidId,
                            allocation.OpportunityId,
                            allocation.ThreadId),
                        allocation);
                    AddOwnedItem(
                        ownedItemsByOpportunity, (
                            allocation.RaidId,
                            allocation.OpportunityId),
                        allocation);
                }
            }
            if (sourceEntry.Kind != "ItemAllocated" ||
                string.IsNullOrWhiteSpace(sourceEntry.ItemName))
            {
                continue;
            }
            var direct = new OwnedJournalAllocation(
                sourceEntry.SourceEventId,
                sourceEntry.RaidId,
                sourceEntry.OpportunityId,
                sourceEntry.ThreadId,
                sourceEntry.Sequence,
                sourceEntry.ItemName,
                sourceEntry.ItemInstanceId);
            AddOwnedItem(ownedItems, exactKey, direct);
            AddOwnedItem(ownedItemsByOpportunity, opportunityKey, direct);
        }

        var sanitized = entries
            .Select(entry =>
            {
                if (entry.OpportunityId is null ||
                    entry.Kind is not ("SearchCompleted" or "EncounterResolved" or "ItemAllocated"))
                    return entry;

                var exactKey = (
                    entry.RaidId,
                    entry.OpportunityId,
                    entry.ThreadId);
                var opportunityKey = (
                    entry.RaidId,
                    entry.OpportunityId);
                var knownOwnership = completeOwnership.Contains(exactKey);
                var candidates = ownedItems.GetValueOrDefault(exactKey);
                if (!knownOwnership && completeOpportunityOwnership.Contains(opportunityKey))
                {
                    knownOwnership = true;
                    candidates = ownedItemsByOpportunity.GetValueOrDefault(opportunityKey);
                }
                candidates ??= ownedItemsByOpportunity.GetValueOrDefault(opportunityKey);
                var items = candidates is null
                    ? []
                    : candidates
                        .Values
                        .OrderBy(item => item.Sequence)
                        .Select(item => item.ItemName)
                        .ToArray();
                var recovery = items.Length == 0
                    ? knownOwnership
                        ? $"{ownerName} recovered no cargo."
                        : $"{ownerName}'s retained cargo details are unavailable."
                    : $"{ownerName} recovered {string.Join("; ", items)}.";
                var resolution = ExtractEncounterResolution(entry.FactsText);
                var safeFacts = entry.Kind == "ItemAllocated" && items.Length > 0
                    ? recovery
                    : resolution is null
                    ? $"Search complete at {entry.Location ?? "the current location"}. {recovery}"
                    : $"Search complete at {entry.Location ?? "the current location"}. {resolution}: {recovery}";
                if (!string.IsNullOrWhiteSpace(entry.Reason))
                    safeFacts += $" {entry.Reason}";
                safeFacts = safeFacts.Trim();
                return entry with
                {
                    Text = entry.Kind == "ItemAllocated"
                            || entry.ChoiceOrOutcomeToken == "search_here"
                        ? entry.Text
                        : ReplaceProjectedFacts(
                            entry.Text,
                            entry.FactsText,
                            safeFacts,
                            ProjectOwnerSafeCompactText(
                                entry,
                                items,
                                knownOwnership)),
                    FactsText = safeFacts
                };
            })
            .Select(entry => entry with
            {
                EventPresentation = entry.EventPresentation ??
                    DiaryEventRouting.Presentation(
                        entry.Kind,
                        entry.Channel,
                        entry.Kind is "CrossedPaths" or "SharedExtractionCalled"
                            ? 2
                            : 1)
            })
            .ToArray();
        return includeTechnicalDiagnostics
            ? sanitized
            : sanitized
                .Select(entry => ProjectPlayerSafeJournalEntry(
                    entry,
                    knownDisplayNames))
                .ToArray();
    }

    private static HandlerJournalEntryView ProjectPlayerSafeJournalEntry(
        HandlerJournalEntryView entry,
        IReadOnlyList<string>? knownDisplayNames = null) =>
        entry with
        {
            SourceEventId =
                $"private:{entry.Sequence}:{entry.Kind}:{entry.At.ToUnixTimeMilliseconds()}",
            RaidId = null,
            Destination = null,
            DurationSeconds = null,
            ItemInstanceId = null,
            OpportunityId = null,
            ThreadId = null,
            Text = ProjectPlayerSafeJournalText(entry, knownDisplayNames),
            FactsText = null,
            Flavor = null,
            NarrativeSource = "CanonFallback",
            EnrichmentStatus = "NotRequested",
            EnrichmentReason = null
        };

    private static string ProjectPlayerSafeJournalText(
        HandlerJournalEntryView entry,
        IReadOnlyList<string>? knownDisplayNames = null)
    {
        const string asideMarker = "\nRaider: ";
        const string leadingAsideMarker = "Raider: ";
        var text = entry.Text;
        var asideIndex = text.LastIndexOf(asideMarker, StringComparison.Ordinal);
        var hasLeadingAside =
            asideIndex < 0 &&
            text.StartsWith(leadingAsideMarker, StringComparison.Ordinal);
        var facts = hasLeadingAside
            ? string.Empty
            : asideIndex < 0
                ? text
                : text[..asideIndex];
        var aside = hasLeadingAside
            ? text[leadingAsideMarker.Length..]
            : asideIndex < 0
                ? string.Empty
                : text[(asideIndex + asideMarker.Length)..];
        facts = knownDisplayNames is { Count: > 0 }
            ? ReplaceRaiderDisplayNames(facts, knownDisplayNames)
            : ReplaceHistoricalRaiderDisplayNames(facts);
        aside = knownDisplayNames is { Count: > 0 }
            ? ReplaceRaiderDisplayNames(aside, knownDisplayNames)
            : ReplaceHistoricalRaiderDisplayNames(aside);
        var main = facts;
        if (entry.Kind is "HandlerAction" or "HandlerSupportAction")
        {
            if (entry.SourceEventId.EndsWith(":rejected", StringComparison.Ordinal) ||
                entry.SourceEventId.EndsWith(":insufficient_signal", StringComparison.Ordinal) ||
                facts.StartsWith("rejected:", StringComparison.Ordinal) ||
                facts.StartsWith("insufficient_signal:", StringComparison.Ordinal))
                return CombinePlayerFactAndAside(facts, aside);
            var actionText = facts.ToUpperInvariant();
            if (actionText.Contains("CALM", StringComparison.Ordinal))
                main = "The Handler's Calm Signal is committed.";
            else if (actionText.Contains("PRESSURE", StringComparison.Ordinal))
                main = "The Handler's Pressure Signal is committed.";
            else if (actionText.Contains("CALL EXTRACT", StringComparison.Ordinal) ||
                     actionText.Contains("CALLEXTRACT", StringComparison.Ordinal))
                main = "The Handler's Call Extract Signal is committed.";
            else if (actionText.Contains("SPEND", StringComparison.Ordinal))
                main = "The Handler's Spend Signal is committed.";
            else if (actionText.Contains("SAVE", StringComparison.Ordinal))
                main = "The Handler's Save Signal is committed.";
        }
        else if (entry.Kind == "PersonalityChanged")
        {
            var delta = Regex.Match(
                facts,
                @"\A(.+): Greed -?\d+ -> -?\d+; Mood -?\d+ -> -?\d+; resilience (?:-?\d+ -> -?\d+|-?\d+)\.\z");
            if (delta.Success)
                main = $"{delta.Groups[1].Value}.";
        }
        else if (entry.Kind == "ExtractionDecision")
        {
            var decision = Regex.Match(
                facts,
                @"\A(.+): .+ exit chance; (heading for extraction|staying for now)\. Greed -?\d+\.\z");
            if (decision.Success)
                main = decision.Groups[2].Value == "heading for extraction"
                    ? "I head for extraction."
                    : "I stay for now.";
        }
        else if (entry.Kind == "AreaDiary")
        {
            main = Regex.Replace(
                Regex.Replace(
                    facts,
                    @" No loot, damage or new actor created\.\z",
                    string.Empty),
                @" [^.]+ is also actually present here\.\z",
                string.Empty);
        }
        else if (entry.Kind == "Travel")
        {
            main = Regex.Replace(facts, @" ETA \d+s\.", string.Empty);
        }
        else if (entry.Kind == "AreaActivityStarted")
        {
            main = Regex.Replace(facts, @" \(\d+s\)", string.Empty);
        }
        else if (entry.Kind == "ConsumableUsed")
        {
            main = $"I use {entry.ItemName ?? "a carried supply"}.";
        }
        else if (entry.Kind == "ShieldAbsorbed")
        {
            main = "I let the shield take the complaint.";
        }
        else if (entry.Kind == "UnmitigatedDamage")
        {
            main = "I take the hit.";
        }
        else if (entry.Kind == "RobotRound")
        {
            main = "I trade another complaint with the A.R.C. unit.";
        }
        else if (entry.Kind == "HazardWarning")
        {
            main = $"I am warned about trouble at {entry.Location ?? "the site"}.";
        }
        else if (entry.Kind == "ConditionImpact")
        {
            main = $"The local condition reaches me at {entry.Location ?? "the site"}.";
        }

        main = Regex.Replace(
            main,
            @"(^|\n)\[(?:DRAFT|PRESENTATION)\]\s*",
            "$1");
        return CombinePlayerFactAndAside(main, aside);
    }

    private static string CombinePlayerFactAndAside(string fact, string aside) =>
        string.IsNullOrEmpty(aside)
            ? fact
            : $"{fact}{(string.IsNullOrEmpty(fact) ? string.Empty : "\nRaider: ")}{aside}";

    private static string ReplaceRaiderDisplayNames(
        string text,
        IReadOnlyList<string>? displayNames)
    {
        foreach (var displayName in displayNames ?? [])
        {
            if (string.IsNullOrWhiteSpace(displayName))
                continue;
            text = text.Replace(
                displayName,
                CallsignFromDisplayName(displayName),
                StringComparison.Ordinal);
        }
        return text;
    }

    private static string ReplaceHistoricalRaiderDisplayNames(string text)
    {
        text = Regex.Replace(
            text,
            @"\b[\p{L}'-]+\s+""(?<callsign>[^""]{1,24})""\s+[\p{L}'-]+\b",
            match =>
            {
                var callsign = match.Groups["callsign"].Value;
                return callsign.All(character =>
                    char.IsLetterOrDigit(character)
                    || character is ' ' or '-' or '\'' or '.')
                    ? callsign
                    : "Raider";
            },
            RegexOptions.CultureInvariant);
        return Regex.Replace(
            text,
            @"\bDesperanza Raider (?<number>\d+)\b",
            match => $"Raider {match.Groups["number"].Value}",
            RegexOptions.CultureInvariant);
    }

    private static void AddOwnedItem<TKey>(
        IDictionary<TKey, Dictionary<string, (long Sequence, string ItemName)>> groups,
        TKey key,
        OwnedJournalAllocation allocation)
    {
        if (!groups.TryGetValue(key, out var items))
        {
            items = new Dictionary<string, (long Sequence, string ItemName)>(
                StringComparer.Ordinal);
            groups.Add(key, items);
        }
        var identity = !string.IsNullOrWhiteSpace(allocation.ItemInstanceId)
            ? $"instance:{allocation.ItemInstanceId}"
            : $"{allocation.SourceEventId}:{allocation.ItemName}";
        items.TryAdd(identity, (allocation.Sequence, allocation.ItemName));
    }

    private static string ProjectOwnerSafeCompactText(
        HandlerJournalEntryView entry,
        string[] items,
        bool knownOwnership)
    {
        var fact = items.Length > 0
            ? LootSentence(entry.Location, items)
            : knownOwnership
                ? $"I finish the search at {entry.Location ?? "the site"}; my Backpack is unchanged."
                : $"I finish the search at {entry.Location ?? "the site"}; the retained cargo record is unavailable.";
        if (DiaryPacingState.TrySplitAside(entry.Text, out _, out var aside))
            fact += $"\nRaider: {aside}";
        return fact;
    }

    private static string? ExtractEncounterResolution(string? facts)
    {
        if (string.IsNullOrWhiteSpace(facts))
            return null;
        var resolutions = new[] { "Cooperation", "Contest", "SoloSearch" };
        return resolutions.FirstOrDefault(
            resolution => facts.Contains(resolution, StringComparison.Ordinal));
    }

    private static RaidProjection SanitizeRaidProjectionForPlayer(
        RaidProjection projection,
        string playerId,
        bool includeTechnicalDiagnostics = true)
    {
        var owner = projection.Players.Single(player =>
            player.PlayerId == playerId);
        var safeEvents = projection.Events
            .Select(raidEvent => ProjectOwnerSafeEvent(
                projection,
                owner,
                raidEvent,
                includeTechnicalDiagnostics))
            .ToArray();
        var publicParticipantIds = projection.Players
            .Select((player, index) => new
            {
                Actual = player.PlayerId,
                Public = player.PlayerId == playerId
                    ? playerId
                    : $"nearby:{index + 1}"
            })
            .ToDictionary(
                participant => participant.Actual,
                participant => participant.Public,
                StringComparer.Ordinal);
        return projection with
        {
            Events = safeEvents
                .Select(evt => includeTechnicalDiagnostics
                    ? evt
                    : evt with
                    {
                        ParticipantIds = evt.ParticipantIds
                            .Select(id => publicParticipantIds.GetValueOrDefault(id, "nearby"))
                            .ToArray()
                    })
                .ToArray(),
            Players = projection.Players
                .Select(player => player.PlayerId == playerId || includeTechnicalDiagnostics
                    ? player
                    : player with
                    {
                        PlayerId = publicParticipantIds[player.PlayerId],
                        DisplayName = CallsignFromDisplayName(player.DisplayName),
                        PrimaryTrait = "Undisclosed",
                        Destination = null,
                        ActivityEndsAt = null
                    })
                .ToArray(),
            Robot = includeTechnicalDiagnostics
                ? projection.Robot
                : projection.Robot with
                {
                    NextRoundAt = null,
                    ParticipantIds = projection.Robot.ParticipantIds
                        .Select(id => publicParticipantIds.GetValueOrDefault(id, "nearby"))
                        .ToArray()
                },
            Opportunities = projection.Opportunities
                .Select(opportunity => includeTechnicalDiagnostics
                    ? opportunity
                    : opportunity with
                    {
                        ClosesAt = null,
                        ParticipantIds = opportunity.ParticipantIds
                            .Select(id => publicParticipantIds.GetValueOrDefault(id, "nearby"))
                            .ToArray()
                    })
                .ToArray(),
            RobotEncounter = !includeTechnicalDiagnostics &&
                projection.RobotEncounter is not null
                    ? projection.RobotEncounter with
                    {
                        ParticipantIds = projection.RobotEncounter.ParticipantIds
                            .Select(id => publicParticipantIds.GetValueOrDefault(id, "nearby"))
                            .ToArray(),
                        Damage = []
                    }
                    : projection.RobotEncounter,
            ActiveExtractionParticipantIds = !includeTechnicalDiagnostics &&
                projection.ActiveExtractionParticipantIds is not null
                    ? projection.ActiveExtractionParticipantIds
                        .Select(id => publicParticipantIds.GetValueOrDefault(id, "nearby"))
                        .ToArray()
                    : projection.ActiveExtractionParticipantIds,
            Encounters = projection.Encounters
                .Select(encounter => encounter with
                {
                    ParticipantIds = includeTechnicalDiagnostics
                        ? encounter.ParticipantIds
                        : encounter.ParticipantIds
                            .Select(id => publicParticipantIds.GetValueOrDefault(id, "nearby"))
                            .ToArray(),
                    Factors = includeTechnicalDiagnostics
                        ? encounter.Factors
                            .Where(factor => factor.PlayerId == playerId)
                            .ToArray()
                        : [],
                    Awards = encounter.Awards
                        .Where(award => award.RecipientId == playerId)
                        .ToArray()
                })
                .ToArray(),
            RecentThreads = projection.RecentThreads?
                .Select(thread => ProjectOwnerSafeThread(
                    thread,
                    owner,
                    projection.Events,
                    safeEvents,
                    includeTechnicalDiagnostics))
                .ToArray(),
            CurrentThread = includeTechnicalDiagnostics || projection.CurrentThread is null
                ? projection.CurrentThread
                : ProjectOwnerSafeThread(
                    projection.CurrentThread,
                    owner,
                    projection.Events,
                    safeEvents,
                    includeTechnicalDiagnostics)
        };
    }

    private static RaidEventView ProjectOwnerSafeEvent(
        RaidProjection projection,
        PlayerView owner,
        RaidEventView raidEvent,
        bool includeTechnicalDiagnostics = true)
    {
        var safeEvent = raidEvent;
        if (raidEvent.Kind is "SearchCompleted" or "EncounterResolved")
        {
            var ownAwards = projection.Events
                .Where(candidate =>
                    candidate.Kind == "ItemAllocated" &&
                    candidate.OpportunityId == raidEvent.OpportunityId &&
                    candidate.ParticipantIds.Contains(owner.PlayerId))
                .OrderBy(candidate => candidate.Sequence)
                .Select(candidate => candidate.ItemName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Cast<string>()
                .ToArray();
            var recovery = ownAwards.Length == 0
                ? $"{owner.DisplayName} recovered no cargo."
                : $"{owner.DisplayName} recovered {string.Join("; ", ownAwards)}.";
            var resolution = raidEvent.Kind == "EncounterResolved"
                ? projection.Encounters
                    .FirstOrDefault(encounter =>
                        encounter.ResolvedAt == raidEvent.At &&
                        encounter.ParticipantIds.Contains(owner.PlayerId))
                    ?.Resolution
                : null;
            var safeFacts = resolution is null
                ? $"Search complete at {raidEvent.Location ?? projection.Location}. {recovery}"
                : $"Search complete at {raidEvent.Location ?? projection.Location}. {resolution}: {recovery}";
            if (!string.IsNullOrWhiteSpace(raidEvent.Reason))
                safeFacts += $" {raidEvent.Reason}";
            safeFacts = safeFacts.Trim();

            safeEvent = raidEvent with
            {
                Text = raidEvent.ChoiceOrOutcomeToken == "search_here"
                    ? raidEvent.Text
                    : ReplaceProjectedFacts(
                        raidEvent.Text,
                        raidEvent.FactsText,
                        safeFacts),
                FactsText = safeFacts
            };
        }
        if (includeTechnicalDiagnostics)
            return safeEvent;
        return safeEvent with
        {
            Text = ProjectPlayerSafeJournalText(new HandlerJournalEntryView(
                safeEvent.Sequence,
                $"raid:{projection.RaidId}:{safeEvent.Sequence}",
                projection.RaidId,
                safeEvent.At,
                safeEvent.Kind,
                safeEvent.Channel,
                safeEvent.Text,
                Location: safeEvent.Location,
                Activity: safeEvent.Activity,
                ItemName: safeEvent.ItemName)),
            Destination = null,
            DurationSeconds = null,
            RobotDamageTaken = null,
            ItemInstanceId = null,
            OpportunityId = null,
            ThreadId = null,
            FactsText = null,
            Flavor = null,
            NarrativeSource = "CanonFallback",
            EnrichmentStatus = "NotRequested",
            EnrichmentReason = null
        };
    }

    private static ActivityThreadView ProjectOwnerSafeThread(
        ActivityThreadView thread,
        PlayerView owner,
        IReadOnlyList<RaidEventView> rawEvents,
        IReadOnlyList<RaidEventView> safeEvents,
        bool includeTechnicalDiagnostics)
    {
        if (includeTechnicalDiagnostics)
        {
            var diagnosticOutcome = safeEvents
                .LastOrDefault(candidate =>
                    candidate.ThreadId == thread.ThreadId &&
                    candidate.ParticipantIds.Contains(owner.PlayerId) &&
                    candidate.Kind is "SearchCompleted" or "EncounterResolved");
            var diagnosticReplacements = rawEvents
                .Zip(
                    safeEvents,
                    (original, safe) => (Original: original, Safe: safe))
                .Where(pair =>
                    pair.Original.ThreadId == thread.ThreadId &&
                    pair.Original.ParticipantIds.Contains(owner.PlayerId))
                .GroupBy(pair => pair.Original.Text, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => group.Last().Safe.Text,
                    StringComparer.Ordinal);
            var diagnosticSummary = diagnosticOutcome?.FactsText ?? thread.Summary;
            return thread with
            {
                Summary = diagnosticSummary,
                Logs = thread.Logs
                    .Select(log =>
                    {
                        if (diagnosticReplacements.TryGetValue(
                                log, out var replacement))
                            return replacement;
                        return log == thread.Summary ? diagnosticSummary : log;
                    })
                    .ToArray()
            };
        }

        var pairedEvents = rawEvents
            .Zip(safeEvents, (original, safe) => (Original: original, Safe: safe))
            .ToArray();
        var outcome = pairedEvents
            .LastOrDefault(pair =>
                pair.Original.ThreadId == thread.ThreadId &&
                pair.Original.ParticipantIds.Contains(owner.PlayerId) &&
                pair.Original.Kind is "SearchCompleted" or "EncounterResolved");
        var eventReplacements = pairedEvents
            .Where(pair => pair.Original.ParticipantIds.Contains(owner.PlayerId))
            .SelectMany(pair =>
                new[]
                    {
                        pair.Original.Text,
                        pair.Original.NarrationText,
                        pair.Original.FactsText
                    }
                    .Where(text => !string.IsNullOrWhiteSpace(text))
                    .Select(text => (
                        Text: text!,
                        Replacement: FactsOnly(pair.Safe.Text))))
            .GroupBy(pair => pair.Text, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Last().Replacement,
                StringComparer.Ordinal);
        var summary = outcome.Safe?.FactsText is { Length: > 0 } safeFacts
            ? safeFacts
            : outcome.Safe is not null
                ? FactsOnly(outcome.Safe.Text)
                : eventReplacements.GetValueOrDefault(thread.Summary);
        summary ??= PlayerSafeThreadSummary(thread);
        var logs = thread.Logs
            .Select(log => eventReplacements.GetValueOrDefault(log))
            .Where(log => !string.IsNullOrWhiteSpace(log))
            .Cast<string>()
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return thread with
        {
            Title = PlayerSafeThreadTitle(thread),
            Summary = summary,
            Logs = logs,
            EndingLine = thread.EndingLine is null ? null : summary,
            InterruptedLine = thread.InterruptedLine is null
                ? null
                : "The activity stops before completion."
        };
    }

    private static ActivityThreadView ProjectPlayerSafeThread(ActivityThreadView thread)
    {
        var summary = PlayerSafeThreadSummary(thread);
        return thread with
        {
            Title = PlayerSafeThreadTitle(thread),
            Summary = summary,
            Logs = [],
            EndingLine = thread.EndingLine is null ? null : summary,
            InterruptedLine = thread.InterruptedLine is null
                ? null
                : "The activity stops before completion."
        };
    }

    private static string PlayerSafeThreadTitle(ActivityThreadView thread) =>
        thread.Kind switch
        {
            "Travel" => "Travel",
            "Search" => "Current search",
            "RobotCombat" => "Robot encounter",
            "Packing" => "Securing salvage",
            "Recovery" => "Recovery",
            "Extraction" => "Extraction",
            "Survival" => "Survival",
            "AreaActivity" => "Hub or field activity",
            _ => "Current activity"
        };

    private static string PlayerSafeThreadSummary(ActivityThreadView thread)
    {
        var location = thread.Location;
        if (thread.Summary == NarrationContent.Default.Format(
                "simulation.interrupted-by-extraction-decision-no"))
            return "The activity stops before completion.";
        var completed = thread.Status.Equals(
            "Completed",
            StringComparison.OrdinalIgnoreCase);
        return thread.Kind switch
        {
            "Travel" => completed
                ? $"I finish the route at {location}."
                : $"I continue the route near {location}.",
            "Search" => completed
                ? $"I finish the search at {location}."
                : $"I continue the search at {location}.",
            "RobotCombat" => completed
                ? "The A.R.C. encounter is committed."
                : "The A.R.C. encounter continues.",
            "Packing" => completed
                ? "I finish securing the haul."
                : "I secure the current haul.",
            "Recovery" => completed
                ? "I finish recovering."
                : "I catch my breath before moving.",
            "Extraction" => completed
                ? "I complete the extraction step."
                : "I continue the extraction plan.",
            "Survival" => completed
                ? "The critical recovery phase is over."
                : "I remain in a critical recovery phase.",
            "AreaActivity" => completed
                ? $"I finish the activity at {location}."
                : $"I continue the activity at {location}.",
            _ => completed
                ? $"I finish the current activity at {location}."
                : $"I continue the current activity at {location}."
        };
    }

    private static string ReplaceProjectedFacts(
        string originalText,
        string? originalFacts,
        string safeFacts,
        string? fallbackText = null)
    {
        if (!string.IsNullOrWhiteSpace(originalFacts))
        {
            var index = originalText.IndexOf(
                originalFacts,
                StringComparison.Ordinal);
            if (index >= 0)
            {
                return string.Concat(
                    originalText.AsSpan(0, index),
                    safeFacts,
                    originalText.AsSpan(index + originalFacts.Length));
            }
        }
        return fallbackText ?? safeFacts;
    }

    private QuietLineContext BuildQuietLineContext(
        HandlerState handler,
        RaidProjection? raid,
        ActivityThreadView? thread,
        DateTimeOffset at)
    {
        var phase = thread?.Kind switch
        {
            "Recovery" or "Survival" => QuietPhase.Recovering,
            _ when handler.IsHome
                && handler.DutyEnabled
                && handler.HomeAvailableAt is { } readyAt
                && readyAt <= at
                && handler.PendingErrands.Count == 0
                    => QuietPhase.Gate,
            _ when handler.IsHome
                => QuietPhase.Hub,
            _ => QuietPhase.InRaidLull
        };
        return new QuietLineContext(
            phase,
            HasStash: handler.Stash.Count > 0,
            HasRecentRaid: handler.LastReturnSummary is not null,
            HasTraderStock: handler.IsHome
                && TraderStockAt(at).AvailableQuantities.Values.Any(quantity => quantity > 0),
            LowCondition: raid is not null
                && raid.MyMaxHealth > 0
                && raid.MyHealth * 4 <= raid.MyMaxHealth);
    }

    private static NowView ProjectNow(
        HandlerState handler,
        RaidProjection? raid,
        ActivityThreadView? homeThread,
        IReadOnlyList<HubResidentView> hubResidents,
        ActivitySelector? activitySelector,
        DateTimeOffset at)
    {
        if (handler.IsHome)
        {
            if (handler.MedicalWingRecovery is { RecoveredAt: null } recovery)
            {
                var elapsed = Math.Max(0, (at - recovery.StartedAt).TotalSeconds);
                var duration = Math.Max(1, (recovery.DeadlineAt - recovery.StartedAt).TotalSeconds);
                var progress = (int)Math.Clamp(elapsed * 1000 / duration, 0, 1000);
                var stageId = MedicalWingStageId(recovery, at);
                var selected = activitySelector?.TrySelect(new ActivitySelectionRequest(
                    $"{recovery.RecoveryId}:now",
                    "KNOCKED_OUT",
                    Subphase: "medical-wing",
                    PrimaryTrait: handler.PrimaryTrait.ToString(),
                    RemainingSeconds: (int)Math.Max(0,
                        (recovery.DeadlineAt - at).TotalSeconds),
                    RecentLines: BuildRecoverySelectionHistory(recovery),
                    RecentActivityFamilies: recovery.DiarySelectionFamilies?
                        .Take(5)
                        .ToArray() ?? [],
                    StageId: stageId));
                var stageIndex = progress < 333 ? 1 : progress < 667 ? 2 : 3;
                var activity = selected is null
                    ? null
                    : new ActivityView(
                        "Medical Wing",
                        selected.Stage.Caption,
                        "Desperanza Medical Wing",
                        progress,
                        stageIndex,
                        3,
                        recovery.StartedAt,
                        recovery.DeadlineAt);
                return new NowView(
                    "Medical Wing",
                    "I am too weak to leave the Medical Wing.",
                    progress,
                    "time",
                    recovery.DeadlineAt,
                    recovery.StartedAt,
                    Activity: activity);
            }
            if (handler.DutyEnabled && handler.AdmissionWatchdogWarnedAt is not null)
            {
                return new NowView(
                    "Gate delayed",
                    handler.PreparationCompletedVisit != handler.HomeVisit
                        ? "My errands ran out, but the ready stamp never arrived."
                        : "The gate has my paperwork; the next departure is taking its time.",
                    0,
                    "time",
                    StartedAt: handler.HomeAvailableAt);
            }
            if (homeThread is null)
            {
                var ready = handler.DutyEnabled
                    && handler.HomeAvailableAt is { } availableAt
                    ? availableAt <= at
                    : false;
                var startedAt = handler.HomeArrivedAt
                    ?? handler.HomeAvailableAt?.AddMinutes(-10)
                    ?? at;
                var noThreadSentence = handler.DutyEnabled
                    ? ready
                        ? "I have the papers for the next departure."
                        : "I am settled in Desperanza until the next departure."
                    : "I am home while future departures stay paused.";
                var noThreadHomePhase = handler.LastReturnSummary is not null
                    && handler.HomeArrivedAt is { } initialReturnAt
                    && at - initialReturnAt < ErrandRecovery
                        ? "Returning"
                        : ready ? "Gate" : "Hub";
                return new NowView(
                    noThreadHomePhase,
                    AppendHubResidents(noThreadSentence, handler, hubResidents),
                    TimeProgress(startedAt, handler.HomeAvailableAt, at),
                    "time",
                    handler.HomeAvailableAt,
                    startedAt);
            }
            var threadHomePhase = handler.LastReturnSummary is not null
                && handler.HomeArrivedAt is { } threadReturnAt
                && at - threadReturnAt < ErrandRecovery
                ? "Returning"
                : homeThread.Title.Contains("Desperanza gate", StringComparison.Ordinal)
                || handler.DutyEnabled
                    && handler.HomeAvailableAt is { } homeReadyAt
                    && homeReadyAt <= at
                    ? "Gate"
                    : "Hub";
            var hubSentence = FirstSentences(homeThread.Summary, 1);
            return new NowView(
                threadHomePhase,
                AppendHubResidents(hubSentence, handler, hubResidents),
                homeThread.Activity?.ProgressPermille
                    ?? TimeProgress(homeThread.StartedAt, homeThread.EndsAt, at),
                "time",
                homeThread.EndsAt,
                homeThread.StartedAt,
                Activity: homeThread.Activity);
        }

        if (raid is null)
            return new NowView(
                "Hub",
                "I am in Desperanza until the next departure.",
                0,
                "time",
                StartedAt: handler.HomeArrivedAt);

        var player = raid.Players.Single(candidate => candidate.PlayerId == handler.PlayerId);
        var thread = raid.CurrentThread;
        if (thread is { Kind: "RobotCombat" })
        {
            var rounds = raid.Robot.RoundsResolved;
            var limit = raid.Condition is null
                ? 3
                : RaidConditions.Profile(raid.Condition.Danger).RobotRounds;
            var robotName = DisplayRobotName(raid.Robot.RobotId, raid.Robot.Name);
            return new NowView(
                $"Encounter · {robotName} · round "
                    + $"{Math.Min(rounds + 1, limit)} of {limit}",
                $"I am fighting {robotName} at {DisplayLocation(raid.Robot.Location)}.",
                Math.Clamp(rounds * 1000 / Math.Max(1, limit), 0, 1000),
                "rounds",
                raid.Robot.NextRoundAt,
                thread.StartedAt,
                new NowEncounterView(
                    robotName,
                    Math.Clamp(
                        raid.Robot.Health * 1000 / Math.Max(1, raid.Robot.MaxHealth),
                        0,
                        1000),
                    Math.Clamp(
                        raid.MyHealth * 1000 / Math.Max(1, raid.MyMaxHealth),
                        0,
                        1000),
                    raid.MyShieldMaxCharge > 0
                        ? Math.Clamp(
                            raid.MyShieldCharge * 1000 / raid.MyShieldMaxCharge,
                            0,
                            1000)
                        : null),
                RaidCurrentAction: ProjectRaidCurrentAction(
                    raid, handler.PlayerId, $"Fighting {robotName}"));
        }

        var location = DisplayLocation(player.Location);
        var destination = DisplayLocation(player.Destination ?? raid.Location);
        var activityPhase = PlayerPresentation.RaidPhase(player, thread);
        var phase = activityPhase switch
        {
            "Pod ride" => "Deploying",
            "Search" => $"Searching · {location}",
            "Area activity" => $"Surveying · {location}",
            "Packing" => "Packing",
            "Recovery" => "Recovering",
            "Extraction" => "Extracting",
            _ => activityPhase
        };
        var sentence = activityPhase switch
        {
            "Pod ride" => $"I am riding the Tube Routes toward {destination}.",
            "Travel" => $"I am heading from {location} to {destination}.",
            "Search" => $"I am searching the {location}; the bag remains professionally undecided.",
            "Area activity" => $"I am {player.Activity.ToLowerInvariant()} around {location}.",
            "Packing" => $"I am packing the haul at {location}.",
            "Recovery" => $"I am catching my breath at {location}.",
            "Extraction" when player.Activity == "WaitingToDepart" =>
                $"I am boarding for Desperanza from {location}.",
            "Extraction" => $"I am heading for the service elevator at {location}.",
            "Settled" => player.Activity == "Extracted"
                ? "I am back in Desperanza; the result is in Records."
                : "I am under medbay observation after being Knocked out.",
            _ => $"I am moving through {location}."
        };
        var nearby = raid.Players
            .Where(candidate => PlayerPresentation.IsCoPresent(
                player,
                candidate,
                raid.ActiveExtractionParticipantIds))
            .Select(candidate => CallsignFromDisplayName(candidate.DisplayName))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (nearby.Length > 0)
            sentence += nearby.Length == 1
                ? $" {nearby[0]} is here too; the corridor has witnesses."
                : $" {string.Join(", ", nearby)} are here too; the corridor has a committee.";
        var endsAt = thread?.EndsAt ?? player.ActivityEndsAt;
        return new NowView(
            phase,
            sentence,
            thread is null
                ? 0
                : TimeProgress(thread.StartedAt, endsAt, at),
            "time",
            endsAt,
            thread?.StartedAt,
            RaidCurrentAction: ProjectRaidCurrentAction(
                raid, handler.PlayerId, phase));
    }

    private static RaidCurrentActionView? ProjectRaidCurrentAction(
        RaidProjection raid,
        string ownerPlayerId,
        string action)
    {
        if (!raid.LifeEnabled)
            return null;
        var owner = raid.Players.Single(player =>
            player.PlayerId == ownerPlayerId);
        int committedParticipants;
        if (raid.ActiveExtractionParticipantIds is { Count: > 0 } extractionIds &&
            extractionIds.Contains(owner.PlayerId, StringComparer.Ordinal))
        {
            committedParticipants = extractionIds.Count;
        }
        else if (raid.Robot.Status == "Active" &&
            owner.Activity == "FightingRobot" &&
            owner.Location == raid.Robot.Location &&
            raid.Robot.ParticipantIds.Contains(owner.PlayerId, StringComparer.Ordinal))
        {
            committedParticipants = raid.Players.Count(player =>
                player.Activity == "FightingRobot" &&
                player.Location == raid.Robot.Location &&
                raid.Robot.ParticipantIds.Contains(
                    player.PlayerId, StringComparer.Ordinal));
        }
        else
        {
            committedParticipants = 1 + raid.Players.Count(player =>
                player.PlayerId != owner.PlayerId &&
                PlayerPresentation.IsCoPresent(
                    owner,
                    player,
                    raid.ActiveExtractionParticipantIds));
        }
        var participantLabel = committedParticipants switch
        {
            1 => "1 Raider present",
            _ => $"{committedParticipants} Raiders present"
        };
        return new RaidCurrentActionView(
            DisplayLocation(raid.MapId ?? "Surface route"),
            DisplayLocation(raid.ZoneName ?? raid.Location),
            DisplayLocation(raid.ExactLocation ?? owner.Location),
            action,
            participantLabel,
            raid.DeadlineStage?.Label ?? "Sky clear");
    }

    private static string DisplayLocation(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "the field";
        var words = value.Replace('_', ' ').Replace('-', ' ')
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", words.Select(word =>
            char.ToUpperInvariant(word[0]) + word[1..]));
    }

    private static string AppendHubResidents(
        string sentence,
        HandlerState handler,
        IReadOnlyList<HubResidentView> residents)
    {
        var callsigns = residents
            .Where(resident => resident.Slot != handler.Slot)
            .Select(resident => CallsignFromDisplayName(resident.DisplayName))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return callsigns.Length switch
        {
            0 => sentence,
            1 => $"{sentence} {callsigns[0]} is here too; we leave the bench unclaimed.",
            _ => $"{sentence} {string.Join(", ", callsigns)} are here too; "
                + "the bench has acquired witnesses."
        };
    }

    internal static string CallsignFromDisplayName(
        string displayName) =>
        PlayerPresentation.Callsign(displayName);

    private static string DisplayRobotName(string robotId, string robotName)
    {
        foreach (var danger in new[] { "Low", "Medium", "High" })
        {
            var profile = RaidConditions.Profile(danger);
            if (profile.RobotId.Equals(robotId, StringComparison.OrdinalIgnoreCase))
                return profile.RobotName;
        }
        return robotName.Contains('_')
            || robotName.Contains('-')
                ? DisplayLocation(robotName)
                : robotName;
    }

    private static LoadoutView? ProjectLoadout(
        HandlerState handler,
        RaidProjection? raid,
        OwnedWeapon? equippedWeapon)
    {
        if (handler.IsHome || raid is null || equippedWeapon is null)
            return null;
        var shielded = raid.MyShieldTier is not (null or "None");
        return new LoadoutView(
            shielded && handler.Shield.HasShield
                ? Domain.ShopCatalog.GetShield(handler.Shield.Tier).Name
                : null,
            shielded && raid.MyShieldMaxCharge > 0
                ? Math.Clamp(raid.MyShieldCharge * 1000 / raid.MyShieldMaxCharge, 0, 1000)
                : null,
            shielded
                ? Math.Clamp((int)Math.Round(raid.MyShieldDurability * 10), 0, 1000)
                : null,
            equippedWeapon.Name,
            Math.Clamp(
                equippedWeapon.CurrentDurability * 1000 /
                    Math.Max(1, equippedWeapon.MaxDurability),
                0,
                1000),
            raid.MyFieldSupplies?
                .Where(supply => supply.Quantity > 0)
                .Select(supply => new LoadoutSupplyView(supply.Name, supply.Quantity))
                .ToArray() ?? []);
    }

    private IReadOnlyList<ActionAvailabilityView> ProjectActionAvailability(
        HandlerState handler,
        RaidProjection? raid,
        DateTimeOffset? nextSignalAt,
        DateTimeOffset at)
    {
        var inField = !handler.IsHome && handler.CurrentRaidId is not null && raid is not null;
        var world = inField && raids.Find(handler.CurrentRaidId!) is { } raidState
            ? raidState.Simulation
            : null;
        var pendingFieldAction = inField && world is not null &&
            world.HasPendingHandlerAction(handler.PlayerId);
        var signalReason = nextSignalAt is { } next
            ? $"Not enough Signal — next point in {RelativeWait(next, at)}."
            : "Not enough Signal.";
        var actions = new List<ActionAvailabilityView>(7);
        var canReadyUp = handler.IsHome &&
            (!handler.DutyEnabled || handler.HomeAvailableAt > at);
        var inMedicalWing = handler.MedicalWingRecovery is { RecoveredAt: null };

        if (inMedicalWing)
            actions.Add(new("ReadyUp", false, "medical_wing",
                "Unavailable while the Raider is in the Medical Wing.", ReadyUpSignalCost));
        else if (!handler.IsHome)
            actions.Add(new("ReadyUp", false, "field_only_home", "Only available in Desperanza.", ReadyUpSignalCost));
        else if (!canReadyUp)
            actions.Add(new("ReadyUp", false, "already_queued", "Already queued for the next admission.", ReadyUpSignalCost));
        else if (handler.SignalCurrent < ReadyUpSignalCost)
            actions.Add(new("ReadyUp", false, "insufficient_signal", signalReason, ReadyUpSignalCost));
        else
            actions.Add(new("ReadyUp", true, "available", "Available now.", ReadyUpSignalCost));

        foreach (var action in new[] { ("Calm", 1), ("Pressure", 1) })
        {
            var reason = FieldActionReason(
                action.Item1, action.Item2, inField, pendingFieldAction,
                handler.SignalCurrent, signalReason);
            actions.Add(new(action.Item1, reason.Code == "available", reason.Code, reason.Text, action.Item2));
        }

        var canCall = inField && world?.CanCallExtract(handler.PlayerId) == true;
        if (!inField)
            actions.Add(new("CallExtract", false, "field_only",
                "Field actions open when the Raider deploys.", 3));
        else if (pendingFieldAction)
            actions.Add(new("CallExtract", false, "pending",
                "A previous Signal is still resolving.", 3));
        else if (handler.SignalCurrent < 3)
            actions.Add(new("CallExtract", false, "insufficient_signal", signalReason, 3));
        else if (!canCall)
            actions.Add(new("CallExtract", false, "extraction_in_progress",
                "Extraction is already requested or the vehicle is here.", 3));
        else
            actions.Add(new("CallExtract", true, "available", "Available now.", 3));

        var canBoard = inField && world?.CanDepartExtraction(handler.PlayerId) == true;
        actions.Add(new(
            "Board",
            canBoard && !pendingFieldAction,
            canBoard && !pendingFieldAction
                ? "available"
                : "boarding_unavailable",
            canBoard && !pendingFieldAction
                ? "The vehicle is here."
                : "Boarding opens only after the vehicle arrives.",
            0));

        if (inMedicalWing)
        {
            actions.Add(handler.SignalCurrent < DischargeSignalCost
                ? new("Discharge", false, "insufficient_signal", signalReason, DischargeSignalCost)
                : new("Discharge", true, "available", "Available now.", DischargeSignalCost));
        }

        foreach (var economy in new[] { "Spend", "Save" })
        {
            var code = inMedicalWing
                ? "medical_wing"
                : !handler.IsHome && !inField
                ? "unavailable"
                : handler.PendingEconomyNudge is not null
                    ? "economy_pending"
                    : handler.SignalCurrent < EconomyNudgeSignalCost
                        ? "insufficient_signal"
                        : "available";
            var reason = code switch
            {
                "medical_wing" => "Trade nudges are unavailable in the Medical Wing.",
                "economy_pending" =>
                    "A Spend/Save nudge is already waiting for the next economy decision.",
                "insufficient_signal" => signalReason,
                "available" => "Available now.",
                _ => "Unavailable until the Raider is at Desperanza or in a raid."
            };
            actions.Add(new(economy, code == "available", code, reason, EconomyNudgeSignalCost));
        }

        return actions;
    }

    private static (string Code, string Text) FieldActionReason(
        string action,
        int cost,
        bool inField,
        bool pending,
        int signal,
        string signalReason)
    {
        if (!inField)
            return ("field_only", "Field actions open when the Raider deploys.");
        if (pending)
            return ("pending", "A previous Signal is still resolving.");
        if (signal < cost)
            return ("insufficient_signal", signalReason);
        return ("available", $"{action} is available now.");
    }

    private static int TimeProgress(
        DateTimeOffset startedAt,
        DateTimeOffset? endsAt,
        DateTimeOffset at)
    {
        if (endsAt is not { } end || end <= startedAt)
            return 0;
        return Math.Clamp(
            (int)Math.Round((at - startedAt).TotalMilliseconds /
                (end - startedAt).TotalMilliseconds * 1000),
            0,
            1000);
    }

    private static string RelativeWait(DateTimeOffset endsAt, DateTimeOffset now)
    {
        var remaining = endsAt - now;
        if (remaining <= TimeSpan.Zero)
            return "under a minute";
        if (remaining < TimeSpan.FromHours(1))
            return $"{Math.Max(1, Math.Ceiling(remaining.TotalMinutes)):0} min";
        if (remaining < TimeSpan.FromHours(24))
            return $"{Math.Max(1, Math.Ceiling(remaining.TotalHours)):0} hr";
        return $"{Math.Max(1, Math.Ceiling(remaining.TotalDays)):0} days";
    }

    private static IReadOnlyList<HandlerJournalEntryView> ProjectTechnicalJournal(
        HandlerState handler,
        RaidProjection? raidProjection,
        IReadOnlyList<HandlerJournalEntryView> privateJournal)
    {
        var currentEvents = raidProjection?.Events.ToDictionary(
            evt => $"raid:{raidProjection.RaidId}:{evt.Sequence}",
            evt => evt,
            StringComparer.Ordinal) ?? new Dictionary<string, RaidEventView>(StringComparer.Ordinal);
        var entries = handler.CommittedRaidEvents.Values
            .Select(committed => new HandlerJournalEntryView(
                committed.Event.Sequence,
                $"raid:{committed.RaidId}:{committed.Event.Sequence}",
                committed.RaidId,
                committed.Event.At,
                committed.Event.Kind,
                committed.Event.Channel,
                committed.Event.Text,
                committed.Event.Location,
                committed.Event.Activity,
                committed.Event.Destination,
                committed.Event.DurationSeconds,
                committed.Event.HealthDelta,
                committed.Event.RobotDamageDealt,
                committed.Event.RobotDamageTaken,
                committed.Event.RobotRemainingHealth,
                committed.Event.RobotAttackName,
                committed.Event.RobotAttackRawDamage,
                committed.Event.ItemName,
                committed.Event.ItemValue,
                committed.Event.ItemInstanceId,
                committed.Event.OpportunityId,
                committed.Event.Reason,
                committed.Event.ThreadId,
                committed.Event.FactsText,
                currentEvents.GetValueOrDefault(
                    $"raid:{committed.RaidId}:{committed.Event.Sequence}")?.Flavor ??
                    committed.Event.Flavor,
                currentEvents.GetValueOrDefault(
                    $"raid:{committed.RaidId}:{committed.Event.Sequence}")?.NarrativeSource ??
                    committed.Event.NarrativeSource,
                currentEvents.GetValueOrDefault(
                    $"raid:{committed.RaidId}:{committed.Event.Sequence}")?.EnrichmentStatus ??
                    committed.Event.EnrichmentStatus,
                currentEvents.GetValueOrDefault(
                    $"raid:{committed.RaidId}:{committed.Event.Sequence}")?.EnrichmentReason ??
                    committed.Event.EnrichmentReason,
                EventPresentation: DiaryEventRouting.Presentation(
                    committed.Event.Kind,
                    committed.Event.Channel,
                    committed.Event.ParticipantIds.Count),
                SharedRecipients: committed.SharedRecipients ??
                    (raidProjection?.RaidId == committed.RaidId
                        ? ProjectSharedRecipientsForEvent(committed.Event, raidProjection)
                        : null),
                FilterBucket: PlayerPresentation.DiaryFilterBucket(
                    committed.Event.Kind,
                    committed.Event.Channel,
                    committed.RaidId,
                    committed.Event.ThreadId),
                CombatReceipt: committed.CombatReceipt,
                ChoiceOrOutcomeToken: committed.Event.ChoiceOrOutcomeToken,
                ReasonTokens: committed.Event.ReasonTokens,
                LifeStream: committed.Event.LifeStream))
            .Concat(handler.Events.Select(evt => new HandlerJournalEntryView(
                evt.Sequence,
                $"handler:{handler.PlayerId}:{evt.Sequence}",
                handler.CurrentRaidId,
                evt.At,
                evt.Kind,
                "Handler",
                evt.Text,
                EventPresentation: DiaryEventRouting.Presentation(
                    evt.Kind,
                    "Handler",
                    1),
                FilterBucket: "handler")))
            .Concat(handler.HubActivityCommits.Select(commit => new HandlerJournalEntryView(
                commit.Sequence,
                commit.SourceEventId,
                null,
                commit.At,
                "HubActivity",
                "Hub",
                commit.Text,
                FactsText: commit.FactsText,
                EventPresentation: DiaryEventRouting.Presentation(
                    "HubActivity",
                    "Hub",
                    1))))
            .Concat(privateJournal.Where(entry =>
                entry.Kind == "HubVisitServiceCharge"))
            .OrderBy(evt => evt.At)
            .ThenBy(evt => evt.SourceEventId, StringComparer.Ordinal)
            .ToArray();
        return entries;
    }

    private static ActivityThreadView ProjectPacedRaidThread(
        HandlerState handler,
        RaidProjection raid,
        ActivityThreadView thread,
        DateTimeOffset at)
    {
        var routineLogs = raid.Events
            .Where(evt =>
                handler.PacingEventTiers.GetValueOrDefault(
                    $"raid:{raid.RaidId}:{evt.Sequence}",
                    DiaryEventTier.Thread) == DiaryEventTier.Thread &&
                evt.At >= thread.StartedAt &&
                evt.At <= at)
            .Select(evt => evt.FactsText ?? FactsOnly(evt.Text));
        var logs = thread.Logs
            .Select(FactsOnly)
            .Concat(routineLogs)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var totalSeconds = Math.Max(1, thread.TotalSeconds);
        var tickSeconds = thread.Kind switch
        {
            "RobotCombat" => 5,
            "Packing" or "Downed" => 1,
            _ => 20
        };
        var totalTicks = Math.Max(1, (int)Math.Ceiling(totalSeconds / (double)tickSeconds));
        var progressTicks = Math.Clamp(
            (int)Math.Floor(Math.Max(0, (at - thread.StartedAt).TotalSeconds) / tickSeconds),
            0,
            totalTicks);
        return thread with
        {
            Logs = logs,
            ExpectedEndsAt = thread.EndsAt,
            ProgressTicks = progressTicks,
            TotalTicks = totalTicks
        };
    }

    internal void DamageWeaponForTesting(string accessToken, string instanceId, int damage)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            var index = state.OwnedWeapons.FindIndex(w => w.InstanceId == instanceId);
            if (index >= 0)
            {
                var current = state.OwnedWeapons[index];
                state.OwnedWeapons[index] = current with { CurrentDurability = Math.Max(0, current.CurrentDurability - damage) };
            }
        }
    }

    internal void SetShieldForTesting(string accessToken, ShieldLoadout shield)
    {
        lock (gate)
            GetAuthorizedHandler(accessToken).Shield = shield;
    }

    internal void ResetPreparationForTesting(
        string accessToken,
        int coins,
        DateTimeOffset arrivedAt)
    {
        lock (gate)
        {
            InTransaction(() =>
            {
                var handler = GetAuthorizedHandler(accessToken);
                handler.HomeVisit++;
                handler.IsHome = true;
                handler.CurrentRaidId = null;
                handler.Coins = coins;
                handler.HomeArrivedAt = arrivedAt;
                handler.HomeAvailableAt = arrivedAt + HomeInterval;
                handler.PreparationStartedVisit = 0;
                handler.PreparationCompletedVisit = 0;
                handler.LatestPreparationDecisions.Clear();
                handler.PendingErrands.Clear();
                handler.HubErrandLabel = null;
                PrepareForArrival(handler, paced: true);
            });
        }
    }

    internal void DropPreparationErrandsForTesting(string accessToken)
    {
        lock (gate)
        {
            InTransaction(() =>
            {
                var handler = GetAuthorizedHandler(accessToken);
                handler.PendingErrands.Clear();
                handler.PreparationCompletedVisit = handler.HomeVisit - 1;
            });
        }
    }

    internal void ApplyWeaponDamage(string accessToken, string instanceId, int damage) =>
        DamageWeaponForTesting(accessToken, instanceId, damage);

    public ItemAppraisalView AppraiseItem(string accessToken, string catalogId, string? itemName = null)
    {
        lock (gate)
        {
            return InTransaction(() => AppraiseItemCore(accessToken, catalogId, itemName));
        }
    }

    private ItemAppraisalView AppraiseItemCore(
        string accessToken,
        string catalogId,
        string? itemName)
    {
        var state = GetAuthorizedHandler(accessToken);
        var ownedByStash = state.IsHome
            && state.Stash.Items.Any(item => item.CatalogId == catalogId);
        var ownedByBackpack = !state.IsHome
            && state.CurrentRaidId is { } raidId
            && raids.Find(raidId) is { } world
            && world.Simulation.Project(state.PlayerId, time.GetUtcNow())
                .MyInventory.Any(item => item.CatalogId == catalogId);
        if (!ownedByStash && !ownedByBackpack)
            throw new RaidCommandException("ItemNotOwned");

            string name = itemName ?? catalogId;
            int value = 10;
            int rarity = 1;
            string category = "Scrap";
            string flavor = "Recovered from the surface ruins.";

            if (catalog.TryGetItem(catalogId, out var lootItem) && lootItem is not null)
            {
                name = lootItem.Name;
                value = lootItem.Value;
                rarity = lootItem.Rarity;
                category = lootItem.Category;
                flavor = lootItem.Flavor;
            }
            else if (Domain.ShopCatalog.TryGetWeapon(catalogId, out var weaponDef) && weaponDef is not null)
            {
                name = weaponDef.Name;
                value = weaponDef.Value;
                rarity = weaponDef.Rarity;
                category = "Weapon";
                flavor = weaponDef.Flavor;
            }
            else if (Domain.ShopCatalog.TryGetSupply(catalogId, out var supplyDef) && supplyDef is not null)
            {
                name = supplyDef.Name;
                value = supplyDef.Value;
                rarity = supplyDef.Rarity;
                category = supplyDef.Category;
                flavor = supplyDef.Flavor;
            }

            var context = new ItemAppraisalContext(
                CatalogId: catalogId,
                ItemName: name,
                ItemValue: value,
                Rarity: rarity,
                Category: category,
                ItemFlavor: flavor,
                RaiderName: DisplayName(state.Slot)
            );

            var appraisal = narrativeGenerator.GenerateItemAppraisal(context);

            var now = time.GetUtcNow();
            var logText = $"Appraisal for {name}: {appraisal.StrategicClassification} — \"{appraisal.Appraisal}\"";
            state.Events.Add(new HandlerEventView(state.Events.Count + 1, now, "ItemAppraisal", logText));
            AddJournalEntry(state, null, now, "ItemAppraisal", "Hub", logText, $"hub:appraise:{catalogId}:{DateTimeOffset.UtcNow.Ticks}");

            return appraisal;
    }

    public int CleanupPrivateEventRetention()
    {
        lock (gate)
        {
            var cutoffUtc = time.GetUtcNow().AddDays(-30);
            return InTransaction(
                () =>
                {
                    var removed = privateEvents.Prune(cutoffUtc);
                    foreach (var handler in handlers.All())
                        handler.Events.RemoveAll(entry => entry.At <= cutoffUtc);
                    return removed;
                },
                checkpoint: StorageCheckpoint.Events | StorageCheckpoint.RaiderState);
        }
    }

    public PagedCommsResponse GetHandlerComms(
        string accessToken,
        long? sinceSequence = null,
        int limit = 200)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            var page = privateEvents.Page(state.PlayerId, sinceSequence, limit) with
            {
                OwnerDisplayName = DisplayName(state.Slot)
            };
            return page.SnapshotReset is null
                ? page
                : page with
                {
                    Snapshot = GetHandlerProjection(accessToken)
                };
        }
    }

    private void RegenerateSignal(HandlerState handler, DateTimeOffset now)
    {
        if (handler.LastSignalRegenAt == default)
        {
            handler.LastSignalRegenAt = now;
            return;
        }

        var elapsedSeconds = (now - handler.LastSignalRegenAt).TotalSeconds;
        var pointsToAdd = (int)(elapsedSeconds / SignalRegenerationInterval.TotalSeconds);
        if (pointsToAdd > 0)
        {
            Balance(handler).CreditFreeSignal(pointsToAdd);
            handler.LastSignalRegenAt = handler.LastSignalRegenAt.AddSeconds(
                pointsToAdd * SignalRegenerationInterval.TotalSeconds);
        }
    }

    private bool SignalRegenerationIsDue(HandlerState handler, DateTimeOffset at) =>
        handler.LastSignalRegenAt != default
        && at - handler.LastSignalRegenAt >= SignalRegenerationInterval;

    internal void SetSignalForTesting(string accessToken, int signal)
    {
        lock (gate)
        {
            var state = GetAuthorizedHandler(accessToken);
            state.SignalCurrent = Math.Clamp(signal, 0, state.SignalMax);
            state.LastSignalRegenAt = time.GetUtcNow();
        }
    }

    /// <summary>
    /// Measurement-only Signal spend probe for counterfactual lockout simulations. It is intentionally
    /// internal and has no route, command receipt or production caller.
    /// </summary>
    internal (bool Success, int Before, int After) TrySpendSignalForMeasurement(
        string accessToken,
        int amount,
        DateTimeOffset? at = null)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        lock (gate)
        {
            return InTransaction(() =>
            {
                var state = GetAuthorizedHandler(accessToken);
                var now = at ?? time.GetUtcNow();
                RegenerateSignal(state, now);
                var before = state.SignalCurrent;
                if (before < amount)
                    return (false, before, before);
                Balance(state).SpendSignal(amount);
                return (true, before, state.SignalCurrent);
            }, checkpoint: StorageCheckpoint.Balances);
        }
    }

    internal void SetCoinsForTesting(string accessToken, int coins)
    {
        lock (gate)
        {
            if (coins < 0)
                throw new ArgumentOutOfRangeException(nameof(coins));
            GetAuthorizedHandler(accessToken).Coins = coins;
        }
    }

    internal (
        bool IsHome,
        bool DutyEnabled,
        bool PreparationComplete,
        int PendingErrands,
        bool CanParticipate,
        int Coins,
        IReadOnlyList<string> VisitedPlaces) GetHubActivityEligibilityForTesting(string accessToken)
    {
        lock (gate)
        {
            var handler = GetAuthorizedHandler(accessToken);
            return (
                handler.IsHome,
                handler.DutyEnabled,
                handler.PreparationCompletedVisit == handler.HomeVisit,
                handler.PendingErrands.Count,
                CanParticipateAutonomously(handler),
                handler.Coins,
                handler.HubPlacesVisitedThisStay.ToArray());
        }
    }

    public HandlerSupportActionResponse ExecuteSupportAction(string accessToken, HandlerSupportActionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CommandId) || request.CommandId.Length > 100)
        {
            throw new RaidCommandException("InvalidCommandId");
        }

        lock (gate)
        {
            var initialState = GetAuthorizedHandler(accessToken);
            if (requestReceipts.TryGet<HandlerSupportActionResponse>(
                    initialState.PlayerId, "support-action", request.CommandId, out var previous))
                return previous;
            var now = time.GetUtcNow();
            var fieldAction = request.ActionType is "CallExtract" or "DepartExtraction" or "Calm" or "Pressure";
            var originalRaidId = initialState.CurrentRaidId;
            if (fieldAction && originalRaidId is not null && !initialState.IsHome)
                AdvanceRaidsAt(now);

            return InTransaction(() =>
            {
                var state = GetAuthorizedHandler(accessToken);
                RegenerateSignal(state, now);

            if (requestReceipts.TryGet<HandlerSupportActionResponse>(
                    state.PlayerId, "support-action", request.CommandId, out var existing))
                return existing;

            if (request.ActionType is "Spend" or "Save")
            {
                if (state.MedicalWingRecovery is { RecoveredAt: null })
                {
                    var outcome = "rejected: medical-wing-recovery-active";
                    var rejected = new HandlerSupportActionResponse(
                        request.CommandId,
                        request.ActionType,
                        false,
                        state.SignalCurrent,
                        "Trade nudges are unavailable while the Raider is in the Medical Wing.",
                        outcome);
                    requestReceipts.Store(
                        state.PlayerId, "support-action", request.CommandId, rejected);
                    state.EconomyNudgeOutcomes.Add(new EconomyNudgeTelemetry(
                        request.CommandId, request.ActionType, outcome, now));
                    state.Events.Add(new HandlerEventView(
                        state.Events.Count + 1, now, "HandlerSupportAction",
                        "Trade nudges are unavailable while the Raider is in the Medical Wing."));
                    AddJournalEntry(state, state.CurrentRaidId, now, "HandlerSupportAction", "Support",
                        NarrationContent.Default.Format("diary.handler-economy-rejected", request.ActionType),
                        $"hub:economy-nudge:{request.CommandId}:medical-wing",
                        factsText: "Trade nudges are unavailable while the Raider is in the Medical Wing.",
                        correlationId: request.CommandId,
                        actionType: request.ActionType,
                        receiptOutcome: "rejected");
                    return rejected;
                }
                if (state.PendingEconomyNudge is not null)
                {
                    const string outcome = "rejected: nudge already pending";
                    var rejectionMessage = outcome;
                    var rejected = new HandlerSupportActionResponse(
                        request.CommandId, request.ActionType, false, state.SignalCurrent, rejectionMessage, outcome);
                    requestReceipts.Store(
                        state.PlayerId, "support-action", request.CommandId, rejected);
                    state.EconomyNudgeOutcomes.Add(new EconomyNudgeTelemetry(
                        request.CommandId, request.ActionType, outcome, now));
                    state.Events.Add(new HandlerEventView(
                        state.Events.Count + 1, now, "HandlerSupportAction", rejectionMessage));
                    AddJournalEntry(state, state.CurrentRaidId, now, "HandlerSupportAction", "Support",
                        NarrationContent.Default.Format("diary.handler-economy-rejected", request.ActionType),
                        $"hub:economy-nudge:{request.CommandId}:rejected",
                        factsText: rejectionMessage,
                        correlationId: request.CommandId,
                        actionType: request.ActionType,
                        receiptOutcome: "rejected");
                    return rejected;
                }

                if (state.CurrentRaidId is null && !state.IsHome)
                    throw new RaidCommandException("RaiderNotAtHubOrInRaid");
                if (state.SignalCurrent < EconomyNudgeSignalCost)
                {
                    const string outcome = "insufficient_signal";
                    var rejectionMessage =
                        $"insufficient_signal: {request.ActionType} requires {EconomyNudgeSignalCost} Signal.";
                    var rejected = new HandlerSupportActionResponse(
                        request.CommandId, request.ActionType, false, state.SignalCurrent,
                        rejectionMessage, outcome);
                    requestReceipts.Store(
                        state.PlayerId, "support-action", request.CommandId, rejected);
                    state.EconomyNudgeOutcomes.Add(new EconomyNudgeTelemetry(
                        request.CommandId, request.ActionType, outcome, now));
                    state.Events.Add(new HandlerEventView(
                        state.Events.Count + 1, now, "HandlerSupportAction", rejectionMessage));
                    AddJournalEntry(state, state.CurrentRaidId, now, "HandlerSupportAction", "Support",
                        NarrationContent.Default.Format("diary.handler-economy-rejected", request.ActionType),
                        $"hub:economy-nudge:{request.CommandId}:insufficient_signal",
                        factsText: rejectionMessage,
                        correlationId: request.CommandId,
                        actionType: request.ActionType,
                        receiptOutcome: "insufficient_signal");
                    return rejected;
                }

                Balance(state).SpendSignal(EconomyNudgeSignalCost);
                state.PendingEconomyNudge = new PendingEconomyNudge(request.CommandId, request.ActionType, now);
                var message =
                    $"{request.ActionType} accepted ({EconomyNudgeSignalCost} Signal spent). It shifts the reserve by " +
                    $"{(request.ActionType == "Spend" ? -EconomyNudgeReserveShiftPercent : EconomyNudgeReserveShiftPercent)} " +
                    "percentage points for the next economy decision pass only.";
                var accepted = new HandlerSupportActionResponse(
                    request.CommandId, request.ActionType, true, state.SignalCurrent, message, "pending");
                requestReceipts.Store(
                    state.PlayerId, "support-action", request.CommandId, accepted);
                state.Events.Add(new HandlerEventView(
                    state.Events.Count + 1, now, "HandlerSupportAction", message));
                var diaryText = RaiderCommsContent.HandlerLine(
                    request.ActionType, state.Events.Count);
                AddJournalEntry(state, state.CurrentRaidId, now, "HandlerSupportAction", "Support", diaryText,
                    $"hub:economy-nudge:{request.CommandId}:pending",
                    factsText: message,
                    correlationId: request.CommandId,
                    actionType: request.ActionType,
                    receiptOutcome: "pending");
                return accepted;
            }

            if (request.ActionType is not ("CallExtract" or "DepartExtraction" or "Calm" or "Pressure"))
            {
                throw new RaidCommandException("InvalidActionType");
            }

            if (state.IsHome || state.CurrentRaidId is null || state.CurrentRaidId != originalRaidId
                || raids.Find(state.CurrentRaidId) is not { } world)
            {
                throw new RaidCommandException("RaiderNotInRaid");
            }

            if (request.ActionType is "CallExtract" or "DepartExtraction")
            {
                world.Simulation.Advance(now);
                if (request.ActionType == "CallExtract" && !world.Simulation.CanCallExtract(state.PlayerId))
                {
                    throw new RaidCommandException("ExtractionAlreadyInProgress");
                }
                if (request.ActionType == "DepartExtraction" && !world.Simulation.CanDepartExtraction(state.PlayerId))
                {
                    throw new RaidCommandException("ExtractionVehicleNotArrived");
                }
            }

            var cost = request.ActionType switch
            {
                "CallExtract" => 3,
                "DepartExtraction" => 0,
                "Calm" => 1,
                "Pressure" => 1,
                _ => throw new RaidCommandException("InvalidActionType")
            };

            if (state.SignalCurrent < cost)
            {
                throw new RaidCommandException("InsufficientSignal");
            }

            var queued = world.Simulation.QueueHandlerAction(request.CommandId, request.ActionType, state.PlayerId, now);
            if (!queued)
            {
                throw new RaidCommandException("HandlerActionPending");
            }

            Balance(state).SpendSignal(cost);
            world.Simulation.Advance(now);

            var msg = request.ActionType switch
            {
                "CallExtract" => "Extraction vehicle called (3 Signal spent). It arrives after 60 seconds; your Raider departs automatically after a 30-second boarding window if you do not confirm.",
                "DepartExtraction" => "Departure confirmed. Your Raider boards the arrived vehicle and returns to Desperanza.",
                "Calm" => "Calm accepted (1 Signal spent). Greed -12, Mood +3: stronger exit willingness and positive-mood resilience.",
                "Pressure" => "Pressure accepted (1 Signal spent). Greed +10, Mood -2: stronger valuable-item appetite, weaker exit willingness and resilience.",
                _ => "Support action executed."
            };

            var response = new HandlerSupportActionResponse(
                CommandId: request.CommandId,
                ActionType: request.ActionType,
                Success: true,
                RemainingSignal: state.SignalCurrent,
                Message: msg,
                Outcome: "applied"
            );

            requestReceipts.Store(
                state.PlayerId, "support-action", request.CommandId, response);
            state.Events.Add(new HandlerEventView(state.Events.Count + 1, now, "HandlerSupportAction", msg));
            var actionDiaryText = RaiderCommsContent.HandlerLine(
                request.ActionType, state.Events.Count);
            AddJournalEntry(state, world.Simulation.RaidId, now, "HandlerSupportAction",
                "Support", actionDiaryText, $"hub:support:{request.CommandId}",
                factsText: msg,
                correlationId: request.CommandId,
                actionType: request.ActionType,
                receiptOutcome: "applied");

            return response;
            }, checkpoint: StorageCheckpoint.Balances
            | StorageCheckpoint.Receipts
            | StorageCheckpoint.Events
            | StorageCheckpoint.RaiderState
            | StorageCheckpoint.WorldState);
        }
    }

    public DesignateHiddenPocketResponse DesignateHiddenPocket(string accessToken, DesignateHiddenPocketRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CommandId) || request.CommandId.Length > 100)
        {
            throw new RaidCommandException("InvalidCommandId");
        }

        lock (gate)
        {
            return InTransaction(() =>
            {
                var state = GetAuthorizedHandler(accessToken);
                var now = time.GetUtcNow();

            if (requestReceipts.TryGet<DesignateHiddenPocketResponse>(
                    state.PlayerId, "hidden-pocket", request.CommandId, out var existing))
                return existing;

            if (state.CurrentRaidId is null || raids.Find(state.CurrentRaidId) is not { } world)
            {
                throw new RaidCommandException("RaiderNotInRaid");
            }

            var success = world.Simulation.DesignateHiddenPocket(state.PlayerId, request.ItemInstanceId);
            if (!success && !string.IsNullOrEmpty(request.ItemInstanceId))
            {
                throw new RaidCommandException("ItemNotFoundInBackpack");
            }

            world.Simulation.Advance(now);

            var msg = request.ItemInstanceId is not null
                ? $"Item designated into Secret Hidden Pocket for emergency salvage."
                : "Secret Hidden Pocket designation cleared.";

            var response = new DesignateHiddenPocketResponse(
                CommandId: request.CommandId,
                ItemInstanceId: request.ItemInstanceId,
                Success: true,
                Message: msg
            );

            requestReceipts.Store(
                state.PlayerId, "hidden-pocket", request.CommandId, response);
            state.Events.Add(new HandlerEventView(state.Events.Count + 1, now, "HiddenPocketDesignated", msg));
            AddJournalEntry(state, world.Simulation.RaidId, now, "HiddenPocketDesignated", "Support", msg, $"hub:pocket:{request.CommandId}");

                return response;
            }, checkpoint: StorageCheckpoint.Receipts
                | StorageCheckpoint.Events
                | StorageCheckpoint.RaiderState
                | StorageCheckpoint.WorldState);
        }
    }

    private void ApplyAarResult(HandlerState handler, string raidId, NarrativeResult result)
    {
        lock (gate)
        {
            if (handler.LastReturnSummary is not { } summary || summary.RaidId != raidId) return;
            var bullets = OnnxGenAiNarrativeGenerator.ParseBullets(result.Text);
            if (bullets.Count != 3) return;
            handler.LastReturnSummary = summary with
            {
                AarDebrief = new AarDebriefView(bullets, result.Source, time.GetUtcNow())
            };
        }
    }

    private void QueueLiveNarration(RaidSimulation simulation, RaidEventView evt)
    {
        if (narrativeGenerator is TemplateNarrativeGenerator || simulation.Completed ||
            time.GetUtcNow() - evt.At > TimeSpan.FromSeconds(90) ||
            !Content.NarrationContent.Default.CanEnrich(evt.Kind)) return;
        if (!narrativeGenerator.IsAvailable)
        {
            simulation.MarkNarrationUnavailable(evt.Sequence);
            return;
        }
        if (!simulation.TryQueueNarration(evt.Sequence)) return;
        var location = evt.Location ?? "Desperanza";
        var isRobot = evt.Kind == "RobotRound";
        var isSharedExtraction = evt.Kind is
            "ExtractionStarted" or "SharedExtractionCalled" or
            "ExtractionVehicleArrived" or "ExtractionJoined";
        var context = new AmbientCommsContext(location, evt.Activity ?? evt.Kind,
            EventKind: evt.Kind,
            Condition: simulation.Condition.Name,
            Danger: simulation.Condition.Danger.ToString(),
            RobotName: isRobot ? simulation.RobotName : null,
            NearbyRaiders: isRobot || isSharedExtraction
                ? Math.Max(0, evt.ParticipantIds.Count - 1)
                : simulation.OtherActiveRaidersAt(
                    location,
                    evt.ParticipantIds[0],
                    evt.At));
        var allowedTerms = OnnxGenAiNarrativeGenerator.AllowedTermsFor(context);
        bool Current()
        {
            lock (gate)
                return !simulation.Completed && time.GetUtcNow() - evt.At <= TimeSpan.FromSeconds(90);
        }
        void Apply(NarrativeResult result)
        {
            lock (gate)
            {
                InTransaction(() =>
                {
                    string? rejectionReason = null;
                    var flavor = result.Source == "Generated"
                        ? OnnxGenAiNarrativeGenerator.ValidateAmbient(
                            result.Text, out rejectionReason, allowedTerms)
                        : null;
                    if (Current() && flavor is not null)
                        simulation.ApplyNarration(evt.Sequence, evt.Text, flavor);
                    else simulation.FinishNarration(
                        evt.Sequence, Current() ? "Fallback" : "Expired",
                        !Current()
                            ? (simulation.Completed ? "WorldCompleted" : "StaleAfterGeneration")
                            : result.FailureReason
                                ?? (rejectionReason is null
                                    ? "NoAcceptedAside"
                                    : $"RejectedAtDelivery:{rejectionReason}"));
                    foreach (var state in handlers.All())
                        if (simulation.HasRaider(state.PlayerId))
                            SyncRaidEventsToHandlerJournal(state, simulation);
                }, checkpoint: StorageCheckpoint.Events | StorageCheckpoint.WorldState);
            }
        }
        _ = narrator.EnqueueEnrichmentAsync(new(simulation.RaidId, evt.ParticipantIds[0], evt.Sequence, evt.Kind,
            context,
            text => Apply(new(text, "Generated")), Apply, Current));
    }

    private void SyncRaidEventsToHandlerJournal(HandlerState handler, RaidSimulation simulation)
    {
        foreach (var evt in simulation.Project(handler.PlayerId, time.GetUtcNow()).Events)
            QueueLiveNarration(simulation, evt);
        var raidProj = simulation.Project(
            handler.PlayerId, time.GetUtcNow());
        var ownerAllocationsByOpportunity = raidProj.Events
            .Where(evt =>
                evt.Kind == "ItemAllocated" &&
                evt.OpportunityId is not null &&
                !string.IsNullOrWhiteSpace(evt.ItemName))
            .GroupBy(evt => evt.OpportunityId!, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<OwnedJournalAllocation>)group
                    .OrderBy(evt => evt.Sequence)
                    .Select(evt => new OwnedJournalAllocation(
                        $"raid:{simulation.RaidId}:{evt.Sequence}",
                        simulation.RaidId,
                        evt.OpportunityId,
                        evt.ThreadId,
                        evt.Sequence,
                        evt.ItemName!,
                        evt.ItemInstanceId))
                    .ToArray(),
                StringComparer.Ordinal);
        foreach (var evt in raidProj.Events)
        {
            var source = $"raid:{simulation.RaidId}:{evt.Sequence}";
            var combatReceipt = raidProj.CombatReceipt is not null &&
                IsTerminalRobotCombatJournalEvent(evt)
                    ? raidProj.CombatReceipt
                    : null;
            var committed = new CommittedRaidEvent(
                simulation.RaidId,
                evt,
                ProjectSharedRecipientsForEvent(evt, raidProj),
                combatReceipt);
            if (!handler.CommittedRaidEvents.TryAdd(source, committed) &&
                combatReceipt is not null &&
                handler.CommittedRaidEvents.TryGetValue(source, out var existing) &&
                existing.CombatReceipt is null)
            {
                handler.CommittedRaidEvents[source] = existing with
                {
                    CombatReceipt = combatReceipt
                };
            }
        }
        var pacing = handler.DiaryPacing;
        if (pacingEnabled && pacing is not null)
        {
            var lootedOpportunities = raidProj.Events
                .Where(evt => evt.Kind == "ItemAllocated" && evt.OpportunityId is not null)
                .Select(evt => evt.OpportunityId!)
                .ToHashSet(StringComparer.Ordinal);
            foreach (var evt in raidProj.Events)
            {
                var sourceId = $"raid:{simulation.RaidId}:{evt.Sequence}";
                if (!handler.PacingEventTiers.TryGetValue(sourceId, out var tier))
                {
                    var isNewLocation = evt.Kind == "Arrived" &&
                        handler.PacingVisitedLocations.Add($"{simulation.RaidId}:{evt.Location}");
                    var outcomeHasResult =
                        evt.Kind is "SearchCompleted" or "EncounterResolved" &&
                        (evt.OpportunityId is not null &&
                            lootedOpportunities.Contains(evt.OpportunityId) ||
                         Regex.IsMatch(
                             evt.Text,
                             @"\brecovered\s+\S",
                             RegexOptions.CultureInvariant | RegexOptions.IgnoreCase));
                    var meaningfulPersonality = evt.Kind == "PersonalityChanged" &&
                        pacing.ShouldShowPersonalityChange(evt);
                    tier = DiaryEventRouting.Raid(
                        evt,
                        meaningfulPersonality,
                        isNewLocation,
                        outcomeHasResult);
                    handler.PacingEventTiers[sourceId] = tier;
                }
                if (tier == DiaryEventTier.Diary)
                    pacing.Observe(evt, simulation.RaidId, simulation.PacingWorldSeed);
                else if (tier == DiaryEventTier.Thread)
                    pacing.TouchThreadLog(sourceId, evt.Kind, evt.At);
            }
            pacing.ProcessDue(time.GetUtcNow(), simulation.PacingWorldSeed);
        }

        foreach (var evt in raidProj.Events)
        {
            var sourceId = $"raid:{simulation.RaidId}:{evt.Sequence}";
            if (pacingEnabled &&
                handler.PacingEventTiers.GetValueOrDefault(sourceId, DiaryEventTier.Thread) != DiaryEventTier.Diary)
                continue;
            var hasAside = DiaryPacingState.TrySplitAside(evt.Text, out var factsOnly, out _);
            var released = !pacingEnabled || pacing is null || !hasAside ||
                pacing.IsReleased(sourceId);
            if (pacingEnabled && pacing is not null &&
                (!pacing.IsReleased(sourceId) || !pacing.ShouldRender(sourceId)))
                continue;
            var visibleEventText = pacingEnabled && pacing is not null
                ? pacing.VisibleText(sourceId, evt.Text)
                : evt.Text;
            var visibleFactsText = evt.FactsText;
            var presentationPrepared = false;
            if (pacingEnabled && pacing is not null)
            {
                var mergedSourceIds = pacing.MergedSources(sourceId);
                if (mergedSourceIds.Count > 1)
                {
                    var eventsBySource = mergedSourceIds
                        .Select(mergedId =>
                            raidProj.Events.FirstOrDefault(candidate =>
                                $"raid:{simulation.RaidId}:{candidate.Sequence}" == mergedId))
                        .Where(candidate => candidate is not null)
                        .Cast<RaidEventView>()
                        .ToArray();
                    (visibleEventText, visibleFactsText) =
                        CompactMergedDiaryText(eventsBySource, evt, sourceId);
                    presentationPrepared = true;
                }
            }
            var includeAside = pacing is null || pacing.IncludesAside(sourceId);
            var releaseText = visibleEventText;
            if (!includeAside)
                releaseText = presentationPrepared &&
                    DiaryPacingState.TrySplitAside(visibleEventText, out var compactFacts, out _)
                        ? compactFacts
                        : factsOnly;
            var visibleAt = pacingEnabled && pacing is not null
                ? pacing.VisibleAt(sourceId) ?? evt.At
                : evt.At;
            AddJournalEntry(
                handler,
                simulation.RaidId,
                visibleAt,
                evt.Kind,
                evt.Channel,
                released ? releaseText : factsOnly,
                sourceId,
                evt.Location,
                evt.Activity,
                evt.Destination,
                evt.DurationSeconds,
                evt.HealthDelta,
                evt.RobotDamageDealt,
                evt.RobotDamageTaken,
                evt.RobotRemainingHealth,
                evt.RobotAttackName,
                evt.RobotAttackRawDamage,
                evt.ItemName,
                evt.ItemValue,
                evt.ItemInstanceId,
                evt.OpportunityId,
                evt.Reason,
                evt.ThreadId,
                visibleFactsText,
                released && includeAside
                    ? evt.Flavor
                    : null,
                evt.NarrativeSource,
                evt.EnrichmentStatus,
                evt.EnrichmentReason,
                presentationRelease: presentationPrepared,
                ownerAllocations: evt.OpportunityId is not null &&
                    evt.Kind is "SearchCompleted" or "EncounterResolved" or "ItemAllocated"
                        ? ownerAllocationsByOpportunity.GetValueOrDefault(evt.OpportunityId)
                            ?? []
                        : null,
                eventPresentation: DiaryEventRouting.Presentation(
                    evt.Kind,
                    evt.Channel,
                    evt.ParticipantIds.Count),
                combatReceipt: handler.CommittedRaidEvents
                    .GetValueOrDefault(sourceId)
                    ?.CombatReceipt,
                choiceOrOutcomeToken: evt.ChoiceOrOutcomeToken,
                reasonTokens: evt.ReasonTokens,
                lifeStream: evt.LifeStream
            );
        }

        if (pacingEnabled && pacing is not null &&
            pacing.MaybeQuietCap(
                time.GetUtcNow(),
                raidProj.CurrentThread,
                simulation.PacingWorldSeed,
                context: BuildQuietLineContext(
                    handler, raidProj, raidProj.CurrentThread, time.GetUtcNow())) is { } quietCap)
        {
            AddJournalEntry(
                handler,
                simulation.RaidId,
                quietCap.At,
                "QuietCap",
                "Diary",
                $"Raider: {quietCap.Aside}",
                quietCap.SourceEventId,
                location: quietCap.Location,
                threadId: quietCap.ThreadId,
                narrativeSource: "PacedReuse");
        }
    }

    private static bool IsTerminalRobotCombatJournalEvent(RaidEventView evt) =>
        evt.Kind is "RobotDefeated" or "RobotEscaped";

    private static IReadOnlyList<SharedRecipientView>? ProjectSharedRecipientsForEvent(
        RaidEventView evt,
        RaidProjection raid)
    {
        if (evt.Kind is "SearchCompleted" or "EncounterResolved" or "ItemAllocated")
        {
            return evt.OpportunityId is null
                ? null
                : raid.Opportunities
                    .SingleOrDefault(opportunity =>
                        opportunity.OpportunityId == evt.OpportunityId)
                    ?.RecipientResults;
        }
        if (evt.Kind is "RobotDefeated" or "RobotEscaped" or "RobotDefeatCargoResolved")
            return raid.RobotEncounter?.CargoRecipients;
        return null;
    }

    private void AddJournalEntry(
        HandlerState handler,
        string? raidId,
        DateTimeOffset at,
        string kind,
        string channel,
        string text,
        string sourceEventId,
        string? location = null,
        string? activity = null,
        string? destination = null,
        int? durationSeconds = null,
        int? healthDelta = null,
        int? robotDamageDealt = null,
        int? robotDamageTaken = null,
        int? robotRemainingHealth = null,
        string? robotAttackName = null,
        int? robotAttackRawDamage = null,
        string? itemName = null,
        int? itemValue = null,
        string? itemInstanceId = null,
        string? opportunityId = null,
        string? reason = null,
        string? threadId = null,
        string? factsText = null,
        string? flavor = null,
        string narrativeSource = "CanonFallback",
        string enrichmentStatus = "NotRequested",
        string? enrichmentReason = null,
        bool presentationRelease = false,
        RaidResultView? raidResult = null,
        IReadOnlyList<OwnedJournalAllocation>? ownerAllocations = null,
        EventPresentationView? eventPresentation = null,
        string? correlationId = null,
        string? actionType = null,
        string? receiptOutcome = null,
        CombatReceiptView? combatReceipt = null,
        string? choiceOrOutcomeToken = null,
        IReadOnlyList<string>? reasonTokens = null,
        bool lifeStream = false)
    {
        if (kind == "RaidAdmission" &&
            pacingEnabled &&
            handler.DiaryPacing is { } pacing &&
            !presentationRelease)
        {
            pacing.ObserveHub(
                sourceEventId,
                at,
                kind,
                channel,
                text,
                DiaryPriorityTier.Fast);
            pacing.ProcessDue(at, 0);
            FlushReleasedHubEntries(handler, pacing);
            return;
        }
        if (handler.DiaryPacing is not null &&
            DiaryEventRouting.HubKinds.Contains(kind, StringComparer.Ordinal))
        {
            var tier = DiaryEventRouting.Hub(kind);
            var privateDetail = tier == DiaryEventTier.Details
                && channel.Equals("Details", StringComparison.Ordinal);
            if (tier == DiaryEventTier.Thread)
            {
                handler.DiaryPacing?.TouchThreadLog(sourceEventId, kind, at);
                handler.HubThread?.Logs.Add(new HubThreadLog(at, FactsOnly(text)));
            }
            if (tier == DiaryEventTier.Diary)
                handler.DiaryPacing?.TouchJournal(at);
            if (tier != DiaryEventTier.Diary && !privateDetail)
                return;
        }
        var visibleText = lifeStream
            ? text
            : pacingEnabled
                ? StripVisibleIdentifiers(presentationRelease
                    ? text
                    : CompactDiaryText(
                        kind, text, location, destination, itemName, reason, sourceEventId))
                : text;
        var entry = new HandlerJournalEntryView(
            privateEvents.Cursor(handler.PlayerId).LastSequence + 1,
            sourceEventId,
            raidId,
            at,
            kind,
            channel,
            visibleText,
            location,
            activity,
            destination,
            durationSeconds,
            healthDelta,
            robotDamageDealt,
            robotDamageTaken,
            robotRemainingHealth,
            robotAttackName,
            robotAttackRawDamage,
            itemName,
            itemValue,
            itemInstanceId,
            opportunityId,
            reason,
            threadId,
            factsText ?? (visibleText == text ? null : text),
            flavor,
            narrativeSource,
            enrichmentStatus,
            enrichmentReason,
            PlayerPresentation.DiaryDisplay(kind, itemValue),
            raidResult ?? (kind is "ReturnedHome" or "KnockedOutReturn"
                ? handler.LastReturnSummary?.RaidResult
                : null),
            eventPresentation ?? DiaryEventRouting.Presentation(
                kind,
                channel,
                kind == "QuietCap" ? 0 : 1),
            CorrelationId: correlationId,
            ActionType: actionType,
            ReceiptOutcome: receiptOutcome,
            FilterBucket: PlayerPresentation.DiaryFilterBucket(
                kind,
                channel,
                raidId,
                threadId),
            CombatReceipt: combatReceipt,
            ChoiceOrOutcomeToken: choiceOrOutcomeToken,
            ReasonTokens: reasonTokens,
            LifeStream: lifeStream
        )
        {
            OwnerAllocations = ownerAllocations
        };
        privateEvents.Upsert(handler.PlayerId, entry);
    }

    private void FlushReleasedHubEntries(
        HandlerState handler,
        DiaryPacingState pacing)
    {
        foreach (var entry in pacing.ReleasedHubEntries)
        {
            AddJournalEntry(
                handler,
                handler.CurrentRaidId,
                entry.VisibleAt,
                entry.Kind,
                entry.Channel,
                entry.Text,
                entry.SourceEventId,
                factsText: entry.FactsText,
                presentationRelease: true);
            pacing.MarkHubEntryMaterialized(entry.SourceEventId);
        }
    }

    private static string FactsOnly(string text) =>
        DiaryPacingState.TrySplitAside(text, out var facts, out _)
            ? facts
            : text.StartsWith("Raider: ", StringComparison.Ordinal)
                ? text["Raider: ".Length..]
                : text;

    internal static string CompactDiaryText(
        string kind,
        string text,
        string? location = null,
        string? destination = null,
        string? itemName = null,
        string? reason = null,
        string? variantKey = null)
    {
        if (kind == "QuietCap")
            return CompactQuietCap(text);
        if (!DiaryPacingState.TrySplitAside(text, out var facts, out var aside))
            return VisibleFactLine(
                kind, text, location, destination, itemName, reason, variantKey);
        if (kind is "SearchCompleted" or "EncounterResolved" or "RobotDefeated" or "RobotEscaped")
            return VisibleFactLine(
                kind, facts, location, destination, itemName, reason, variantKey);
        var factSentence = VisibleFactLine(
            kind, facts, location, destination, itemName, reason, variantKey);
        var asideSentence = CompactAside(aside);
        return $"{factSentence}\nRaider: {asideSentence}";
    }

    internal static (string Text, string FactsText) CompactMergedDiaryText(
        IReadOnlyList<RaidEventView> members,
        RaidEventView primary,
        string primarySourceId)
    {
        var allocatedItems = members
            .Where(member => member.Kind == "ItemAllocated" && !string.IsNullOrWhiteSpace(member.ItemName))
            .OrderByDescending(member => member.ItemValue ?? 0)
            .ThenBy(member => member.Sequence)
            .Select(member => member.ItemName!)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var compactFacts = allocatedItems.Length > 0
            ? members
                .Where(member =>
                    member.Kind != "ItemAllocated" &&
                    member.Kind is not ("SearchCompleted" or "EncounterResolved"))
                .Select(member => CompactDiaryText(
                    member.Kind,
                    member.Text,
                    member.Location,
                    member.Destination,
                    member.ItemName,
                    member.Reason,
                    $"merged:{primarySourceId}:{member.Sequence}"))
                .Select(text => DiaryPacingState.TrySplitAside(text, out var facts, out _)
                    ? facts
                    : text)
                .Select(CompactFactFragment)
                .Append(LootOutcomeFact(members, primary, allocatedItems))
                .Distinct(StringComparer.Ordinal)
                .ToArray()
            : members
                .Select(member => CompactDiaryText(
                    member.Kind,
                    member.Text,
                    member.Location,
                    member.Destination,
                    member.ItemName,
                    member.Reason,
                    $"merged:{primarySourceId}:{member.Sequence}"))
                .Select(text => DiaryPacingState.TrySplitAside(text, out var facts, out _)
                    ? facts
                    : text)
                .Select(CompactFactFragment)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        var text = string.Join(
            "; ",
            compactFacts
                .Select(fact => fact.TrimEnd('.', '!', '?'))
                .Where(fact => !string.IsNullOrWhiteSpace(fact))) + ".";
        if (DiaryPacingState.TrySplitAside(primary.Text, out _, out var aside))
            text += $"\nRaider: {CompactAside(aside)}";
        var factsText = string.Join(
            " ",
            members
                .Select(member => member.FactsText ?? member.Text)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal));
        return (text, factsText);
    }

    private static string StripVisibleIdentifiers(string text)
    {
        var withoutContext = Regex.Replace(
            text, @"\s+\(raid [^)]+\)", string.Empty, RegexOptions.CultureInvariant);
        withoutContext = Regex.Replace(
            withoutContext, @"\s+Raid [A-Za-z0-9_-]+(?: closed for this Raider)?\.?", string.Empty,
            RegexOptions.CultureInvariant);
        return Regex.Replace(
            withoutContext,
            @"\s+Instance [A-Za-z0-9_-]+(?: from raid [A-Za-z0-9_-]+)?",
            string.Empty,
            RegexOptions.CultureInvariant);
    }

    private static string VisibleFactLine(
        string kind,
        string facts,
        string? location,
        string? destination,
        string? itemName,
        string? reason,
        string? variantKey)
    {
        var fact = kind switch
        {
            "AreaActivityStarted" =>
                $"I begin a fresh check at {location ?? "the site"}.",
            "AreaActivityCompleted" =>
                $"I finish the check at {location ?? "the site"}.",
            "AreaDiary" =>
                $"I keep moving through {location ?? "the site"}.",
            "PersonalityChanged" =>
                PersonalityFact(reason, variantKey),
            "Arrived" =>
                $"I reach {location ?? "the site"}.",
            "Travel" =>
                $"I leave {location ?? "the last stop"} for {destination ?? "somewhere with exits"}.",
            "Search" or "SearchStarted" =>
                $"I start a search at {location ?? "the site"}.",
            "SearchCompleted" or "EncounterResolved" =>
                SearchFact(facts, location),
            "ItemAllocated" =>
                $"I recover {itemName ?? "the cargo"}.",
            "PackingStarted" or "PackingCompleted" =>
                "I pack the cargo.",
            "RecoveryStarted" or "RecoveryCompleted" =>
                "I catch my breath.",
            "WorldCondition" =>
                $"I watch the weather change at {location ?? "the site"}.",
            "HazardWarning" =>
                $"I am warned about trouble at {location ?? "the site"}.",
            "ConditionImpact" =>
                $"The local condition reaches me at {location ?? "the site"}.",
            "ConsumableUsed" =>
                $"I use {itemName ?? "a carried supply"}.",
            "Resilience" =>
                "I hold myself together.",
            "ShieldAbsorbed" =>
                "I let the shield take the complaint.",
            "UnmitigatedDamage" =>
                "I take the hit.",
            "RobotCombatStarted" or "RobotJoined" or "RobotParticipantJoined" =>
                "I approach an A.R.C. unit.",
            "RobotRound" =>
                "I trade another complaint with the A.R.C. unit.",
            "RobotDefeated" =>
                RobotDefeatFact(facts, variantKey),
            "RobotDefeatCargoResolved" =>
                "I settle the locker dispute.",
            "RobotEscaped" =>
                RobotEscapeFact(facts, variantKey),
            "ExtractionStarted" =>
                $"I call the {VehicleName(facts)}.",
            "ExtractionVehicleArrived" =>
                "I see the vehicle arrive.",
            "ExtractionJoined" or "SharedExtractionCalled" =>
                "I join the shared Extraction plan.",
            "ExtractionDecision" =>
                "I weigh the exit against one more crate.",
            "Extracted" or "ExtractionCompleted" =>
                StableVariant(variantKey, [
                    "I extract with the haul.",
                    "I make the ride with my Backpack.",
                    "I leave with the secured cargo.",
                    "I board with the raid's better ending."
                ]),
            "Downed" =>
                "I go down; the floor accepts my face as a proposal.",
            "KnockedOut" =>
                "I am Knocked out; the floor has better lobbyists.",
            "KnockedOutReturn" =>
                "I return after the knockout; the medbay keeps the receipt.",
            "DeadlineExpired" =>
                "The warheads land as the raid deadline expires.",
            "HiddenPocketSalvaged" =>
                $"I hide {itemName ?? "something"} in the secret pocket.",
            "HiddenPocketEmpty" =>
                "I check the hidden pocket.",
            "DutyEnabled" =>
                "I start autonomous duty. Desperanza hands me a route and no useful supervision.",
            "DutyPaused" =>
                "I pause future duty. The current raid still expects a proper exit.",
            "RaidAdmission" =>
                RaidAdmissionFact(variantKey),
            "ReturnedHome" =>
                StableVariant(variantKey, [
                    "I return to Desperanza.",
                    "I make Desperanza again.",
                    "I come home from the raid.",
                    "I cross back under Desperanza."
                ]),
            "RaidWorldClosed" =>
                "I watch the raid close behind me. Desperanza reopens its paperwork.",
            "ShieldLost" or "WeaponLost" or "StashOverflow" =>
                FirstSentences(facts, 2),
            _ => null
        };
        return fact ?? (kind is "HandlerSupportAction" or "HandlerReadyUp" or "HubReady"
            ? FirstSentences(facts, 2)
            : kind.StartsWith("Preparation", StringComparison.Ordinal) ||
            kind is "FoundWeapon" or "WeaponLiquidated"
                ? FirstSentences(facts, 2)
                : FirstSentences(facts, 1));
    }

    private static string RobotName(string facts, string fallback)
    {
        foreach (var outcome in new[]
        {
            " is disabled", " escapes", " overran all fighters", " has no remaining fighters"
        })
        {
            var outcomeIndex = facts.LastIndexOf(outcome, StringComparison.Ordinal);
            if (outcomeIndex < 0)
                continue;
            var sentenceStart = facts.LastIndexOf(
                ". ", outcomeIndex, StringComparison.Ordinal);
            var nameStart = sentenceStart < 0 ? 0 : sentenceStart + 2;
            var name = facts[nameStart..outcomeIndex].Trim();
            if (name.Length > 0)
                return name;
        }
        return fallback;
    }

    private static string PersonalityFact(string? reason, string? variantKey) =>
        StableVariant(variantKey, [
            reason?.StartsWith("Staying deeper", StringComparison.Ordinal) == true
                ? "I stay deeper; paperwork follows."
                : "I change my mind; paperwork follows.",
            "My priorities shift; plans protest.",
            "I revise caution; research follows.",
            "I take a step; evidence follows."
        ]);

    private static string SearchFact(string facts, string? location)
    {
        return facts.Contains("recovered", StringComparison.OrdinalIgnoreCase)
            ? $"I finish the search at {location ?? "the site"}; no cargo changes my Backpack."
            : $"I finish the search at {location ?? "the site"}; the locker keeps its silence.";
    }

    private static string CompactFactFragment(string text)
    {
        var trimmed = text.Trim();
        var boundaries = SentenceEndIndexes(trimmed);
        if (boundaries.Count == 0)
            return trimmed.TrimEnd('.', '!', '?');
        var characters = trimmed.ToCharArray();
        foreach (var boundary in boundaries.Where(boundary => boundary < trimmed.Length))
            characters[boundary - 1] = ';';
        return new string(characters).TrimEnd('.', '!', '?');
    }

    private static string LootOutcomeFact(
        IReadOnlyList<RaidEventView> members,
        RaidEventView primary,
        string[] items)
    {
        var location = members
            .Select(member => member.Location)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
            ?? primary.Location;
        if (members.Any(member =>
                member.Kind is "RobotDefeated" or "RobotDefeatCargoResolved" or "RobotEscaped" or
                    "RobotCombatStarted"))
        {
            var list = items.Length == 1
                ? items[0]
                : $"{string.Join(", ", items[..^1])} and {items[^1]}";
            return items.Length == 1
                ? $"I secure {list} from the resolved A.R.C. unit cargo."
                : $"I secure {list} from the resolved A.R.C. unit cargo.";
        }
        return LootSentence(location, items);
    }

    private static string LootSentence(string? location, string[] items)
    {
        var list = items.Length == 1
            ? items[0]
            : $"{string.Join(", ", items[..^1])} and {items[^1]}";
        return items.Length == 1
            ? $"I finish the search at {location ?? "the site"}; {list} changes pockets."
            : $"I finish the search at {location ?? "the site"}; {list} change pockets.";
    }

    private static string RobotDefeatFact(string facts, string? variantKey)
    {
        var robot = RobotName(facts, "the A.R.C. unit");
        if (facts.Contains(
            "no standing contributor remains", StringComparison.OrdinalIgnoreCase))
            return StableVariant(variantKey, [
                $"I get the report: {robot} is disabled; nobody remains to claim its cargo.",
                $"I hear {robot} is disabled. Its cargo remains unclaimed and awkward."
            ]);
        if (facts.Contains("salvage cargo is claimed", StringComparison.OrdinalIgnoreCase))
            return StableVariant(variantKey, [
                $"I get the report: {robot} is disabled; its cargo is claimed.",
                $"I hear {robot} is disabled. The cargo has a new owner."
            ]);
        return StableVariant(variantKey, [
            $"I get the report: {robot} is disabled; the Depot locker is accessible.",
            $"I hear {robot} is disabled. The locker has lost its gatekeeper."
        ]);
    }

    private static string RobotEscapeFact(string facts, string? variantKey)
    {
        var robot = RobotName(facts, "the A.R.C. unit");
        if (facts.Contains("overran all fighters", StringComparison.OrdinalIgnoreCase))
            return StableVariant(variantKey, [
                $"I get the report: {robot} overran the fighters; the Depot opportunity is lost.",
                $"I hear {robot} overran the fighters. The locker is closed for this raid."
            ]);
        if (facts.Contains("no remaining fighters", StringComparison.OrdinalIgnoreCase))
            return StableVariant(variantKey, [
                $"I get the report: {robot} has no fighters left to face; the Depot opportunity is lost.",
                $"I hear {robot} has no remaining opponent. The locker stays lost for this raid."
            ]);
        return StableVariant(variantKey, [
            $"I get the report: {robot} escaped; the Depot opportunity is lost.",
            $"I hear {robot} left the fight. The locker stays closed for this raid."
        ]);
    }

    private static string RaidAdmissionFact(string? variantKey) =>
        StableVariant(variantKey, [
            "I join another raid. Desperanza stamps me away with suspicious speed.",
            "I take the next pod. Desperanza considers the tube my chaperone.",
            "I head below again. The departure stamp looks relieved.",
            "I accept the next raid. The tunnel has already changed the subject.",
            "I leave Desperanza again. My Backpack recognizes the routine.",
            "I take my place in the raid line. The gate calls that progress."
        ]);

    private static string StableVariant(string? key, IReadOnlyList<string> variants)
    {
        if (key is null)
            return variants[0];
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        var index = (int)(BitConverter.ToUInt32(hash, 0) % (uint)variants.Count);
        return variants[index];
    }

    private static string VehicleName(string facts)
    {
        var match = Regex.Match(facts, @"\AA (.+?) is called to the platform",
            RegexOptions.CultureInvariant);
        return match.Success ? match.Groups[1].Value : "ride";
    }

    private static string CompactQuietCap(string text)
    {
        var line = text.StartsWith("Raider: ", StringComparison.Ordinal)
            ? text["Raider: ".Length..]
            : text;
        line = line.Replace("[DRAFT] ", string.Empty, StringComparison.Ordinal)
            .Replace("[PRESENTATION] ", string.Empty, StringComparison.Ordinal)
            .Replace(" No gameplay effects.", string.Empty, StringComparison.Ordinal)
            .Trim();
        if (line.Contains("admission pulse", StringComparison.OrdinalIgnoreCase))
            return "I wait for admission. The gate is enjoying its dramatic pause.";
        if (line.Contains("Settling in", StringComparison.OrdinalIgnoreCase))
            return "I settle back in. The next errand can find me without applause.";
        if (line.Contains("duty is paused", StringComparison.OrdinalIgnoreCase))
            return "I wait in Desperanza. Paused duty still has a chair.";
        if (line.Contains("ready in Desperanza", StringComparison.OrdinalIgnoreCase))
            return "I am ready in Desperanza. The gate is still finding its stamp.";
        if (line.StartsWith("Staged ", StringComparison.Ordinal))
            return "I stage my field supplies. The Backpack has not approved their seating.";
        if (line.StartsWith("I staged ", StringComparison.Ordinal))
            return FirstSentences(line, 2);
        if (line.StartsWith("Sold ", StringComparison.Ordinal))
            return "I sell a Stash lot. The desk calls the dust collectible.";
        if (line.StartsWith("Bought ", StringComparison.Ordinal))
            return "I buy the planned supplies. The receipt calls them preparation.";
        if (line.StartsWith("Repaired ", StringComparison.Ordinal))
            return "I repair my weapon. Gear Weirdos calls the old dents folklore.";
        return CompactAside(line);
    }

    private static string CompactAside(string text)
    {
        var two = FirstSentences(text, 2);
        var boundaries = SentenceEndIndexes(two);
        if (boundaries.Count < 2)
            return two.Trim();
        var split = boundaries[0];
        var first = two[..split].TrimEnd().TrimEnd('.', '!', '?').Trim();
        var second = two[split..].TrimStart();
        if (second.Length > 0 && char.IsLetter(second[0]) &&
            !Regex.IsMatch(second, @"\A(?:I\b|Desperanza\b|A\.R\.C\.|Handler\b|Backpack\b|Stash\b|Gear Weirdos\b|Hatch Authority\b|Medbay\b|Permit Choir\b|Nearly Fresh\b|Water Ration Desk\b|Exit Strategy Booth\b)"))
            second = char.ToLowerInvariant(second[0]) + second[1..];
        return $"{first}; {second}";
    }

    private static string FirstSentences(string text, int count)
    {
        var trimmed = text.Trim();
        var boundaries = SentenceEndIndexes(trimmed);
        if (boundaries.Count <= count)
            return trimmed;
        return trimmed[..boundaries[count - 1]].Trim();
    }

    private static IReadOnlyList<int> SentenceEndIndexes(string text)
    {
        var boundaries = new List<int>();
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (character is '!' or '?')
            {
                boundaries.Add(index + 1);
                continue;
            }
            if (character != '.')
                continue;
            if (index > 0 && index + 1 < text.Length &&
                char.IsDigit(text[index - 1]) && char.IsDigit(text[index + 1]))
                continue;
            if (IsInitialismPeriod(text, index))
                continue;
            boundaries.Add(index + 1);
        }
        return boundaries;
    }

    private static bool IsInitialismPeriod(string text, int periodIndex)
    {
        var letterIndex = periodIndex - 1;
        if (letterIndex < 0 || !char.IsUpper(text[letterIndex]))
            return false;
        if (periodIndex + 1 < text.Length &&
            char.IsUpper(text[periodIndex + 1]) &&
            periodIndex + 2 < text.Length &&
            text[periodIndex + 2] == '.')
            return true;
        if (letterIndex > 0 && text[letterIndex - 1] == '.')
        {
            var initialIndex = letterIndex - 2;
            if (initialIndex >= 0 && char.IsUpper(text[initialIndex]))
                return true;
        }
        var remaining = periodIndex + 1 < text.Length ? text[(periodIndex + 1)..] : string.Empty;
        return remaining.StartsWith(" means ", StringComparison.Ordinal) &&
               letterIndex >= 3 &&
               text[(letterIndex - 3)..(letterIndex + 1)]
                   .Split('.', StringSplitOptions.RemoveEmptyEntries)
                   .All(token => token.Length == 1);
    }

    private static string ShortRaidId(string raidId) =>
        raidId.Length <= 8 ? raidId : raidId[^8..];

    private static string OrdinalSlot(int ordinal) => ordinal switch
    {
        1 => "raider-one",
        2 => "raider-two",
        _ => $"raider-{ordinal:000}"
    };

    private static string DisplayName(string slot) => RaidIdentity.DisplayName(slot);

    private static void ValidateSlot(string slot)
    {
        if (!RaidIdentity.IsValidSlot(slot))
            throw new RaidCommandException("InvalidDevelopmentIdentity");
    }

    private static string CreateSecret(int byteCount) =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(byteCount))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_').ToUpperInvariant();
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(Convert.FromHexString(left), Convert.FromHexString(right));
    private RaidState RestoreDurableWorldState(DurableWorldCheckpoint checkpoint)
    {
        try
        {
            var compatibleRulesVersion =
                checkpoint.RulesVersion == BalanceExperimentRules.RulesVersion(checkpoint.BalanceExperimentArm)
                || checkpoint.BalanceExperimentArm == BalanceExperimentArm.Arm3Baseline
                    && checkpoint.RulesVersion == RaidSimulation.LifeRulesVersion
                || checkpoint.BalanceExperimentArm == BalanceExperimentArm.Arm3Baseline
                    && checkpoint.RulesVersion == "desperanza-bal-4-arm3-econ3b-v1";
            if (!Enum.IsDefined(checkpoint.BalanceExperimentArm)
                || checkpoint.StateType != typeof(RaidState).FullName
                || !compatibleRulesVersion)
                throw new InvalidOperationException(
                    $"World checkpoint '{checkpoint.RaidId}' is incompatible with the current state or rules.");
            var simulation = new RaidSimulation(
                checkpoint.RaidId,
                checkpoint.StartedAtUtc,
                checkpoint.Seed,
                narrator,
                catalog,
                useTableBackedLoot: checkpoint.UseTableBackedLoot,
                fastPacing: checkpoint.FastPacing,
                riskReward: checkpoint.RiskReward,
                danger: checkpoint.Danger,
                conditionMomentum: 0,
                balanceExperimentArm: checkpoint.BalanceExperimentArm,
                diaryAsideSelector: diaryAsideSelector,
                maxRaiders: worldRaidCapacity,
                lifeOptions: new LifeDecisionOptions(
                    checkpoint.RulesVersion == RaidSimulation.LifeRulesVersion));
            simulation.RestoreDurableState(checkpoint.StateJson);
            if (simulation.ParticipantCount == 0
                || simulation.RaidId != checkpoint.RaidId
                || simulation.Revision != checkpoint.Revision)
                throw new InvalidOperationException(
                    $"World checkpoint '{checkpoint.RaidId}' is inconsistent.");
            return new RaidState(checkpoint.InviteHash, simulation);
        }
        catch (JsonException exception)
        {
            throw new WorldCheckpointCorruptionException(checkpoint.RaidId, exception);
        }
        catch (InvalidOperationException exception)
        {
            throw new WorldCheckpointCorruptionException(checkpoint.RaidId, exception);
        }
        catch (KeyNotFoundException exception)
        {
            throw new WorldCheckpointCorruptionException(checkpoint.RaidId, exception);
        }
        catch (ArgumentException exception)
        {
            throw new WorldCheckpointCorruptionException(checkpoint.RaidId, exception);
        }
        catch (NotSupportedException exception)
        {
            throw new WorldCheckpointCorruptionException(checkpoint.RaidId, exception);
        }
        catch (IndexOutOfRangeException exception)
        {
            throw new WorldCheckpointCorruptionException(checkpoint.RaidId, exception);
        }
        catch (NullReferenceException exception)
        {
            throw new WorldCheckpointCorruptionException(checkpoint.RaidId, exception);
        }
    }

    private sealed class WorldCheckpointCorruptionException(string raidId, Exception inner)
        : Exception($"World checkpoint '{raidId}' is corrupt or unreadable.", inner);

    internal static bool TrySerializeDurableWorldState(
        Type stateType,
        object state,
        out DurableWorldCheckpoint checkpoint)
    {
        if (stateType != typeof(RaidState) || state is not RaidState raidState)
        {
            checkpoint = null!;
            return false;
        }
        var simulation = raidState.Simulation;
        checkpoint = new DurableWorldCheckpoint(
            simulation.RaidId,
            raidState.InviteHash,
            stateType.FullName!,
            simulation.DurableSeed,
            simulation.StartsAt,
            simulation.EffectiveRulesVersion,
            simulation.DurableBalanceExperimentArm,
            simulation.DurableUseTableBackedLoot,
            simulation.DurableFastPacing,
            simulation.DurableRiskReward,
            simulation.Condition.Danger,
            simulation.CaptureDurableState(),
            simulation.Revision,
            IsActive: false);
        return true;
    }

    internal static IReadOnlyList<DurableItemCustody> DurableWorldItemCustody(
        Type stateType,
        object state) =>
        stateType == typeof(RaidState) && state is RaidState raidState
            ? raidState.Simulation.CaptureDurableItemCustody()
            : [];

    private sealed record RaidState(
        string? InviteHash,
        RaidSimulation Simulation) : ITransactionalAggregate
    {
        object ITransactionalAggregate.SnapshotState() =>
            ((ITransactionalAggregate)Simulation).SnapshotState();

        void ITransactionalAggregate.RestoreState(object snapshot) =>
            ((ITransactionalAggregate)Simulation).RestoreState(snapshot);
    }
    private sealed record PlayerPrincipal(string RaidId, string PlayerId);
    private sealed record PreparationErrand(
        string Key,
        DateTimeOffset DueAt,
        string Label,
        Action<DateTimeOffset> Commit,
        bool Paced,
        bool Optional);

    private sealed record PreparationErrandDurableState(
        string Key,
        DateTimeOffset DueAt,
        string Label,
        bool Paced,
        bool Optional);
    private sealed class HubActivityThreadState(
        string activityId,
        string name,
        string location,
        DateTimeOffset startedAt,
        DateTimeOffset expectedEndsAt,
        int totalTicks,
        int serviceCharge,
        string summary,
        string endingLine,
        string interruptedLine,
        HubStagedActivityState? stagedActivity = null)
    {
        public string ActivityId { get; } = activityId;
        public string Name { get; } = name;
        public string Location { get; } = location;
        public DateTimeOffset StartedAt { get; } = startedAt;
        public DateTimeOffset ExpectedEndsAt { get; } = expectedEndsAt;
        public int TotalTicks { get; } = totalTicks;
        public int ServiceCharge { get; } = serviceCharge;
        public string Summary { get; } = summary;
        public string EndingLine { get; } = endingLine;
        public string InterruptedLine { get; } = interruptedLine;
        public HubStagedActivityState? StagedActivity { get; } = stagedActivity;
        public List<HubThreadLog> Logs { get; } = [];
    }

    private sealed record HubStagedActivityState(
        string ContentVersion,
        string DefinitionId,
        string Header,
        string ContextLabel,
        IReadOnlyList<HubStagedStageState> Stages,
        string CompletionLine,
        string InterruptionLine);

    private sealed record HubStagedStageState(
        string StageId,
        string Caption,
        int ProgressFromPermille,
        int ProgressToPermille,
        string LineId,
        string Line,
        string Family);

    private sealed record HubThreadLog(DateTimeOffset At, string Text);
    private sealed record HubActivityCandidate(
        string Key,
        string Name,
        string Place,
        int MinimumMinutes,
        int MaximumMinutes,
        int Score,
        int Cost = 0);
    internal sealed record HubActivityCommit(
        int Sequence,
        DateTimeOffset At,
        string SourceEventId,
        string Text,
        string FactsText);
    internal sealed record CommittedRaidEvent(
        string RaidId,
        RaidEventView Event,
        IReadOnlyList<SharedRecipientView>? SharedRecipients = null,
        CombatReceiptView? CombatReceipt = null);

    private sealed class TraderCycleStock(TraderStockSnapshot snapshot) : ITransactionalAggregate
    {
        private readonly Dictionary<string, int> remaining = snapshot.Items
            .Where(item => item.Quantity is not null)
            .ToDictionary(item => item.CatalogId, item => item.Quantity!.Value,
                StringComparer.OrdinalIgnoreCase);

        public IReadOnlyDictionary<string, int> AvailableQuantities => remaining
            .Where(entry => entry.Value > 0)
            .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.OrdinalIgnoreCase);

        public int Remaining(string catalogId) => remaining.GetValueOrDefault(catalogId);

        public bool TryBuy(string catalogId, int quantity)
        {
            if (quantity <= 0 || Remaining(catalogId) < quantity)
                return false;
            remaining[catalogId] -= quantity;
            return true;
        }

        object ITransactionalAggregate.SnapshotState() =>
            new Dictionary<string, int>(remaining, StringComparer.OrdinalIgnoreCase);

        void ITransactionalAggregate.RestoreState(object snapshot)
        {
            remaining.Clear();
            foreach (var quantity in (Dictionary<string, int>)snapshot)
                remaining.Add(quantity.Key, quantity.Value);
        }

        public TraderStockSnapshot CaptureDurable() => new(
            snapshot.CycleIndex,
            snapshot.Items.Select(item => item with
            {
                Quantity = item.Quantity is null ? null : Remaining(item.CatalogId)
            }).ToArray());

        public TraderStockView Project() => new(
            snapshot.CycleIndex,
            snapshot.Items.Select(item => new TraderStockItemView(
                item.CatalogId,
                item.Name,
                item.Category,
                item.Quantity is null ? null : Remaining(item.CatalogId),
                item.UnitPrice)).ToArray());
    }

    private sealed class HandlerState(
        string slot,
        string playerId,
        string enrollmentRequestId,
        string accessToken) : ITransactionalAggregate
    {
        public string Slot { get; } = slot;
        public string PlayerId { get; } = playerId;
        public string EnrollmentRequestId { get; } = enrollmentRequestId;
        public string AccessToken { get; } = accessToken;
        public int TraitSeed { get; init; }
        public DateTimeOffset EnrolledAt { get; set; }
        public DateTimeOffset? LastAdmittedAt { get; set; }
        public int HighAdmissionsStarted { get; set; }
        public HashSet<string> OfferedHighRaidIds { get; } = new(StringComparer.Ordinal);
        public HashSet<string> GateBlockedHighRaidIds { get; } = new(StringComparer.Ordinal);
        public HashSet<string> AgeBlockedHighRaidIds { get; } = new(StringComparer.Ordinal);
        public List<HighAdmissionEvent> HighAdmissionEvents { get; } = [];
        public RaiderPrimaryTrait PrimaryTrait => RaiderEconomyPolicy.TraitFromSeed(TraitSeed);
        public bool DutyEnabled { get; set; } = true;
        public bool IsHome { get; set; } = true;
        public bool HomeReadinessLogged { get; set; }
        public DateTimeOffset? HomeAvailableAt { get; set; }
        public DateTimeOffset? HomeArrivedAt { get; set; }
        public DateTimeOffset? AdmissionWatchdogWarnedAt { get; set; }
        public int HomeVisit { get; set; }
        public int PreparationStartedVisit { get; set; }
        public int PreparationCompletedVisit { get; set; }
        public List<PreparationDecisionView> LatestPreparationDecisions { get; } = [];
        public List<PreparationErrand> PendingErrands { get; } = [];
        public RaiderPreparationPlan? PreparationPlan { get; set; }
        public int PreparationReserveShiftPercent { get; set; }
        public bool PreparationPaced { get; set; }
        public IReadOnlyList<PreparationErrandDurableState> RestoredPendingErrands { get; set; } = [];
        public string? HubErrandLabel { get; set; }
        public DateTimeOffset? NextHubActivityAt { get; set; }
        public int HubActivitySequence { get; set; }
        public DiaryPacingState? DiaryPacing { get; set; }
        public DiaryPacingResumeSnapshot? RestoredDiaryPacing { get; set; }
        public Dictionary<string, DiaryEventTier> PacingEventTiers { get; } = new(StringComparer.Ordinal);
        public HashSet<string> PacingVisitedLocations { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, CommittedRaidEvent> CommittedRaidEvents { get; } =
            new(StringComparer.Ordinal);
        public HubActivityThreadState? HubThread { get; set; }
        public List<HubActivityCommit> HubActivityCommits { get; } = [];
        public List<ActivitySelectionHistoryEntry> HubActivitySelectionHistory { get; } = [];
        public HashSet<string> HubPlacesVisitedThisStay { get; } = new(StringComparer.Ordinal);
        public bool LastRaidWeaponWore { get; set; }
        public string? CurrentRaidId { get; set; }
        public MedicalWingRecoveryState? MedicalWingRecovery { get; set; }
        public IReadOnlyList<ItemView> LastExtractedLoot { get; set; } = [];
        public List<HandlerEventView> Events { get; } = [];
        public ReturnSummaryView? LastReturnSummary { get; set; }
        public RaiderPersonality? Personality { get; set; }
        public RaiderStatistics Stats { get; } = new();
        public RaiderInventoryState InventoryState { get; set; } = null!;
        public RaiderBalanceState BalanceState { get; set; } = null!;
        public int Coins
        {
            get => BalanceState.Coins;
            set => BalanceState.Coins = value;
        }
        public HomeStash Stash => InventoryState.Stash;
        public List<OwnedWeapon> OwnedWeapons => InventoryState.OwnedWeapons;
        public string? EquippedWeaponInstanceId
        {
            get => InventoryState.EquippedWeaponInstanceId;
            set => InventoryState.EquippedWeaponInstanceId = value;
        }
        public string? DeployedWeaponCatalogId
        {
            get => InventoryState.DeployedWeaponCatalogId;
            set => InventoryState.DeployedWeaponCatalogId = value;
        }
        /// <summary>Raider-owned shield and durability, persisted across raids. KO clears it; admission never repairs it.</summary>
        public ShieldLoadout Shield
        {
            get => InventoryState.Shield;
            set => InventoryState.Shield = value;
        }
        /// <summary>The shield state committed at the most recent admission; the settlement baseline for wear.</summary>
        public ShieldLoadout DeployedShield
        {
            get => InventoryState.DeployedShield;
            set => InventoryState.DeployedShield = value;
        }
        /// <summary>Home visit whose single shield-desk decision has committed; guards against repeat commits.</summary>
        public int ShieldDecisionVisit
        {
            get => InventoryState.ShieldDecisionVisit;
            set => InventoryState.ShieldDecisionVisit = value;
        }
        public Dictionary<string, int> SupplyStock => InventoryState.SupplyStock;
        public Dictionary<string, int> StagedSupplies => InventoryState.StagedSupplies;
        public int SignalCurrent
        {
            get => BalanceState.SignalCurrent;
            set => BalanceState.SignalCurrent = value;
        }
        public RaiderVoiceState? VoiceState { get; set; }
        public int SignalMax
        {
            get => BalanceState.SignalMax;
            set => BalanceState.SignalMax = value;
        }
        public DateTimeOffset LastSignalRegenAt
        {
            get => BalanceState.LastSignalRegenAt;
            set => BalanceState.LastSignalRegenAt = value;
        }
        public PendingEconomyNudge? PendingEconomyNudge { get; set; }
        public List<EconomyNudgeTelemetry> EconomyNudgeOutcomes { get; } = [];

        object ITransactionalAggregate.SnapshotState() => new HandlerStateSnapshot(
            EnrolledAt,
            LastAdmittedAt,
            HighAdmissionsStarted,
            OfferedHighRaidIds.ToArray(),
            GateBlockedHighRaidIds.ToArray(),
            AgeBlockedHighRaidIds.ToArray(),
            HighAdmissionEvents.ToArray(),
            DutyEnabled,
            IsHome,
            HomeReadinessLogged,
            HomeAvailableAt,
            HomeArrivedAt,
            AdmissionWatchdogWarnedAt,
            HomeVisit,
            PreparationStartedVisit,
            PreparationCompletedVisit,
            LatestPreparationDecisions.ToArray(),
            PendingErrands.ToArray(),
            RestoredPendingErrands.ToArray(),
            PreparationPlan,
            PreparationReserveShiftPercent,
            PreparationPaced,
            HubErrandLabel,
            NextHubActivityAt,
            HubActivitySequence,
            DiaryPacing is null
                ? null
                : new TransactionalObjectSnapshot(
                    DiaryPacing,
                    ((ITransactionalAggregate)DiaryPacing).SnapshotState()),
            new Dictionary<string, DiaryEventTier>(PacingEventTiers, StringComparer.Ordinal),
            PacingVisitedLocations.ToArray(),
            new Dictionary<string, CommittedRaidEvent>(CommittedRaidEvents, StringComparer.Ordinal),
            HubActivityThreadSnapshot.Capture(HubThread),
            HubActivityCommits.ToArray(),
            HubActivitySelectionHistory.ToArray(),
            HubPlacesVisitedThisStay.ToArray(),
            LastRaidWeaponWore,
            CurrentRaidId,
            MedicalWingRecovery,
            LastExtractedLoot.ToArray(),
            Events.ToArray(),
            LastReturnSummary,
            Personality,
            new TransactionalObjectSnapshot(
                Stats,
                ((ITransactionalAggregate)Stats).SnapshotState()),
            VoiceState,
            PendingEconomyNudge,
            EconomyNudgeOutcomes.ToArray());

        void ITransactionalAggregate.RestoreState(object snapshot)
        {
            var state = (HandlerStateSnapshot)snapshot;
            EnrolledAt = state.EnrolledAt;
            LastAdmittedAt = state.LastAdmittedAt;
            HighAdmissionsStarted = state.HighAdmissionsStarted;
            OfferedHighRaidIds.Clear();
            foreach (var raidId in state.OfferedHighRaidIds) OfferedHighRaidIds.Add(raidId);
            GateBlockedHighRaidIds.Clear();
            foreach (var raidId in state.GateBlockedHighRaidIds) GateBlockedHighRaidIds.Add(raidId);
            AgeBlockedHighRaidIds.Clear();
            foreach (var raidId in state.AgeBlockedHighRaidIds) AgeBlockedHighRaidIds.Add(raidId);
            HighAdmissionEvents.Clear();
            HighAdmissionEvents.AddRange(state.HighAdmissionEvents);
            DutyEnabled = state.DutyEnabled;
            IsHome = state.IsHome;
            HomeReadinessLogged = state.HomeReadinessLogged;
            HomeAvailableAt = state.HomeAvailableAt;
            HomeArrivedAt = state.HomeArrivedAt;
            AdmissionWatchdogWarnedAt = state.AdmissionWatchdogWarnedAt;
            HomeVisit = state.HomeVisit;
            PreparationStartedVisit = state.PreparationStartedVisit;
            PreparationCompletedVisit = state.PreparationCompletedVisit;
            LatestPreparationDecisions.Clear();
            LatestPreparationDecisions.AddRange(state.LatestPreparationDecisions);
            PendingErrands.Clear();
            PendingErrands.AddRange(state.PendingErrands);
            RestoredPendingErrands = state.RestoredPendingErrands;
            PreparationPlan = state.PreparationPlan;
            PreparationReserveShiftPercent = state.PreparationReserveShiftPercent;
            PreparationPaced = state.PreparationPaced;
            HubErrandLabel = state.HubErrandLabel;
            NextHubActivityAt = state.NextHubActivityAt;
            HubActivitySequence = state.HubActivitySequence;
            if (state.DiaryPacing is null)
            {
                DiaryPacing = null;
            }
            else
            {
                state.DiaryPacing.State.RestoreState(state.DiaryPacing.Snapshot);
                DiaryPacing = (DiaryPacingState)state.DiaryPacing.State;
            }
            RestoredDiaryPacing = null;
            PacingEventTiers.Clear();
            foreach (var tier in state.PacingEventTiers) PacingEventTiers.Add(tier.Key, tier.Value);
            PacingVisitedLocations.Clear();
            foreach (var location in state.PacingVisitedLocations) PacingVisitedLocations.Add(location);
            CommittedRaidEvents.Clear();
            foreach (var committed in state.CommittedRaidEvents)
                CommittedRaidEvents.Add(committed.Key, committed.Value);
            HubThread = state.HubThread?.Restore();
            HubActivityCommits.Clear();
            HubActivityCommits.AddRange(state.HubActivityCommits);
            HubActivitySelectionHistory.Clear();
            HubActivitySelectionHistory.AddRange(
                state.HubActivitySelectionHistory ?? []);
            HubPlacesVisitedThisStay.Clear();
            foreach (var place in state.HubPlacesVisitedThisStay) HubPlacesVisitedThisStay.Add(place);
            LastRaidWeaponWore = state.LastRaidWeaponWore;
            CurrentRaidId = state.CurrentRaidId;
            MedicalWingRecovery = state.MedicalWingRecovery;
            LastExtractedLoot = state.LastExtractedLoot;
            Events.Clear();
            Events.AddRange(state.Events);
            LastReturnSummary = state.LastReturnSummary;
            Personality = state.Personality;
            state.Stats.State.RestoreState(state.Stats.Snapshot);
            VoiceState = state.VoiceState;
            PendingEconomyNudge = state.PendingEconomyNudge;
            EconomyNudgeOutcomes.Clear();
            EconomyNudgeOutcomes.AddRange(state.EconomyNudgeOutcomes);
        }
    }

    private sealed record PendingEconomyNudge(string CommandId, string ActionType, DateTimeOffset RequestedAt);

    public sealed record MedicalWingRecoveryState(
        string RecoveryId,
        DateTimeOffset StartedAt,
        DateTimeOffset DeadlineAt,
        bool DutyEnabledBeforeRecovery,
        DateTimeOffset? RecoveredAt = null,
        string? ExitReason = null,
        DateTimeOffset? NextDiaryAt = null,
        int DiarySequence = 0,
        IReadOnlyList<string>? DiarySelectionLines = null,
        IReadOnlyList<string>? DiarySelectionFamilies = null);

    private sealed record HandlerDurableSnapshot(
        string Slot,
        string PlayerId,
        string EnrollmentRequestId,
        string AccessToken,
        int TraitSeed,
        DateTimeOffset EnrolledAt,
        DateTimeOffset? LastAdmittedAt,
        int HighAdmissionsStarted,
        IReadOnlyList<string> OfferedHighRaidIds,
        IReadOnlyList<string> GateBlockedHighRaidIds,
        IReadOnlyList<string> AgeBlockedHighRaidIds,
        IReadOnlyList<HighAdmissionEvent> HighAdmissionEvents,
        bool DutyEnabled,
        bool IsHome,
        bool HomeReadinessLogged,
        DateTimeOffset? HomeAvailableAt,
        DateTimeOffset? HomeArrivedAt,
        int HomeVisit,
        int PreparationStartedVisit,
        int PreparationCompletedVisit,
        IReadOnlyList<PreparationDecisionView> LatestPreparationDecisions,
        RaiderPreparationPlan? PreparationPlan,
        int PreparationReserveShiftPercent,
        bool PreparationPaced,
        IReadOnlyList<PreparationErrandDurableState> PendingErrands,
        string? HubErrandLabel,
        DateTimeOffset? NextHubActivityAt,
        int HubActivitySequence,
        bool LastRaidWeaponWore,
        string? CurrentRaidId,
        MedicalWingRecoveryState? MedicalWingRecovery,
        IReadOnlyList<ItemView> LastExtractedLoot,
        IReadOnlyList<HandlerEventView> Events,
        ReturnSummaryView? LastReturnSummary,
        RaiderPersonality? Personality,
        RaiderStatisticsDurableState Statistics,
        RaiderVoiceState? VoiceState,
        PendingEconomyNudge? PendingEconomyNudge,
        IReadOnlyList<EconomyNudgeTelemetry> EconomyNudgeOutcomes,
        DateTimeOffset? AdmissionWatchdogWarnedAt = null,
        DiaryPacingResumeSnapshot? DiaryPacing = null,
        IReadOnlyList<CommittedRaidEvent>? CommittedRaidEvents = null,
        HubActivityThreadSnapshot? HubThread = null,
        IReadOnlyList<HubActivityCommit>? HubActivityCommits = null,
        IReadOnlyList<ActivitySelectionHistoryEntry>? HubActivitySelectionHistory = null,
        IReadOnlyList<string>? HubPlacesVisitedThisStay = null)
    {
        public static HandlerDurableSnapshot Capture(HandlerState state) => new(
            state.Slot,
            state.PlayerId,
            state.EnrollmentRequestId,
            state.AccessToken,
            state.TraitSeed,
            state.EnrolledAt,
            state.LastAdmittedAt,
            state.HighAdmissionsStarted,
            state.OfferedHighRaidIds.ToArray(),
            state.GateBlockedHighRaidIds.ToArray(),
            state.AgeBlockedHighRaidIds.ToArray(),
            state.HighAdmissionEvents.ToArray(),
            state.DutyEnabled,
            state.IsHome,
            state.HomeReadinessLogged,
            state.HomeAvailableAt,
            state.HomeArrivedAt,
            state.HomeVisit,
            state.PreparationStartedVisit,
            state.PreparationCompletedVisit,
            state.LatestPreparationDecisions.ToArray(),
            state.PreparationPlan,
            state.PreparationReserveShiftPercent,
            state.PreparationPaced,
            state.PendingErrands.Select(errand => new PreparationErrandDurableState(
                errand.Key, errand.DueAt, errand.Label, errand.Paced, errand.Optional)).ToArray(),
            state.HubErrandLabel,
            state.NextHubActivityAt,
            state.HubActivitySequence,
            state.LastRaidWeaponWore,
            state.CurrentRaidId,
            state.MedicalWingRecovery,
            state.LastExtractedLoot.ToArray(),
            state.Events.ToArray(),
            state.LastReturnSummary,
            state.Personality,
            state.Stats.CaptureDurable(),
            state.VoiceState,
            state.PendingEconomyNudge,
            state.EconomyNudgeOutcomes.ToArray(),
            state.AdmissionWatchdogWarnedAt,
            state.DiaryPacing?.CaptureResumeState(),
            state.CommittedRaidEvents
                .OrderBy(pair => pair.Value.Event.At)
                .ThenBy(pair => pair.Value.RaidId, StringComparer.Ordinal)
                .ThenBy(pair => pair.Value.Event.Sequence)
                .TakeLast(RetainedCommittedRaidEvents)
                .Select(pair => pair.Value)
                .ToArray(),
            HubActivityThreadSnapshot.Capture(state.HubThread),
            state.HubActivityCommits.TakeLast(RetainedHubActivityCommits).ToArray(),
            state.HubActivitySelectionHistory.Take(30).ToArray(),
            state.HubPlacesVisitedThisStay.ToArray());

        public HandlerState Restore()
        {
            var state = new HandlerState(Slot, PlayerId, EnrollmentRequestId, AccessToken)
            {
                TraitSeed = TraitSeed,
                EnrolledAt = EnrolledAt,
                LastAdmittedAt = LastAdmittedAt,
                HighAdmissionsStarted = HighAdmissionsStarted,
                DutyEnabled = DutyEnabled,
                IsHome = IsHome,
                HomeReadinessLogged = HomeReadinessLogged,
                HomeAvailableAt = HomeAvailableAt,
                HomeArrivedAt = HomeArrivedAt,
                AdmissionWatchdogWarnedAt = AdmissionWatchdogWarnedAt,
                HomeVisit = HomeVisit,
                PreparationStartedVisit = PreparationStartedVisit,
                PreparationCompletedVisit = PreparationCompletedVisit,
                PreparationPlan = PreparationPlan,
                PreparationReserveShiftPercent = PreparationReserveShiftPercent,
                PreparationPaced = PreparationPaced,
                RestoredPendingErrands = PendingErrands,
                HubErrandLabel = HubErrandLabel,
                NextHubActivityAt = NextHubActivityAt,
                HubActivitySequence = HubActivitySequence,
                LastRaidWeaponWore = LastRaidWeaponWore,
                CurrentRaidId = CurrentRaidId,
                MedicalWingRecovery = MedicalWingRecovery,
                LastExtractedLoot = LastExtractedLoot,
                LastReturnSummary = LastReturnSummary,
                Personality = Personality,
                VoiceState = VoiceState,
                PendingEconomyNudge = PendingEconomyNudge,
                RestoredDiaryPacing = DiaryPacing
            };
            foreach (var id in OfferedHighRaidIds) state.OfferedHighRaidIds.Add(id);
            foreach (var id in GateBlockedHighRaidIds) state.GateBlockedHighRaidIds.Add(id);
            foreach (var id in AgeBlockedHighRaidIds) state.AgeBlockedHighRaidIds.Add(id);
            state.HighAdmissionEvents.AddRange(HighAdmissionEvents);
            state.LatestPreparationDecisions.AddRange(LatestPreparationDecisions);
            state.Events.AddRange(Events);
            state.Stats.RestoreDurable(Statistics);
            state.EconomyNudgeOutcomes.AddRange(EconomyNudgeOutcomes);
            state.HubThread = HubThread?.Restore();
            state.HubActivityCommits.AddRange(
                (HubActivityCommits ?? []).TakeLast(RetainedHubActivityCommits));
            state.HubActivitySelectionHistory.AddRange(
                (HubActivitySelectionHistory ?? []).Take(30));
            foreach (var place in HubPlacesVisitedThisStay ?? [])
                state.HubPlacesVisitedThisStay.Add(place);
            foreach (var committed in CommittedRaidEvents ?? [])
                state.CommittedRaidEvents.TryAdd(
                    $"raid:{committed.RaidId}:{committed.Event.Sequence}",
                    committed);
            return state;
        }
    }

    private sealed record TransactionalObjectSnapshot(ITransactionalAggregate State, object Snapshot);

    private sealed record HandlerStateSnapshot(
        DateTimeOffset EnrolledAt,
        DateTimeOffset? LastAdmittedAt,
        int HighAdmissionsStarted,
        IReadOnlyList<string> OfferedHighRaidIds,
        IReadOnlyList<string> GateBlockedHighRaidIds,
        IReadOnlyList<string> AgeBlockedHighRaidIds,
        IReadOnlyList<HighAdmissionEvent> HighAdmissionEvents,
        bool DutyEnabled,
        bool IsHome,
        bool HomeReadinessLogged,
        DateTimeOffset? HomeAvailableAt,
        DateTimeOffset? HomeArrivedAt,
        DateTimeOffset? AdmissionWatchdogWarnedAt,
        int HomeVisit,
        int PreparationStartedVisit,
        int PreparationCompletedVisit,
        IReadOnlyList<PreparationDecisionView> LatestPreparationDecisions,
        IReadOnlyList<PreparationErrand> PendingErrands,
        IReadOnlyList<PreparationErrandDurableState> RestoredPendingErrands,
        RaiderPreparationPlan? PreparationPlan,
        int PreparationReserveShiftPercent,
        bool PreparationPaced,
        string? HubErrandLabel,
        DateTimeOffset? NextHubActivityAt,
        int HubActivitySequence,
        TransactionalObjectSnapshot? DiaryPacing,
        IReadOnlyDictionary<string, DiaryEventTier> PacingEventTiers,
        IReadOnlyList<string> PacingVisitedLocations,
        IReadOnlyDictionary<string, CommittedRaidEvent> CommittedRaidEvents,
        HubActivityThreadSnapshot? HubThread,
        IReadOnlyList<HubActivityCommit> HubActivityCommits,
        IReadOnlyList<ActivitySelectionHistoryEntry> HubActivitySelectionHistory,
        IReadOnlyList<string> HubPlacesVisitedThisStay,
        bool LastRaidWeaponWore,
        string? CurrentRaidId,
        MedicalWingRecoveryState? MedicalWingRecovery,
        IReadOnlyList<ItemView> LastExtractedLoot,
        IReadOnlyList<HandlerEventView> Events,
        ReturnSummaryView? LastReturnSummary,
        RaiderPersonality? Personality,
        TransactionalObjectSnapshot Stats,
        RaiderVoiceState? VoiceState,
        PendingEconomyNudge? PendingEconomyNudge,
        IReadOnlyList<EconomyNudgeTelemetry> EconomyNudgeOutcomes);

    private sealed record HubActivityThreadSnapshot(
        string ActivityId,
        string Name,
        string Location,
        DateTimeOffset StartedAt,
        DateTimeOffset ExpectedEndsAt,
        int TotalTicks,
        int ServiceCharge,
        string Summary,
        string EndingLine,
        string InterruptedLine,
        IReadOnlyList<HubThreadLog> Logs,
        HubStagedActivityState? StagedActivity = null)
    {
        public static HubActivityThreadSnapshot? Capture(HubActivityThreadState? thread) =>
            thread is null ? null : new(
                thread.ActivityId,
                thread.Name,
                thread.Location,
                thread.StartedAt,
                thread.ExpectedEndsAt,
                thread.TotalTicks,
                thread.ServiceCharge,
                thread.Summary,
                thread.EndingLine,
                thread.InterruptedLine,
                thread.Logs.ToArray(),
                thread.StagedActivity);

        public HubActivityThreadState Restore()
        {
            var thread = new HubActivityThreadState(
                ActivityId,
                Name,
                Location,
                StartedAt,
                ExpectedEndsAt,
                TotalTicks,
                ServiceCharge,
                Summary,
                EndingLine,
                InterruptedLine,
                StagedActivity);
            thread.Logs.AddRange(Logs);
            return thread;
        }
    }
}

public sealed record RaidRevision(string RaidId, int Revision);
public sealed record CreatedRaid(string RaidId, string InviteCode, string PlayerId, string AccessToken, RaidProjection Projection);
public sealed record JoinedRaid(string RaidId, string PlayerId, string AccessToken, RaidProjection Projection);
public sealed record EnrolledHandler(string AccessToken, HandlerProjection Projection);
internal sealed record AdmissionProbeSnapshot(
    string PlayerId,
    DateTimeOffset? LastAdmittedAt,
    string? CurrentRaidId,
    bool IsHome);
internal sealed record KnockoutMeasurementSnapshot(
    string PlayerId,
    string Slot,
    string Trait,
    ReturnSummaryView Summary,
    int SignalCurrent,
    DateTimeOffset? NextSignalAt,
    EconomyStatsView Economy);
internal sealed record KnockoutResumeMeasurementSnapshot(
    DateTimeOffset HomeArrivedAt,
    DateTimeOffset? HomeAvailableAt,
    bool PreparationPaced);

public sealed record DischargeRequest(string CommandId);
public sealed record ReadyUpRequest(string CommandId);
public sealed record HandlerProjection(
    string Slot,
    string PlayerId,
    string DisplayName,
    bool DutyEnabled,
    string Status,
    DateTimeOffset? HomeAvailableAt,
    string? CurrentRaidId,
    RaidProjection? Raid,
    IReadOnlyList<ItemView> MyLastExtractedLoot,
    IReadOnlyList<HandlerEventView> Comms,
    DateTimeOffset ServerTime,
    ReturnSummaryView? LastReturnSummary = null,
    IReadOnlyList<HandlerJournalEntryView>? FullJournal = null,
    int Coins = 0,
    int StashValue = 0,
    int StashCount = 0,
    int StashCapacity = HomeStash.MaxCapacity,
    IReadOnlyList<ItemView>? Stash = null,
    IReadOnlyList<StashGroupView>? StashGroups = null,
    OwnedWeapon? EquippedWeapon = null,
    IReadOnlyList<OwnedWeapon>? OwnedWeapons = null,
    IReadOnlyList<OwnedSupplyStack>? SupplyStock = null,
    IReadOnlyList<StagedSupplyItem>? StagedSupplies = null,
    ShopCatalogView? ShopCatalog = null,
    int SignalCurrent = 3,
    int SignalMax = 9,
    string? SecretHiddenPocketInstanceId = null,
    IReadOnlyList<HubResidentView>? HubResidents = null,
    bool IsHome = false,
    bool CanReadyUp = false,
    int ReadyUpSignalCost = 2,
    string PrimaryTrait = "Cautious",
    IReadOnlyList<PreparationDecisionView>? LatestPreparationDecisions = null,
    string? HubErrand = null,
    TraderStockView? TraderStock = null,
    RaiderStatsView? Stats = null,
    OwnedShieldView? Shield = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    ActivityThreadView? CurrentThread = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? PendingEconomyNudge = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<HandlerJournalEntryView>? TechnicalJournal = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<HandlerJournalEntryView>? ActivityEvents = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    NowView? Now = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    LoadoutView? Loadout = null,
    IReadOnlyList<ActionAvailabilityView>? ActionAvailability = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    DateTimeOffset? NextSignalAt = null);
internal sealed record EconomyNudgeTelemetry(string CommandId, string ActionType, string Outcome, DateTimeOffset At);
public sealed record TraderStockView(long CycleIndex, IReadOnlyList<TraderStockItemView> Items);
public sealed record TraderStockItemView(string CatalogId, string Name, string Category, int? Quantity, int UnitPrice);
public sealed record HubResidentView(
    string Slot,
    string DisplayName,
    string Status,
    DateTimeOffset? HomeAvailableAt);
public sealed record HandlerEventView(int Sequence, DateTimeOffset At, string Kind, string Text);
public sealed record PreparationDecisionView(DateTimeOffset At, string Kind, string Text);

public sealed record ReturnSummaryView(
    string RaidId,
    DateTimeOffset ExtractedAt,
    int SecuredLootCount,
    int TotalValue,
    IReadOnlyList<ItemView> Items,
    string DebriefSummary,
    IReadOnlyList<string> Highlights,
    HaulPayoffView? Payoff = null,
    AarDebriefView? AarDebrief = null,
    ItemAppraisalView? TopItemAppraisal = null,
    string Outcome = "Extracted",
    string? CauseOfDefeat = null,
    int LostHaulValue = 0,
    ItemView? PocketSalvagedItem = null,
    RaidResultView? RaidResult = null,
    int? TerminalCondition = null,
    int? MaxCondition = null,
    RaidThreadSummaryView? ThreadSummary = null
);

public sealed record HandlerJournalEntryView(
    long Sequence,
    string SourceEventId,
    string? RaidId,
    DateTimeOffset At,
    string Kind,
    string Channel,
    string Text,
    string? Location = null,
    string? Activity = null,
    string? Destination = null,
    int? DurationSeconds = null,
    int? HealthDelta = null,
    int? RobotDamageDealt = null,
    int? RobotDamageTaken = null,
    int? RobotRemainingHealth = null,
    string? RobotAttackName = null,
    int? RobotAttackRawDamage = null,
    string? ItemName = null,
    int? ItemValue = null,
    string? ItemInstanceId = null,
    string? OpportunityId = null,
    string? Reason = null,
    string? ThreadId = null,
    string? FactsText = null,
    string? Flavor = null,
    string NarrativeSource = "CanonFallback",
    string EnrichmentStatus = "NotRequested",
    string? EnrichmentReason = null,
    DiaryDisplayView? Display = null,
    RaidResultView? RaidResult = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    EventPresentationView? EventPresentation = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<SharedRecipientView>? SharedRecipients = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? CorrelationId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ActionType = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ReceiptOutcome = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? FilterBucket = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    CombatReceiptView? CombatReceipt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ChoiceOrOutcomeToken = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? ReasonTokens = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    bool LifeStream = false
)
{
    internal IReadOnlyList<OwnedJournalAllocation>? OwnerAllocations { get; init; }
}

internal sealed record OwnedJournalAllocation(
    string SourceEventId,
    string? RaidId,
    string? OpportunityId,
    string? ThreadId,
    long Sequence,
    string ItemName,
    string? ItemInstanceId);

public sealed record PagedCommsResponse(
    IReadOnlyList<HandlerJournalEntryView> Entries,
    int TotalCount,
    long NextSequence,
    bool HasMore,
    PrivateJournalCursor? Cursor = null,
    string? SnapshotReset = null,
    HandlerProjection? Snapshot = null)
{
    internal string? OwnerDisplayName { get; init; }

    internal static PagedCommsResponse CreateSnapshotReset(
        string raiderId,
        PrivateJournalCursor cursor,
        string reason) =>
        new([], 0, cursor.LastSequence, false, cursor, reason);
}

public sealed class RaidAccessException(string reason) : Exception(reason)
{
    public string Reason { get; } = reason;
}
public sealed class RaidCommandException(string reason) : Exception(reason)
{
    public string Reason { get; } = reason;
}
