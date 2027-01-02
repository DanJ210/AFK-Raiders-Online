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
        "ExtractionAttemptFailed",
        "LifeDecision",
        "DeadlineExpired",
        "DeadlineStage",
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
        "HubActivityInterrupted",
        "HubVisitServiceCharge",
        "ItemAppraisal",
        "PreparationVisitRecoveredAsIs",
        "RaidWorldClosed"
    };

    internal static readonly string[] RaidKinds =
    [
        "ActivityInterrupted", "AreaActivityCompleted", "AreaActivityStarted", "AreaDiary",
        "Arrived", "ConditionImpact", "ConsumableUsed", "CrossedPaths", "DeadlineExpired",
        "DeadlineStage", "Departure", "Deployment", "Downed", "DutyAdmission", "EncounterResolved",
        "ExtractionAttemptFailed", "ExtractionDecision", "ExtractionJoined", "ExtractionStarted",
        "ExtractionVehicleArrived", "Extracted", "FoundWeapon", "HandlerAction",
        "HazardWarning", "HiddenPocketEmpty", "HiddenPocketSalvaged", "ItemAllocated",
        "KnockedOut", "LifeDecision", "OpportunityExhausted", "PackingCompleted", "PackingStarted",
        "PersonalityChanged", "RecoveryCompleted", "RecoveryStarted", "Resilience",
        "RobotCombatStarted", "RobotDefeated", "RobotDefeatCargoResolved", "RobotEscaped",
        "RobotParticipantJoined", "RobotRound", "Search", "SearchCompleted",
        "SharedExtractionCalled", "ShieldAbsorbed", "Travel", "UnmitigatedDamage",
        "WorldCondition"
    ];

    internal static readonly string[] HubKinds =
    [
        "ActivityStarted", "ActivityCompleted", "ActivityInterrupted",
        "DutyEnabled", "DutyPaused", "HandlerReadyUp", "HandlerSupportAction",
        "HiddenPocketDesignated", "FoundWeapon", "HubActivity", "HubActivityCompleted",
        "HubActivityInterrupted", "HubReady", "HubVisitServiceCharge", "HubVisitStarted",
        "ItemAppraisal", "KnockedOutReturn", "PreparationPurchaseSubstitute",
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
        if (evt.LifeStream && evt.Kind == "Search")
            return DiaryEventTier.Details;
        if (evt.LifeStream &&
            evt.Kind == "ActivityInterrupted" &&
            evt.ChoiceOrOutcomeToken == "search_here")
            return DiaryEventTier.Diary;
        if (evt.LifeStream &&
            evt.Kind == "ItemAllocated" &&
            evt.OpportunityId is not null)
            return DiaryEventTier.Details;
        if (evt.LifeStream && evt.Kind is
            "HazardWarning" or "ConditionImpact" or "ShieldAbsorbed" or
            "UnmitigatedDamage")
            return DiaryEventTier.Diary;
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
            return outcomeHasResult ||
                evt.LifeStream && evt.ChoiceOrOutcomeToken == "search_here"
                ? DiaryEventTier.Diary
                : DiaryEventTier.Thread;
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
        if (kind is "ActivityStarted" or "ActivityCompleted" or "ActivityInterrupted")
            return DiaryEventTier.Diary;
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

    internal static EventPresentationView Presentation(
        string kind,
        string channel,
        int participantCount)
    {
        var scope = kind == "QuietCap"
            ? "Presentation"
            : participantCount > 1 ||
              kind is "CrossedPaths" or "SharedExtractionCalled" or
                  "ExtractionJoined" or "RobotDefeatCargoResolved"
                ? "Shared"
                : participantCount == 1
                    ? "Owner"
                    : "World";
        var eventClass = kind switch
        {
            "AreaDiary" or "HubActivity" or "QuietCap" => "Ambient",
            "SearchCompleted" or "EncounterResolved" or "ItemAllocated" or
                "FoundWeapon" or "RobotDefeated" or "RobotEscaped" or
                "RobotDefeatCargoResolved" or "ConditionImpact" or
                "ShieldAbsorbed" or "UnmitigatedDamage" or "ConsumableUsed" or
                "Downed" or "KnockedOut" or "HiddenPocketEmpty" or
                "HiddenPocketSalvaged" or "Extracted" or "DeadlineExpired" or
                "ReturnedHome" or "KnockedOutReturn" or "StashOverflow" or
                "WeaponLost" or "ShieldLost" or "WeaponLiquidated" or
                "OpportunityExhausted" or "ExtractionAttemptFailed" =>
                "Outcome",
            "CrossedPaths" or "RobotParticipantJoined" or
                "SharedExtractionCalled" or "ExtractionJoined" =>
                "SharedEvent",
            "LifeDecision" =>
                "Activity",
            "ActivityStarted" or "ActivityCompleted" or "ActivityInterrupted" or
                "AreaActivityStarted" or "AreaActivityCompleted" or
                "Travel" or "Arrived" or "Search" or "RecoveryStarted" or
                "RecoveryCompleted" or "PackingStarted" or "PackingCompleted" or
                "RobotCombatStarted" or "RobotRound" or "HazardWarning" or
                "ExtractionDecision" or "ExtractionStarted" or
                "ExtractionVehicleArrived" or "Deployment" or "DutyAdmission" or
                "RaidAdmission" or "HubReady" or "HubActivityCompleted" or
                "HubActivityInterrupted" or "HubVisitServiceCharge" or "HubVisitStarted" or
                "PreparationReady" or "PreparationRecover" or "PreparationRest" or
                "PreparationRepair" or "PreparationSale" or
                "PreparationShieldPurchase" or "PreparationShieldRepair" or
                "PreparationShieldUnaffordable" or "PreparationSuppliesStaged" or
                "PreparationSupplyPurchase" or "PreparationWeaponEquipped" or
                "PreparationWeaponFallback" or "PreparationWeaponPurchase" or
                "PreparationPurchaseSubstitute" or "PreparationPurchaseUnavailable" or
                "WorldCondition" or "Departure" or "DeadlineStage" =>
                "Activity",
            _ => "Details"
        };
        var diarySummaryAllowed =
            RaidDiary.Contains(kind) ||
            HubDiary.Contains(kind) ||
            kind is "ItemAllocated" or "LifeDecision" or "Search" or "Travel" or
                "AreaActivityStarted" or "AreaDiary" or "WorldCondition" or
                "ActivityStarted" or "ActivityCompleted" or "ActivityInterrupted" or
                "DutyEnabled" or "DutyPaused" or "PreparationReady" or
                "HandlerSupportAction";
        return new(
            eventClass,
            scope,
            diarySummaryAllowed && !channel.Equals("Details", StringComparison.Ordinal));
    }
}
