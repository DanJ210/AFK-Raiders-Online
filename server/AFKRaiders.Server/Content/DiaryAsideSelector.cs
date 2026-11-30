using System.Text.RegularExpressions;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Content;

internal sealed class DiaryAsideSelector
{
    private const int DefaultNewPoolLegacyWeight = 8;
    private const string LegacyChannelPrefix = "__diary_variety_legacy__:";
    private static readonly Regex SlotToken = new(@"\{([A-Za-z]+)\}", RegexOptions.CultureInvariant);
    private readonly bool enabled;
    private readonly AsidePoolContent content;
    private readonly int legacyWeight;

    internal DiaryAsideSelector(bool enabled, AsidePoolContent? content = null,
        int newPoolLegacyWeight = DefaultNewPoolLegacyWeight)
    {
        if (newPoolLegacyWeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(newPoolLegacyWeight),
                "The new-pool legacy blend weight must be positive.");
        this.enabled = enabled;
        this.content = content ?? AsidePoolContent.Empty;
        legacyWeight = newPoolLegacyWeight;
    }

    internal string? TrySelect(RaidEvent evt, string speakerId, string primaryTrait,
        IReadOnlyList<NarrationSelectionMemory> recipients,
        IReadOnlyList<string>? legacyLines = null)
    {
        if (!enabled || evt.ParticipantIds.Count != 1 ||
            !string.Equals(evt.ParticipantIds[0], speakerId, StringComparison.Ordinal) ||
            content.ApprovedLines.Count == 0)
            return null;

        var slots = DiarySlotExtractor.Extract(evt, speakerId, content.OpportunityNames);
        var eligible = content.ApprovedLines
            .Where(line => line.Status == "approved" &&
                line.SelectionReady &&
                line.EventKind == evt.Kind &&
                line.Trait == primaryTrait &&
                SubFamilyMatches(line, evt) &&
                GateMatches(line.Gate, evt, slots) &&
                GrammarFits(line, slots) &&
                RequiredSlotsAvailable(line, slots))
            .ToArray();
        if (eligible.Length == 0) return null;

        var newTemplates = eligible.Select(line => line.Text).ToArray();
        if (legacyLines is not { Count: > 0 }) return SelectNew(newTemplates, eligible, slots, recipients);

        var channels = newTemplates.Concat(Enumerable.Range(0, legacyWeight)
            .Select(index => $"{LegacyChannelPrefix}{evt.Kind}:{primaryTrait}:{index}"))
            .ToArray();
        var selectedChannel = NarrationSelectionMemory.Select(channels, recipients);
        if (!selectedChannel.StartsWith(LegacyChannelPrefix, StringComparison.Ordinal))
            return SelectNew([selectedChannel], eligible, slots, recipients,
                alreadyRecorded: true);

        return NarrationSelectionMemory.Select(legacyLines, recipients);
    }

    private static string SelectNew(string[] templates, AsideLine[] eligible, DiarySlots slots,
        IReadOnlyList<NarrationSelectionMemory> recipients, bool alreadyRecorded = false)
    {
        var template = alreadyRecorded
            ? templates[0]
            : NarrationSelectionMemory.Select(templates, recipients);
        var selected = eligible.Single(line => line.Text == template);
        return FillSlots(selected, slots);
    }

    private static bool SubFamilyMatches(AsideLine line, RaidEvent evt) => (evt.Kind, line.SubFamily) switch
    {
        ("ExtractionDecision", "heading") => OutcomeIs(evt, "heading for extraction"),
        ("ExtractionDecision", "staying") => OutcomeIs(evt, "staying for now"),
        ("PackingStarted", "started") or
        ("PackingCompleted", "completed") or
        ("HazardWarning", "warning") or
        ("ConditionImpact", "impact") or
        ("RecoveryStarted", "started") or
        ("RecoveryCompleted", "completed") => true,
        _ => line.SubFamily == "default"
    };

    private static bool OutcomeIs(RaidEvent evt, string expected) =>
        evt.Kind == "ExtractionDecision" && evt.OriginalText is { } text &&
        Regex.IsMatch(text, $@"\A(?:Deadline urgency|Greed Check): \d+% exit chance; {Regex.Escape(expected)}\. Greed -?\d+\.\z",
            RegexOptions.CultureInvariant);

    private static bool GateMatches(AsideGate? gate, RaidEvent evt, DiarySlots slots)
    {
        if (gate is null) return true;
        return gate.Type switch
        {
            "conditionId" => evt.Reason == gate.Value,
            "robotName" => slots.Robot == gate.Value,
            "itemName" => slots.Item == gate.Value,
            "location" => slots.Location == gate.Value,
            "activity" => evt.Kind is "AreaDiary" or "AreaActivityStarted" or "AreaActivityCompleted"
                && evt.Activity == gate.Value,
            "opportunityId" => evt.OpportunityId == gate.Value,
            "outcome" => gate.Value switch
            {
                "heading" => OutcomeIs(evt, "heading for extraction"),
                "staying" => OutcomeIs(evt, "staying for now"),
                "empty-search" => evt.Kind == "SearchCompleted" &&
                    evt.OriginalText?.EndsWith("complete. .", StringComparison.Ordinal) == true,
                _ => false
            },
            "greedDirection" => Direction(slots.GreedDirection) == gate.Value,
            "moodDirection" => Direction(slots.MoodDirection) == gate.Value,
            "positiveShieldLoss" => bool.TryParse(gate.Value, out var expected)
                && slots.PositiveShieldLoss == expected,
            _ => false
        };
    }

    private static bool RequiredSlotsAvailable(AsideLine line, DiarySlots slots) =>
        line.RequiredSlots.Keys.All(slot => SlotValue(slot, slots) is not null);

    private static bool GrammarFits(AsideLine line, DiarySlots slots) =>
        line.EventKind != "KnockedOut" || slots.Source is not { } source ||
        !source.StartsWith("World deadline expired", StringComparison.Ordinal) ||
        !line.RequiredSlots.ContainsKey("source") ||
        line.Text.Contains("'{source}'", StringComparison.Ordinal) ||
        line.Text.Contains(": {source}", StringComparison.Ordinal);

    private static string FillSlots(AsideLine line, DiarySlots slots) =>
        SlotToken.Replace(line.Text, match =>
        {
            var slot = match.Groups[1].Value;
            return SlotValue(slot, slots)
                ?? throw new InvalidOperationException(
                    $"Eligible aside '{line.Id}' is missing committed slot '{slot}'.");
        });

    private static string? SlotValue(string slot, DiarySlots value) => slot switch
    {
        "location" => value.Location,
        "item" => value.Item,
        "source" => value.Source,
        "condition" => value.Condition,
        "robot" => value.Robot,
        "activity" => value.Activity,
        "opportunity" => value.Opportunity,
        "greedDirection" => Direction(value.GreedDirection),
        "moodDirection" => Direction(value.MoodDirection),
        _ => null
    };

    private static string? Direction(DiaryDirection? direction) => direction switch
    {
        DiaryDirection.Decreased => "down",
        DiaryDirection.Increased => "up",
        _ => null
    };
}
