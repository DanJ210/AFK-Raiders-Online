using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AFKRaiders.Server.AI;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

internal static class PacingMeasurement
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-11-30T00:00:00Z");
    private const int Hours = 24;

    internal static void Write(bool singleRaider = false)
    {
        var results = new List<PacingPair>();
        IReadOnlyList<RaiderPrimaryTrait> traits = singleRaider
            ? [RaiderPrimaryTrait.Cautious]
            : Enum.GetValues<RaiderPrimaryTrait>();
        int[] seeds = singleRaider ? [101] : [101, 202, 303];
        foreach (var trait in traits)
        foreach (var seed in seeds)
        {
            Console.Error.WriteLine($"Measuring {trait} seed {seed}...");
            var off = Run(trait, seed, pacingEnabled: false, captureExcerpt: seed == 101);
            var on = Run(trait, seed, pacingEnabled: true, captureExcerpt: seed == 101);
            results.Add(new PacingPair(
                trait.ToString(),
                seed,
                off,
                on,
                JsonSerializer.Serialize(off.CommittedEvents) == JsonSerializer.Serialize(on.CommittedEvents),
                JsonSerializer.Serialize(off.HubCommits) == JsonSerializer.Serialize(on.HubCommits),
                GameplayFingerprint(off.Projection) == GameplayFingerprint(on.Projection)));
        }

        var traitSummaries = results.GroupBy(pair => pair.Trait).Select(group =>
        {
            var off = group.Select(pair => pair.Off).ToArray();
            var on = group.Select(pair => pair.On).ToArray();
            return new
            {
                Trait = group.Key,
                Off = Summarize(off),
                On = Summarize(on),
                IdenticalEventLogs = group.All(pair => pair.EventLogsIdentical),
                IdenticalHubEvents = group.All(pair => pair.HubEventsIdentical),
                IdenticalGameplay = group.All(pair => pair.GameplayIdentical),
                Excerpt = group.First().On.Excerpt
            };
        }).ToArray();

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Start,
            Hours,
            Seeds = seeds,
            MeaningfulPersonalityThreshold =
                "Greed crosses a 10-point band or Mood changes the committed resilience tier floor(max(0, Mood) / 2).",
            TraitSummaries = traitSummaries,
            Pairs = results
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static PacingRun Run(RaiderPrimaryTrait trait, int seed, bool pacingEnabled, bool captureExcerpt)
    {
        var clock = new FixedClock(Start);
        var nextSeed = 0;
        var nextId = 0;
        var coordinator = new RaidCoordinator(
            clock,
            new TemplateRaidNarrator(),
            null,
            new TemplateNarrativeGenerator(),
            false,
            () => nextSeed++ == 0 ? (int)trait : seed * 1000 + nextSeed,
            seed,
            () => $"pacing-{trait}-{seed}-{nextId++:D4}",
            BalanceExperimentArm.Arm3Baseline,
            new DiaryAsideSelector(false),
            pacingEnabled);
        var enrolled = coordinator.EnrollHandler("raider-one", $"pacing-measure-{trait}-{seed}");
        var threadSamples = 0;
        var threadPresent = 0;
        var excerpt = new List<object>();
        var lastExcerptThread = string.Empty;
        var excerptStarted = false;
        var activeIntervals = new List<ActiveInterval>();
        var nullThreadSpans = new List<NullThreadSpan>();
        DateTimeOffset? activeSince = null;
        DateTimeOffset? nullSince = null;
        string? nullState = null;
        for (var seconds = 0; seconds <= Hours * 3600; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);
            var current = projection.CurrentThread ?? projection.Raid?.CurrentThread;
            threadSamples++;
            if (current is not null)
                threadPresent++;
            if (current is not null && activeSince is null)
            {
                activeSince = clock.Now;
                if (nullSince is { } nullStart)
                {
                    nullThreadSpans.Add(new NullThreadSpan(nullStart, clock.Now, nullState ?? "Unknown"));
                    nullSince = null;
                    nullState = null;
                }
            }
            else if (current is null && activeSince is { } intervalStart)
            {
                activeIntervals.Add(new ActiveInterval(intervalStart, clock.Now));
                activeSince = null;
            }
            if (current is null && nullSince is null)
            {
                nullSince = clock.Now;
                nullState = projection.IsHome
                    ? $"{projection.Status} / {projection.HubErrand ?? "no Hub errand"}"
                    : projection.Raid is { } raid
                        ? $"{raid.Status} / {string.Join(", ", raid.Players.Select(player =>
                            $"{player.Activity}@{player.Location}"))}"
                        : "No raid and no Home thread";
            }

            if (captureExcerpt && seconds >= 10 * 60 && seconds <= 40 * 60 && seconds % 60 == 0)
            {
                if (!excerptStarted)
                {
                    foreach (var entry in projection.FullJournal!
                        .Where(entry => entry.At >= Start.AddMinutes(10) && entry.At <= clock.Now))
                    {
                        excerpt.Add(new
                        {
                            Side = "Journal",
                            entry.At,
                            entry.Kind,
                            entry.Channel,
                            entry.Text
                        });
                    }
                    excerptStarted = true;
                }
                var threadKey = current is null
                    ? "<none>"
                    : $"{current.ThreadId}:{current.ProgressTicks}/{current.TotalTicks}:{current.Summary}";
                if (threadKey != lastExcerptThread)
                {
                    excerpt.Add(new
                    {
                        Side = "Thread",
                        At = clock.Now,
                        Thread = current?.Title,
                        current?.Kind,
                        current?.Location,
                        current?.Summary,
                        current?.ProgressTicks,
                        current?.TotalTicks,
                        Logs = current?.Logs.ToArray()
                    });
                    lastExcerptThread = threadKey;
                }
                foreach (var entry in projection.FullJournal!
                    .Where(entry => entry.At > clock.Now.AddMinutes(-1) && entry.At <= clock.Now))
                {
                    excerpt.Add(new
                    {
                        Side = "Journal",
                        entry.At,
                        entry.Kind,
                        entry.Channel,
                        entry.Text
                    });
                }
            }
        }

        var final = coordinator.GetHandlerProjection(enrolled.AccessToken);
        var journal = final.FullJournal!;
        var gaps = JournalGaps(journal, Start, Start.AddHours(Hours));
        var adjacentGaps = AdjacentJournalGaps(journal);
        var (activeRaidLongestSilence, homeLongestSilence) =
            LongestSilenceByContext(journal, Start, Start.AddHours(Hours));
        var visibleAsides = journal.Select(entry => Aside(entry.Text)).Where(text => text is not null).Cast<string>().ToArray();
        var visibleTemplates = journal.Select(entry => Aside(entry.Text) ?? entry.Text).ToArray();
        var telemetry = coordinator.GetDiaryPacingTelemetry(enrolled.AccessToken);
        if (activeSince is { } finalActiveSince)
            activeIntervals.Add(new ActiveInterval(finalActiveSince, clock.Now));
        if (nullSince is { } finalNullSince)
            nullThreadSpans.Add(new NullThreadSpan(finalNullSince, clock.Now, nullState ?? "Unknown"));
        var visibleTimes = journal.Select(entry => entry.At)
            .Concat(telemetry.Releases.Select(release => release.VisibleAt))
            .Concat(telemetry.ThreadLogs.Select(log => log.At))
            .Distinct()
            .ToArray();
        return new PacingRun(
            pacingEnabled,
            journal.Count,
            journal.Count(entry => entry.Channel == "Hub"),
            journal.Count(entry => entry.Channel != "Hub"),
            Percentile(gaps, 0.10),
            Percentile(gaps, 0.50),
            Percentile(gaps, 0.90),
            gaps.DefaultIfEmpty(0).Max(),
            LongestActiveThreadSilence(activeIntervals, visibleTimes),
            threadPresent / (double)threadSamples * 100,
            BurstWindows(telemetry.Releases),
            telemetry.Releases.Count(release => release.Burst),
            telemetry.Releases.Count,
            telemetry.QuietCapFires,
            telemetry.ThreadLogs.Count,
            RepeatRate(visibleAsides, 20),
            RepeatRate(visibleAsides, 50),
            TopLines(visibleAsides),
            final.Stats?.Total.ValueSecured ?? 0,
            final.Stats?.Total.KnockOuts ?? 0,
            final.Stats?.Total.Extractions ?? 0,
            coordinator.GetCommittedRaidEvents(enrolled.AccessToken),
            coordinator.GetHubActivityCommits(enrolled.AccessToken),
            final,
            excerpt.ToArray(),
            AggregateKinds([journal.GroupBy(entry => entry.Kind).ToDictionary(
                group => group.Key,
                group => group.Count(),
                StringComparer.Ordinal)]),
            AggregateKinds([telemetry.Releases.GroupBy(release => release.Kind).ToDictionary(
                group => group.Key,
                group => group.Count(),
                StringComparer.Ordinal)]),
            nullThreadSpans.ToArray(),
            HourlyCounts(journal),
            GapHistogram(gaps),
            journal.Count == 0
                ? 0
                : journal.Count(IsPriorityEntry) / (double)journal.Count * 100,
            RepeatRate(visibleTemplates, 30),
            adjacentGaps.Length == 0
                ? 0
                : adjacentGaps.Count(gap => gap < 45) /
                    (double)adjacentGaps.Length * 100,
            activeRaidLongestSilence,
            homeLongestSilence);
    }

    private static object Summarize(IReadOnlyList<PacingRun> runs) => new
    {
        JournalEntriesPerDay = Mean(runs.Select(run => run.JournalEntries)),
        RaidEntries = Mean(runs.Select(run => run.RaidEntries)),
        HubEntries = Mean(runs.Select(run => run.HubEntries)),
        P10Gap = Mean(runs.Select(run => run.P10Gap)),
        MedianGap = Mean(runs.Select(run => run.MedianGap)),
        P90Gap = Mean(runs.Select(run => run.P90Gap)),
        LongestSilence = runs.Max(run => run.LongestSilence),
        ActiveThreadLongestSilence = runs.Max(run => run.ActiveThreadLongestSilence),
        ThreadCoveragePercent = Mean(runs.Select(run => run.ThreadCoveragePercent)),
        BurstWindows = Mean(runs.Select(run => run.BurstWindows)),
        BurstReactions = Mean(runs.Select(run => run.BurstReactions)),
        PacingReleases = Mean(runs.Select(run => run.PacingReleases)),
        Sub45SecondGapSharePercent = runs.Average(run => run.Sub45SecondGapSharePercent),
        JournalKinds = AggregateKinds(runs.Select(run => run.JournalKinds)),
        ReleaseKinds = AggregateKinds(runs.Select(run => run.ReleaseKinds)),
        QuietCapFires = Mean(runs.Select(run => run.QuietCapFires)),
        ThreadLogLinesPerDay = Mean(runs.Select(run => run.ThreadLogLines)),
        RepeatPrevious20 = Mean(runs.Select(run => run.Repeat20Percent)),
        RepeatPrevious50 = Mean(runs.Select(run => run.Repeat50Percent)),
        Top10Lines = runs.SelectMany(run => run.TopLines)
            .GroupBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(group => new
            {
                Line = group.Key,
                Count = group.Sum(pair => pair.Value)
            })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Line, StringComparer.Ordinal)
            .Take(10)
            .ToArray(),
        NullThreadStates = runs.SelectMany(run => run.NullThreadSpans)
            .GroupBy(span => span.State, StringComparer.Ordinal)
            .Select(group => new
            {
                State = group.Key,
                Spans = group.Count(),
                TotalSeconds = group.Sum(span => (span.End - span.Start).TotalSeconds) / runs.Count,
                ShareOfNullTime = group.Sum(span => (span.End - span.Start).TotalSeconds) /
                    Math.Max(1, runs.Sum(run => run.NullThreadSpans.Sum(span =>
                        (span.End - span.Start).TotalSeconds))) * 100
            })
            .OrderByDescending(item => item.TotalSeconds)
            .ToArray(),
        VisibleEntriesPerHourMean = runs.Average(run => run.HourlyCounts.Average()),
        VisibleEntriesPerHourMin = runs.Min(run => run.HourlyCounts.Min()),
        VisibleEntriesPerHourMax = runs.Max(run => run.HourlyCounts.Max()),
        GapHistogram = runs.SelectMany(run => run.GapHistogram)
            .GroupBy(bucket => bucket.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Average(bucket => bucket.Value)),
        PriorityEntrySharePercent = runs.Average(run => run.PriorityEntrySharePercent),
        ActiveRaidLongestSilence = runs.Max(run => run.ActiveRaidLongestSilence),
        HomeLongestSilence = runs.Max(run => run.HomeLongestSilence),
        RepetitionPrevious30Percent = runs.Average(run => run.RepetitionPrevious30Percent),
        RewardValue = runs.Select(run => run.RewardValue).ToArray(),
        KnockedOut = runs.Select(run => run.KnockedOut).ToArray(),
        Extractions = runs.Select(run => run.Extracted).ToArray()
    };

    private static double Mean(IEnumerable<int> values) => values.Select(value => (double)value).Average();
    private static double Mean(IEnumerable<double> values) => values.Average();

    private static IReadOnlyDictionary<string, double> AggregateKinds(
        IEnumerable<IReadOnlyDictionary<string, int>> sources)
    {
        var values = sources.ToArray();
        return values
            .SelectMany(source => source.Keys)
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(
                kind => kind,
                kind => values.Average(source => source.GetValueOrDefault(kind, 0)),
                StringComparer.Ordinal);
    }

    private static IReadOnlyDictionary<string, double> AggregateKinds(
        IEnumerable<IReadOnlyDictionary<string, double>> sources)
    {
        var values = sources.ToArray();
        return values
            .SelectMany(source => source.Keys)
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(
                kind => kind,
                kind => values.Average(source => source.GetValueOrDefault(kind, 0)),
                StringComparer.Ordinal);
    }

    private static double Percentile(double[] values, double percentile)
    {
        if (values.Length == 0)
            return 0;
        Array.Sort(values);
        var index = (int)Math.Ceiling(percentile * values.Length) - 1;
        return values[Math.Clamp(index, 0, values.Length - 1)];
    }

    private static double[] JournalGaps(
        IReadOnlyList<HandlerJournalEntryView> entries,
        DateTimeOffset start,
        DateTimeOffset end)
    {
        var times = entries.Select(entry => entry.At).Order().ToList();
        if (times.Count == 0)
            return [(end - start).TotalSeconds];
        var result = new List<double> { (times[0] - start).TotalSeconds };
        result.AddRange(times.Zip(times.Skip(1), (left, right) => (right - left).TotalSeconds));
        result.Add((end - times[^1]).TotalSeconds);
        return result.ToArray();
    }

    private static double[] AdjacentJournalGaps(
        IReadOnlyList<HandlerJournalEntryView> entries) =>
        entries
            .Select(entry => entry.At)
            .Order()
            .Zip(entries.Select(entry => entry.At).Order().Skip(1),
                (left, right) => (right - left).TotalSeconds)
            .ToArray();

    private static int BurstWindows(IReadOnlyList<DiaryPacingRelease> releases)
    {
        var times = releases.Where(release => release.Burst).Select(release => release.VisibleAt).Order().ToArray();
        if (times.Length == 0)
            return 0;
        var count = 1;
        for (var index = 1; index < times.Length; index++)
            if (times[index] - times[index - 1] > TimeSpan.FromSeconds(90))
                count++;
        return count;
    }

    private static double LongestActiveThreadSilence(
        IReadOnlyList<ActiveInterval> intervals,
        IReadOnlyList<DateTimeOffset> visibleTimes)
    {
        var longest = 0d;
        foreach (var interval in intervals)
        {
            var points = visibleTimes
                .Where(at => at > interval.Start && at < interval.End)
                .Prepend(interval.Start)
                .Append(interval.End)
                .Order()
                .ToArray();
            for (var index = 1; index < points.Length; index++)
                longest = Math.Max(longest, (points[index] - points[index - 1]).TotalSeconds);
        }
        return longest;
    }

    private static double RepeatRate(string[] lines, int window) =>
        lines.Length == 0 ? 0 :
        lines.Select((line, index) => index >= 0 && lines
                .Skip(Math.Max(0, index - window)).Take(Math.Min(window, index))
                .Contains(line, StringComparer.Ordinal))
            .Count(repeat => repeat) / (double)lines.Length * 100;

    private static int[] HourlyCounts(IReadOnlyList<HandlerJournalEntryView> journal) =>
        Enumerable.Range(0, Hours)
            .Select(hour => journal.Count(entry =>
                entry.At >= Start.AddHours(hour) && entry.At < Start.AddHours(hour + 1)))
            .ToArray();

    private static IReadOnlyDictionary<string, double> GapHistogram(IReadOnlyList<double> gaps)
    {
        var counts = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            ["0-1 min"] = 0,
            ["1-2 min"] = 0,
            ["2-4 min"] = 0,
            ["4-5 min"] = 0,
            ["5+ min"] = 0
        };
        foreach (var gap in gaps)
        {
            var bucket = gap switch
            {
                < 60 => "0-1 min",
                < 120 => "1-2 min",
                < 240 => "2-4 min",
                < 300 => "4-5 min",
                _ => "5+ min"
            };
            counts[bucket]++;
        }
        return counts;
    }

    private static bool IsPriorityEntry(HandlerJournalEntryView entry) =>
        entry.Kind is "KnockedOut" or "Extracted" or "DeadlineExpired" or
            "FoundWeapon" or "HiddenPocketSalvaged" or "RaidAdmission" or
            "ReturnedHome" or "HandlerSupportAction" or "HandlerReadyUp" or
            "HiddenPocketDesignated" or "DutyEnabled" or "DutyPaused" or "Downed" or
            "RobotDefeated" or "RobotEscaped" ||
        entry.Kind == "ItemAllocated" && entry.ItemValue >= 150;

    private static (double Raid, double Home) LongestSilenceByContext(
        IReadOnlyList<HandlerJournalEntryView> journal,
        DateTimeOffset start,
        DateTimeOffset end)
    {
        var previous = start;
        var atHome = true;
        var raid = 0d;
        var home = 0d;
        foreach (var entry in journal.OrderBy(item => item.At))
        {
            var gap = (entry.At - previous).TotalSeconds;
            if (atHome)
                home = Math.Max(home, gap);
            else
                raid = Math.Max(raid, gap);
            if (entry.Kind == "RaidAdmission")
                atHome = false;
            else if (entry.Kind is "ReturnedHome" or "KnockedOut" or "KnockedOutReturn")
                atHome = true;
            previous = entry.At;
        }
        var finalGap = (end - previous).TotalSeconds;
        if (atHome)
            home = Math.Max(home, finalGap);
        else
            raid = Math.Max(raid, finalGap);
        return (raid, home);
    }

    private static IReadOnlyDictionary<string, int> TopLines(string[] lines) =>
        lines.GroupBy(line => line, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Count(),
                StringComparer.Ordinal);

    private static string? Aside(string text)
    {
        const string marker = "\nRaider: ";
        if (text.StartsWith("Raider: ", StringComparison.Ordinal))
            return text["Raider: ".Length..];
        var index = text.LastIndexOf(marker, StringComparison.Ordinal);
        return index < 0 ? null : text[(index + marker.Length)..];
    }

    private static string GameplayFingerprint(HandlerProjection projection)
    {
        var node = JsonSerializer.SerializeToNode(projection)!;
        RemovePresentation(node);
        var weaponIds = new Dictionary<string, string>(StringComparer.Ordinal);
        var json = Regex.Replace(node.ToJsonString(), @"wpn_tea_kettle_[a-f0-9]{5}(?![a-z0-9])",
            match =>
            {
                if (!weaponIds.TryGetValue(match.Value, out var id))
                    weaponIds.Add(match.Value, id = $"starter-kettle-{weaponIds.Count}");
                return id;
            });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }

    private static void RemovePresentation(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            foreach (var key in new[]
            {
                "FullJournal", "TechnicalJournal", "CurrentThread", "RecentThreads", "Comms", "Flavor",
                "NarrativeSource", "EnrichmentStatus", "EnrichmentReason", "GeneratedAt",
                "DebriefSummary", "Highlights", "AarDebrief", "TopItemAppraisal", "Now", "Loadout",
                "ActionAvailability", "NextSignalAt", "RaidResult", "Display"
            })
                obj.Remove(key);
            foreach (var child in obj.ToArray())
                if (child.Value is not null)
                    RemovePresentation(child.Value);
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array.ToArray())
                if (child is not null)
                    RemovePresentation(child);
        }
    }

    private sealed class FixedClock(DateTimeOffset initial) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = initial;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed record PacingPair(
        string Trait,
        int Seed,
        PacingRun Off,
        PacingRun On,
        bool EventLogsIdentical,
        bool HubEventsIdentical,
        bool GameplayIdentical);

    private sealed record PacingRun(
        bool PacingEnabled,
        int JournalEntries,
        int HubEntries,
        int RaidEntries,
        double P10Gap,
        double MedianGap,
        double P90Gap,
        double LongestSilence,
        double ActiveThreadLongestSilence,
        double ThreadCoveragePercent,
        int BurstWindows,
        int BurstReactions,
        int PacingReleases,
        int QuietCapFires,
        int ThreadLogLines,
        double Repeat20Percent,
        double Repeat50Percent,
        IReadOnlyDictionary<string, int> TopLines,
        int RewardValue,
        int KnockedOut,
        int Extracted,
        IReadOnlyList<RaidCoordinator.CommittedRaidEvent> CommittedEvents,
        IReadOnlyList<RaidCoordinator.HubActivityCommit> HubCommits,
        HandlerProjection Projection,
        IReadOnlyList<object> Excerpt,
        IReadOnlyDictionary<string, double> JournalKinds,
        IReadOnlyDictionary<string, double> ReleaseKinds,
        IReadOnlyList<NullThreadSpan> NullThreadSpans,
        int[] HourlyCounts,
        IReadOnlyDictionary<string, double> GapHistogram,
        double PriorityEntrySharePercent,
        double RepetitionPrevious30Percent,
        double Sub45SecondGapSharePercent,
        double ActiveRaidLongestSilence,
        double HomeLongestSilence);

    private sealed record ActiveInterval(DateTimeOffset Start, DateTimeOffset End);
    private sealed record NullThreadSpan(
        DateTimeOffset Start,
        DateTimeOffset End,
        string State);
}
