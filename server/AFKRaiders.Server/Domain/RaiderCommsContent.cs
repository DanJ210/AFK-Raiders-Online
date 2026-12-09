using AFKRaiders.Server.Content;

namespace AFKRaiders.Server.Domain;

// Activity-scoped adaptations of AFK-original ambient/search/flavor content.
public static class RaiderCommsContent
{
    public static string PoolKey(string kind, string? activity) => kind switch
    {
        "AreaActivityStarted" or "AreaActivityCompleted" or "AreaDiary" => $"{kind}:{activity}",
        "RobotRound" or "RobotCombatStarted" or "RobotParticipantJoined" => "Robot",
        "ExtractionStarted" or "Extracted" => "Exit",
        "Travel" or "Search" or "ItemAllocated" or "ConsumableUsed" or "WorldCondition" => kind,
        "Arrived" => "voice.arrival",
        "Departure" or "DutyAdmission" => "voice.admission",
        "PackingStarted" or "PackingCompleted" => "voice.packing",
        "ExtractionDecision" => "voice.exit-decision",
        "SharedExtractionCalled" or "ExtractionVehicleArrived" or "ExtractionJoined" => "voice.shared-exit",
        "RobotDefeated" or "RobotEscaped" => "voice.robot-aftermath",
        _ => "General"
    };

    public static IReadOnlyList<string> ResidenceTasks(string activity, string location) => activity switch
    {
        "Surveying" => NarrationContent.Default.Pool("tasks.surveying"),
        "Checking" => NarrationContent.Default.Pool("tasks.checking"),
        _ when location == "Market" => NarrationContent.Default.Pool("tasks.market"),
        _ => NarrationContent.Default.Pool("tasks.general")
    };

    public static IReadOnlyList<string> EligibleLines(string kind, string? activity, string? primaryTrait = null)
    {
        // Reuse approved lines only; these subsets make no new outcome/actor claims.
        var reuse = kind switch
        {
            "Arrived" => NarrationContent.Default.Pool("voice.arrival"),
            "Departure" or "DutyAdmission" => NarrationContent.Default.Pool("voice.admission"),
            "ReturnedHome" => NarrationContent.Default.Pool("voice.returned-home"),
            "PackingStarted" or "PackingCompleted" => NarrationContent.Default.Pool("voice.packing"),
            "ExtractionDecision" => NarrationContent.Default.Pool("voice.exit-decision"),
            "SharedExtractionCalled" or "ExtractionVehicleArrived" or "ExtractionJoined" =>
                NarrationContent.Default.Pool("voice.shared-exit"),
            "RobotDefeated" or "RobotEscaped" => NarrationContent.Default.Pool("voice.robot-aftermath"),
            _ => null
        };
        if (reuse is not null) return reuse;
        IReadOnlyList<string> lines = (kind, activity) switch
        {
            ("AreaDiary", "Surveying") =>
                NarrationContent.Default.Pool("voice.diary-surveying"),
            ("AreaDiary", "Checking") =>
                NarrationContent.Default.Pool("voice.diary-checking"),
            ("AreaDiary", _) =>
                NarrationContent.Default.Pool("voice.diary-general"),
            ("ConsumableUsed", _) =>
                NarrationContent.Default.Pool("voice.consumable"),
            ("WorldCondition", _) =>
                NarrationContent.Default.Pool("voice.condition"),
            ("AreaActivityStarted", "Surveying") =>
                NarrationContent.Default.Pool("voice.start-surveying"),
            ("AreaActivityStarted", "Checking") =>
                NarrationContent.Default.Pool("voice.start-checking"),
            ("AreaActivityStarted", "Rummaging") =>
                NarrationContent.Default.Pool("voice.start-rummaging"),
            ("AreaActivityCompleted", "Surveying") =>
                NarrationContent.Default.Pool("voice.complete-surveying"),
            ("AreaActivityCompleted", "Checking") =>
                NarrationContent.Default.Pool("voice.complete-checking"),
            ("AreaActivityCompleted", "Rummaging") =>
                NarrationContent.Default.Pool("voice.complete-rummaging"),
            ("Travel", _) =>
                NarrationContent.Default.Pool("voice.travel"),
            ("Search", _) =>
                NarrationContent.Default.Pool("voice.search"),
            ("ItemAllocated", _) =>
                NarrationContent.Default.Pool("voice.allocation"),
            ("RobotRound" or "RobotCombatStarted" or "RobotParticipantJoined", _) =>
                NarrationContent.Default.Pool("voice.robot"),
            ("ExtractionStarted" or "Extracted", _) =>
                NarrationContent.Default.Pool("voice.exit"),
            _ when primaryTrait == "Hoarder" =>
                NarrationContent.Default.Pool("voice.hoarder"),
            _ when primaryTrait == "Brawler" =>
                NarrationContent.Default.Pool("voice.brawler"),
            _ when primaryTrait == "Gadgeteer" =>
                NarrationContent.Default.Pool("voice.gadgeteer"),
            _ =>
                NarrationContent.Default.Pool("voice.general")
        };
        return lines;
    }

    public static string Line(string kind, string? activity, long sequence, string? primaryTrait = null, bool rotate = false)
    {
        var lines = EligibleLines(kind, activity, primaryTrait);
        return lines[rotate ? (int)((ulong)sequence % (ulong)lines.Count) : PickIndex(sequence, lines.Count)];
    }

    public static string HandlerLine(string action, long sequence) => action switch
    {
        "Calm" => PoolLine("voice.handler-calm", sequence),
        "Pressure" => PoolLine("voice.handler-pressure", sequence),
        "ReadyUp" => PoolLine("voice.handler-ready-up", sequence),
        "CallExtract" => PoolLine("voice.handler-call-extract", sequence),
        "DepartExtraction" => PoolLine("voice.handler-depart", sequence),
        "Spend" => PoolLine("voice.handler-spend", sequence),
        "Save" => PoolLine("voice.handler-save", sequence),
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown Handler action.")
    };

    public static string SettlementLine(string outcome, long sequence) => outcome switch
    {
        "Extracted" => PoolLine("settlement.extracted", sequence),
        "KnockedOut" => PoolLine("settlement.knocked-out", sequence),
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown settlement outcome.")
    };

    private static string PoolLine(string poolId, long sequence)
    {
        var lines = NarrationContent.Default.Pool(poolId);
        return lines[PickIndex(sequence, lines.Count)];
    }

    public static string StyleHint(string activity, long sequence = 0)
    {
        IReadOnlyList<string> themes = activity switch
        {
            "Hub" or "AtHome" => NarrationContent.Default.Pool("style.hub"),
            "Checking" => NarrationContent.Default.Pool("style.checking"),
            "Surveying" => NarrationContent.Default.Pool("style.surveying"),
            "Rummaging" => NarrationContent.Default.Pool("style.rummaging"),
            "Search" or "Searching" => NarrationContent.Default.Pool("style.search"),
            "RobotRound" or "Fighting" or "FightingRobot" => NarrationContent.Default.Pool("style.robot"),
            "ExtractionStarted" or "Extracting" => NarrationContent.Default.Pool("style.exit"),
            _ => NarrationContent.Default.Pool("style.general")
        };
        return themes[PickIndex(sequence, themes.Count)];
    }

    private static int PickIndex(long sequence, int count)
    {
        var mixed = unchecked((ulong)sequence * 11400714819323198485UL);
        return (int)((mixed ^ (mixed >> 32)) % (uint)count);
    }
}
