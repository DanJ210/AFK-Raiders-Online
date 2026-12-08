namespace AFKRaiders.Server.Domain;

internal enum DiaryEventTier
{
    Diary,
    Thread,
    Details
}

internal static class DiaryEventRouting
{
    private static readonly HashSet<string> RaidDiary = new(StringComparer.Ordinal)
    {
        "RobotCombatStarted",
        "RobotDefeated",
        "RobotEscaped",
        "EncounterResolved",
        "ConsumableUsed",
        "Downed",
        "KnockedOut",
        "HiddenPocketSalvaged",
        "HiddenPocketEmpty",
        "ExtractionStarted",
        "Extracted",
        "DeadlineExpired",
        "FoundWeapon"
    };

    private static readonly HashSet<string> RaidDetails = new(StringComparer.Ordinal)
    {
        "Deployment",
        "DutyAdmission",
        "Resilience",
        "RaidWorldClosed"
    };

    private static readonly HashSet<string> HubDiary = new(StringComparer.Ordinal)
    {
        "DutyEnabled",
        "DutyPaused",
        "HandlerReadyUp",
        "RaidAdmission",
        "ReturnedHome",
        "KnockedOutReturn",
        "WeaponLost",
        "ShieldLost",
        "StashOverflow",
        "FoundWeapon",
        "HandlerSupportAction",
        "HiddenPocketDesignated"
    };

    private static readonly HashSet<string> HubDetails = new(StringComparer.Ordinal)
    {
        "ItemAppraisal",
        "RaidWorldClosed"
    };

    internal static readonly string[] RaidKinds =
    [
        "ActivityInterrupted", "AreaActivityCompleted", "AreaActivityStarted", "AreaDiary",
        "Arrived", "ConditionImpact", "ConsumableUsed", "CrossedPaths", "DeadlineExpired",
        "Departure", "Deployment", "Downed", "DutyAdmission", "EncounterResolved",
        "ExtractionDecision", "ExtractionJoined", "ExtractionStarted",
        "ExtractionVehicleArrived", "Extracted", "FoundWeapon", "HandlerAction",
        "HazardWarning", "HiddenPocketEmpty", "HiddenPocketSalvaged", "ItemAllocated",
        "KnockedOut", "OpportunityExhausted", "PackingCompleted", "PackingStarted",
        "PersonalityChanged", "RecoveryCompleted", "RecoveryStarted", "Resilience",
        "RobotCombatStarted", "RobotDefeated", "RobotDefeatCargoResolved", "RobotEscaped",
        "RobotParticipantJoined", "RobotRound", "Search", "SearchCompleted",
        "SharedExtractionCalled", "ShieldAbsorbed", "Travel", "UnmitigatedDamage",
        "WorldCondition"
    ];

    internal static readonly string[] HubKinds =
    [
        "DutyEnabled", "DutyPaused", "HandlerReadyUp", "HandlerSupportAction",
        "HiddenPocketDesignated", "FoundWeapon", "HubActivity", "HubActivityInterrupted", "HubReady",
        "HubVisitStarted", "ItemAppraisal", "KnockedOutReturn", "PreparationPurchaseSubstitute",
        "PreparationPurchaseUnavailable", "PreparationReady", "PreparationRecover",
        "PreparationRepair", "PreparationRest", "PreparationSale", "PreparationShieldPurchase",
        "PreparationShieldRepair", "PreparationShieldUnaffordable", "PreparationSuppliesStaged",
        "PreparationSupplyPurchase", "PreparationWeaponEquipped", "PreparationWeaponFallback",
        "PreparationWeaponPurchase", "RaidAdmission", "RaidWorldClosed", "ReturnedHome",
        "ShieldLost", "StashOverflow", "WeaponLiquidated", "WeaponLost"
    ];

    internal static DiaryEventTier Raid(
        RaidEventView evt,
        bool meaningfulPersonality,
        bool isNewLocation,
        bool searchHasLoot)
    {
        if (evt.Kind == "ItemAllocated")
        {
            var rareOrFunnyCargo = (evt.ItemValue ?? 0) >= 150;
            var robotCargo = evt.ThreadId?.StartsWith("robot:", StringComparison.Ordinal) == true;
            return rareOrFunnyCargo || robotCargo ? DiaryEventTier.Diary : DiaryEventTier.Thread;
        }
        if (evt.Kind == "PersonalityChanged")
            return meaningfulPersonality ? DiaryEventTier.Diary : DiaryEventTier.Thread;
        if (evt.Kind == "Arrived")
            return isNewLocation ? DiaryEventTier.Diary : DiaryEventTier.Thread;
        if (evt.Kind == "SearchCompleted")
            return searchHasLoot ? DiaryEventTier.Diary : DiaryEventTier.Thread;
        if (RaidDiary.Contains(evt.Kind))
            return DiaryEventTier.Diary;
        if (RaidDetails.Contains(evt.Kind))
            return DiaryEventTier.Details;
        return DiaryEventTier.Thread;
    }

    internal static DiaryEventTier Hub(string kind)
    {
        if (HubDiary.Contains(kind))
            return DiaryEventTier.Diary;
        if (HubDetails.Contains(kind))
            return DiaryEventTier.Details;
        return DiaryEventTier.Thread;
    }

    internal static bool IsSpecialDiaryEvent(string kind) =>
        kind is "ConsumableUsed" or "ItemAllocated" or "FoundWeapon" or
            "HiddenPocketSalvaged";
}
