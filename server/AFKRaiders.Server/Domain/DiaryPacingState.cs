using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AFKRaiders.Server.Content;

namespace AFKRaiders.Server.Domain;

internal sealed record DiaryPacingOptions(
    double OrdinaryReleaseThreshold = 1.00,
    int OrdinaryMinimumGapSeconds = 120,
    int QuietGapMinimumSeconds = 120,
    int QuietGapMaximumSeconds = 180,
    int HardSilenceCapSeconds = 240,
    int BigFollowUpMinimumSeconds = 8,
    int BigFollowUpMaximumSeconds = 15,
    int BurstWindowSeconds = 45,
    int MaximumBurstEntries = 1,
    int FastMinimumGapSeconds = 45,
    int HomeSilenceCapSeconds = 180,
    int MergeWindowSeconds = 45,
    int FillerMinimumGapSeconds = 360,
    int FillerMaximumGapSeconds = 600)
{
    internal static DiaryPacingOptions Default { get; } = new();
}

internal enum DiaryPriorityTier
{
    Normal,
    Fast,
    Immediate
}

internal enum QuietPhase
{
    Hub,
    Gate,
    InRaidLull,
    Recovering
}

internal sealed record QuietLineContext(
    QuietPhase Phase,
    bool HasStash = false,
    bool HasRecentRaid = false,
    bool HasTraderStock = false,
    bool LowCondition = false);

internal sealed partial class DiaryPacingState(
    string seedIdentity,
    DiaryPacingOptions? options = null) : ITransactionalAggregate
{
    private const double PressureCap = 6.00;
    private const double ReleaseCost = 1.50;

    private readonly DiaryPacingOptions options = options ?? DiaryPacingOptions.Default;
    private readonly string seedIdentity = seedIdentity;
    private readonly HashSet<string> seenSourceIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> releasedSourceIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> factsOnlyReleaseIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> renderedSourceIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> renderedText = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string[]> mergedSourceIds = new(StringComparer.Ordinal);
    private readonly List<ReleasedHubEntry> releasedHubEntries = [];
    private readonly List<PendingReaction> pending = [];
    private readonly List<DateTimeOffset> burstReleases = [];
    private readonly List<DiaryPacingRelease> releases = [];
    private readonly HashSet<string> threadLogSourceIds = new(StringComparer.Ordinal);
    private readonly List<DiaryPacingThreadLog> threadLogs = [];
    private readonly List<string> releasedAsides = [];
    private readonly List<string> releasedFamilies = [];
    private readonly List<DateTimeOffset> personalityDiaryTimes = [];
    private DateTimeOffset? firstCommittedEventAt;
    private DateTimeOffset? lastVisibleAt;
    private DateTimeOffset? lastNormalVisibleAt;
    private DateTimeOffset? lastThreadLogAt;
    private DateTimeOffset? nextSoftReleaseAt;
    private DateTimeOffset? lastQuietAt;
    private DateTimeOffset? nextQuietAt;
    private int quietCapSequence;
    private string? activeStagedThreadId;

    internal double Pressure { get; private set; }
    internal int BurstCapBlocks { get; private set; }
    internal int QuietCapFires { get; private set; }

    internal void Observe(RaidEventView evt, string raidId, int worldSeed)
    {
        var sourceId = $"raid:{raidId}:{evt.Sequence}";
        if (!seenSourceIds.Add(sourceId))
            return;

        firstCommittedEventAt ??= evt.At;
        Pressure = Math.Min(PressureCap, Pressure + Weight(evt.Kind));
        var hasAside = TrySplitAside(evt.Text, out var facts, out var aside);
        if (!hasAside && !evt.LifeStream)
            aside = facts;

        var reaction = new PendingReaction(
            sourceId,
            evt.Sequence,
            evt.At,
            evt.Kind,
            evt.Channel,
            evt.ThreadId,
            facts,
            aside,
            Weight(evt.Kind),
            Tier(evt),
            evt.ParticipantIds.Count > 1,
            evt.ItemValue);
        if (reaction.Tier == DiaryPriorityTier.Normal &&
            !string.IsNullOrWhiteSpace(reaction.ThreadId))
        {
            foreach (var superseded in pending
                .Where(existing =>
                    existing.Tier == DiaryPriorityTier.Normal &&
                    existing.ThreadId == reaction.ThreadId &&
                    reaction.EventAt - existing.EventAt >
                        TimeSpan.FromSeconds(options.MergeWindowSeconds))
                .ToArray())
            {
                pending.Remove(superseded);
                releasedSourceIds.Add(superseded.SourceId);
            }
        }
        pending.Add(reaction);
        nextSoftReleaseAt ??= baseline(evt.At) + QuietGap(worldSeed, $"soft:{evt.Sequence}:{evt.Kind}");
    }

    internal void ObserveHub(
        string sourceId,
        DateTimeOffset at,
        string kind,
        string channel,
        string text,
        DiaryPriorityTier tier)
    {
        if (!seenSourceIds.Add(sourceId))
            return;
        var sequence = releasedHubEntries.Count + pending.Count + releases.Count + 1;
        firstCommittedEventAt ??= at;
        TrySplitAside(text, out var facts, out var aside);
        pending.Add(new PendingReaction(
            sourceId,
            sequence,
            at,
            kind,
            channel,
            $"hub:{kind}",
            facts,
            aside,
            Weight(kind),
            tier,
            false));
    }

    internal void ProcessDue(DateTimeOffset at, int worldSeed)
    {
        var immediate = pending
            .Where(reaction => reaction.Tier == DiaryPriorityTier.Immediate && reaction.EventAt <= at)
            .OrderBy(reaction => reaction.EventAt)
            .ThenBy(reaction => reaction.Sequence)
            .ToArray();
        foreach (var reaction in immediate)
        {
            if (pending.Contains(reaction))
                ReleaseGroup(reaction, at, worldSeed);
        }

        var fast = NextEligiblePending(DiaryPriorityTier.Fast);
        if (fast is not null &&
            (lastVisibleAt is null ||
             at - lastVisibleAt >= TimeSpan.FromSeconds(options.FastMinimumGapSeconds)))
        {
            ReleaseGroup(fast, at, worldSeed);
            return;
        }

        var silence = lastVisibleAt is null
            ? firstCommittedEventAt is null ? TimeSpan.Zero : at - firstCommittedEventAt.Value
            : at - lastVisibleAt.Value;
        var normalSlot = nextSoftReleaseAt is { } softAt && softAt <= at;
        var ordinaryGap = lastNormalVisibleAt is null ||
            at - lastNormalVisibleAt >= TimeSpan.FromSeconds(options.OrdinaryMinimumGapSeconds);
        var silenceFill = silence >= TimeSpan.FromSeconds(options.HardSilenceCapSeconds);
        DiscardStaleRoutine(at);
        if ((normalSlot && ordinaryGap || silenceFill) && Pressure > 0)
        {
            var reaction = NextEligiblePending(DiaryPriorityTier.Normal);
            if (reaction is not null)
                ReleaseGroup(reaction, at, worldSeed);
            nextSoftReleaseAt = at + QuietGap(worldSeed, $"soft-after:{at.ToUnixTimeSeconds()}");
        }
    }

    internal bool IsReleased(string sourceId) => releasedSourceIds.Contains(sourceId);
    internal bool ShouldRender(string sourceId) => renderedSourceIds.Contains(sourceId);
    internal string VisibleText(string sourceId, string fallback) =>
        renderedText.GetValueOrDefault(sourceId, fallback);
    internal IReadOnlyList<string> MergedSources(string sourceId) =>
        mergedSourceIds.GetValueOrDefault(sourceId, [sourceId]);
    internal bool IncludesAside(string sourceId) => !factsOnlyReleaseIds.Contains(sourceId);
    internal DateTimeOffset? VisibleAt(string sourceId) =>
        releases.LastOrDefault(release => release.SourceEventId == sourceId)?.VisibleAt;
    internal IReadOnlyList<ReleasedHubEntry> ReleasedHubEntries =>
        releasedHubEntries.ToArray();
    internal void MarkHubEntryMaterialized(string sourceId) =>
        releasedHubEntries.RemoveAll(entry => entry.SourceEventId == sourceId);
    internal void ReleasePendingPriority(DateTimeOffset at, int worldSeed)
    {
        foreach (var reaction in pending
            .Where(candidate => candidate.Tier != DiaryPriorityTier.Normal)
            .OrderBy(candidate => candidate.EventAt)
            .ThenBy(candidate => candidate.Sequence)
            .ToArray())
            if (pending.Contains(reaction))
                ReleaseGroup(reaction, at, worldSeed);
    }

    internal void Touch(DateTimeOffset at) => firstCommittedEventAt ??= at;
    internal void TouchThreadLog(string sourceId, string kind, DateTimeOffset at)
    {
        if (!threadLogSourceIds.Add(sourceId))
            return;
        lastThreadLogAt = at;
        threadLogs.Add(new DiaryPacingThreadLog(sourceId, kind, at));
    }
    internal void TouchJournal(DateTimeOffset at) => lastVisibleAt = at;
    internal void BeginStagedActivity(string threadId, DateTimeOffset at)
    {
        activeStagedThreadId = threadId;
        lastVisibleAt = at;
        lastQuietAt = null;
        nextQuietAt = null;
    }
    internal void CompleteStagedActivity(string threadId, DateTimeOffset at)
    {
        if (activeStagedThreadId == threadId)
            activeStagedThreadId = null;
        lastVisibleAt = at;
        lastQuietAt = at;
        nextQuietAt = at + TimeSpan.FromSeconds(
            options.FillerMinimumGapSeconds
            + Roll(0, $"staged-final:{threadId}:{at.ToUnixTimeSeconds()}")
            % (uint)(options.FillerMaximumGapSeconds
                - options.FillerMinimumGapSeconds + 1));
    }

    internal QuietCapEntry? MaybeQuietCap(
        DateTimeOffset at,
        ActivityThreadView? currentThread,
        int worldSeed,
        bool atHome = false,
        QuietLineContext? context = null)
    {
        var cap = atHome ? options.HomeSilenceCapSeconds : options.HardSilenceCapSeconds;
        if (activeStagedThreadId is not null ||
            currentThread?.Activity is not null ||
            currentThread is null ||
            pending.Count > 0 ||
            lastVisibleAt is null && firstCommittedEventAt is null ||
            at - (lastVisibleAt ?? firstCommittedEventAt)!.Value <
                TimeSpan.FromSeconds(cap) ||
            lastQuietAt is not null &&
                (nextQuietAt is null || at < nextQuietAt) ||
            lastQuietAt is not null &&
                at - lastVisibleAt!.Value < TimeSpan.FromSeconds(options.FillerMinimumGapSeconds))
        {
            return null;
        }

        var recent = releasedAsides.TakeLast(30).ToHashSet(StringComparer.Ordinal);
        var recentFamilies = releasedFamilies.TakeLast(5).ToHashSet(StringComparer.Ordinal);
        var eligible = QuietLines(
                context ?? InferQuietContext(currentThread),
                atHome)
            .Where(candidate => !recent.Contains(candidate.Text)
                && !recentFamilies.Contains(candidate.Family))
            .ToArray();
        if (eligible.Length == 0)
            return null;

        var ordinal = ++quietCapSequence;
        var candidate = eligible[(int)(
            Roll(worldSeed, $"quiet-cap:{ordinal}:{currentThread.ThreadId}")
            % (uint)eligible.Length)];
        RecordVisible(at, null, candidate.Text, candidate.Family);
        lastQuietAt = at;
        nextQuietAt = at + TimeSpan.FromSeconds(
            options.FillerMinimumGapSeconds
            + Roll(worldSeed, $"quiet-cap-gap:{ordinal}:{currentThread.ThreadId}")
            % (uint)(options.FillerMaximumGapSeconds
                - options.FillerMinimumGapSeconds + 1));
        QuietCapFires++;
        var sourceId = $"quiet-cap:{seedIdentity}:{ordinal}";
        releases[^1] = releases[^1] with { Kind = "QuietCap", SourceEventId = sourceId };
        return new QuietCapEntry(
            sourceId,
            at,
            candidate.Text,
            currentThread.ThreadId,
            currentThread.Location);
    }

    internal DiaryPacingTelemetry Telemetry() => new(
        Pressure,
        releases.ToArray(),
        threadLogs.ToArray(),
        QuietCapFires,
        BurstCapBlocks);

    internal DiaryPacingResumeSnapshot CaptureResumeState() => new(
        releasedAsides.TakeLast(100).ToArray(),
        releasedFamilies.TakeLast(100).ToArray(),
        lastVisibleAt,
        lastQuietAt,
        nextQuietAt,
        quietCapSequence,
        QuietCapFires,
        activeStagedThreadId);

    internal void RestoreResumeState(DiaryPacingResumeSnapshot state)
    {
        releasedAsides.Clear();
        releasedAsides.AddRange(state.ReleasedAsides ?? []);
        releasedFamilies.Clear();
        releasedFamilies.AddRange(state.ReleasedFamilies ?? []);
        lastVisibleAt = state.LastVisibleAt;
        lastQuietAt = state.LastQuietAt;
        nextQuietAt = state.NextQuietAt;
        quietCapSequence = state.QuietCapSequence;
        QuietCapFires = state.QuietCapFires;
        activeStagedThreadId = state.ActiveStagedThreadId;
    }

    object ITransactionalAggregate.SnapshotState() => new DiaryPacingSnapshot(
        seenSourceIds.ToArray(),
        releasedSourceIds.ToArray(),
        factsOnlyReleaseIds.ToArray(),
        renderedSourceIds.ToArray(),
        renderedText.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
        mergedSourceIds.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
        releasedHubEntries.ToArray(),
        pending.ToArray(),
        burstReleases.ToArray(),
        releases.ToArray(),
        threadLogSourceIds.ToArray(),
        threadLogs.ToArray(),
        releasedAsides.ToArray(),
        releasedFamilies.ToArray(),
        personalityDiaryTimes.ToArray(),
        firstCommittedEventAt,
        lastVisibleAt,
        lastNormalVisibleAt,
        lastThreadLogAt,
        nextSoftReleaseAt,
        quietCapSequence,
        Pressure,
        BurstCapBlocks,
        QuietCapFires,
        lastQuietAt,
        nextQuietAt,
        activeStagedThreadId);

    void ITransactionalAggregate.RestoreState(object snapshot)
    {
        var state = (DiaryPacingSnapshot)snapshot;
        seenSourceIds.Clear();
        foreach (var sourceId in state.SeenSourceIds) seenSourceIds.Add(sourceId);
        releasedSourceIds.Clear();
        foreach (var sourceId in state.ReleasedSourceIds) releasedSourceIds.Add(sourceId);
        factsOnlyReleaseIds.Clear();
        foreach (var sourceId in state.FactsOnlyReleaseIds) factsOnlyReleaseIds.Add(sourceId);
        renderedSourceIds.Clear();
        foreach (var sourceId in state.RenderedSourceIds ?? []) renderedSourceIds.Add(sourceId);
        renderedText.Clear();
        if (state.RenderedText is not null)
            foreach (var entry in state.RenderedText) renderedText.Add(entry.Key, entry.Value);
        mergedSourceIds.Clear();
        if (state.MergedSourceIds is not null)
            foreach (var entry in state.MergedSourceIds) mergedSourceIds.Add(entry.Key, entry.Value);
        releasedHubEntries.Clear();
        releasedHubEntries.AddRange(state.ReleasedHubEntries ?? []);
        pending.Clear();
        pending.AddRange(state.Pending);
        burstReleases.Clear();
        burstReleases.AddRange(state.BurstReleases);
        releases.Clear();
        releases.AddRange(state.Releases);
        threadLogSourceIds.Clear();
        foreach (var sourceId in state.ThreadLogSourceIds) threadLogSourceIds.Add(sourceId);
        threadLogs.Clear();
        threadLogs.AddRange(state.ThreadLogs);
        releasedAsides.Clear();
        releasedAsides.AddRange(state.ReleasedAsides);
        releasedFamilies.Clear();
        releasedFamilies.AddRange(state.ReleasedFamilies ?? []);
        personalityDiaryTimes.Clear();
        personalityDiaryTimes.AddRange(state.PersonalityDiaryTimes ?? []);
        firstCommittedEventAt = state.FirstCommittedEventAt;
        lastVisibleAt = state.LastVisibleAt;
        lastNormalVisibleAt = state.LastNormalVisibleAt;
        lastThreadLogAt = state.LastThreadLogAt;
        nextSoftReleaseAt = state.NextSoftReleaseAt;
        lastQuietAt = state.LastQuietAt;
        nextQuietAt = state.NextQuietAt;
        activeStagedThreadId = state.ActiveStagedThreadId;
        quietCapSequence = state.QuietCapSequence;
        Pressure = state.Pressure;
        BurstCapBlocks = state.BurstCapBlocks;
        QuietCapFires = state.QuietCapFires;
    }

    internal bool ShouldShowPersonalityChange(RaidEventView evt)
    {
        if (!IsMeaningfulPersonalityChange(evt))
            return false;
        var cutoff = evt.At - TimeSpan.FromHours(24);
        personalityDiaryTimes.RemoveAll(at => at <= cutoff);
        if (personalityDiaryTimes.Count >= 6)
            return false;
        personalityDiaryTimes.Add(evt.At);
        return true;
    }

    internal static bool IsMeaningfulPersonalityChange(RaidEventView evt)
    {
        var match = PersonalityValues().Match(evt.FactsText ?? evt.Text);
        if (!match.Success ||
            !int.TryParse(match.Groups["oldGreed"].Value, out var oldGreed) ||
            !int.TryParse(match.Groups["newGreed"].Value, out var newGreed) ||
            !int.TryParse(match.Groups["oldMood"].Value, out var oldMood) ||
            !int.TryParse(match.Groups["newMood"].Value, out var newMood))
        {
            return true;
        }

        return oldGreed / 25 != newGreed / 25 ||
               RaidConditions.Resilience(oldMood) != RaidConditions.Resilience(newMood);
    }

    internal static bool TrySplitAside(string text, out string facts, out string aside)
    {
        const string marker = "\nRaider: ";
        var index = text.LastIndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
        {
            facts = text;
            aside = string.Empty;
            return false;
        }

        facts = text[..index];
        aside = text[(index + marker.Length)..];
        return true;
    }

    private bool ReleaseGroup(PendingReaction reaction, DateTimeOffset at, int worldSeed)
    {
        if (!pending.Contains(reaction))
            return false;
        var members = MergeWindow(reaction);
        var ownerPrivateAward = members
            .Where(member =>
                member.Kind == "ItemAllocated" &&
                !member.Shared)
            .OrderByDescending(member => member.ItemValue ?? 0)
            .ThenBy(member => member.EventAt)
            .ThenBy(member => member.Sequence)
            .FirstOrDefault();
        var factBearingAllocationMerge = ownerPrivateAward is not null &&
            members.Any(member =>
                member.Shared && IsItemAllocationOutcome(member.Kind));
        var primary = factBearingAllocationMerge
            ? ownerPrivateAward!
            : members
                .OrderByDescending(member => member.Tier)
                .ThenBy(member => member.EventAt)
                .ThenBy(member => member.Sequence)
                .First();
        var priority = factBearingAllocationMerge ||
            primary.Tier != DiaryPriorityTier.Normal;
        var hasAside = !string.IsNullOrWhiteSpace(primary.Aside);
        var repeatedAside = hasAside &&
            releasedAsides
                .TakeLast(30)
                .Contains(primary.Aside, StringComparer.Ordinal);
        if (!priority && repeatedAside)
        {
            foreach (var member in members)
            {
                pending.Remove(member);
                releasedSourceIds.Add(member.SourceId);
            }
            return false;
        }

        var family = TemplateFamily(primary.Kind);
        if (!priority && releasedFamilies.LastOrDefault() == family)
            return false;
        if (!priority)
        {
            burstReleases.RemoveAll(releasedAt =>
                releasedAt < at - TimeSpan.FromSeconds(options.BurstWindowSeconds));
            if (burstReleases.Count >= options.MaximumBurstEntries)
                return false;
        }

        var ordered = members.OrderBy(member => member.EventAt)
            .ThenBy(member => member.Sequence)
            .ToArray();
        var facts = string.Join(" ",
            ordered.Select(member => member.Facts.Trim()).Distinct(StringComparer.Ordinal));
        var factsOnly = repeatedAside || !hasAside;
        var combined = factsOnly
            ? facts
            : $"{facts}\nRaider: {primary.Aside}";
        foreach (var member in ordered)
        {
            pending.Remove(member);
            releasedSourceIds.Add(member.SourceId);
        }
        renderedSourceIds.Add(primary.SourceId);
        renderedText[primary.SourceId] = combined;
        mergedSourceIds[primary.SourceId] =
            ordered.Select(member => member.SourceId).ToArray();
        if (factsOnly)
            factsOnlyReleaseIds.Add(primary.SourceId);
        Pressure = Math.Max(0, Pressure - ReleaseCost * ordered.Length);
        RecordVisible(
            at,
            primary.SourceId,
            factsOnly ? string.Empty : primary.Aside,
            factsOnly ? null : family);
        releases.Add(new DiaryPacingRelease(
            primary.SourceId,
            primary.Kind,
            primary.EventAt,
            at,
            priority,
            priority,
            primary.Tier));
        if (primary.SourceId.StartsWith("hub:", StringComparison.Ordinal))
            releasedHubEntries.Add(new ReleasedHubEntry(
                primary.SourceId,
                primary.Kind,
                primary.Channel,
                primary.EventAt,
                at,
                combined,
                ordered[0].Facts));
        if (!priority)
        {
            burstReleases.Add(at);
            lastNormalVisibleAt = at;
            nextSoftReleaseAt = at + QuietGap(
                worldSeed, $"soft:{primary.SourceId}:{releasedSourceIds.Count}");
        }
        return true;
    }

    private IReadOnlyList<PendingReaction> MergeWindow(PendingReaction reaction)
    {
        if (string.IsNullOrWhiteSpace(reaction.ThreadId))
            return [reaction];
        return pending
            .Where(candidate =>
                candidate.ThreadId == reaction.ThreadId &&
                CanShareMergeWindow(candidate, reaction) &&
                Math.Abs((candidate.EventAt - reaction.EventAt).TotalSeconds) <=
                    options.MergeWindowSeconds &&
                candidate.Tier <= reaction.Tier)
            .ToArray();
    }

    private static bool CanShareMergeWindow(
        PendingReaction left,
        PendingReaction right) =>
        left.Shared == right.Shared ||
        left.Kind == "ItemAllocated" && IsItemAllocationOutcome(right.Kind) ||
        right.Kind == "ItemAllocated" && IsItemAllocationOutcome(left.Kind);

    private static bool IsItemAllocationOutcome(string kind) =>
        kind is "SearchCompleted" or "EncounterResolved" or
            "RobotDefeated" or "RobotDefeatCargoResolved";

    private static QuietLineContext InferQuietContext(ActivityThreadView thread)
    {
        var phase = thread.Kind switch
        {
            "Recovery" or "Survival" => QuietPhase.Recovering,
            _ when thread.Kind.StartsWith("Hub:", StringComparison.Ordinal)
                && thread.Title.Contains("Desperanza gate", StringComparison.Ordinal)
                    => QuietPhase.Gate,
            _ when thread.Kind.StartsWith("Hub:", StringComparison.Ordinal)
                => QuietPhase.Hub,
            _ => QuietPhase.InRaidLull
        };
        return new QuietLineContext(phase);
    }

    private static QuietLineCandidate[] QuietLines(
        QuietLineContext context,
        bool atHome)
    {
        string[] poolIds = context.Phase switch
        {
            QuietPhase.Hub => [
                "quiet.hub.general",
                ..(context.HasStash ? new[] { "quiet.hub.stash" } : []),
                ..(context.HasRecentRaid ? new[] { "quiet.hub.recent" } : []),
                ..(context.HasTraderStock ? new[] { "quiet.hub.trader" } : [])
            ],
            QuietPhase.Gate => ["quiet.gate"],
            QuietPhase.InRaidLull => [
                "quiet.in-raid",
                ..(context.LowCondition ? new[] { "quiet.recovering" } : [])
            ],
            QuietPhase.Recovering => ["quiet.recovering"],
            _ => throw new ArgumentOutOfRangeException()
        };
        var candidates = new List<QuietLineCandidate>();
        foreach (var poolId in poolIds)
        {
            var lines = NarrationContent.Default.Pool(poolId);
            for (var index = 0; index < lines.Count; index++)
            {
                candidates.Add(new QuietLineCandidate(
                    lines[index],
                    $"{poolId}:{index / 2}"));
            }
        }
        return candidates
            .Where(candidate => !atHome || !candidate.Text.Contains(
                "bag", StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    private void RecordVisible(DateTimeOffset at, string? sourceId, string aside, string? family = null)
    {
        lastVisibleAt = at;
        if (aside.Length > 0)
        {
            releasedAsides.Add(aside);
            if (releasedAsides.Count > 100)
                releasedAsides.RemoveRange(0, releasedAsides.Count - 100);
        }
        if (family is not null)
        {
            releasedFamilies.Add(family);
            if (releasedFamilies.Count > 100)
                releasedFamilies.RemoveRange(0, releasedFamilies.Count - 100);
        }
        if (sourceId is null)
            releases.Add(new DiaryPacingRelease(
                $"quiet-cap:{quietCapSequence}", "QuietCap", at, at, false, false));
    }

    private DateTimeOffset baseline(DateTimeOffset at) => lastVisibleAt ?? at;

    private TimeSpan QuietGap(int worldSeed, string discriminator) =>
        TimeSpan.FromSeconds(options.QuietGapMinimumSeconds +
            Roll(worldSeed, discriminator) %
            (uint)(options.QuietGapMaximumSeconds - options.QuietGapMinimumSeconds + 1));

    private uint Roll(int worldSeed, string discriminator) =>
        StableHash($"{seedIdentity}:{worldSeed}:{discriminator}");

    private static uint StableHash(string value) =>
        BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(value)), 0);

    private static double Weight(string kind) => kind switch
    {
        "AreaActivityStarted" or "AreaActivityCompleted" or "Travel" or "Arrived" => 0.35,
        "AreaDiary" => 0.25,
        "PreparationRecover" or "PreparationRest" or "HubActivity" or "Preparation" => 0.30,
        "PersonalityChanged" or "ExtractionDecision" => 0.60,
        "ItemAllocated" or "SearchCompleted" => 1.20,
        "ShieldAbsorbed" or "Resilience" or "ConsumableUsed" or "DeadlineStage" => 1.40,
        "RobotCombatStarted" or "RobotParticipantJoined" or "RobotRound" => 1.20,
        "RobotDefeated" or "RobotEscaped" or "RobotDefeatCargoResolved" => 2.40,
        "HazardWarning" or "ConditionImpact" => 1.80,
        "Downed" or "UnmitigatedDamage" => 2.80,
        "KnockedOut" or "HiddenPocketSalvaged" => 3.20,
        "ExtractionStarted" or "Extracted" or "DeadlineExpired" => 2.20,
        _ => 0.35
    };

    private static DiaryPriorityTier Tier(RaidEventView evt)
    {
        if (evt.Kind is "LifeDecision" or "ExtractionAttemptFailed" ||
            evt.LifeStream &&
                evt.Kind == "ActivityInterrupted" &&
                evt.ChoiceOrOutcomeToken == "search_here" ||
            evt.LifeStream && evt.Kind is
                "HazardWarning" or "ConditionImpact" or "ShieldAbsorbed" or
                "UnmitigatedDamage")
            return DiaryPriorityTier.Fast;
        if (evt.Kind is "KnockedOut" or "HiddenPocketSalvaged" or "Extracted" or
            "DeadlineExpired" or "FoundWeapon" ||
            evt.Kind == "ItemAllocated" && evt.ItemValue >= 150)
            return DiaryPriorityTier.Immediate;
        if (evt.Kind is "Downed" or "RobotDefeated" or
            "RobotEscaped" or "DutyAdmission" or
            "SearchCompleted" or "EncounterResolved" ||
            evt.Kind == "DeadlineStage" && evt.Reason == "inbound")
            return DiaryPriorityTier.Fast;
        return DiaryPriorityTier.Normal;
    }

    private PendingReaction? NextEligiblePending(DiaryPriorityTier tier)
    {
        var lastFamily = releasedFamilies.LastOrDefault();
        var eligible = pending
            .Where(reaction => reaction.Tier == tier &&
                (tier != DiaryPriorityTier.Normal ||
                 TemplateFamily(reaction.Kind) != lastFamily));
        var ordered = tier == DiaryPriorityTier.Normal
            ? eligible.OrderByDescending(reaction => reaction.Weight)
                .ThenByDescending(reaction => reaction.EventAt)
            : eligible.OrderBy(reaction => reaction.EventAt);
        return ordered
            .ThenBy(reaction => reaction.Sequence)
            .FirstOrDefault();
    }

    private void DiscardStaleRoutine(DateTimeOffset at)
    {
        foreach (var stale in pending
            .Where(reaction =>
                reaction.Tier == DiaryPriorityTier.Normal &&
                !IsOutcomeReaction(reaction.Kind) &&
                at - reaction.EventAt >=
                    TimeSpan.FromSeconds(options.HardSilenceCapSeconds))
            .ToArray())
        {
            pending.Remove(stale);
            releasedSourceIds.Add(stale.SourceId);
        }
    }

    private static string TemplateFamily(string kind) => kind switch
    {
        "RobotCombatStarted" or "RobotDefeated" or "RobotEscaped" => "combat",
        "ExtractionStarted" or "Extracted" or "DeadlineExpired" => "extraction",
        "ItemAllocated" or "SearchCompleted" or "FoundWeapon" => "loot",
        "Downed" or "KnockedOut" or "UnmitigatedDamage" or "ConditionImpact" => "damage",
        _ => kind
    };

    private static bool IsOutcomeReaction(string kind) =>
        kind is "ItemAllocated" or "SearchCompleted" or "EncounterResolved";

    [GeneratedRegex(@"Greed (?<oldGreed>-?\d+) -> (?<newGreed>-?\d+); Mood (?<oldMood>-?\d+) -> (?<newMood>-?\d+)",
        RegexOptions.CultureInvariant)]
    private static partial Regex PersonalityValues();

    private sealed record PendingReaction(
        string SourceId,
        int Sequence,
        DateTimeOffset EventAt,
        string Kind,
        string Channel,
        string? ThreadId,
        string Facts,
        string Aside,
        double Weight,
        DiaryPriorityTier Tier,
        bool Shared,
        int? ItemValue = null);

    private sealed record QuietLineCandidate(string Text, string Family);

    private sealed record DiaryPacingSnapshot(
        IReadOnlyList<string> SeenSourceIds,
        IReadOnlyList<string> ReleasedSourceIds,
        IReadOnlyList<string> FactsOnlyReleaseIds,
        IReadOnlyList<string>? RenderedSourceIds,
        IReadOnlyDictionary<string, string>? RenderedText,
        IReadOnlyDictionary<string, string[]>? MergedSourceIds,
        IReadOnlyList<ReleasedHubEntry>? ReleasedHubEntries,
        IReadOnlyList<PendingReaction> Pending,
        IReadOnlyList<DateTimeOffset> BurstReleases,
        IReadOnlyList<DiaryPacingRelease> Releases,
        IReadOnlyList<string> ThreadLogSourceIds,
        IReadOnlyList<DiaryPacingThreadLog> ThreadLogs,
        IReadOnlyList<string> ReleasedAsides,
        IReadOnlyList<string>? ReleasedFamilies,
        IReadOnlyList<DateTimeOffset>? PersonalityDiaryTimes,
        DateTimeOffset? FirstCommittedEventAt,
        DateTimeOffset? LastVisibleAt,
        DateTimeOffset? LastNormalVisibleAt,
        DateTimeOffset? LastThreadLogAt,
        DateTimeOffset? NextSoftReleaseAt,
        int QuietCapSequence,
        double Pressure,
        int BurstCapBlocks,
        int QuietCapFires,
        DateTimeOffset? LastQuietAt = null,
        DateTimeOffset? NextQuietAt = null,
        string? ActiveStagedThreadId = null);
}

internal sealed record DiaryPacingRelease(
    string SourceEventId,
    string Kind,
    DateTimeOffset EventAt,
    DateTimeOffset VisibleAt,
    bool Burst,
    bool Priority,
    DiaryPriorityTier Tier = DiaryPriorityTier.Normal);

internal sealed record DiaryPacingResumeSnapshot(
    IReadOnlyList<string>? ReleasedAsides = null,
    IReadOnlyList<string>? ReleasedFamilies = null,
    DateTimeOffset? LastVisibleAt = null,
    DateTimeOffset? LastQuietAt = null,
    DateTimeOffset? NextQuietAt = null,
    int QuietCapSequence = 0,
    int QuietCapFires = 0,
    string? ActiveStagedThreadId = null);

internal sealed record DiaryPacingTelemetry(
    double Pressure,
    IReadOnlyList<DiaryPacingRelease> Releases,
    IReadOnlyList<DiaryPacingThreadLog> ThreadLogs,
    int QuietCapFires,
    int BurstCapBlocks);

internal sealed record DiaryPacingThreadLog(
    string SourceEventId,
    string Kind,
    DateTimeOffset At);

internal sealed record QuietCapEntry(
    string SourceEventId,
    DateTimeOffset At,
    string Aside,
    string? ThreadId,
    string? Location);

internal sealed record ReleasedHubEntry(
    string SourceEventId,
    string Kind,
    string Channel,
    DateTimeOffset EventAt,
    DateTimeOffset VisibleAt,
    string Text,
    string FactsText);
