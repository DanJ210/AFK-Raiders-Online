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
    [InlineData(RaiderPrimaryTrait.Cautious, 101, "A969AF888744BB8B8719CD2FB28C7C3DFE25D21362D3082CECC26638295BA431")]
    [InlineData(RaiderPrimaryTrait.Cautious, 202, "28BEBA7C9FF19252ECBAC5391334B3169AB143827CED569D9DF13F587C064638")]
    [InlineData(RaiderPrimaryTrait.Cautious, 303, "D93CFA78EE313BFC26F62D57C2021C39A1BB5FE8CF56D534947E65A081144C10")]
    [InlineData(RaiderPrimaryTrait.Hoarder, 101, "E142461E31F15827E8EF88298AA0CE62363CC6EDAC36CA48457D8CA3F4002A35")]
    [InlineData(RaiderPrimaryTrait.Hoarder, 202, "8DA9D514FE47482B3A6EB24169964702B089EDDF7589F78CD9E3588EAD5EFA8B")]
    [InlineData(RaiderPrimaryTrait.Hoarder, 303, "ACDF75C2BC66803C914A76D8D703C2BB3B1A8987787792F9B0D7D13569317958")]
    [InlineData(RaiderPrimaryTrait.Brawler, 101, "C6B745A63428214B3B46494F3A0B9403BE405AB0A58E6AA62DCF375F799CD1F0")]
    [InlineData(RaiderPrimaryTrait.Brawler, 202, "92C879B5B5A63F8B74615C2EF5F1CA44FF9BE4BB1FECF1C1345AE13AF75743EE")]
    [InlineData(RaiderPrimaryTrait.Brawler, 303, "B898B322733AB5B407C876968BF96D5778BE5CD51C564B60CD6F2672BD341242")]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 101, "0EA6F95A27311D82EF151346152A3E8EAA0461D3403D44BA78FE9F448AAD17E9")]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 202, "A32B6E1B4C1AFDDD0EED03780217F4257A45F17335E636187BFAC9E12974529C")]
    [InlineData(RaiderPrimaryTrait.Gadgeteer, 303, "A0882EB97A080B2D7FC30F4006F9720E0C01CAA6CF6D1FBA5C354655E5865BFB")]
    public async Task EightHourGameplayOutcomesMatchPreSliceBaseline(RaiderPrimaryTrait trait, int seed, string expected)
    {
        // Normalize authorized Signal metadata and version so this remains a no-Signal gameplay comparison.
        // The hash is computed inside FingerprintCulture by the batch worker (see EightHourHashes).
        StartFullTierBatches();
        Assert.Equal(expected, (await EightHourHashes.Value)[(trait, seed)]);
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
