using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AFKRaiders.Server.Content;

internal sealed record AsideGate(string Type, string Value);
internal sealed record AsideLine(string Id, string EventKind, string SubFamily, string Trait,
    string Shape, IReadOnlyDictionary<string, string> RequiredSlots, AsideGate? Gate,
    bool SelectionReady, string Rarity, string Mode, string Status, string? Reviewer,
    string? ApprovalDate, string Text);

internal sealed class AsidePoolContent
{
    private const string Source = "aside-pool catalog";
    private const string BundledFile = "aside-pool-catalog.json";
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false
    };

    internal static AsidePoolContent Empty { get; } = new([], new Dictionary<string, string>());
    internal static AsidePoolContent Default { get; } = LoadBundled();
    internal IReadOnlyList<AsideLine> ApprovedLines { get; }
    internal IReadOnlyDictionary<string, string> OpportunityNames { get; }

    private AsidePoolContent(IEnumerable<AsideLine> lines, IReadOnlyDictionary<string, string> opportunityNames)
    {
        ApprovedLines = Array.AsReadOnly(lines.Where(line => line.Status == "approved").ToArray());
        OpportunityNames = opportunityNames.ToFrozenDictionary(StringComparer.Ordinal);
    }

    internal static AsidePoolContent Read(Stream stream)
    {
        AsideDocument document;
        try
        {
            document = JsonSerializer.Deserialize<AsideDocument>(stream, Options)
                ?? throw new InvalidDataException($"{Source}: Document cannot be null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"{Source}: {exception.Message}", exception);
        }

        NarrationContracts.ValidateAsideDocument(document);
        var lines = document.Lines.Select(line => new AsideLine(line.Id, line.EventKind, line.SubFamily,
            line.Trait, line.Shape, line.RequiredSlots.ToFrozenDictionary(StringComparer.Ordinal),
            line.Gate is null ? null : new AsideGate(line.Gate.Type, line.Gate.Value),
            line.SelectionReady, line.Rarity, line.Mode, line.Status, line.Reviewer,
            line.ApprovalDate, line.Text));
        return new AsidePoolContent(lines, document.OpportunityNames);
    }

    private static AsidePoolContent LoadBundled()
    {
        using var stream = CatalogContent.OpenBundled(BundledFile);
        return Read(stream);
    }
}

internal sealed class AsideDocument
{
    public required int SchemaVersion { get; init; }
    public required IReadOnlyDictionary<string, string> OpportunityNames { get; init; }
    public required IReadOnlyList<AsideLineDocument> Lines { get; init; }
}

internal sealed class AsideLineDocument
{
    public required string Id { get; init; }
    public required string EventKind { get; init; }
    public required string SubFamily { get; init; }
    public required string Trait { get; init; }
    public required string Shape { get; init; }
    public required IReadOnlyDictionary<string, string> RequiredSlots { get; init; }
    public AsideGateDocument? Gate { get; init; }
    public string Rarity { get; init; } = "common";
    public required string Mode { get; init; }
    public required string Status { get; init; }
    public bool SelectionReady { get; init; } = true;
    public string? Reviewer { get; init; }
    public string? ApprovalDate { get; init; }
    public required string Text { get; init; }
}

internal sealed class AsideGateDocument
{
    public required string Type { get; init; }
    public required string Value { get; init; }
}

internal static partial class NarrationContracts
{
    private static readonly IReadOnlyDictionary<string, string> AsideSlotForms = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["location"] = "exact", ["item"] = "exact", ["source"] = "exact",
        ["condition"] = "exact", ["robot"] = "exact", ["activity"] = "lowercase-gerund",
        ["opportunity"] = "lowercase-noun-phrase-with-article",
        ["greedDirection"] = "direction", ["moodDirection"] = "direction"
    };

    private static readonly IReadOnlyDictionary<string, string[]> AsideSubFamilies = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["ActivityInterrupted"] = ["default"], ["PersonalityChanged"] = ["default"],
        ["ShieldAbsorbed"] = ["default"], ["UnmitigatedDamage"] = ["default"],
        ["Resilience"] = ["default"], ["ExtractionDecision"] = ["heading", "staying"],
        ["ItemAllocated"] = ["default"], ["SearchCompleted"] = ["default"],
        ["OpportunityExhausted"] = ["default"], ["Arrived"] = ["default"],
        ["DutyAdmission"] = ["default"], ["Departure"] = ["default"], ["Deployment"] = ["default"],
        ["PackingStarted"] = ["started"], ["PackingCompleted"] = ["completed"],
        ["HazardWarning"] = ["warning"], ["ConditionImpact"] = ["impact"],
        ["RobotDefeated"] = ["default"], ["RobotEscaped"] = ["default"],
        ["RobotDefeatCargoResolved"] = ["default"], ["RecoveryStarted"] = ["started"],
        ["RecoveryCompleted"] = ["completed"], ["Downed"] = ["default"], ["KnockedOut"] = ["default"],
        ["DeadlineExpired"] = ["default"], ["HiddenPocketSalvaged"] = ["default"],
        ["HiddenPocketEmpty"] = ["default"], ["AreaDiary"] = ["default"],
        ["AreaActivityStarted"] = ["default"], ["AreaActivityCompleted"] = ["default"]
    };

    internal static void ValidateAsideDocument(AsideDocument document)
    {
        void Require([DoesNotReturnIf(false)] bool condition, string message)
        {
            if (!condition) throw new InvalidDataException($"aside-pool catalog: {message}");
        }

        Require(document.SchemaVersion == 1, "Unsupported schemaVersion; expected 1.");
        Require(document.OpportunityNames is not null && document.Lines is not null, "opportunityNames and lines are required.");
        foreach (var (id, name) in document.OpportunityNames)
        {
            Require(id is not null && Regex.IsMatch(id, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant),
                "Invalid opportunity ID.");
            Require(name is not null && Regex.IsMatch(name, @"\A(?:a|an|the) [a-z]+(?:[ -][a-z]+)*\z", RegexOptions.CultureInvariant),
                $"Opportunity '{id}' must map to a lowercase noun phrase with an article.");
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var texts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in document.Lines)
        {
            Require(line is not null, "lines cannot contain null.");
            Require(line.Id is not null && Regex.IsMatch(line.Id, @"\A[A-Za-z0-9][A-Za-z0-9._-]{0,79}\z")
                && ids.Add(line.Id), $"Invalid or duplicate line ID '{line.Id}'.");
            Require(line.EventKind is not null && AsideSubFamilies.TryGetValue(line.EventKind, out var families)
                && line.SubFamily is not null && families.Contains(line.SubFamily, StringComparer.Ordinal),
                $"Line '{line.Id}' has an invalid event kind or sub-family.");
            Require(line.Trait is "Brawler" or "Cautious" or "Gadgeteer" or "Hoarder", $"Line '{line.Id}' has an invalid trait.");
            Require(line.Shape is "J" or "M" or "O", $"Line '{line.Id}' has an invalid shape.");
            Require(line.Rarity is "common" or "uncommon" or "rare", $"Line '{line.Id}' has an invalid rarity.");
            Require(line.Mode is "Gear obsession" or "Overconfidence" or "False optimism" or "Genre tension" or "Loot greed" or "Bureaucracy",
                $"Line '{line.Id}' has an invalid mode.");
            Require(line.Status is "draft" or "approved", $"Line '{line.Id}' has an invalid status.");
            if (line.Status == "approved")
                Require(!string.IsNullOrWhiteSpace(line.Reviewer) && !line.Reviewer.Any(char.IsControl)
                    && DateOnly.TryParseExact(line.ApprovalDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out _), $"Approved line '{line.Id}' needs a reviewer and ISO approval date.");
            Require(!string.IsNullOrWhiteSpace(line.Text) && line.Text.Length is >= 8 and <= 400 && !line.Text.Any(char.IsControl),
                $"Line '{line.Id}' must be single-line text of 8 to 400 characters.");
            Require(!Regex.IsMatch(line.Text, @"\bARC\b", RegexOptions.CultureInvariant), $"Line '{line.Id}' contains raw ARC.");
            var normalized = Regex.Replace(line.Text.Normalize(NormalizationForm.FormKC).Trim(), @"\s+", " ").ToLowerInvariant();
            Require(texts.Add(normalized), $"Line '{line.Id}' duplicates normalized text.");
            Require(line.RequiredSlots is not null, $"Line '{line.Id}' requires requiredSlots.");
            var used = new HashSet<string>(StringComparer.Ordinal);
            var remainder = Regex.Replace(line.Text, @"\{([A-Za-z]+)\}", match =>
            {
                used.Add(match.Groups[1].Value);
                return "";
            });
            Require(!remainder.Contains('{') && !remainder.Contains('}'), $"Line '{line.Id}' contains malformed slots.");
            foreach (var (slot, form) in line.RequiredSlots)
                Require(AsideSlotForms.TryGetValue(slot, out var expected) && form == expected,
                    $"Line '{line.Id}' has an unknown slot or invalid form '{slot}'.");
            Require(used.SetEquals(line.RequiredSlots.Keys), $"Line '{line.Id}' must declare exactly its used slots.");
            if (line.Gate is { } gate)
            {
                Require(gate.Type is "conditionId" or "robotName" or "itemName" or "location" or "activity"
                        or "opportunityId" or "outcome" or "greedDirection" or "moodDirection" or "positiveShieldLoss"
                    && !string.IsNullOrWhiteSpace(gate.Value) && gate.Value == gate.Value.Trim()
                    && !gate.Value.Any(char.IsControl), $"Line '{line.Id}' has an invalid gate.");
                if (gate.Type is "greedDirection" or "moodDirection")
                    Require(gate.Value is "up" or "down", $"Line '{line.Id}' has an invalid direction gate.");
                if (gate.Type == "positiveShieldLoss")
                    Require(bool.TryParse(gate.Value, out _), $"Line '{line.Id}' has an invalid sign gate.");
                if (gate.Type == "outcome")
                    Require(gate.Value is "heading" or "staying" or "empty-search",
                        $"Line '{line.Id}' has an invalid outcome gate.");
            }
        }
    }
}
