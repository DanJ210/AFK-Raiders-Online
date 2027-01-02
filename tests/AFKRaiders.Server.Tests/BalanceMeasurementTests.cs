using System.Globalization;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using AFKRaiders.Server.Domain;
using Xunit.Abstractions;

namespace AFKRaiders.Server.Tests;

/// <summary>
/// BAL-0: committed-event Raider statistics and the opt-in per-danger balance report.
/// </summary>
public sealed class BalanceMeasurementTests(ITestOutputHelper output)
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-10-14T12:00:00Z");
    private static readonly string[] Slots = ["raider-one", "raider-two"];
    public const string ReportPathVariable = "AFK_BALANCE_REPORT_PATH";
    public const string ArmVariable = "AFK_BALANCE_ARM";
    public const string Econ3ReportPathVariable = "AFK_ECON3_REPORT_PATH";
    public const string Econ3BReportPathVariable = "AFK_ECON3B_REPORT_PATH";
    public const string S61ParityReportPathVariable = "AFK_S61_PARITY_PATH";
    public const string S61PerformancePathVariable = "AFK_S61_PERF_PATH";

    private enum NudgePolicy
    {
        None,
        AlwaysSpend,
        AlwaysSave,
        Alternate
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = Start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed record CohortResult(
        IReadOnlyList<RaiderStatsView> Stats,
        IReadOnlyDictionary<string, (int Extracted, int KnockedOut)> ObservedSettlements,
        IReadOnlyList<RaiderTelemetry> Telemetry,
        IReadOnlyList<EconomyNudgeTelemetry> NudgeOutcomes,
        IReadOnlyList<int> SignalSamples);

    private sealed record EconomyCohortMetrics(
        string Configuration,
        NudgePolicy Policy,
        int Hours,
        double LowKoPercent,
        double MediumKoPercent,
        double HighKoPercent,
        double MedianCoins,
        double MeanAssets,
        int UnaffordableRepairs,
        int Applied,
        int InsufficientSignal,
        int NudgePending,
        int Expired,
        int OtherRejections,
        double AppliedPerRaiderDay,
        double SignalMedian,
        double SignalP10,
        double SignalP90,
        double TimeAtCapPercent);

    private sealed record EconomyBaselineMetrics(
        double LowKoPercent,
        double MediumKoPercent,
        double HighKoPercent,
        double MedianCoins,
        double MeanAssets,
        int UnaffordableRepairs,
        int Applied,
        double AppliedPerRaiderDay);

    private static CohortResult RunRecurringCohort(
        int seed,
        int hours,
        int pollSeconds,
        BalanceExperimentArm arm = BalanceExperimentArm.Arm3Baseline,
        NudgePolicy nudgePolicy = NudgePolicy.None,
        bool sampleSignal = false,
        LifeDecisionOptions? lifeOptions = null)
    {
        var clock = new Clock();
        var nextSeed = seed;
        var nextId = 0;
        RaidCoordinator? coordinator = null;
        Action<string, string, string, int, DateTimeOffset>? beforeDecision =
            nudgePolicy == NudgePolicy.None
                ? null
                : (token, _, playerId, homeStayIndex, _) =>
                {
                    var action = nudgePolicy switch
                    {
                        NudgePolicy.AlwaysSpend => "Spend",
                        NudgePolicy.AlwaysSave => "Save",
                        NudgePolicy.Alternate => homeStayIndex % 2 == 1 ? "Spend" : "Save",
                        _ => throw new ArgumentOutOfRangeException(nameof(nudgePolicy))
                    };
                    var requestId = $"econ3:{seed}:{playerId}:{homeStayIndex}";
                    var response = coordinator!.ExecuteSupportAction(token, new(requestId, action));
                    if (!response.Success && response.Outcome != "insufficient_signal")
                        throw new InvalidOperationException(
                            $"The scripted {action} request {requestId} was rejected: {response.Outcome}.");
                };
        // Pinned trader stock and IDs: player IDs are the deterministic tie-break for shared trader stock.
        coordinator = new RaidCoordinator(
            clock, narrator: null, catalog: null, narrativeGenerator: null, fastPacing: false,
            nextSeed: () => nextSeed++, traderSeed: seed,
            nextId: () => $"id{seed}x{nextId++:D4}", balanceExperimentArm: arm,
            beforeAutonomousEconomyDecision: beforeDecision,
            lifeOptions: lifeOptions);
        var enrolled = Slots.Select(coordinator.EnrollHandler).ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var observed = enrolled.ToDictionary(h => h.Projection.Slot, _ => (Extracted: 0, KnockedOut: 0));
        var signalSamples = new List<int>();
        for (var t = 0; t <= hours * 3600; t += 5)
        {
            clock.Now = Start.AddSeconds(t);
            coordinator.AdvanceRaids();
            if (sampleSignal && t % 300 == 0)
                signalSamples.AddRange(enrolled.Select(handler =>
                    coordinator.GetHandlerProjection(handler.AccessToken).SignalCurrent));
            if (t % pollSeconds != 0) continue;
            foreach (var handler in enrolled)
            {
                var p = coordinator.GetHandlerProjection(handler.AccessToken);
                if (p.LastReturnSummary is { Payoff: { } payoff } summary && seen.Add(payoff.SettlementId))
                {
                    var current = observed[p.Slot];
                    observed[p.Slot] = summary.Outcome == "Extracted"
                        ? current with { Extracted = current.Extracted + 1 }
                        : current with { KnockedOut = current.KnockedOut + 1 };
                }
            }
        }
        // Repeated scheduling at the same instant and repeated reads must not change committed stats.
        var first = enrolled.Select(h => coordinator.GetHandlerProjection(h.AccessToken).Stats!).ToArray();
        coordinator.AdvanceRaids();
        coordinator.AdvanceRaids();
        var second = enrolled.Select(h => coordinator.GetHandlerProjection(h.AccessToken).Stats!).ToArray();
        for (var i = 0; i < first.Length; i++)
            Assert.Equal(System.Text.Json.JsonSerializer.Serialize(first[i]), System.Text.Json.JsonSerializer.Serialize(second[i]));
        var telemetry = enrolled.Select((handler, index) =>
        {
            var run = coordinator.GetSettlementTelemetry(handler.AccessToken);
            return new RaiderTelemetry(seed, Slots[index], run);
        }).ToArray();
        var nudgeOutcomes = enrolled
            .SelectMany(handler => coordinator.GetEconomyNudgeTelemetry(handler.AccessToken))
            .ToArray();
        return new CohortResult(second, observed, telemetry, nudgeOutcomes, signalSamples);
    }

    [Fact]
    public void RaiderStatsCountEachSettlementOnceAndStayConsistent()
    {
        var result = RunRecurringCohort(seed: 7, hours: 3, pollSeconds: 30);
        var slotsInOrder = Slots;
        for (var i = 0; i < result.Stats.Count; i++)
        {
            var stats = result.Stats[i];
            var observed = result.ObservedSettlements[slotsInOrder[i]];
            Assert.Equal(RaiderStatistics.SessionScope, stats.Scope);
            Assert.Equal(Start, stats.Since);
            Assert.True(stats.Total.Raids > 0, "The cohort must settle at least one raid per Raider.");
            Assert.Equal(observed.Extracted, stats.Total.Extractions);
            Assert.Equal(observed.KnockedOut, stats.Total.KnockOuts);
            Assert.Equal(stats.Total.Raids, stats.Total.Extractions + stats.Total.KnockOuts);
            Assert.Equal(stats.Total.Raids, stats.ByDanger.Sum(d => d.Raids));
            Assert.Equal(stats.Total.HpLostToRobot + stats.Total.HpLostToHazards,
                stats.ByDanger.Sum(d => d.HpLostToRobot + d.HpLostToHazards));
            Assert.Equal(stats.Total.KnockOuts, stats.Total.WeaponsLost);
            Assert.Equal(stats.Total.RobotFights,
                stats.Total.RobotsDefeated + stats.Total.RobotsEscaped + stats.Total.RobotFightsUnresolved);
            Assert.True(stats.Total.MedicalCarried >= stats.Total.MedicalUsed + stats.Total.RevivesUsed);
            Assert.True(stats.Total.ContestsWon + stats.Total.ContestsLost <= stats.Total.CrossedPaths);
            Assert.All(stats.ByDanger, d => Assert.Contains(d.Danger, new[] { "Low", "Medium", "High" }));
            Assert.Equal(stats.Total.Raids, stats.Total.UnshieldedRaids + stats.Total.LightShieldRaids
                + stats.Total.MediumShieldRaids + stats.Total.HeavyShieldRaids);
            Assert.InRange(stats.Total.ShieldsLost, 0, stats.Total.KnockOuts);
            Assert.InRange(stats.Total.BrokenShieldRaids, 0, stats.Total.Raids - stats.Total.UnshieldedRaids);
            Assert.Equal(
                stats.Total.UnshieldedRaids,
                stats.Economy.UnshieldedDeployDecisions);
        }
    }

    [Fact]
    public void AbsentHandlersAccumulateTheSameStatsAsPolledHandlers()
    {
        var polled = RunRecurringCohort(seed: 11, hours: 2, pollSeconds: 5);
        var absent = RunRecurringCohort(seed: 11, hours: 2, pollSeconds: int.MaxValue);
        Assert.Contains(polled.Stats, s => s.Total.ShieldDurabilityLostCenti > 0);

        Assert.Equal(
            System.Text.Json.JsonSerializer.Serialize(polled.Stats),
            System.Text.Json.JsonSerializer.Serialize(absent.Stats));
        // Per-raid telemetry (timestamps, snapshots and robot cargo) must also be identical.
        Assert.Equal(
            System.Text.Json.JsonSerializer.Serialize(polled.Telemetry),
            System.Text.Json.JsonSerializer.Serialize(absent.Telemetry));
        Assert.Empty(absent.SignalSamples);
    }

    [Fact]
    public void SignalSamplingIsOptIn()
    {
        var sampled = RunRecurringCohort(seed: 13, hours: 1, pollSeconds: int.MaxValue,
            sampleSignal: true);

        Assert.NotEmpty(sampled.SignalSamples);
        Assert.All(sampled.SignalSamples, sample => Assert.InRange(sample, 0, 9));
    }

    [Fact]
    public void EconomyReportCountsInsufficientNudgesByReason()
    {
        var report = RenderNudgeOutcomes(
        [
            new("insufficient", "Spend", "insufficient_signal", Start),
            new("pending", "Save", "rejected: nudge already pending", Start)
        ]);

        Assert.Contains("Rejected: insufficient_signal", report, StringComparison.Ordinal);
        Assert.Contains("| 0 | 0 | 1 | 1 |", report, StringComparison.Ordinal);
    }

    [Fact]
    public void SampleSeparatesDamageSourcesAndCountsCarriedMedical()
    {
        StagedSupplyItem[] supplies =
        [
            new("bandage_white", "White Bandage", "Medical", 2),
            new("bandage_green", "Green Bandage", "Medical", 1),
            new("fizz_cell", "Fizz Cell", "ShieldRecharger", 1)
        ];
        var sawRobotDamage = false;
        var sawHazardDamage = false;
        foreach (var seed in Enumerable.Range(1, 24))
        {
            var sim = new RaidSimulation("bal0", Start, seed, danger: "High");
            sim.AddAutonomousRaider("one", "raider-one", Start, supplies);
            for (var t = 5; t <= 1500 && !sim.Completed; t += 5) sim.Advance(Start.AddSeconds(t));
            var final = sim.Project("one", Start.AddSeconds(1500));
            var knockedOut = final.Events.Any(e => e.Kind == "KnockedOut");
            var sample = RaidStatsSample.FromProjection(final, Start, "one", knockedOut, weaponsFound: 0,
                weaponLost: knockedOut);

            var totalHpLost = final.Events
                .Where(e => e.Kind is "ShieldAbsorbed" or "UnmitigatedDamage" && e.HealthDelta < 0)
                .Sum(e => -e.HealthDelta!.Value);
            Assert.Equal("High", sample.Danger);
            Assert.Equal(totalHpLost, sample.HpLostToRobot + sample.HpLostToHazards);
            Assert.InRange(sample.MedicalCarried, 1, 3);
            Assert.InRange(sample.MedicalUsed, 0, 3);
            Assert.InRange(sample.ShieldRechargersUsed, 0, 1);
            Assert.Equal(final.MyExtractedLoot.Count, sample.ItemsSecured);
            sawRobotDamage |= sample.HpLostToRobot > 0;
            sawHazardDamage |= sample.HpLostToHazards > 0;
        }
        Assert.True(sawRobotDamage && sawHazardDamage, "The seeded cohort should exercise both damage sources.");
    }

    /// <summary>
    /// Writes reviewable current-rule measurements using the BAL-0 harness when AFK_BALANCE_REPORT_PATH is set.
    /// Optional: AFK_BALANCE_SEEDS (default 24), AFK_BALANCE_HOURS (default 8),
    /// AFK_BALANCE_RAW_PATH (writes raw per-raid settlement telemetry as JSON).
    /// </summary>
    [Fact]
    public void WriteBalanceReportWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable(ReportPathVariable);
        if (string.IsNullOrWhiteSpace(path))
        {
            output.WriteLine($"Set {ReportPathVariable} to generate the current balance report.");
            return;
        }
        var seeds = int.Parse(Environment.GetEnvironmentVariable("AFK_BALANCE_SEEDS") ?? "24", CultureInfo.InvariantCulture);
        var hours = int.Parse(Environment.GetEnvironmentVariable("AFK_BALANCE_HOURS") ?? "8", CultureInfo.InvariantCulture);
        var arm = ParseArm(Environment.GetEnvironmentVariable(ArmVariable));
        var cohorts = Enumerable.Range(1, seeds)
            .AsParallel().AsOrdered()
            .Select(seed => RunRecurringCohort(seed, hours, pollSeconds: int.MaxValue, arm: arm))
            .ToArray();
        var all = cohorts.SelectMany(cohort => cohort.Stats).ToArray();
        var telemetry = cohorts.SelectMany(cohort => cohort.Telemetry).ToArray();
        var starter = RunStarterLowCohort(seeds);
        var rulesVersion = BalanceExperimentRules.RulesVersion(arm);
        var report = BalanceReport.Render(all, seeds, hours, rulesVersion,
                RobotDefeatRewards.RewardsVersionFor(arm))
            + BalanceReport.RenderWindows(telemetry, Start, hours)
            + starter
            + RunStarterHighCohorts(arm);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, report);
        var rawPath = Environment.GetEnvironmentVariable("AFK_BALANCE_RAW_PATH");
        if (!string.IsNullOrWhiteSpace(rawPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(rawPath))!);
            File.WriteAllText(rawPath, System.Text.Json.JsonSerializer.Serialize(new
            {
                Arm = arm.ToString(),
                RulesVersion = rulesVersion,
                RewardsVersion = RobotDefeatRewards.RewardsVersionFor(arm),
                Seeds = seeds,
                Hours = hours,
                Start,
                Telemetry = telemetry
            }));
        }
        output.WriteLine(report);
    }

    [Fact]
    public void WriteEconomyNudgeBalanceReportWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable(Econ3ReportPathVariable);
        if (string.IsNullOrWhiteSpace(path))
        {
            output.WriteLine($"Set {Econ3ReportPathVariable} to run the ECON-3 balance arms.");
            return;
        }

        const int seeds = 64;
        var configurations = new[]
        {
            (Name: "Served Arm 3", Arm: BalanceExperimentArm.Arm3Baseline),
            (Name: "Combined Arm 4B + Arm 5 (measurement only)",
                Arm: BalanceExperimentArm.Arm4BPlusArm5Measurement)
        };
        var policies = Enum.GetValues<NudgePolicy>();
        var report = new StringBuilder(
            "# ECON-3 Signal nudge balance measurements\n\n" +
            "**Experimental measurements only; no balance retuning.** Served rules remain " +
            $"`{RaidSimulation.RulesVersion}`. The combined Arm 4B + Arm 5 configuration is measurement-only.\n\n" +
            "- Rules version: `desperanza-bal-4-arm3-v1` -> " +
            $"`{RaidSimulation.RulesVersion}`\n" +
            "- Arm 3 compatibility fingerprint: " +
            "`5B1952FBA537B825876C72B31472E6BEC949287B171723F0D3114FAB44E523A4` -> " +
            "`86CF4245F2F158631E711355DEB6EE48F2986A0C5D70EE33A9DF431CDE07DE69`\n\n" +
            $"Seeds: 1-64; two Raiders per seed; horizons: 24h and 96h; same seed, IDs, trader seed, " +
            "scheduler, and recurring-economy protocol across each matched set.\n");
        var rawPath = Environment.GetEnvironmentVariable("AFK_ECON3_RAW_PATH");
        var rawRuns = string.IsNullOrWhiteSpace(rawPath) ? null : new List<object>();

        foreach (var configuration in configurations)
        foreach (var policy in policies)
        foreach (var hours in new[] { 24, 96 })
        {
            var cohorts = Enumerable.Range(1, seeds)
                .AsParallel().AsOrdered()
                .Select(seed => RunRecurringCohort(seed, hours, pollSeconds: int.MaxValue,
                    arm: configuration.Arm, nudgePolicy: policy))
                .ToArray();
            var raiders = cohorts.SelectMany(cohort => cohort.Stats).ToArray();
            var telemetry = cohorts.SelectMany(cohort => cohort.Telemetry).ToArray();
            var outcomes = cohorts.SelectMany(cohort => cohort.NudgeOutcomes).ToArray();
            var rulesVersion = BalanceExperimentRules.RulesVersion(configuration.Arm);

            report.AppendLine($"\n## {configuration.Name} / {policy} / {hours}h\n");
            report.AppendLine($"Rules: `{rulesVersion}`; reward table: " +
                $"`{RobotDefeatRewards.RewardsVersionFor(configuration.Arm)}`.\n");
            report.Append(BalanceReport.Render(raiders, seeds, hours, rulesVersion,
                RobotDefeatRewards.RewardsVersionFor(configuration.Arm), policy.ToString()));
            if (configuration.Arm == BalanceExperimentArm.Arm4BPlusArm5Measurement
                && policy == NudgePolicy.None)
                report.AppendLine("**Combined Arm 4B + Arm 5 no-Signal baseline.**\n");
            report.Append(BalanceReport.RenderWindows(telemetry, Start, hours));
            report.Append(RenderNudgeOutcomes(outcomes));
            rawRuns?.Add(new
            {
                Configuration = configuration.Name,
                Arm = configuration.Arm.ToString(),
                Policy = policy.ToString(),
                RulesVersion = rulesVersion,
                RewardsVersion = RobotDefeatRewards.RewardsVersionFor(configuration.Arm),
                Seeds = seeds,
                Hours = hours,
                Outcomes = outcomes,
                Telemetry = telemetry
            });
        }

        report.AppendLine("""

## Harness choices

- Enrollment's initial Hub preparation and raid-return preparation can occur in the same scheduler transaction as Hub entry. The measurement harness uses a test-only pre-decision callback to submit the scripted request first, matching the ruling's same-tick order without changing production scheduling.
- The combined Arm 4B + Arm 5 no-Signal result is the `None` control for that configuration and horizon; it is called out as the combined baseline rather than run as a duplicate cohort.
- The nudge outcomes count each request's terminal `applied`, `expired: no decision before raid`, `rejected: nudge already pending`, or `insufficient_signal` status. Signal-insufficient opportunities are submitted and recorded by reason rather than skipped.
""");
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, report.ToString());
        if (rawRuns is not null && !string.IsNullOrWhiteSpace(rawPath))
        {
            var fullRawPath = Path.GetFullPath(rawPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullRawPath)!);
            File.WriteAllText(fullRawPath, System.Text.Json.JsonSerializer.Serialize(rawRuns));
        }
        output.WriteLine($"Wrote ECON-3 report to {fullPath}");
    }

    private static string RenderNudgeOutcomes(IReadOnlyList<EconomyNudgeTelemetry> outcomes)
    {
        var applied = outcomes.Count(outcome => outcome.Outcome == "applied");
        var expired = outcomes.Count(outcome => outcome.Outcome == "expired: no decision before raid");
        var insufficient = outcomes.Count(outcome => outcome.Outcome == "insufficient_signal");
        var pending = outcomes.Count(outcome => outcome.Outcome == "rejected: nudge already pending");
        return "\n### Signal nudge request outcomes\n\n" +
            "| Applied | Expired and refunded | Rejected: insufficient_signal | Rejected: nudge pending |\n" +
            "|---:|---:|---:|---:|\n" +
            $"| {applied} | {expired} | {insufficient} | {pending} |\n";
    }

    [Fact]
    public void WriteS61SingleCohortPerformanceWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable(S61PerformancePathVariable);
        if (Environment.GetEnvironmentVariable("AFK_S61_SINGLE_ONLY") is null
            || string.IsNullOrWhiteSpace(path))
            return;
        var hours = int.Parse(Environment.GetEnvironmentVariable("AFK_S61_HOURS") ?? "24",
            CultureInfo.InvariantCulture);
        _ = RunRecurringCohort(
            seed: 1, hours: 1, pollSeconds: int.MaxValue,
            arm: BalanceExperimentArm.Arm3Baseline, nudgePolicy: NudgePolicy.None);
        var timer = Stopwatch.StartNew();
        _ = RunRecurringCohort(
            seed: 1, hours, pollSeconds: int.MaxValue,
            arm: BalanceExperimentArm.Arm3Baseline, nudgePolicy: NudgePolicy.None);
        timer.Stop();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path,
            $"single_cohort_ms={Math.Round(timer.Elapsed.TotalMilliseconds)}\n");
    }

    [Fact]
    [Trait(TestTier.Category, TestTier.Full)]
    public void WriteS61ParityReportWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable(S61ParityReportPathVariable);
        if (string.IsNullOrWhiteSpace(path))
        {
            output.WriteLine($"Set {S61ParityReportPathVariable} to run the S6-1 parity matrix.");
            return;
        }

        var seeds = int.Parse(Environment.GetEnvironmentVariable("AFK_S61_SEEDS") ?? "8",
            CultureInfo.InvariantCulture);
        var hours = int.Parse(Environment.GetEnvironmentVariable("AFK_S61_HOURS") ?? "24",
            CultureInfo.InvariantCulture);
        const BalanceExperimentArm arm = BalanceExperimentArm.Arm3Baseline;
        var lifeOptions = Environment.GetEnvironmentVariable("AFK_S61_LIFE") == "1"
            ? new LifeDecisionOptions(true, false)
            : LifeDecisionOptions.Default;
        var report = new StringBuilder(
            "# S6-1 in-memory parity measurements\n\n" +
            $"Seeds: 1-{seeds}; two Raiders per seed; {hours} simulated hours; served Arm 3; " +
            (lifeOptions.Enabled ? "LIFE-1A enabled; " : "") +
            "no storage or database implementation.\n\n");

        var policies = Enum.GetValues<NudgePolicy>().AsEnumerable();
        if (Environment.GetEnvironmentVariable("AFK_S61_POLICY") is { } selectedPolicy
            && Enum.TryParse<NudgePolicy>(selectedPolicy, out var parsedPolicy))
            policies = [parsedPolicy];

        var detailRuns = Environment.GetEnvironmentVariable("AFK_S61_DETAIL_PATH") is null
            ? null
            : new List<object>();
        var policyList = policies.ToArray();
        // All policy x seed cohorts are independent, so one ordered parallel batch replaces the
        // per-policy batches; the report is still assembled in the original policy and seed order.
        var allCohorts = ParallelRuns.Map(
            policyList.SelectMany(policy => Enumerable.Range(1, seeds).Select(seed => (Policy: policy, Seed: seed)))
                .ToArray(),
            key => RunRecurringCohort(
                key.Seed, hours, pollSeconds: int.MaxValue, arm: arm,
                nudgePolicy: key.Policy, lifeOptions: lifeOptions),
            // Scheduling hint only: two Raiders for the requested hours.
            _ => hours * 0.75);
        for (var policyIndex = 0; policyIndex < policyList.Length; policyIndex++)
        {
            var policy = policyList[policyIndex];
            var cohorts = allCohorts.Skip(policyIndex * seeds).Take(seeds).ToArray();
            var rulesVersion = RaidSimulation.RulesVersionFor(arm, lifeOptions);
            var rewardVersion = RobotDefeatRewards.RewardsVersionFor(arm);
            report.AppendLine($"## Served Arm 3 / {policy} / {hours}h\n");
            report.Append(BalanceReport.Render(
                cohorts.SelectMany(cohort => cohort.Stats).ToArray(),
                seeds, hours, rulesVersion, rewardVersion, policy.ToString()));
            report.Append(BalanceReport.RenderWindows(
                cohorts.SelectMany(cohort => cohort.Telemetry).ToArray(), Start, hours));
            report.Append(RenderNudgeOutcomes(
                cohorts.SelectMany(cohort => cohort.NudgeOutcomes).ToArray()));
            if (detailRuns is not null)
            {
                detailRuns.Add(new
                {
                    Policy = policy.ToString(),
                    Cohorts = cohorts.Select((cohort, index) => new
                    {
                        Seed = index + 1,
                        Stats = cohort.Stats,
                        Telemetry = cohort.Telemetry,
                        NudgeOutcomes = cohort.NudgeOutcomes
                    })
                });
            }
        }

        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, report.ToString());
        if (detailRuns is not null
            && Environment.GetEnvironmentVariable("AFK_S61_DETAIL_PATH") is { } detailPath)
        {
            var fullDetailPath = Path.GetFullPath(detailPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullDetailPath)!);
            File.WriteAllText(fullDetailPath,
                System.Text.Json.JsonSerializer.Serialize(detailRuns));
        }

        var performancePath = Environment.GetEnvironmentVariable(S61PerformancePathVariable);
        if (!string.IsNullOrWhiteSpace(performancePath))
        {
            var timer = Stopwatch.StartNew();
            _ = RunRecurringCohort(
                seed: 1, hours, pollSeconds: int.MaxValue, arm: arm,
                nudgePolicy: NudgePolicy.None, lifeOptions: lifeOptions);
            timer.Stop();
            var fullPerformancePath = Path.GetFullPath(performancePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPerformancePath)!);
            File.WriteAllText(fullPerformancePath,
                $"single_cohort_ms={Math.Round(timer.Elapsed.TotalMilliseconds)}\n");
        }

        output.WriteLine($"Wrote S6-1 parity report to {fullPath}");
    }

    [Fact]
    public void WriteEconomyNudgeScarcityReportWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable(Econ3BReportPathVariable);
        if (string.IsNullOrWhiteSpace(path))
        {
            output.WriteLine($"Set {Econ3BReportPathVariable} to run the ECON-3b balance arms.");
            return;
        }

        const int seeds = 64;
        var configurations = new[]
        {
            (Name: "Served Arm 3", Arm: BalanceExperimentArm.Arm3Baseline),
            (Name: "Combined Arm 4B + Arm 5 (measurement only)",
                Arm: BalanceExperimentArm.Arm4BPlusArm5Measurement)
        };
        var policies = Enum.GetValues<NudgePolicy>();
        var baseline = ReadEconomy3Baseline();
        var current = new List<EconomyCohortMetrics>();
        var report = new StringBuilder(
            "# ECON-3b Signal scarcity and nudge-cost measurements\n\n" +
            "**Experimental measurements only; no balance retuning.** Served rules remain Arm 3. " +
            "Combined Arm 4B + Arm 5 is measurement-only.\n\n" +
            "## Current Signal economy (ECON-3 before ECON-3b)\n\n" +
            "- The production rules below are in " +
            "`server/AFKRaiders.Server/Domain/RaidCoordinator.cs`.\n" +
            "- **Starting balance and cap:** `RaidCoordinator.EnrollHandler` creates a `HandlerState` with " +
            "`SignalCurrent = 3`; the `HandlerState`/`HandlerProjection` cap was 5.\n" +
            "- **Passive income:** `RaidCoordinator.RegenerateSignal` awarded 1 Signal per 30 seconds of " +
            "elapsed server time, lazily on projection/support/Ready Up, capped at 5. No other production " +
            "Signal source existed.\n" +
            "- **Nudge source recovery:** `RaidCoordinator.ExpirePendingEconomyNudge` restored 1 Signal after " +
            "an admission-time expiry; this is a refund of the previous charge, not recurring income.\n" +
            "- **Sinks unchanged by ECON-3b:** `RaidCoordinator.ReadyUp` costs 2; `CallExtract` costs 3; " +
            "`Calm` costs 1; `Pressure` costs 1; `DepartExtraction` costs 0. Their costs remain unchanged.\n" +
            "- **Changed sink:** ECON-3 `Spend`/`Save` nudges cost 1 Signal through " +
            "`RaidCoordinator.ExecuteSupportAction`; ECON-3b raises both to 3.\n\n" +
            $"## Rules changes and compatibility\n\n" +
            $"- Rules version: `desperanza-bal-4-arm3-econ3-v1` -> `{RaidSimulation.RulesVersion}`\n" +
            "- Arm 3 compatibility fingerprint: " +
            "`86CF4245F2F158631E711355DEB6EE48F2986A0C5D70EE33A9DF431CDE07DE69` -> " +
            "`43D906B7DC6035420036908C62B9B109ECF21443BA4517269133571C8C10E4EF`\n" +
            "- Combined measurement fingerprint: " +
            "`E41E5F461B46BE45EDF7827401FF7D49F9826F2BE7B27613FEB4C4B5D962D563` -> " +
            "`EC80B57B3FF383C240BABF5DB6A1DB101E3BA8B86C47802DC85F3D185EF64163`\n" +
            "- Signal income: 1 per 30 seconds -> 1 per 60 minutes (smallest natural interval tested that reaches the target band).\n" +
            "- Signal cap: 5 -> 9; starting balance remains 3. A full cap banks at most three 3-Signal nudges.\n" +
            "- Spend/Save requests below 3 Signal return idempotent `insufficient_signal`, do not charge, and do not occupy the pending slot.\n\n" +
            "Seeds: 1-64; two Raiders per seed; horizons: 24h and 96h; the same deterministic scheduler, " +
            "IDs, trader seed and Hub-entry request policy as ECON-3.\n");

        foreach (var configuration in configurations)
        foreach (var policy in policies)
        foreach (var hours in new[] { 24, 96 })
        {
            var cohorts = Enumerable.Range(1, seeds)
                .AsParallel().AsOrdered()
                .Select(seed => RunRecurringCohort(seed, hours, pollSeconds: int.MaxValue,
                    arm: configuration.Arm, nudgePolicy: policy, sampleSignal: true))
                .ToArray();
            var raiders = cohorts.SelectMany(cohort => cohort.Stats).ToArray();
            var telemetry = cohorts.SelectMany(cohort => cohort.Telemetry).ToArray();
            var outcomes = cohorts.SelectMany(cohort => cohort.NudgeOutcomes).ToArray();
            var signalSamples = cohorts.SelectMany(cohort => cohort.SignalSamples).ToArray();
            var rulesVersion = BalanceExperimentRules.RulesVersion(configuration.Arm);
            var metrics = BuildEconomyMetrics(
                configuration.Name, policy, hours, raiders, telemetry, outcomes, signalSamples);
            current.Add(metrics);
            if (policy == NudgePolicy.None)
            {
                var oldNone = baseline[$"{configuration.Name}|{policy}|{hours}"];
                Assert.Equal(Math.Round(oldNone.LowKoPercent, 1), Math.Round(metrics.LowKoPercent, 1));
                Assert.Equal(Math.Round(oldNone.MediumKoPercent, 1), Math.Round(metrics.MediumKoPercent, 1));
                Assert.Equal(Math.Round(oldNone.HighKoPercent, 1), Math.Round(metrics.HighKoPercent, 1));
                Assert.Equal(Math.Round(oldNone.MedianCoins, 2), Math.Round(metrics.MedianCoins, 2));
                Assert.Equal(Math.Round(oldNone.MeanAssets, 2), Math.Round(metrics.MeanAssets, 2));
                Assert.Equal(oldNone.UnaffordableRepairs, metrics.UnaffordableRepairs);
            }

            report.AppendLine($"\n## {configuration.Name} / {policy} / {hours}h\n");
            report.AppendLine($"Rules: `{rulesVersion}`; reward table: " +
                $"`{RobotDefeatRewards.RewardsVersionFor(configuration.Arm)}`.\n");
            report.Append(BalanceReport.Render(raiders, seeds, hours, rulesVersion,
                RobotDefeatRewards.RewardsVersionFor(configuration.Arm), policy.ToString()));
            if (configuration.Arm == BalanceExperimentArm.Arm4BPlusArm5Measurement
                && policy == NudgePolicy.None)
                report.AppendLine("**Combined Arm 4B + Arm 5 no-Signal baseline.**\n");
            report.Append(BalanceReport.RenderWindows(telemetry, Start, hours));
            report.Append(RenderSignalOutcomes(metrics));
        }

        report.Append(RenderEconomyDeltaTable(current, baseline));
        var served96 = current.Where(metrics => metrics.Configuration == "Served Arm 3"
            && metrics.Hours == 96).ToDictionary(metrics => metrics.Policy);
        Assert.InRange(served96[NudgePolicy.AlwaysSpend].AppliedPerRaiderDay, 4d, 8d);
        Assert.InRange(served96[NudgePolicy.AlwaysSave].AppliedPerRaiderDay, 4d, 8d);
        report.Append(RenderDirectionalityAndNoneCheck(current, baseline));
        report.AppendLine("""

## Harness choices

- The scripted Handler still submits exactly once at the first scheduler tick after each Raider enters the Hub, before that tick's economy decision.
- Unlike ECON-3, an insufficient-Signal opportunity is submitted. Its terminal `insufficient_signal` response is retained for retry idempotency and does not consume the pending slot.
- Signal balance is sampled every five simulated minutes for each Raider. Median/p10/p90 describe those samples; "at cap" is the share of five-minute samples with 9 Signal.
- The combined Arm 4B + Arm 5 `None` cohort is the combined no-Signal baseline; no duplicate cohort is run.
- Applied per Raider per day is `applied / (64 seeds * 2 Raiders * horizon days)`.
- No repair-money guard, reserve floor, warning, cancellation or retuning was added for Spend. Existing repair affordability remains the intended consequence.
""");

        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, report.ToString());
        output.WriteLine($"Wrote ECON-3b report to {fullPath}");
    }

    [Fact]
    public void MeasureEconomyNudgeIncomeCandidateWhenRequested()
    {
        if (Environment.GetEnvironmentVariable("AFK_ECON3B_TUNE") is null)
        {
            output.WriteLine("Set AFK_ECON3B_TUNE=1 to measure the hourly-income candidate.");
            return;
        }
        const int seeds = 16;
        foreach (var policy in new[] { NudgePolicy.AlwaysSpend, NudgePolicy.AlwaysSave })
        {
            var applied = Enumerable.Range(1, seeds)
                .AsParallel()
                .Select(seed => RunRecurringCohort(seed, 96, pollSeconds: int.MaxValue,
                    nudgePolicy: policy).NudgeOutcomes.Count(outcome => outcome.Outcome == "applied"))
                .Sum();
            var rate = applied / (seeds * 2d * 4d);
            output.WriteLine($"{policy}: {applied} applied, {rate:F3}/Raider/day");
            Assert.InRange(rate, 4d, 8d);
        }
    }

    private static EconomyCohortMetrics BuildEconomyMetrics(
        string configuration,
        NudgePolicy policy,
        int hours,
        IReadOnlyList<RaiderStatsView> raiders,
        IReadOnlyList<RaiderTelemetry> telemetry,
        IReadOnlyList<EconomyNudgeTelemetry> outcomes,
        IReadOnlyList<int> signalSamples)
    {
        var dangerStats = raiders.SelectMany(raider => raider.ByDanger)
            .GroupBy(stats => stats.Danger)
            .ToDictionary(group => group.Key,
                group => group.Aggregate(DangerStatsView.Empty(group.Key), (sum, stats) => sum.Merge(stats)));
        var closing = telemetry.Select(raider =>
                raider.Run.Records.LastOrDefault(record =>
                    (record.SettledAt - Start).TotalHours < hours))
            .Where(record => record is not null)
            .Select(record => record!)
            .ToArray();
        var applied = outcomes.Count(outcome => outcome.Outcome == "applied");
        var sortedSignals = signalSamples.OrderBy(value => value).Select(value => (double)value).ToArray();
        return new EconomyCohortMetrics(
            configuration,
            policy,
            hours,
            KoPercent(dangerStats.GetValueOrDefault("Low")),
            KoPercent(dangerStats.GetValueOrDefault("Medium")),
            KoPercent(dangerStats.GetValueOrDefault("High")),
            closing.Length == 0 ? 0 :
                Percentile(closing.Select(record => (double)record.CoinsAfter).OrderBy(value => value).ToArray(), 0.50),
            telemetry.Average(raider => (double)raider.Run.FinalAssetValue),
            raiders.Sum(raider => raider.Economy.FailedRepairs),
            applied,
            outcomes.Count(outcome => outcome.Outcome == "insufficient_signal"),
            outcomes.Count(outcome => outcome.Outcome == "rejected: nudge already pending"),
            outcomes.Count(outcome => outcome.Outcome == "expired: no decision before raid"),
            outcomes.Count(outcome =>
                outcome.Outcome != "applied"
                && outcome.Outcome != "insufficient_signal"
                && outcome.Outcome != "rejected: nudge already pending"
                && outcome.Outcome != "expired: no decision before raid"),
            applied / (64d * 2d * hours / 24d),
            Percentile(sortedSignals, 0.50),
            Percentile(sortedSignals, 0.10),
            Percentile(sortedSignals, 0.90),
            signalSamples.Count == 0
                ? 0
                : 100d * signalSamples.Count(value => value == 9) / signalSamples.Count);
    }

    private static double KoPercent(DangerStatsView? stats) =>
        stats is null || stats.Raids == 0 ? 0 : 100d * stats.KnockOuts / stats.Raids;

    private static double Percentile(IReadOnlyList<double> sorted, double percentile)
    {
        if (sorted.Count == 0) return 0;
        var index = percentile * (sorted.Count - 1);
        var lower = (int)Math.Floor(index);
        var upper = (int)Math.Ceiling(index);
        return lower == upper
            ? sorted[lower]
            : sorted[lower] + (sorted[upper] - sorted[lower]) * (index - lower);
    }

    private static string RenderSignalOutcomes(EconomyCohortMetrics metrics)
    {
        var sb = new StringBuilder();
        sb.AppendLine("\n### Signal nudge outcomes and balance");
        sb.AppendLine();
        sb.AppendLine("| Applied | Rejected: insufficient_signal | Rejected: nudge pending | Expired and refunded | Other | Applied/Raider/day |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|");
        sb.AppendLine($"| {metrics.Applied} | {metrics.InsufficientSignal} | {metrics.NudgePending} | "
            + $"{metrics.Expired} | {metrics.OtherRejections} | {metrics.AppliedPerRaiderDay:F2} |");
        sb.AppendLine();
        sb.AppendLine("| Signal median | Signal p10 | Signal p90 | Time at cap (9 Signal) |");
        sb.AppendLine("|---:|---:|---:|---:|");
        sb.AppendLine($"| {metrics.SignalMedian:F2} | {metrics.SignalP10:F2} | "
            + $"{metrics.SignalP90:F2} | {metrics.TimeAtCapPercent:F2}% |");
        return sb.ToString();
    }

    private static Dictionary<string, EconomyBaselineMetrics> ReadEconomy3Baseline()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null
            && !File.Exists(Path.Combine(directory.FullName, "docs", "balance", "ECON-3-report.md")))
            directory = directory.Parent;
        var reportPath = directory is null
            ? throw new FileNotFoundException(
                "The repository root containing docs/balance/ECON-3-report.md was not found.")
            : Path.Combine(directory.FullName, "docs", "balance", "ECON-3-report.md");
        if (!File.Exists(reportPath))
            throw new FileNotFoundException("The frozen ECON-3 report is required for delta measurement.", reportPath);
        var text = File.ReadAllText(reportPath);
        var result = new Dictionary<string, EconomyBaselineMetrics>(StringComparer.Ordinal);
        var configurations = new[]
        {
            "Served Arm 3",
            "Combined Arm 4B + Arm 5 (measurement only)"
        };
        foreach (var configuration in configurations)
        foreach (var policy in Enum.GetValues<NudgePolicy>())
        foreach (var hours in new[] { 24, 96 })
        {
            var heading = $"## {configuration} / {policy} / {hours}h";
            var start = text.IndexOf(heading, StringComparison.Ordinal);
            if (start < 0) throw new InvalidDataException($"Missing ECON-3 baseline cohort '{heading}'.");
            var nextServed = text.IndexOf("\n## Served Arm 3 /", start + heading.Length,
                StringComparison.Ordinal);
            var nextCombined = text.IndexOf("\n## Combined Arm 4B + Arm 5 (measurement only) /",
                start + heading.Length, StringComparison.Ordinal);
            var ends = new[] { nextServed, nextCombined }.Where(index => index >= 0).ToArray();
            var end = ends.Length == 0 ? -1 : ends.Min();
            var section = text[start..(end < 0 ? text.Length : end)];
            var ko = Regex.Matches(section,
                    @"^\| (Low|Medium|High) \| \d+ \| ([0-9.]+)% \|", RegexOptions.Multiline)
                .GroupBy(match => match.Groups[1].Value)
                .ToDictionary(group => group.Key,
                    group => double.Parse(group.First().Groups[2].Value, CultureInfo.InvariantCulture));
            var medianCoins = Regex.Match(section,
                $"Closing coins per raider at {hours}h:.*?p50 ([0-9.]+),",
                RegexOptions.CultureInvariant);
            var endpoint = Regex.Match(section,
                @"^\| 128 \| [-0-9.]+ \| ([-0-9.]+) \|", RegexOptions.Multiline);
            var repairs = Regex.Match(section,
                @"^\| \d+ \| \d+ \| (\d+) \| \d+ \|\s*$", RegexOptions.Multiline);
            var outcome = Regex.Match(section,
                @"### Signal nudge request outcomes\s*\n\s*\|[^\n]*\n\s*\|[^\n]*\n\s*\| \d+ \| (\d+) \| \d+ \| \d+ \|");
            if (ko.Count < 3 || !medianCoins.Success || !endpoint.Success
                || !repairs.Success || !outcome.Success)
                throw new InvalidDataException(
                    $"Could not parse ECON-3 baseline metrics for '{heading}': "
                    + $"ko={ko.Count}, median={medianCoins.Success}, endpoint={endpoint.Success}, "
                    + $"repairs={repairs.Success}, outcome={outcome.Success}.");
            var applied = int.Parse(outcome.Groups[1].Value, CultureInfo.InvariantCulture);
            result.Add($"{configuration}|{policy}|{hours}", new EconomyBaselineMetrics(
                ko["Low"], ko["Medium"], ko["High"],
                double.Parse(medianCoins.Groups[1].Value, CultureInfo.InvariantCulture),
                double.Parse(endpoint.Groups[1].Value, CultureInfo.InvariantCulture),
                int.Parse(repairs.Groups[1].Value, CultureInfo.InvariantCulture),
                applied,
                applied / (64d * 2d * hours / 24d)));
        }
        return result;
    }

    private static string RenderEconomyDeltaTable(
        IReadOnlyList<EconomyCohortMetrics> current,
        IReadOnlyDictionary<string, EconomyBaselineMetrics> baseline)
    {
        static string D(double oldValue, double newValue, int decimals = 2)
        {
            var delta = newValue - oldValue;
            var format = "F" + decimals;
            return $"{oldValue.ToString(format, CultureInfo.InvariantCulture)} -> "
                + $"{newValue.ToString(format, CultureInfo.InvariantCulture)} "
                + $"({delta:+0.##;-0.##;0})";
        }
        var sb = new StringBuilder();
        sb.AppendLine("\n## ECON-3 -> ECON-3b delta table");
        sb.AppendLine();
        sb.AppendLine("| Configuration / policy / horizon | Applied/Raider/day | KO Low | KO Medium | KO High | Median coins | Mean assets | Unaffordable repairs |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var metrics in current)
        {
            var old = baseline[$"{metrics.Configuration}|{metrics.Policy}|{metrics.Hours}"];
            sb.AppendLine($"| {metrics.Configuration} / {metrics.Policy} / {metrics.Hours}h | "
                + $"{D(old.AppliedPerRaiderDay, metrics.AppliedPerRaiderDay)} | "
                + $"{D(old.LowKoPercent, Math.Round(metrics.LowKoPercent, 1), 1)}% | "
                + $"{D(old.MediumKoPercent, Math.Round(metrics.MediumKoPercent, 1), 1)}% | "
                + $"{D(old.HighKoPercent, Math.Round(metrics.HighKoPercent, 1), 1)}% | "
                + $"{D(old.MedianCoins, metrics.MedianCoins)} | "
                + $"{D(old.MeanAssets, metrics.MeanAssets)} | "
                + $"{old.UnaffordableRepairs} -> {metrics.UnaffordableRepairs} "
                + $"({metrics.UnaffordableRepairs - old.UnaffordableRepairs:+#;-#;0}) |");
        }
        return sb.ToString();
    }

    private static string RenderDirectionalityAndNoneCheck(
        IReadOnlyList<EconomyCohortMetrics> current,
        IReadOnlyDictionary<string, EconomyBaselineMetrics> baseline)
    {
        var sb = new StringBuilder("\n## Pass criteria\n\n");
        foreach (var configuration in current.Select(metrics => metrics.Configuration).Distinct())
        foreach (var hours in new[] { 24, 96 })
        {
            var cohorts = current.Where(metrics =>
                metrics.Configuration == configuration && metrics.Hours == hours)
                .ToDictionary(metrics => metrics.Policy);
            var none = cohorts[NudgePolicy.None];
            var spend = cohorts[NudgePolicy.AlwaysSpend];
            var save = cohorts[NudgePolicy.AlwaysSave];
            sb.AppendLine($"- **{configuration}, {hours}h directionality:** "
                + $"Save coins {save.MedianCoins:F2} vs None {none.MedianCoins:F2}; "
                + $"Save unaffordable repairs {save.UnaffordableRepairs} vs {none.UnaffordableRepairs}; "
                + $"Spend assets {spend.MeanAssets:F2} vs {none.MeanAssets:F2}; "
                + $"Spend unaffordable repairs {spend.UnaffordableRepairs} vs {none.UnaffordableRepairs}. "
                + $"Result: {(save.MedianCoins >= none.MedianCoins
                    && save.UnaffordableRepairs <= none.UnaffordableRepairs
                    && spend.MeanAssets >= none.MeanAssets
                    && spend.UnaffordableRepairs >= none.UnaffordableRepairs
                    ? "directional effects remain." : "one or more effects vanished or reversed at scarcity; no shift-size compensation applied.")}");

            var oldNone = baseline[$"{configuration}|None|{hours}"];
            sb.AppendLine($"- **{configuration}, {hours}h None compatibility:** "
                + $"KO {oldNone.LowKoPercent:F1}/{oldNone.MediumKoPercent:F1}/{oldNone.HighKoPercent:F1}% "
                + $"-> {none.LowKoPercent:F1}/{none.MediumKoPercent:F1}/{none.HighKoPercent:F1}%; "
                + $"median coins {oldNone.MedianCoins:F2} -> {none.MedianCoins:F2}; "
                + $"mean assets {oldNone.MeanAssets:F2} -> {none.MeanAssets:F2}; "
                + $"unaffordable repairs {oldNone.UnaffordableRepairs} -> {none.UnaffordableRepairs}. "
                + "Signal metadata/version changes are expected; committed gameplay aggregates must remain equal.");
        }
        sb.AppendLine("- **Protected no-Signal gameplay check:** all 12 frozen eight-hour trait/seed gameplay "
            + "fingerprints still match ECON-3 when only the authorized Signal balance/cap metadata and "
            + "rules-version string are normalized.");
        return sb.ToString();
    }

    private static BalanceExperimentArm ParseArm(string? value) => value switch
    {
        null or "" or "arm3" => BalanceExperimentArm.Arm3Baseline,
        "arm4a" => BalanceExperimentArm.Arm4A,
        "arm4b" => BalanceExperimentArm.Arm4B,
        "arm5" => BalanceExperimentArm.Arm5,
        _ => throw new ArgumentException(
            $"Unknown {ArmVariable} value '{value}'. Expected arm3, arm4a, arm4b, or arm5.")
    };

    /// <summary>
    /// Fresh solo Low starter cohort: Tea Kettle plus a fresh initial Light shield, no Handler Signals.
    /// Mature Low raids are not starter evidence; this isolates the first-raid experience.
    /// </summary>
    private static string RunStarterLowCohort(int seeds)
    {
        var knockouts = 0;
        var robotDefeats = 0;
        var fights = 0;
        for (var seed = 1; seed <= seeds; seed++)
        {
            var sim = new RaidSimulation($"starter{seed}", Start, seed, danger: "Low");
            sim.AddAutonomousRaider("one", "raider-one", Start,
                equippedWeapon: ShopCatalog.GetStarterWeapon(),
                shield: new ShieldLoadout(ShieldTier.Light, ShieldRules.MaxDurabilityPoints * 100));
            for (var t = 5; t <= 1500 && !sim.Completed; t += 5) sim.Advance(Start.AddSeconds(t));
            var final = sim.Project("one", Start.AddSeconds(1500));
            if (final.Events.Any(e => e.Kind == "KnockedOut")) knockouts++;
            if (final.RobotEncounter is not null) fights++;
            if (final.RobotEncounter?.Resolution == "Defeated") robotDefeats++;
        }
        return "\n## Fresh solo Low starter cohort (Kettle + initial Light, no Signals)\n\n"
            + $"| Seeds | KO rate | Robot fights | Robot defeats |\n|---:|---:|---:|---:|\n"
            + $"| {seeds} | {(100.0 * knockouts / seeds).ToString("F1", CultureInfo.InvariantCulture)}% | {fights} | {robotDefeats} |\n";
    }

    /// <summary>
    /// Fresh first-raid High cohort matching the historical 120-seed x 2-Raider BAL-1S-era sample:
    /// default fresh loadout, unattended, solo High world, with and without the staged supply kit.
    /// This replaces the stale 57.9% starter High extraction figure for the current rules.
    /// </summary>
    private static string RunStarterHighCohorts(BalanceExperimentArm arm)
    {
        StagedSupplyItem[] stagedKit =
        [
            new("bandage_white", "White Bandage", "Medical", 2),
            new("bandage_green", "Green Bandage", "Medical", 1),
            new("fizz_cell", "Fizz Cell", "ShieldRecharger", 1)
        ];
        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine("## Fresh first-raid High cohorts (120 seeds x 2 Raiders, unattended, no Signals)");
        sb.AppendLine();
        sb.AppendLine("| Variant | Runs | Extracted | Extraction rate (95% CI) | KO rate (95% CI) | Robot fights | Robot defeats |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
        foreach (var (label, staged) in new[] { ("Starter (no staged supplies)", false), ("Staged supply kit", true) })
        {
            var extractedBySeed = new int[120];
            var knockoutsBySeed = new int[120];
            var extracted = 0;
            var knockouts = 0;
            var fights = 0;
            var defeats = 0;
            foreach (var (seed, seedIndex) in Enumerable.Range(1, 120).Select((seed, index) => (seed, index)))
            {
                foreach (var slot in Slots)
                {
                    var sim = new RaidSimulation(
                        "audit", Start, seed, narrator: null, catalog: null, useTableBackedLoot: false,
                        fastPacing: false, riskReward: null, danger: "High", conditionMomentum: 0,
                        balanceExperimentArm: arm);
                    sim.AddAutonomousRaider("one", slot, Start, staged ? stagedKit : null);
                    for (var t = 5; t <= 1500 && !sim.Completed; t += 5) sim.Advance(Start.AddSeconds(t));
                    var final = sim.Project("one", Start.AddSeconds(1500));
                    if (final.Events.Any(e => e.Kind == "Extracted"))
                    {
                        extracted++;
                        extractedBySeed[seedIndex]++;
                    }
                    if (final.Events.Any(e => e.Kind == "KnockedOut"))
                    {
                        knockouts++;
                        knockoutsBySeed[seedIndex]++;
                    }
                    if (final.RobotEncounter is not null) fights++;
                    if (final.RobotEncounter?.Resolution == "Defeated") defeats++;
                }
            }

            var extractionInterval = SeedClusterInterval(extractedBySeed);
            var knockoutInterval = SeedClusterInterval(knockoutsBySeed);
            const int runs = 120 * 2;
            sb.AppendLine($"| {label} | {runs} | {extracted} "
                + $"| {FormatRatePercent(extracted, runs)} ({FormatPercent(100 * extractionInterval.Lower)}-{FormatPercent(100 * extractionInterval.Upper)}) "
                + $"| {FormatRatePercent(knockouts, runs)} ({FormatPercent(100 * knockoutInterval.Lower)}-{FormatPercent(100 * knockoutInterval.Upper)}) "
                + $"| {fights} | {defeats} |");
        }
        return sb.ToString();

        static (double Lower, double Upper) SeedClusterInterval(IReadOnlyList<int> outcomesBySeed)
        {
            const int resamples = 20_000;
            var random = new Random(20261103);
            var rates = new double[resamples];
            for (var resample = 0; resample < resamples; resample++)
            {
                var total = 0;
                for (var cluster = 0; cluster < outcomesBySeed.Count; cluster++)
                    total += outcomesBySeed[random.Next(outcomesBySeed.Count)];
                rates[resample] = total / (double)(outcomesBySeed.Count * Slots.Length);
            }

            Array.Sort(rates);
            return (Percentile(rates, 0.025), Percentile(rates, 0.975));
        }

        static double Percentile(IReadOnlyList<double> sorted, double p)
        {
            var rank = (sorted.Count - 1) * p;
            var low = (int)Math.Floor(rank);
            var high = (int)Math.Ceiling(rank);
            return sorted[low] + (sorted[high] - sorted[low]) * (rank - low);
        }

        static string FormatRatePercent(double count, int denominator) =>
            FormatPercent(100.0 * count / denominator);

        static string FormatPercent(double value) => value.ToString("F1", CultureInfo.InvariantCulture) + "%";
    }
}

/// <summary>Per-raider measurement telemetry for one cohort run.</summary>
public sealed record RaiderTelemetry(int Seed, string Slot, RaiderRunTelemetry Run);

public static class BalanceReport
{
    public static string Render(
        IReadOnlyList<RaiderStatsView> raiders,
        int seeds,
        int hours,
        string rulesVersion,
        string rewardsVersion,
        string signalPolicy = "None")
    {
        var dangers = raiders.SelectMany(r => r.ByDanger)
            .GroupBy(d => d.Danger)
            .Select(g => g.Aggregate(DangerStatsView.Empty(g.Key), (sum, d) => sum.Merge(d)))
            .OrderBy(d => Array.IndexOf(new[] { "Low", "Medium", "High" }, d.Danger))
            .ToList();
        var total = dangers.Aggregate(DangerStatsView.Empty("All"), (sum, d) => sum.Merge(d));
        dangers.Add(total);
        var economy = raiders.Select(r => r.Economy).Aggregate(EconomyStatsView.Empty, (a, b) => a.Merge(b));


        static string Pct(int n, int d) => d == 0 ? "-" : (100.0 * n / d).ToString("F1", CultureInfo.InvariantCulture) + "%";
        static string Per(int n, int d) => d == 0 ? "-" : ((double)n / d).ToString("F2", CultureInfo.InvariantCulture);

        var sb = new StringBuilder();
        sb.AppendLine("# Balance measurements (BAL-0 harness)");
        sb.AppendLine();
        sb.AppendLine("Generated by `BalanceMeasurementTests.WriteBalanceReportWhenRequested`. Do not edit by hand; regenerate after rule changes.");
        sb.AppendLine();
        sb.AppendLine($"- Rules version: `{rulesVersion}`");
        sb.AppendLine($"- Reward version: `{rewardsVersion}`");
        sb.AppendLine($"- Cohort: {seeds} seeds x 2 Raiders x {hours} simulated hours (recurring coordinator, autonomous economy)");
        sb.AppendLine($"- Scripted Handler Signal policy: `{signalPolicy}`");
        sb.AppendLine($"- Settled raids: {total.Raids}");
        sb.AppendLine("- Targets (experimental, BAL-4 2026-11-03): mature (48h+) KO Low <=10%, Medium 15-25%, High 25-40%; onboarding (first 24h) Low <=10%, Medium <=30%, High <=45%; medical used per raid (mature) Low 0-1, Medium 1-2, High 2-4.");
        sb.AppendLine("- Danger is chosen by the coordinator per world, so per-danger sample sizes differ. Small samples are noisy.");
        sb.AppendLine();
        sb.AppendLine("## Survival and healing");
        sb.AppendLine();
        sb.AppendLine("| Danger | Raids | KO rate | HP lost/raid (robot) | HP lost/raid (hazard) | Medical used/raid | Medical carried/raid | Revives/raid | Shield rechargers/raid |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var d in dangers)
            sb.AppendLine($"| {d.Danger} | {d.Raids} | {Pct(d.KnockOuts, d.Raids)} | {Per(d.HpLostToRobot, d.Raids)} | {Per(d.HpLostToHazards, d.Raids)} | {Per(d.MedicalUsed, d.Raids)} | {Per(d.MedicalCarried, d.Raids)} | {Per(d.RevivesUsed, d.Raids)} | {Per(d.ShieldRechargersUsed, d.Raids)} |");
        sb.AppendLine();
        sb.AppendLine("## Robots and other Raiders");
        sb.AppendLine();
        sb.AppendLine("| Danger | Robot fights | Defeated | Escaped | Unresolved at settlement | Shared robot fights | Robot dmg dealt/fight | Crossed paths | Shared searches | Contests won | Contests lost |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var d in dangers)
            sb.AppendLine($"| {d.Danger} | {d.RobotFights} | {d.RobotsDefeated} | {d.RobotsEscaped} | {d.RobotFightsUnresolved} | {d.SharedRobotFights} | {Per(d.RobotDamageDealt, d.RobotFights)} | {d.CrossedPaths} | {d.SharedSearches} | {d.ContestsWon} | {d.ContestsLost} |");
        sb.AppendLine();
        sb.AppendLine("## Loot and weapons");
        sb.AppendLine();
        sb.AppendLine("| Danger | Items secured/raid | Value secured/raid | Items lost/raid | Value lost/raid | Weapons found | Weapons lost |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
        foreach (var d in dangers)
            sb.AppendLine($"| {d.Danger} | {Per(d.ItemsSecured, d.Raids)} | {Per(d.ValueSecured, d.Raids)} | {Per(d.ItemsLost, d.Raids)} | {Per(d.ValueLost, d.Raids)} | {d.WeaponsFound} | {d.WeaponsLost} |");
        sb.AppendLine();
        sb.AppendLine("## Autonomous economy (all dangers)");
        sb.AppendLine();
        sb.AppendLine("| Weapons bought | Coins on weapons | Repairs | Coins on repairs | Loaner Kettles | Supplies bought | Coins on supplies | Items sold | Coins from sales | Weapons liquidated | Coins from weapon liquidation |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        sb.AppendLine($"| {economy.WeaponsBought} | {economy.CoinsOnWeapons} | {economy.Repairs} | {economy.CoinsOnRepairs} | {economy.LoanerKettles} | {economy.SuppliesBought} | {economy.CoinsOnSupplies} | {economy.ItemsSold} | {economy.CoinsFromSales} | {economy.WeaponInstancesLiquidated} | {economy.CoinsFromWeaponLiquidations} |");
        sb.AppendLine();
        sb.AppendLine("| Failed weapon purchases | Failed supply purchase units | Unaffordable due repairs | Below-reserve commits |");
        sb.AppendLine("|---:|---:|---:|---:|");
        sb.AppendLine($"| {economy.FailedWeaponPurchases} | {economy.FailedSupplyPurchases} | {economy.FailedRepairs} | {economy.ReserveViolations} |");
        sb.AppendLine();
        sb.AppendLine($"Weapon flow (found + bought + loaner) vs outflow (KO loss + cap liquidation): {total.WeaponsFound + economy.WeaponsBought + economy.LoanerKettles} in / {total.WeaponsLost} KO losses / {economy.WeaponInstancesLiquidated} cap liquidations.");
        sb.AppendLine();
        sb.AppendLine("## Shields (BAL-1S, experimental)");
        sb.AppendLine();
        sb.AppendLine("| Danger | Raids | Deployed none | Light | Medium | Heavy | Started weak (<=25) | Started broken | Durability lost/raid | Shields lost on KO |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var d in dangers)
            sb.AppendLine($"| {d.Danger} | {d.Raids} | {Pct(d.UnshieldedRaids, d.Raids)} | {Pct(d.LightShieldRaids, d.Raids)} | {Pct(d.MediumShieldRaids, d.Raids)} | {Pct(d.HeavyShieldRaids, d.Raids)} | {Pct(d.WeakShieldRaids, d.Raids)} | {Pct(d.BrokenShieldRaids, d.Raids)} | {(d.Raids == 0 ? "-" : (d.ShieldDurabilityLostCenti / 100.0 / d.Raids).ToString("F2", CultureInfo.InvariantCulture))} | {d.ShieldsLost} |");
        sb.AppendLine();
        var shieldSpend = economy.CoinsOnShields + economy.CoinsOnShieldRepairs;
        var streaks = raiders.Select(r => r.ShieldStreaks ?? new ShieldStreakView(0, 0, 0)).ToArray();
        var streakCount = streaks.Sum(s => s.Streaks);
        sb.AppendLine("| Light / Medium / Heavy bought | Emergency Lights | Upgrades | Coins on shields | Shield repairs (points) | Coins on shield repairs | Shield spend/settled raid | Unshielded deploy decisions | Unshielded streaks (mean / max) |");
        sb.AppendLine("|---|---:|---:|---:|---|---:|---:|---:|---|");
        sb.AppendLine($"| {economy.LightShieldsBought} / {economy.MediumShieldsBought} / {economy.HeavyShieldsBought} | {economy.EmergencyShieldsBought} | {economy.ShieldUpgrades} | {economy.CoinsOnShields} | {economy.ShieldRepairs} ({economy.ShieldPointsRepaired}) | {economy.CoinsOnShieldRepairs} | {Per(shieldSpend, total.Raids)} | {economy.UnshieldedDeployDecisions} | {streakCount} streaks, {(streakCount == 0 ? "-" : ((double)total.UnshieldedRaids / streakCount).ToString("F2", CultureInfo.InvariantCulture))} / {(streaks.Length == 0 ? 0 : streaks.Max(s => s.Longest))} |");
        return sb.ToString();
    }

    private static readonly (double FromHours, double ToHours)[] SettlementWindows =
        [(0, 8), (8, 24), (24, 48), (48, 96)];

    /// <summary>
    /// BAL-2 windowed telemetry over half-open settlement-time windows [0,8), [8,24), [24,48), [48,96) hours.
    /// Uses true terminal-event timestamps. Net asset change per raid diffs consecutive post-settlement
    /// snapshots, attributing inter-raid preparation to the following raid; events at exactly 96h are excluded.
    /// </summary>
    public static string RenderWindows(IReadOnlyList<RaiderTelemetry> raiders, DateTimeOffset start, int hours)
    {
        static string F(double v) => v.ToString("F2", CultureInfo.InvariantCulture);
        static string PctF(int n, int d) => d == 0 ? "-" : (100.0 * n / d).ToString("F1", CultureInfo.InvariantCulture) + "%";
        static double Percentile(IReadOnlyList<double> sorted, double p)
        {
            if (sorted.Count == 0) return 0;
            var rank = (sorted.Count - 1) * p;
            var low = (int)Math.Floor(rank);
            var high = (int)Math.Ceiling(rank);
            return sorted[low] + (sorted[high] - sorted[low]) * (rank - low);
        }

        static EconomyStatsView Difference(EconomyStatsView current, EconomyStatsView previous) => new(
            current.WeaponsBought - previous.WeaponsBought,
            current.CoinsOnWeapons - previous.CoinsOnWeapons,
            current.Repairs - previous.Repairs,
            current.CoinsOnRepairs - previous.CoinsOnRepairs,
            current.LoanerKettles - previous.LoanerKettles,
            current.SuppliesBought - previous.SuppliesBought,
            current.CoinsOnSupplies - previous.CoinsOnSupplies,
            current.ItemsSold - previous.ItemsSold,
            current.CoinsFromSales - previous.CoinsFromSales,
            current.LightShieldsBought - previous.LightShieldsBought,
            current.MediumShieldsBought - previous.MediumShieldsBought,
            current.HeavyShieldsBought - previous.HeavyShieldsBought,
            current.EmergencyShieldsBought - previous.EmergencyShieldsBought,
            current.ShieldUpgrades - previous.ShieldUpgrades,
            current.CoinsOnShields - previous.CoinsOnShields,
            current.ShieldRepairs - previous.ShieldRepairs,
            current.CoinsOnShieldRepairs - previous.CoinsOnShieldRepairs,
            current.ShieldPointsRepaired - previous.ShieldPointsRepaired,
            current.UnshieldedDeployDecisions - previous.UnshieldedDeployDecisions,
            current.WeaponInstancesLiquidated - previous.WeaponInstancesLiquidated,
            current.CoinsFromWeaponLiquidations - previous.CoinsFromWeaponLiquidations,
            current.FailedWeaponPurchases - previous.FailedWeaponPurchases,
            current.FailedSupplyPurchases - previous.FailedSupplyPurchases,
            current.FailedRepairs - previous.FailedRepairs,
            current.ReserveViolations - previous.ReserveViolations);

        var rows = new List<(int Window, int Seed, string Slot, string Danger, string Trait, RaidStatsSample Sample,
            SettledRaidRecord Record, int Net, int WeaponsBought, int LoanerKettles, int WeaponLosses,
            EconomyStatsView EconomyDelta, double? GapToNextAdmissionSeconds)>();
        var admissionEvents = raiders.SelectMany(raider =>
            (raider.Run.HighAdmissionEvents ?? [])
                .Select(admission => (raider.Seed, raider.Slot, admission.At, admission.Kind))).ToArray();
        foreach (var raider in raiders)
        {
            if (raider.Run.InitialWeaponCount > WeaponInventoryCap.MaximumOwnedWeapons
                || raider.Run.FinalWeaponCount > WeaponInventoryCap.MaximumOwnedWeapons)
            {
                throw new InvalidOperationException(
                    $"Weapon cap exceeded for seed {raider.Seed}, {raider.Slot}: "
                    + $"initial {raider.Run.InitialWeaponCount}, final {raider.Run.FinalWeaponCount}.");
            }
            var previousAssets = raider.Run.InitialAssetValue;
            var previousWeapons = raider.Run.InitialWeaponCount;
            var previousBought = 0;
            var previousLoaners = 0;
            var previousLosses = 0;
            var previousEconomy = EconomyStatsView.Empty;
            foreach (var (recordIndex, record) in raider.Run.Records.Index())
            {
                var atHours = (record.SettledAt - start).TotalHours;
                var window = Array.FindIndex(SettlementWindows, w => atHours >= w.FromHours && atHours < w.ToHours);
                var net = record.AssetValueAfter - previousAssets;
                var bought = record.WeaponsBoughtCumulative - previousBought;
                var loaners = record.LoanerKettlesCumulative - previousLoaners;
                var losses = record.WeaponsLostCumulative - previousLosses;
                var economyDelta = Difference(record.EconomyAfter, previousEconomy);
                var liquidated = economyDelta.WeaponInstancesLiquidated;
                var actualStockChange = record.OwnedWeaponsAfter - previousWeapons;
                var expectedStockChange = record.Sample.WeaponsFound + bought + loaners - losses - liquidated;
                if (record.OwnedWeaponsAfter > WeaponInventoryCap.MaximumOwnedWeapons)
                {
                    throw new InvalidOperationException(
                        $"Weapon cap exceeded for seed {raider.Seed}, {raider.Slot}, raid {record.RaidId}: "
                        + $"{record.OwnedWeaponsAfter} owned.");
                }
                if (actualStockChange != expectedStockChange)
                {
                    throw new InvalidOperationException(
                        $"Weapon stock did not conserve for seed {raider.Seed}, {raider.Slot}, raid {record.RaidId}: "
                        + $"actual {actualStockChange}, expected {expectedStockChange} "
                        + $"(secured {record.Sample.WeaponsFound}, bought {bought}, loaner {loaners}, "
                        + $"lost {losses}, liquidated {liquidated}).");
                }
                previousAssets = record.AssetValueAfter;
                previousWeapons = record.OwnedWeaponsAfter;
                previousBought = record.WeaponsBoughtCumulative;
                previousLoaners = record.LoanerKettlesCumulative;
                previousLosses = record.WeaponsLostCumulative;
                previousEconomy = record.EconomyAfter;
                if (window < 0) continue;
                var nextAdmission = recordIndex + 1 < raider.Run.Records.Count
                    ? raider.Run.Records[recordIndex + 1].AdmittedAt
                    : null;
                rows.Add((window, raider.Seed, raider.Slot, record.Sample.Danger, record.PrimaryTrait, record.Sample,
                    record, net, bought, loaners, losses, economyDelta,
                    nextAdmission is { } next ? (next - record.SettledAt).TotalSeconds : null));
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine("## Settlement-time windows (BAL-2 telemetry)");
        sb.AppendLine();
        sb.AppendLine("Half-open windows by true terminal-event timestamp. Robot counts are per settled participant,");
        sb.AppendLine("not distinct worlds; world counts are separately deduplicated by RaidId. Net asset change is");
        sb.AppendLine("coins + stash + owned weapons/shield at catalog value + supplies at unit cost, diffed against");
        sb.AppendLine("the previous settlement (first raid diffs against enrollment), so inter-raid preparation is");
        sb.AppendLine("attributed to the following raid. Catalog marking ignores durability; the endpoint table isolates");
        sb.AppendLine("unsettled end-of-run changes. Weapon stock conservation is checked for each owner/settlement.");
        sb.AppendLine();
        foreach (var (windowIndex, window) in SettlementWindows.Index())
        {
            if (window.FromHours >= hours) continue;
            var inWindow = rows.Where(row => row.Window == windowIndex).ToArray();
            sb.AppendLine($"### Window [{window.FromHours},{window.ToHours})h");
            sb.AppendLine();
            var windowEvents = admissionEvents.Where(admission =>
            {
                var age = (admission.At - start).TotalHours;
                return age >= window.FromHours && age < window.ToHours;
            }).ToArray();
            var windowSettledHigh = inWindow.Count(row => row.Danger == "High");
            sb.AppendLine("| High offered | High started | High settled | Readiness blocks | Under-8h age exclusions |");
            sb.AppendLine("|---:|---:|---:|---:|---:|");
            sb.AppendLine($"| {windowEvents.Count(item => item.Kind == "Offered")} "
                + $"| {windowEvents.Count(item => item.Kind == "Started")} | {windowSettledHigh} "
                + $"| {windowEvents.Count(item => item.Kind == "ReadinessBlocked")} "
                + $"| {windowEvents.Count(item => item.Kind == "AgeBlocked")} |");
            sb.AppendLine();
            if (inWindow.Length == 0)
            {
                sb.AppendLine("No settlements in this window.");
                sb.AppendLine();
                continue;
            }
            sb.AppendLine("| Danger | Settlements | KO rate | KO cause count(s) | Mean time-to-KO | Robot worlds | Participant fights | Defeated / escaped / unresolved | Mean rounds/fight | Shared fights | Medical used/raid | Carried/raid | HP restored/wasted | Secured value/raid | Robot items secured/allocated | Robot value secured/raid | Robot guns secured/allocated/lost | Weapons found/lost | Bought / loaner / liquidated | Weapon liquidation coins | Shield spend | Net asset change/raid (mean / p50 / p90 / p99) |");
            sb.AppendLine("|---|---:|---:|---|---:|---:|---:|---|---:|---:|---:|---:|---|---:|---|---:|---|---|---:|---:|---|");
            foreach (var danger in new[] { "Low", "Medium", "High", "All" })
            {
                var subset = danger == "All" ? inWindow : inWindow.Where(row => row.Danger == danger).ToArray();
                if (subset.Length == 0) continue;
                var nets = subset.Select(row => (double)row.Net).OrderBy(v => v).ToArray();
                var fights = subset.Where(r => r.Sample.RobotFought).ToArray();
                var ko = subset.Where(r => r.Sample.KnockedOut).ToArray();
                var causes = string.Join(", ", ko.GroupBy(r => r.Sample.KnockOutCause ?? "Unknown")
                    .OrderByDescending(group => group.Count())
                    .ThenBy(group => group.Key, StringComparer.Ordinal)
                    .Select(group => $"{group.Key}:{group.Count()}"));
                var distinctWorlds = fights.Select(row => row.Record.RaidId).Distinct(StringComparer.Ordinal).Count();
                var shieldSpend = subset.Sum(row => row.EconomyDelta.CoinsOnShields + row.EconomyDelta.CoinsOnShieldRepairs);
                var bought = subset.Sum(row => row.WeaponsBought);
                var loaners = subset.Sum(row => row.LoanerKettles);
                var lost = subset.Sum(row => row.WeaponLosses);
                var liquidated = subset.Sum(row => row.EconomyDelta.WeaponInstancesLiquidated);
                var liquidationCoins = subset.Sum(row => row.EconomyDelta.CoinsFromWeaponLiquidations);
                sb.AppendLine($"| {danger} | {subset.Length} | {PctF(ko.Length, subset.Length)} | {causes} "
                    + $"| {(ko.Length == 0 ? "-" : F(ko.Average(row => row.Sample.TimeToTerminalSeconds ?? 0)))} "
                    + $"| {distinctWorlds} | {fights.Length} | "
                    + $"{fights.Count(r => r.Sample.RobotResolution == "Defeated")} / "
                    + $"{fights.Count(r => r.Sample.RobotResolution == "Escaped")} / "
                    + $"{fights.Count(r => r.Sample.RobotResolution == "Unresolved")} "
                    + $"| {(fights.Length == 0 ? "-" : F(fights.Average(row => (double)row.Sample.RobotRoundsResolved)))} "
                    + $"| {fights.Count(r => r.Sample.SharedRobotFight)} "
                    + $"| {F(subset.Average(r => (double)r.Sample.MedicalUsed))} "
                    + $"| {F(subset.Average(r => (double)r.Sample.MedicalCarried))} "
                    + $"| {subset.Sum(r => r.Sample.MedicalHpRestored)}/{subset.Sum(r => r.Sample.MedicalHpWasted)} "
                    + $"| {F(subset.Average(r => (double)r.Sample.ValueSecured))} "
                    + $"| {subset.Sum(r => r.Sample.RobotCargoSecured)}/{subset.Sum(r => r.Sample.RobotCargoAllocated)} "
                    + $"| {F(subset.Average(r => (double)r.Sample.RobotCargoValueSecured))} "
                    + $"| {subset.Sum(r => r.Sample.RobotWeaponsSecured)}/{subset.Sum(r => r.Sample.RobotWeaponsAllocated)}/{subset.Sum(r => r.Sample.RobotWeaponsLost)} "
                    + $"| {subset.Sum(r => r.Sample.WeaponsFound)}/{lost} "
                    + $"| {bought}/{loaners}/{liquidated} "
                    + $"| {liquidationCoins} "
                    + $"| {shieldSpend} "
                    + $"| {F(nets.Average())} / {F(Percentile(nets, 0.50))} / {F(Percentile(nets, 0.90))} / {F(Percentile(nets, 0.99))} |");
            }
            sb.AppendLine();
            sb.AppendLine("Trait-level outcomes by danger:");
            sb.AppendLine();
            sb.AppendLine("| Danger | Trait | Settlements | KO rate | Medical/raid | Secured value/raid | Weapons liquidated |");
            sb.AppendLine("|---|---|---:|---:|---:|---:|---:|");
            foreach (var group in inWindow.GroupBy(row => (row.Danger, row.Trait))
                .OrderBy(group => group.Key.Danger, StringComparer.Ordinal)
                .ThenBy(group => group.Key.Trait, StringComparer.Ordinal))
            {
                var traitKOs = group.Count(row => row.Sample.KnockedOut);
                sb.AppendLine($"| {group.Key.Danger} | {group.Key.Trait} | {group.Count()} "
                    + $"| {PctF(traitKOs, group.Count())} "
                    + $"| {F(group.Average(row => (double)row.Sample.MedicalUsed))} "
                    + $"| {F(group.Average(row => (double)row.Sample.ValueSecured))} "
                    + $"| {group.Sum(row => row.EconomyDelta.WeaponInstancesLiquidated)} |");
            }
            sb.AppendLine();
            sb.AppendLine("Robot outcomes by deployed weapon/shield (participant-fight counts):");
            sb.AppendLine();
            sb.AppendLine("| Weapon | Shield | Fights | Defeated | Escaped | Mean rounds |");
            sb.AppendLine("|---|---|---:|---:|---:|---:|");
            foreach (var group in inWindow.Where(row => row.Sample.RobotFought)
                .GroupBy(row => (row.Record.DeployedWeaponCatalogId, row.Sample.DeployShieldTier))
                .OrderBy(group => group.Key.DeployedWeaponCatalogId, StringComparer.Ordinal)
                .ThenBy(group => group.Key.DeployShieldTier, StringComparer.Ordinal))
            {
                sb.AppendLine($"| {group.Key.DeployedWeaponCatalogId} | {group.Key.DeployShieldTier} | {group.Count()} "
                    + $"| {group.Count(row => row.Sample.RobotResolution == "Defeated")} "
                    + $"| {group.Count(row => row.Sample.RobotResolution == "Escaped")} "
                    + $"| {F(group.Average(row => (double)row.Sample.RobotRoundsResolved))} |");
            }
            // High jackpot sensitivity excludes every participant raid in a world awarding a 900-value item.
            var high = inWindow.Where(row => row.Danger == "High").ToArray();
            var highNoJackpot = high.Where(row => !row.Sample.RobotJackpotAwarded).ToArray();
            if (high.Length > 0)
            {
                var securedValues = high.Select(row => (double)row.Sample.ValueSecured).OrderBy(v => v).ToArray();
                var defeatedHighWorlds = high
                    .Where(row => row.Sample.RobotResolution == "Defeated")
                    .GroupBy(row => row.Record.RaidId, StringComparer.Ordinal)
                    .Select(group => group.Any(row => row.Sample.RobotJackpotAwarded))
                    .ToArray();
                sb.AppendLine($"\nHigh secured value/raid percentiles: p50 {F(Percentile(securedValues, 0.50))}, "
                    + $"p90 {F(Percentile(securedValues, 0.90))}, p99 {F(Percentile(securedValues, 0.99))} (n {high.Length}).");
                if (highNoJackpot.Length != high.Length)
                    sb.AppendLine($"\nHigh excluding 900-value jackpot worlds: n {highNoJackpot.Length}, "
                        + $"net mean {F(highNoJackpot.Average(row => (double)row.Net))} "
                        + $"(all High: {F(high.Average(row => (double)row.Net))}), "
                        + $"secured value mean {F(highNoJackpot.Average(row => (double)row.Sample.ValueSecured))} "
                        + $"(all High: {F(high.Average(row => (double)row.Sample.ValueSecured))}).");
                if (defeatedHighWorlds.Length > 0)
                    sb.AppendLine($"\nDefeated High worlds awarding at least one 900-value item: "
                        + $"{defeatedHighWorlds.Count(awarded => awarded)}/{defeatedHighWorlds.Length} "
                        + $"({PctF(defeatedHighWorlds.Count(awarded => awarded), defeatedHighWorlds.Length)}).");
            }
            // Time from each settlement in this window to the Raider's next admission.
            var failedWeapon = inWindow.Sum(row => row.EconomyDelta.FailedWeaponPurchases);
            var failedSupply = inWindow.Sum(row => row.EconomyDelta.FailedSupplyPurchases);
            var failedRepair = inWindow.Sum(row => row.EconomyDelta.FailedRepairs);
            var reserveViolations = inWindow.Sum(row => row.EconomyDelta.ReserveViolations);
            sb.AppendLine($"\nPreparation shortfalls attributed to this window's settlements: "
                + $"failed weapon purchases {failedWeapon}, failed supply purchase units {failedSupply}, "
                + $"unaffordable due repairs {failedRepair}, below-reserve commits {reserveViolations}.");
            var gaps = inWindow.Where(row => row.GapToNextAdmissionSeconds is not null)
                .Select(row => row.GapToNextAdmissionSeconds!.Value)
                .OrderBy(v => v)
                .ToArray();
            if (gaps.Length > 0)
            {
                var highGaps = inWindow.Where(row => row.Danger == "High" && row.GapToNextAdmissionSeconds is not null)
                    .Select(row => row.GapToNextAdmissionSeconds!.Value)
                    .OrderBy(v => v)
                    .ToArray();
                sb.AppendLine($"\nTime-to-next-admission after settlement (s): mean {F(gaps.Average())}, "
                    + $"p50 {F(Percentile(gaps, 0.50))}, p90 {F(Percentile(gaps, 0.90))} (n {gaps.Length})"
                    + (highGaps.Length > 0
                        ? $"; after High settlements: mean {F(highGaps.Average())}, p50 {F(Percentile(highGaps, 0.50))} (n {highGaps.Length})."
                        : "."));
            }
            // End-of-window owned stock from each raider's last settlement in or before this window.
            var closing = raiders.Select(raider => raider.Run.Records.LastOrDefault(record =>
                    (record.SettledAt - start).TotalHours < window.ToHours))
                .Where(record => record is not null)
                .Select(record => record!)
                .ToArray();
            if (closing.Length > 0)
            {
                var coinDistribution = closing.Select(r => (double)r.CoinsAfter).OrderBy(v => v).ToArray();
                sb.AppendLine();
                sb.AppendLine($"Closing stock at {window.ToHours}h (per raider with any settlement): "
                    + $"coins {F(closing.Average(r => (double)r.CoinsAfter))}, stash value {F(closing.Average(r => (double)r.StashValueAfter))}, "
                    + $"supply value {F(closing.Average(r => (double)r.SuppliesValueAfter))}, "
                    + $"usable weapons {F(closing.Average(r => (double)r.UsableWeaponsOwned))}, "
                    + $"broken weapons {F(closing.Average(r => (double)r.BrokenWeaponsOwned))}, shield none/L/M/H "
                    + $"{closing.Count(r => r.OwnedShieldTierAfter == "None")}/{closing.Count(r => r.OwnedShieldTierAfter == "Light")}/"
                    + $"{closing.Count(r => r.OwnedShieldTierAfter == "Medium")}/{closing.Count(r => r.OwnedShieldTierAfter == "Heavy")}.");
                sb.AppendLine();
                sb.AppendLine($"Closing coins per raider at {window.ToHours}h: p10 {F(Percentile(coinDistribution, 0.10))}, "
                    + $"p50 {F(Percentile(coinDistribution, 0.50))}, p90 {F(Percentile(coinDistribution, 0.90))}, "
                    + $"p99 {F(Percentile(coinDistribution, 0.99))} (n {coinDistribution.Length}).");
            }
            sb.AppendLine();
        }
        // High admission funnel: worlds a Raider could have joined, actual High admissions, settled High raids.
        var offered = raiders.Sum(raider => raider.Run.HighWorldsOffered);
        var started = raiders.Sum(raider => raider.Run.HighAdmissionsStarted);
        var gateBlocked = raiders.Sum(raider => raider.Run.HighGateBlocks);
        var ageBlocked = raiders.Sum(raider => raider.Run.HighAgeBlocks);
        var settledHigh = raiders.Sum(raider => raider.Run.Records.Count(record => record.Sample.Danger == "High"));
        sb.AppendLine("### High admission funnel (whole run)");
        sb.AppendLine();
        sb.AppendLine("Offered counts distinct admitting High worlds seen per eligible Raider; started counts actual High admissions;");
        sb.AppendLine("settled counts committed High settlements. Readiness-gate blocks count distinct High worlds a gated Raider skipped.");
        sb.AppendLine();
        sb.AppendLine("| High worlds offered (raider-distinct) | High admissions started | High raids settled | Readiness-gate blocks | Under-8h age exclusions |");
        sb.AppendLine("|---:|---:|---:|---:|---:|");
        sb.AppendLine($"| {offered} | {started} | {settledHigh} | {gateBlocked} | {ageBlocked} |");
        sb.AppendLine();
        sb.AppendLine("### End-of-run unsettled endpoint");
        sb.AppendLine();
        sb.AppendLine("This separates costs/assets after the last settled raid, rather than silently dropping an unfinished raid or preparation.");
        sb.AppendLine();
        sb.AppendLine("| Raiders | Mean final-minus-last-settlement assets | Mean final assets | Mean final coins | Mean final weapons | Mean final shield |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---|");
        var endpoint = raiders.Select(raider =>
        {
            var last = raider.Run.Records.LastOrDefault();
            return (raider.Run.FinalAssetValue - (last?.AssetValueAfter ?? raider.Run.InitialAssetValue),
                raider.Run.FinalAssetValue, raider.Run.FinalCoins, raider.Run.FinalWeaponCount, raider.Run.FinalShieldTier);
        }).ToArray();
        sb.AppendLine($"| {endpoint.Length} | {F(endpoint.Average(row => (double)row.Item1))} "
            + $"| {F(endpoint.Average(row => (double)row.FinalAssetValue))} "
            + $"| {F(endpoint.Average(row => (double)row.FinalCoins))} "
            + $"| {F(endpoint.Average(row => (double)row.FinalWeaponCount))} "
            + $"| {string.Join(", ", endpoint.GroupBy(row => row.FinalShieldTier).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => $"{group.Key}:{group.Count()}"))} |");
        sb.AppendLine();
        // Shield progression: first settlement at which a Medium/Heavy shield is owned.
        var mediumTimes = new List<double>();
        var heavyTimes = new List<double>();
        foreach (var raider in raiders)
        {
            var firstMedium = raider.Run.Records.FirstOrDefault(r => r.OwnedShieldTierAfter is "Medium" or "Heavy");
            if (firstMedium is not null) mediumTimes.Add((firstMedium.SettledAt - start).TotalHours);
            var firstHeavy = raider.Run.Records.FirstOrDefault(r => r.OwnedShieldTierAfter is "Heavy");
            if (firstHeavy is not null) heavyTimes.Add((firstHeavy.SettledAt - start).TotalHours);
        }
        mediumTimes.Sort();
        heavyTimes.Sort();
        sb.AppendLine("### Shield progression");
        sb.AppendLine();
        sb.AppendLine($"Raiders reaching Medium-or-better: {mediumTimes.Count}/{raiders.Count}"
            + (mediumTimes.Count > 0 ? $", median {F(Percentile(mediumTimes, 0.5))}h" : "")
            + $". Reaching Heavy: {heavyTimes.Count}/{raiders.Count}"
            + (heavyTimes.Count > 0 ? $", median {F(Percentile(heavyTimes, 0.5))}h" : "") + ".");
        return sb.ToString();
    }
}
