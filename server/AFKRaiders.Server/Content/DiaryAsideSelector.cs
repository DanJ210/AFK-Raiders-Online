using System.Text.RegularExpressions;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Content;

internal sealed class DiaryAsideSelector
{
    private static readonly Regex SlotToken = new(@"\{([A-Za-z]+)\}", RegexOptions.CultureInvariant);
    private readonly bool enabled;
    private readonly AsidePoolContent content;

    internal DiaryAsideSelector(bool enabled, AsidePoolContent? content = null)
    {
        this.enabled = enabled;
        this.content = content ?? AsidePoolContent.Empty;
    }

    internal string? TrySelect(RaidEvent evt, string speakerId, string primaryTrait,
        IReadOnlyList<NarrationSelectionMemory> recipients)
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
                RequiredSlotsAvailable(line, slots))
            .ToArray();
        if (eligible.Length == 0) return null;

        var template = NarrationSelectionMemory.Select(
            eligible.Select(line => line.Text).ToArray(), recipients);
        var selected = eligible.Single(line => line.Text == template);
        return FillSlots(selected, slots);
    }

    private static bool SubFamilyMatches(AsideLine line, RaidEvent evt) => (evt.Kind, line.SubFamily) switch
    {
        ("ExtractionDecision", "heading") => OutcomeContains(evt, "heading for extraction"),
        ("ExtractionDecision", "staying") => OutcomeContains(evt, "staying for now"),
        ("PackingStarted", "started") or
        ("PackingCompleted", "completed") or
        ("HazardWarning", "warning") or
        ("ConditionImpact", "impact") or
        ("RecoveryStarted", "started") or
        ("RecoveryCompleted", "completed") => true,
        _ => line.SubFamily == "default"
    };

    private static bool OutcomeContains(RaidEvent evt, string expected) =>
        evt.OriginalText?.Contains(expected, StringComparison.Ordinal) == true;

    private static bool GateMatches(AsideGate? gate, RaidEvent evt, DiarySlots slots)
    {
        if (gate is null) return true;
        return gate.Type switch
        {
            "conditionId" => evt.Reason == gate.Value,
            "robotName" => slots.Robot == gate.Value,
            "itemName" => slots.Item == gate.Value,
            "location" => slots.Location == gate.Value,
            "opportunityId" => evt.OpportunityId == gate.Value,
            "outcome" => gate.Value switch
            {
                "heading" => OutcomeContains(evt, "heading for extraction"),
                "staying" => OutcomeContains(evt, "staying for now"),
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
