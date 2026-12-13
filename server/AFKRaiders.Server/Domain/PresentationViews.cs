namespace AFKRaiders.Server.Domain;

public sealed record NowView(
    string Phase,
    string Sentence,
    int ProgressPermille,
    string ProgressKind,
    DateTimeOffset? EndsAt = null,
    DateTimeOffset? StartedAt = null,
    NowEncounterView? Encounter = null);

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

    internal static bool IsCoPresent(PlayerView owner, PlayerView candidate) =>
        candidate.PlayerId != owner.PlayerId &&
        candidate.Location == owner.Location &&
        !IsTransitActivity(owner.Activity) &&
        !IsTransitActivity(candidate.Activity) &&
        owner.Activity is not ("Extracted" or "KnockedOut") &&
        candidate.Activity is not ("Extracted" or "KnockedOut");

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
                "Preparing" or "Ready" => "Pod ride",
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
