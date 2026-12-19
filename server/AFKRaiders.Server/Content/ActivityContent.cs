using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AFKRaiders.Server.Content;

internal sealed class ActivityContentDocument
{
    public required int SchemaVersion { get; init; }
    public required string ContentVersion { get; init; }
    public required IReadOnlyList<ActivityDefinition> Activities { get; init; }
}

internal sealed class ActivityDefinition
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required ActivityContextDefinition Context { get; init; }
    public required ActivityEligibilityDefinition Eligibility { get; init; }
    public required ActivityDurationDefinition Duration { get; init; }
    public required int Weight { get; init; }
    public required int CooldownTicks { get; init; }
    public required bool IsFallback { get; init; }
    public required IReadOnlyList<ActivityStageDefinition> Stages { get; init; }
    public required ActivityOutcomesDefinition Outcomes { get; init; }
}

internal sealed class ActivityContextDefinition
{
    public required string Kind { get; init; }
    public string? HubPlaceId { get; init; }
    public string? MapId { get; init; }
    public IReadOnlyList<string>? ZoneIds { get; init; }
    public IReadOnlyList<string>? LocationIds { get; init; }
    public string? Subphase { get; init; }
}

internal sealed class ActivityEligibilityDefinition
{
    public int? MinConditionPermille { get; init; }
    public int? MaxConditionPermille { get; init; }
    public int? MinCredits { get; init; }
    public int? MaxCredits { get; init; }
    public IReadOnlyList<string>? Traits { get; init; }
    public IReadOnlyList<string>? GearNeeds { get; init; }
    public int? DeadlineStageMin { get; init; }
    public int? DeadlineStageMax { get; init; }
}

internal sealed class ActivityDurationDefinition
{
    public required string Mode { get; init; }
    public int? TickSeconds { get; init; }
    public int? MinTicks { get; init; }
    public int? MaxTicks { get; init; }
    public string? Deadline { get; init; }
}

internal sealed class ActivityStageDefinition
{
    public required string Id { get; init; }
    public required string Caption { get; init; }
    public required int ProgressFromPermille { get; init; }
    public required int ProgressToPermille { get; init; }
    public required IReadOnlyList<ActivityLineDefinition> Lines { get; init; }
    public required IReadOnlyList<ActivityEffectDefinition> Effects { get; init; }
}

internal sealed class ActivityLineDefinition
{
    public required string Id { get; init; }
    public required string Text { get; init; }
    public required string Family { get; init; }
    public required int Weight { get; init; }
    public required IReadOnlyList<string> Tags { get; init; }
}

internal sealed class ActivityEffectDefinition
{
    public required string Id { get; init; }
    public required string Kind { get; init; }
    public int? AtTick { get; init; }
    public bool OncePerRun { get; init; } = true;
    public required int ChancePermille { get; init; }
    public ActivityMagnitudeDefinition? MagnitudeBand { get; init; }
    public required string ServerPolicy { get; init; }
    public required IReadOnlyList<string> Guards { get; init; }
}

internal sealed class ActivityMagnitudeDefinition
{
    public required int Min { get; init; }
    public required int Max { get; init; }
}

internal sealed class ActivityOutcomesDefinition
{
    public required ActivityOutcomeDefinition Completed { get; init; }
    public required IReadOnlyList<ActivityInterruptionDefinition> Interrupted { get; init; }
}

internal sealed class ActivityInterruptionDefinition
{
    public required string Reason { get; init; }
    public required ActivityOutcomeDefinition Outcome { get; init; }
}

internal sealed class ActivityOutcomeDefinition
{
    public required IReadOnlyList<ActivityLineDefinition> Lines { get; init; }
    public required string TransitionPolicy { get; init; }
}

internal sealed class ActivityContent
{
    internal const string BundledCatalog = "Activities.hub.hub-arc-paperwork.json";
    internal const string BundledSchema = "Activities.activity-definition.schema.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false
    };
    private static readonly Regex IdPattern = new(
        @"\A[a-z0-9]+(?:[._-][a-z0-9]+)*\z",
        RegexOptions.CultureInvariant);
    private static readonly Regex RawArcPattern = new(
        @"\bARC\b",
        RegexOptions.CultureInvariant);
    private static readonly Regex FirstPersonPattern = new(
        @"\b(?:I|I'm|I'd|I'll|I've|my|me|mine)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex ForbiddenSystemWord = new(
        @"\b(?:event|tick|roll|status|loot table|success|HP|health\s+x/y|ETA|round report|resolved|variable|numbers|committed|scoring rules|raw value)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex SlotPattern = new(
        @"\{([A-Za-z]+)\}",
        RegexOptions.CultureInvariant);
    private static readonly string[] Traits =
        ["Brawler", "Cautious", "Gadgeteer", "Hoarder"];
    private static readonly string[] GearNeeds =
        ["any", "pending-repair", "pending-purchase", "missing-shield", "worn-weapon", "carried-supplies"];
    private static readonly HashSet<string> HubPlaces = new(StringComparer.Ordinal)
    {
        "coupon-barons",
        "field-depot-counter",
        "gate-queue",
        "gear-weirdos",
        "handler-certification-office",
        "hatch-outpost",
        "hydroponic-arguments",
        "last-call-canteen",
        "medbay",
        "oopsall-claims-window",
        "pawn-desk",
        "rumor-board",
        "stitch-it-aid-window",
        "water-ration-desk"
    };
    private static readonly HashSet<string> MapIds = new(StringComparer.Ordinal)
    {
        "desperanza-surface-route-v1"
    };
    private static readonly HashSet<string> ZoneIds = new(StringComparer.Ordinal)
    {
        "damp_battlegrounds",
        "arc_ruins",
        "stella"
    };
    private static readonly HashSet<string> LocationIds = new(StringComparer.Ordinal)
    {
        "entry_tunnel",
        "market",
        "salvage_yard",
        "service_depot",
        "extraction_platform"
    };
    private static readonly HashSet<string> AllowedDeadlineKinds = new(StringComparer.Ordinal)
    {
        "current-activity",
        "preparation-errand",
        "world-deadline",
        "extraction-vehicle",
        "robot-round-set",
        "medical-wing-recovery"
    };
    private static readonly HashSet<string> AllowedEffectGuards = new(StringComparer.Ordinal)
    {
        "active-owner",
        "current-context",
        "not-terminal",
        "sufficient-credits",
        "trader-stock-available",
        "item-owned",
        "existing-settlement-open",
        "handler-present"
    };
    private static readonly IReadOnlyDictionary<string, string> EffectPolicies =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["damage"] = "existing-hazard-damage",
            ["heal"] = "existing-medical-consumption",
            ["loot"] = "existing-world-opportunity",
            ["creditsSpend"] = "existing-autonomous-trader-sale",
            ["purchase"] = "existing-autonomous-trader-purchase",
            ["signalHook"] = "existing-handler-signal-hook",
            ["none"] = "none"
        };
    private static readonly HashSet<string> FeatureOffTransitionPolicies = new(StringComparer.Ordinal)
    {
        "presentation-only-complete",
        "none"
    };
    private static readonly HashSet<string> TransitionPolicies = new(StringComparer.Ordinal)
    {
        "presentation-only-complete",
        "existing-economy-commit",
        "existing-extraction-settlement",
        "existing-ko-settlement",
        "medical-recovery-complete",
        "none"
    };
    private static readonly HashSet<string> NamedEightLineActivities = new(StringComparer.Ordinal)
    {
        "hub-medbay-patch-up",
        "hub-trader-haggling",
        "hub-gate-queue"
    };

    private readonly Dictionary<string, ActivityDefinition> activitiesById;

    internal bool GameplayEffectsEnabled { get; }
    internal string ContentVersion { get; }
    internal IReadOnlyList<ActivityDefinition> Activities { get; }

    private ActivityContent(
        ActivityContentDocument document,
        bool gameplayEffectsEnabled)
    {
        GameplayEffectsEnabled = gameplayEffectsEnabled;
        ContentVersion = document.ContentVersion;
        Activities = Array.AsReadOnly(document.Activities.ToArray());
        activitiesById = Activities.ToDictionary(activity => activity.Id, StringComparer.Ordinal);
    }

    internal static ActivityContent LoadBundled(bool gameplayEffectsEnabled = false)
    {
        using var schema = OpenBundled(BundledSchema);
        _ = JsonDocument.Parse(schema);
        using var catalog = OpenBundled(BundledCatalog);
        return Read(catalog, BundledCatalog, gameplayEffectsEnabled);
    }

    internal static Stream OpenBundled(string fileName)
    {
        var expectedEnd = $"AFKRaiders.Server.Content.{fileName}";
        var name = typeof(ActivityContent).Assembly.GetManifestResourceNames()
            .SingleOrDefault(candidate =>
                string.Equals(candidate, expectedEnd, StringComparison.Ordinal));
        return name is null
            ? throw new InvalidDataException(
                $"Bundled activity resource '{fileName}' is missing. Rebuild and redeploy the server.")
            : typeof(ActivityContent).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidDataException(
                    $"Bundled activity resource '{fileName}' could not be opened.");
    }

    internal static ActivityContent Read(
        Stream stream,
        string source,
        bool gameplayEffectsEnabled = false)
    {
        ActivityContentDocument document;
        try
        {
            document = JsonSerializer.Deserialize<ActivityContentDocument>(stream, Options)
                ?? throw new InvalidDataException($"{source}: Activity catalog cannot be null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"{source}: {exception.Message}", exception);
        }

        Validate(document, source, gameplayEffectsEnabled);
        return new ActivityContent(document, gameplayEffectsEnabled);
    }

    internal ActivityDefinition? Find(string activityId) =>
        activitiesById.GetValueOrDefault(activityId);

    private static void Validate(
        ActivityContentDocument document,
        string source,
        bool gameplayEffectsEnabled)
    {
        Require(document.SchemaVersion == 1, source,
            "Unsupported schemaVersion; expected 1.");
        Require(!string.IsNullOrWhiteSpace(document.ContentVersion)
            && Regex.IsMatch(document.ContentVersion, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z",
                RegexOptions.CultureInvariant), source,
            "contentVersion must be a lowercase hyphenated ID.");
        Require(document.Activities is { Count: > 0 }, source,
            "activities must be a nonempty array.");

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalizedLines = new HashSet<string>(StringComparer.Ordinal);
        foreach (var activity in document.Activities)
        {
            Require(activity is not null, source,
                "activities cannot contain null.");
            ValidateId(activity.Id, "activity", ids, source);
            Require(!string.IsNullOrWhiteSpace(activity.DisplayName)
                && activity.DisplayName.Length is >= 4 and <= 36
                && !ContainsControl(activity.DisplayName), source,
                $"Activity '{activity.Id}' displayName must be 4-36 single-line characters.");
            Require(activity.Weight is >= 1 and <= 1000, source,
                $"Activity '{activity.Id}' weight must be 1-1000.");
            Require(activity.CooldownTicks is >= 0 and <= 10000, source,
                $"Activity '{activity.Id}' cooldownTicks must be 0-10000.");

            ValidateContext(activity, source);
            ValidateEligibility(activity, source);
            ValidateDuration(activity, source);
            Require(activity.Stages is { Count: >= 1 and <= 8 }, source,
                $"Activity '{activity.Id}' requires 1-8 stages.");

            var expectedFrom = 0;
            var effectCeilings = new Dictionary<string, long>(StringComparer.Ordinal);
            var minimumLines = NamedEightLineActivities.Contains(activity.Id)
                ? 8
                : 5;
            foreach (var stage in activity.Stages)
            {
                Require(stage is not null, source,
                    $"Activity '{activity.Id}' stages cannot contain null.");
                ValidateId(stage.Id, $"stage in '{activity.Id}'", ids, source);
                Require(!string.IsNullOrWhiteSpace(stage.Caption)
                    && stage.Caption.Length is >= 4 and <= 52
                    && !ContainsControl(stage.Caption), source,
                    $"Stage '{stage.Id}' caption must be 4-52 single-line characters.");
                Require(stage.ProgressFromPermille == expectedFrom
                    && stage.ProgressFromPermille < stage.ProgressToPermille, source,
                    $"Stage '{stage.Id}' progress span must be ordered and contiguous.");
                expectedFrom = stage.ProgressToPermille;
                Require(stage.Lines is { Count: > 0 }, source,
                    $"Stage '{stage.Id}' lines cannot be null or empty.");
                Require(stage.Lines.Count >= minimumLines, source,
                    $"Stage '{stage.Id}' requires at least {minimumLines} lines.");
                ValidateLines(activity, $"stage '{stage.Id}'", stage.Lines, ids,
                    normalizedLines, source);
                Require(stage.Effects is not null, source,
                    $"Stage '{stage.Id}' effects cannot be null.");
                foreach (var effect in stage.Effects)
                    ValidateEffect(
                        activity,
                        stage,
                        effect,
                        ids,
                        effectCeilings,
                        source,
                        gameplayEffectsEnabled);
            }
            Require(expectedFrom == 1000, source,
                $"Activity '{activity.Id}' stages must end at progress 1000.");

            ValidateOutcome(activity, "completed", activity.Outcomes?.Completed,
                ids, normalizedLines, source, gameplayEffectsEnabled, minimumLines);
            Require(activity.Outcomes is not null
                && activity.Outcomes.Interrupted is { Count: > 0 }, source,
                $"Activity '{activity.Id}' requires interrupted outcomes.");
            var interruptionReasons = new HashSet<string>(StringComparer.Ordinal);
            foreach (var interruption in activity.Outcomes.Interrupted)
            {
                Require(interruption is not null
                    && interruption.Reason is "raid-admission" or "deadline"
                        or "the-courtesy-flash" or "knocked-out"
                        or "robot-encounter" or "revive" or "invalidated"
                    && interruptionReasons.Add(interruption.Reason), source,
                    $"Activity '{activity.Id}' has an invalid or duplicate interruption reason.");
                ValidateOutcome(activity, $"interrupted '{interruption.Reason}'",
                    interruption.Outcome, ids, normalizedLines, source,
                    gameplayEffectsEnabled, minimumLines);
            }

            ValidateFeatureOffCadence(activity, source);
        }

        ValidateFallbacks(document.Activities, source);
    }

    private static void ValidateContext(ActivityDefinition activity, string source)
    {
        var context = activity.Context;
        Require(context is not null, source,
            $"Activity '{activity.Id}' requires context.");
        switch (context.Kind)
        {
            case "HUB":
                Require(context.HubPlaceId is not null
                    && HubPlaces.Contains(context.HubPlaceId)
                    && context.MapId is null
                    && context.ZoneIds is null
                    && context.LocationIds is null
                    && context.Subphase is null, source,
                    $"Activity '{activity.Id}' has invalid HUB context references.");
                break;
            case "RAID":
                Require(context.HubPlaceId is null
                    && context.Subphase is null
                    && context.MapId is not null
                    && MapIds.Contains(context.MapId)
                    && context.ZoneIds is { Count: > 0 }
                    && context.ZoneIds.All(ZoneIds.Contains)
                    && context.LocationIds is { Count: > 0 }
                    && context.LocationIds.All(LocationIds.Contains), source,
                    $"Activity '{activity.Id}' has invalid RAID context references.");
                Require(context.ZoneIds!.Distinct(StringComparer.Ordinal).Count() == context.ZoneIds.Count
                    && context.LocationIds!.Distinct(StringComparer.Ordinal).Count() == context.LocationIds.Count,
                    source, $"Activity '{activity.Id}' has duplicate zone or location tags.");
                break;
            case "EXTRACTING":
            case "KNOCKED_OUT":
                Require(context.HubPlaceId is null
                    && context.MapId is null
                    && context.ZoneIds is null
                    && context.LocationIds is null
                    && context.Subphase is not null
                    && (context.Kind != "EXTRACTING" || context.Subphase is "platform" or "tube")
                    && (context.Kind != "KNOCKED_OUT" || context.Subphase is "carried" or "medical-wing"),
                    source, $"Activity '{activity.Id}' has invalid {context.Kind} context.");
                break;
            default:
                Require(false, source,
                    $"Activity '{activity.Id}' has unsupported context '{context.Kind}'.");
                break;
        }
    }

    private static void ValidateEligibility(ActivityDefinition activity, string source)
    {
        var eligibility = activity.Eligibility;
        Require(eligibility is not null, source,
            $"Activity '{activity.Id}' requires eligibility.");
        Require(OrderedNullableRange(eligibility.MinConditionPermille, eligibility.MaxConditionPermille, 0, 1000),
            source, $"Activity '{activity.Id}' has an invalid Condition band.");
        Require(OrderedNullableRange(eligibility.MinCredits, eligibility.MaxCredits, 0, int.MaxValue),
            source, $"Activity '{activity.Id}' has an invalid Credits band.");
        Require(OrderedNullableRange(eligibility.DeadlineStageMin, eligibility.DeadlineStageMax, 0, 3),
            source, $"Activity '{activity.Id}' has an invalid deadline stage band.");
        if (eligibility.Traits is not null)
        {
            Require(eligibility.Traits.Count > 0
                && eligibility.Traits.All(Traits.Contains)
                && eligibility.Traits.Distinct(StringComparer.Ordinal).Count() == eligibility.Traits.Count,
                source, $"Activity '{activity.Id}' has invalid traits.");
        }
        if (eligibility.GearNeeds is not null)
        {
            Require(eligibility.GearNeeds.Count > 0
                && eligibility.GearNeeds.All(GearNeeds.Contains)
                && eligibility.GearNeeds.Distinct(StringComparer.Ordinal).Count() == eligibility.GearNeeds.Count,
                source, $"Activity '{activity.Id}' has invalid gearNeeds.");
        }
    }

    private static void ValidateDuration(ActivityDefinition activity, string source)
    {
        var duration = activity.Duration;
        Require(duration is not null, source,
            $"Activity '{activity.Id}' requires duration.");
        switch (duration.Mode)
        {
            case "ticks":
                Require(duration.Deadline is null
                    && duration.TickSeconds is >= 5 and <= 600
                    && duration.MinTicks is >= 1
                    && duration.MaxTicks.HasValue
                    && duration.MaxTicks.Value >= duration.MinTicks!.Value, source,
                    $"Activity '{activity.Id}' has an invalid tick duration.");
                break;
            case "server-owned":
                Require(duration.TickSeconds is null
                    && duration.MinTicks is null
                    && duration.MaxTicks is null
                    && duration.Deadline is not null
                    && AllowedDeadlineKinds.Contains(duration.Deadline), source,
                    $"Activity '{activity.Id}' has an invalid server-owned duration.");
                break;
            default:
                Require(false, source,
                    $"Activity '{activity.Id}' has unsupported duration mode '{duration.Mode}'.");
                break;
        }

        if (activity.Context.Kind == "EXTRACTING" && activity.Context.Subphase == "tube")
        {
            Require(duration.Mode == "ticks"
                && duration.TickSeconds is not null
                && duration.MinTicks is not null
                && duration.MaxTicks is not null
                && duration.TickSeconds.Value * duration.MinTicks.Value == 60
                && duration.TickSeconds.Value * duration.MaxTicks.Value == 60, source,
                $"Tube activity '{activity.Id}' must be exactly 60 seconds.");
        }
    }

    private static void ValidateLines(
        ActivityDefinition activity,
        string scope,
        IReadOnlyList<ActivityLineDefinition>? lines,
        HashSet<string> ids,
        HashSet<string> normalizedLines,
        string source)
    {
        Require(lines is not null && lines.Count > 0, source,
            $"Activity '{activity.Id}' {scope} lines cannot be null or empty.");
        foreach (var line in lines)
        {
            Require(line is not null, source,
                $"Activity '{activity.Id}' {scope} lines cannot contain null.");
            ValidateId(line.Id, $"line in '{activity.Id}'", ids, source);
            ValidateId(line.Family, $"line family '{line.Id}'", null, source);
            Require(line.Weight is >= 1 and <= 1000, source,
                $"Line '{line.Id}' weight must be 1-1000.");
            Require(line.Tags is not null
                && line.Tags.All(tag => IdPattern.IsMatch(tag) && !tag.Contains('_', StringComparison.Ordinal))
                && line.Tags.Distinct(StringComparer.Ordinal).Count() == line.Tags.Count, source,
                $"Line '{line.Id}' has invalid tags.");
            ValidateText(activity, line, scope, normalizedLines, source);
        }
    }

    private static void ValidateText(
        ActivityDefinition activity,
        ActivityLineDefinition line,
        string scope,
        HashSet<string> normalizedLines,
        string source)
    {
        Require(!string.IsNullOrWhiteSpace(line.Text)
            && line.Text.Length is >= 8 and <= 180
            && !ContainsControl(line.Text), source,
            $"Line '{line.Id}' must be 8-180 single-line characters.");
        Require(!RawArcPattern.IsMatch(line.Text), source,
            $"Line '{line.Id}' contains raw ARC; use A.R.C.");
        Require(FirstPersonPattern.IsMatch(line.Text), source,
            $"Line '{line.Id}' must use first-person Raider voice.");
        Require(!ForbiddenSystemWord.IsMatch(line.Text), source,
            $"Line '{line.Id}' contains forbidden system wording.");
        var withoutArc = line.Text.Replace("A.R.C.", "ARC", StringComparison.Ordinal);
        Require(Regex.Matches(withoutArc, @"[.!?](?:\s|$)").Count is >= 1 and <= 2, source,
            $"Line '{line.Id}' must contain one or two sentences.");
        Require(line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 25, source,
            $"Line '{line.Id}' exceeds 25 words.");
        Require(normalizedLines.Add(Normalize(line.Text)), source,
            $"Line '{line.Id}' duplicates normalized text in the catalog.");

        var usedSlots = SlotPattern.Matches(line.Text)
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
        var remainder = SlotPattern.Replace(line.Text, "");
        Require(!remainder.Contains('{') && !remainder.Contains('}'), source,
            $"Line '{line.Id}' contains malformed slots.");
        Require(usedSlots.All(slot => slot is "zoneName" or "locationName"), source,
            $"Line '{line.Id}' contains an unknown slot.");
        Require(usedSlots.Count == 0 || activity.Context.Kind == "RAID", source,
            $"Line '{line.Id}' cannot use RAID slots in {activity.Context.Kind} content.");
        if (usedSlots.Contains("zoneName"))
            Require(activity.Context.ZoneIds is not null, source,
                $"Line '{line.Id}' requires zoneName context.");
        if (usedSlots.Contains("locationName"))
            Require(activity.Context.LocationIds is not null, source,
                $"Line '{line.Id}' requires locationName context.");
    }

    private static void ValidateEffect(
        ActivityDefinition activity,
        ActivityStageDefinition stage,
        ActivityEffectDefinition effect,
        HashSet<string> ids,
        IDictionary<string, long> effectCeilings,
        string source,
        bool gameplayEffectsEnabled)
    {
        Require(effect is not null, source,
            $"Stage '{stage.Id}' effects cannot contain null.");
        ValidateId(effect.Id, $"effect in '{stage.Id}'", ids, source);
        Require(EffectPolicies.TryGetValue(effect.Kind, out var expectedPolicy)
            && effect.ServerPolicy == expectedPolicy, source,
            $"Effect '{effect.Id}' has an invalid kind/serverPolicy pair.");
        Require(effect.ChancePermille is >= 0 and <= 1000, source,
            $"Effect '{effect.Id}' chancePermille must be 0-1000.");
        Require(effect.Guards is not null
            && effect.Guards.All(AllowedEffectGuards.Contains)
            && effect.Guards.Distinct(StringComparer.Ordinal).Count() == effect.Guards.Count, source,
            $"Effect '{effect.Id}' has invalid guards.");
        ValidateEffectContext(activity, effect, source);
        if (effect.MagnitudeBand is { } magnitude)
        {
            Require(magnitude.Min >= 0 && magnitude.Max >= magnitude.Min, source,
                $"Effect '{effect.Id}' has an inverted magnitude band.");
            var perTickMaximum = effect.Kind switch
            {
                "damage" => 5,
                "heal" => 5,
                "loot" => 1,
                "creditsSpend" => 5,
                "purchase" => 1,
                "signalHook" => 1,
                _ => 0
            };
            Require(magnitude.Max <= perTickMaximum, source,
                $"Effect '{effect.Id}' exceeds the {effect.Kind} per-tick ceiling.");
            effectCeilings.TryGetValue(effect.Kind, out var current);
            effectCeilings[effect.Kind] = checked(current + magnitude.Max);
        }
        if (effect.AtTick is { } tick)
        {
            Require(tick >= 1
                && (activity.Duration.Mode != "ticks"
                    || tick <= activity.Duration.MaxTicks), source,
                $"Effect '{effect.Id}' atTick exceeds the activity duration.");
        }
        if (effect.Kind == "none")
        {
            Require(effect.ChancePermille == 0
                && effect.MagnitudeBand is null
                && effect.AtTick is null, source,
                $"None effect '{effect.Id}' cannot request a roll, magnitude or tick.");
        }
        Require(gameplayEffectsEnabled || effect.Kind == "none", source,
            $"Effect '{effect.Id}' is effect-bearing while the GAMEPLAY gate is off.");
        if (effectCeilings.TryGetValue(effect.Kind, out var activityMagnitude))
        {
            var activityMaximum = effect.Kind switch
            {
                "damage" => 10,
                "heal" => 10,
                "loot" => 2,
                "creditsSpend" => 10,
                "purchase" => 1,
                "signalHook" => 1,
                _ => 0
            };
            Require(activityMagnitude <= activityMaximum, source,
                $"Activity '{activity.Id}' exceeds the {effect.Kind} per-activity ceiling.");
        }
    }

    private static void ValidateEffectContext(
        ActivityDefinition activity,
        ActivityEffectDefinition effect,
        string source)
    {
        var allowed = effect.Kind switch
        {
            "damage" => activity.Context.Kind == "RAID"
                || activity.Context.Kind == "EXTRACTING"
                    && activity.Context.Subphase == "platform",
            "heal" => activity.Context.Kind is "HUB" or "RAID"
                || activity.Context.Kind == "EXTRACTING"
                    && activity.Context.Subphase == "platform",
            "loot" => activity.Context.Kind == "RAID",
            "creditsSpend" or "purchase" => activity.Context.Kind == "HUB",
            "signalHook" => activity.Context.Kind is "HUB" or "RAID"
                || activity.Context.Kind == "EXTRACTING"
                    && activity.Context.Subphase == "platform",
            "none" => true,
            _ => false
        };
        Require(allowed, source,
            $"Effect '{effect.Id}' kind '{effect.Kind}' is incompatible with "
            + $"{activity.Context.Kind}/{activity.Context.Subphase ?? activity.Context.HubPlaceId}.");
    }

    private static void ValidateOutcome(
        ActivityDefinition activity,
        string outcomeName,
        ActivityOutcomeDefinition? outcome,
        HashSet<string> ids,
        HashSet<string> normalizedLines,
        string source,
        bool gameplayEffectsEnabled,
        int minimumLines)
    {
        Require(outcome is not null && outcome.Lines is { Count: > 0 }, source,
            $"Activity '{activity.Id}' {outcomeName} outcome requires lines.");
        Require(outcome.Lines.Count >= minimumLines, source,
            $"Activity '{activity.Id}' {outcomeName} outcome requires at least {minimumLines} lines.");
        ValidateLines(activity, $"{outcomeName} outcome", outcome.Lines,
            ids, normalizedLines, source);
        Require(TransitionPolicies.Contains(outcome.TransitionPolicy), source,
            $"Activity '{activity.Id}' {outcomeName} has an unsupported transitionPolicy.");
        Require(gameplayEffectsEnabled
            || FeatureOffTransitionPolicies.Contains(outcome.TransitionPolicy), source,
            $"Activity '{activity.Id}' {outcomeName} has an effect transition while the GAMEPLAY gate is off.");
    }

    private static void ValidateFeatureOffCadence(ActivityDefinition activity, string source)
    {
        if (activity.Context.Kind != "HUB"
            || activity.Duration.Mode != "ticks"
            || activity.Duration.TickSeconds is not { } tickSeconds
            || activity.Duration.MaxTicks is not { } maxTicks
            || tickSeconds * maxTicks > 120)
            return;

        var effects = activity.Stages.Sum(stage =>
            stage.Effects.Count(effect => effect.Kind != "none"));
        Require(effects <= 1, source,
            $"Hub activity '{activity.Id}' is at most two minutes and declares more than one effect.");
    }

    private static void ValidateFallbacks(
        IReadOnlyList<ActivityDefinition> activities,
        string source)
    {
        foreach (var group in activities
            .SelectMany(activity => ContextKeys(activity).Select(key => (Key: key, activity)))
            .GroupBy(pair => pair.Key, StringComparer.Ordinal))
        {
            Require(group.Count(pair => pair.activity.IsFallback) == 1, source,
                $"Context '{group.Key}' requires exactly one fallback activity.");
        }
    }

    private static IEnumerable<string> ContextKeys(ActivityDefinition activity)
    {
        var context = activity.Context;
        switch (context.Kind)
        {
            case "HUB":
                yield return $"HUB:{context.HubPlaceId}";
                yield break;
            case "EXTRACTING":
            case "KNOCKED_OUT":
                yield return $"{context.Kind}:{context.Subphase}";
                yield break;
            case "RAID":
                foreach (var zone in context.ZoneIds!)
                foreach (var location in context.LocationIds!)
                    yield return $"RAID:{context.MapId}:{zone}:{location}";
                yield break;
            default:
                throw new InvalidOperationException(
                    $"Validated activity '{activity.Id}' has an unsupported context.");
        }
    }

    private static bool OrderedNullableRange(int? minimum, int? maximum, int floor, int ceiling) =>
        (minimum is null || minimum >= floor && minimum <= ceiling)
        && (maximum is null || maximum >= floor && maximum <= ceiling)
        && (minimum is null || maximum is null || minimum <= maximum);

    private static void ValidateId(
        string? value,
        string scope,
        HashSet<string>? uniqueIds,
        string source)
    {
        Require(!string.IsNullOrWhiteSpace(value)
            && value.Length <= 96
            && IdPattern.IsMatch(value), source,
            $"{scope} has an invalid ID '{value}'.");
        if (uniqueIds is not null)
            Require(uniqueIds.Add(value), source,
                $"{scope} has duplicate ID '{value}'.");
    }

    private static string Normalize(string value) =>
        Regex.Replace(value.Normalize(NormalizationForm.FormKC).Trim(), @"\s+", " ")
            .ToLowerInvariant();

    private static bool ContainsControl(string value) => value.Any(char.IsControl);

    private static void Require(
        [DoesNotReturnIf(false)] bool condition,
        string source,
        string message)
    {
        if (!condition)
            throw new InvalidDataException($"{source}: {message}");
    }
}

internal sealed record ActivitySelectionHistoryEntry(string Text, string Family);

internal sealed record ActivitySelectionRequest(
    string Key,
    string ContextKind,
    string? HubPlaceId = null,
    string? MapId = null,
    string? ZoneId = null,
    string? LocationId = null,
    string? Subphase = null,
    string? PrimaryTrait = null,
    int? ConditionPermille = null,
    int? Credits = null,
    int? DeadlineStage = null,
    IReadOnlyList<string>? GearNeeds = null,
    IReadOnlyList<string>? CooledDownActivityIds = null,
    int? RemainingSeconds = null,
    IReadOnlyList<ActivitySelectionHistoryEntry>? RecentLines = null,
    IReadOnlyList<string>? RecentActivityFamilies = null,
    string? StageId = null);

internal sealed record ActivitySelectionResult(
    ActivityDefinition Activity,
    ActivityStageDefinition Stage,
    ActivityLineDefinition Line);

internal sealed class ActivitySelector
{
    private readonly bool enabled;
    private readonly ActivityContent content;

    internal ActivitySelector(ActivityContent content, bool enabled = false)
    {
        this.content = content;
        this.enabled = enabled;
    }

    internal string ContentVersion => content.ContentVersion;

    internal ActivitySelectionResult? TrySelect(ActivitySelectionRequest request)
    {
        if (!enabled || string.IsNullOrWhiteSpace(request.Key))
            return null;

        var inContext = content.Activities.Where(activity =>
            ContextMatches(activity.Context, request)).ToArray();
        var eligible = inContext.Where(activity =>
            EligibilityMatches(activity.Eligibility, request)
            && DurationFits(activity.Duration, request.RemainingSeconds)
            && !(request.CooledDownActivityIds ?? []).Contains(activity.Id, StringComparer.Ordinal))
            .ToArray();
        if (request.StageId is { } requestedStageId)
        {
            eligible = eligible.Where(activity =>
                activity.Stages.Any(stage => stage.Id == requestedStageId)).ToArray();
        }
        var normal = eligible.Where(activity => !activity.IsFallback).ToArray();
        var candidates = normal;
        if (candidates.Length == 0)
            candidates = eligible.Where(activity => activity.IsFallback).ToArray();
        if (candidates.Length == 0)
            return null;

        var activity = WeightedPick(candidates, candidate => candidate.Weight,
            $"activity-v1:{request.Key}:activity");
        var stage = request.StageId is null
            ? activity.Stages[0]
            : activity.Stages.SingleOrDefault(candidate => candidate.Id == request.StageId);
        if (stage is null)
            return null;

        var line = SelectLine(stage.Lines, request.RecentLines ?? [],
            request.RecentActivityFamilies ?? [],
            $"activity-v1:{request.Key}:line:{stage.Id}");
        return new ActivitySelectionResult(activity, stage, line);
    }

    internal static ActivityLineDefinition SelectLine(
        IReadOnlyList<ActivityLineDefinition> lines,
        IReadOnlyList<ActivitySelectionHistoryEntry> recent,
        IReadOnlyList<string> recentActivityFamilies,
        string key)
    {
        if (lines.Count == 0)
            throw new ArgumentException("Activity line selection requires at least one line.", nameof(lines));

        var lastThirty = recent.Take(30).ToArray();
        var lastFiveFamilies = recentActivityFamilies.Take(5)
            .ToHashSet(StringComparer.Ordinal);
        var recentTexts = lastThirty
            .Select(entry => Normalize(entry.Text))
            .ToHashSet(StringComparer.Ordinal);
        var eligible = lines.Where(line =>
            !recentTexts.Contains(Normalize(line.Text))
            && !lastFiveFamilies.Contains(line.Family)).ToArray();

        if (eligible.Length > 0)
            return WeightedPick(eligible, line => line.Weight, key);

        var familyHistory = recentActivityFamilies.Take(5).ToArray();
        var maxAge = lines.Max(line => RecencyAge(line, lastThirty, familyHistory));
        var leastRecent = lines.Where(line =>
            RecencyAge(line, lastThirty, familyHistory) == maxAge).ToArray();
        return WeightedPick(leastRecent, line => line.Weight, key);
    }

    internal static double PresentationRoll(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        var value = BinaryPrimitives.ReadUInt64LittleEndian(hash);
        return value / ((double)ulong.MaxValue + 1);
    }

    private static bool ContextMatches(
        ActivityContextDefinition context,
        ActivitySelectionRequest request)
    {
        if (!string.Equals(context.Kind, request.ContextKind, StringComparison.Ordinal))
            return false;
        return context.Kind switch
        {
            "HUB" => context.HubPlaceId == request.HubPlaceId,
            "RAID" => context.MapId == request.MapId
                && request.ZoneId is not null
                && context.ZoneIds!.Contains(request.ZoneId, StringComparer.Ordinal)
                && request.LocationId is not null
                && context.LocationIds!.Contains(request.LocationId, StringComparer.Ordinal),
            "EXTRACTING" or "KNOCKED_OUT" => context.Subphase == request.Subphase,
            _ => false
        };
    }

    private static bool EligibilityMatches(
        ActivityEligibilityDefinition eligibility,
        ActivitySelectionRequest request)
    {
        if (eligibility.Traits is { Count: > 0 }
            && (request.PrimaryTrait is null
                || !eligibility.Traits.Contains(request.PrimaryTrait, StringComparer.Ordinal)))
            return false;
        if (eligibility.GearNeeds is { Count: > 0 }
            && !eligibility.GearNeeds.Contains("any", StringComparer.Ordinal)
            && (request.GearNeeds is null
                || !eligibility.GearNeeds.Any(request.GearNeeds.Contains)))
            return false;
        if (!InRange(request.ConditionPermille,
                eligibility.MinConditionPermille, eligibility.MaxConditionPermille)
            || !InRange(request.Credits, eligibility.MinCredits, eligibility.MaxCredits)
            || !InRange(request.DeadlineStage,
                eligibility.DeadlineStageMin, eligibility.DeadlineStageMax))
            return false;
        return true;
    }

    private static bool DurationFits(
        ActivityDurationDefinition duration,
        int? remainingSeconds)
    {
        if (remainingSeconds is null || duration.Mode == "server-owned")
            return true;
        return duration.TickSeconds is { } tickSeconds
            && duration.MinTicks is { } minTicks
            && (long)tickSeconds * minTicks <= remainingSeconds.Value;
    }

    private static bool InRange(int? value, int? minimum, int? maximum) =>
        minimum is null && maximum is null
        || value is not null
            && (minimum is null || value >= minimum)
            && (maximum is null || value <= maximum);

    private static T WeightedPick<T>(
        IReadOnlyList<T> candidates,
        Func<T, int> weight,
        string key)
    {
        var total = candidates.Sum(weight);
        if (total <= 0)
            throw new InvalidOperationException("Selection requires a positive total weight.");
        var target = PresentationRoll(key) * total;
        foreach (var candidate in candidates)
        {
            if (target < weight(candidate))
                return candidate;
            target -= weight(candidate);
        }
        return candidates[^1];
    }

    private static int RecencyAge(
        ActivityLineDefinition line,
        IReadOnlyList<ActivitySelectionHistoryEntry> recent,
        IReadOnlyList<string> recentActivityFamilies)
    {
        var entries = recent.ToArray();
        var textAge = 30;
        for (var index = 0; index < entries.Length; index++)
        {
            if (string.Equals(
                    Normalize(entries[index].Text),
                    Normalize(line.Text),
                    StringComparison.Ordinal))
            {
                textAge = index;
                break;
            }
        }
        var familyAge = 5;
        for (var index = 0; index < recentActivityFamilies.Count; index++)
        {
            if (string.Equals(
                    recentActivityFamilies[index],
                    line.Family,
                    StringComparison.Ordinal))
            {
                familyAge = index;
                break;
            }
        }
        return Math.Min(textAge, familyAge);
    }

    private static string Normalize(string value) =>
        Regex.Replace(value.Normalize(NormalizationForm.FormKC).Trim(), @"\s+", " ")
            .ToLowerInvariant();
}
