using System.Text.Json;
using AFKRaiders.Server.AI;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

internal static class SlotCoverage
{
    internal static void Write()
    {
        var counts = new Dictionary<string, Coverage>(StringComparer.Ordinal);
        var interrupted = new Dictionary<string, int>(StringComparer.Ordinal);
        var soloPaths = new Dictionary<string, PathCoverage>(StringComparer.Ordinal);
        var sharedPaths = new Dictionary<string, PathCoverage>(StringComparer.Ordinal);
        var soloAudit = new CandidateAudit(Path.Combine(Directory.GetCurrentDirectory(), @"docs\DIARY_PILOT_LINES.md"));
        var sharedAudit = new CandidateAudit(Path.Combine(Directory.GetCurrentDirectory(), @"docs\DIARY_PILOT_LINES.md"));
        var start = DateTimeOffset.Parse("2026-11-08T00:00:00Z");
        foreach (var trait in Enum.GetValues<RaiderPrimaryTrait>())
        foreach (var seed in new[] { 101, 202, 303 })
        {
            var clock = new FixedTimeProvider(start);
            var nextSeed = 0;
            var nextId = 0;
            var participantTraits = new Dictionary<string, string>(StringComparer.Ordinal);
            var narrator = new CapturingNarrator(evt =>
            {
                RecordPath(soloPaths, evt);
                foreach (var speakerId in evt.ParticipantIds)
                {
                    if (!participantTraits.TryGetValue(speakerId, out var speakerTrait))
                        throw new InvalidOperationException($"Unknown solo event participant {speakerId}.");
                    soloAudit.Observe(speakerTrait, evt, speakerId, DiarySlotExtractor.Extract(evt, speakerId));
                }
                if (evt.ParticipantIds.Count != 1) return;
                var slots = DiarySlotExtractor.Extract(evt, evt.ParticipantIds[0]);
                if (evt.Kind == "ActivityInterrupted")
                {
                    var activity = evt.Activity ?? "<missing>";
                    interrupted[activity] = interrupted.GetValueOrDefault(activity) + 1;
                }
                if (!counts.TryGetValue(evt.Kind, out var coverage))
                    counts.Add(evt.Kind, coverage = new());
                coverage.Add(slots);
            });
            var coordinator = new RaidCoordinator(clock, narrator: narrator,
                narrativeGenerator: new TemplateNarrativeGenerator(),
                nextSeed: () => nextSeed++ == 0 ? (int)trait : seed * 1000 + nextSeed,
                traderSeed: seed, nextId: () => $"analysis-{seed}-{nextId++:D4}");
            var enrolled = coordinator.EnrollHandler("raider-one", $"diary-variety-{trait}-{seed}");
            if (enrolled.Projection.PrimaryTrait != trait.ToString())
                throw new InvalidOperationException($"Expected {trait}, got {enrolled.Projection.PrimaryTrait}.");
            participantTraits.Add(enrolled.Projection.PlayerId, enrolled.Projection.PrimaryTrait);
            for (var seconds = 0; seconds <= 24 * 3600; seconds += 5)
            {
                clock.Now = start.AddSeconds(seconds);
                coordinator.AdvanceRaids();
            }
        }

        foreach (var trait in Enum.GetValues<RaiderPrimaryTrait>())
        foreach (var seed in new[] { 101, 202, 303 })
        {
            var clock = new FixedTimeProvider(start);
            var seedCalls = 0;
            var nextId = 0;
            var participantTraits = new Dictionary<string, string>(StringComparer.Ordinal);
            int NextSeed()
            {
                var index = seedCalls++;
                return index < 2 ? (int)trait : seed * 1000 + index;
            }

            var narrator = new CapturingNarrator(evt =>
            {
                RecordPath(sharedPaths, evt);
                foreach (var speakerId in evt.ParticipantIds)
                {
                    if (!participantTraits.TryGetValue(speakerId, out var speakerTrait))
                        throw new InvalidOperationException($"Unknown multiplayer event participant {speakerId}.");
                    sharedAudit.Observe(speakerTrait, evt, speakerId, DiarySlotExtractor.Extract(evt, speakerId));
                }
            });
            var coordinator = new RaidCoordinator(clock, narrator: narrator,
                narrativeGenerator: new TemplateNarrativeGenerator(),
                nextSeed: NextSeed, traderSeed: seed,
                nextId: () => $"analysis-pair-{trait}-{seed}-{nextId++:D4}");
            var first = coordinator.EnrollHandler("raider-one", $"diary-pair-{trait}-{seed}-one");
            var second = coordinator.EnrollHandler("raider-two", $"diary-pair-{trait}-{seed}-two");
            if (first.Projection.PrimaryTrait != trait.ToString() ||
                second.Projection.PrimaryTrait != trait.ToString())
                throw new InvalidOperationException($"Expected both pair participants to be {trait}.");
            participantTraits.Add(first.Projection.PlayerId, first.Projection.PrimaryTrait);
            participantTraits.Add(second.Projection.PlayerId, second.Projection.PrimaryTrait);
            for (var seconds = 0; seconds <= 24 * 3600; seconds += 5)
            {
                clock.Now = start.AddSeconds(seconds);
                coordinator.AdvanceRaids();
            }
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            EventKindInventory = CandidateAudit.EventPathMembership.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => new { Kind = pair.Key, TargetPath = pair.Value }).ToArray(),
            Solo24h = new
            {
                Seeds = new[] { 101, 202, 303 },
                Traits = Enum.GetNames<RaiderPrimaryTrait>(),
                EventCount = soloPaths.Values.Sum(path => path.Total),
                PathsByKind = soloPaths.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .ToDictionary(pair => pair.Key, pair => pair.Value),
                Coverage = counts.OrderBy(pair => pair.Key).ToDictionary(pair => pair.Key, pair => pair.Value),
                InterruptedActivities = interrupted.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .ToDictionary(pair => pair.Key, pair => pair.Value),
                CandidateAudit = soloAudit.Report()
            },
            TwoParticipant24h = new
            {
                Seeds = new[] { 101, 202, 303 },
                Traits = Enum.GetNames<RaiderPrimaryTrait>(),
                ParticipantsPerWorld = 2,
                TraitAssignment = "Both actual participants use the listed trait; each event is checked once per actual participant.",
                EventCount = sharedPaths.Values.Sum(path => path.Total),
                PathsByKind = sharedPaths.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .ToDictionary(pair => pair.Key, pair => pair.Value),
                CandidateAudit = sharedAudit.Report()
            },
            SelectionAuthority = "Shared-path matches are audit-only hypotheses. The current simulation formats one shared event once with a null RaiderProjection; the D ruling does not authorize per-recipient narration or loading draft lines."
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void RecordPath(Dictionary<string, PathCoverage> paths, RaidEvent evt)
    {
        if (!CandidateAudit.EventPathMembership.ContainsKey(evt.Kind))
            throw new InvalidOperationException($"Emitted kind missing from the static path inventory: {evt.Kind}.");
        if (!paths.TryGetValue(evt.Kind, out var coverage))
            paths.Add(evt.Kind, coverage = new());
        coverage.Add(evt.ParticipantIds.Count);
    }

    private sealed class CapturingNarrator(Action<RaidEvent> capture) : IRaidNarrator
    {
        private readonly TemplateRaidNarrator inner = new();
        public string FormatEvent(RaidEvent evt, RaiderProjection? raider)
        {
            capture(evt);
            return inner.FormatEvent(evt, raider);
        }
        public ValueTask EnqueueEnrichmentAsync(NarrativeEnrichmentRequest request, CancellationToken ct = default) =>
            inner.EnqueueEnrichmentAsync(request, ct);
    }

    private sealed class Coverage
    {
        public int Total { get; private set; }
        public int Location { get; private set; }
        public int Item { get; private set; }
        public int Source { get; private set; }
        public int Condition { get; private set; }
        public int Robot { get; private set; }
        public int Activity { get; private set; }
        public int Opportunity { get; private set; }
        public int GreedDirection { get; private set; }
        public int MoodDirection { get; private set; }
        public int PositiveShieldLoss { get; private set; }

        internal void Add(DiarySlots slots)
        {
            Total++;
            if (slots.Location is not null) Location++;
            if (slots.Item is not null) Item++;
            if (slots.Source is not null) Source++;
            if (slots.Condition is not null) Condition++;
            if (slots.Robot is not null) Robot++;
            if (slots.Activity is not null) Activity++;
            if (slots.Opportunity is not null) Opportunity++;
            if (slots.GreedDirection is not null) GreedDirection++;
            if (slots.MoodDirection is not null) MoodDirection++;
            if (slots.PositiveShieldLoss) PositiveShieldLoss++;
        }

    }

    private sealed class PathCoverage
    {
        public int Total { get; private set; }
        public int PrivateProjection { get; private set; }
        public int SharedNullProjection { get; private set; }
        public int NoRecipientNullProjection { get; private set; }

        internal void Add(int participantCount)
        {
            Total++;
            if (participantCount == 1) PrivateProjection++;
            else if (participantCount > 1) SharedNullProjection++;
            else NoRecipientNullProjection++;
        }
    }
}
