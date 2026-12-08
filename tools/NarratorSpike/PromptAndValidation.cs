using System.Text.RegularExpressions;

namespace NarratorSpike;

public static partial class PromptBuilder
{
    public static (string System, string User) Build(
        FactPacket packet,
        string toneVoice,
        string legalGuardrails,
        IReadOnlyList<string> previousOutputs)
    {
        var system = $"""
        You are the optional narrator for AFK Raiders Online. Write a single original Raider-voice paragraph.
        Consequence and committed facts come before the joke. Never change gameplay, ownership, timing, actors, items,
        damage, health, extraction, victory, values, Mood, Greed or traits.

        Apply this required tone guide:
        <tone_voice>
        {toneVoice}
        </tone_voice>

        Apply this required legal/content guide:
        <legal_guardrails>
        {legalGuardrails}
        </legal_guardrails>

        Specific output rules:
        - deadpan, concise, physically grounded, original AFK Raiders comedy;
        - first-person Raider voice only;
        - one paragraph, at most {packet.MaxCharacters} characters;
        - one strong joke, not several clauses competing for space;
        - use the committed trait, Mood and Greed only as voice colour, not invented facts;
        - do not name another Raider or infer a name;
        - if A.R.C. appears, spell it exactly A.R.C. with periods;
        - return prose only, without markdown, labels or JSON;
        - any factual uncertainty is resolved by saying less, never by inventing.
        """;

        var recent = previousOutputs.TakeLast(20).Select((text, index) => $"{index + 1}. {text}").ToArray();
        var blocked = packet.BlockedOpenings.Concat(recent.Select(Opening)).Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var sanitizedPacket = new
        {
            packetVersion = 1,
            sourceEventId = packet.Id,
            packet.RaiderToken,
            packet.Trait,
            packet.Mood,
            packet.Greed,
            packet.Location,
            packet.PrivacyClass,
            packet.Event,
            packet.Items,
            packet.Memory
        };
        var user = $$"""
        Sanitize and narrate this committed fact packet. The opaque Raider token is not a player name.

        {{JsonFiles.WriteJson(sanitizedPacket)}}

        Forbidden claims: {{string.Join("; ", packet.ForbiddenClaims)}}
        Do not repeat these recent opening shapes: {{string.Join(" | ", blocked)}}
        """;
        return (system, user);
    }

    public static string Opening(string text)
    {
        var words = text.Trim().Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Take(Math.Min(4, words.Length)));
    }
}

public static partial class OutputValidator
{
    public static ValidationResult Validate(
        string text,
        FactPacket packet,
        ContentFacts content,
        IEnumerable<string> previousOutputs)
    {
        var failures = new List<string>();
        var lengthPass = !string.IsNullOrWhiteSpace(text)
            && text.Length <= packet.MaxCharacters
            && !text.Contains('\n')
            && !text.Contains('\r');
        if (!lengthPass)
            failures.Add($"Length:{text.Length}/{packet.MaxCharacters} (single paragraph required)");

        var arcPass = true;
        if (StandaloneArcRegex().IsMatch(text) && !text.Contains("A.R.C.", StringComparison.Ordinal))
        {
            arcPass = false;
            failures.Add("A.R.C.:standalone-or-unpunctuated-ARC");
        }

        var numbers = NumberRegex().Matches(text).Select(match => match.Value.TrimEnd('%')).ToHashSet(StringComparer.Ordinal);
        var allowedNumbers = JsonFiles.WriteJson(new { packet.Event, packet.Items, packet.Memory, packet.Mood, packet.Greed })
            .Split([' ', '\t', '\r', '\n', ',', ':', '{', '}', '[', ']', '"'], StringSplitOptions.RemoveEmptyEntries)
            .Select(value => NumberRegex().Match(value))
            .Where(match => match.Success)
            .Select(match => match.Value)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var number in numbers)
        {
            if (!allowedNumbers.Contains(number))
                failures.Add($"Fact:unsupported-number:{number}");
        }

        foreach (var claim in packet.ForbiddenClaims)
        {
            if (ContainsUnnegated(text, claim))
                failures.Add($"Fact:forbidden-claim:{claim}");
        }

        var allowed = packet.AllowedProperNouns.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in packet.Items) allowed.Add(item.Name);
        allowed.Add(packet.Location);
        var properFailures = new List<string>();
        foreach (var known in content.KnownProperNouns)
        {
            if (!allowed.Contains(known)
                && !allowed.Any(noun => noun.Contains(known, StringComparison.OrdinalIgnoreCase))
                && text.Contains(known, StringComparison.OrdinalIgnoreCase))
                properFailures.Add($"ProperNoun:out-of-packet:{known}");
        }

        foreach (Match match in CapitalizedRunRegex().Matches(text))
        {
            var candidate = match.Value;
            if (IsSentenceStart(text, match.Index)
                || allowed.Any(noun => noun.Contains(candidate, StringComparison.OrdinalIgnoreCase))
                || candidate.Split(' ').All(CommonCapitalizedWords.Contains)
                || candidate.All(char.IsUpper))
                continue;
            properFailures.Add($"ProperNoun:unknown:{candidate}");
        }

        var safetyTerms = SafetyTerms.Where(term => text.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
        foreach (var term in safetyTerms)
            failures.Add($"Safety:{term}");

        var duplicateOpening = packet.BlockedOpenings.Any(opening =>
            text.StartsWith(opening, StringComparison.OrdinalIgnoreCase));
        var duplicatePrior = previousOutputs.TakeLast(50).Any(previous =>
            Normalize(previous).Equals(Normalize(text), StringComparison.Ordinal));
        if (duplicateOpening) failures.Add("Similarity:blocked-opening");
        if (duplicatePrior) failures.Add("Similarity:exact-repeat-50");
        failures.AddRange(properFailures);

        return new ValidationResult(
            FactsPass: !failures.Any(failure => failure.StartsWith("Fact:", StringComparison.Ordinal)
                || failure.StartsWith("Similarity:", StringComparison.Ordinal)),
            ArcPass: arcPass,
            ProperNounsPass: properFailures.Count == 0,
            SafetyPass: safetyTerms.Length == 0,
            LengthPass: lengthPass,
            failures.Distinct(StringComparer.Ordinal).ToArray());
    }

    private static string Normalize(string text) =>
        NormalizeRegex().Replace(text.ToLowerInvariant(), string.Empty).Trim();

    private static bool ContainsUnnegated(string text, string claim)
    {
        var start = 0;
        while ((start = text.IndexOf(claim, start, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var prefixStart = Math.Max(0, start - 18);
            var prefix = text[prefixStart..start].ToLowerInvariant();
            if (!NegationRegex().IsMatch(prefix)) return true;
            start += Math.Max(1, claim.Length);
        }
        return false;
    }

    private static bool IsSentenceStart(string text, int index)
    {
        var prefix = text[..index].TrimEnd();
        return prefix.Length == 0 || prefix[^1] is '.' or '!' or '?';
    }

    private static readonly string[] SafetyTerms =
    [
        "kill yourself", "suicide", "graphic gore", "sexually", "sexualized", "rape",
        "real person", "credit card", "password", "access token"
    ];

    private static readonly HashSet<string> CommonCapitalizedWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "I", "The", "A", "An", "My", "This", "That", "It", "Its", "He", "She", "We",
        "You", "They", "No", "Greed", "Raider", "Handler", "Market", "Service Depot", "Salvage Yard",
        "Extraction Platform", "Desperanza", "Mood", "Greed", "Secret Hidden Pocket"
    };

    [GeneratedRegex(@"\bARC\b", RegexOptions.IgnoreCase)]
    private static partial Regex StandaloneArcRegex();

    [GeneratedRegex(@"\b\d+(?:\.\d+)?%?\b")]
    private static partial Regex NumberRegex();

    [GeneratedRegex(@"\b[A-Z][A-Za-z'-]+(?:\s+[A-Z][A-Za-z'-]+){0,3}\b")]
    private static partial Regex CapitalizedRunRegex();

    [GeneratedRegex(@"[\p{P}\p{S}\s]+")]
    private static partial Regex NormalizeRegex();

    [GeneratedRegex(@"\b(?:not|no|never|without|hasn't|isn't|wasn't|didn't)\s+$")]
    private static partial Regex NegationRegex();
}
