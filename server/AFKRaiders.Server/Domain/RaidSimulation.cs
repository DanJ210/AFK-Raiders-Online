using AFKRaiders.Server.Content;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AFKRaiders.Server.Domain;

public sealed partial class RaidSimulation : ITransactionalAggregate
{
    public const string RulesVersion =
        "desperanza-bal-4-arm3-econ3b-ko1-life1a-v1";
    public const string LegacyRulesVersion =
        "desperanza-bal-4-arm3-econ3b-ko1-v1";
    public const string LifeRulesVersion = RulesVersion;
    public static readonly TimeSpan AdmissionWindow = TimeSpan.FromSeconds(20);
    public const int MaxRaiders = 2;
    private readonly int maxRaiders;
    internal int PacingWorldSeed => seed;
    private const int PodDeploymentSeconds = 60;
    private const int ExtractionVehicleArrivalSeconds = 60;
    private const int ExtractionBoardingWindowSeconds = 30;
    private const int DecisionIntervalSeconds = 30;
    private static readonly TimeSpan RobotRoundInterval = TimeSpan.FromSeconds(5);
    // Legacy fast-pacing fixture limit; risk/reward worlds use the BAL-2 danger profile's round count.
    private const int RobotRoundLimit = 3;
    private const int RobotDamageToRaider = 10;
    private int EffectiveRobotRoundLimit => riskReward && !fastPacing
        ? dangerProfile.RobotRounds
        : RobotRoundLimit;
    private readonly int seed;
    private readonly IRaidNarrator narrator;
    private readonly DiaryAsideSelector diaryAsideSelector;
    private readonly ILootCatalog catalog;
    private readonly bool useTableBackedLoot;
    private readonly bool fastPacing;
    private readonly bool riskReward;
    private readonly BalanceExperimentArm balanceExperimentArm;
    private readonly DangerProfile dangerProfile;
    private LifeDecisionOptions lifeOptions;
    private LifeDecisionContent? lifeDecisionContent;
    private readonly Action<LifeDecisionTickDiagnostic>? lifeDecisionObserver;
    private DateTimeOffset nextDecisionAt;
    private DateTimeOffset nextForecastAt;
    private DateTimeOffset? nextHazardAt;
    private bool deadlineResolved;
    private readonly List<HazardWarningView> hazardWarnings = [];
    private readonly HashSet<int> queuedNarration = [];
    private readonly List<SimRaider> raiders = [];
    private readonly List<RaidEventView> events = [];
    private readonly List<WorldItem> items;
    private readonly List<EncounterView> encounters = [];
    private readonly RobotState robot = new();
    private RobotEncounterView? robotEncounter;
    private SharedExtractionVehicle? sharedExtraction;
    private bool departed;
    private readonly Opportunity[] opportunities;
    private readonly List<PendingHandlerAction> pendingHandlerActions = [];
    private static readonly LocationView[] locations =
    [
        new("Entry Tunnel", ["Market"]),
        new("Market", ["Entry Tunnel", "Salvage Yard", "Service Depot", "Extraction Platform"]),
        new("Salvage Yard", ["Market", "Extraction Platform"]),
        new("Service Depot", ["Market", "Extraction Platform"]),
        new("Extraction Platform", ["Market", "Salvage Yard", "Service Depot"])
    ];

    public RaidSimulation(
        string raidId,
        DateTimeOffset startsAt,
        int seed,
        IRaidNarrator? narrator = null,
        ILootCatalog? catalog = null,
        bool useTableBackedLoot = false,
        bool fastPacing = false,
        bool? riskReward = null,
        string? danger = null,
        int conditionMomentum = 0,
        LifeDecisionOptions? lifeOptions = null)
        : this(raidId, startsAt, seed, narrator, catalog, useTableBackedLoot, fastPacing,
            riskReward, danger, conditionMomentum, BalanceExperimentArm.Arm3Baseline, null,
            lifeOptions: lifeOptions)
    {
    }

    internal RaidSimulation(
        string raidId,
        DateTimeOffset startsAt,
        int seed,
        IRaidNarrator? narrator,
        ILootCatalog? catalog,
        bool useTableBackedLoot,
        bool fastPacing,
        bool? riskReward,
        string? danger,
        int conditionMomentum,
        BalanceExperimentArm balanceExperimentArm,
        DiaryAsideSelector? diaryAsideSelector = null,
        int maxRaiders = MaxRaiders,
        LifeDecisionOptions? lifeOptions = null,
        Action<LifeDecisionTickDiagnostic>? lifeDecisionObserver = null)
    {
        if (maxRaiders < 1)
            throw new ArgumentOutOfRangeException(nameof(maxRaiders));
        var enabledLifeOptions =
            lifeOptions ?? LifeDecisionOptions.Default;
        if (enabledLifeOptions.Enabled &&
            !(riskReward ?? !fastPacing))
            throw new ArgumentException(
                "LIFE-1A requires risk/reward raid processing.",
                nameof(lifeOptions));
        this.maxRaiders = maxRaiders;
        RaidId = raidId;
        StartsAt = startsAt;
        this.seed = seed;
        this.balanceExperimentArm = balanceExperimentArm;
        this.lifeOptions = enabledLifeOptions;
        this.lifeDecisionObserver = lifeDecisionObserver;
        lifeDecisionContent = this.lifeOptions.Enabled
            ? LifeDecisionContent.Default
            : null;
        this.narrator = narrator ?? new TemplateRaidNarrator();
        this.diaryAsideSelector = diaryAsideSelector ?? new DiaryAsideSelector(false);
        this.catalog = catalog ?? LootCatalog.Default;
        this.useTableBackedLoot = useTableBackedLoot;
        this.fastPacing = fastPacing;
        this.riskReward = riskReward ?? !fastPacing;
        Condition = danger is not null
            ? RaidConditions.Conditions.Single(c => c.Danger == danger)
            : RaidConditions.Conditions[(int)(RaidConditions.Roll(seed, "condition") *
                (conditionMomentum >= 30 ? 3 : 2))];
        var selectedZone =
            RaidConditions.Zones[(int)(RaidConditions.Roll(seed, "zone") * RaidConditions.Zones.Count)];
        ZoneId = selectedZone.Id;
        Zone = selectedZone.Name;
        dangerProfile = RaidConditions.Profile(Condition.Danger);
        if (this.riskReward && fastPacing)
        {
            // Preserve the pre-BAL-2 profile for fast-pacing fixtures; BAL-2 profiles apply to normal worlds.
            dangerProfile = dangerProfile with
            {
                RobotHealth = Condition.Danger switch
                {
                    "Low" => 12,
                    "Medium" => 19,
                    "High" => 25,
                    _ => throw new ArgumentException("Unknown danger profile.", nameof(danger))
                },
                RobotDamage = Condition.Danger switch
                {
                    "Low" => 8,
                    "Medium" or "High" => 10,
                    _ => throw new ArgumentException("Unknown danger profile.", nameof(danger))
                },
                RobotRounds = RobotRoundLimit
            };
        }
        nextDecisionAt = startsAt.AddSeconds(DecisionIntervalSeconds);
        nextForecastAt = startsAt.AddSeconds(50);
        if (this.riskReward)
        {
            robot.Id = dangerProfile.RobotId;
            robot.Name = dangerProfile.RobotName;
            robot.Flavor = dangerProfile.RobotFlavor;
            robot.Health = robot.MaxHealth = dangerProfile.RobotHealth;
            if (!fastPacing)
            {
                var attackProfile =
                    RobotAttackCatalog.Default.GetProfile(robot.Id);
                robot.AttackCatalogVersion =
                    RobotAttackCatalog.Default.ContentVersion;
                robot.AttackProfile.AddRange(attackProfile.Attacks);
            }
        }
        var worldOpportunities = this.riskReward && !fastPacing
            ? this.catalog.SelectWorldOpportunities(seed)
            : this.catalog.Opportunities
                .GroupBy(opportunity => opportunity.Location, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToArray();
        opportunities = worldOpportunities.Select(opportunity => new Opportunity(opportunity)).ToArray();
        var opportunityIds = worldOpportunities.Select(opportunity => opportunity.Id).ToHashSet(StringComparer.Ordinal);
        var hasVariantOpportunity = worldOpportunities.Any(opportunity => opportunity.FixedItemIds.Count == 0);
        // Risk/reward rows reserve finite slots only; search close replaces unowned rows with the one final weighted set.
        var worldInstances = useTableBackedLoot || hasVariantOpportunity
            ? this.catalog.CreateTableBackedWorldItems(raidId, seed, worldOpportunities.Select(opportunity => opportunity.Id).ToArray())
            : this.catalog.CreateFixedWorldItems(raidId);
        items = worldInstances
            .Where(worldItem => opportunityIds.Contains(worldItem.OpportunityId))
            .Select(worldItem => new WorldItem(worldItem.OpportunityId, worldItem.Item))
            .ToList();
    }

    object ITransactionalAggregate.SnapshotState() => new RaidSimulationSnapshot(
        nextDecisionAt,
        nextForecastAt,
        nextHazardAt,
        deadlineResolved,
        RobotDefeatAwardedJackpot,
        Revision,
        hazardWarnings.ToArray(),
        queuedNarration.ToArray(),
        raiders.Select(SimRaiderSnapshot.Capture).ToArray(),
        events.ToArray(),
        items.Select(item => new WorldItemSnapshot(
            item.Opportunity,
            item.Item,
            item.OwnerId,
            item.Lost)).ToArray(),
        encounters.ToArray(),
        RobotStateSnapshot.Capture(robot),
        robotEncounter,
        sharedExtraction is null ? null : SharedExtractionSnapshot.Capture(sharedExtraction),
        departed,
        opportunities.ToDictionary(
            opportunity => opportunity.Id,
            OpportunitySnapshot.Capture,
            StringComparer.Ordinal),
        pendingHandlerActions.ToArray(),
        lifeOptions.Enabled,
        lifeOptions.Below10Retreat);

    void ITransactionalAggregate.RestoreState(object snapshot)
    {
        var state = (RaidSimulationSnapshot)snapshot;
        if (state.Items is null || state.Items.Count == 0
            || state.Opportunities is null || state.Opportunities.Count != opportunities.Length
            || state.Raiders is null || state.HazardWarnings is null || state.QueuedNarration is null
            || state.Events is null || state.Encounters is null || state.PendingHandlerActions is null)
            throw new InvalidOperationException($"Raid '{RaidId}' checkpoint has an invalid collection shape.");
        var opportunityIds = opportunities.Select(opportunity => opportunity.Id)
            .ToHashSet(StringComparer.Ordinal);
        var itemIds = state.Items.Select(item => item.Item.InstanceId).ToHashSet(StringComparer.Ordinal);
        if (itemIds.Count != state.Items.Count
            || state.Items.Any(item => !opportunityIds.Contains(item.OpportunityId)))
            throw new InvalidOperationException($"Raid '{RaidId}' checkpoint has invalid world items.");
        nextDecisionAt = state.NextDecisionAt;
        nextForecastAt = state.NextForecastAt;
        nextHazardAt = state.NextHazardAt;
        deadlineResolved = state.DeadlineResolved;
        RobotDefeatAwardedJackpot = state.RobotDefeatAwardedJackpot;
        Revision = state.Revision;
        hazardWarnings.Clear();
        hazardWarnings.AddRange(state.HazardWarnings);
        queuedNarration.Clear();
        foreach (var sequence in state.QueuedNarration) queuedNarration.Add(sequence);
        raiders.Clear();
        foreach (var raider in state.Raiders) raiders.Add(raider.Restore());
        events.Clear();
        events.AddRange(state.Events);
        items.Clear();
        foreach (var item in state.Items)
        {
            items.Add(new WorldItem(item.OpportunityId, item.Item)
            {
                OwnerId = item.OwnerId,
                Lost = item.Lost
            });
        }
        encounters.Clear();
        encounters.AddRange(state.Encounters);
        state.Robot.RestoreInto(robot, fastPacing);
        robotEncounter = state.RobotEncounter;
        sharedExtraction = state.SharedExtraction?.Restore();
        departed = state.Departed;
        foreach (var opportunity in opportunities)
        {
            if (!state.Opportunities.TryGetValue(opportunity.Id, out var opportunityState))
                throw new InvalidOperationException(
                    $"Raid '{RaidId}' checkpoint is missing opportunity '{opportunity.Id}'.");
            opportunityState.RestoreInto(opportunity);
        }
        pendingHandlerActions.Clear();
        pendingHandlerActions.AddRange(state.PendingHandlerActions);
        lifeOptions = new LifeDecisionOptions(
            state.LifeEnabled,
            state.Below10Retreat);
        lifeDecisionContent = lifeOptions.Enabled
            ? LifeDecisionContent.Default
            : null;
    }

    public ILootCatalog Catalog => catalog;

    public string RaidId { get; }
    internal int DurableSeed => seed;
    internal bool DurableUseTableBackedLoot => useTableBackedLoot;
    internal bool DurableFastPacing => fastPacing;
    internal bool DurableRiskReward => riskReward;
    internal BalanceExperimentArm DurableBalanceExperimentArm => balanceExperimentArm;
    internal bool DurableLifeEnabled => lifeOptions.Enabled;
    internal bool DurableBelow10RetreatEnabled => lifeOptions.Below10Retreat;
    internal string EffectiveRulesVersion => lifeOptions.Enabled
        ? LifeRulesVersion
        : BalanceExperimentRules.RulesVersion(balanceExperimentArm);
    internal static string RulesVersionFor(
        BalanceExperimentArm arm,
        LifeDecisionOptions options) =>
        options.Enabled
            ? arm == BalanceExperimentArm.Arm3Baseline
                ? LifeRulesVersion
                : throw new ArgumentException(
                    "LIFE-1A is not defined for measurement-only balance arms.",
                    nameof(arm))
            : BalanceExperimentRules.RulesVersion(arm);
    internal bool RobotDefeatAwardedJackpot { get; private set; }
    public DateTimeOffset StartsAt { get; }
    public ZoneConditionView Condition { get; }
    public string ZoneId { get; }
    public string Zone { get; }
    public DateTimeOffset DeadlineAt => StartsAt.AddSeconds(RaidConditions.DeadlineSeconds);
    public bool CanAdmit(DateTimeOffset at) => !riskReward || at <= StartsAt.AddSeconds(RaidConditions.LastAdmissionSeconds);
    public RaiderPersonality Personality(string playerId)
    {
        var raider = raiders.Single(r => r.PlayerId == playerId);
        return new(raider.Greed, raider.Mood);
    }

    internal string CaptureDurableState() =>
        JsonSerializer.Serialize((RaidSimulationSnapshot)((ITransactionalAggregate)this).SnapshotState());

    internal void RestoreDurableState(string json)
    {
        var snapshot = JsonSerializer.Deserialize<RaidSimulationSnapshot>(json)
            ?? throw new JsonException($"Raid '{RaidId}' has an empty simulation checkpoint.");
        try
        {
            ((ITransactionalAggregate)this).RestoreState(snapshot);
        }
        catch (RobotAttackCatalogValidationException exception)
        {
            throw new JsonException(
                $"Raid '{RaidId}' has an invalid robot attack checkpoint.",
                exception);
        }
    }

    internal IReadOnlyList<DurableItemCustody> CaptureDurableItemCustody()
    {
        var result = new List<DurableItemCustody>();
        foreach (var item in items)
        {
            var owner = item.OwnerId;
            var inBackpack = raiders.FirstOrDefault(raider =>
                raider.Backpack.Any(candidate => candidate.InstanceId == item.Item.InstanceId));
            var extracted = raiders.FirstOrDefault(raider =>
                raider.Extracted.Any(candidate => candidate.InstanceId == item.Item.InstanceId));
            var location = item.Lost
                ? "lost"
                : owner is not null
                    && raiders.Any(raider => raider.PlayerId == owner
                        && raider.Activity == "KnockedOut")
                    && extracted is null
                    && inBackpack is null
                    ? "lost"
                : extracted is not null
                    ? "extracted"
                    : inBackpack is not null
                        ? "backpack"
                        : "world";
            owner ??= extracted?.PlayerId ?? inBackpack?.PlayerId;
            result.Add(new DurableItemCustody(
                RaidId,
                owner,
                item.Item.InstanceId,
                location,
                EffectiveRulesVersion));
        }
        return result;
    }
    internal RaiderVoiceState VoiceState(string playerId)
    {
        var raider = raiders.Single(r => r.PlayerId == playerId);
        return raider.NarrationMemory.Snapshot() with
        {
            LifeLineUses = raider.LifeLineUses.Count == 0
                ? null
                : new Dictionary<string, DateTimeOffset>(
                    raider.LifeLineUses,
                    StringComparer.Ordinal)
        };
    }
    /// <summary>The Raider's equipped shield with its current (worn) durability.</summary>
    internal ShieldLoadout ShieldState(string playerId)
    {
        var raider = raiders.Single(r => r.PlayerId == playerId);
        return new(raider.ShieldTier, raider.ShieldDurabilityCenti);
    }
    internal void RestoreVoiceState(string playerId, RaiderVoiceState? state)
    {
        if (state is null) return;
        var raider = raiders.Single(r => r.PlayerId == playerId);
        raider.NarrationMemory.Restore(state);
        raider.LifeLineUses.Clear();
        if (state.LifeLineUses is not null)
            foreach (var (lineId, usedAt) in state.LifeLineUses)
                raider.LifeLineUses.Add(lineId, usedAt);
    }
    public int ParticipantCount => raiders.Count;
    public string RobotName => robot.Name;
    // Prompt context only: counts other active Raiders sharing a location; never projected with identities.
    internal int OtherActiveRaidersAt(
        string location,
        string playerId,
        DateTimeOffset? at = null)
    {
        if (location == "Extraction Platform" && at is { } projectedAt)
        {
            var participants = ProjectActiveExtractionParticipants(projectedAt);
            return participants.Contains(playerId, StringComparer.Ordinal)
                ? Math.Max(0, participants.Length - 1)
                : 0;
        }

        var owner = raiders.Single(raider => raider.PlayerId == playerId);
        if (owner.Location != location ||
            PlayerPresentation.IsTransitActivity(owner.Activity) ||
            owner.Activity is "Extracted" or "KnockedOut")
            return 0;
        return raiders.Count(candidate =>
            candidate.PlayerId != playerId &&
            candidate.Location == location &&
            !PlayerPresentation.IsTransitActivity(candidate.Activity) &&
            candidate.Activity is not ("Extracted" or "KnockedOut"));
    }
    internal bool HasRaider(string playerId) => raiders.Any(r => r.PlayerId == playerId);
    public int Revision { get; private set; } = 1;
    public bool Completed => departed && raiders.Count > 0 && raiders.All(raider => raider.Activity is "Extracted" or "KnockedOut");
    public DateTimeOffset? NextActivityAt
    {
        get
        {
            if (Completed) return null;
            if (!departed) return StartsAt + AdmissionWindow;
            var deadlines = raiders.SelectMany(r => new[] { r.ActivityEndsAt, r.NextDiaryAt }).ToList();
            deadlines.Add(robot.NextRoundAt);
            if (riskReward)
            {
                deadlines.Add(nextDecisionAt);
                deadlines.Add(nextForecastAt);
                deadlines.Add(nextHazardAt);
                if (!deadlineResolved) deadlines.Add(DeadlineAt);
            }
            if (sharedExtraction is { Status: "Calling" } calling)
                deadlines.Add(calling.ArrivalAt);
            if (sharedExtraction is { Status: "Boarding", BoardingClosesAt: { } boardingClosesAt })
                deadlines.Add(boardingClosesAt);
            deadlines.AddRange(opportunities
                .Where(opportunity => !opportunity.Resolved)
                .Select(opportunity => opportunity.ClosesAt));
            deadlines.AddRange(pendingHandlerActions.Select(action => (DateTimeOffset?)action.QueuedAt));
            return deadlines.Where(d => d.HasValue).Min();
        }
    }
    public string Status => Completed ? "Completed" : !departed ? "Preparing" : "Raiding";

    public void AddRaider(string playerId, string slot, DateTimeOffset now, IEnumerable<StagedSupplyItem>? stagedSupplies = null,
        WeaponDefinition? equippedWeapon = null, ShieldLoadout? shield = null)
    {
        if (!RaidIdentity.IsValidSlot(slot))
        {
            throw new RaidCommandException("InvalidDevelopmentIdentity");
        }
        if (departed || now >= StartsAt + AdmissionWindow)
        {
            throw new RaidAccessException("RaidAlreadyDeparted");
        }

        if (raiders.Any(raider => raider.Slot == slot))
        {
            throw new RaidAccessException("SlotUnavailable");
        }
        if (raiders.Any(raider => raider.PlayerId == playerId))
        {
            throw new RaidAccessException("PlayerAlreadyJoined");
        }
        if (raiders.Count >= maxRaiders)
        {
            throw new RaidAccessException("RaidFull");
        }

        raiders.Add(CreateRaider(playerId, slot, StartsAt + AdmissionWindow, stagedSupplies, equippedWeapon: equippedWeapon, shield: shield));
        Revision++;
        var added = raiders.Single(raider => raider.PlayerId == playerId);
        Emit(now, "Deployment", [playerId], NarrationContent.Default.Format("narrator.checks-in-the-handler-is", added.Name));
    }

    public void AddAutonomousRaider(string playerId, string slot, DateTimeOffset at, IEnumerable<StagedSupplyItem>? stagedSupplies = null,
        RaiderPersonality? personality = null, RaiderVoiceState? voiceState = null,
        RaiderPrimaryTrait? primaryTrait = null, WeaponDefinition? equippedWeapon = null, ShieldLoadout? shield = null)
    {
        if (!RaidIdentity.IsValidSlot(slot))
        {
            throw new RaidCommandException("InvalidDevelopmentIdentity");
        }
        if (Completed)
        {
            throw new RaidAccessException("RaidCompleted");
        }
        if (!CanAdmit(at)) throw new RaidAccessException("WorldAdmissionClosed");
        if (raiders.Count >= maxRaiders)
        {
            throw new RaidAccessException("RaidFull");
        }
        if (raiders.Any(raider => raider.Slot == slot))
        {
            throw new RaidAccessException("RaiderAlreadyAdmitted");
        }
        if (raiders.Any(raider => raider.PlayerId == playerId))
        {
            throw new RaidAccessException("PlayerAlreadyJoined");
        }

        departed = true;
        raiders.Add(CreateRaider(playerId, slot, at, stagedSupplies, personality, primaryTrait, equippedWeapon, shield));
        RestoreVoiceState(playerId, voiceState);
        Revision++;
        var added = raiders.Single(raider => raider.PlayerId == playerId);
        Emit(at, "DutyAdmission", [playerId], NarrationContent.Default.Format("simulation.enters-the-ongoing-raid-from", added.Name));
        if (riskReward)
            Emit(at, "WorldCondition", [playerId],
                NarrationContent.Default.Format("simulation.shared-zone-danger-world-closes", Zone, Condition.Name, Condition.Danger, Condition.Description, DeadlineAt),
                location: added.Location, reason: Condition.Id);
    }

    public bool QueueHandlerAction(string actionId, string actionType, string playerId, DateTimeOffset now)
    {
        var raider = raiders.FirstOrDefault(r => r.PlayerId == playerId);
        if (raider is null || raider.Activity is "Extracted" or "KnockedOut") return false;
        if (actionType == "DepartExtraction" && raider.Activity != "WaitingToDepart") return false;
        if (actionType == "CallExtract" && !CanCallExtract(playerId)) return false;

        if (pendingHandlerActions.Any(a => a.ActionId == actionId && a.PlayerId == playerId)) return true;
        if (pendingHandlerActions.Any(a => a.PlayerId == playerId)) return false;

        pendingHandlerActions.Add(new PendingHandlerAction(actionId, actionType, playerId, now));
        return true;
    }

    internal bool CanDepartExtraction(string playerId) =>
        raiders.FirstOrDefault(raider => raider.PlayerId == playerId)?.Activity == "WaitingToDepart";

    internal bool HasPendingHandlerAction(string playerId) =>
        pendingHandlerActions.Any(action => action.PlayerId == playerId);

    internal bool CanCallExtract(string playerId) =>
        raiders.FirstOrDefault(raider => raider.PlayerId == playerId) is
            { EmergencyExtract: false, Activity: not ("Extracted" or "KnockedOut" or "Downed" or "CallingExtraction" or "WaitingToDepart" or "Extracting") };

    public bool DesignateHiddenPocket(string playerId, string? itemInstanceId)
    {
        var raider = raiders.FirstOrDefault(r => r.PlayerId == playerId);
        if (raider is null || raider.Activity is "Extracted" or "KnockedOut") return false;

        if (string.IsNullOrEmpty(itemInstanceId))
        {
            raider.HiddenPocketInstanceId = null;
            return true;
        }

        var item = raider.Backpack.FirstOrDefault(i => i.InstanceId == itemInstanceId);
        if (item is null) return false;

        raider.HiddenPocketInstanceId = itemInstanceId;
        return true;
    }

    private SimRaider CreateRaider(string playerId, string slot, DateTimeOffset readyAt, IEnumerable<StagedSupplyItem>? stagedSupplies = null,
        RaiderPersonality? personality = null, RaiderPrimaryTrait? primaryTrait = null, WeaponDefinition? equippedWeapon = null,
        ShieldLoadout? shield = null)
    {
        var trait = primaryTrait ?? RaiderEconomyPolicy.TraitFromSeed(Factor(slot, "primary-trait"));
        var hoarder = trait == RaiderPrimaryTrait.Hoarder;
        var name = RaidIdentity.DisplayName(slot);
        var firstBranch = Factor(slot, "first-branch") % 2 == 0 ? "Salvage Yard" : "Service Depot";
        var secondBranch = firstBranch == "Salvage Yard" ? "Service Depot" : "Salvage Yard";
        var raider = new SimRaider(playerId, slot, name, trait.ToString(),
            hoarder ? 35 : 15, 4 + Factor(slot, "aptitude") % 5, Factor(slot, "initiative") % 6,
            new Queue<string>(["Market", firstBranch, "Market", secondBranch, "Extraction Platform"]))
        {
            ExitVehicle = Factor(slot, "exit-vehicle") % 2 == 0 ? "train" : "service elevator",
            ActivityStartedAt = readyAt,
            Greed = personality?.Greed ?? (hoarder ? 35 : 15),
            Mood = personality?.Mood ?? 2,
            AdmittedAt = readyAt,
            Weapon = equippedWeapon ?? ShopCatalog.GetStarterWeapon()
        };
        raider.EquipShield(shield ?? ShieldRules.InitialLoadout);

        if (stagedSupplies is not null)
        {
            foreach (var staged in stagedSupplies)
            {
                if (staged.Quantity <= 0) continue;
                if (ShopCatalog.TryGetSupply(staged.CatalogId, out var def) && def is not null)
                {
                    raider.FieldSupplies.Add(new FieldSupplyItem(
                        def.Id,
                        def.Name,
                        def.Category,
                        staged.Quantity,
                        def.HealAmount,
                        def.ReviveAmount,
                        def.ChargeAmount
                    ));
                }
            }
        }

        if (departed)
        {
            raider.Activity = "Ready";
            raider.ActivityEndsAt = readyAt;
        }
        else
        {
            raider.ActivityEndsAt = readyAt;
        }
        if (lifeOptions.Enabled)
            raider.Route.Clear();
        return raider;
    }

    public bool Advance(DateTimeOffset now)
    {
        var previousRevision = Revision;
        while (NextActivityAt is { } at && at <= now)
        {
            ProcessPendingHandlerActions(at);

            if (!departed)
            {
                if (raiders.Count == 0) throw new InvalidOperationException("A raid cannot depart without a Raider.");
                departed = true;
                foreach (var raider in OrderedRaiders())
                {
                    SetActivity(raider, "Ready", null, at, at);
                    Emit(at, "Departure", [raider.PlayerId],
                        NarrationContent.Default.Format("simulation.departs-from-entry-tunnel-into", raider.Name),
                        location: "Entry Tunnel",
                        activity: "Ready");
                }
            }

            // Admit every same-time arrival before closing any shared search.
            foreach (var raider in OrderedRaiders().Where(raider => raider.Activity == "Traveling" && raider.ActivityEndsAt == at))
            {
                var origin = raider.Location;
                raider.Location = raider.Destination ?? throw new InvalidOperationException("Travel requires a destination.");
                raider.AreaBeat = 0;
                raider.AreaVisit++;
                SetActivity(raider, "Ready", null, at, at);
                CompleteThread(raider, $"travel:{origin}->{raider.Location}", $"Arrived at {raider.Location}.");
                Emit(at, "Arrived", [raider.PlayerId], NarrationContent.Default.Format("simulation.arrives-at", raider.Name, raider.Location),
                    location: raider.Location);
                if (!lifeOptions.Enabled)
                    BeginSearch(raider, at);
            }

            ProcessSharedExtraction(at);

            ResolveRobotRound(at);

            foreach (var opportunity in opportunities.OrderBy(opportunity => opportunity.Id, StringComparer.Ordinal)
                .Where(opportunity => !opportunity.Resolved && opportunity.ClosesAt == at))
            {
                ResolveSearch(opportunity, at);
            }

            foreach (var raider in OrderedRaiders().Where(raider => raider.ActivityEndsAt == at))
            {
                if (raider.Activity is "Surveying" or "Checking" or "Rummaging")
                {
                    if (lifeOptions.Enabled &&
                        ActiveLifeSearch(raider) is { } activeSearch)
                    {
                        StartLifeSearchBeat(
                            raider,
                            activeSearch,
                            at,
                            raider.ActiveLifeSearchReasons);
                        continue;
                    }
                    Emit(at, "AreaActivityCompleted", [raider.PlayerId],
                        NarrationContent.Default.Format("simulation.completed-at-no-loot-or", raider.Name, raider.Activity.ToLowerInvariant(), raider.Location),
                        location: raider.Location, activity: raider.Activity,
                        threadId: $"area:{raider.PlayerId}:{raider.AreaVisit}:{raider.AreaBeat}");
                    CompleteThread(raider, $"area:{raider.PlayerId}:{raider.AreaVisit}:{raider.AreaBeat}", NarrationContent.Default.Format("simulation.area-check-complete-no-rewards"));
                    SetActivity(raider, "Ready", null, at, at);
                }
                else if (raider.Activity == "Extracting")
                {
                    CompleteExtraction(raider, at);
                }
                else if (raider.Activity == "WaitingToDepart")
                {
                    CompleteExtraction(raider, at);
                }
                else if (raider.Activity is "Downed")
                {
                    SetActivity(raider, "KnockedOut", null, null, at);
                    CompleteThread(raider, $"downed:{raider.PlayerId}", NarrationContent.Default.Format("simulation.succumbed-to-trauma-and-was", raider.Name));
                    var koLine = SurvivalCanonContent.GetRandomKnockedOutLine(at.ToUnixTimeMilliseconds());

                    ItemView? pocketItem = null;
                    if (!string.IsNullOrEmpty(raider.HiddenPocketInstanceId))
                    {
                        pocketItem = raider.Backpack.FirstOrDefault(i => i.InstanceId == raider.HiddenPocketInstanceId);
                    }

                    var lostCount = 0;
                    var lostValue = 0;

                    foreach (var item in raider.Backpack.ToArray())
                    {
                        if (pocketItem is not null && item.InstanceId == pocketItem.InstanceId)
                        {
                            raider.Extracted.Add(item);
                        }
                        else
                        {
                            var worldItem = items.SingleOrDefault(candidate =>
                                candidate.Item.InstanceId == item.InstanceId);
                            if (worldItem is not null)
                            {
                                worldItem.OwnerId = raider.PlayerId;
                                worldItem.Lost = true;
                            }
                            lostCount++;
                            lostValue += item.Value;
                        }
                    }
                    raider.Backpack.Clear();
                    raider.FieldSupplies.Clear();
                    raider.LostHaulValue = lostValue;
                    raider.LostHaulCount = lostCount;

                    Emit(at, "KnockedOut", [raider.PlayerId],
                        NarrationContent.Default.Format("simulation.was-knocked-out-cause", raider.Name, koLine, raider.CauseOfDefeat ?? "Chassis failure"),
                        location: raider.Location,
                        reason: raider.CauseOfDefeat,
                        threadId: $"knockedout:{raider.PlayerId}");

                    if (pocketItem is not null)
                    {
                        Emit(at, "HiddenPocketSalvaged", [raider.PlayerId],
                            NarrationContent.Default.Format("simulation.secret-hidden-pocket-preserved-value", pocketItem.Name, pocketItem.Value),
                            location: raider.Location,
                            itemName: pocketItem.Name,
                            itemValue: pocketItem.Value,
                            itemInstanceId: pocketItem.InstanceId,
                            threadId: $"knockedout:{raider.PlayerId}");
                    }
                    else
                    {
                        Emit(at, "HiddenPocketEmpty", [raider.PlayerId],
                            NarrationContent.Default.Format("simulation.secret-hidden-pocket-was-empty", lostCount, lostValue),
                            location: raider.Location,
                            threadId: $"knockedout:{raider.PlayerId}");
                    }
                }
                else if (raider.Activity is "Packing")
                {
                    CompleteThread(raider, $"packing:{raider.Location}", $"{raider.Name} finished packing.");
                    Emit(at, "PackingCompleted", [raider.PlayerId],
                        NarrationContent.Default.Format("simulation.finished-packing-salvage", raider.Name),
                        location: raider.Location,
                        threadId: $"packing:{raider.Location}");
                    SetActivity(raider, "Ready", null, at, at);
                    TryAutonomousConsumableUse(raider, at);
                }
                else if (raider.Activity is "Recovering")
                {
                    CompleteThread(raider, $"recovery:{raider.Location}", NarrationContent.Default.Format("simulation.caught-their-breath", raider.Name));
                    Emit(at, "RecoveryCompleted", [raider.PlayerId],
                        NarrationContent.Default.Format("simulation.has-recovered-and-is-ready", raider.Name),
                        location: raider.Location,
                        threadId: $"recovery:{raider.Location}");
                    SetActivity(raider, "Ready", null, at, at);
                    TryAutonomousConsumableUse(raider, at);
                }
            }

            if (sharedExtraction is { Status: "Boarding", BoardingClosesAt: { } closesAt } && closesAt == at)
                sharedExtraction.Status = "Departed";

            if (lifeOptions.Enabled)
            {
                foreach (var ready in OrderedRaiders().Where(raider =>
                    raider.Activity == "Ready" && raider.ActivityEndsAt == at))
                    ready.ActivityEndsAt = nextDecisionAt;
            }

            if (riskReward) ProcessWorldTime(at);
            foreach (var raider in OrderedRaiders().Where(r => r.NextDiaryAt == at))
            {
                Emit(at, "AreaDiary", [raider.PlayerId],
                    ResidenceDiary(raider, at), location: raider.Location, activity: raider.Activity,
                    threadId: $"area:{raider.PlayerId}:{raider.AreaVisit}:{raider.AreaBeat}");
                raider.NextDiaryAt = raider.Activity == "WaitingForExitDecision" ||
                    at.AddSeconds(20) < raider.ActivityEndsAt ? at.AddSeconds(20) : null;
            }
            foreach (var raider in OrderedRaiders().Where(raider => raider.Activity == "Ready"))
            {
                TryAutonomousConsumableUse(raider, at);
                if (!lifeOptions.Enabled || raider.EmergencyExtract)
                    ContinueJourney(raider, at);
            }
            Revision++;
        }
        return Revision != previousRevision;
    }

    private int RemainingItemCount(Opportunity opportunity)
    {
        var materialized = items.Where(item =>
            item.Opportunity == opportunity.Id &&
            item.OwnerId is null &&
            !item.Lost).ToArray();
        return !opportunity.Resolved &&
               !items.Any(item => item.Opportunity == opportunity.Id)
            ? opportunity.DrawCount
            : materialized.Length;
    }

    private IReadOnlyList<SharedRecipientView> ProjectSharedRecipients(
        Opportunity opportunity) =>
        items
            .Where(item =>
                item.Opportunity == opportunity.Id &&
                item.OwnerId is not null)
            .GroupBy(item => item.OwnerId!, StringComparer.Ordinal)
            .Select(group => new SharedRecipientView(
                PlayerPresentation.Callsign(
                    raiders.Single(raider => raider.PlayerId == group.Key).Name),
                group.Count()))
            .OrderBy(recipient => recipient.DisplayName, StringComparer.Ordinal)
            .ToArray();

    public RaidProjection Project(string playerId, DateTimeOffset serverTime)
    {
        var me = raiders.Single(raider => raider.PlayerId == playerId);
        var currentThread = BuildActiveThread(me, serverTime);
        var recentThreads = me.CompletedThreads.TakeLast(5).ToArray();
        var salvageOpportunity = opportunities.Single(opportunity => opportunity.Location == "Salvage Yard");
        var player = new PlayerView(
            me.PlayerId,
            me.Name,
            me.PrimaryTrait,
            me.Location,
            me.Activity,
            me.Destination,
            me.ActivityEndsAt);
        var receipt = ProjectCombatReceipt(me);
        var threadSummary = ProjectThreadSummary(me, player, currentThread);
        return new RaidProjection(RaidId, Revision, EffectiveRulesVersion,
            serverTime, Status,
            StartsAt + AdmissionWindow, NextActivityAt, riskReward ? Zone : "Scrapyard",
            OrderedRaiders().Select(raider => new PlayerView(raider.PlayerId, raider.Name, raider.PrimaryTrait,
                raider.Location, raider.Activity, raider.Destination, raider.ActivityEndsAt)).ToArray(),
            locations.Select(location => new LocationView(location.Name, location.Neighbors.ToArray())).ToArray(),
            new CrateView(salvageOpportunity.Id, salvageOpportunity.Location, OpportunityStatus(salvageOpportunity),
                RemainingItemCount(salvageOpportunity)),
            new RobotView(robot.Id, robot.Name, robot.Location, robot.Status, robot.Health, robot.MaxHealth,
                robot.RoundsResolved, robot.NextRoundAt, robot.ParticipantIds.Order(StringComparer.Ordinal).ToArray(),
                CurrentRobotAttackName()),
            me.Health, me.MaxHealth,
            me.Backpack.ToArray(), me.Extracted.ToArray(),
            encounters.Where(encounter => encounter.ParticipantIds.Contains(playerId)).ToArray(),
            robotEncounter is not null && robotEncounter.ParticipantIds.Contains(playerId) ? robotEncounter : null,
            events.Where(raidEvent => raidEvent.ParticipantIds.Contains(playerId)).ToArray(),
            opportunities.Select(opportunity => new OpportunityView(opportunity.Id, opportunity.Location,
                opportunity.Activity, opportunity.Title, OpportunityStatus(opportunity), opportunity.ClosesAt,
                RemainingItemCount(opportunity),
                opportunity.ParticipantIds.Order(StringComparer.Ordinal).ToArray(),
                ProjectSharedRecipients(opportunity))).ToArray(),
            currentThread,
            recentThreads,
            me.ShieldCharge,
            me.ShieldMaxCharge,
            me.ShieldDurabilityCenti / 100.0,
            me.HiddenPocketInstanceId,
            me.FieldSupplies.Where(s => s.Quantity > 0).Select(s => s.ToView()).ToArray(),
            me.CauseOfDefeat,
            me.LostHaulValue,
            me.LostHaulCount,
            riskReward ? Condition : null,
            riskReward ? DeadlineAt : null,
            me.Greed, me.Mood, RaidConditions.Resilience(me.Mood),
            CurrentExtractChance(me, serverTime), RaidConditions.Appetite(me.Greed, me.Mood),
            riskReward ? RaidConditions.Exposure(StartsAt, serverTime) : 0,
            hazardWarnings.ToArray(),
            me.ShieldTier.ToString(),
            me.ShieldMitigationPermille,
            MapId: RaidConditions.CurrentMapId,
            ZoneId: riskReward ? ZoneId : null,
            ZoneName: riskReward ? Zone : null,
            ExactLocation: me.Location,
            DeadlineStage: riskReward ? RaidConditions.DeadlineStage(StartsAt, serverTime) : null,
            CombatReceipt: receipt,
            ThreadSummary: threadSummary,
            LifeEnabled: lifeOptions.Enabled,
            ActiveExtractionParticipantIds:
                ProjectActiveExtractionParticipants(serverTime) is { Length: > 0 } activeExtractionParticipants
                    ? activeExtractionParticipants
                    : null);
    }

    private CombatReceiptView? ProjectCombatReceipt(SimRaider owner)
    {
        if (robotEncounter is null ||
            !robotEncounter.ParticipantIds.Contains(owner.PlayerId) ||
            !robot.DamageByPlayer.TryGetValue(owner.PlayerId, out var ownerDamage) ||
            ownerDamage.ConditionStart is null ||
            ownerDamage.ShieldStart is null)
            return null;

        var attackNames = Enumerable.Range(1, robot.RoundsResolved)
            .Select(round => robot.AttackSelections.TryGetValue(round, out var selection)
                ? selection.Name
                : "Kinetic Swipe")
            .ToArray();
        var participantIds = robotEncounter.ParticipantIds
            .Where(id => id != owner.PlayerId)
            .ToArray();
        var highestHits = robot.DamageByPlayer.Values
            .Select(damage => damage.Taken)
            .DefaultIfEmpty()
            .Max();
        var highestHitCount = robot.DamageByPlayer.Count(
            pair => pair.Value.Taken == highestHits && highestHits > 0);
        var otherParticipants = raiders
            .Where(raider => participantIds.Contains(raider.PlayerId))
            .Select(raider =>
            {
                var damage = robot.DamageByPlayer[raider.PlayerId];
                var contribution = PlayerPresentation.CombatContribution(
                    damage.Dealt,
                    damage.Taken,
                    highestHits,
                    highestHitCount);
                return new CombatReceiptParticipantView(
                    PlayerPresentation.Callsign(raider.Name),
                    contribution);
            })
            .ToArray();
        var droppedItems = items
            .Where(item =>
                item.Opportunity == opportunities.Single(
                    opportunity => opportunity.Location == robot.Location).Id &&
                !item.Lost)
            .ToArray();
        var ownerItems = droppedItems
            .Where(item => item.OwnerId == owner.PlayerId)
            .Select(item => item.Item.Name)
            .ToArray();
        var loot = droppedItems.Length == 0
            ? "No loot dropped."
            : ownerItems.Length > 0
                ? $"{droppedItems.Length} item{(droppedItems.Length == 1 ? "" : "s")} dropped; I secured {string.Join(", ", ownerItems)}."
                : $"{droppedItems.Length} item{(droppedItems.Length == 1 ? "" : "s")} dropped.";

        return new CombatReceiptView(
            robot.Name,
            attackNames,
            robot.RoundsResolved,
            robot.MaxHealth,
            robot.Health,
            ownerDamage.ConditionStart.Value,
            ownerDamage.ConditionEnd ?? owner.Health,
            ownerDamage.ShieldStart.Value,
            ownerDamage.ShieldEnd ?? owner.ShieldCharge,
            robotEncounter.Resolution,
            loot,
            otherParticipants);
    }

    private RaidThreadSummaryView ProjectThreadSummary(
        SimRaider owner,
        PlayerView player,
        ActivityThreadView? currentThread)
    {
        var ownerEvents = events
            .Where(evt => evt.ParticipantIds.Contains(owner.PlayerId))
            .ToArray();
        var zones = ownerEvents
            .Where(evt => evt.Kind == "Arrived" && !string.IsNullOrWhiteSpace(evt.Location))
            .Select(evt => evt.Location!)
            .Prepend("Entry Tunnel")
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var fights = robot.ParticipantIds.Contains(owner.PlayerId) ||
                     robot.DamageByPlayer.ContainsKey(owner.PlayerId)
            ? 1
            : 0;
        var runIns = encounters.Count(encounter =>
            encounter.ParticipantIds.Count > 1 &&
            encounter.ParticipantIds.Contains(owner.PlayerId) &&
            encounter.Resolution is "Contest" or "Cooperation");
        var lootCount = ownerEvents
            .Where(evt => evt.Kind == "ItemAllocated" &&
                !string.IsNullOrWhiteSpace(evt.ItemInstanceId))
            .Select(evt => evt.ItemInstanceId)
            .Distinct(StringComparer.Ordinal)
            .Count();
        return new RaidThreadSummaryView(
            zones,
            fights,
            runIns,
            lootCount,
            PlayerPresentation.RaidPhase(player, currentThread));
    }

    // The attack the active robot used in its latest resolved round; null before the first round or once the fight ends.
    private string? CurrentRobotAttackName() =>
        riskReward && robot.Status == "Active" && robot.RoundsResolved > 0 &&
        robot.AttackSelections.TryGetValue(robot.RoundsResolved, out var selection)
            ? selection.Name
            : null;

    private static string OpportunityStatus(Opportunity opportunity) =>
        opportunity.Resolved ? "Resolved" : opportunity.ClosesAt.HasValue ? "Searching" : "Unsearched";

    private void BeginSearch(
        SimRaider raider,
        DateTimeOffset at,
        IReadOnlyList<string>? lifeReasons = null)
    {
        if (raider.EmergencyExtract)
        {
            ContinueJourney(raider, at);
            return;
        }

        if (raider.Location == robot.Location &&
            robot.Status is "Dormant" or "Active" &&
            !lifeOptions.Enabled)
        {
            EngageRobot(raider, at);
            return;
        }

        var opportunity = opportunities.SingleOrDefault(opportunity => opportunity.Location == raider.Location);
        if (opportunity is null)
            return;
        if (!lifeOptions.Enabled && !raider.Visited.Add(opportunity.Id))
            return;
        if (opportunity.Resolved)
        {
            Emit(at, "OpportunityExhausted", [raider.PlayerId],
                NarrationContent.Default.Format("narrator.finds-already-emptied-no-consolation", raider.Name, opportunity.Id),
                location: raider.Location,
                opportunityId: opportunity.Id);
            return;
        }
        if (lifeOptions.Enabled)
        {
            if (raider.Location == robot.Location &&
                robot.Status is "Dormant" or "Active")
            {
                EmitLifeSearchOutcome(
                    raider,
                    at,
                    "ActivityInterrupted",
                    opportunity,
                    [],
                    $"The search at {opportunity.Location} was interrupted by {robot.Name}.",
                    "search_interrupted_by_robot",
                    $"an interruption by {robot.Name}",
                    lifeReasons);
                EngageRobot(raider, at);
                return;
            }
            var alreadySearching =
                opportunity.ParticipantIds.Contains(raider.PlayerId);
            if (!alreadySearching)
            {
                if (!raider.Visited.Add(opportunity.Id))
                    return;
                var closesAt = at.AddSeconds(LifeSearchTotalSeconds(raider));
                opportunity.Admit(raider.PlayerId, at, closesAt);
                raider.LastSearchedAt[raider.Location] = at;
            }
            raider.ActiveLifeSearchReasons.Clear();
            raider.ActiveLifeSearchReasons.AddRange(
                lifeReasons ?? ["route"]);
            StartLifeSearchBeat(raider, opportunity, at, lifeReasons);
            return;
        }
        opportunity.Admit(raider.PlayerId, at);
        SetActivity(raider, opportunity.Activity, null, opportunity.ClosesAt, at);
        var threadId = $"search:{opportunity.Id}";
        Emit(at, "Search", [raider.PlayerId],
            NarrationContent.Default.Format("simulation.field-activity-started",
                raider.Name, opportunity.Title, raider.Location, opportunity.StartText),
            location: raider.Location,
            opportunityId: opportunity.Id,
            threadId: threadId);
        if (opportunity.ParticipantIds.Count > 1)
        {
            var participants = OrderedRaiders().Where(participant => opportunity.ParticipantIds.Contains(participant.PlayerId)).ToArray();
            Emit(at, "CrossedPaths", participants.Select(participant => participant.PlayerId).ToArray(),
                NarrationContent.Default.Format("simulation.cross-paths-at-the-existing", string.Join(" and ", participants.Select(participant => participant.Name)), opportunity.Location),
                location: opportunity.Location,
                opportunityId: opportunity.Id,
                threadId: threadId);
        }
    }

    private void EngageRobot(SimRaider raider, DateTimeOffset at)
    {
        var threadId = $"robot:{robot.Id}";
        if (robot.Status == "Dormant")
        {
            robot.Status = "Active";
            robot.StartedAt = at;
            robot.NextRoundAt = at + RobotRoundInterval;
            Emit(at, "RobotCombatStarted", [raider.PlayerId],
                NarrationContent.Default.Format("simulation.encounters-at", raider.Name, robot.Name, robot.Location, robot.Flavor),
                location: robot.Location,
                threadId: threadId);
        }

        if (!robot.ParticipantIds.Add(raider.PlayerId))
        {
            throw new InvalidOperationException("A Raider cannot join the same robot encounter twice.");
        }
        robot.DamageByPlayer.Add(
            raider.PlayerId,
            new RobotDamage(at, raider.Health, raider.ShieldCharge));
        SetActivity(raider, "FightingRobot", null, robot.NextRoundAt, at);
        Emit(at, "RobotParticipantJoined", OrderedRobotParticipantIds(),
            NarrationContent.Default.Format("simulation.joins-the-fight-against-the", raider.Name, robot.Name, robot.Health, robot.MaxHealth),
            location: robot.Location,
            threadId: threadId);
    }

    private void ResolveRobotRound(DateTimeOffset at)
    {
        if (robot.Status != "Active" || robot.NextRoundAt != at) return;

        var participants = OrderedRaiders()
            .Where(raider => robot.ParticipantIds.Contains(raider.PlayerId)
                && raider.Activity == "FightingRobot"
                && raider.Location == robot.Location
                && raider.ActivityEndsAt == at)
            .ToArray();
        if (participants.Length == 0)
        {
            FinishRobotEncounter(at, "Escaped", [], NarrationContent.Default.Format("simulation.has-no-remaining-fighters-no", robot.Name));
            var abandoned = opportunities.Single(o => o.Location == "Service Depot");
            abandoned.Resolved = true;
            foreach (var item in items.Where(i => i.Opportunity == abandoned.Id && i.OwnerId is null)) item.Lost = true;
            return;
        }

        robot.RoundsResolved++;
        var selectedAttack = SelectRobotAttack();
        var remainingHealth = robot.Health;
        var roundContributions = new List<RobotRoundContributionView>();
        foreach (var participant in participants)
        {
            var weapon = participant.Weapon;
            var key = FormattableString.Invariant(
                $"bal-1:{RaidId.Length}:{RaidId}:{robot.Id.Length}:{robot.Id}:{robot.RoundsResolved}:{participant.PlayerId.Length}:{participant.PlayerId}");
            var roll = weapon.DamageMin + (int)(RaidConditions.Roll(seed, key) * (weapon.DamageMax - weapon.DamageMin + 1));
            var damage = Math.Min((int)Math.Round(roll * weapon.DamageMultiplier, MidpointRounding.AwayFromZero), remainingHealth);
            robot.DamageByPlayer[participant.PlayerId].Dealt += damage;
            roundContributions.Add(new(
                PlayerPresentation.Callsign(participant.Name),
                damage));
            remainingHealth -= damage;
        }
        robot.Health = remainingHealth;

        if (robot.Health == 0)
        {
            var finalRound = new RobotRoundReceiptView(
                robot.RoundsResolved,
                roundContributions.Sum(contribution => contribution.DamageDealt),
                0,
                0,
                roundContributions,
                selectedAttack?.Name,
                selectedAttack?.RawDamage);
            if (riskReward)
            {
                // BAL-2: eligibility snapshot at committed defeat, before fighters reset to Ready.
                // Participants here are still FightingRobot at the robot location at this deadline.
                var eligible = participants.Where(participant => !participant.EmergencyExtract
                    && robot.DamageByPlayer[participant.PlayerId].Dealt > 0).ToArray();
                var ranked = RobotDefeatRewards.RankContributors(
                    eligible.Select(participant => (participant,
                        robot.DamageByPlayer[participant.PlayerId].Dealt,
                        robot.DamageByPlayer[participant.PlayerId].JoinedAt,
                        participant.Slot,
                        participant.PlayerId)));
                FinishRobotEncounter(at, "Defeated", participants, ranked.Length > 0
                    ? NarrationContent.Default.Format("simulation.is-disabled-defeat-cargo-claimed", robot.Name)
                    : NarrationContent.Default.Format("simulation.is-disabled-no-eligible-claimant", robot.Name),
                    finalRound);
                ResolveRobotDefeatRewards(ranked, at);
            }
            else
            {
                FinishRobotEncounter(at, "Defeated", participants,
                    NarrationContent.Default.Format("simulation.is-disabled-the-service-depot", robot.Name),
                    finalRound);
                foreach (var participant in participants) BeginSearch(participant, at);
            }
            return;
        }

        foreach (var participant in participants)
        {
            var rawDamage = selectedAttack?.RawDamage ??
                (riskReward ? dangerProfile.RobotDamage : RobotDamageToRaider);
            ApplyDamageToRaider(
                participant,
                rawDamage,
                selectedAttack is null
                    ? $"{robot.Name} kinetic swipe"
                    : $"{robot.Name} {selectedAttack.Name}",
                at,
                threadId: $"robot:{robot.Id}");
            robot.DamageByPlayer[participant.PlayerId].Taken += rawDamage;
            if (participant.Activity == "Downed")
            {
                robot.ParticipantIds.Remove(participant.PlayerId);
            }
            else
            {
                TryAutonomousConsumableUse(participant, at, threadId: $"robot:{robot.Id}");
            }
        }

        var activeFighters = participants.Where(p => p.Activity == "FightingRobot").ToArray();
        var retaliationRawDamage = selectedAttack?.RawDamage ??
            (riskReward ? dangerProfile.RobotDamage : RobotDamageToRaider);
        var finalRoundWithRetaliation = new RobotRoundReceiptView(
            robot.RoundsResolved,
            roundContributions.Sum(contribution => contribution.DamageDealt),
            robot.Health,
            retaliationRawDamage,
            roundContributions,
            selectedAttack?.Name,
            selectedAttack?.RawDamage);

        Emit(at, "RobotRound", participants.Select(p => p.PlayerId).ToArray(),
            NarrationContent.Default.Format(
                "simulation.has-health-it-deals-raw",
                robot.Name,
                robot.Health,
                robot.MaxHealth,
                selectedAttack?.Name ?? "Kinetic Swipe",
                retaliationRawDamage),
            location: robot.Location,
            robotDamageTaken: retaliationRawDamage,
            robotRemainingHealth: robot.Health,
            robotAttackName: selectedAttack?.Name,
            robotAttackRawDamage: selectedAttack?.RawDamage,
            threadId: $"robot:{robot.Id}");

        if (activeFighters.Length == 0)
        {
            robot.Status = "Escaped";
            robot.NextRoundAt = null;
            var depot = opportunities.Single(opportunity => opportunity.Location == "Service Depot");
            depot.Resolved = true;
            foreach (var item in items.Where(item => item.Opportunity == depot.Id && item.OwnerId is null))
                item.Lost = true;
            FinishRobotEncounter(at, "Escaped", participants,
                NarrationContent.Default.Format("simulation.overran-all-fighters-the-service", robot.Name),
                finalRoundWithRetaliation);
            return;
        }

        if (robot.RoundsResolved >= EffectiveRobotRoundLimit)
        {
            robot.Status = "Escaped";
            robot.NextRoundAt = null;
            var depot = opportunities.Single(opportunity => opportunity.Location == "Service Depot");
            depot.Resolved = true;
            foreach (var item in items.Where(item => item.Opportunity == depot.Id && item.OwnerId is null))
                item.Lost = true;
            foreach (var participant in activeFighters) SetActivity(participant, "Ready", null, at, at);
            FinishRobotEncounter(at, "Escaped", participants,
                NarrationContent.Default.Format("simulation.escapes-after-rounds-the-service", robot.Name, robot.RoundsResolved),
                finalRoundWithRetaliation);
            return;
        }

        robot.NextRoundAt = at + RobotRoundInterval;
        foreach (var participant in activeFighters)
            SetActivity(participant, "FightingRobot", null, robot.NextRoundAt, at);
    }

    private RobotAttackSelection? SelectRobotAttack()
    {
        if (!riskReward || robot.AttackProfile.Count == 0)
            return null;
        if (robot.AttackSelections.TryGetValue(
                robot.RoundsResolved,
                out var existing))
            return existing;
        var profile = new RobotAttackProfileDefinition(
            robot.Id,
            robot.AttackProfile.ToArray());
        var selected = RobotAttackCatalog.Select(
            seed,
            RaidId,
            robot.Id,
            robot.RoundsResolved,
            profile);
        robot.AttackSelections.Add(robot.RoundsResolved, selected);
        return selected;
    }

    private void FinishRobotEncounter(
        DateTimeOffset at,
        string resolution,
        SimRaider[] participants,
        string reason,
        RobotRoundReceiptView? finalRound = null)
    {
        robot.Status = resolution;
        robot.NextRoundAt = null;
        foreach (var participant in participants)
        {
            if (participant.Activity is not ("Downed" or "KnockedOut"))
            {
                SetActivity(participant, "Ready", null, at, at);
            }
            CompleteThread(participant, $"robot:{robot.Id}", $"{robot.Name} {resolution}.");
        }
        var historicalParticipants = OrderedRaiders().Where(r => robot.DamageByPlayer.ContainsKey(r.PlayerId)).ToArray();
        foreach (var participant in historicalParticipants)
        {
            var totals = robot.DamageByPlayer[participant.PlayerId];
            totals.ConditionEnd = participant.Health;
            totals.ShieldEnd = participant.ShieldCharge;
        }
        var participantIds = historicalParticipants.Select(r => r.PlayerId).ToArray();
        var damage = historicalParticipants.Select(participant =>
        {
            var totals = robot.DamageByPlayer[participant.PlayerId];
            return new RobotDamageView(participant.PlayerId, totals.JoinedAt, totals.Dealt, totals.Taken);
        }).ToArray();
        robotEncounter = new RobotEncounterView($"{RaidId}:{robot.Id}", robot.StartedAt!.Value, at,
            robot.Location, resolution, participantIds, damage, reason, finalRound);
        Emit(at, $"Robot{resolution}", participantIds, reason,
            location: robot.Location,
            robotDamageTaken: finalRound?.RetaliationRawDamage,
            robotRemainingHealth: finalRound?.RemainingHealth,
            robotAttackName: finalRound?.AttackName,
            robotAttackRawDamage: finalRound?.AttackRawDamage,
            threadId: $"robot:{robot.Id}");
    }

    private string[] OrderedRobotParticipantIds() =>
        OrderedRaiders().Where(raider => robot.ParticipantIds.Contains(raider.PlayerId))
            .Select(raider => raider.PlayerId).ToArray();

    /// <summary>
    /// BAL-2: at committed defeat, atomically create and allocate the two world defeat cargo slots,
    /// resolve the Service Depot opportunity (replacing its generic draws) and start the 2s Packing
    /// transition. No later reward search, no personality completion bonus, nothing on empty eligibility.
    /// Guarded by the robot's terminal "Defeated" status: repeated advances cannot re-enter.
    /// </summary>
    private void ResolveRobotDefeatRewards(SimRaider[] ranked, DateTimeOffset at)
    {
        var depot = opportunities.Single(opportunity => opportunity.Location == "Service Depot");
        depot.Resolved = true;
        items.RemoveAll(item => item.Opportunity == depot.Id && item.OwnerId is null);
        if (ranked.Length == 0)
        {
            if (robotEncounter is not null)
                robotEncounter = robotEncounter with { CargoRecipients = [] };
            Emit(at, "RobotDefeatCargoResolved", robotEncounter?.ParticipantIds.ToArray() ?? [],
                "The Service Depot opportunity is resolved without cargo: no positive-damage contributor remained eligible.",
                location: depot.Location,
                opportunityId: depot.Id,
                threadId: $"robot:{robot.Id}");
            return;
        }

        var generated = RobotDefeatRewards.CreateDefeatItems(
            catalog, RaidId, seed, robot.Id, Condition.Danger, balanceExperimentArm);
        RobotDefeatAwardedJackpot = generated.Any(item => item.Value == 900);
        var ordered = generated
            .OrderByDescending(item => item.Value)
            .ThenBy(item => item.InstanceId, StringComparer.Ordinal)
            .ToArray();
        var threadId = $"robot:{robot.Id}";
        var awards = new List<ItemAwardView>();
        for (var index = 0; index < ordered.Length; index++)
        {
            var recipient = ranked[index % ranked.Length];
            var worldItem = new WorldItem(depot.Id, ordered[index]) { OwnerId = recipient.PlayerId };
            items.Add(worldItem);
            recipient.Backpack.Add(worldItem.Item);
            awards.Add(new ItemAwardView(worldItem.Item.InstanceId, worldItem.Item.Name, recipient.PlayerId, recipient.Name));
        }
        if (robotEncounter is not null)
            robotEncounter = robotEncounter with
            {
                CargoRecipients = ProjectSharedRecipients(awards)
            };
        Emit(at, "RobotDefeatCargoResolved", robotEncounter?.ParticipantIds.ToArray() ?? [],
            $"Two defeat cargo slots were allocated among {ranked.Length} eligible contributor(s); the Service Depot opportunity is resolved.",
            location: depot.Location,
            opportunityId: depot.Id,
            threadId: threadId);
        foreach (var award in awards)
        {
            var recipient = ranked.First(raider => raider.PlayerId == award.RecipientId);
            var awardedItem = recipient.Backpack.First(item => item.InstanceId == award.InstanceId);
            Emit(at, "ItemAllocated", [award.RecipientId],
                NarrationContent.Default.Format("narrator.recovered-value-securing-cargo-with", award.RecipientName, award.ItemName, awardedItem.Value),
                location: depot.Location,
                itemName: award.ItemName,
                itemValue: awardedItem.Value,
                itemInstanceId: award.InstanceId,
                opportunityId: depot.Id,
                threadId: threadId,
                channel: "Diary");
        }
        foreach (var raider in ranked)
        {
            SetActivity(raider, "Packing", null, at.AddSeconds(2), at);
            Emit(at, "PackingStarted", [raider.PlayerId],
                NarrationContent.Default.Format("narrator.begins-packing-salvage-into-backpack", raider.Name, raider.Backpack.LastOrDefault()?.Value ?? 0),
                location: raider.Location,
                durationSeconds: 2,
                threadId: $"packing:{raider.Location}");
        }
    }

    private void ResolveSearch(Opportunity opportunity, DateTimeOffset at)
    {
        var participants = OrderedRaiders().Where(raider => opportunity.ParticipantIds.Contains(raider.PlayerId)).ToArray();
        if (participants.Length == 0)
        {
            opportunity.Resolved = true;
            foreach (var item in items.Where(i => i.Opportunity == opportunity.Id)) item.Lost = true;
            return;
        }
        if (participants.Any(raider =>
            raider.Location != opportunity.Location ||
            (raider.Activity != opportunity.Activity &&
             !(lifeOptions.Enabled &&
               raider.Activity is "Surveying" or "Checking" or "Rummaging")) ||
            raider.ActivityEndsAt != at))
        {
            throw new InvalidOperationException("Field activity participants must be present and active at the shared deadline.");
        }
        if (riskReward)
        {
            var generated = catalog.CreateOpportunityItems(RaidId, seed, opportunity.Id, Condition.Danger,
                RaidConditions.Exposure(StartsAt, at), participants.Average(r => RaidConditions.Appetite(r.Greed, r.Mood)));
            items.RemoveAll(i => i.Opportunity == opportunity.Id);
            items.AddRange(generated.Select(i => new WorldItem(i.OpportunityId, i.Item)));
            foreach (var participant in participants)
                ChangePersonality(participant, 2, 1, at, $"Completed {opportunity.Activity.ToLowerInvariant()}");
        }
        var threadId = $"search:{opportunity.Id}";
        if (!opportunity.Contestable)
        {
            var awards = Distribute(opportunity.Id, participants);
            foreach (var raider in participants)
            {
                CompleteThread(raider, threadId, opportunity.CompletedText);
            }
            var searchFacts =
                $"{opportunity.CompletedText} " +
                $"{string.Join("; ", awards.Select(award =>
                    $"{award.RecipientName} recovered {award.ItemName}"))}.";
            if (lifeOptions.Enabled)
            {
                foreach (var participant in participants)
                    EmitLifeSearchOutcome(
                        participant,
                        at,
                        "SearchCompleted",
                        opportunity,
                        awards,
                        searchFacts);
            }
            else
            {
                Emit(at, "SearchCompleted",
                    participants.Select(raider => raider.PlayerId).ToArray(),
                    searchFacts,
                    location: opportunity.Location,
                    opportunityId: opportunity.Id,
                    threadId: threadId);
            }
            foreach (var award in awards)
            {
                var recipient = participants.First(p => p.PlayerId == award.RecipientId);
                var awardedItem = recipient.Backpack.First(i => i.InstanceId == award.InstanceId);
                Emit(at, "ItemAllocated", [award.RecipientId],
                    NarrationContent.Default.Format("narrator.recovered-value-securing-cargo-with", award.RecipientName, award.ItemName, awardedItem.Value),
                    location: opportunity.Location,
                    itemName: award.ItemName,
                    itemValue: awardedItem.Value,
                    itemInstanceId: award.InstanceId,
                    opportunityId: opportunity.Id,
                    threadId: threadId,
                    channel: lifeOptions.Enabled ? "Details" : "Diary");
            }
            foreach (var raider in participants)
            {
                SetActivity(raider, "Packing", null, at.AddSeconds(2), at);
                Emit(at, "PackingStarted", [raider.PlayerId],
                    NarrationContent.Default.Format("narrator.begins-packing-salvage-into-backpack", raider.Name, raider.Backpack.LastOrDefault()?.Value ?? 0),
                    location: raider.Location,
                    durationSeconds: 2,
                    threadId: $"packing:{raider.Location}");
            }
            opportunity.Resolved = true;
            return;
        }
        var factors = participants.Select(raider => new ContestFactorView(raider.PlayerId, raider.Name,
            raider.PrimaryTrait, raider.Greed, raider.Aptitude, raider.Backpack.Sum(item => item.Value),
            raider.Initiative, Score(raider))).ToArray();
        var contested = participants.Length > 1 && participants.Any(raider => raider.PrimaryTrait == "Hoarder");
        var recipients = contested
            ? participants.OrderByDescending(Score).ThenBy(raider => raider.Slot, StringComparer.Ordinal).Take(1).ToArray()
            : participants;
        var allocation = Distribute(opportunity.Id, recipients);
        var resolution = participants.Length == 1 ? "SoloSearch" : contested ? "Contest" : "Cooperation";
        var reason = contested
            ? NarrationContent.Default.Format("simulation.a-hoarder-contests-the-salvage")
            : participants.Length == 1
                ? NarrationContent.Default.Format("simulation.only-one-eligible-raider-was")
                : participants.Length == 2
                    ? NarrationContent.Default.Format("simulation.both-raiders-cooperate-lower-backpack")
                    : NarrationContent.Default.Format("simulation.multiple-raiders-cooperate-lower-backpack",
                        participants.Length);
        encounters.Add(new EncounterView($"{RaidId}:salvage", at, "Salvage Yard", resolution,
            participants.Select(raider => raider.PlayerId).ToArray(), factors, allocation, reason,
            ProjectSharedRecipients(allocation)));
        foreach (var raider in participants)
        {
            CompleteThread(raider, threadId,
                $"{opportunity.CompletedText} {resolution}: {string.Join("; ", allocation.Select(award => $"{award.RecipientName} recovered {award.ItemName}"))}.");
        }
        var encounterFacts =
            $"{opportunity.CompletedText} {resolution}: " +
            $"{string.Join("; ", allocation.Select(award =>
                $"{award.RecipientName} recovered {award.ItemName}"))}. {reason}";
        if (lifeOptions.Enabled)
        {
            foreach (var participant in participants)
                EmitLifeSearchOutcome(
                    participant,
                    at,
                    "EncounterResolved",
                    opportunity,
                    allocation,
                    encounterFacts,
                    reason);
        }
        else
        {
            Emit(at, "EncounterResolved",
                participants.Select(raider => raider.PlayerId).ToArray(),
                encounterFacts,
                location: "Salvage Yard",
                opportunityId: opportunity.Id,
                reason: reason,
                threadId: threadId);
        }
        foreach (var award in allocation)
        {
            var recipient = participants.First(p => p.PlayerId == award.RecipientId);
            var awardedItem = recipient.Backpack.First(i => i.InstanceId == award.InstanceId);
            Emit(at, "ItemAllocated", [award.RecipientId],
                NarrationContent.Default.Format("narrator.recovered-value-securing-cargo-with", award.RecipientName, award.ItemName, awardedItem.Value),
                location: opportunity.Location,
                itemName: award.ItemName,
                itemValue: awardedItem.Value,
                itemInstanceId: award.InstanceId,
                opportunityId: opportunity.Id,
                threadId: threadId,
                channel: lifeOptions.Enabled ? "Details" : "Diary");
        }
        foreach (var raider in participants)
        {
            var packSeconds = contested ? 8 : 2;
            SetActivity(raider, contested ? "Recovering" : "Packing", null, at.AddSeconds(packSeconds), at);
            if (contested)
            {
                Emit(at, "RecoveryStarted", [raider.PlayerId],
                    NarrationContent.Default.Format("narrator.catching-breath-and-recovering-from", raider.Name),
                    location: raider.Location,
                    durationSeconds: packSeconds,
                    threadId: $"recovery:{raider.Location}");
            }
            else
            {
                Emit(at, "PackingStarted", [raider.PlayerId],
                    NarrationContent.Default.Format("narrator.begins-packing-salvage-into-backpack", raider.Name, raider.Backpack.LastOrDefault()?.Value ?? 0),
                    location: raider.Location,
                    durationSeconds: packSeconds,
                    threadId: $"packing:{raider.Location}");
            }
        }
        opportunity.Resolved = true;
    }

    private static int Score(SimRaider raider) =>
        raider.Greed + raider.Aptitude * 3 + raider.Initiative - raider.Backpack.Sum(item => item.Value) / 5;

    private static IReadOnlyList<SharedRecipientView> ProjectSharedRecipients(
        IEnumerable<ItemAwardView> awards) =>
        awards
            .GroupBy(award => (award.RecipientId, award.RecipientName))
            .Select(group => new SharedRecipientView(
                PlayerPresentation.Callsign(group.Key.RecipientName),
                group.Count()))
            .OrderBy(recipient => recipient.DisplayName, StringComparer.Ordinal)
            .ToArray();

    private void JoinOrCallSharedExtraction(SimRaider raider, DateTimeOffset at)
    {
        if (sharedExtraction is { Status: "Calling" } calling)
        {
            SetActivity(raider, "WaitingForVehicle", null, calling.ArrivalAt, at);
            EmitExtractionJoin(raider, calling.Vehicle, at);
            return;
        }
        if (sharedExtraction is { Status: "Boarding", BoardingClosesAt: { } closesAt } boarding &&
            at < closesAt)
        {
            SetActivity(raider, "WaitingToDepart", null, closesAt, at);
            EmitExtractionJoin(raider, boarding.Vehicle, at);
            return;
        }

        var arrivalAt = at.AddSeconds(ExtractionVehicleArrivalSeconds);
        sharedExtraction = new SharedExtractionVehicle(raider.Name, raider.ExitVehicle, arrivalAt);
        SetActivity(raider, "CallingExtraction", null, arrivalAt, at);
        var threadId = $"extract:{raider.Location}";
        Emit(at, "ExtractionStarted", [raider.PlayerId],
            NarrationContent.Default.Format("simulation.calls-vehicle-with-four-sided-doors",
                raider.ExitVehicle, ExtractionVehicleArrivalSeconds),
            location: raider.Location,
            durationSeconds: ExtractionVehicleArrivalSeconds,
            threadId: threadId);
        var activeRaiders = ActiveExtractionParticipants(at);
        Emit(at, "SharedExtractionCalled", activeRaiders,
            NarrationContent.Default.Format("simulation.shared-extraction-vehicle-called",
                raider.Name, raider.ExitVehicle),
            location: raider.Location,
            durationSeconds: ExtractionVehicleArrivalSeconds,
            threadId: threadId);
    }

    private void ProcessSharedExtraction(DateTimeOffset at)
    {
        if (sharedExtraction is not { Status: "Calling" } vehicle || vehicle.ArrivalAt != at)
            return;

        vehicle.Status = "Boarding";
        vehicle.BoardingClosesAt = at.AddSeconds(ExtractionBoardingWindowSeconds);
        foreach (var raider in OrderedRaiders().Where(raider =>
            raider.EmergencyExtract && raider.Location == "Extraction Platform" &&
            raider.Activity is "CallingExtraction" or "WaitingForVehicle"))
        {
            SetActivity(raider, "WaitingToDepart", null, vehicle.BoardingClosesAt, at);
        }
        Emit(at, "ExtractionVehicleArrived", ActiveExtractionParticipants(at),
            NarrationContent.Default.Format("simulation.extraction-vehicle-arrived",
                vehicle.CalledBy, vehicle.Vehicle, ExtractionBoardingWindowSeconds),
            location: "Extraction Platform", activity: "WaitingToDepart",
            durationSeconds: ExtractionBoardingWindowSeconds,
            threadId: "extract:Extraction Platform");
    }

    private void EmitExtractionJoin(SimRaider raider, string vehicle, DateTimeOffset at)
    {
        Emit(at, "ExtractionJoined", ActiveExtractionParticipants(at),
            NarrationContent.Default.Format("simulation.joins-shared-extraction",
                raider.Name, vehicle),
            location: "Extraction Platform",
            threadId: "extract:Extraction Platform");
    }

    private string[] ActiveExtractionParticipants(DateTimeOffset at)
    {
        if (sharedExtraction is not { } extraction ||
            extraction.Status == "Departed")
            return [];

        var isCalling = extraction.Status == "Calling" &&
            at <= extraction.ArrivalAt;
        var isBoarding = extraction.Status == "Boarding" &&
            extraction.BoardingClosesAt is { } closesAt &&
            at < closesAt;
        if (!isCalling && !isBoarding)
            return [];

        return OrderedRaiders()
            .Where(raider =>
                raider.Location == "Extraction Platform" &&
                raider.EmergencyExtract &&
                (isCalling
                    ? raider.Activity is "CallingExtraction" or "WaitingForVehicle" &&
                        raider.ActivityEndsAt == extraction.ArrivalAt
                    : raider.Activity == "WaitingToDepart" &&
                        raider.ActivityEndsAt == extraction.BoardingClosesAt))
            .Select(raider => raider.PlayerId)
            .ToArray();
    }

    private string[] ProjectActiveExtractionParticipants(DateTimeOffset at)
    {
        var active = ActiveExtractionParticipants(at);
        if (active.Length == 0)
            return [];

        var committed = events.LastOrDefault(evt =>
            evt.At <= at &&
            evt.ThreadId == "extract:Extraction Platform" &&
            evt.Kind is "SharedExtractionCalled" or "ExtractionVehicleArrived" or "ExtractionJoined");
        if (committed is null)
            return [];

        return active
            .Where(playerId => committed.ParticipantIds.Contains(playerId, StringComparer.Ordinal))
            .ToArray();
    }

    private ItemAwardView[] Distribute(string opportunity, SimRaider[] recipients)
    {
        if (recipients.Length == 0)
        {
            throw new InvalidOperationException("A loot opportunity requires a present Raider.");
        }
        var ordered = recipients.OrderBy(raider => raider.Backpack.Sum(item => item.Value))
            .ThenBy(raider => raider.Slot, StringComparer.Ordinal).ToArray();
        var awards = new List<ItemAwardView>();
        var available = items.Where(item => item.Opportunity == opportunity && item.OwnerId is null && !item.Lost)
            .OrderByDescending(item => item.Item.Value).ToArray();
        for (var index = 0; index < available.Length; index++)
        {
            var recipient = ordered[index % ordered.Length];
            var item = available[index];
            item.OwnerId = recipient.PlayerId;
            recipient.Backpack.Add(item.Item);
            awards.Add(new ItemAwardView(item.Item.InstanceId, item.Item.Name, recipient.PlayerId, recipient.Name));
        }
        return awards.ToArray();
    }

    private SimRaider[] OrderedRaiders() => raiders.OrderBy(raider => raider.Slot, StringComparer.Ordinal).ToArray();
    private void ContinueJourney(SimRaider raider, DateTimeOffset at)
    {
        if (!lifeOptions.Enabled &&
            !fastPacing &&
            !raider.EmergencyExtract &&
            raider.Location != "Entry Tunnel" &&
            raider.AreaBeat < 3)
        {
            var activity = new[] { "Surveying", "Checking", "Rummaging" }[raider.AreaBeat++];
            var residenceSeconds = 60 + Factor(raider.Slot, $"area:{raider.AreaVisit}:{activity}") % 6;
            SetActivity(raider, activity, null, at.AddSeconds(residenceSeconds), at);
            var task = activity switch
            {
                "Surveying" => NarrationContent.Default.Format("simulation.surveying-the-approach-and-exit"),
                "Checking" => NarrationContent.Default.Format("simulation.checking-footing-straps-and-cover"),
                _ => NarrationContent.Default.Format("simulation.rummaging-through-empty-fittings-for")
            };
            Emit(at, "AreaActivityStarted", [raider.PlayerId],
                NarrationContent.Default.Format("simulation.begins-at-s-reconnaissance-only", raider.Name, task, raider.Location, residenceSeconds),
                location: raider.Location, activity: activity, durationSeconds: residenceSeconds,
                threadId: $"area:{raider.PlayerId}:{raider.AreaVisit}:{raider.AreaBeat}");
            return;
        }
        if (raider.EmergencyExtract && raider.Location != "Extraction Platform" && raider.Route.Count == 0)
        {
            var extractionPath = GetPathToExtraction(raider.Location);
            foreach (var step in extractionPath) raider.Route.Enqueue(step);
        }

        if (raider.Route.Count == 0)
        {
            if (raider.Location != "Extraction Platform") throw new InvalidOperationException("A journey must end at extraction.");
            if (riskReward && !raider.EmergencyExtract)
            {
                SetActivity(raider, "WaitingForExitDecision", null, nextDecisionAt, at);
                raider.NextDiaryAt = at.AddSeconds(20);
                return;
            }
            if (riskReward)
            {
                JoinOrCallSharedExtraction(raider, at);
            }
            else
            {
                SetActivity(raider, "Extracting", null, at.AddSeconds(10), at);
                Emit(at, "ExtractionStarted", [raider.PlayerId],
                    NarrationContent.Default.Format("narrator.calls-extraction-the-shuttle-requests", raider.Name),
                    location: raider.Location,
                    durationSeconds: 10,
                    threadId: $"extract:{raider.Location}");
            }
            return;
        }
        var destination = raider.Route.Dequeue();
        if (!locations.Single(location => location.Name == raider.Location).Neighbors.Contains(destination))
        {
            throw new InvalidOperationException("Autonomous routing must use a connected edge.");
        }
        var podDeployment = !fastPacing && raider.AreaVisit == 0 &&
            raider.Location == "Entry Tunnel" && destination == "Market";
        var duration = podDeployment
            ? PodDeploymentSeconds
            : 8 + Factor(raider.Slot, $"travel:{raider.Location}:{destination}") % 5;
        var travelThreadId = $"travel:{raider.Location}->{destination}";
        SetActivity(raider, "Traveling", destination, at.AddSeconds(duration), at);
        Emit(at, "Travel", [raider.PlayerId],
            podDeployment
                ? NarrationContent.Default.Format("simulation.pod-launches-from-desperanza", raider.Name, duration)
                : NarrationContent.Default.Format("simulation.leaves-for-eta-s-navigation", raider.Name, raider.Location, destination, duration),
            location: raider.Location,
            destination: destination,
            durationSeconds: duration,
            threadId: travelThreadId);
    }

    private double CurrentExtractChance(SimRaider raider, DateTimeOffset at)
    {
        if (!riskReward || raider.Activity is "Extracted" or "KnockedOut" or "Downed" or "Extracting" or
            "CallingExtraction" or "WaitingToDepart" ||
            raider.EmergencyExtract) return 0;
        var margin = (DeadlineAt - at).TotalSeconds - ExitReserve(raider);
        var urgent = margin <= 180;
        var below10Attempt = lifeOptions.Below10Retreat &&
            raider.Health * 10 < raider.MaxHealth;
        if (!urgent && (at - raider.AdmittedAt).TotalSeconds < dangerProfile.MinimumExtractSeconds &&
            !(raider.Health <= 18 && raider.Backpack.Count > 0) &&
            !below10Attempt) return 0;
        return RaidConditions.ExtractChance(
            raider.Greed,
            raider.Health,
            urgent,
            1 - margin / 180);
    }

    private static int ExitReserve(SimRaider raider) =>
        ExtractionVehicleArrivalSeconds + ExtractionBoardingWindowSeconds +
        GetPathToExtraction(raider.Destination ?? raider.Location).Length * 12 +
        DecisionIntervalSeconds / 2 +
        (raider.Activity == "Traveling" ? 12 : 0) +
        (raider.AreaVisit == 0 && raider.Location == "Entry Tunnel" ? PodDeploymentSeconds : 0);

    private void CompleteExtraction(SimRaider raider, DateTimeOffset at)
    {
        raider.Extracted.AddRange(raider.Backpack);
        raider.Backpack.Clear();
        SetActivity(raider, "Extracted", null, null, at);
        CompleteThread(raider, $"extract:{raider.Location}", $"{raider.Name} extracted successfully.");
        Emit(at, "Extracted", [raider.PlayerId],
            NarrationContent.Default.Format("narrator.extracts-the-loot-made-it", raider.Name),
            location: raider.Location,
            threadId: $"extract:{raider.Location}");
    }

    private void ChangePersonality(SimRaider raider, int greed, int mood, DateTimeOffset at, string reason)
    {
        var oldGreed = raider.Greed;
        var oldMood = raider.Mood;
        raider.Greed = Math.Clamp(raider.Greed + greed, 0, 100);
        raider.Mood = Math.Clamp(raider.Mood + mood, -10, 10);
        if (oldGreed == raider.Greed && oldMood == raider.Mood) return;
        Emit(at, "PersonalityChanged", [raider.PlayerId],
            NarrationContent.Default.Format("simulation.greed-mood-resilience", reason, oldGreed, raider.Greed, oldMood, raider.Mood, RaidConditions.Resilience(raider.Mood)),
            location: raider.Location, reason: reason);
    }

    private void ProcessDeadlineStage(DateTimeOffset at)
    {
        var stageIndex = RaidConditions.DeadlineStageStartingAt(StartsAt, at);
        if (stageIndex < 1) return;
        var stage = RaidConditions.DeadlineStages[stageIndex];
        // A second same-instant pass must not repeat the beat; the journal is part of the snapshot.
        if (events.Any(e => e.Kind == "DeadlineStage" && e.At == at && e.Reason == stage.Id)) return;
        var beats = DeadlineBeatCatalog.Default;
        foreach (var raider in OrderedRaiders().Where(r => r.Activity is not ("Extracted" or "KnockedOut" or "Downed")))
            Emit(at, "DeadlineStage", [raider.PlayerId], beats.Stage(stage.Id).Fact,
                location: raider.Location, reason: stage.Id,
                authoredLine: beats.Line(
                    stage.Id,
                    RaidId,
                    raider.PlayerId,
                    SharesExtractionDoorway(raider, at)));
    }

    private bool SharesExtractionDoorway(SimRaider raider, DateTimeOffset at)
    {
        var participants = ProjectActiveExtractionParticipants(at);
        return participants.Contains(raider.PlayerId, StringComparer.Ordinal) &&
            participants.Length > 1;
    }

    private void ProcessWorldTime(DateTimeOffset at)
    {
        ProcessDeadlineStage(at);
        if (!deadlineResolved && at == DeadlineAt)
        {
            deadlineResolved = true;
            foreach (var raider in OrderedRaiders().Where(r => r.Activity is not ("Extracted" or "KnockedOut")))
            {
                var wasDowned = raider.Activity == "Downed";
                LeaveSearch(raider);
                SetActivity(raider, "Downed", null, at, at);
                if (!wasDowned)
                {
                    raider.CauseOfDefeat = NarrationContent.Default.Format("simulation.world-deadline-expired-before-extraction");
                    Emit(at, "DeadlineExpired", [raider.PlayerId], raider.CauseOfDefeat, location: raider.Location,
                        authoredLine: DeadlineBeatCatalog.Default.LandedLine(RaidId, raider.PlayerId));
                }
            }
        }
        if (nextForecastAt == at)
        {
            nextForecastAt = at.AddSeconds(60);
            nextHazardAt = at.AddSeconds(10);
            hazardWarnings.Clear();
            foreach (var location in locations.Where(l => l.Name != "Entry Tunnel"))
                if (RaidConditions.Roll(seed, $"hazard:{at.ToUnixTimeSeconds()}:{location.Name}") <
                    RaidConditions.HazardOdds(Condition.Danger, RaidConditions.Exposure(StartsAt, at)))
                {
                    var warning = new HazardWarningView(location.Name, nextHazardAt.Value, dangerProfile.HazardDamage);
                    hazardWarnings.Add(warning);
                    var present = OrderedRaiders().Where(r => r.Location == location.Name &&
                        r.Activity is not ("Traveling" or "Extracted" or "KnockedOut" or "Downed")).ToArray();
                    if (present.Length > 0)
                        Emit(at, "HazardWarning", present.Select(r => r.PlayerId).ToArray(),
                            NarrationContent.Default.Format("simulation.exposed-footing-at-impact-in", Condition.Name, location.Name, warning.RawDamage),
                            location: location.Name, durationSeconds: 10, reason: Condition.Id);
                }
        }
        if (nextHazardAt == at)
        {
            foreach (var warning in hazardWarnings)
            {
                var present = OrderedRaiders().Where(r => r.Location == warning.Location &&
                    r.Activity is not ("Traveling" or "Downed" or "Extracted" or "KnockedOut")).ToArray();
                if (present.Length == 0) continue;
                Emit(at, "ConditionImpact", present.Select(r => r.PlayerId).ToArray(),
                    NarrationContent.Default.Format("simulation.affects-actual-occupants-of-raw", Condition.Name, warning.Location, warning.RawDamage),
                    location: warning.Location, reason: Condition.Id);
                foreach (var raider in present)
                {
                    ApplyDamageToRaider(raider, warning.RawDamage, Condition.Name, at);
                    TryAutonomousConsumableUse(raider, at);
                }
            }
            hazardWarnings.Clear();
            nextHazardAt = null;
        }
        if (nextDecisionAt != at) return;
        nextDecisionAt = at.AddSeconds(DecisionIntervalSeconds);
        if (lifeOptions.Enabled)
        {
            ProcessLifeDecisions(at);
            return;
        }
        foreach (var raider in OrderedRaiders().Where(r => r.Activity is not ("Extracted" or "KnockedOut" or "Downed")))
        {
            if ((at - StartsAt).TotalSeconds % 60 == 0 && !raider.EmergencyExtract && raider.Activity != "Extracting")
                ChangePersonality(raider, 1, 0, at, "Staying deeper");
            if (raider.Activity == "WaitingForExitDecision")
                raider.ActivityEndsAt = nextDecisionAt;
            var chance = CurrentExtractChance(raider, at);
            if (chance == 0) continue;
            var urgent = (DeadlineAt - at).TotalSeconds - ExitReserve(raider) <= 180;
            var exits = RaidConditions.Roll(seed, $"exit:{raider.Slot}:{at.ToUnixTimeSeconds()}") < chance;
            Emit(at, "ExtractionDecision", [raider.PlayerId],
                NarrationContent.Default.Format("simulation.exit-chance-greed", (urgent ? "Deadline urgency" : "Greed Check"), chance, (exits ? "heading for extraction" : "staying for now"), raider.Greed),
                location: raider.Location, reason: urgent ? "DeadlineUrgency" : "GreedCheck");
            if (!exits) continue;
            raider.EmergencyExtract = true;
            InterruptForExit(raider, at);
        }
    }

    private static void LeaveSearch(SimRaider raider, IEnumerable<Opportunity> opportunities)
    {
        foreach (var opportunity in opportunities.Where(o => !o.Resolved))
            opportunity.ParticipantIds.Remove(raider.PlayerId);
    }

    private void LeaveSearch(SimRaider raider) => LeaveSearch(raider, opportunities);

    private void InterruptForExit(SimRaider raider, DateTimeOffset at)
    {
        if (raider.Activity is "Downed" or "KnockedOut" or "Extracted" or "Extracting" or
            "CallingExtraction" or "WaitingToDepart") return;
        if (lifeOptions.Enabled)
            EmitActiveLifeSearchInterruption(
                raider, at, "the extraction guard");
        LeaveSearch(raider);
        raider.Route.Clear();
        foreach (var node in GetPathToExtraction(raider.Destination ?? raider.Location))
            raider.Route.Enqueue(node);
        if (raider.Activity == "Traveling") return;
        if (BuildActiveThread(raider, at) is { } thread)
            CompleteThread(raider, thread.ThreadId, NarrationContent.Default.Format("simulation.interrupted-by-extraction-decision-no"));
        Emit(at, "ActivityInterrupted", [raider.PlayerId],
            NarrationContent.Default.Format("simulation.interrupted-for-extraction-shared-deadlines", raider.Activity),
            location: raider.Location, activity: raider.Activity);
        SetActivity(raider, "Ready", null, at, at);
    }

    private string ResidenceDiary(SimRaider raider, DateTimeOffset at)
    {
        var tasks = RaiderCommsContent.ResidenceTasks(raider.Activity, raider.Location);
        var task = tasks[raider.DiaryBeat++ % tasks.Count];
        var activeExtractionParticipants = raider.Location == "Extraction Platform"
            ? ProjectActiveExtractionParticipants(at)
            : null;
        var other = OrderedRaiders().FirstOrDefault(r =>
            r.PlayerId != raider.PlayerId &&
            r.Location == raider.Location &&
            r.Activity is not ("Traveling" or "Extracted" or "KnockedOut") &&
            (activeExtractionParticipants is null ||
                activeExtractionParticipants.Contains(raider.PlayerId, StringComparer.Ordinal) &&
                activeExtractionParticipants.Contains(r.PlayerId, StringComparer.Ordinal)));
        var encounter = other is null ? "" : NarrationContent.Default.Format("simulation.is-also-actually-present-here", other.Name);
        return NarrationContent.Default.Format("simulation.at-no-loot-damage-or", raider.Name, task, raider.Location, encounter);
    }

    private static void SetActivity(SimRaider raider, string activity, string? destination, DateTimeOffset? endsAt, DateTimeOffset? startedAt = null)
    {
        raider.Activity = activity;
        raider.Destination = destination;
        raider.ActivityEndsAt = endsAt;
        raider.NextDiaryAt = activity is "Surveying" or "Checking" or "Rummaging" && startedAt.HasValue
            ? startedAt.Value.AddSeconds(20) : null;
        if (startedAt.HasValue)
        {
            raider.ActivityStartedAt = startedAt.Value;
        }
    }

    private void Emit(
        DateTimeOffset at,
        string kind,
        string[] participants,
        string text,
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
        string channel = "Diary",
        string? authoredLine = null,
        string? choiceOrOutcomeToken = null,
        IReadOnlyList<string>? reasonTokens = null)
    {
        var sequence = events.Count + 1;
        var participant = raiders.FirstOrDefault(r => r.PlayerId == participants.FirstOrDefault());
        IReadOnlyDictionary<string, string>? details = null;
        var evt = new RaidEvent(sequence, at, kind, participants, location, activity, destination,
            durationSeconds, healthDelta, robotDamageDealt, robotDamageTaken, robotRemainingHealth,
            robotAttackName, robotAttackRawDamage,
            itemName, itemValue, itemInstanceId, opportunityId, reason, ThreadId: threadId,
            Channel: channel, OriginalText: text,
            ChoiceOrOutcomeToken: choiceOrOutcomeToken, ReasonTokens: reasonTokens);
        if (participant is not null && authoredLine is not null)
        {
            // Authored deadline lines are stateless, so they skip aside selection and narration memory.
            details = new Dictionary<string, string> { ["SelectedLine"] = authoredLine };
        }
        else if (participant is not null)
        {
            var recipients = raiders.Where(r => participants.Contains(r.PlayerId)).ToArray();
            var primaryTrait = participants.Length == 1 ? participant.PrimaryTrait : null;
            var memories = recipients.Select(recipient => recipient.NarrationMemory).ToArray();
            var legacyLines = RaiderCommsContent.EligibleLines(kind, activity, primaryTrait);
            var voice = participants.Length == 1 && primaryTrait is not null
                ? diaryAsideSelector.TrySelect(evt, participant.PlayerId, primaryTrait, memories, legacyLines)
                : null;
            voice ??= NarrationSelectionMemory.Select(legacyLines, memories);
            details = new Dictionary<string, string> { ["SelectedLine"] = voice };
        }
        evt = evt with { Details = details };
        var projection = participant is null ? null : new RaiderProjection(participant.PlayerId, participant.Slot,
            participant.Name, participant.PrimaryTrait, participant.Health, participant.MaxHealth,
            participant.Greed, participant.Aptitude, participant.Initiative, participant.Backpack.Sum(i => i.Value));
        var formatted = choiceOrOutcomeToken is not null && authoredLine is not null
            ? authoredLine
            : narrator.FormatEvent(evt, participants.Length == 1 ? projection : null);
        events.Add(new RaidEventView(
            sequence,
            at,
            kind,
            participants,
            formatted,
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
            channel,
            FactsText: text,
            ChoiceOrOutcomeToken: choiceOrOutcomeToken,
            ReasonTokens: reasonTokens,
            LifeStream: lifeOptions.Enabled
        ));
    }

    internal void MarkNarrationUnavailable(int sequence)
    {
        var index = events.FindIndex(e => e.Sequence == sequence);
        if (index < 0 || events[index].EnrichmentStatus != "NotRequested" ||
            events[index].EnrichmentReason == "ModelUnavailable") return;
        events[index] = events[index] with { EnrichmentReason = "ModelUnavailable" };
        Revision++;
    }

    internal bool TryQueueNarration(int sequence)
    {
        if (!queuedNarration.Add(sequence)) return false;
        var index = events.FindIndex(e => e.Sequence == sequence);
        if (events.Any(e => e.EnrichmentStatus == "Pending"))
        {
            events[index] = events[index] with { EnrichmentReason = "LiveBudgetBusy" };
            Revision++;
            return false;
        }
        events[index] = events[index] with { EnrichmentStatus = "Pending", EnrichmentReason = null };
        Revision++;
        return true;
    }

    internal void FinishNarration(int sequence, string status, string? reason = null)
    {
        var index = events.FindIndex(e => e.Sequence == sequence);
        if (index < 0 || events[index].EnrichmentStatus != "Pending") return;
        events[index] = events[index] with { EnrichmentStatus = status, EnrichmentReason = reason };
        Revision++;
    }

    internal bool ApplyNarration(int sequence, string expectedText, string flavor)
    {
        var index = events.FindIndex(e => e.Sequence == sequence);
        if (index < 0 || events[index].Text != expectedText || events[index].Flavor is not null ||
            events[index].EnrichmentStatus != "Pending") return false;
        var original = events[index];
        events[index] = original with { Flavor = flavor, NarrativeSource = "Generated", EnrichmentStatus = "Ready" };
        foreach (var raider in raiders)
        {
            for (var i = 0; i < raider.CompletedThreads.Count; i++)
            {
                var thread = raider.CompletedThreads[i];
                if (thread.ThreadId != original.ThreadId &&
                    !(original.Kind.StartsWith("Robot", StringComparison.Ordinal) && thread.Location == original.Location))
                    continue;
                raider.CompletedThreads[i] = thread with
                {
                    Logs = thread.Logs.Select(l => l == original.Text ? events[index].NarrationText : l).ToArray()
                };
            }
        }
        Revision++;
        return true;
    }

    private ActivityThreadView? BuildActiveThread(SimRaider raider, DateTimeOffset serverTime)
    {
        if (raider.Activity == "WaitingForExitDecision")
            return new ActivityThreadView($"area:{raider.PlayerId}:{raider.AreaVisit}:{raider.AreaBeat}",
                "AreaActivity", "Weighing the exit", raider.Location, "Active",
                raider.ActivityStartedAt, raider.ActivityEndsAt, 30,
                NarrationContent.Default.Format("simulation.no-new-rewards-greed-check"),
                events.Where(e => e.ParticipantIds.Contains(raider.PlayerId) &&
                    e.At >= raider.ActivityStartedAt && e.Kind is "AreaDiary" or "ExtractionDecision")
                    .Select(e => e.NarrationText).ToArray());
        var activeOpportunity = opportunities.FirstOrDefault(candidate =>
            candidate.Location == raider.Location &&
            candidate.ParticipantIds.Contains(raider.PlayerId) &&
            !candidate.Resolved &&
            (candidate.Activity == raider.Activity ||
                lifeOptions.Enabled &&
                raider.Activity is "Surveying" or "Checking" or "Rummaging"));
        if (activeOpportunity is null && (raider.Activity is "Surveying" or "Checking" or "Rummaging"))
        {
            var threadId = $"area:{raider.PlayerId}:{raider.AreaVisit}:{raider.AreaBeat}";
            return new ActivityThreadView(threadId, "AreaActivity", raider.Activity, raider.Location, "Active",
                raider.ActivityStartedAt, raider.ActivityEndsAt,
                (int)((raider.ActivityEndsAt!.Value - raider.ActivityStartedAt).TotalSeconds),
                NarrationContent.Default.Format("simulation.nonreward-reconnaissance-shared-loot-remains"),
                events.Where(e => e.ThreadId == threadId && e.ParticipantIds.Contains(raider.PlayerId))
                    .Select(e => e.NarrationText).ToArray());
        }
        if (raider.Activity == "Traveling")
        {
            var threadId = $"travel:{raider.Location}->{raider.Destination}";
            var total = (int)Math.Max(1, ((raider.ActivityEndsAt ?? serverTime) -
                raider.ActivityStartedAt).TotalSeconds);
            var remaining = raider.ActivityEndsAt.HasValue
                ? Math.Max(0, (int)Math.Ceiling((raider.ActivityEndsAt.Value - serverTime).TotalSeconds))
                : 0;
            var logs = events.Where(e => (e.ThreadId == threadId || e.Destination == raider.Destination) && e.ParticipantIds.Contains(raider.PlayerId))
                .Select(e => e.NarrationText).ToArray();
            return new ActivityThreadView(threadId, "Travel", $"Travel to {raider.Destination}", raider.Location,
                "Active", raider.ActivityStartedAt, raider.ActivityEndsAt, total,
                NarrationContent.Default.Format("simulation.eta-s-navigation-guided-by", remaining), logs);
        }
        if (activeOpportunity is not null)
        {
            var opportunity = activeOpportunity;
            var threadId = $"search:{opportunity.Id}";
            var remaining = opportunity.ClosesAt.HasValue
                ? Math.Max(0, (int)Math.Ceiling((opportunity.ClosesAt.Value - serverTime).TotalSeconds))
                : 0;
            var logs = events.Where(e => (e.ThreadId == threadId || e.OpportunityId == opportunity.Id) && e.ParticipantIds.Contains(raider.PlayerId))
                .Select(e => e.NarrationText).ToArray();
            var threadKind = opportunity.Activity == OpportunityActivity.Searching ? "Search" : opportunity.Activity;
            var total = lifeOptions.Enabled
                ? (int)Math.Max(
                    1,
                    ((opportunity.ClosesAt ?? raider.ActivityEndsAt ?? serverTime) -
                        raider.ActivityStartedAt).TotalSeconds)
                : opportunity.SearchSeconds;
            return new ActivityThreadView(threadId, threadKind, opportunity.Title, raider.Location,
                "Active", raider.ActivityStartedAt, opportunity.ClosesAt ?? raider.ActivityEndsAt,
                total,
                NarrationContent.Default.Format("simulation.field-activity-deadline-in-s", remaining), logs);
        }
        if (raider.Activity == "FightingRobot")
        {
            var threadId = $"robot:{robot.Id}";
            var remaining = robot.NextRoundAt.HasValue
                ? Math.Max(0, (int)Math.Ceiling((robot.NextRoundAt.Value - serverTime).TotalSeconds))
                : 0;
            var logs = events.Where(e => (e.ThreadId == threadId || e.Kind.StartsWith("Robot", StringComparison.Ordinal)) && e.ParticipantIds.Contains(raider.PlayerId))
                .Select(e => e.NarrationText).ToArray();
            return new ActivityThreadView(threadId, "RobotCombat", NarrationContent.Default.Format("simulation.combat-round", robot.Name, robot.RoundsResolved + 1), robot.Location,
                "Active", robot.StartedAt ?? raider.ActivityStartedAt, robot.NextRoundAt, 5,
                NarrationContent.Default.Format("simulation.round-in-s-hp", robot.RoundsResolved + 1, remaining, robot.Name, robot.Health, robot.MaxHealth), logs);
        }
        if (raider.Activity == "Packing")
        {
            var threadId = $"packing:{raider.Location}";
            var total = 2;
            var remaining = raider.ActivityEndsAt.HasValue
                ? Math.Max(0, (int)Math.Ceiling((raider.ActivityEndsAt.Value - serverTime).TotalSeconds))
                : 0;
            var logs = events.Where(e => e.ThreadId == threadId && e.ParticipantIds.Contains(raider.PlayerId))
                .Select(e => e.NarrationText).ToArray();
            return new ActivityThreadView(threadId, "Packing", "Securing Salvage", raider.Location,
                "Active", raider.ActivityStartedAt, raider.ActivityEndsAt, total,
                NarrationContent.Default.Format("simulation.packing-backpack-complete-in-s", remaining), logs);
        }
        if (raider.Activity == "Recovering")
        {
            var threadId = $"recovery:{raider.Location}";
            var total = 8;
            var remaining = raider.ActivityEndsAt.HasValue
                ? Math.Max(0, (int)Math.Ceiling((raider.ActivityEndsAt.Value - serverTime).TotalSeconds))
                : 0;
            var logs = events.Where(e => e.ThreadId == threadId && e.ParticipantIds.Contains(raider.PlayerId))
                .Select(e => e.NarrationText).ToArray();
            return new ActivityThreadView(threadId, "Recovery", "Contest Recovery", raider.Location,
                "Active", raider.ActivityStartedAt, raider.ActivityEndsAt, total,
                NarrationContent.Default.Format("simulation.recovering-breath-after-salvage-contest", remaining), logs);
        }
        if (raider.Activity is "CallingExtraction" or "WaitingForVehicle" or "WaitingToDepart")
        {
            var threadId = $"extract:{raider.Location}";
            var remaining = raider.ActivityEndsAt.HasValue
                ? Math.Max(0, (int)Math.Ceiling((raider.ActivityEndsAt.Value - serverTime).TotalSeconds))
                : 0;
            var logs = events.Where(e => e.ThreadId == threadId && e.ParticipantIds.Contains(raider.PlayerId))
                .Select(e => e.NarrationText).ToArray();
            var calling = raider.Activity == "CallingExtraction";
            var waitingForVehicle = raider.Activity == "WaitingForVehicle";
            return new ActivityThreadView(threadId, "Extraction",
                calling ? "Calling Train / Service Elevator" : waitingForVehicle ? "Joining Shared Extraction" : "Vehicle Arrived / Departing",
                raider.Location, "Active", raider.ActivityStartedAt, raider.ActivityEndsAt,
                calling || waitingForVehicle ? ExtractionVehicleArrivalSeconds : ExtractionBoardingWindowSeconds,
                calling || waitingForVehicle
                    ? NarrationContent.Default.Format("simulation.extraction-vehicle-landing-in-s", remaining, raider.ExitVehicle)
                    : NarrationContent.Default.Format("simulation.extraction-departure-window-s", remaining, raider.ExitVehicle),
                logs);
        }
        if (raider.Activity == "Extracting")
        {
            var threadId = $"extract:{raider.Location}";
            var total = 10;
            var remaining = raider.ActivityEndsAt.HasValue
                ? Math.Max(0, (int)Math.Ceiling((raider.ActivityEndsAt.Value - serverTime).TotalSeconds))
                : 0;
            var logs = events.Where(e => e.ThreadId == threadId && e.ParticipantIds.Contains(raider.PlayerId))
                .Select(e => e.NarrationText).ToArray();
            return new ActivityThreadView(threadId, "Extraction", "Extraction in Progress", raider.Location,
                "Active", raider.ActivityStartedAt, raider.ActivityEndsAt, total,
                NarrationContent.Default.Format("simulation.extraction-shuttle-landing-in-s", remaining), logs);
        }
        if (raider.Activity == "Downed")
        {
            var threadId = $"downed:{raider.PlayerId}";
            var total = 5;
            var remaining = raider.ActivityEndsAt.HasValue
                ? Math.Max(0, (int)Math.Ceiling((raider.ActivityEndsAt.Value - serverTime).TotalSeconds))
                : 0;
            var logs = events.Where(e => e.ParticipantIds.Contains(raider.PlayerId) && (e.Kind == "Downed" || e.Kind == "UnmitigatedDamage" || e.Kind == "ShieldAbsorbed"))
                .Select(e => e.NarrationText).ToArray();
            return new ActivityThreadView(threadId, "Survival", "CRITICAL: Raider Downed", raider.Location,
                "Active", raider.ActivityStartedAt, raider.ActivityEndsAt, total,
                NarrationContent.Default.Format("simulation.vital-signs-failing-medbay-recovery", remaining), logs);
        }
        if (raider.Activity == "KnockedOut")
        {
            var threadId = $"knockedout:{raider.PlayerId}";
            var logs = events.Where(e => e.ParticipantIds.Contains(raider.PlayerId) && (e.Kind == "KnockedOut" || e.Kind.StartsWith("HiddenPocket")))
                .Select(e => e.NarrationText).ToArray();
            return new ActivityThreadView(threadId, "Survival", NarrationContent.Default.Format("simulation.terminal-raider-knocked-out"), raider.Location,
                "Completed", raider.ActivityStartedAt, raider.ActivityEndsAt, 0,
                NarrationContent.Default.Format("simulation.chassis-recovered-by-medbay-terminal"), logs);
        }
        return null;
    }

    private void CompleteThread(SimRaider raider, string threadId, string outcomeSummary)
    {
        var existing = raider.CompletedThreads.FirstOrDefault(t => t.ThreadId == threadId);
        if (existing is not null) return;
        var threadLogs = events.Where(e => (e.ThreadId == threadId || (e.Location == raider.Location && e.Kind.StartsWith("Robot", StringComparison.Ordinal))) && e.ParticipantIds.Contains(raider.PlayerId))
            .Select(e => e.NarrationText).ToArray();
        var kind = threadId.Split(':')[0] switch
        {
            "travel" => "Travel",
            "search" => "Search",
            "robot" => "RobotCombat",
            "packing" => "Packing",
            "recovery" => "Recovery",
            "extract" => "Extraction",
            "downed" => "Survival",
            "knockedout" => "Survival",
            "area" => "AreaActivity",
            _ => "Activity"
        };
        var title = kind switch
        {
            "Travel" => threadId.Replace("travel:", "Travel: "),
            "Search" => threadId.Replace("search:", "Search: "),
            "RobotCombat" => $"Robot Encounter: {robot.Name}",
            "Extraction" => "Extraction at Platform",
            "Packing" => "Securing Salvage",
            "Recovery" => "Contest Recovery",
            "AreaActivity" => $"{raider.Activity} at {raider.Location}",
            "Survival" => threadId.StartsWith("downed", StringComparison.Ordinal) ? "Raider Downed" : "Terminal Defeat",
            _ => threadId
        };
        raider.CompletedThreads.Add(new ActivityThreadView(threadId, kind, title, raider.Location,
            "Completed", raider.ActivityStartedAt, raider.ActivityEndsAt, 0, outcomeSummary, threadLogs));
    }

    private int Factor(string slot, string factor) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"salvage-v1:{seed}:{slot}:{factor}"))[0];

    private void ProcessPendingHandlerActions(DateTimeOffset at)
    {
        if (pendingHandlerActions.Count == 0) return;

        var actions = pendingHandlerActions.Where(a => a.QueuedAt <= at).ToArray();
        pendingHandlerActions.RemoveAll(a => a.QueuedAt <= at);

        foreach (var action in actions)
        {
            var raider = raiders.FirstOrDefault(r => r.PlayerId == action.PlayerId);
            if (raider is null || raider.Activity is "Extracted" or "KnockedOut") continue;

            switch (action.ActionType)
            {
                case "CallExtract":
                    ExecuteCallExtract(raider, at);
                    break;

                case "DepartExtraction":
                    if (raider.Activity != "WaitingToDepart") break;
                    Emit(at, "HandlerAction", [raider.PlayerId],
                        NarrationContent.Default.Format("simulation.boards-vehicle-and-confirms-departure", raider.Name, raider.ExitVehicle),
                        location: raider.Location,
                        reason: "HandlerSupport:DepartExtraction");
                    CompleteExtraction(raider, at);
                    break;

                case "Calm":
                    var oldGreedCalm = raider.Greed;
                    raider.Greed = Math.Max(0, raider.Greed - 12);
                    if (riskReward) raider.Mood = Math.Min(10, raider.Mood + 3);
                    Emit(at, "HandlerAction", [raider.PlayerId],
                        NarrationContent.Default.Format("simulation.handler-broadcast-calm-radio-transmission", oldGreedCalm, raider.Greed, raider.Mood, RaidConditions.Resilience(raider.Mood), CurrentExtractChance(raider, at)),
                        location: raider.Location,
                        reason: "HandlerSupport:Calm");
                    break;

                case "Pressure":
                    var oldGreedPressure = raider.Greed;
                    raider.Greed = Math.Min(100, raider.Greed + 10);
                    if (riskReward) raider.Mood = Math.Max(-10, raider.Mood - 2);
                    Emit(at, "HandlerAction", [raider.PlayerId],
                        NarrationContent.Default.Format("simulation.handler-broadcast-pressure-radio-transmission", oldGreedPressure, raider.Greed, raider.Mood, RaidConditions.Appetite(raider.Greed, raider.Mood), CurrentExtractChance(raider, at)),
                        location: raider.Location,
                        reason: "HandlerSupport:Pressure");
                    break;
            }
        }
    }

    private void ExecuteCallExtract(SimRaider raider, DateTimeOffset at)
    {
        if (!CanCallExtract(raider.PlayerId)) return;
        raider.EmergencyExtract = true;
        raider.Route.Clear();

        Emit(at, "HandlerAction", [raider.PlayerId],
            NarrationContent.Default.Format("simulation.handler-issued-call-extract-natural"),
            location: raider.Location,
            reason: "HandlerSupport:CallExtract");
        if (riskReward)
        {
            InterruptForExit(raider, at);
            return;
        }

        if (raider.Location == "Extraction Platform")
        {
            if (raider.Activity is "Ready")
            {
                ContinueJourney(raider, at);
            }
        }
        else
        {
            var path = GetPathToExtraction(raider.Location);
            foreach (var node in path)
            {
                raider.Route.Enqueue(node);
            }
            if (raider.Activity is "Ready")
            {
                ContinueJourney(raider, at);
            }
        }
    }

    private static string[] GetPathToExtraction(string fromLocation) => fromLocation switch
    {
        "Extraction Platform" => [],
        "Salvage Yard" => ["Extraction Platform"],
        "Service Depot" => ["Extraction Platform"],
        "Market" => ["Extraction Platform"],
        "Entry Tunnel" => ["Market", "Extraction Platform"],
        _ => ["Market", "Extraction Platform"]
    };

    private void ApplyDamageToRaider(SimRaider raider, int rawDamage, string source, DateTimeOffset at, string? threadId = null)
    {
        if (riskReward)
        {
            var trim = Math.Min(rawDamage, RaidConditions.Resilience(raider.Mood));
            if (trim > 0)
                Emit(at, "Resilience", [raider.PlayerId], NarrationContent.Default.Format("simulation.positive-mood-trimmed-raw-damage", trim, source),
                    location: raider.Location, threadId: threadId);
            rawDamage -= trim;
            ChangePersonality(raider, 0, -1, at, source);
        }
        int hpDamage;
        if (raider.ShieldActive && raider.ShieldCharge >= 1)
        {
            var chargeLost = Math.Min(raider.ShieldCharge, rawDamage);
            var mitigated = ShieldRules.Mitigate(rawDamage, raider.ShieldMitigationPermille, ref raider.ShieldMitigationCarry);
            hpDamage = rawDamage - mitigated;
            raider.ShieldCharge -= chargeLost;

            var wear = ShieldRules.WearCenti(chargeLost, raider.ShieldMaxCharge, Condition.Danger);
            raider.ShieldDurabilityCenti = Math.Max(0, raider.ShieldDurabilityCenti - wear);

            Emit(at, "ShieldAbsorbed", [raider.PlayerId],
                NarrationContent.Default.Format("simulation.shield-lost-charge-hp-got", chargeLost, hpDamage),
                location: raider.Location,
                healthDelta: -hpDamage,
                threadId: threadId);
        }
        else
        {
            hpDamage = rawDamage;
            Emit(at, "UnmitigatedDamage", [raider.PlayerId],
                NarrationContent.Default.Format("simulation.shield-depleted-chassis-takes-unmitigated", hpDamage, source),
                location: raider.Location,
                healthDelta: -hpDamage,
                threadId: threadId);
        }

        raider.Health = Math.Max(0, raider.Health - hpDamage);

        if (raider.Health == 0)
        {
            var paddle = raider.FieldSupplies.FirstOrDefault(s => s.ReviveAmount > 0 && s.Quantity > 0);
            if (paddle is not null)
            {
                paddle.Quantity--;
                raider.Health = paddle.ReviveAmount;
                Emit(at, "ConsumableUsed", [raider.PlayerId],
                    NarrationContent.Default.Format("simulation.panic-paddle-discharged-defibrillated-back", raider.Name, raider.Health),
                    location: raider.Location,
                    healthDelta: raider.Health,
                    itemName: paddle.Name,
                    threadId: threadId);
                if (riskReward) ChangePersonality(raider, 0, 2, at, $"Used {paddle.Name}");
            }
            else
            {
                raider.CauseOfDefeat = source;
                LeaveSearch(raider);
                SetActivity(raider, "Downed", null, at + TimeSpan.FromSeconds(5), at);
                var downedLine = SurvivalCanonContent.GetRandomDownedLine(at.ToUnixTimeMilliseconds());
                Emit(at, "Downed", [raider.PlayerId],
                    NarrationContent.Default.Format("simulation.is-downed", raider.Name, downedLine),
                    location: raider.Location,
                    reason: source,
                    threadId: threadId);
            }
        }
    }

    private void TryAutonomousConsumableUse(SimRaider raider, DateTimeOffset at, string? threadId = null)
    {
        if (raider.Activity is "Downed" or "KnockedOut") return;

        if (raider.Health <= 30)
        {
            var medSupply = raider.FieldSupplies
                .Where(s => s.HealAmount > 0 && s.Quantity > 0)
                .OrderByDescending(s => s.HealAmount)
                .FirstOrDefault();

            if (medSupply is not null)
            {
                medSupply.Quantity--;
                var oldHp = raider.Health;
                raider.Health = Math.Min(raider.MaxHealth, raider.Health + medSupply.HealAmount);
                var actualHeal = raider.Health - oldHp;
                Emit(at, "ConsumableUsed", [raider.PlayerId],
                    NarrationContent.Default.Format("simulation.autonomously-applied-recovering-hp-hp", raider.Name, medSupply.Name, actualHeal, raider.Health, raider.MaxHealth),
                    location: raider.Location,
                    healthDelta: actualHeal,
                    itemName: medSupply.Name,
                    threadId: threadId);
                if (riskReward) ChangePersonality(raider, 0, 2, at, $"Applied {medSupply.Name}");
            }
        }

        if (raider.ShieldActive && raider.ShieldCharge <= ShieldRules.RechargeTrigger(raider.ShieldMaxCharge))
        {
            var shieldSupply = raider.FieldSupplies
                .Where(s => s.ChargeAmount > 0 && s.Quantity > 0)
                .OrderByDescending(s => s.ChargeAmount)
                .FirstOrDefault();

            if (shieldSupply is not null)
            {
                shieldSupply.Quantity--;
                var oldCharge = raider.ShieldCharge;
                raider.ShieldCharge = Math.Min(raider.ShieldMaxCharge, raider.ShieldCharge + shieldSupply.ChargeAmount);
                var actualCharge = raider.ShieldCharge - oldCharge;
                Emit(at, "ConsumableUsed", [raider.PlayerId],
                    NarrationContent.Default.Format("simulation.autonomously-triggered-restoring-shield-charge", raider.Name, shieldSupply.Name, actualCharge, raider.ShieldCharge, raider.ShieldMaxCharge),
                    location: raider.Location,
                    itemName: shieldSupply.Name,
                    threadId: threadId);
            }
        }
    }

    internal sealed class Opportunity(OpportunityDefinition definition)
    {
        public string Id { get; } = definition.Id;
        public string Location { get; } = definition.Location;
        public int SearchSeconds { get; } = definition.DurationSeconds;
        public string Activity { get; } = definition.Activity;
        public string Title { get; } = definition.Title;
        public string StartText { get; } = definition.StartText;
        public string CompletedText { get; } = definition.CompletedText;
        public bool Contestable { get; } = definition.Contestable;
        public int DrawCount { get; } = definition.DrawCount;
        public DateTimeOffset? ClosesAt { get; private set; }
        public bool Resolved { get; set; }
        public HashSet<string> ParticipantIds { get; } = new(StringComparer.Ordinal);

        public void Admit(
            string playerId,
            DateTimeOffset at,
            DateTimeOffset? closesAt = null)
        {
            if (Resolved || (ClosesAt.HasValue && at > ClosesAt.Value))
            {
                throw new InvalidOperationException("Cannot admit a participant after a shared search closes.");
            }
            if (!ParticipantIds.Add(playerId))
            {
                throw new InvalidOperationException("A Raider cannot join the same search twice.");
            }
            ClosesAt ??= closesAt ?? at.AddSeconds(SearchSeconds);
        }

        public void Restore(
            DateTimeOffset? closesAt,
            bool resolved,
            IReadOnlyList<string> participantIds)
        {
            ClosesAt = closesAt;
            Resolved = resolved;
            ParticipantIds.Clear();
            foreach (var participant in participantIds) ParticipantIds.Add(participant);
        }
    }

    private sealed class WorldItem(string opportunity, ItemView item)
    {
        public string Opportunity { get; } = opportunity;
        public ItemView Item { get; } = item;
        public string? OwnerId { get; set; }
        public bool Lost { get; set; }
    }

    private sealed class RobotState
    {
        public string Id { get; set; } = "roomba-prime";
        public string Name { get; set; } = "Roomba Prime";
        public string Location { get; } = "Service Depot";
        public string Flavor { get; set; } = NarrationContent.Default.Format("simulation.it-emits-a-high-pitched");
        public int MaxHealth { get; set; } = 25;
        public int Health { get; set; } = 25;
        public string Status { get; set; } = "Dormant";
        public int RoundsResolved { get; set; }
        public DateTimeOffset? StartedAt { get; set; }
        public DateTimeOffset? NextRoundAt { get; set; }
        public string? AttackCatalogVersion { get; set; }
        public List<RobotAttackDefinition> AttackProfile { get; } = [];
        public Dictionary<int, RobotAttackSelection> AttackSelections { get; } =
            new();
        public HashSet<string> ParticipantIds { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, RobotDamage> DamageByPlayer { get; } = new(StringComparer.Ordinal);
    }

    private sealed class SharedExtractionVehicle(string calledBy, string vehicle, DateTimeOffset arrivalAt)
    {
        public string CalledBy { get; } = calledBy;
        public string Vehicle { get; } = vehicle;
        public DateTimeOffset ArrivalAt { get; } = arrivalAt;
        public DateTimeOffset? BoardingClosesAt { get; set; }
        public string Status { get; set; } = "Calling";
    }

    private sealed class RobotDamage(
        DateTimeOffset joinedAt,
        int? conditionStart = null,
        int? shieldStart = null)
    {
        public DateTimeOffset JoinedAt { get; } = joinedAt;
        public int? ConditionStart { get; } = conditionStart;
        public int? ShieldStart { get; } = shieldStart;
        public int Dealt { get; set; }
        public int Taken { get; set; }
        public int? ConditionEnd { get; set; }
        public int? ShieldEnd { get; set; }
    }

    internal sealed class FieldSupplyItem(
        string catalogId,
        string name,
        string category,
        int quantity,
        int healAmount,
        int reviveAmount,
        int chargeAmount)
    {
        public string CatalogId { get; } = catalogId;
        public string Name { get; } = name;
        public string Category { get; } = category;
        public int Quantity { get; set; } = quantity;
        public int HealAmount { get; } = healAmount;
        public int ReviveAmount { get; } = reviveAmount;
        public int ChargeAmount { get; } = chargeAmount;
        public StagedSupplyItem ToView() => new(CatalogId, Name, Category, Quantity);
    }

    internal sealed record PendingHandlerAction(string ActionId, string ActionType, string PlayerId, DateTimeOffset QueuedAt);

    private sealed class SimRaider(string playerId, string slot, string name, string primaryTrait, int greed, int aptitude, int initiative,
        Queue<string> route)
    {
        public string PlayerId { get; } = playerId;
        public string Slot { get; } = slot;
        public string Name { get; } = name;
        public string PrimaryTrait { get; } = primaryTrait;
        public required WeaponDefinition Weapon { get; init; }
        public int Greed { get; set; } = greed;
        public int Mood { get; set; } = 2;
        public DateTimeOffset AdmittedAt { get; set; }
        public DateTimeOffset? NextDiaryAt { get; set; }
        public int DiaryBeat { get; set; }
        public NarrationSelectionMemory NarrationMemory { get; } = new();
        public int Aptitude { get; } = aptitude;
        public int Initiative { get; } = initiative;
        public Queue<string> Route { get; } = route;
        public HashSet<string> Visited { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, DateTimeOffset> LastSearchedAt { get; } =
            new(StringComparer.Ordinal);
        public Dictionary<string, DateTimeOffset> LifeLineUses { get; } =
            new(StringComparer.Ordinal);
        public List<string> ActiveLifeSearchReasons { get; } = [];
        public int AreaBeat { get; set; }
        public int AreaVisit { get; set; }
        public string Location { get; set; } = "Entry Tunnel";
        public string Activity { get; set; } = "Preparing";
        public string? Destination { get; set; }
        public DateTimeOffset? ActivityEndsAt { get; set; }
        public DateTimeOffset ActivityStartedAt { get; set; }
        public int MaxHealth { get; } = 40;
        public int Health { get; set; } = 40;
        public int ShieldMaxCharge { get; private set; }
        public int ShieldCharge { get; set; }
        public ShieldTier ShieldTier { get; private set; }
        public int ShieldMitigationPermille { get; private set; }
        public int ShieldDurabilityCenti { get; set; }
        public int ShieldMitigationCarry;
        public bool ShieldActive => ShieldTier != ShieldTier.None && ShieldDurabilityCenti > 0;

        /// <summary>Admission equips the persisted shield and refills charge only; durability and tier come from the Raider record.</summary>
        public void EquipShield(ShieldLoadout shield)
        {
            if (!shield.HasShield)
            {
                ShieldTier = ShieldTier.None;
                ShieldMaxCharge = 0;
                ShieldCharge = 0;
                ShieldMitigationPermille = 0;
                ShieldDurabilityCenti = 0;
                return;
            }
            var definition = ShopCatalog.GetShield(shield.Tier);
            ShieldTier = shield.Tier;
            ShieldMaxCharge = definition.MaxCharge;
            ShieldCharge = definition.MaxCharge;
            ShieldMitigationPermille = definition.MitigationPermille;
            ShieldDurabilityCenti = Math.Clamp(shield.DurabilityCenti, 0, ShieldRules.MaxDurabilityCenti);
        }

        public void RestoreShield(
            int maxCharge,
            int charge,
            ShieldTier tier,
            int mitigationPermille,
            int durabilityCenti)
        {
            ShieldMaxCharge = maxCharge;
            ShieldCharge = charge;
            ShieldTier = tier;
            ShieldMitigationPermille = mitigationPermille;
            ShieldDurabilityCenti = durabilityCenti;
        }
        public string? HiddenPocketInstanceId { get; set; }
        public List<FieldSupplyItem> FieldSupplies { get; } = [];
        public string? CauseOfDefeat { get; set; }
        public bool EmergencyExtract { get; set; }
        public string ExitVehicle { get; set; } = "train";
        public int LostHaulValue { get; set; }
        public int LostHaulCount { get; set; }
        public List<ItemView> Backpack { get; } = [];
        public List<ItemView> Extracted { get; } = [];
        public List<ActivityThreadView> CompletedThreads { get; } = [];
        public string? LastLifeDecision { get; set; }
        public string? LastStayGoDecision { get; set; }
        public DateTimeOffset? LastLifeDecisionAt { get; set; }
        public string? LastLifeDecisionEvent { get; set; }
    }

    private sealed record RaidSimulationSnapshot(
        DateTimeOffset NextDecisionAt,
        DateTimeOffset NextForecastAt,
        DateTimeOffset? NextHazardAt,
        bool DeadlineResolved,
        bool RobotDefeatAwardedJackpot,
        int Revision,
        IReadOnlyList<HazardWarningView> HazardWarnings,
        IReadOnlyList<int> QueuedNarration,
        IReadOnlyList<SimRaiderSnapshot> Raiders,
        IReadOnlyList<RaidEventView> Events,
        IReadOnlyList<WorldItemSnapshot> Items,
        IReadOnlyList<EncounterView> Encounters,
        RobotStateSnapshot Robot,
        RobotEncounterView? RobotEncounter,
        SharedExtractionSnapshot? SharedExtraction,
        bool Departed,
        IReadOnlyDictionary<string, OpportunitySnapshot> Opportunities,
        IReadOnlyList<PendingHandlerAction> PendingHandlerActions,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        bool LifeEnabled = false,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        bool Below10Retreat = false);

    private sealed record OpportunitySnapshot(
        DateTimeOffset? ClosesAt,
        bool Resolved,
        IReadOnlyList<string> ParticipantIds)
    {
        public static OpportunitySnapshot Capture(Opportunity opportunity) => new(
            opportunity.ClosesAt,
            opportunity.Resolved,
            opportunity.ParticipantIds.ToArray());

        public void RestoreInto(Opportunity opportunity)
        {
            opportunity.Restore(ClosesAt, Resolved, ParticipantIds);
        }
    }

    private sealed record WorldItemSnapshot(
        string OpportunityId,
        ItemView Item,
        string? OwnerId,
        bool Lost);

    private sealed record RobotStateSnapshot(
        string Id,
        string Name,
        string Flavor,
        int MaxHealth,
        int Health,
        string Status,
        int RoundsResolved,
        DateTimeOffset? StartedAt,
        DateTimeOffset? NextRoundAt,
        IReadOnlyList<string> ParticipantIds,
        IReadOnlyDictionary<string, RobotDamageSnapshot> DamageByPlayer,
        string? AttackCatalogVersion = null,
        IReadOnlyList<RobotAttackDefinition>? AttackProfile = null,
        IReadOnlyDictionary<int, RobotAttackSelection>? AttackSelections = null)
    {
        public static RobotStateSnapshot Capture(RobotState robot) => new(
            robot.Id,
            robot.Name,
            robot.Flavor,
            robot.MaxHealth,
            robot.Health,
            robot.Status,
            robot.RoundsResolved,
            robot.StartedAt,
            robot.NextRoundAt,
            robot.ParticipantIds.ToArray(),
            robot.DamageByPlayer.ToDictionary(
                entry => entry.Key,
                entry => new RobotDamageSnapshot(
                    entry.Value.JoinedAt,
                    entry.Value.Dealt,
                    entry.Value.Taken,
                    entry.Value.ConditionStart,
                    entry.Value.ShieldStart,
                    entry.Value.ConditionEnd,
                    entry.Value.ShieldEnd),
                StringComparer.Ordinal),
            robot.AttackCatalogVersion,
            robot.AttackProfile.ToArray(),
            new Dictionary<int, RobotAttackSelection>(robot.AttackSelections));

        public void RestoreInto(RobotState robot, bool fastPacing)
        {
            RobotAttackProfileDefinition? restoredAttackProfile = null;
            if (AttackProfile is { Count: > 0 })
            {
                if (string.IsNullOrWhiteSpace(AttackCatalogVersion))
                    throw new RobotAttackCatalogValidationException(
                        "Pinned robot attack profile is missing its catalog version.");
                restoredAttackProfile =
                    RobotAttackCatalog.ValidatePinnedProfile(
                        Id,
                        AttackProfile);
                RobotAttackCatalog.ValidatePinnedSelections(
                    restoredAttackProfile,
                    RoundsResolved,
                    AttackSelections);
            }
            else if (!string.IsNullOrWhiteSpace(AttackCatalogVersion) ||
                AttackSelections is { Count: > 0 })
            {
                throw new RobotAttackCatalogValidationException(
                    $"Robot '{Id}' has incomplete pinned attack state.");
            }

            robot.Id = Id;
            robot.Name = Name;
            robot.Flavor = Flavor;
            robot.MaxHealth = MaxHealth;
            robot.Health = Health;
            robot.Status = Status;
            robot.RoundsResolved = RoundsResolved;
            robot.StartedAt = StartedAt;
            robot.NextRoundAt = NextRoundAt;
            robot.AttackCatalogVersion = AttackCatalogVersion;
            robot.AttackProfile.Clear();
            if (restoredAttackProfile is not null)
            {
                robot.AttackProfile.AddRange(
                    restoredAttackProfile.Attacks);
            }
            else if (!fastPacing &&
                RobotAttackCatalog.Default.HasProfile(robot.Id))
            {
                var defaultProfile = RobotAttackCatalog.Default.GetProfile(robot.Id);
                robot.AttackCatalogVersion = RobotAttackCatalog.Default.ContentVersion;
                robot.AttackProfile.AddRange(defaultProfile.Attacks);
            }
            robot.AttackSelections.Clear();
            if (restoredAttackProfile is not null &&
                AttackSelections is not null)
                foreach (var selection in AttackSelections)
                    robot.AttackSelections.Add(selection.Key, selection.Value);
            robot.ParticipantIds.Clear();
            foreach (var participant in ParticipantIds) robot.ParticipantIds.Add(participant);
            robot.DamageByPlayer.Clear();
            foreach (var damage in DamageByPlayer)
            {
                robot.DamageByPlayer.Add(
                    damage.Key,
                    new RobotDamage(
                        damage.Value.JoinedAt,
                        damage.Value.ConditionStart,
                        damage.Value.ShieldStart)
                    {
                        Dealt = damage.Value.Dealt,
                        Taken = damage.Value.Taken,
                        ConditionEnd = damage.Value.ConditionEnd,
                        ShieldEnd = damage.Value.ShieldEnd
                    });
            }
        }
    }

    private sealed record RobotDamageSnapshot(
        DateTimeOffset JoinedAt,
        int Dealt,
        int Taken,
        int? ConditionStart = null,
        int? ShieldStart = null,
        int? ConditionEnd = null,
        int? ShieldEnd = null);

    private sealed record SharedExtractionSnapshot(
        string CalledBy,
        string Vehicle,
        DateTimeOffset ArrivalAt,
        DateTimeOffset? BoardingClosesAt,
        string Status)
    {
        public static SharedExtractionSnapshot Capture(SharedExtractionVehicle vehicle) => new(
            vehicle.CalledBy,
            vehicle.Vehicle,
            vehicle.ArrivalAt,
            vehicle.BoardingClosesAt,
            vehicle.Status);

        public SharedExtractionVehicle Restore() => new(CalledBy, Vehicle, ArrivalAt)
        {
            BoardingClosesAt = BoardingClosesAt,
            Status = Status
        };
    }

    private sealed record SimRaiderSnapshot(
        string PlayerId,
        string Slot,
        string Name,
        string PrimaryTrait,
        WeaponDefinition Weapon,
        int Greed,
        int Mood,
        DateTimeOffset AdmittedAt,
        DateTimeOffset? NextDiaryAt,
        int DiaryBeat,
        RaiderVoiceState VoiceState,
        int Aptitude,
        int Initiative,
        IReadOnlyList<string> Route,
        IReadOnlyList<string> Visited,
        int AreaBeat,
        int AreaVisit,
        string Location,
        string Activity,
        string? Destination,
        DateTimeOffset? ActivityEndsAt,
        DateTimeOffset ActivityStartedAt,
        int Health,
        int ShieldMaxCharge,
        int ShieldCharge,
        ShieldTier ShieldTier,
        int ShieldMitigationPermille,
        int ShieldDurabilityCenti,
        int ShieldMitigationCarry,
        string? HiddenPocketInstanceId,
        IReadOnlyList<FieldSupplyItemSnapshot> FieldSupplies,
        string? CauseOfDefeat,
        bool EmergencyExtract,
        string ExitVehicle,
        int LostHaulValue,
        int LostHaulCount,
        IReadOnlyList<ItemView> Backpack,
        IReadOnlyList<ItemView> Extracted,
        IReadOnlyList<ActivityThreadView> CompletedThreads,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? LastLifeDecision = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? LastStayGoDecision = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        DateTimeOffset? LastLifeDecisionAt = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? LastLifeDecisionEvent = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        IReadOnlyDictionary<string, DateTimeOffset>? LastSearchedAt = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        IReadOnlyDictionary<string, DateTimeOffset>? LifeLineUses = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        IReadOnlyList<string>? ActiveLifeSearchReasons = null)
    {
        public static SimRaiderSnapshot Capture(SimRaider raider) => new(
            raider.PlayerId,
            raider.Slot,
            raider.Name,
            raider.PrimaryTrait,
            raider.Weapon,
            raider.Greed,
            raider.Mood,
            raider.AdmittedAt,
            raider.NextDiaryAt,
            raider.DiaryBeat,
            raider.NarrationMemory.Snapshot(),
            raider.Aptitude,
            raider.Initiative,
            raider.Route.ToArray(),
            raider.Visited.ToArray(),
            raider.AreaBeat,
            raider.AreaVisit,
            raider.Location,
            raider.Activity,
            raider.Destination,
            raider.ActivityEndsAt,
            raider.ActivityStartedAt,
            raider.Health,
            raider.ShieldMaxCharge,
            raider.ShieldCharge,
            raider.ShieldTier,
            raider.ShieldMitigationPermille,
            raider.ShieldDurabilityCenti,
            raider.ShieldMitigationCarry,
            raider.HiddenPocketInstanceId,
            raider.FieldSupplies.Select(FieldSupplyItemSnapshot.Capture).ToArray(),
            raider.CauseOfDefeat,
            raider.EmergencyExtract,
            raider.ExitVehicle,
            raider.LostHaulValue,
            raider.LostHaulCount,
            raider.Backpack.ToArray(),
            raider.Extracted.ToArray(),
            raider.CompletedThreads.ToArray(),
            raider.LastLifeDecision,
            raider.LastStayGoDecision,
            raider.LastLifeDecisionAt,
            raider.LastLifeDecisionEvent,
            raider.LastSearchedAt.Count == 0 ? null :
                new Dictionary<string, DateTimeOffset>(
                    raider.LastSearchedAt, StringComparer.Ordinal),
            raider.LifeLineUses.Count == 0 ? null :
                new Dictionary<string, DateTimeOffset>(
                    raider.LifeLineUses, StringComparer.Ordinal),
            raider.ActiveLifeSearchReasons.Count == 0 ? null :
                raider.ActiveLifeSearchReasons.ToArray());

        public SimRaider Restore()
        {
            var raider = new SimRaider(
                PlayerId,
                Slot,
                Name,
                PrimaryTrait,
                Greed,
                Aptitude,
                Initiative,
                new Queue<string>(Route))
            {
                Weapon = Weapon,
                Mood = Mood,
                AdmittedAt = AdmittedAt,
                NextDiaryAt = NextDiaryAt,
                DiaryBeat = DiaryBeat,
                AreaBeat = AreaBeat,
                AreaVisit = AreaVisit,
                Location = Location,
                Activity = Activity,
                Destination = Destination,
                ActivityEndsAt = ActivityEndsAt,
                ActivityStartedAt = ActivityStartedAt,
                Health = Health,
                HiddenPocketInstanceId = HiddenPocketInstanceId,
                CauseOfDefeat = CauseOfDefeat,
                EmergencyExtract = EmergencyExtract,
                ExitVehicle = ExitVehicle,
                LostHaulValue = LostHaulValue,
                LostHaulCount = LostHaulCount,
                LastLifeDecision = LastLifeDecision,
                LastStayGoDecision = LastStayGoDecision,
                LastLifeDecisionAt = LastLifeDecisionAt,
                LastLifeDecisionEvent = LastLifeDecisionEvent
            };
            raider.NarrationMemory.Restore(VoiceState);
            foreach (var visited in Visited) raider.Visited.Add(visited);
            if (LastSearchedAt is not null)
                foreach (var entry in LastSearchedAt)
                    raider.LastSearchedAt.Add(entry.Key, entry.Value);
            if (LifeLineUses is not null)
                foreach (var entry in LifeLineUses)
                    raider.LifeLineUses.Add(entry.Key, entry.Value);
            if (ActiveLifeSearchReasons is not null)
                raider.ActiveLifeSearchReasons.AddRange(
                    ActiveLifeSearchReasons);
            raider.RestoreShield(
                ShieldMaxCharge,
                ShieldCharge,
                ShieldTier,
                ShieldMitigationPermille,
                ShieldDurabilityCenti);
            raider.ShieldMitigationCarry = ShieldMitigationCarry;
            raider.FieldSupplies.AddRange(FieldSupplies.Select(item => item.Restore()));
            raider.Backpack.AddRange(Backpack);
            raider.Extracted.AddRange(Extracted);
            raider.CompletedThreads.AddRange(CompletedThreads);
            return raider;
        }
    }

    private sealed record FieldSupplyItemSnapshot(
        string CatalogId,
        string Name,
        string Category,
        int Quantity,
        int HealAmount,
        int ReviveAmount,
        int ChargeAmount)
    {
        public static FieldSupplyItemSnapshot Capture(FieldSupplyItem item) => new(
            item.CatalogId,
            item.Name,
            item.Category,
            item.Quantity,
            item.HealAmount,
            item.ReviveAmount,
            item.ChargeAmount);

        public FieldSupplyItem Restore() => new(
            CatalogId, Name, Category, Quantity, HealAmount, ReviveAmount, ChargeAmount);
    }
}

public sealed record RaidProjection(string RaidId, int Revision, string RulesVersion, DateTimeOffset ServerTime,
    string Status, DateTimeOffset DepartsAt, DateTimeOffset? NextActivityAt, string Location,
    IReadOnlyList<PlayerView> Players, IReadOnlyList<LocationView> Locations, CrateView Crate, RobotView Robot,
    int MyHealth, int MyMaxHealth, IReadOnlyList<ItemView> MyInventory, IReadOnlyList<ItemView> MyExtractedLoot,
    IReadOnlyList<EncounterView> Encounters, RobotEncounterView? RobotEncounter, IReadOnlyList<RaidEventView> Events,
    IReadOnlyList<OpportunityView> Opportunities,
    ActivityThreadView? CurrentThread = null,
    IReadOnlyList<ActivityThreadView>? RecentThreads = null,
    int MyShieldCharge = 0,
    int MyShieldMaxCharge = 40,
    double MyShieldDurability = 100.0,
    string? MyHiddenPocketInstanceId = null,
    IReadOnlyList<StagedSupplyItem>? MyFieldSupplies = null,
    string? MyCauseOfDefeat = null,
    int MyLostHaulValue = 0,
    int MyLostHaulCount = 0,
    ZoneConditionView? Condition = null,
    DateTimeOffset? DeadlineAt = null,
    int MyGreed = 0,
    int MyMood = 0,
    int MyResilience = 0,
    double MyExtractChance = 0,
    double MyAppetite = 0,
    double Exposure = 0,
    IReadOnlyList<HazardWarningView>? HazardWarnings = null,
    string? MyShieldTier = null,
    int MyShieldMitigationPermille = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    bool LifeEnabled = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? MapId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ZoneId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ZoneName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ExactLocation = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    DeadlineStageView? DeadlineStage = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    CombatReceiptView? CombatReceipt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    RaidThreadSummaryView? ThreadSummary = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? ActiveExtractionParticipantIds = null);
public sealed record OpportunityView(string OpportunityId, string Location, string Activity, string Title,
    string Status, DateTimeOffset? ClosesAt, int RemainingItems, IReadOnlyList<string> ParticipantIds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<SharedRecipientView>? RecipientResults = null);
public sealed record PlayerView(string PlayerId, string DisplayName, string PrimaryTrait, string Location,
    string Activity, string? Destination, DateTimeOffset? ActivityEndsAt);
public sealed record LocationView(string Name, IReadOnlyList<string> Neighbors);
public sealed record CrateView(string CrateId, string Location, string Status, int RemainingItems);
public sealed record ItemView(string InstanceId, string CatalogId, string Name, int Value, string Flavor);
public sealed record ContestFactorView(string PlayerId, string DisplayName, string PrimaryTrait, int Greed,
    int Aptitude, int BackpackValue, int Initiative, int Score);
public sealed record ItemAwardView(string InstanceId, string ItemName, string RecipientId, string RecipientName);
public sealed record EncounterView(string EncounterId, DateTimeOffset ResolvedAt, string Location, string Resolution,
    IReadOnlyList<string> ParticipantIds, IReadOnlyList<ContestFactorView> Factors,
    IReadOnlyList<ItemAwardView> Awards, string Reason,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<SharedRecipientView>? RecipientResults = null);
public sealed record RobotView(string RobotId, string Name, string Location, string Status, int Health, int MaxHealth,
    int RoundsResolved, DateTimeOffset? NextRoundAt, IReadOnlyList<string> ParticipantIds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? AttackName = null);
public sealed record RobotDamageView(string PlayerId, DateTimeOffset JoinedAt, int DamageDealt, int DamageTaken);
public sealed record RobotRoundContributionView(string DisplayName, int DamageDealt);
public sealed record RobotRoundReceiptView(
    int Round,
    int SharedDamageDealt,
    int RemainingHealth,
    int RetaliationRawDamage,
    IReadOnlyList<RobotRoundContributionView> Contributions,
    string? AttackName = null,
    int? AttackRawDamage = null);
public sealed record SharedRecipientView(string DisplayName, int ItemCount);
public sealed record RobotEncounterView(string EncounterId, DateTimeOffset StartedAt, DateTimeOffset ResolvedAt,
    string Location, string Resolution, IReadOnlyList<string> ParticipantIds,
    IReadOnlyList<RobotDamageView> Damage, string Reason,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    RobotRoundReceiptView? FinalRound = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<SharedRecipientView>? CargoRecipients = null);
public sealed record RaidEventView(
    int Sequence,
    DateTimeOffset At,
    string Kind,
    IReadOnlyList<string> ParticipantIds,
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
    string Channel = "Diary",
    string? FactsText = null,
    string? Flavor = null,
    string NarrativeSource = "CanonFallback",
    string EnrichmentStatus = "NotRequested",
    string? EnrichmentReason = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ChoiceOrOutcomeToken = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? ReasonTokens = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    bool LifeStream = false
)
{
    public string NarrationText => Flavor is null ? Text : $"{Text}\nOptional Raider aside [Generated]: {Flavor}";
}

public sealed record ActivityThreadView(
    string ThreadId,
    string Kind,
    string Title,
    string Location,
    string Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndsAt,
    int TotalSeconds,
    string Summary,
    IReadOnlyList<string> Logs,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    DateTimeOffset? ExpectedEndsAt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? ProgressTicks = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? TotalTicks = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? EndingLine = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? InterruptedLine = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    ActivityView? Activity = null
);
