using AFKRaiders.Server.Domain;

using System.Globalization;
using System.Collections.Concurrent;
using System.Text;

namespace AFKRaiders.Server.Tests;

[Trait("Category", "Full")]
public sealed class LifeMeasurementTests
{
    private static readonly DateTimeOffset Start =
        new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly string[] Slots = ["raider-one", "raider-two"];

    [Fact]
    public void WriteMatchedSixtyFourSeedLifeOneAArmsWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable("AFK_LIFE1A_CSV");
        if (string.IsNullOrWhiteSpace(path))
            return;
        var seedCount = int.Parse(
            Environment.GetEnvironmentVariable("AFK_LIFE1A_SEEDS") ?? "64",
            CultureInfo.InvariantCulture);
        var armFilter = Environment.GetEnvironmentVariable("AFK_LIFE1A_ARM");
        var selectedArms = string.IsNullOrWhiteSpace(armFilter)
            ? Arm.All
            : Arm.All.Where(arm =>
                arm.Name.Equals(armFilter, StringComparison.Ordinal))
                .ToArray();
        if (selectedArms.Length == 0)
            throw new InvalidOperationException(
                $"AFK_LIFE1A_ARM '{armFilter}' does not match a measurement arm.");
        var work = selectedArms
            .SelectMany(arm => Enumerable.Range(0, seedCount)
                .Select(seed => (Arm: arm, Seed: seed)))
            .ToArray();
        var collected = new ConcurrentBag<EvidenceRow>();
        Parallel.ForEach(
            work,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Min(16, Environment.ProcessorCount)
            },
            item =>
            {
                foreach (var row in Run(item.Seed, item.Arm))
                    collected.Add(row);
            });
        var rows = collected
            .OrderBy(row => row.Arm, StringComparer.Ordinal)
            .ThenBy(row => row.Seed)
            .ThenBy(row => row.Slot, StringComparer.Ordinal)
            .ToArray();
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(
            fullPath,
            BuildCsv(rows),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    [Fact]
    public void WriteRealTwentyMinuteDiaryExcerptWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable("AFK_LIFE1A_DIARY");
        if (string.IsNullOrWhiteSpace(path))
            return;
        var run = RunCoordinator(101, new Arm("G6-only", true, false), 20 * 60);
        var projection = run.Coordinator.GetHandlerProjection(
            run.Handlers[0].AccessToken);
        var includeAll = string.Equals(
            Environment.GetEnvironmentVariable("AFK_LIFE1A_DIARY_ALL"),
            "true",
            StringComparison.OrdinalIgnoreCase);
        var entries = projection.FullJournal!
            .Where(entry => entry.At <= Start.AddMinutes(20))
            .Where(entry =>
                includeAll ||
                entry.Kind == "LifeDecision" ||
                entry.EventPresentation?.DiarySummaryAllowed == true)
            .OrderBy(entry => entry.At)
            .ThenBy(entry => entry.Sequence);
        var sb = new StringBuilder();
        foreach (var entry in entries)
            sb.AppendLine(
                $"{(entry.At - Start).TotalMinutes,5:0.00}m " +
                $"{entry.Kind}: {entry.Text.Replace("\n", " ", StringComparison.Ordinal)}");
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, sb.ToString());
    }

    [Fact]
    public void WriteFourSeedSearchEligibilityDiagnosisWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable("AFK_LIFE1A_DIAGNOSIS");
        if (string.IsNullOrWhiteSpace(path))
            return;
        var sb = new StringBuilder(
            "seed,slot,tick,location,activity,area_beat,search_eligible," +
            "search_score,reason,selected\n");
        foreach (var seed in new[] { 101, 202, 303, 404 })
        {
            var observations = new List<LifeDecisionTickDiagnostic>();
            var simulation = new RaidSimulation(
                $"life-diagnosis-{seed}",
                Start,
                seed,
                narrator: null,
                catalog: null,
                useTableBackedLoot: false,
                fastPacing: false,
                riskReward: true,
                danger: "Medium",
                conditionMomentum: 0,
                balanceExperimentArm: BalanceExperimentArm.Arm3Baseline,
                lifeOptions: new LifeDecisionOptions(true, false),
                lifeDecisionObserver: observations.Add);
            simulation.AddAutonomousRaider("a", "raider-one", Start);
            simulation.AddAutonomousRaider("b", "raider-two", Start);
            simulation.Advance(Start.AddMinutes(60));
            var projections = new Dictionary<string, RaidProjection>(
                StringComparer.Ordinal)
            {
                ["raider-one"] = simulation.Project("a", Start.AddMinutes(60)),
                ["raider-two"] = simulation.Project("b", Start.AddMinutes(60))
            };
            foreach (var observation in observations)
            {
                var selected = projections[observation.Slot].Events
                    .LastOrDefault(evt =>
                        evt.At == observation.At &&
                        evt.ChoiceOrOutcomeToken is "search_here" or
                            "move_adjacent" or "join_nearby" or
                            "begin_extraction")
                    ?.ChoiceOrOutcomeToken ?? "none";
                sb.AppendLine(string.Join(',',
                    seed,
                    observation.Slot,
                    (observation.At - Start).TotalSeconds.ToString(
                        "0", CultureInfo.InvariantCulture),
                    Csv(observation.Location),
                    Csv(observation.Activity),
                    observation.AreaBeat,
                    observation.SearchEligible.ToString().ToLowerInvariant(),
                    observation.SearchScore,
                    observation.Reason,
                    selected));
            }
        }
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(
            fullPath,
            sb.ToString(),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static string Csv(string value) =>
        value.IndexOfAny([',', '"', '\n']) >= 0
            ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : value;

    private static IReadOnlyList<EvidenceRow> Run(int seed, Arm arm)
    {
        var hours = int.Parse(
            Environment.GetEnvironmentVariable("AFK_LIFE1A_HOURS") ?? "96",
            CultureInfo.InvariantCulture);
        var run = RunCoordinator(seed, arm, hours * 3600);
        var rows = new List<EvidenceRow>();
        foreach (var handler in run.Handlers)
        {
            var projection = run.Coordinator.GetHandlerProjection(
                handler.AccessToken);
            var telemetry = run.Coordinator.GetSettlementTelemetry(
                handler.AccessToken);
            var records = telemetry.Records;
            var records24 = records
                .Where(record => record.SettledAt < Start.AddHours(24))
                .ToArray();
            var records48 = records
                .Where(record => record.SettledAt < Start.AddHours(48))
                .ToArray();
            var extractedAges = records
                .Where(record =>
                    !record.Sample.KnockedOut &&
                    record.AdmittedAt.HasValue)
                .Select(record =>
                    (record.SettledAt - record.AdmittedAt!.Value).TotalSeconds)
                .Order()
                .ToArray();
            var delays = records
                .Where(record => record.Sample.KnockedOut)
                .SelectMany(record => records
                    .Where(next =>
                        next.SettledAt > record.SettledAt &&
                        next.AdmittedAt.HasValue &&
                        next.AdmittedAt.Value >= record.SettledAt)
                    .Take(1)
                    .Select(next =>
                        (next.AdmittedAt!.Value - record.SettledAt)
                            .TotalSeconds));
            var observedDecisions = run.Decisions[projection.Slot];
            var danger = projection.Stats!.ByDanger.ToDictionary(
                item => item.Danger,
                StringComparer.Ordinal);
            var netCredits = telemetry.FinalCoins -
                500 +
                telemetry.FinalAssetValue -
                telemetry.InitialAssetValue;
            rows.Add(new EvidenceRow(
                seed,
                arm.Name,
                projection.Slot,
                records.Count / (hours / 24.0),
                netCredits / (hours / 24.0),
                records.Count(record => record.Sample.KnockedOut),
                records24.Count(record => record.Sample.KnockedOut),
                records48.Count(record => record.Sample.KnockedOut),
                records.Count(record =>
                    record.Sample.KnockedOut &&
                    record.SettledAt >= Start.AddHours(24) &&
                    record.SettledAt < Start.AddHours(48)),
                records.Count(record =>
                    record.Sample.KnockedOut &&
                    record.SettledAt >= Start.AddHours(48)),
                extractedAges.Length == 0 ? 0 : extractedAges.Average(),
                extractedAges.Length == 0 ? 0 : Median(extractedAges),
                records.Count(record =>
                    record.Sample.KnockedOut &&
                    record.Sample.KnockOutCause?.Contains(
                        "deadline",
                        StringComparison.OrdinalIgnoreCase) == true),
                danger.GetValueOrDefault("Low")?.Raids ?? 0,
                danger.GetValueOrDefault("Low")?.KnockOuts ?? 0,
                danger.GetValueOrDefault("Medium")?.Raids ?? 0,
                danger.GetValueOrDefault("Medium")?.KnockOuts ?? 0,
                danger.GetValueOrDefault("High")?.Raids ?? 0,
                danger.GetValueOrDefault("High")?.KnockOuts ?? 0,
                records.Sum(record => record.Sample.ValueSecured),
                delays.Any() ? delays.Average() : 0,
                observedDecisions["search_here"],
                observedDecisions["move_adjacent"],
                observedDecisions["join_nearby"],
                observedDecisions["begin_extraction"],
                observedDecisions["below10_attempts"],
                observedDecisions["below10_successes"],
                observedDecisions["g6_attempts"],
                observedDecisions["g6_successes"]));
        }
        return rows;
    }

    private static CoordinatorRun RunCoordinator(
        int seed,
        Arm arm,
        int seconds)
    {
        var clock = new MeasurementClock();
        var nextSeed = seed;
        var nextId = 0;
        var coordinator = new RaidCoordinator(
            clock,
            narrator: null,
            catalog: null,
            narrativeGenerator: null,
            fastPacing: false,
            nextSeed: () => nextSeed++,
            traderSeed: seed,
            nextId: () => $"life{seed}x{nextId++:D4}",
            balanceExperimentArm: BalanceExperimentArm.Arm3Baseline,
            lifeOptions: new LifeDecisionOptions(
                arm.Enabled,
                arm.Below10));
        var handlers = Slots.Select(coordinator.EnrollHandler).ToArray();
        var decisions = handlers.ToDictionary(
            handler => handler.Projection.Slot,
            _ => new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["search_here"] = 0,
                ["move_adjacent"] = 0,
                ["join_nearby"] = 0,
                ["begin_extraction"] = 0,
                ["below10_attempts"] = 0,
                ["below10_successes"] = 0,
                ["g6_attempts"] = 0,
                ["g6_successes"] = 0
            },
            StringComparer.Ordinal);
        var seenDecisionEvents = handlers.ToDictionary(
            handler => handler.Projection.Slot,
            _ => new HashSet<string>(StringComparer.Ordinal),
            StringComparer.Ordinal);
        for (var elapsed = 0; elapsed <= seconds; elapsed += 300)
        {
            clock.Now = Start.AddSeconds(elapsed);
            coordinator.AdvanceRaids();
            foreach (var handler in handlers)
            {
                var projection = coordinator.GetHandlerProjection(
                    handler.AccessToken);
                foreach (var entry in projection.FullJournal!)
                {
                    var observedChoice =
                        entry.ChoiceOrOutcomeToken == "search_here"
                            ? entry.Kind is "Search" or "ActivityInterrupted"
                            : entry.Kind == "LifeDecision" &&
                                entry.ChoiceOrOutcomeToken is
                                    "move_adjacent" or "join_nearby" or
                                    "begin_extraction";
                    var decisionIdentity =
                        entry.ChoiceOrOutcomeToken == "search_here"
                            ? $"search:{entry.RaidId}:{entry.OpportunityId}"
                            : entry.SourceEventId;
                    if (observedChoice &&
                        seenDecisionEvents[projection.Slot].Add(
                            decisionIdentity))
                        decisions[projection.Slot][
                            entry.ChoiceOrOutcomeToken!]++;
                    if (entry.Kind is not ("ExtractionAttemptFailed" or
                            "LifeDecision") ||
                        !seenDecisionEvents[projection.Slot].Add(
                            $"attempt:{entry.SourceEventId}"))
                        continue;
                    var success = entry.Kind == "LifeDecision" &&
                        entry.ChoiceOrOutcomeToken == "begin_extraction";
                    if (entry.Reason == "below_10_guard")
                    {
                        decisions[projection.Slot]["below10_attempts"]++;
                        if (success)
                            decisions[projection.Slot]["below10_successes"]++;
                    }
                    else if (entry.Reason is "g6" or "stay_go")
                    {
                        decisions[projection.Slot]["g6_attempts"]++;
                        if (success)
                            decisions[projection.Slot]["g6_successes"]++;
                    }
                }
            }
        }
        return new CoordinatorRun(coordinator, handlers, decisions);
    }

    private static double Median(double[] ordered)
    {
        if (ordered.Length == 0)
            return 0;
        var middle = ordered.Length / 2;
        return ordered.Length % 2 == 0
            ? (ordered[middle - 1] + ordered[middle]) / 2
            : ordered[middle];
    }

    private static string BuildCsv(IReadOnlyList<EvidenceRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(
            "seed,arm,slot,raids_per_day,credits_per_day,knockouts_96h," +
            "knockouts_24h,knockouts_48h,knockouts_24_48h,knockouts_48_96h," +
            "mean_extraction_age_s,median_extraction_age_s," +
            "nuke_deaths,low_raids,low_knockouts,medium_raids,medium_knockouts," +
            "high_raids,high_knockouts,carry_out_value,ko_to_next_depart_delay_s," +
            "search_here,move_adjacent,join_nearby,begin_extraction," +
            "below10_attempts,below10_successes,g6_attempts,g6_successes,absent_handler");
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(',',
                row.Seed.ToString(CultureInfo.InvariantCulture),
                row.Arm,
                row.Slot,
                row.RaidsPerDay.ToString("0.###", CultureInfo.InvariantCulture),
                row.CreditsPerDay.ToString("0.###", CultureInfo.InvariantCulture),
                row.Knockouts96h,
                row.Knockouts24h,
                row.Knockouts48h,
                row.Knockouts24To48h,
                row.Knockouts48To96h,
                row.MeanExtractionAgeSeconds.ToString("0.###", CultureInfo.InvariantCulture),
                row.MedianExtractionAgeSeconds.ToString("0.###", CultureInfo.InvariantCulture),
                row.NukeDeaths,
                row.LowRaids,
                row.LowKnockouts,
                row.MediumRaids,
                row.MediumKnockouts,
                row.HighRaids,
                row.HighKnockouts,
                row.CarryOutValue,
                row.KoToNextDepartDelaySeconds.ToString("0.###", CultureInfo.InvariantCulture),
                row.SearchHere,
                row.MoveAdjacent,
                row.JoinNearby,
                row.BeginExtraction,
                row.Below10Attempts,
                row.Below10Successes,
                row.G6Attempts,
                row.G6Successes,
                "true"));
        }
        return sb.ToString();
    }

    private sealed record Arm(string Name, bool Enabled, bool Below10)
    {
        internal static readonly Arm[] All =
        [
            new("Current-control", false, false),
            new("G6-only", true, false),
            new("G6-plus-below-10", true, true)
        ];
    }

    private sealed record CoordinatorRun(
        RaidCoordinator Coordinator,
        IReadOnlyList<EnrolledHandler> Handlers,
        IReadOnlyDictionary<string, Dictionary<string, int>> Decisions);

    private sealed record EvidenceRow(
        int Seed,
        string Arm,
        string Slot,
        double RaidsPerDay,
        double CreditsPerDay,
        int Knockouts96h,
        int Knockouts24h,
        int Knockouts48h,
        int Knockouts24To48h,
        int Knockouts48To96h,
        double MeanExtractionAgeSeconds,
        double MedianExtractionAgeSeconds,
        int NukeDeaths,
        int LowRaids,
        int LowKnockouts,
        int MediumRaids,
        int MediumKnockouts,
        int HighRaids,
        int HighKnockouts,
        int CarryOutValue,
        double KoToNextDepartDelaySeconds,
        int SearchHere,
        int MoveAdjacent,
        int JoinNearby,
        int BeginExtraction,
        int Below10Attempts,
        int Below10Successes,
        int G6Attempts,
        int G6Successes);

    private sealed class MeasurementClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = Start;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
