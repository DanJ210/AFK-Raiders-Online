using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AFKRaiders.Server.AI;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

internal static class D3SelectionMeasurement
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-11-08T00:00:00Z");

    internal static void Write(bool production)
    {
        var root = Directory.GetCurrentDirectory();
        var contentPath = production
            ? @"server\AFKRaiders.Server\Content\aside-pool-catalog.json"
            : @"tests\AFKRaiders.Server.Tests\Fixtures\aside-pool.fixture.json";
        using var contentStream = File.OpenRead(Path.Combine(root, contentPath));
        var poolContent = AsidePoolContent.Read(contentStream);
        var matchers = poolContent.ApprovedLines
            .Select(line => (line.Id, Pattern: RenderedPattern(line.Text)))
            .ToArray();
        var seeds = new[] { 101, 202, 303 };
        var traits = Enum.GetValues<RaiderPrimaryTrait>();
        var runs = new List<Comparison>();
        foreach (var trait in traits)
        foreach (var seed in seeds)
        {
            var off = Run(trait, seed, new DiaryAsideSelector(false, poolContent), matchers);
            var on = Run(trait, seed, new DiaryAsideSelector(true, poolContent), matchers);
            runs.Add(new Comparison(trait.ToString(), seed, off, on,
                off.AuthoritativeFingerprint == on.AuthoritativeFingerprint,
                off.EventLogFingerprint == on.EventLogFingerprint,
                off.RewardValue == on.RewardValue,
                off.Knockouts == on.Knockouts,
                off.Extractions == on.Extractions));
        }

        var summary = traits.Select(trait =>
        {
            var traitRuns = runs.Where(run => run.Trait == trait.ToString()).ToArray();
            return new
            {
                Trait = trait.ToString(),
                Seeds = seeds,
                Off = Aggregate(traitRuns.Select(run => run.Off)),
                On = Aggregate(traitRuns.Select(run => run.On)),
                GameplayIdentical = traitRuns.All(run => run.AuthoritativeIdentical
                    && run.EventLogsIdentical && run.RewardsIdentical
                    && run.KnockoutsIdentical && run.ExtractionsIdentical),
                AuthoritativeDifferences = traitRuns
                    .Where(run => !run.AuthoritativeIdentical)
                    .Select(run => new { run.Seed, Difference = FirstDifference(
                        run.Off.AuthoritativeJson, run.On.AuthoritativeJson) })
                    .ToArray(),
                EventLogsIdentical = traitRuns.All(run => run.EventLogsIdentical),
                RewardsIdentical = traitRuns.All(run => run.RewardsIdentical),
                KnockoutsIdentical = traitRuns.All(run => run.KnockoutsIdentical),
                ExtractionsIdentical = traitRuns.All(run => run.ExtractionsIdentical),
                PerSeed = traitRuns.Select(run => new
                {
                    run.Seed,
                    run.AuthoritativeIdentical,
                    run.EventLogsIdentical,
                    run.RewardsIdentical,
                    run.KnockoutsIdentical,
                    run.ExtractionsIdentical
                }).ToArray(),
                OffFingerprints = traitRuns.Select(run => run.Off.AuthoritativeFingerprint).ToArray(),
                OnFingerprints = traitRuns.Select(run => run.On.AuthoritativeFingerprint).ToArray()
            };
        }).ToArray();
        var firedLineIds = runs.SelectMany(run => run.On.Quotes)
            .Select(quote => quote.NewLineId)
            .Where(id => id is not null)
            .Cast<string>()
            .Distinct(StringComparer.Ordinal)
            .Order()
            .ToArray();
        var f3Lines = poolContent.ApprovedLines.Where(IsF3).ToArray();
        var f3Quotes = runs.SelectMany(run => run.On.Quotes)
            .Where(quote => quote.NewLineId is not null && IsF3Id(quote.NewLineId)).ToArray();
        var grammarSlotValues = GrammarSlotValues(runs.SelectMany(run => run.On.Journal));

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Setting = "DiaryVariety:NewPoolEnabled",
            Catalog = contentPath,
            Hours = 24,
            Seeds = seeds,
            Traits = traits.Select(trait => trait.ToString()).ToArray(),
            ApprovedLines = poolContent.ApprovedLines.Count,
            SelectionReadyLines = poolContent.ApprovedLines.Count(line => line.SelectionReady),
            OpportunityNames = poolContent.OpportunityNames.Count,
            FiredLineIds = firedLineIds,
            F3ApprovedLines = f3Lines.Length,
            F3SelectionReadyLines = f3Lines.Count(line => line.SelectionReady),
            F3FiredLineIds = f3Quotes.Select(quote => quote.NewLineId!)
                .Distinct(StringComparer.Ordinal).Order().ToArray(),
            F3NeverFired = f3Lines.Where(line =>
                    !f3Quotes.Any(quote => quote.NewLineId == line.Id))
                .Select(line => new
                {
                    line.Id,
                    Reason = NeverFiredReason(line, runs)
                }).ToArray(),
            F3MostUsedByTraitKind = f3Quotes.GroupBy(quote => (quote.Trait, quote.Kind))
                .OrderBy(group => group.Key.Trait, StringComparer.Ordinal)
                .ThenBy(group => group.Key.Kind, StringComparer.Ordinal)
                .Select(group => group.GroupBy(quote => (quote.NewLineId, quote.Text))
                    .OrderByDescending(lines => lines.Count())
                    .ThenBy(lines => lines.Key.NewLineId, StringComparer.Ordinal)
                    .ThenBy(lines => lines.Key.Text, StringComparer.Ordinal)
                    .Select(lines => new
                    {
                        Trait = group.Key.Trait,
                        Kind = group.Key.Kind,
                        Id = lines.Key.NewLineId,
                        Rendered = lines.Key.Text,
                        Count = lines.Count()
                    }).First()).ToArray(),
            F3ByKind = f3Quotes.GroupBy(quote => quote.Kind)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new
                {
                    Kind = group.Key,
                    NewPool = group.Count(),
                    DistinctNewLines = group.Select(quote => quote.NewLineId)
                        .Distinct(StringComparer.Ordinal).Count()
                }).ToArray(),
            Top20 = TopLinesByTrait(runs.SelectMany(run => run.On.Quotes), 20),
            F3Samples = F3Samples(f3Quotes, 30),
            NeverFiredEligibleLineIds = poolContent.ApprovedLines
                .Where(line => line.SelectionReady && !firedLineIds.Contains(line.Id, StringComparer.Ordinal))
                .Select(line => line.Id).Order().ToArray(),
            IneligibleLineIds = poolContent.ApprovedLines
                .Where(line => !line.SelectionReady).Select(line => line.Id).Order().ToArray(),
            GrammarSamples = poolContent.ApprovedLines.Where(line => line.SelectionReady)
                .OrderBy(line => line.Id, StringComparer.Ordinal)
                .Select(line => GrammarSample(line, grammarSlotValues)),
            Summary = summary
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static RunResult Run(RaiderPrimaryTrait trait, int seed, DiaryAsideSelector selector,
        IReadOnlyList<(string Id, Regex Pattern)> matchers)
    {
        var clock = new FixedTimeProvider(Start);
        var nextSeed = 0;
        var nextId = 0;
        var coordinator = new RaidCoordinator(clock, new TemplateRaidNarrator(), null,
            new TemplateNarrativeGenerator(), false,
            () => nextSeed++ == 0 ? (int)trait : seed * 1000 + nextSeed,
            seed, () => $"d3-{trait}-{seed}-{nextId++:D4}",
            BalanceExperimentArm.Arm3Baseline, selector);
        var enrolled = coordinator.EnrollHandler("raider-one", $"d3-{trait}-{seed}");
        if (enrolled.Projection.PrimaryTrait != trait.ToString())
            throw new InvalidOperationException($"Expected {trait}, got {enrolled.Projection.PrimaryTrait}.");
        for (var seconds = 0; seconds <= 24 * 3600; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
        }
        var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
        var journal = projection.FullJournal ??
            throw new InvalidOperationException("D3 measurement requires the full journal.");
        var quotes = MeasureQuotes(trait.ToString(), journal, matchers);
        return new RunResult(
            trait.ToString(),
            seed,
            journal.Count,
            quotes,
            journal.ToArray(),
            CanonicalProjection(projection),
            CanonicalJournal(journal),
            journal.Where(entry => entry.Kind == "ItemAllocated").Sum(entry => entry.ItemValue ?? 0),
            journal.Count(entry => entry.Kind == "KnockedOut"),
            journal.Count(entry => entry.Kind == "Extracted"));
    }

    private static object Aggregate(IEnumerable<RunResult> source)
    {
        var runs = source.ToArray();
        var quotes = runs.SelectMany(run => run.Quotes).ToArray();
        return new
        {
            Asides = quotes.Length,
            NewPoolUsed = quotes.Count(quote => quote.NewPool),
            Fallback = quotes.Count(quote => !quote.NewPool),
            Repeat20 = quotes.Count(quote => quote.Repeat20),
            Repeat50 = quotes.Count(quote => quote.Repeat50),
            Repeat20Share = Share(quotes.Count(quote => quote.Repeat20), quotes.Length),
            Repeat50Share = Share(quotes.Count(quote => quote.Repeat50), quotes.Length),
            TopSixShare = TopSixShare(quotes),
            ByKind = quotes.GroupBy(quote => quote.Kind)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new
                {
                    Kind = group.Key,
                    Total = group.Count(),
                    NewPool = group.Count(quote => quote.NewPool),
                    Fallback = group.Count(quote => !quote.NewPool),
                    DistinctNewLines = group.Select(quote => quote.NewLineId)
                        .Where(id => id is not null).Distinct().Count()
                }).ToArray(),
            DistinctNewLines = quotes.Select(quote => quote.NewLineId)
                .Where(id => id is not null).Distinct().Count(),
            NewLineIds = quotes.Select(quote => quote.NewLineId)
                .Where(id => id is not null).Distinct().Order().ToArray(),
            NewLineUses = quotes.Where(quote => quote.NewLineId is not null)
                .GroupBy(quote => quote.NewLineId!, StringComparer.Ordinal)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new { Id = group.Key, Count = group.Count() }).ToArray(),
            TopSixLines = TopLines(quotes, 6),
            RewardValue = runs.Sum(run => run.RewardValue),
            Knockouts = runs.Sum(run => run.Knockouts),
            Extractions = runs.Sum(run => run.Extractions)
        };
    }

    private static List<Quote> MeasureQuotes(string trait,
        IReadOnlyList<HandlerJournalEntryView> journal,
        IReadOnlyList<(string Id, Regex Pattern)> matchers)
    {
        var quotes = new List<Quote>();
        const string marker = "\nRaider: ";
        foreach (var entry in journal.OrderBy(entry => entry.Sequence))
        {
            var index = entry.Text.LastIndexOf(marker, StringComparison.Ordinal);
            if (index < 0) continue;
            var text = entry.Text[(index + marker.Length)..].Trim();
            var matches = matchers.Where(matcher => matcher.Pattern.IsMatch(text))
                .Select(matcher => matcher.Id).ToArray();
            if (matches.Length > 1)
                throw new InvalidOperationException($"Rendered aside matches multiple IDs: {string.Join(", ", matches)}");
            var newLineId = matches.SingleOrDefault();
            var eventText = entry.FactsText ??
                entry.Text[..index].TrimEnd();
            quotes.Add(new Quote(trait, entry.Sequence, entry.At, entry.Kind, eventText, text,
                newLineId is not null, newLineId,
                quotes.TakeLast(20).Any(previous => previous.Text == text),
                quotes.TakeLast(50).Any(previous => previous.Text == text)));
        }
        return quotes;
    }

    private static Regex RenderedPattern(string template)
    {
        var pattern = Regex.Split(template, @"(\{[A-Za-z]+\})")
            .Select(piece => piece.StartsWith('{') && piece.EndsWith('}')
                ? ".+?"
                : Regex.Escape(piece));
        return new Regex(@"\A" + string.Concat(pattern) + @"\z", RegexOptions.CultureInvariant);
    }

    private static double TopSixShare(IEnumerable<Quote> quotes)
    {
        var all = quotes.ToArray();
        return all.Length == 0 ? 0 : all.GroupBy(quote => quote.Text)
            .OrderByDescending(group => group.Count())
            .Take(6).Sum(group => group.Count()) / (double)all.Length;
    }

    private static object[] TopLines(IEnumerable<Quote> quotes, int count) =>
        quotes.GroupBy(quote => quote.Text)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Take(count)
            .Select(group => (object)new
            {
                Text = group.Key,
                Count = group.Count(),
                NewPool = group.Any(quote => quote.NewPool),
                LineIds = group.Select(quote => quote.NewLineId).Where(id => id is not null)
                    .Distinct(StringComparer.Ordinal).Order().ToArray()
            })
            .ToArray();

    private static object[] TopLinesByTrait(IEnumerable<Quote> quotes, int count) =>
        quotes.GroupBy(quote => (quote.Trait, quote.Text))
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key.Trait, StringComparer.Ordinal)
            .ThenBy(group => group.Key.Text, StringComparer.Ordinal)
            .Take(count)
            .Select(group => (object)new
            {
                Trait = group.Key.Trait,
                Text = group.Key.Text,
                Count = group.Count(),
                NewPool = group.Any(quote => quote.NewPool),
                LineIds = group.Select(quote => quote.NewLineId).Where(id => id is not null)
                    .Distinct(StringComparer.Ordinal).Order().ToArray()
            })
            .ToArray();

    private static object[] F3Samples(IEnumerable<Quote> source, int count)
    {
        var groups = source.GroupBy(quote => (quote.Trait, quote.Kind))
            .OrderBy(group => group.Key.Trait, StringComparer.Ordinal)
            .ThenBy(group => group.Key.Kind, StringComparer.Ordinal)
            .Select(group => group.OrderBy(quote => quote.At).ThenBy(quote => quote.Sequence).ToArray())
            .ToArray();
        var result = new List<object>();
        var round = 0;
        while (result.Count < count && groups.Any(group => round < group.Length))
        {
            foreach (var group in groups)
            {
                if (round >= group.Length) continue;
                var quote = group[round];
                result.Add(new
                {
                    quote.Trait,
                    quote.Kind,
                    quote.NewLineId,
                    Event = quote.EventText,
                    Aside = quote.Text
                });
                if (result.Count == count) break;
            }
            round++;
        }
        return result.ToArray();
    }

    private static bool IsF3(AsideLine line) => IsF3Id(line.Id);

    private static bool IsF3Id(string id) =>
        id.StartsWith("AD2-", StringComparison.Ordinal) ||
        id.StartsWith("PC2-", StringComparison.Ordinal) ||
        id.StartsWith("AS-", StringComparison.Ordinal) ||
        id.StartsWith("AC-", StringComparison.Ordinal);

    private static string NeverFiredReason(AsideLine line, IReadOnlyList<Comparison> runs)
    {
        var entries = runs.SelectMany(run => run.On.Journal)
            .Where(entry => entry.Kind == line.EventKind);
        if (line.Gate?.Type == "activity")
            entries = entries.Where(entry => entry.Activity == line.Gate.Value);
        if (!entries.Any())
            return line.Gate?.Type == "activity"
                ? $"No {line.EventKind} event with exact Activity '{line.Gate.Value}' occurred."
                : $"No {line.EventKind} event occurred.";
        return "Eligible events occurred, but the K=8 blend and LRU selection did not select this line in the cohort.";
    }

    private static double Share(int numerator, int denominator) =>
        denominator == 0 ? 0 : numerator / (double)denominator;

    private static Dictionary<string, string[]> GrammarSlotValues(
        IEnumerable<HandlerJournalEntryView> journal)
    {
        var values = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var entry in journal)
        {
            if (entry.FactsText is null) continue;
            var evt = new RaidEvent(entry.Sequence, entry.At, entry.Kind, ["grammar-speaker"],
                Location: entry.Location, Activity: entry.Activity, Destination: entry.Destination,
                DurationSeconds: entry.DurationSeconds, HealthDelta: entry.HealthDelta,
                RobotDamageDealt: entry.RobotDamageDealt, RobotDamageTaken: entry.RobotDamageTaken,
                RobotRemainingHealth: entry.RobotRemainingHealth, ItemName: entry.ItemName,
                ItemValue: entry.ItemValue, ItemInstanceId: entry.ItemInstanceId,
                OpportunityId: entry.OpportunityId, Reason: entry.Reason, ThreadId: entry.ThreadId,
                Channel: entry.Channel, OriginalText: entry.FactsText);
            var slots = DiarySlotExtractor.Extract(evt, "grammar-speaker");
            AddGrammarValue(values, entry.Kind, "location", slots.Location);
            AddGrammarValue(values, entry.Kind, "item", slots.Item);
            AddGrammarValue(values, entry.Kind, "source", slots.Source);
            AddGrammarValue(values, entry.Kind, "condition", slots.Condition);
            AddGrammarValue(values, entry.Kind, "robot", slots.Robot);
            AddGrammarValue(values, entry.Kind, "activity", slots.Activity);
            AddGrammarValue(values, entry.Kind, "opportunity", slots.Opportunity);
            AddGrammarValue(values, entry.Kind, "greedDirection", GrammarDirection(slots.GreedDirection));
            AddGrammarValue(values, entry.Kind, "moodDirection", GrammarDirection(slots.MoodDirection));
        }
        return values.ToDictionary(pair => pair.Key,
            pair => GrammarValueSample(pair.Value),
            StringComparer.Ordinal);
    }

    private static object GrammarSample(AsideLine line, IReadOnlyDictionary<string, string[]> values)
    {
        var samples = Enumerable.Range(0, 3).Select(index =>
        {
            var rendered = line.Text;
            foreach (var (slot, _) in line.RequiredSlots)
            {
                var candidates = values.GetValueOrDefault($"{line.EventKind}:{slot}", []);
                if (candidates.Length < 3) candidates = values.GetValueOrDefault(slot, candidates);
                if (candidates.Length == 0) return null;
                rendered = rendered.Replace($"{{{slot}}}", candidates[index % candidates.Length],
                    StringComparison.Ordinal);
            }
            return rendered;
        }).Where(sample => sample is not null).Cast<string>().ToArray();
        return new
        {
            line.Id,
            Slots = line.RequiredSlots.Keys.Order(StringComparer.Ordinal).ToArray(),
            ThreeRealValues = line.RequiredSlots.All(slot =>
            {
                var local = values.GetValueOrDefault($"{line.EventKind}:{slot.Key}", []);
                return (local.Length >= 3 ? local : values.GetValueOrDefault(slot.Key, local)).Length >= 3;
            }),
            Samples = samples
        };
    }

    private static void AddGrammarValue(Dictionary<string, List<string>> values,
        string eventKind, string slot, string? value)
    {
        if (value is null) return;
        if (!values.TryGetValue(slot, out var all))
            values.Add(slot, all = []);
        all.Add(value);
        var key = $"{eventKind}:{slot}";
        if (!values.TryGetValue(key, out var local))
            values.Add(key, local = []);
        local.Add(value);
    }

    private static string[] GrammarValueSample(List<string> values)
    {
        var distinct = values.Distinct(StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();
        if (distinct.Length >= 3) return distinct.Take(3).ToArray();
        if (distinct.Length == 0) return [];
        return values.OrderBy(value => value, StringComparer.Ordinal).Take(3).ToArray();
    }

    private static string? GrammarDirection(DiaryDirection? direction) => direction switch
    {
        DiaryDirection.Decreased => "down", DiaryDirection.Increased => "up", _ => null
    };

    private static string CanonicalProjection(HandlerProjection projection)
    {
        var node = JsonSerializer.SerializeToNode(projection)!;
        RemovePresentation(node);
        return CanonicalKettleIds(node.ToJsonString());
    }

    private static string CanonicalJournal(IReadOnlyList<HandlerJournalEntryView> journal)
    {
        var node = JsonSerializer.SerializeToNode(journal)!;
        RemovePresentation(node);
        return CanonicalKettleIds(node.ToJsonString());
    }

    private static void RemovePresentation(JsonNode node)
    {
        if (node is JsonValue value && value.TryGetValue<string>(out var text))
        {
            var index = text.IndexOf("\nRaider: ", StringComparison.Ordinal);
            if (index >= 0) node.ReplaceWith(text[..index]);
        }
        else if (node is JsonObject obj)
        {
            foreach (var key in new[] { "Text", "Flavor", "NarrativeSource", "EnrichmentStatus",
                "EnrichmentReason", "AccessToken", "DevelopmentAccessToken", "GeneratedAt",
                "DebriefSummary", "Highlights", "AarDebrief", "TopItemAppraisal", "Now", "Loadout",
                "ActionAvailability", "NextSignalAt", "RaidResult", "Display" })
                obj.Remove(key);
            foreach (var child in obj.ToArray())
                if (child.Value is not null) RemovePresentation(child.Value);
        }
        else if (node is JsonArray array)
            foreach (var child in array.ToArray())
                if (child is not null) RemovePresentation(child);
    }

    private static string CanonicalKettleIds(string text)
    {
        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        return Regex.Replace(text, @"wpn_tea_kettle_[a-f0-9]{5}(?![a-z0-9])", match =>
        {
            if (!ids.TryGetValue(match.Value, out var replacement))
                ids.Add(match.Value, replacement = $"starter-kettle-{ids.Count}");
            return replacement;
        });
    }

    private static string Fingerprint(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static string FirstDifference(string left, string right)
    {
        for (var index = 0; index < Math.Min(left.Length, right.Length); index++)
            if (left[index] != right[index])
                return $"{left[Math.Max(0, index - 80)..Math.Min(left.Length, index + 120)]}\n" +
                    $"{right[Math.Max(0, index - 80)..Math.Min(right.Length, index + 120)]}";
        return $"length {left.Length} != {right.Length}";
    }

    private sealed class FixedTimeProvider(DateTimeOffset initial) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = initial;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed record Quote(string Trait, long Sequence, DateTimeOffset At, string Kind,
        string EventText, string Text, bool NewPool, string? NewLineId, bool Repeat20, bool Repeat50);
    private sealed record RunResult(string Trait, int Seed, int JournalEntries,
        List<Quote> Quotes, HandlerJournalEntryView[] Journal, string AuthoritativeJson, string EventLogJson,
        int RewardValue, int Knockouts, int Extractions)
    {
        internal string AuthoritativeFingerprint => Fingerprint(AuthoritativeJson);
        internal string EventLogFingerprint => Fingerprint(EventLogJson);
    }
    private sealed record Comparison(string Trait, int Seed, RunResult Off, RunResult On,
        bool AuthoritativeIdentical, bool EventLogsIdentical, bool RewardsIdentical,
        bool KnockoutsIdentical, bool ExtractionsIdentical);
}
