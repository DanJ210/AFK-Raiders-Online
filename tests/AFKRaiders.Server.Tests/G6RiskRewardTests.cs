using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using Xunit.Abstractions;

namespace AFKRaiders.Server.Tests;

public sealed class G6RiskRewardTests(ITestOutputHelper output)
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-10-14T12:00:00Z");
    private static readonly string[] Dangers = ["Low", "Medium", "High"];
    private static readonly string[] Slots = ["raider-one", "raider-two"];
    private static readonly StagedSupplyItem[] Supplies =
    [
        new("bandage_white", "White Bandage", "Medical", 2),
        new("bandage_green", "Green Bandage", "Medical", 1),
        new("fizz_cell", "Fizz Cell", "ShieldRecharger", 1)
    ];

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = Start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed record Run(bool Extracted, int Net, double Seconds, bool Early, string Mechanics);

    private static Run FirstRaid(int seed, string slot, string danger, bool attended, bool staged)
    {
        var sim = new RaidSimulation("audit", Start, seed, danger: danger);
        sim.AddAutonomousRaider("one", slot, Start, staged ? Supplies : null);
        var lastCalm = -60;
        var called = false;
        var signal = 3;
        var signalAt = 0;
        for (var t = 5; t <= 1500 && !sim.Completed; t += 5)
        {
            sim.Advance(Start.AddSeconds(t));
            if (!attended || sim.Completed) continue;
            var p = sim.Project("one", Start.AddSeconds(t));
            if (t - signalAt >= 30)
            {
                var points = (t - signalAt) / 30;
                signal = Math.Min(5, signal + points);
                signalAt += points * 30;
            }
            if (!called && p.MyInventory.Count > 0 && (p.MyHealth <= 18 || t >= 1080) && signal >= 3)
            {
                if (sim.QueueHandlerAction($"exit:{t}", "CallExtract", "one", Start.AddSeconds(t)))
                {
                    signal -= 3;
                    called = true;
                }
            }
            else if (!called && p.MyGreed >= 35 && t - lastCalm >= 60 && signal >= 1)
            {
                if (sim.QueueHandlerAction($"calm:{t}", "Calm", "one", Start.AddSeconds(t)))
                {
                    signal--;
                    lastCalm = t;
                }
            }
        }
        Assert.True(sim.Completed);
        var final = sim.Project("one", Start.AddSeconds(1500));
        var terminal = Assert.Single(final.Events, e => e.Kind is "Extracted" or "KnockedOut");
        var extracted = terminal.Kind == "Extracted";
        var supplyCost = staged ? Supplies.Sum(s =>
            (s.Quantity - (final.MyFieldSupplies?.SingleOrDefault(f => f.CatalogId == s.CatalogId)?.Quantity ?? 0)) *
            ShopCatalog.Supplies.Single(d => d.Id == s.CatalogId).Value) : 0;
        return new(extracted, final.MyExtractedLoot.Sum(i => i.Value) - supplyCost,
            (terminal.At - Start).TotalSeconds,
            final.Events.Any(e => e.Kind == "HandlerAction" && e.Reason == "HandlerSupport:CallExtract") ||
                (terminal.At - Start).TotalSeconds < RaidConditions.Profile(danger).MinimumExtractSeconds,
            JsonSerializer.Serialize(new
            {
                final.MyHealth,
                Loot = final.MyExtractedLoot.Select(i => i.CatalogId),
                terminal.Kind,
                terminal.At
            }));
    }

    // Full-tier batches. Either Full test starts both, so the first-raid cohort (2 staging x 3 dangers x
    // 2 attendance x 120 seeds x 2 slots) and the 48 recurring cohorts overlap instead of running serially.
    // Every run is an independent simulation or coordinator; Fast-tier tests never touch these.
    private static readonly Lazy<Task<IReadOnlyDictionary<(bool Staged, string Danger, bool Attended), Run[]>>> FirstRaidRuns =
        new(async () =>
        {
            var groups = new[] { false, true }
                .SelectMany(staged => Dangers.SelectMany(danger => new[] { false, true }
                    .Select(attended => (Staged: staged, Danger: danger, Attended: attended))))
                .ToArray();
            var runs = groups.SelectMany(group => Enumerable.Range(1, 120)
                    .SelectMany(seed => Slots.Select(slot => (Group: group, Seed: seed, Slot: slot))))
                .ToArray();
            var results = await ParallelRuns.Start(runs, run =>
                FirstRaid(run.Seed, run.Slot, run.Group.Danger, run.Group.Attended, run.Group.Staged)).ConfigureAwait(false);
            return groups
                .Select((group, index) => (Group: group, Runs: results.Skip(index * 240).Take(240).ToArray()))
                .ToDictionary(pair => pair.Group, pair => pair.Runs);
        });

    private static readonly Lazy<Task<RecurringCohortResult[]>> RecurringCohorts = new(() =>
        ParallelRuns.Start(
            new[] { false, true }.SelectMany(attended =>
                Enumerable.Range(1, 24).Select(seed => (Attended: attended, Seed: seed))),
            run => RecurringCohort(run.Seed, run.Attended),
            // Scheduling hint only: attended cohorts poll every 5s instead of every 30s.
            run => run.Attended ? 35 : 22));

    private static void StartFullTierBatches()
    {
        _ = FirstRaidRuns.Value;
        _ = RecurringCohorts.Value;
    }

    [Theory]
    [Trait(TestTier.Category, TestTier.Full)]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FrozenFirstRaidCohortMeetsDangerSupportAndNetThresholds(bool staged)
    {
        StartFullTierBatches();
        var batch = await FirstRaidRuns.Value;
        var results = new Dictionary<(string Danger, bool Attended), Run[]>();
        foreach (var danger in Dangers)
            foreach (var attended in new[] { false, true })
            {
                var runs = batch[(staged, danger, attended)];
                results[(danger, attended)] = runs;
                var ordinary = runs.Where(r => r.Extracted && !r.Early).OrderBy(r => r.Seconds).ToArray();
                output.WriteLine($"{(staged ? "Staged" : "Starter")} {danger} {(attended ? "attended" : "unattended")}: " +
                    $"extract={runs.Count(r => r.Extracted)}/{runs.Length} ({runs.Count(r => r.Extracted) / 2.4:F2}%), " +
                    $"mean net={runs.Average(r => r.Net):F2}, ordinary={ordinary.Length}, " +
                    $"ordinary median={(ordinary.Length == 0 ? 0 : ordinary[ordinary.Length / 2].Seconds):F0}s, " +
                    $"early/support={runs.Count(r => r.Extracted && r.Early)}, " +
                    $"before deadline={runs.Count(r => r.Extracted && r.Seconds < RaidConditions.DeadlineSeconds)}");
            }
        double Rate(string danger, bool attended) => results[(danger, attended)].Count(r => r.Extracted) / 240.0;
        double Net(string danger, bool attended) => results[(danger, attended)].Average(r => r.Net);
        Assert.True(Rate("Low", false) >= .8, "Low unattended extraction must be >=80%.");
        Assert.True(Net("Low", false) > 0, "Low unattended mean net must be positive.");
        // 5pp of 240 runs is exactly 12 extractions; compare counts so an exact 5.00pp gap is not lost to
        // floating-point subtraction (BAL-1S starter Medium/High lands exactly on 151 vs 139).
        int Extracted(string danger) => results[(danger, false)].Count(r => r.Extracted);
        Assert.True(Extracted("Low") - Extracted("Medium") >= 12, "Medium failure must rise >=5pp.");
        Assert.True(Extracted("Medium") - Extracted("High") >= 12, "High failure must rise >=5pp.");
        foreach (var danger in new[] { "Medium", "High" })
            Assert.True(Rate(danger, true) - Rate(danger, false) >= .05 ||
                Net(danger, true) >= Net(danger, false) * 1.1, $"{danger} support must improve extraction >=5pp or net >=10%.");
        foreach (var ((danger, _), runs) in results)
        {
            var successful = runs.Where(r => r.Extracted).ToArray();
            Assert.True(successful.Count(r => r.Seconds < RaidConditions.DeadlineSeconds) >= successful.Length * .95);
            var ordinary = successful.Where(r => !r.Early).OrderBy(r => r.Seconds).ToArray();
            // BAL-2 intentionally changes robot risk/rewards and removes the Depot search/personality bonus.
            // A danger band with no ordinary exits is recorded as an experimental departure, not retuned here.
            if (ordinary.Length > 0)
                Assert.InRange(ordinary[ordinary.Length / 2].Seconds, 900, danger == "High" ? 1230 : 1200);
        }
    }

    [Fact]
    public void LateLootIsMoreValuableWithoutInflationOrMoreInstances()
    {
        var catalog = LootCatalog.Default;
        foreach (var danger in Dangers)
        {
            var early = new List<ItemView>();
            var late = new List<ItemView>();
            foreach (var seed in Enumerable.Range(1, 120))
                foreach (var opp in catalog.Opportunities)
                {
                    var a = catalog.CreateOpportunityItems("loot", seed, opp.Id, danger, 0, .35);
                    var b = catalog.CreateOpportunityItems("loot", seed, opp.Id, danger, 1, .35);
                    Assert.Equal(a.Count, b.Count);
                    Assert.Equal(a.Select(i => i.Item.InstanceId), b.Select(i => i.Item.InstanceId));
                    early.AddRange(a.Select(i => i.Item));
                    late.AddRange(b.Select(i => i.Item));
                }
            var earlySalvage = early.Where(i => catalog.GetItem(i.CatalogId).Category != "weapons").ToArray();
            var lateSalvage = late.Where(i => catalog.GetItem(i.CatalogId).Category != "weapons").ToArray();
            output.WriteLine($"{danger}: early={earlySalvage.Average(i => i.Value):F2}, " +
                $"late={lateSalvage.Average(i => i.Value):F2}, field weapons={early.Count - earlySalvage.Length}");
            Assert.True(lateSalvage.Average(i => i.Value) >= earlySalvage.Average(i => i.Value) * 1.05);
            Assert.All(early.Concat(late), i => Assert.Equal(catalog.GetItem(i.CatalogId).Value, i.Value));
            Assert.True(RaidConditions.HazardOdds(danger, 1) > RaidConditions.HazardOdds(danger, 0));
        }
    }

    [Fact]
    public void CalmPressureHavePrivateMonotonicMechanismsAndRealizedEffects()
    {
        RaidProjection AtMinute(string action)
        {
            var sim = new RaidSimulation("support", Start, 1, danger: "Medium");
            sim.AddAutonomousRaider("one", "raider-one", Start);
            sim.AddAutonomousRaider("two", "raider-two", Start);
            sim.Advance(Start.AddSeconds(40));
            Assert.True(sim.QueueHandlerAction("same-id", action, "one", Start.AddSeconds(40)));
            sim.Advance(Start.AddSeconds(60));
            var p = sim.Project("one", Start.AddSeconds(60));
            Assert.DoesNotContain(sim.Project("two", Start.AddSeconds(60)).Events,
                e => e.Kind == "HandlerAction");
            return p;
        }
        var calm = AtMinute("Calm");
        var pressure = AtMinute("Pressure");
        Assert.True(calm.MyGreed < pressure.MyGreed);
        Assert.True(calm.MyMood > pressure.MyMood);
        Assert.True(calm.MyResilience > pressure.MyResilience);
        Assert.True(calm.MyAppetite < pressure.MyAppetite);
        Assert.True(RaidConditions.ExtractChance(calm.MyGreed, 30, false, 0) >
            RaidConditions.ExtractChance(pressure.MyGreed, 30, false, 0));
        var differences = Enumerable.Range(1, 24).Count(seed =>
            FirstRaid(seed, "raider-one", "Medium", false, false).Mechanics !=
            FirstRaid(seed, "raider-one", "Medium", true, false).Mechanics);
        Assert.True(differences > 0);
        output.WriteLine($"Matched attended/unattended outcome differences: {differences}/24.");
        string ForcedOutcome(int seed, string action)
        {
            var sim = new RaidSimulation("forced", Start, seed, danger: "Medium");
            sim.AddAutonomousRaider("one", "raider-one", Start);
            sim.Advance(Start.AddSeconds(40));
            sim.QueueHandlerAction("support", action, "one", Start.AddSeconds(40));
            sim.Advance(Start.AddSeconds(1500));
            var p = sim.Project("one", Start.AddSeconds(1500));
            return JsonSerializer.Serialize(new
            {
                p.MyHealth,
                Loot = p.MyExtractedLoot.Select(i => i.CatalogId),
                Terminal = p.Events.Single(e => e.Kind is "Extracted" or "KnockedOut").At
            });
        }
        var pressureDifferences = Enumerable.Range(1, 24).Count(seed =>
            ForcedOutcome(seed, "Calm") != ForcedOutcome(seed, "Pressure"));
        Assert.True(pressureDifferences > 0);
        output.WriteLine($"Matched Calm/Pressure realized outcome differences: {pressureDifferences}/24.");
    }

    [Fact]
    public void MarketResidenceHasDistinctTruthfulDiaryWithoutNewRewards()
    {
        var sim = new RaidSimulation("diary", Start, 1, danger: "Low");
        sim.AddAutonomousRaider("one", "raider-one", Start);
        sim.Advance(Start.AddSeconds(200));
        var p = sim.Project("one", Start.AddSeconds(200));
        Assert.Equal("Market", p.Players.Single().Location);
        var diary = p.Events.Where(e => e.Kind == "AreaDiary" && e.Location == "Market").ToArray();
        Assert.True(diary.Length >= 6);
        Assert.All(diary, e =>
        {
            Assert.Null(e.ItemInstanceId);
            Assert.Null(e.HealthDelta);
            Assert.Contains("No loot, damage or new actor created.", e.FactsText);
        });
        Assert.Equal(diary.Length, diary.Select(e => e.Text).Distinct().Count());
        sim.Advance(Start.AddSeconds(1500));
        var lines = sim.Project("one", Start.AddSeconds(1500)).Events
            .Select(e => e.Text.Split("Raider: ").Last()).ToArray();
        Assert.All(lines.Zip(lines.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        Assert.All(p.Events.Where(e => e.Kind == "AreaDiary").GroupBy(e => e.Activity),
            group => Assert.Equal(group.Count(), group.Select(e => e.Text.Split("Raider: ").Last()).Distinct().Count()));
    }

    [Fact]
    public void SharedTimelineCommandsConditionsAndOwnershipIgnorePolling()
    {
        foreach (var seed in Enumerable.Range(1, 24))
        {
            RaidProjection[] Play(bool frequent)
            {
                var sim = new RaidSimulation("shared", Start, seed, danger: "Medium");
                sim.AddAutonomousRaider("one", "raider-one", Start);
                sim.AddAutonomousRaider("two", "raider-two", Start);
                if (frequent)
                    for (var t = 1; t <= 100; t++)
                    {
                        sim.Advance(Start.AddSeconds(t));
                        _ = sim.Project("one", Start.AddSeconds(t));
                        _ = sim.Project("two", Start.AddSeconds(t));
                    }
                else sim.Advance(Start.AddSeconds(100));
                Assert.True(sim.QueueHandlerAction("shared-id", "Calm", "one", Start.AddSeconds(100)));
                Assert.True(sim.QueueHandlerAction("shared-id", "Pressure", "two", Start.AddSeconds(100)));
                if (frequent)
                    for (var t = 101; t <= 1500; t++) sim.Advance(Start.AddSeconds(t));
                else sim.Advance(Start.AddSeconds(1500));
                var a = sim.Project("one", Start.AddSeconds(1500));
                var b = sim.Project("two", Start.AddSeconds(1500));
                Assert.Equal(a.Condition, b.Condition);
                Assert.Equal(JsonSerializer.Serialize(a.Robot), JsonSerializer.Serialize(b.Robot));
                Assert.Equal(a.MyExtractedLoot.Count + b.MyExtractedLoot.Count,
                    a.MyExtractedLoot.Concat(b.MyExtractedLoot).Select(i => i.InstanceId).Distinct().Count());
                foreach (var impact in a.Events.Where(e => e.Kind == "ConditionImpact" && e.ParticipantIds.Count == 2))
                    Assert.Equal(impact, b.Events.Single(e => e.Sequence == impact.Sequence));
                var revision = sim.Revision;
                sim.Advance(Start.AddHours(2));
                Assert.Equal(revision, sim.Revision);
                return [a, b];
            }
            Assert.Equal(JsonSerializer.Serialize(Play(false)), JsonSerializer.Serialize(Play(true)));
        }
    }

    [Fact]
    public void PodDeploymentTakesSixtySecondsBeforeTheFirstSurfaceArrival()
    {
        var sim = new RaidSimulation("exit", Start, 1, danger: "Low");
        sim.AddAutonomousRaider("one", "raider-one", Start);
        var marketActivity = Assert.Single(sim.Project("one", Start).Opportunities,
            opportunity => opportunity.Location == "Market").Activity;
        sim.Advance(Start);
        var departure = Assert.Single(sim.Project("one", Start).Events, e => e.Kind == "Travel");
        Assert.Equal(60, departure.DurationSeconds);
        Assert.Equal("Market", departure.Destination);
        Assert.Equal("Traveling", sim.Project("one", Start.AddSeconds(59)).Players.Single().Activity);
        sim.Advance(Start.AddSeconds(60));
        Assert.Equal(marketActivity, sim.Project("one", Start.AddSeconds(60)).Players.Single().Activity);
        Assert.Contains(sim.Project("one", Start).Events,
            e => e.Kind == "Travel" && e.Text.Contains("Desperanza pod", StringComparison.OrdinalIgnoreCase));
    }

    private static (RaidSimulation Simulation, DateTimeOffset ExtractionStartedAt) BeginCalledExtraction()
    {
        var sim = new RaidSimulation("exit", Start, 1, danger: "Low");
        sim.AddAutonomousRaider("one", "raider-one", Start);
        sim.Advance(Start.AddSeconds(40));
        Assert.True(sim.QueueHandlerAction("extract", "CallExtract", "one", Start.AddSeconds(40)));
        sim.Advance(Start.AddSeconds(40));
        sim.Advance(Start.AddSeconds(100));
        var startedAt = Assert.Single(sim.Project("one", Start).Events, e => e.Kind == "ExtractionStarted").At;
        return (sim, startedAt);
    }

    [Fact]
    public void VehicleArrivalOffersAHandlerLeaveButtonAndDoesNotWaitForAHandler()
    {
        var (sim, startedAt) = BeginCalledExtraction();
        Assert.Equal("CallingExtraction",
            sim.Project("one", startedAt.AddSeconds(59)).Players.Single().Activity);
        sim.Advance(startedAt.AddSeconds(60));
        var arrived = Assert.Single(sim.Project("one", startedAt.AddSeconds(60)).Events,
            e => e.Kind == "ExtractionVehicleArrived");
        Assert.Equal("WaitingToDepart", sim.Project("one", startedAt.AddSeconds(60)).Players.Single().Activity);
        Assert.Equal(startedAt.AddSeconds(90),
            sim.Project("one", startedAt.AddSeconds(60)).Players.Single().ActivityEndsAt);

        var leaveAt = startedAt.AddSeconds(65);
        Assert.True(sim.QueueHandlerAction("leave", "DepartExtraction", "one", leaveAt));
        sim.Advance(leaveAt);
        var result = sim.Project("one", leaveAt);
        Assert.Equal("Extracted", result.Players.Single().Activity);
        Assert.Equal(leaveAt, Assert.Single(result.Events, e => e.Kind == "Extracted").At);
        Assert.Single(result.Events, e => e.Kind == "HandlerAction" && e.Reason == "HandlerSupport:DepartExtraction");
        Assert.Contains("four sides", arrived.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void VehicleDepartsAutonomouslyAtNinetySecondsWhenHandlerIsAbsent()
    {
        var (sim, startedAt) = BeginCalledExtraction();
        sim.Advance(startedAt.AddSeconds(90));
        var result = sim.Project("one", startedAt.AddSeconds(90));
        Assert.Equal("Extracted", result.Players.Single().Activity);
        Assert.Equal(startedAt.AddSeconds(90), Assert.Single(result.Events, e => e.Kind == "Extracted").At);
        Assert.DoesNotContain(result.Events, e => e.Kind == "HandlerAction" && e.Reason == "HandlerSupport:DepartExtraction");
    }

    [Fact]
    public void AdmissionCutoffAndFutureCommandTimeAreAuthoritative()
    {
        var sim = new RaidSimulation("late", Start, 1, danger: "Low");
        sim.AddAutonomousRaider("one", "raider-one", Start);
        Assert.False(sim.CanAdmit(Start.AddSeconds(301)));
        Assert.Throws<RaidAccessException>(() => sim.AddAutonomousRaider("two", "raider-two", Start.AddSeconds(301)));
        Assert.True(sim.QueueHandlerAction("future", "Pressure", "one", Start.AddSeconds(200)));
        sim.Advance(Start.AddSeconds(100));
        Assert.DoesNotContain(sim.Project("one", Start.AddSeconds(100)).Events, e => e.Kind == "HandlerAction");
        sim.Advance(Start.AddSeconds(240));
        Assert.All(sim.Project("one", Start.AddSeconds(240)).Events.Where(e => e.Kind == "HandlerAction"),
            e => Assert.True(e.At >= Start.AddSeconds(200)));
    }

    [Fact]
    public void SignalRegenAtCapacityDoesNotDependOnReads()
    {
        int Play(bool reads)
        {
            var clock = new Clock { Now = Start.AddSeconds(-30) };
            var coordinator = new RaidCoordinator(clock, nextSeed: () => 1);
            var handler = coordinator.EnrollHandler("raider-one");
            coordinator.ReadyUp(handler.AccessToken, new("ready"));
            clock.Now = Start;
            coordinator.AdvanceRaids();
            coordinator.SetSignalForTesting(handler.AccessToken, 9);
            clock.Now = Start.AddMinutes(60);
            coordinator.AdvanceRaids();
            if (reads) _ = coordinator.GetHandlerProjection(handler.AccessToken);
            clock.Now = Start.AddMinutes(61);
            coordinator.ExecuteSupportAction(handler.AccessToken, new("calm", "Calm"));
            clock.Now = Start.AddMinutes(62);
            return coordinator.GetHandlerProjection(handler.AccessToken).SignalCurrent;
        }
        Assert.Equal(8, Play(false));
        Assert.Equal(Play(false), Play(true));
    }

    private sealed record RecurringCohortResult(
        bool Attended, int Extracted, int KnockedOut, int Net, IReadOnlySet<string> Conditions);

    private static RecurringCohortResult RecurringCohort(int seed, bool attended)
    {
        var extracted = 0;
        var knockedOut = 0;
        var net = 0;
        var conditions = new HashSet<string>();
        var clock = new Clock();
        var nextSeed = seed;
        var nextId = 0;
        var coordinator = new RaidCoordinator(
            clock,
            nextSeed: () => nextSeed++,
            traderSeed: seed,
            nextId: () => $"g6-{(attended ? "attended" : "unattended")}-{seed:D2}-{nextId++:D4}");
        var enrolled = Slots.Select(coordinator.EnrollHandler).ToArray();
        var settlements = new HashSet<string>();
        var lastCalm = new Dictionary<string, DateTimeOffset>();
        var calledWorlds = new HashSet<string>();
        for (var t = 0; t <= 8 * 3600; t += 5)
        {
            clock.Now = Start.AddSeconds(t);
            coordinator.AdvanceRaids();
            if (!attended && t % 30 != 0) continue;
            foreach (var handler in enrolled)
            {
                var p = coordinator.GetHandlerProjection(handler.AccessToken);
                if (p.LastReturnSummary is { Payoff: { } payoff } summary && settlements.Add(payoff.SettlementId))
                {
                    if (summary.Outcome == "Extracted") extracted++; else knockedOut++;
                    net += payoff.GrossSecuredValue;
                }
                if (p.IsHome || p.Raid is not { } raid) continue;
                conditions.Add(raid.Condition!.Danger);
                if (!attended) continue;
                var key = $"{p.Slot}:{raid.RaidId}";
                if (!calledWorlds.Contains(key) && p.SignalCurrent >= 3 && raid.MyInventory.Count > 0 &&
                    (raid.MyHealth <= 18 || (clock.Now - raid.Events.First(e => e.Kind == "DutyAdmission").At).TotalSeconds >= 1080))
                {
                    try
                    {
                        coordinator.ExecuteSupportAction(handler.AccessToken, new($"exit:{t}", "CallExtract"));
                    }
                    catch (RaidCommandException exception) when (exception.Message == "ExtractionAlreadyInProgress")
                    {
                        // The autonomous exit decision can win the same-tick race.
                    }
                    calledWorlds.Add(key);
                }
                else if (!calledWorlds.Contains(key) && p.SignalCurrent >= 1 && raid.MyGreed >= 35 &&
                    (!lastCalm.TryGetValue(p.Slot, out var last) || clock.Now - last >= TimeSpan.FromSeconds(60)))
                {
                    coordinator.ExecuteSupportAction(handler.AccessToken, new($"calm:{t}", "Calm"));
                    lastCalm[p.Slot] = clock.Now;
                }
            }
        }
        foreach (var handler in enrolled)
        {
            var p = coordinator.GetHandlerProjection(handler.AccessToken);
            Assert.Equal(p.FullJournal!.Count, p.FullJournal.Select(e => e.SourceEventId).Distinct().Count());
            Assert.Equal(p.Stash!.Count, p.Stash.Select(i => i.InstanceId).Distinct().Count());
            Assert.True(p.Coins >= 0);
            Assert.All(p.SupplyStock!, supply => Assert.True(supply.Quantity >= 0));
        }
        return new(attended, extracted, knockedOut, net, conditions);
    }

    [Fact]
    [Trait(TestTier.Category, TestTier.Full)]
    public async Task FrozenEightHourRecurringCohortMeasuresSettlementsAndNonnegativeBalances()
    {
        // The 48 seeded cohorts are independent coordinators; only order-independent sums are aggregated.
        StartFullTierBatches();
        var policies = new[] { false, true };
        var cohorts = await RecurringCohorts.Value;
        foreach (var attended in policies)
        {
            var group = cohorts.Where(cohort => cohort.Attended == attended).ToArray();
            var extracted = group.Sum(cohort => cohort.Extracted);
            var knockedOut = group.Sum(cohort => cohort.KnockedOut);
            var net = group.Sum(cohort => cohort.Net);
            var conditions = group.SelectMany(cohort => cohort.Conditions).ToHashSet();
            var line = $"8h recurring {(attended ? "attended" : "unattended")}: " +
                $"returns={extracted + knockedOut}, extracts={extracted}, KO={knockedOut}, " +
                $"net secured={net}, mean per return={net / (double)(extracted + knockedOut):F2}, " +
                $"observed danger={string.Join(",", conditions.Order())}. Raider economy trades are active; balance is not validated.";
            Assert.Equal(attended
                    ? "8h recurring attended: returns=775, extracts=683, KO=92, net secured=62693, mean per return=80.89, observed danger=Low,Medium. Raider economy trades are active; balance is not validated."
                    : "8h recurring unattended: returns=800, extracts=680, KO=120, net secured=62382, mean per return=77.98, observed danger=High,Low,Medium. Raider economy trades are active; balance is not validated.",
                line);
            output.WriteLine(line);
            Assert.True(net > 0);
            Assert.True(extracted > 0 && knockedOut > 0);
            if (!attended) Assert.Contains("High", conditions);
        }
    }

    [Fact]
    public void UrgencyRemainsFallibleAndMissedDeadlineSettlesAsFailure()
    {
        var urgent = 0;
        var missed = 0;
        foreach (var seed in Enumerable.Range(1, 120))
        {
            var sim = new RaidSimulation("deadline", Start, seed, danger: "Low");
            sim.AddAutonomousRaider("one", "raider-one", Start, personality: new(100, 10));
            sim.Advance(Start.AddSeconds(1500));
            var p = sim.Project("one", Start.AddSeconds(1500));
            urgent += p.Events.Count(e => e.Kind == "ExtractionDecision" && e.Reason == "DeadlineUrgency");
            missed += p.Events.Count(e => e.Kind == "DeadlineExpired");
            Assert.All(p.Events.Where(e => e.Kind == "Extracted"), e => Assert.True(e.At <= p.DeadlineAt));
            if (p.Events.Any(e => e.Kind == "DeadlineExpired"))
            {
                Assert.Equal("KnockedOut", p.Players.Single().Activity);
                Assert.Empty(p.MyExtractedLoot);
                Assert.Contains("World deadline", p.MyCauseOfDefeat);
            }
        }
        output.WriteLine($"Max-greed stress fixture: urgent decisions={urgent}, missed deadlines={missed}/120.");
        Assert.True(urgent > 0);
        Assert.True(missed > 0);
    }

    [Fact]
    public void InterruptedSearchBurnsUnfinishedLootAndKeepsOtherRaiderSearching()
    {
        var sim = new RaidSimulation("interrupt-search", Start, 1, danger: "Low");
        sim.AddAutonomousRaider("one", "raider-one", Start);
        sim.AddAutonomousRaider("two", "raider-two", Start);
        var marketActivity = Assert.Single(sim.Project("one", Start).Opportunities,
            opportunity => opportunity.Location == "Market").Activity;
        var t = 0;
        while (sim.Project("one", Start.AddSeconds(t)).Players.Single(p => p.PlayerId == "one").Activity != marketActivity)
        {
            t++;
            sim.Advance(Start.AddSeconds(t));
            Assert.InRange(t, 1, 60);
        }
        Assert.True(sim.QueueHandlerAction("exit", "CallExtract", "one", Start.AddSeconds(t)));
        sim.Advance(Start.AddSeconds(t + 50));
        var one = sim.Project("one", Start.AddSeconds(t + 50));
        var two = sim.Project("two", Start.AddSeconds(t + 50));
        Assert.Empty(one.MyInventory);
        Assert.Empty(one.MyExtractedLoot);
        Assert.Equal(2, two.MyInventory.Count);
        Assert.DoesNotContain(one.Events, e => e.Kind == "ItemAllocated");
        Assert.DoesNotContain(two.Events, e => e.Kind == "HandlerAction");
        Assert.Contains(one.Events, e => e.Kind == "ActivityInterrupted");
    }

    [Fact]
    public void AbandonedSearchClosesBeforeLateRaiderArrives()
    {
        var sim = new RaidSimulation("abandoned-search", Start, 1, danger: "Low");
        sim.AddAutonomousRaider("one", "raider-one", Start);
        sim.Advance(Start.AddSeconds(60));
        var market = Assert.Single(sim.Project("one", Start.AddSeconds(60)).Opportunities,
            opportunity => opportunity.Location == "Market");
        Assert.True(sim.QueueHandlerAction("exit", "CallExtract", "one", Start.AddSeconds(60)));
        sim.Advance(Start.AddSeconds(60));

        sim.Advance(market.ClosesAt!.Value);
        sim.AddAutonomousRaider("two", "raider-two", Start.AddSeconds(80));
        sim.Advance(Start.AddSeconds(140));

        var lateArrival = sim.Project("two", Start.AddSeconds(140));
        Assert.Equal("Resolved", Assert.Single(lateArrival.Opportunities,
            opportunity => opportunity.OpportunityId == market.OpportunityId).Status);
        Assert.Contains(lateArrival.Events, e => e.Kind == "OpportunityExhausted");
    }

    [Fact]
    public void IndependentlyExtractingRaidersShareTheOpenVehicleWithoutSharingSettlement()
    {
        var sim = new RaidSimulation("shared-extraction", Start, 1, danger: "Low");
        sim.AddAutonomousRaider("one", "raider-one", Start);
        sim.AddAutonomousRaider("two", "raider-two", Start);
        sim.Advance(Start.AddSeconds(60));

        Assert.True(sim.QueueHandlerAction("exit-one", "CallExtract", "one", Start.AddSeconds(60)));
        Assert.True(sim.QueueHandlerAction("exit-two", "CallExtract", "two", Start.AddSeconds(60)));
        sim.Advance(Start.AddSeconds(60));
        sim.Advance(Start.AddSeconds(150));

        var oneAtWindow = sim.Project("one", Start.AddSeconds(150));
        var twoAtWindow = sim.Project("two", Start.AddSeconds(150));
        Assert.Equal("WaitingToDepart", oneAtWindow.Players.Single(p => p.PlayerId == "one").Activity);
        Assert.Equal("WaitingToDepart", twoAtWindow.Players.Single(p => p.PlayerId == "two").Activity);
        var sharedCall = oneAtWindow.Events
            .Concat(twoAtWindow.Events)
            .Where(evt => evt.Kind == "SharedExtractionCalled")
            .DistinctBy(evt => evt.Sequence)
            .Single();
        Assert.Single(sharedCall.ParticipantIds);
        Assert.True(
            new[] { "one", "two" }.Contains(
                sharedCall.ParticipantIds[0],
                StringComparer.Ordinal));
        var vehicleArrivals = oneAtWindow.Events
            .Concat(twoAtWindow.Events)
            .Where(evt => evt.Kind == "ExtractionVehicleArrived")
            .DistinctBy(evt => evt.Sequence)
            .ToArray();
        Assert.True(vehicleArrivals.Length == 1,
            string.Join("; ", vehicleArrivals.Select(e => $"{e.At:O} {e.Text}")));
        Assert.Equal(["one", "two"], vehicleArrivals[0].ParticipantIds.Order());
        Assert.Contains(oneAtWindow.Events, e => e.Kind == "ExtractionJoined");
        Assert.Contains(twoAtWindow.Events, e => e.Kind == "ExtractionJoined");

        Assert.True(sim.QueueHandlerAction("depart-one", "DepartExtraction", "one", Start.AddSeconds(150)));
        sim.Advance(Start.AddSeconds(150));
        sim.Advance(Start.AddSeconds(200));

        Assert.Equal("Extracted", sim.Project("one", Start.AddSeconds(200)).Players.Single(p => p.PlayerId == "one").Activity);
        Assert.Equal("Extracted", sim.Project("two", Start.AddSeconds(200)).Players.Single(p => p.PlayerId == "two").Activity);
        Assert.Single(sim.Project("one", Start.AddSeconds(200)).Events, e => e.Kind == "Extracted");
        Assert.Single(sim.Project("two", Start.AddSeconds(200)).Events, e => e.Kind == "Extracted");
    }

    [Fact]
    public void ExtractionRecipientProjectionFingerprintTracksOnlyPlatformParticipants()
    {
        var sim = NewExtractionRecipientWorld();
        var projection = sim.Project("one", Start);
        var players = projection.Players.ToDictionary(player => player.PlayerId);
        var active = projection.ActiveExtractionParticipantIds!;
        Assert.Equal(["one", "two"], active);
        Assert.True(PlayerPresentation.IsCoPresent(players["one"], players["two"], active));
        Assert.False(PlayerPresentation.IsCoPresent(players["one"], players["three"], active));
        Assert.False(PlayerPresentation.IsCoPresent(players["one"], players["four"], active));
        var safeProjection = RaidCoordinator.ProjectRaidForJsonTransport(
            projection,
            "one",
            includeTechnicalDiagnostics: false);
        var safeActive = safeProjection
            .GetProperty("activeExtractionParticipantIds")
            .EnumerateArray()
            .Select(value => value.GetString()!)
            .ToArray();
        Assert.Equal("one", safeActive[0]);
        Assert.StartsWith("nearby:", safeActive[1]);
        Assert.Equal(
            1,
            sim.OtherActiveRaidersAt("Extraction Platform", "one", Start));
        Assert.Equal(
            0,
            sim.OtherActiveRaidersAt("Extraction Platform", "three", Start));

        var snapshot = JsonSerializer.Serialize(new
        {
            Players = projection.Players
                .Select(player => new
                {
                    player.PlayerId,
                    player.Location,
                    player.Activity
                })
                .ToArray(),
            Events = new[] { "one", "two", "three", "four" }
                .SelectMany(playerId => sim.Project(playerId, Start).Events
                    .Where(evt => evt.Kind is
                        "SharedExtractionCalled" or
                        "ExtractionVehicleArrived" or
                        "ExtractionJoined")
                    .Select(evt => new
                    {
                        Owner = playerId,
                        evt.Sequence,
                        evt.At,
                        evt.Kind,
                        evt.Text,
                        evt.ParticipantIds
                    }))
                .OrderBy(evt => evt.Owner, StringComparer.Ordinal)
                .ThenBy(evt => evt.Sequence)
                .ToArray()
        });
        var fingerprint = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(snapshot)));
        output.WriteLine($"Extraction recipient projection fingerprint: {fingerprint}");
        Assert.Equal(
            "54D3E30215E4943827604C236DB5272854A83A0B2DD38DFA7D3A8BFB3E2504EB",
            fingerprint);

        var extractionEvents = projection.Events
            .Where(evt => evt.Kind is
                "SharedExtractionCalled" or
                "ExtractionJoined" or
                "ExtractionVehicleArrived")
            .ToArray();
        Assert.Equal(["one"], Assert.Single(
            extractionEvents,
            evt => evt.Kind == "SharedExtractionCalled").ParticipantIds);
        Assert.Equal(["one", "two"], Assert.Single(
            extractionEvents,
            evt => evt.Kind == "ExtractionJoined").ParticipantIds);
        Assert.DoesNotContain(
            sim.Project("three", Start).Events,
            evt => evt.Kind is
                "SharedExtractionCalled" or
                "ExtractionJoined" or
                "ExtractionVehicleArrived");
        Assert.DoesNotContain(
            sim.Project("four", Start).Events,
            evt => evt.Kind is
                "SharedExtractionCalled" or
                "ExtractionJoined" or
                "ExtractionVehicleArrived");
    }

    [Fact]
    public void ExtractionRecipientsReplayExactlyAcrossRestartAndRepeatedDeadlines()
    {
        var uninterrupted = NewExtractionRecipientWorld();
        uninterrupted.Advance(Start.AddSeconds(60));
        uninterrupted.Advance(Start.AddSeconds(90));
        uninterrupted.Advance(Start.AddSeconds(1500));

        var checkpointSource = NewExtractionRecipientWorld();
        checkpointSource.Advance(Start.AddSeconds(60));
        var checkpoint = checkpointSource.CaptureDurableState();
        Assert.Equal(
            ["one", "two"],
            checkpointSource.Project("one", Start.AddSeconds(60))
                .ActiveExtractionParticipantIds);

        var restored = NewExtractionRecipientWorld(staggerSecondJoin: true);
        restored.Advance(Start.AddSeconds(60));
        Assert.Equal(
            ["one"],
            restored.Project("one", Start.AddSeconds(60))
                .ActiveExtractionParticipantIds);
        Assert.NotEqual(
            CommittedExtractionTimeline(checkpointSource),
            CommittedExtractionTimeline(restored));

        restored.RestoreDurableState(checkpoint);
        Assert.Equal(
            checkpointSource.Project("one", Start.AddSeconds(60))
                .ActiveExtractionParticipantIds,
            restored.Project("one", Start.AddSeconds(60))
                .ActiveExtractionParticipantIds);
        Assert.Equal(
            CommittedExtractionTimeline(checkpointSource),
            CommittedExtractionTimeline(restored));
        Assert.Equal(
            CommittedEventTimeline(checkpointSource),
            CommittedEventTimeline(restored));

        restored.Advance(Start.AddSeconds(60));
        restored.Advance(Start.AddSeconds(90));
        restored.Advance(Start.AddSeconds(90));
        restored.Advance(Start.AddSeconds(1500));

        Assert.Equal(
            CommittedEventTimeline(uninterrupted),
            CommittedEventTimeline(restored));
        Assert.Equal(
            ProjectedEventTimeline(uninterrupted),
            ProjectedEventTimeline(restored));
        Assert.Equal(
            FinalOutcomeTimeline(uninterrupted),
            FinalOutcomeTimeline(restored));

        var beforeRepeatedDeadline = CommittedEventTimeline(restored);
        restored.Advance(Start.AddSeconds(1500));
        Assert.Equal(beforeRepeatedDeadline, CommittedEventTimeline(restored));
        Assert.Equal(
            beforeRepeatedDeadline
                .Where(line => line.Contains("|DeadlineStage|", StringComparison.Ordinal))
                .ToArray()
                .Distinct(StringComparer.Ordinal)
                .Count(),
            beforeRepeatedDeadline.Count(
                line => line.Contains("|DeadlineStage|", StringComparison.Ordinal)));
    }

    [Fact]
    public void RaiderJoiningAtVehicleArrivalIsNotBackfilledIntoTheEarlierArrivalEvent()
    {
        var sim = NewExtractionRecipientWorld(staggerSecondJoin: true);
        Assert.True(sim.QueueHandlerAction(
            "recipient-exit-two-at-arrival",
            "CallExtract",
            "two",
            Start.AddSeconds(60)));

        sim.Advance(Start.AddSeconds(60));

        var projection = sim.Project("one", Start.AddSeconds(60));
        Assert.Equal(["one", "two"], projection.ActiveExtractionParticipantIds);
        Assert.Equal(["one", "two"], Assert.Single(
            projection.Events,
            evt => evt.Kind == "ExtractionJoined" &&
                evt.At == Start.AddSeconds(60)).ParticipantIds);
        Assert.Equal(["one"], Assert.Single(
            projection.Events,
            evt => evt.Kind == "ExtractionVehicleArrived" &&
                evt.At == Start.AddSeconds(60)).ParticipantIds);
    }

    [Fact]
    public void StaggeredEnvironmentalParticipantsMatchActualLocationAndAliveState()
    {
        var impacts = 0;
        var shared = 0;
        foreach (var seed in Enumerable.Range(1, 24))
        {
            var sim = new RaidSimulation("occupancy", Start, seed, danger: "High");
            sim.AddAutonomousRaider("one", "raider-one", Start);
            sim.Advance(Start.AddSeconds(100));
            sim.AddAutonomousRaider("two", "raider-two", Start.AddSeconds(100));
            sim.Advance(Start.AddSeconds(1500));
            var one = sim.Project("one", Start.AddSeconds(1500));
            var two = sim.Project("two", Start.AddSeconds(1500));
            var all = one.Events.Concat(two.Events).GroupBy(e => e.Sequence).Select(g => g.First()).OrderBy(e => e.Sequence);
            var location = new Dictionary<string, string> { ["one"] = "Entry Tunnel", ["two"] = "Entry Tunnel" };
            var absent = new HashSet<string> { "two" };
            foreach (var evt in all)
            {
                foreach (var player in evt.ParticipantIds)
                {
                    if (evt.Kind is "Travel" or "Downed" or "Extracted" or "KnockedOut") absent.Add(player);
                    if (evt.Kind == "DutyAdmission") absent.Remove(player);
                    if (evt.Kind == "Arrived")
                    {
                        location[player] = evt.Location!;
                        absent.Remove(player);
                    }
                }
                if (evt.Kind != "ConditionImpact") continue;
                impacts++;
                if (evt.ParticipantIds.Count == 2) shared++;
                var present = location.Keys.Where(p => !absent.Contains(p) && location[p] == evt.Location).Order().ToArray();
                Assert.Equal(present, evt.ParticipantIds.Order());
                foreach (var p in present)
                    Assert.Contains((p == "one" ? one : two).Events, e => e.Sequence == evt.Sequence);
                foreach (var p in location.Keys.Except(present))
                    Assert.DoesNotContain((p == "one" ? one : two).Events, e => e.Sequence == evt.Sequence);
            }
        }
        output.WriteLine($"Staggered real-occupant impacts={impacts}, co-present impacts={shared}.");
        Assert.True(impacts > 0 && shared > 0);
    }

    [Fact]
    public void RecurringPersonalityCoolsOrResetsAndVoiceDoesNotRestart()
    {
        foreach (var seed in Enumerable.Range(1, 24))
        {
            var sim = new RaidSimulation("old", Start, seed, danger: "Medium");
            sim.AddAutonomousRaider("one", "raider-one", Start);
            sim.Advance(Start.AddSeconds(1500));
            var p = sim.Project("one", Start.AddSeconds(1500));
            var personality = sim.Personality("one");
            var cooled = p.Players.Single().Activity == "KnockedOut" ? new RaiderPersonality(0, 0) :
                new((int)(personality.Greed * .65), Math.Max(0, personality.Mood));
            var next = new RaidSimulation("new", Start.AddSeconds(1600), seed + 1, danger: "Low");
            next.AddAutonomousRaider("one", "raider-one", Start.AddSeconds(1600),
                personality: cooled, voiceState: sim.VoiceState("one"));
            var resumed = next.Project("one", Start.AddSeconds(1600));
            Assert.Equal(cooled.Greed, resumed.MyGreed);
            Assert.Equal(cooled.Mood, resumed.MyMood);
            Assert.NotEqual(p.Events.Last().Text.Split("Raider: ").Last(), resumed.Events.First().Text.Split("Raider: ").Last());
        }
    }

    private static RaidSimulation NewExtractionRecipientWorld(
        bool staggerSecondJoin = false)
    {
        var sim = new RaidSimulation(
            "extraction-recipients",
            Start,
            17,
            narrator: null,
            catalog: null,
            useTableBackedLoot: false,
            fastPacing: false,
            riskReward: true,
            danger: "Low",
            conditionMomentum: 0,
            balanceExperimentArm: BalanceExperimentArm.Arm3Baseline,
            diaryAsideSelector: null,
            maxRaiders: 4);
        foreach (var (playerId, slot) in new[]
        {
            ("one", "raider-one"),
            ("two", "raider-two"),
            ("three", "raider-003"),
            ("four", "raider-004")
        })
            sim.AddAutonomousRaider(playerId, slot, Start);

        ArrangeRaiderAt(sim, "one", "Extraction Platform", "Ready");
        ArrangeRaiderAt(sim, "two", "Extraction Platform", "Ready");
        ArrangeRaiderAt(sim, "three", "Extraction Platform", "Ready");
        ArrangeRaiderAt(sim, "four", "Market", "Ready");
        Assert.True(sim.QueueHandlerAction("recipient-exit-one", "CallExtract", "one", Start));
        if (!staggerSecondJoin)
            Assert.True(sim.QueueHandlerAction(
                "recipient-exit-two",
                "CallExtract",
                "two",
                Start));
        sim.Advance(Start);
        return sim;
    }

    private static void ArrangeRaiderAt(
        RaidSimulation sim,
        string playerId,
        string location,
        string activity)
    {
        var roster = (System.Collections.IList)typeof(RaidSimulation)
            .GetField(
                "raiders",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
            .GetValue(sim)!;
        var raider = roster.Cast<object>().Single(candidate =>
            candidate.GetType().GetProperty("PlayerId")!.GetValue(candidate)!.Equals(playerId));
        var type = raider.GetType();
        type.GetProperty("Location")!.SetValue(raider, location);
        type.GetProperty("Activity")!.SetValue(raider, activity);
        type.GetProperty("Destination")!.SetValue(raider, null);
        type.GetProperty("ActivityEndsAt")!.SetValue(raider, Start);
        type.GetProperty("ActivityStartedAt")!.SetValue(raider, Start);
        type.GetProperty("NextDiaryAt")!.SetValue(raider, null);
        type.GetProperty("EmergencyExtract")!.SetValue(raider, false);
        var route = (Queue<string>)type.GetProperty("Route")!.GetValue(raider)!;
        route.Clear();
        if (location != "Extraction Platform")
            foreach (var next in new[]
            {
                "Salvage Yard",
                "Market",
                "Service Depot",
                "Extraction Platform"
            })
                route.Enqueue(next);
    }

    private static string[] CommittedExtractionTimeline(RaidSimulation sim)
    {
        var at = Start.AddSeconds(1500);
        return sim.Project("one", at).Events
            .Concat(sim.Project("two", at).Events)
            .Concat(sim.Project("three", at).Events)
            .Concat(sim.Project("four", at).Events)
            .Where(evt => evt.Kind is
                "SharedExtractionCalled" or
                "ExtractionVehicleArrived" or
                "ExtractionJoined")
            .DistinctBy(evt => evt.Sequence)
            .OrderBy(evt => evt.Sequence)
            .Select(EventSignature)
            .ToArray();
    }

    private static string[] CommittedEventTimeline(RaidSimulation sim)
    {
        var at = Start.AddSeconds(1500);
        return sim.Project("one", at).Events
            .Concat(sim.Project("two", at).Events)
            .Concat(sim.Project("three", at).Events)
            .Concat(sim.Project("four", at).Events)
            .DistinctBy(evt => evt.Sequence)
            .OrderBy(evt => evt.Sequence)
            .Select(EventSignature)
            .ToArray();
    }

    private static string[] ProjectedEventTimeline(RaidSimulation sim)
    {
        var at = Start.AddSeconds(1500);
        return new[] { "one", "two", "three", "four" }
            .SelectMany(playerId => sim.Project(playerId, at).Events
                .OrderBy(evt => evt.Sequence)
                .Select(evt => $"{playerId}|{EventSignature(evt)}"))
            .ToArray();
    }

    private static string[] FinalOutcomeTimeline(RaidSimulation sim)
    {
        var at = Start.AddSeconds(1500);
        return new[] { "one", "two", "three", "four" }
            .Select(playerId =>
            {
                var projection = sim.Project(playerId, at);
                var player = projection.Players.Single(
                    candidate => candidate.PlayerId == playerId);
                return JsonSerializer.Serialize(new
                {
                    player.PlayerId,
                    player.Location,
                    player.Activity,
                    projection.MyInventory,
                    projection.MyExtractedLoot
                });
            })
            .ToArray();
    }

    private static string EventSignature(RaidEventView evt) =>
        $"{evt.Sequence}|{evt.At:O}|{evt.Kind}|{string.Join(',', evt.ParticipantIds)}|{evt.Text}|{evt.Reason}";
}
