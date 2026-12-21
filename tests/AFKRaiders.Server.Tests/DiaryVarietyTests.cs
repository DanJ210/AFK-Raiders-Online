using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AFKRaiders.Server.AI;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class DiaryVarietyTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-11-08T00:00:00Z");
    private static readonly string[] RobotAttackNames =
        RobotAttackCatalog.Default.Profiles
            .SelectMany(profile => profile.Attacks)
            .Select(attack => attack.Name)
            .ToArray();

    [Fact]
    public void ExhaustionUsesLeastRecentEligibleLineWithStableTies()
    {
        var memory = new NarrationSelectionMemory();
        Assert.Equal("a", NarrationSelectionMemory.Select(["a", "b"], [memory]));
        Assert.Equal("b", NarrationSelectionMemory.Select(["a", "b"], [memory]));
        Assert.Equal("a", NarrationSelectionMemory.Select(["a", "b"], [memory]));
        Assert.Equal("b", NarrationSelectionMemory.Select(["a", "b"], [memory]));
        Assert.Throws<InvalidOperationException>(() => NarrationSelectionMemory.Select([], [memory]));
        Assert.Equal("only", NarrationSelectionMemory.Select(["only"], [memory]));
        Assert.Equal("only", NarrationSelectionMemory.Select(["only"], [memory]));
    }

    [Fact]
    public void EligibilityPrecedesRecencyAndCheckpointPreservesHubMemory()
    {
        var memory = new NarrationSelectionMemory();
        NarrationSelectionMemory.Select(["eligible"], [memory]);
        Assert.Equal("eligible", NarrationSelectionMemory.Select(["eligible"], [memory]));
        var restored = new NarrationSelectionMemory();
        restored.Restore(memory.Snapshot());
        var hub = NarrationContent.Default.Pool("hub.activities");
        for (var sequence = 0; sequence < hub.Count * 3; sequence++)
            Assert.Equal(NarrationSelectionMemory.Select(hub, [memory]),
                NarrationSelectionMemory.Select(hub, [restored]));
        Assert.DoesNotContain("never-eligible", memory.Snapshot().LineUses!.Keys);
    }

    [Fact]
    public void SharedSelectionUsesEachRecipientsRecencyNotTheirDifferentQuoteCounts()
    {
        var one = new NarrationSelectionMemory();
        var two = new NarrationSelectionMemory();
        NarrationSelectionMemory.Select(["b"], [one]);
        for (var i = 0; i < 100; i++) NarrationSelectionMemory.Select(["other"], [one]);
        NarrationSelectionMemory.Select(["a"], [one]);
        NarrationSelectionMemory.Select(["b"], [two]);
        Assert.Equal("a", NarrationSelectionMemory.Select(["a", "b"], [one, two]));
    }

    [Theory]
    [InlineData(101)]
    [InlineData(202)]
    [InlineData(303)]
    public void OrderedCommittedStreamReplaysExactlyIncludingSharedEvents(int seed)
    {
        var sim = new RaidSimulation("replay", Start, seed, danger: "Medium");
        sim.AddAutonomousRaider("one", "raider-one", Start);
        sim.AddAutonomousRaider("two", "raider-two", Start.AddSeconds(30));
        sim.Advance(Start.AddHours(1));
        var one = sim.Project("one", Start.AddHours(1));
        var two = sim.Project("two", Start.AddHours(1));
        var events = one.Events.Concat(two.Events).DistinctBy(evt => evt.Sequence).OrderBy(evt => evt.Sequence).ToArray();
        Assert.Contains(events, evt => evt.ParticipantIds.Count == 2);
        var memories = new Dictionary<string, NarrationSelectionMemory>
        {
            ["one"] = new(), ["two"] = new()
        };
        var traits = one.Players.ToDictionary(player => player.PlayerId, player => player.PrimaryTrait);
        foreach (var evt in events.Where(evt => evt.ParticipantIds.Count > 0))
        {
            if (evt.Kind is "DeadlineStage" or "DeadlineExpired")
            {
                // Authored deadline lines are stateless, so they never advance a Raider's narration memory.
                var beats = DeadlineBeatCatalog.Default;
                var pool = evt.Kind == "DeadlineExpired"
                    ? beats.LandedLines
                    : [.. beats.Stage(evt.Reason!).Lines, .. beats.Stage(evt.Reason!).SharedExitLines];
                Assert.Contains(pool, line => evt.Text == $"{evt.FactsText}\nRaider: {line}");
                continue;
            }
            var primaryTrait = evt.ParticipantIds.Count == 1 ? traits[evt.ParticipantIds[0]] : null;
            var selected = NarrationSelectionMemory.Select(
                RaiderCommsContent.EligibleLines(evt.Kind, evt.Activity, primaryTrait),
                evt.ParticipantIds.Select(id => memories[id]).ToArray());
            Assert.Equal($"{evt.FactsText}\nRaider: {selected}", evt.Text);
            var formatted = new TemplateRaidNarrator().FormatEvent(
                new(evt.Sequence, evt.At, evt.Kind, evt.ParticipantIds, OriginalText: evt.FactsText,
                    Details: new Dictionary<string, string> { ["SelectedLine"] = selected }), null);
            Assert.Equal(evt.Text, formatted);
        }
    }

    [Fact]
    public void EventFitReuseDoesNotSelectLeaveOrCombatClaimsForIncompatibleOutcomes()
    {
        foreach (var trait in Enum.GetValues<RaiderPrimaryTrait>())
        {
            var decisions = RaiderCommsContent.EligibleLines("ExtractionDecision", null, trait.ToString());
            Assert.DoesNotContain(decisions, line => line.Contains("I'm ready") || line.Contains("I will board"));
            var aftermath = RaiderCommsContent.EligibleLines("RobotDefeated", null, trait.ToString());
            Assert.DoesNotContain(aftermath, line => line.Contains("arguing") || line.Contains("warning tone"));
            Assert.Equal("voice.arrival", RaiderCommsContent.PoolKey("Arrived", null));
            Assert.Equal("voice.packing", RaiderCommsContent.PoolKey("PackingCompleted", null));
        }
    }

    [Theory]
    [InlineData(RaiderPrimaryTrait.Cautious, 101)]
    [InlineData(RaiderPrimaryTrait.Cautious, 202)]
    [InlineData(RaiderPrimaryTrait.Cautious, 303)]
    [InlineData(RaiderPrimaryTrait.Hoarder, 101)]
    [InlineData(RaiderPrimaryTrait.Hoarder, 202)]
    [InlineData(RaiderPrimaryTrait.Hoarder, 303)]
    [InlineData(RaiderPrimaryTrait.Brawler, 101)]
    [InlineData(RaiderPrimaryTrait.Brawler, 202)]
    [InlineData(RaiderPrimaryTrait.Brawler, 303)]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 101)]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 202)]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 303)]
    public void DisabledAndEnabledEmptyProductionPoolMatchLegacyOutput(
        RaiderPrimaryTrait trait, int seed)
    {
        var legacy = Run(trait, seed, false, 1);
        var disabled = Run(trait, seed, false, 1,
            new DiaryAsideSelector(false, AsidePoolContent.Default));
        var enabledEmpty = Run(trait, seed, false, 1,
            new DiaryAsideSelector(true, AsidePoolContent.Empty));
        Assert.Equal(legacy.FullJournal!.Select(evt => evt.Text),
            disabled.FullJournal!.Select(evt => evt.Text));
        Assert.Equal(legacy.FullJournal!.Select(evt => evt.Text),
            enabledEmpty.FullJournal!.Select(evt => evt.Text));
        Assert.Equal(AuthoritativeJson(legacy), AuthoritativeJson(disabled));
        Assert.Equal(AuthoritativeJson(legacy), AuthoritativeJson(enabledEmpty));
    }

    public static readonly TheoryData<RaiderPrimaryTrait, int> TraitSeeds = new()
    {
        { RaiderPrimaryTrait.Cautious, 101 }, { RaiderPrimaryTrait.Cautious, 202 }, { RaiderPrimaryTrait.Cautious, 303 },
        { RaiderPrimaryTrait.Hoarder, 101 }, { RaiderPrimaryTrait.Hoarder, 202 }, { RaiderPrimaryTrait.Hoarder, 303 },
        { RaiderPrimaryTrait.Brawler, 101 }, { RaiderPrimaryTrait.Brawler, 202 }, { RaiderPrimaryTrait.Brawler, 303 },
        { RaiderPrimaryTrait.Gadgeteer, 101 }, { RaiderPrimaryTrait.Gadgeteer, 202 }, { RaiderPrimaryTrait.Gadgeteer, 303 }
    };

    private static readonly (RaiderPrimaryTrait Trait, int Seed)[] TraitSeedPairs =
        TraitSeeds.Select(row => ((RaiderPrimaryTrait)row[0], (int)row[1])).ToArray();

    private sealed record NarrationRun(string[] Texts, string Json);

    // The 24 independent 24-hour runs (baseline and production-off per case) execute as one parallel batch;
    // each theory case still compares its own two separately executed runs. Either Full theory starts both
    // Full batches so they overlap; Fast-tier tests never touch them.
    private static readonly Lazy<Task<Dictionary<(RaiderPrimaryTrait Trait, int Seed, bool ProductionOff), NarrationRun>>>
        TwentyFourHourRuns = new(async () =>
        {
            var keys = TraitSeedPairs
                .SelectMany(pair => new[] { (pair.Trait, pair.Seed, ProductionOff: false), (pair.Trait, pair.Seed, ProductionOff: true) })
                .ToArray();
            var runs = await ParallelRuns.Start(keys, key =>
            {
                var projection = Run(key.Trait, key.Seed, false, 24,
                    key.ProductionOff ? new DiaryAsideSelector(false, AsidePoolContent.Default) : null);
                return new NarrationRun(
                    projection.FullJournal!.Select(evt => evt.Text).ToArray(), AuthoritativeJson(projection));
            }, _ => 27).ConfigureAwait(false);
            return keys.Zip(runs).ToDictionary(pair => pair.First, pair => pair.Second);
        });

    private static readonly Lazy<Task<Dictionary<(RaiderPrimaryTrait Trait, int Seed), string>>> EightHourHashes =
        new(async () =>
        {
            var hashes = await ParallelRuns.Start(TraitSeedPairs, pair =>
            {
                // Enter the frozen culture inside each run so the hash never depends on which
                // thread or host culture first touches the batch.
                using var culture = new FingerprintCulture();
                return Convert.ToHexString(SHA256.HashData(
                    Encoding.UTF8.GetBytes(AuthoritativeJson(Run(pair.Trait, pair.Seed, false, 8),
                        normalizeSignalEconomy: true, normalizeLaterPresentation: true))));
            }, _ => 5).ConfigureAwait(false);
            return TraitSeedPairs.Zip(hashes).ToDictionary(pair => pair.First, pair => pair.Second);
        });

    private static void StartFullTierBatches()
    {
        _ = TwentyFourHourRuns.Value;
        _ = EightHourHashes.Value;
    }

    [Theory]
    [Trait(TestTier.Category, TestTier.Full)]
    [MemberData(nameof(TraitSeeds))]
    public async Task ProductionFlagOffKeepsTwentyFourHourNarrationByteIdentical(
        RaiderPrimaryTrait trait, int seed)
    {
        StartFullTierBatches();
        var runs = await TwentyFourHourRuns.Value;
        var baseline = runs[(trait, seed, false)];
        var productionOff = runs[(trait, seed, true)];

        Assert.Equal(baseline.Texts, productionOff.Texts);
        Assert.Equal(baseline.Json, productionOff.Json);
    }

    [Theory]
    [InlineData(RaiderPrimaryTrait.Cautious, 101)]
    [InlineData(RaiderPrimaryTrait.Hoarder, 202)]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 303)]
    public void FixtureWithNoEligibleTraitLinesUsesLegacyFallback(
        RaiderPrimaryTrait trait, int seed)
    {
        var legacy = Run(trait, seed, false, 1);
        var fixture = Run(trait, seed, false, 1,
            new DiaryAsideSelector(true, ReadFixture()));
        Assert.Equal(legacy.FullJournal!.Select(evt => evt.Text),
            fixture.FullJournal!.Select(evt => evt.Text));
        Assert.Equal(AuthoritativeJson(legacy), AuthoritativeJson(fixture));
    }

    [Theory]
    [InlineData(101)]
    [InlineData(202)]
    [InlineData(303)]
    public void EnabledFixtureReplaysTheSameSeedByteForByte(int seed)
    {
        var one = Run(RaiderPrimaryTrait.Brawler, seed, false, 1,
            new DiaryAsideSelector(true, ReadFixture()));
        var two = Run(RaiderPrimaryTrait.Brawler, seed, false, 1,
            new DiaryAsideSelector(true, ReadFixture()));
        Assert.Contains(one.FullJournal!, evt => evt.Text.Contains("\nRaider: TEST LINE", StringComparison.Ordinal));
        Assert.Equal(one.FullJournal!.Select(evt => evt.Text),
            two.FullJournal!.Select(evt => evt.Text));
        Assert.Equal(AuthoritativeJson(one), AuthoritativeJson(two));
    }

    [Theory]
    [InlineData(RaiderPrimaryTrait.Cautious)]
    [InlineData(RaiderPrimaryTrait.Hoarder)]
    [InlineData(RaiderPrimaryTrait.Brawler)]
    [InlineData(RaiderPrimaryTrait.Gadgeteer)]
    public void AbsentAndRepeatedlyPolledHandlerHaveIdenticalQuotesAndOutcomes(RaiderPrimaryTrait trait)
    {
        var absent = Run(trait, 101, false, 1);
        var polled = Run(trait, 101, true, 1);
        Assert.Equal(absent.FullJournal!.Select(evt => evt.Text), polled.FullJournal!.Select(evt => evt.Text));
        Assert.Equal(AuthoritativeJson(absent), AuthoritativeJson(polled));
    }

    [Theory]
    [Trait(TestTier.Category, TestTier.Full)]
    [InlineData(RaiderPrimaryTrait.Cautious, 101, "BE3126EE5C3DB5BBF8AF6FD67FEC32D143FD99583F207E3C242B661D85A9782B")]
    [InlineData(RaiderPrimaryTrait.Cautious, 202, "D5DBA08CBCC6E6C8E6E531294526E7B8ED36A51EFBC76B4769D0109B0296E034")]
    [InlineData(RaiderPrimaryTrait.Cautious, 303, "FB1789E9772305440F7241BDCC8B81468560EEBB47C8CB25C1E34C6BF37D5FC7")]
    [InlineData(RaiderPrimaryTrait.Hoarder, 101, "DC999655043BF01D2E36792DFCA1A19C025295FB4E106D1C5BE806C6E3972D4C")]
    [InlineData(RaiderPrimaryTrait.Hoarder, 202, "F2DE88FC8FD16E7EDC9CA50FAB56D3A8BB625A39986A01CD0D9A6495E8DA99CE")]
    [InlineData(RaiderPrimaryTrait.Hoarder, 303, "6668257F52D64508D5BD16BAB10765F0D32E9DDD13D5D69AB313E42A941450C7")]
    [InlineData(RaiderPrimaryTrait.Brawler, 101, "75FF65B516C666FB923C5E96630AF888D2B2416ABCA401B25A1F4C78E98D9AF1")]
    [InlineData(RaiderPrimaryTrait.Brawler, 202, "6CE3D4991F9EC229FD6B3B7C9F5A71F089524EF69F5937B71B558E5190BDE355")]
    [InlineData(RaiderPrimaryTrait.Brawler, 303, "5B53E42C303F9903192C443B91BEFBE36FE7E27991634D9FF1D81A656A832A4E")]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 101, "7EE520151FC3458BAB8D17B2739373C213D9F07CDDD8D159125DCA813F434511")]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 202, "82F99413434E34252F384A3CBEFCD3FDE0FFB529EE204510C1D79F00B4BEB46B")]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 303, "26E649DBD48C2F34B970F1852D36A4A02C1DD460A26E2470C930CC55E1749ADC")]
    public async Task EightHourGameplayOutcomesMatchPostKo1Baseline(RaiderPrimaryTrait trait, int seed, string expected)
    {
        // Normalize authorized Signal metadata and version so this remains a no-Signal gameplay comparison.
        // The hash is computed inside FingerprintCulture by the batch worker (see EightHourHashes).
        StartFullTierBatches();
        var actual = (await EightHourHashes.Value)[(trait, seed)];
        Assert.Equal(expected, actual);
    }

    internal static HandlerProjection Run(RaiderPrimaryTrait trait, int seed, bool poll, int hours,
        DiaryAsideSelector? diaryAsideSelector = null)
    {
        var clock = new FixedClock(Start);
        var nextSeed = 0;
        var nextId = 0;
        var coordinator = new RaidCoordinator(clock, new TemplateRaidNarrator(), null,
            new TemplateNarrativeGenerator(), false,
            () => nextSeed++ == 0 ? (int)trait : seed * 1000 + nextSeed,
            seed, () => $"analysis-{seed}-{nextId++:D4}",
            BalanceExperimentArm.Arm3Baseline, diaryAsideSelector);
        var enrolled = coordinator.EnrollHandler("raider-one", $"diary-variety-{trait}-{seed}");
        for (var seconds = 0; seconds <= hours * 3600; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            if (!poll) continue;
            coordinator.GetHandlerProjection(enrolled.AccessToken);
            coordinator.GetHandlerProjection(enrolled.AccessToken);
        }
        return coordinator.GetHandlerProjection(enrolled.AccessToken);
    }

    internal static AsidePoolContent ReadFixture()
    {
        using var stream = File.OpenRead(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "aside-pool.fixture.json"));
        return AsidePoolContent.Read(stream);
    }

    internal static string AuthoritativeJson(HandlerProjection projection,
        bool normalizeSignalEconomy = false, bool normalizeLaterPresentation = false)
    {
        var node = JsonSerializer.SerializeToNode(projection)!;
        // Preserve the authoritative gameplay hash while excluding new presentation-only surfaces.
        RemovePresentation(node);
        if (normalizeSignalEconomy)
            NormalizeEconomy3SignalMetadata(node);
        if (normalizeLaterPresentation)
        {
            NormalizeDeadlineStageBeats(node);
            NormalizeContinuousActivityPresentation(node);
        }
        // Only free starter IDs are GUID-derived; retain their reference relationships.
        var weaponIds = new Dictionary<string, string>(StringComparer.Ordinal);
        return Regex.Replace(node.ToJsonString(), @"wpn_tea_kettle_[a-f0-9]{5}(?![a-z0-9])", match =>
        {
            if (!weaponIds.TryGetValue(match.Value, out var id))
                weaponIds.Add(match.Value, id = $"starter-kettle-{weaponIds.Count}");
            return id;
        });
    }

    // UI-FIX-2 adds presentation-only DeadlineStage beats. They consume raid event sequence numbers, so drop
    // them and close the gaps they leave; every other committed event is still compared in full.
    private static void NormalizeDeadlineStageBeats(JsonNode root)
    {
        var journal = root["FullJournal"]?.AsArray();
        var raid = root["Raid"] as JsonObject;
        var beatsByRaid = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        if (journal is not null)
        {
            foreach (var entry in journal.OfType<JsonObject>().Where(IsDeadlineBeat))
                if (RaidEventId.Match(entry["SourceEventId"]!.GetValue<string>()) is { Success: true } match)
                {
                    if (!beatsByRaid.TryGetValue(match.Groups[1].Value, out var list))
                        beatsByRaid[match.Groups[1].Value] = list = [];
                    list.Add(int.Parse(match.Groups[2].Value));
                }

            var removed = 0;
            foreach (var entry in journal.OfType<JsonObject>().ToArray())
            {
                if (IsDeadlineBeat(entry))
                {
                    journal.Remove(entry);
                    removed++;
                    continue;
                }
                entry["Sequence"] = entry["Sequence"]!.GetValue<int>() - removed;
                if (RaidEventId.Match(entry["SourceEventId"]!.GetValue<string>()) is { Success: true } match
                    && beatsByRaid.TryGetValue(match.Groups[1].Value, out var beats))
                {
                    var sequence = int.Parse(match.Groups[2].Value);
                    entry["SourceEventId"] =
                        $"{match.Groups[1].Value}:{sequence - beats.Count(beat => beat < sequence)}";
                }
            }
        }

        if (raid?["Events"] is JsonArray events)
        {
            beatsByRaid.TryGetValue($"raid:{raid["RaidId"]!.GetValue<string>()}", out var raidBeats);
            foreach (var entry in events.OfType<JsonObject>().ToArray())
            {
                if (IsDeadlineBeat(entry))
                {
                    events.Remove(entry);
                    continue;
                }
                var sequence = entry["Sequence"]!.GetValue<int>();
                entry["Sequence"] = sequence - (raidBeats?.Count(beat => beat < sequence) ?? 0);
            }
        }
    }

    private static bool IsDeadlineBeat(JsonObject entry) =>
        entry["Kind"]?.GetValue<string>() == "DeadlineStage";

    private static void NormalizeContinuousActivityPresentation(JsonNode root)
    {
        if (root is not JsonObject projection)
            return;

        projection.Remove("CurrentThread");
        projection.Remove("RecentThreads");
        if (projection["HubResidents"] is JsonArray residents)
        {
            foreach (var resident in residents.OfType<JsonObject>())
            {
                var dutyEnabled = projection["DutyEnabled"]?.GetValue<bool>() ?? false;
                var homeAvailableAt = resident["HomeAvailableAt"]?.GetValue<DateTimeOffset?>();
                var serverTime = projection["ServerTime"]?.GetValue<DateTimeOffset>() ?? default;
                resident["Status"] =
                    dutyEnabled && homeAvailableAt is { } availableAt
                        ? availableAt > serverTime
                            ? projection["HubErrand"]?.GetValue<string>() ??
                              "Hanging out in Desperanza"
                            : "Ready for duty in Desperanza"
                        : "At home in Desperanza / duty paused";
            }
        }
        RemoveActivityLifecycleEntries(projection["FullJournal"] as JsonArray);
        RemoveActivityLifecycleEntries(projection["Comms"] as JsonArray);
    }

    private static void RemoveActivityLifecycleEntries(JsonArray? entries)
    {
        if (entries is null)
            return;

        var lifecycleKinds = new HashSet<string>(StringComparer.Ordinal)
        {
            "HubVisitStarted",
            "HubVisitServiceCharge",
            "HubActivityStarted",
            "HubActivityCompleted",
            "HubActivityInterrupted"
        };
        foreach (var entry in entries.OfType<JsonObject>().ToArray())
        {
            if (lifecycleKinds.Contains(entry["Kind"]?.GetValue<string>() ?? string.Empty))
                entries.Remove(entry);
        }
        for (var index = 0; index < entries.Count; index++)
        {
            if (entries[index] is JsonObject entry)
                entry["Sequence"] = index + 1;
        }
    }

    private static readonly Regex RaidEventId = new(@"^(raid:.+):(\d+)$", RegexOptions.Compiled);

    private static void NormalizeEconomy3SignalMetadata(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            if (obj.ContainsKey("RulesVersion"))
                obj["RulesVersion"] = "desperanza-bal-4-arm3-econ3-v1";
            if (obj.ContainsKey("SignalCurrent"))
                obj["SignalCurrent"] = 5;
            if (obj.ContainsKey("SignalMax"))
                obj["SignalMax"] = 5;
            foreach (var child in obj.ToArray())
                if (child.Value is not null)
                    NormalizeEconomy3SignalMetadata(child.Value);
        }
        else if (node is JsonArray array)
            foreach (var child in array.ToArray())
                if (child is not null)
                    NormalizeEconomy3SignalMetadata(child);
    }

    private static void RemovePresentation(JsonNode node)
    {
        if (node is JsonValue value && value.TryGetValue<string>(out var text))
        {
            var normalized = text;
            foreach (var attackName in RobotAttackNames)
                normalized = normalized.Replace(
                    attackName,
                    "kinetic swipe",
                    StringComparison.Ordinal);
            normalized = Regex.Replace(
                normalized,
                @" It uses .*? for (?<damage>\d+) raw damage ",
                " It deals ${damage} raw damage ");
            var index = normalized.IndexOf(
                "\nRaider: ",
                StringComparison.Ordinal);
            if (index >= 0)
                normalized = normalized[..index];
            if (normalized != text)
                node.ReplaceWith(normalized);
        }
        else if (node is JsonObject obj)
        {
            if (obj["Kind"]?.GetValue<string>() is
                "RobotDefeated" or "RobotEscaped")
            {
                obj["RobotDamageTaken"] = null;
                obj["RobotRemainingHealth"] = null;
            }
            foreach (var key in new[] { "Text", "TechnicalJournal", "Flavor", "NarrativeSource", "EnrichmentStatus",
                "EnrichmentReason", "AccessToken", "DevelopmentAccessToken", "GeneratedAt",
                "DebriefSummary", "Highlights", "AarDebrief", "TopItemAppraisal", "Now", "Loadout",
                "ActionAvailability", "NextSignalAt", "RaidResult", "Display",
                "ActivityEvents", "EventPresentation", "SharedRecipients",
                "CorrelationId", "ActionType", "ReceiptOutcome", "FilterBucket", "CombatReceipt",
                "RecipientResults", "FinalRound", "CargoRecipients",
                "RobotAttackName", "RobotAttackRawDamage",
                "MapId", "ZoneId", "ZoneName", "ExactLocation",
                "ActiveExtractionParticipantIds",
                "TerminalCondition", "MaxCondition", "DeadlineStage", "AttackName",
                "ThreadSummary" }) obj.Remove(key);
            foreach (var child in obj.ToArray()) if (child.Value is not null) RemovePresentation(child.Value);
        }
        else if (node is JsonArray array)
            foreach (var child in array.ToArray()) if (child is not null) RemovePresentation(child);
    }

    private sealed class FixedClock(DateTimeOffset initial) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = initial;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
