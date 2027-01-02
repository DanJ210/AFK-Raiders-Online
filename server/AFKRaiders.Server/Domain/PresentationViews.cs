using System.Text.Json.Serialization;

namespace AFKRaiders.Server.Domain;

public sealed record NowView(
    string Phase,
    string Sentence,
    int ProgressPermille,
    string ProgressKind,
    DateTimeOffset? EndsAt = null,
    DateTimeOffset? StartedAt = null,
    NowEncounterView? Encounter = null,
    ActivityView? Activity = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    RaidCurrentActionView? RaidCurrentAction = null);

public sealed record RaidCurrentActionView(
    string Map,
    string Zone,
    string Location,
    string Action,
    string Participants,
    string CourtesyFlashStage);

public sealed record ActivityView(
    string Header,
    string StageCaption,
    string ContextLabel,
    int ProgressPermille,
    int StageIndex,
    int StageCount,
    DateTimeOffset StartedAt,
    DateTimeOffset EndsAt);

public sealed record NowEncounterView(
    string RobotName,
    int RobotConditionPermille,
    int RaiderConditionPermille,
    int? ShieldChargePermille);

public sealed record LoadoutSupplyView(string Name, int Count);

public sealed record LoadoutView(
    string? ShieldName,
    int? ChargePermille,
    int? ShieldConditionPermille,
    string WeaponName,
    int WeaponConditionPermille,
    IReadOnlyList<LoadoutSupplyView> Supplies);

public sealed record ActionAvailabilityView(
    string Action,
    bool Available,
    string ReasonCode,
    string ReasonText,
    int Cost);

public sealed record DiaryDisplayView(string Category, string Emphasis);
public sealed record EventPresentationView(
    string EventClass,
    string Scope,
    bool DiarySummaryAllowed);

public sealed record CombatReceiptParticipantView(
    string DisplayName,
    string Contribution);

public sealed record CombatReceiptView(
    string RobotName,
    IReadOnlyList<string> AttackNames,
    int Rounds,
    int RobotHealthStart,
    int RobotHealthEnd,
    int ConditionStart,
    int ConditionEnd,
    int ShieldStart,
    int ShieldEnd,
    string Outcome,
    string LootDropped,
    IReadOnlyList<CombatReceiptParticipantView> OtherParticipants);

public sealed record RaidThreadSummaryView(
    IReadOnlyList<string> ZonesVisited,
    int Fights,
    int RunIns,
    int LootCount,
    string CurrentStage);

public sealed record RaidResultView(
    string Outcome,
    int? CreditsDelta,
    int SecuredCount,
    IReadOnlyList<string> Highlights,
    IReadOnlyList<string> Wear,
    string? FunnyLineId,
    string? FunnyLine);

internal static class PlayerPresentation
{
    internal static string Callsign(string displayName)
    {
        var start = displayName.IndexOf('"');
        var end = start >= 0
            ? displayName.IndexOf('"', start + 1)
            : -1;
        if (end > start)
        {
            var candidate = displayName[(start + 1)..end];
            if (candidate.Length is > 0 and <= 24
                && candidate.All(character =>
                    char.IsLetterOrDigit(character)
                    || character is ' ' or '-' or '\'' or '.'))
                return candidate;
        }
        if (displayName.StartsWith("Desperanza Raider ", StringComparison.Ordinal)
            && displayName["Desperanza Raider ".Length..].All(char.IsAsciiDigit))
            return $"Raider {displayName["Desperanza Raider ".Length..]}";
        return "Raider";
    }

    internal static bool IsTransitActivity(string activity) =>
        activity is "Preparing" or "Traveling";

    internal static bool IsCoPresent(
        PlayerView owner,
        PlayerView candidate,
        IReadOnlyCollection<string>? activeExtractionParticipantIds = null)
    {
        if (candidate.PlayerId == owner.PlayerId ||
            candidate.Location != owner.Location)
            return false;

        if (owner.Location == "Extraction Platform")
            return activeExtractionParticipantIds is not null &&
                activeExtractionParticipantIds.Contains(owner.PlayerId, StringComparer.Ordinal) &&
                activeExtractionParticipantIds.Contains(candidate.PlayerId, StringComparer.Ordinal);

        return !IsTransitActivity(owner.Activity) &&
            !IsTransitActivity(candidate.Activity) &&
            owner.Activity is not ("Extracted" or "KnockedOut") &&
            candidate.Activity is not ("Extracted" or "KnockedOut");
    }

    internal static string RaidPhase(PlayerView player, ActivityThreadView? thread) =>
        thread?.Kind switch
        {
            "Travel" when player.Location == "Entry Tunnel" => "Pod ride",
            "Travel" => "Travel",
            "Search" => "Search",
            "AreaActivity" => "Area activity",
            "Packing" => "Packing",
            "Recovery" => "Recovery",
            "Extraction" => "Extraction",
            "Survival" => player.Activity == "Downed" ? "Recovery" : "Settled",
            _ => player.Activity switch
            {
                "Preparing" => "Pod ride",
                "Ready" => player.Location == "Entry Tunnel"
                    ? "Pod ride"
                    : "Raid activity",
                "Traveling" => player.Location == "Entry Tunnel" ? "Pod ride" : "Travel",
                "Surveying" or "Checking" or "Rummaging" => "Area activity",
                "CallingExtraction" or "WaitingForVehicle" or
                    "WaitingToDepart" or "Extracting" => "Extraction",
                "Downed" => "Recovery",
                "KnockedOut" or "Extracted" => "Settled",
                _ => "Raid activity"
            }
        };

    internal static DiaryDisplayView DiaryDisplay(string kind, int? itemValue = null) => kind switch
    {
        "ReturnedHome" or "KnockedOutReturn" or "RaidWorldClosed" =>
            new("settlement", "special"),
        "KnockedOut" or "Downed" => new("knockedout", "strong"),
        "Extracted" or "ExtractionStarted" or "ExtractionVehicleArrived" or
            "ExtractionJoined" or "SharedExtractionCalled" =>
            new("extraction", "strong"),
        "LifeDecision" => new("routine", "strong"),
        "HandlerSupportAction" or "HandlerReadyUp" or "HiddenPocketDesignated" =>
            new("handler", "normal"),
        "ItemAllocated" or "FoundWeapon" or "SearchCompleted" or "EncounterResolved" =>
            itemValue >= 150 ? new("rare", "special") : new("loot", "strong"),
        "RobotCombatStarted" or "RobotDefeated" or "RobotEscaped" or "RobotParticipantJoined" or
            "HazardWarning" or "ConditionImpact" or "UnmitigatedDamage" or
            "ShieldLost" or "WeaponLost" or "DeadlineExpired" =>
            new("danger", "strong"),
        "DeadlineStage" => new("danger", "normal"),
        _ => new("routine", "normal")
    };

    internal static string DiaryFilterBucket(
        string kind,
        string channel,
        string? raidId,
        string? threadId) =>
        channel.Equals("Handler", StringComparison.OrdinalIgnoreCase) ||
        kind is "HandlerAction" or "HandlerSupportAction" or "HandlerReadyUp" or
            "DutyEnabled" or "DutyPaused" or "HiddenPocketDesignated" or "ItemAppraisal"
            ? "handler"
            : kind is "ItemAllocated" or "FoundWeapon" or "SearchCompleted" or
              "EncounterResolved"
                ? "loot"
                : threadId?.StartsWith("robot:", StringComparison.Ordinal) == true ||
                  kind.StartsWith("Robot", StringComparison.Ordinal) ||
                  kind == "CrossedPaths"
                    ? "fights"
                    : kind is "ReturnedHome" or "KnockedOutReturn" or
                        "RaidWorldClosed" or "RaidAdmission" or "DutyAdmission" or
                        "Deployment" or "Departure" or "Travel" or "Arrived" or
                        "DeadlineStage" or "DeadlineExpired" or "ExtractionDecision" or
                        "ExtractionJoined" or "ExtractionStarted" or
                        "ExtractionVehicleArrived" or "Extracted" or
                        "SharedExtractionCalled" or "KnockedOut" or
                        "WeaponLost" or "ShieldLost" or "StashOverflow"
                        ? "raids"
                        : channel.Equals("Hub", StringComparison.OrdinalIgnoreCase) ||
                          raidId is null
                            ? "hub"
                            : "raids";

    internal static string CombatContribution(
        int damageDealt,
        int damageTaken,
        int highestDamageTaken,
        int highestDamageTakenCount) =>
        damageTaken == highestDamageTaken &&
        highestDamageTaken > 0 &&
        highestDamageTakenCount == 1
            ? "took most of the hits"
            : damageDealt > 0 || damageTaken > 0
                ? "helped"
                : "mostly watched";

    internal static string ConditionWord(int permille) => permille switch
    {
        <= 0 => "Broken, still owned",
        < 210 => "One bad afternoon away",
        < 410 => "Audibly concerned",
        < 610 => "Held together by optimism",
        < 810 => "Mostly present",
        _ => "Suspiciously sound"
    };
}
