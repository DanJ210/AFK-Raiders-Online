using System.Text.RegularExpressions;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

// Read-only model of the C5 document's explicit gates, not a runtime selector.
internal sealed class CandidateAudit
{
    private readonly Candidate[] candidates;
    private readonly HashSet<string> privateEligible = new(StringComparer.Ordinal);
    private readonly HashSet<string> sharedEligible = new(StringComparer.Ordinal);
    private readonly HashSet<string> priority;

    internal static IReadOnlyDictionary<string, string> EventPathMembership { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ActivityInterrupted"] = "PrivateOnly",
            ["AreaActivityCompleted"] = "PrivateOnly",
            ["AreaActivityStarted"] = "PrivateOnly",
            ["AreaDiary"] = "PrivateOnly",
            ["Arrived"] = "PrivateOnly",
            ["ConditionImpact"] = "PrivateOrShared",
            ["ConsumableUsed"] = "PrivateOnly",
            ["CrossedPaths"] = "SharedOnly",
            ["DeadlineExpired"] = "PrivateOnly",
            ["Departure"] = "PrivateOnly",
            ["Deployment"] = "PrivateOnly",
            ["Downed"] = "PrivateOnly",
            ["DutyAdmission"] = "PrivateOnly",
            ["EncounterResolved"] = "PrivateOrShared",
            ["Extracted"] = "PrivateOnly",
            ["ExtractionDecision"] = "PrivateOnly",
            ["ExtractionJoined"] = "PrivateOrShared",
            ["ExtractionStarted"] = "PrivateOnly",
            ["ExtractionVehicleArrived"] = "PrivateOrShared",
            ["HandlerAction"] = "PrivateOnly",
            ["HazardWarning"] = "PrivateOrShared",
            ["HiddenPocketEmpty"] = "PrivateOnly",
            ["HiddenPocketSalvaged"] = "PrivateOnly",
            ["ItemAllocated"] = "PrivateOnly",
            ["KnockedOut"] = "PrivateOnly",
            ["OpportunityExhausted"] = "PrivateOnly",
            ["PackingCompleted"] = "PrivateOnly",
            ["PackingStarted"] = "PrivateOnly",
            ["PersonalityChanged"] = "PrivateOnly",
            ["RecoveryCompleted"] = "PrivateOnly",
            ["RecoveryStarted"] = "PrivateOnly",
            ["Resilience"] = "PrivateOnly",
            ["RobotCombatStarted"] = "PrivateOnly",
            ["RobotDefeatCargoResolved"] = "PrivateOrShared",
            ["RobotDefeated"] = "PrivateOrShared",
            ["RobotEscaped"] = "PrivateOrShared",
            ["RobotParticipantJoined"] = "PrivateOrShared",
            ["RobotRound"] = "PrivateOrShared",
            ["Search"] = "PrivateOnly",
            ["SearchCompleted"] = "PrivateOrShared",
            ["SharedExtractionCalled"] = "PrivateOrShared",
            ["ShieldAbsorbed"] = "PrivateOnly",
            ["Travel"] = "PrivateOnly",
            ["UnmitigatedDamage"] = "PrivateOnly",
            ["WorldCondition"] = "PrivateOnly"
        };

    private static readonly IReadOnlyDictionary<string, string[]> FamilyKinds =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["AD"] = ["DutyAdmission", "Departure", "Deployment"],
            ["AI"] = ["ActivityInterrupted"],
            ["AR"] = ["Arrived"],
            ["DL"] = ["DeadlineExpired"],
            ["DN"] = ["Downed"],
            ["EL"] = ["ExtractionDecision"],
            ["ES"] = ["ExtractionDecision"],
            ["HE"] = ["HiddenPocketEmpty"],
            ["HI"] = ["ConditionImpact"],
            ["HS"] = ["HiddenPocketSalvaged"],
            ["HW"] = ["HazardWarning"],
            ["KO"] = ["KnockedOut"],
            ["PC"] = ["PersonalityChanged"],
            ["PF"] = ["PackingCompleted"],
            ["PS"] = ["PackingStarted"],
            ["RC"] = ["RobotDefeatCargoResolved"],
            ["RD"] = ["RobotDefeated"],
            ["RS"] = ["Resilience"],
            ["RV"] = ["RecoveryStarted", "RecoveryCompleted"],
            ["RX"] = ["RobotEscaped"],
            ["SH"] = ["ShieldAbsorbed"],
            ["SI"] = ["ItemAllocated"],
            ["SN"] = ["SearchCompleted"],
            ["SX"] = ["OpportunityExhausted"],
            ["UD"] = ["UnmitigatedDamage"]
        };

    internal CandidateAudit(string path)
    {
        var text = File.ReadAllText(path);
        candidates = text.Split('\n')
            .Select(line => line.Trim().Trim('|').Split('|').Select(cell => cell.Trim()).ToArray())
            .Where(cells => cells.Length == 10 && Regex.IsMatch(cells[0], @"\A[A-Z]{2}-[BCGH]-\d{2}\z"))
            .Select(cells => new Candidate(cells[0], cells[2], cells[3], cells[4], cells[7])).ToArray();
        var section = text.Split("### REVIEW THESE FIRST", StringSplitOptions.None)[1]
            .Split("### Needs human read:", StringSplitOptions.None)[0];
        section = section[section.IndexOf("1. RS-C-03", StringComparison.Ordinal)..];
        priority = Regex.Matches(section, @"\b[A-Z]{2}-[BCGH]-\d{2}\b")
            .Select(match => match.Value).ToHashSet(StringComparer.Ordinal);
        if (candidates.Length != 624 || candidates.Select(c => c.Id).Distinct().Count() != 624 ||
            priority.Count != 152 || priority.Except(candidates.Select(c => c.Id)).Any() ||
            EventPathMembership.Count != 45)
            throw new InvalidDataException("C5 candidate or priority list count changed; inspect the document before measuring.");
        foreach (var candidate in candidates)
        {
            var declared = Regex.Matches(candidate.Slots, @"\{[A-Za-z]+\}").Select(m => m.Value).ToHashSet();
            var used = Regex.Matches(candidate.Text, @"\{[A-Za-z]+\}").Select(m => m.Value).ToHashSet();
            if (!declared.SetEquals(used) || candidate.Shape is not ("J" or "M" or "O"))
                throw new InvalidDataException($"Invalid C5 row {candidate.Id}.");
        }
        SelfCheck();
    }

    private void SelfCheck()
    {
        var at = DateTimeOffset.Parse("2026-11-08T00:00:00Z");
        void Check(string id, RaidEvent evt, string speakerId, bool expected)
        {
            var candidate = candidates.Single(c => c.Id == id);
            var actual = Matches(candidate, evt, speakerId, DiarySlotExtractor.Extract(evt, speakerId));
            if (actual != expected) throw new InvalidOperationException($"Candidate gate self-check failed: {id}.");
        }
        var pc = new RaidEvent(1, at, "PersonalityChanged", ["one"], Location: "Market",
            Reason: "Staying deeper", OriginalText: "Staying deeper: Greed 1 -> 2; Mood 0 -> 0; resilience 0.");
        Check("PC-B-01", pc, "one", true);
        Check("PC-B-07", pc, "one", false);
        Check("PC-B-03", pc, "one", false);
        var shield = pc with { Kind = "ShieldAbsorbed", OriginalText = "Shield lost 0 charge, 0 HP got through. Raider called that 'a learning invoice.'" };
        Check("SH-B-03", shield, "one", false);
        Check("SH-B-03", shield with { OriginalText = "Shield lost 2 charge, 0 HP got through. Raider called that 'a learning invoice.'" }, "one", true);
        var warning = pc with { Kind = "HazardWarning", Reason = "light_fog",
            OriginalText = "Light Fog: exposed footing at Market. Impact in 10s; 12 raw damage before resilience/shields." };
        Check("HW-B-01", warning, "one", true);
        Check("HW-B-05", warning, "one", false);
        var robot = pc with { Kind = "RobotEscaped", OriginalText = "Anxietick overran all fighters. The Service Depot opportunity is lost for this raid." };
        Check("RX-B-01", robot, "one", false);
        Check("RX-B-01", robot with { OriginalText = "Anxietick escapes after 3 rounds. The Service Depot opportunity is lost for this raid." }, "one", true);
        var shared = pc with { Kind = "SearchCompleted", Reason = null,
            ParticipantIds = ["one", "two"],
            OriginalText = "Staycation locker search complete. Mira recovered Single Sock.",
            Awards = [new ItemAwardView("sock-1", "Single Sock", "one", "Mira")] };
        Check("SI-B-01", shared, "one", false);
        Check("SI-B-03", shared, "one", false);
        var allocated = new RaidEvent(2, at, "ItemAllocated", ["one"], Location: "Market",
            ItemName: "Single Sock", ItemValue: 12,
            OriginalText: "Mira recovered Single Sock (+12 value). Securing cargo with industrial tape.");
        Check("SI-B-01", allocated, "one", true);
        Check("SI-B-02", allocated, "one", true);
        Check("SI-B-02", allocated with { ItemName = "Lost Diary Page",
            OriginalText = "Mira recovered Lost Diary Page (+12 value). Securing cargo with industrial tape." }, "one", false);
        Check("SI-B-01", allocated, "other", false);
        Check("SI-B-01", allocated with { ParticipantIds = ["one", "two"] }, "one", false);
        Check("SX-B-01", pc with { Kind = "OpportunityExhausted", OpportunityId = "market-locker" }, "one", false);
    }

    internal void Observe(string trait, RaidEvent evt, string speakerId, DiarySlots slots)
    {
        var traitCode = trait switch
        {
            "Brawler" => 'B', "Cautious" => 'C', "Gadgeteer" => 'G', "Hoarder" => 'H',
            _ => throw new InvalidOperationException($"Unknown trait: {trait}")
        };
        if (!evt.ParticipantIds.Contains(speakerId, StringComparer.Ordinal))
            throw new InvalidOperationException("Candidate audit speaker must be an actual event participant.");
        var eligible = evt.ParticipantIds.Count == 1 ? privateEligible
            : evt.ParticipantIds.Count > 1 ? sharedEligible
            : null;
        if (eligible is null) return;
        foreach (var candidate in candidates.Where(c => c.Trait == traitCode && !eligible.Contains(c.Id)))
            if (Matches(candidate, evt, speakerId, slots)) eligible.Add(candidate.Id);
    }

    internal object Report()
    {
        var allEligible = privateEligible.Union(sharedEligible).ToHashSet(StringComparer.Ordinal);
        var never = candidates.Select(c => c.Id).Where(id => !allEligible.Contains(id)).Order().ToArray();
        var privatePriority = priority.Intersect(privateEligible).Order().ToArray();
        var sharedPriority = priority.Intersect(sharedEligible).Order().ToArray();
        var privateOnlyPriority = privatePriority.Except(sharedPriority).Order().ToArray();
        var sharedOnlyPriority = sharedPriority.Except(privatePriority).Order().ToArray();
        var bothPriority = privatePriority.Intersect(sharedPriority).Order().ToArray();
        var familyPaths = candidates.GroupBy(candidate => candidate.Family)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new
            {
                Family = group.Key,
                Candidates = group.Count(),
                Priority = group.Count(candidate => priority.Contains(candidate.Id)),
                Path = FamilyPath(group.Key)
            }).ToArray();
        var priorityPathMembership = new
        {
            PrivateOnly = priority.Where(id => FamilyPath(id[..2]) == "PrivateOnly").Order().ToArray(),
            PrivateOrShared = priority.Where(id => FamilyPath(id[..2]) == "PrivateOrShared").Order().ToArray(),
            SharedOnly = priority.Where(id => FamilyPath(id[..2]) == "SharedOnly").Order().ToArray()
        };
        return new
        {
            Candidates = candidates.Length,
            Eligible = allEligible.Count,
            EligibleOnPrivatePath = privateEligible.Count,
            EligibleOnSharedPath = sharedEligible.Count,
            NeverEligible = never,
            PriorityCandidates = priority.Count,
            PriorityEligible = allEligible.Count(priority.Contains),
            PriorityPrivatePathObserved = privatePriority,
            PrioritySharedPathObserved = sharedPriority,
            PriorityPrivatePathOnly = privateOnlyPriority,
            PrioritySharedPathOnly = sharedOnlyPriority,
            PriorityBothPaths = bothPriority,
            PriorityNeverEligible = never.Where(priority.Contains).ToArray(),
            PrioritySharedHypothetical = sharedPriority,
            PriorityPathMembership = priorityPathMembership,
            FamilyPathMembership = familyPaths,
            Notice = "Private-path matches are review candidates, not approvals. Shared-path matches are audit-only hypotheses: the current event receives one shared narration and no per-recipient projection."
        };
    }

    private static string FamilyPath(string family)
    {
        if (!FamilyKinds.TryGetValue(family, out var kinds))
            throw new InvalidDataException($"Unknown C5 family {family}");
        var memberships = kinds.Select(kind => EventPathMembership.TryGetValue(kind, out var path)
            ? path
            : throw new InvalidDataException($"Unknown emitted event kind {kind}")).Distinct(StringComparer.Ordinal).ToArray();
        if (memberships.Length == 1) return memberships[0];
        if (memberships.Contains("PrivateOrShared", StringComparer.Ordinal)) return "PrivateOrShared";
        return "SharedOnly";
    }

    private static bool Matches(Candidate c, RaidEvent evt, string speakerId, DiarySlots slots)
    {
        if (!KindMatches(c.Family, evt.Kind) || !SlotsAvailable(c.Slots, slots) ||
            !evt.ParticipantIds.Contains(speakerId, StringComparer.Ordinal)) return false;
        var text = evt.OriginalText;
        if (text is null) return false;

        if (c.Family is not ("AD" or "HS") && slots.Location is null &&
            c.Family is not ("UD" or "RS")) return false;
        switch (c.Family)
        {
            case "AI":
                return slots.Location is not null && slots.Activity is not null;
            case "PC":
                if (evt.Reason is null || slots.GreedDirection is null && slots.MoodDirection is null) return false;
                if (c.Slots.Contains("{activity}", StringComparison.Ordinal) &&
                    evt.Reason is not ("Completed searching" or "Completed recovering" or "Completed rummaging" or
                        "Completed salvaging" or "Completed dismantling")) return false;
                foreach (var (word, direction, actual) in new[]
                {
                    ("Greed up only", DiaryDirection.Increased, slots.GreedDirection),
                    ("Greed down only", DiaryDirection.Decreased, slots.GreedDirection),
                    ("Mood up only", DiaryDirection.Increased, slots.MoodDirection),
                    ("Mood down only", DiaryDirection.Decreased, slots.MoodDirection)
                })
                    if (c.Fit.Contains(word, StringComparison.OrdinalIgnoreCase) && actual != direction) return false;
                var requiredReason = c.Number switch
                {
                    3 => "Applied White Bandage", 6 => "Applied Blue Bandage",
                    9 => "Used Panic Paddles", 12 => "Applied Purple Bandage", _ => null
                };
                return requiredReason is null || evt.Reason == requiredReason && slots.MoodDirection == DiaryDirection.Increased;
            case "SH":
                return slots.PositiveShieldLoss;
            case "UD" or "RS":
                return c.Shape == "O" || slots.Source is not null;
            case "EL" or "ES":
                return evt.Reason is not null && Regex.IsMatch(text,
                    c.Family == "EL" ? @" exit chance; heading for extraction\. Greed -?\d+\.\z"
                        : @" exit chance; staying for now\. Greed -?\d+\.\z");
            case "SI":
                if (evt.Kind != "ItemAllocated" || evt.ParticipantIds.Count != 1 ||
                    string.IsNullOrWhiteSpace(evt.ItemName) || slots.Item != evt.ItemName) return false;
                var expectedItem = c.Number switch
                {
                    2 => c.Trait switch { 'B' => "Single Sock", 'C' => "Lost Diary Page", 'G' => "Half-Full Battery", _ => "Vintage Comic Book" },
                    5 => c.Trait switch { 'B' => "Robot Toe", 'C' => "Left Boot", 'G' => "Broken Servo", _ => "Rusted Spork" },
                    _ => null
                };
                return expectedItem is null || slots.Item == expectedItem;
            case "SN":
                if (!text.EndsWith("complete. .", StringComparison.Ordinal)) return false;
                var expectedPrefix = c.Id switch
                {
                    "SN-B-01" or "SN-C-03" or "SN-G-03" or "SN-H-01" => "Staycation locker search complete.",
                    "SN-B-02" or "SN-G-02" or "SN-H-04" => "Retail-shelf rummage complete.",
                    "SN-B-03" or "SN-C-01" => "Lost-and-found recovery complete.",
                    "SN-C-02" or "SN-G-04" or "SN-H-02" => "Service Depot tool-cage rummage complete.",
                    _ => null
                };
                return expectedPrefix is null || text.StartsWith(expectedPrefix, StringComparison.Ordinal);
            case "SX":
                return c.Number switch
                {
                    2 => evt.OpportunityId == "market-locker" && slots.Location == "Market",
                    3 => evt.OpportunityId == "humming-crate" && slots.Location == "Salvage Yard",
                    _ => true
                };
            case "AR":
                return c.Number switch
                {
                    1 => slots.Location == "Market", 2 => slots.Location == "Salvage Yard",
                    4 => slots.Location == "Service Depot", 5 => slots.Location == "Extraction Platform",
                    _ => true
                };
            case "AD":
                return c.Number == 3 || evt.Kind == "Departure" && slots.Location == "Entry Tunnel";
            case "HW" or "HI":
                if (slots.Condition is null) return false;
                var condition = c.Number switch
                {
                    1 => ("light_fog", "Light Fog"), 5 => ("apology_weather", "Apology Weather"),
                    8 => ("overtime_red", "Overtime Red"),
                    2 when c.Family == "HW" && c.Trait is 'B' or 'H' => ("overtime_red", "Overtime Red"),
                    2 when c.Family == "HW" && c.Trait is 'C' or 'G' => ("apology_weather", "Apology Weather"),
                    _ => ((string?)null, (string?)null)
                };
                return condition.Item1 is null || evt.Reason == condition.Item1 && slots.Condition == condition.Item2;
            case "RD" or "RX":
                if (c.Family == "RX" && !Regex.IsMatch(text, @"\A.+ escapes after \d+ rounds\. The Service Depot opportunity is lost for this raid\.\z")) return false;
                var robot = Regex.Match(c.Fit, @"\b(Anxietick|Roomba Prime|Passive-Aggressor Drone) only\b");
                return !robot.Success || slots.Robot == robot.Groups[1].Value;
            case "RC":
                return slots.Location == "Service Depot";
            case "HS":
                if (slots.Item is null) return false;
                return c.Number != 3 || slots.Item == (c.Trait switch
                {
                    'B' or 'C' => "Single Sock", 'G' => "Left Boot", _ => "Vintage Comic Book"
                });
            case "KO":
                // A whole-sentence deadline reason fits quoted or colon constructions, not prepositions.
                return slots.Source is null || !slots.Source.StartsWith("World deadline expired", StringComparison.Ordinal) ||
                    !c.Slots.Contains("{source}", StringComparison.Ordinal) ||
                    c.Text.Contains("'{source}'", StringComparison.Ordinal) || c.Text.Contains(": {source}", StringComparison.Ordinal);
            default:
                return true;
        }
    }

    private static bool KindMatches(string family, string kind) => family switch
    {
        "AI" => kind == "ActivityInterrupted", "PC" => kind == "PersonalityChanged",
        "SH" => kind == "ShieldAbsorbed", "UD" => kind == "UnmitigatedDamage", "RS" => kind == "Resilience",
        "EL" or "ES" => kind == "ExtractionDecision", "SI" => kind == "ItemAllocated",
        "SN" => kind == "SearchCompleted", "SX" => kind == "OpportunityExhausted", "AR" => kind == "Arrived",
        "AD" => kind is "DutyAdmission" or "Departure" or "Deployment", "PS" => kind == "PackingStarted",
        "PF" => kind == "PackingCompleted", "HW" => kind == "HazardWarning", "HI" => kind == "ConditionImpact",
        "RD" => kind == "RobotDefeated", "RX" => kind == "RobotEscaped", "RC" => kind == "RobotDefeatCargoResolved",
        "RV" => kind is "RecoveryStarted" or "RecoveryCompleted", "DN" => kind == "Downed",
        "KO" => kind == "KnockedOut", "DL" => kind == "DeadlineExpired", "HS" => kind == "HiddenPocketSalvaged",
        "HE" => kind == "HiddenPocketEmpty", _ => throw new InvalidDataException($"Unknown C5 family {family}")
    };

    private static bool SlotsAvailable(string declared, DiarySlots s)
    {
        foreach (Match match in Regex.Matches(declared, @"\{([A-Za-z]+)\}"))
            if (match.Groups[1].Value switch
            {
                "location" => s.Location is null, "item" => s.Item is null, "source" => s.Source is null,
                "condition" => s.Condition is null, "robot" => s.Robot is null, "activity" => s.Activity is null,
                "opportunity" => s.Opportunity is null, "greedDirection" => s.GreedDirection is null,
                "moodDirection" => s.MoodDirection is null, _ => throw new InvalidDataException("Unknown C5 slot")
            }) return false;
        return true;
    }

    private sealed record Candidate(string Id, string Shape, string Slots, string Text, string Fit)
    {
        internal string Family => Id[..2];
        internal char Trait => Id[3];
        internal int Number => int.Parse(Id[5..], System.Globalization.CultureInfo.InvariantCulture);
    }
}
