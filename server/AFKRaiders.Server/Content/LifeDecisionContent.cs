using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;

namespace AFKRaiders.Server.Content;

public sealed record LifeDecisionLine(
    string Id,
    IReadOnlyList<string> ReasonTokens,
    string Text)
{
    public LifeDecisionLine Render(
        IReadOnlyDictionary<string, string> values)
    {
        var text = Text;
        foreach (var (token, value) in values)
            text = text.Replace(
                $"{{{token}}}",
                value,
                StringComparison.Ordinal);
        if (text.Contains('{', StringComparison.Ordinal) ||
            text.Contains('}', StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"LIFE line '{Id}' contains an unresolved template token.");
        return this with { Text = text };
    }
}

public sealed record LifeDecisionFamily(
    string ChoiceOrOutcomeToken,
    IReadOnlyList<LifeDecisionLine> Lines);

public sealed record LifeDecisionDocument(
    int SchemaVersion,
    string ContentVersion,
    string FeatureScope,
    IReadOnlyList<LifeDecisionFamily> Families);

public sealed class LifeDecisionContent
{
    internal const string BundledCatalog = "life-decision-catalog.json";
    private static readonly HashSet<string> AllowedChoiceTokens = new(
        ["search_here", "move_adjacent", "join_nearby", "begin_extraction",
            "stay_after_failed_extraction"],
        StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedReasonTokens = new(
        ["health", "bag", "greed", "nuke", "nearby", "mood", "shield", "time",
            "gear", "preparation", "route", "settlement"],
        StringComparer.Ordinal);

    public static LifeDecisionContent Default { get; } = LoadBundled();

    public string ContentVersion { get; }
    public IReadOnlyList<LifeDecisionFamily> Families { get; }

    internal LifeDecisionContent(LifeDecisionDocument document)
    {
        ContentVersion = document.ContentVersion;
        Families = document.Families;
    }

    public LifeDecisionLine Select(
        string choiceOrOutcomeToken,
        IReadOnlyCollection<string> committedReasons,
        string stableKey,
        DateTimeOffset? at = null,
        IReadOnlyDictionary<string, DateTimeOffset>? recentLineUses = null)
    {
        var family = Families.SingleOrDefault(candidate =>
            candidate.ChoiceOrOutcomeToken == choiceOrOutcomeToken)
            ?? throw new KeyNotFoundException(
                $"No LIFE decision family exists for '{choiceOrOutcomeToken}'.");
        var candidates = family.Lines
            .Where(line => line.ReasonTokens.All(committedReasons.Contains))
            .ToArray();
        if (candidates.Length == 0)
            throw new InvalidOperationException(
                $"LIFE family '{choiceOrOutcomeToken}' has no line for the committed reasons.");
        if (at is not null && recentLineUses is not null)
        {
            var fresh = candidates
                .Where(line =>
                    !recentLineUses.TryGetValue(line.Id, out var usedAt) ||
                    at.Value - usedAt >= TimeSpan.FromMinutes(30))
                .ToArray();
            if (fresh.Length > 0)
                candidates = fresh;
            else
            {
                var selected = candidates[(int)(
                    BitConverter.ToUInt32(
                        SHA256.HashData(Encoding.UTF8.GetBytes(
                            $"{ContentVersion}:{choiceOrOutcomeToken}:{stableKey}:recent")),
                        0) %
                    (uint)candidates.Length)];
                return selected with
                {
                    Text = $"{selected.Text} The committed time is {{timestamp}}."
                };
            }
        }
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{ContentVersion}:{choiceOrOutcomeToken}:{stableKey}"));
        return candidates[(int)(BitConverter.ToUInt32(hash, 0) % (uint)candidates.Length)];
    }

    internal static LifeDecisionContent LoadBundled()
    {
        using var stream = CatalogContent.OpenBundled(BundledCatalog);
        return Read(stream);
    }

    internal static LifeDecisionContent Read(Stream stream)
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            foreach (var property in type.Properties)
                property.IsRequired = true;
        });
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            AllowDuplicateProperties = false,
            TypeInfoResolver = resolver
        };
        var document = JsonSerializer.Deserialize<LifeDecisionDocument>(stream, options)
            ?? throw new InvalidDataException("LIFE decision catalog is empty.");
        Validate(document);
        return new LifeDecisionContent(document);
    }

    private static void Validate(LifeDecisionDocument document)
    {
        Require(document.SchemaVersion == 1, "Unsupported schemaVersion; expected 1.");
        Require(document.ContentVersion == "desperanza-life-decisions-v2",
            "Unexpected LIFE content version.");
        Require(document.FeatureScope == "raid", "featureScope must be 'raid'.");
        Require(document.Families is { Count: > 0 }, "families must not be empty.");
        var familyTokens = document.Families
            .Select(family => family.ChoiceOrOutcomeToken)
            .ToArray();
        Require(
            familyTokens.Length == AllowedChoiceTokens.Count &&
            familyTokens.Distinct(StringComparer.Ordinal).Count() ==
                AllowedChoiceTokens.Count &&
            familyTokens.ToHashSet(StringComparer.Ordinal).SetEquals(
                AllowedChoiceTokens),
            "families must contain each approved raid choice exactly once.");
        var lineIds = new HashSet<string>(StringComparer.Ordinal);
        var lineTexts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var family in document.Families)
        {
            Require(family.Lines is { Count: >= 8 },
                $"Family '{family.ChoiceOrOutcomeToken}' requires at least 8 lines.");
            Require(AllowedChoiceTokens.Contains(family.ChoiceOrOutcomeToken),
                $"Family '{family.ChoiceOrOutcomeToken}' has an unknown choice token.");
            var roboticTemplateCount = family.Lines.Count(line =>
                line.Text.StartsWith("I chose ", StringComparison.OrdinalIgnoreCase) &&
                line.Text.Contains(" because ", StringComparison.OrdinalIgnoreCase));
            Require(roboticTemplateCount * 10 <= family.Lines.Count,
                $"Family '{family.ChoiceOrOutcomeToken}' exceeds the 'I chose ... because ...' cap.");
            foreach (var line in family.Lines)
            {
                Require(!string.IsNullOrWhiteSpace(line.Id) && lineIds.Add(line.Id),
                    $"Line id '{line.Id}' is missing or duplicated.");
                Require(
                    lineTexts.Add(line.Text),
                    $"Line text '{line.Id}' duplicates another LIFE line.");
                Require(line.Text.Length is > 0 and <= 220,
                    $"Line '{line.Id}' must be 1-220 characters.");
                Require(ContainsFirstPerson(line.Text),
                    $"Line '{line.Id}' must use first-person voice.");
                Require(line.ReasonTokens is { Count: > 0 },
                    $"Line '{line.Id}' requires committed reason metadata.");
                Require(line.ReasonTokens.All(AllowedReasonTokens.Contains),
                    $"Line '{line.Id}' contains an unknown reason token.");
                Require(line.ReasonTokens.Distinct(StringComparer.Ordinal).Count()
                        == line.ReasonTokens.Count,
                    $"Line '{line.Id}' repeats a reason token.");
                Require(
                    !Regex.IsMatch(
                        line.Text,
                        @"\b(?:short|long) route\b",
                        RegexOptions.CultureInvariant |
                        RegexOptions.IgnoreCase),
                    $"Line '{line.Id}' invents an unsupported route length.");
                var tokens = Regex.Matches(
                        line.Text,
                        @"\{(?<token>[a-z]+)\}",
                        RegexOptions.CultureInvariant)
                    .Select(match => match.Groups["token"].Value)
                    .ToArray();
                var allowedTokens = new HashSet<string>(
                    ["location", "origin", "destination", "result", "timestamp"],
                    StringComparer.Ordinal);
                Require(
                    tokens.All(allowedTokens.Contains),
                    $"Line '{line.Id}' contains an unknown template token.");
                ValidateRequiredPlaceTokens(family.ChoiceOrOutcomeToken, line, tokens);
            }
        }
    }

    private static void ValidateRequiredPlaceTokens(
        string family,
        LifeDecisionLine line,
        IReadOnlyList<string> tokens)
    {
        if (family == "search_here")
        {
            Require(
                tokens.Contains("location") && tokens.Contains("result"),
                $"Line '{line.Id}' must identify the search location and result.");
        }
        else if (family == "move_adjacent")
        {
            Require(
                tokens.Contains("origin") && tokens.Contains("destination"),
                $"Line '{line.Id}' must identify both movement places.");
        }
        else
        {
            Require(
                tokens.Contains("location"),
                $"Line '{line.Id}' must identify the actual place.");
        }
    }

    private static bool ContainsFirstPerson(string text) =>
        text.Contains(" I ", StringComparison.Ordinal) ||
        text.StartsWith("I ", StringComparison.Ordinal) ||
        text.Contains(" my ", StringComparison.OrdinalIgnoreCase) ||
        text.StartsWith("My ", StringComparison.OrdinalIgnoreCase);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidDataException($"Invalid {BundledCatalog}: {message}");
    }
}
