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
        "PreparationVisitRecoveredAsIs",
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
        "PreparationVisitRecoveredAsIs", "PreparationWeaponPurchase", "RaidAdmission",
        "RaidWorldClosed", "ReturnedHome", "ShieldLost", "StashOverflow",
        "WeaponLiquidated", "WeaponLost"
    ];

    internal static DiaryEventTier Raid(
        RaidEventView evt,
        bool meaningfulPersonality,
        bool isNewLocation,
        bool outcomeHasResult)
    {
        if (evt.Kind == "ItemAllocated")
            return DiaryEventTier.Diary;
        if (evt.Kind == "PersonalityChanged")
            return meaningfulPersonality ? DiaryEventTier.Diary : DiaryEventTier.Thread;
        if (evt.Kind == "Arrived")
            return DiaryEventTier.Thread;
        if (evt.Kind == "Extracted")
            return DiaryEventTier.Details;
        if (evt.Kind == "FoundWeapon")
            return DiaryEventTier.Diary;
        if (evt.Kind is "SearchCompleted" or "EncounterResolved")
            return outcomeHasResult ? DiaryEventTier.Diary : DiaryEventTier.Thread;
        if (evt.Kind is "AreaActivityStarted" or "Travel" or "Search")
            return DiaryEventTier.Diary;
        if (RaidDiary.Contains(evt.Kind))
            return DiaryEventTier.Diary;
        if (RaidDetails.Contains(evt.Kind))
            return DiaryEventTier.Details;
        return DiaryEventTier.Thread;
    }

    internal static DiaryEventTier Hub(string kind)
    {
        if (kind is "WeaponLost" or "ShieldLost")
            return DiaryEventTier.Thread;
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
