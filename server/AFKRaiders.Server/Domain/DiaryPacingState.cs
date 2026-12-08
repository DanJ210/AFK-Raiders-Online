using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AFKRaiders.Server.Domain;

internal sealed record DiaryPacingOptions(
    double OrdinaryReleaseThreshold = 3.00,
    int OrdinaryMinimumGapSeconds = 120,
    int QuietGapMinimumSeconds = 60,
    int QuietGapMaximumSeconds = 300,
    int HardSilenceCapSeconds = 300,
    int BigFollowUpMinimumSeconds = 8,
    int BigFollowUpMaximumSeconds = 15,
    int BurstWindowSeconds = 90,
    int MaximumBurstEntries = 2)
{
    internal static DiaryPacingOptions Default { get; } = new();
}

internal sealed partial class DiaryPacingState(
    string seedIdentity,
    DiaryPacingOptions? options = null) : ITransactionalAggregate
{
    private const double BigMomentThreshold = 3.00;
    private const double PressureCap = 6.00;
    private const double ReleaseCost = 1.50;

    private readonly DiaryPacingOptions options = options ?? DiaryPacingOptions.Default;
    private readonly string seedIdentity = seedIdentity;
    private readonly HashSet<string> seenSourceIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> releasedSourceIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> factsOnlyReleaseIds = new(StringComparer.Ordinal);
    private readonly List<PendingReaction> pending = [];
    private readonly List<DateTimeOffset> burstReleases = [];
    private readonly List<DiaryPacingRelease> releases = [];
    private readonly HashSet<string> threadLogSourceIds = new(StringComparer.Ordinal);
    private readonly List<DiaryPacingThreadLog> threadLogs = [];
    private readonly List<string> releasedAsides = [];
    private readonly List<string> releasedFamilies = [];
    private DateTimeOffset? firstCommittedEventAt;
    private DateTimeOffset? lastVisibleAt;
    private DateTimeOffset? lastThreadLogAt;
    private DateTimeOffset? nextSoftReleaseAt;
    private DateTimeOffset? nextBigFollowUpAt;
    private int remainingBigFollowUps;
    private int quietCapSequence;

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
        if (!hasAside)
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
            Weight(evt.Kind) >= 1.80,
            IsPriority(evt));
        pending.Add(reaction);
        nextSoftReleaseAt ??= baseline(evt.At) + QuietGap(worldSeed, $"soft:{evt.Sequence}:{evt.Kind}");
        if (reaction.Priority)
        {
            var family = TemplateFamily(reaction.Kind);
            pending.RemoveAll(earlier =>
                !ReferenceEquals(earlier, reaction) &&
                TemplateFamily(earlier.Kind) == family &&
                string.Equals(earlier.ThreadId, reaction.ThreadId, StringComparison.Ordinal));
        }

        if ((reaction.Priority || reaction.BigEvent && Pressure >= BigMomentThreshold) &&
            Release(reaction, evt.At, worldSeed, isBig: true))
        {
            remainingBigFollowUps = 2;
            nextBigFollowUpAt = evt.At + BigFollowUpGap(worldSeed, evt.Sequence);
            return;
        }

        ProcessDue(evt.At, worldSeed);
    }

    internal void ProcessDue(DateTimeOffset at, int worldSeed)
    {
        if (nextBigFollowUpAt is { } followUpAt && followUpAt <= at && remainingBigFollowUps > 0)
        {
            var followUp = pending.FirstOrDefault();
            if (followUp is null)
            {
                nextBigFollowUpAt = null;
                remainingBigFollowUps = 0;
            }
            else
            {
                Release(followUp, at, worldSeed, isBig: true);
                remainingBigFollowUps--;
                nextBigFollowUpAt = remainingBigFollowUps > 0
                    ? at + BigFollowUpGap(worldSeed, followUp.Sequence + remainingBigFollowUps)
                    : null;
                return;
            }
        }

        if (Pressure >= options.OrdinaryReleaseThreshold &&
            (lastVisibleAt is null ||
             at - lastVisibleAt >= TimeSpan.FromSeconds(options.OrdinaryMinimumGapSeconds)))
        {
            var reaction = NextEligiblePending();
            if (reaction is not null && Release(reaction, at, worldSeed, isBig: false))
                return;
        }

        if (nextSoftReleaseAt is { } softAt && softAt <= at)
        {
            var reaction = NextEligiblePending();
            if (reaction is not null)
                Release(reaction, at, worldSeed, isBig: false);
            nextSoftReleaseAt = at + QuietGap(worldSeed, $"soft-after:{at.ToUnixTimeSeconds()}");
        }
    }

    internal bool IsReleased(string sourceId) => releasedSourceIds.Contains(sourceId);
    internal bool IncludesAside(string sourceId) => !factsOnlyReleaseIds.Contains(sourceId);
    internal DateTimeOffset? VisibleAt(string sourceId) =>
        releases.LastOrDefault(release => release.SourceEventId == sourceId)?.VisibleAt;

    internal void Touch(DateTimeOffset at) => firstCommittedEventAt ??= at;
    internal void TouchThreadLog(string sourceId, string kind, DateTimeOffset at)
    {
        if (!threadLogSourceIds.Add(sourceId))
            return;
        lastThreadLogAt = at;
        threadLogs.Add(new DiaryPacingThreadLog(sourceId, kind, at));
    }
    internal void TouchJournal(DateTimeOffset at) => lastVisibleAt = at;

    internal QuietCapEntry? MaybeQuietCap(
        DateTimeOffset at,
        ActivityThreadView? currentThread,
        int worldSeed)
    {
        if (currentThread is null ||
            lastVisibleAt is null && firstCommittedEventAt is null ||
            at - (lastVisibleAt ?? firstCommittedEventAt)!.Value <
                TimeSpan.FromSeconds(options.HardSilenceCapSeconds))
        {
            return null;
        }

        var eligible = currentThread.Logs
            .Select(log =>
                log.StartsWith("Raider: ", StringComparison.Ordinal)
                    ? log["Raider: ".Length..]
                    : TrySplitAside(log, out _, out var aside)
                        ? aside
                        : log.Replace("[DRAFT] ", string.Empty, StringComparison.Ordinal)
                            .Replace("[PRESENTATION] ", string.Empty, StringComparison.Ordinal))
            .Where(aside => aside is not null)
            .Select(aside => aside!)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (eligible.Length == 0)
        {
            eligible = pending
                .Where(reaction => string.Equals(
                    reaction.ThreadId,
                    currentThread.ThreadId,
                    StringComparison.Ordinal))
                .Select(reaction => reaction.Aside)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }
        if (eligible.Length == 0)
            return null;
        var recent = releasedAsides.TakeLast(30).ToHashSet(StringComparer.Ordinal);
        eligible = eligible.Where(aside => !recent.Contains(aside)).ToArray();
        if (eligible.Length == 0)
            return null;

        var ordinal = ++quietCapSequence;
        var aside = eligible[(int)(Roll(worldSeed, $"quiet-cap:{ordinal}:{currentThread.ThreadId}") % (uint)eligible.Length)];
        RecordVisible(at, null, aside);
        QuietCapFires++;
        var sourceId = $"quiet-cap:{seedIdentity}:{ordinal}";
        releases[^1] = releases[^1] with { Kind = "QuietCap", SourceEventId = sourceId };
        return new QuietCapEntry(
            sourceId,
            at,
            aside,
            currentThread.ThreadId,
            currentThread.Location);
    }

    internal DiaryPacingTelemetry Telemetry() => new(
        Pressure,
        releases.ToArray(),
        threadLogs.ToArray(),
        QuietCapFires,
        BurstCapBlocks);

    object ITransactionalAggregate.SnapshotState() => new DiaryPacingSnapshot(
        seenSourceIds.ToArray(),
        releasedSourceIds.ToArray(),
        factsOnlyReleaseIds.ToArray(),
        pending.ToArray(),
        burstReleases.ToArray(),
        releases.ToArray(),
        threadLogSourceIds.ToArray(),
        threadLogs.ToArray(),
        releasedAsides.ToArray(),
        releasedFamilies.ToArray(),
        firstCommittedEventAt,
        lastVisibleAt,
        lastThreadLogAt,
        nextSoftReleaseAt,
        nextBigFollowUpAt,
        remainingBigFollowUps,
        quietCapSequence,
        Pressure,
        BurstCapBlocks,
        QuietCapFires);

    void ITransactionalAggregate.RestoreState(object snapshot)
    {
        var state = (DiaryPacingSnapshot)snapshot;
        seenSourceIds.Clear();
        foreach (var sourceId in state.SeenSourceIds) seenSourceIds.Add(sourceId);
        releasedSourceIds.Clear();
        foreach (var sourceId in state.ReleasedSourceIds) releasedSourceIds.Add(sourceId);
        factsOnlyReleaseIds.Clear();
        foreach (var sourceId in state.FactsOnlyReleaseIds) factsOnlyReleaseIds.Add(sourceId);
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
        firstCommittedEventAt = state.FirstCommittedEventAt;
        lastVisibleAt = state.LastVisibleAt;
        lastThreadLogAt = state.LastThreadLogAt;
        nextSoftReleaseAt = state.NextSoftReleaseAt;
        nextBigFollowUpAt = state.NextBigFollowUpAt;
        remainingBigFollowUps = state.RemainingBigFollowUps;
        quietCapSequence = state.QuietCapSequence;
        Pressure = state.Pressure;
        BurstCapBlocks = state.BurstCapBlocks;
        QuietCapFires = state.QuietCapFires;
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

        return oldGreed / 10 != newGreed / 10 ||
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

    private bool Release(PendingReaction reaction, DateTimeOffset at, int worldSeed, bool isBig)
    {
        if (!pending.Contains(reaction))
            return false;
        var repeatedAside = releasedAsides
            .TakeLast(30)
            .Contains(reaction.Aside, StringComparer.Ordinal);
        if (!reaction.Priority && repeatedAside)
        {
            pending.Remove(reaction);
            return false;
        }
        var family = TemplateFamily(reaction.Kind);
        if (!reaction.Priority && releasedFamilies.LastOrDefault() == family)
            return false;
        burstReleases.RemoveAll(releasedAt =>
            releasedAt < at - TimeSpan.FromSeconds(options.BurstWindowSeconds));
        if (!reaction.Priority && burstReleases.Count >= options.MaximumBurstEntries)
            return false;

        pending.Remove(reaction);
        releasedSourceIds.Add(reaction.SourceId);
        if (repeatedAside)
            factsOnlyReleaseIds.Add(reaction.SourceId);
        Pressure = Math.Max(0, Pressure - ReleaseCost);
        RecordVisible(
            at,
            reaction.SourceId,
            repeatedAside ? string.Empty : reaction.Aside,
            repeatedAside ? null : family);
        releases.Add(new DiaryPacingRelease(
            reaction.SourceId,
            reaction.Kind,
            reaction.EventAt,
            at,
            isBig,
            reaction.Priority));
        if (!reaction.Priority)
            burstReleases.Add(at);
        nextSoftReleaseAt = at + QuietGap(worldSeed, $"soft:{reaction.SourceId}:{releasedSourceIds.Count}");
        return true;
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

    private TimeSpan BigFollowUpGap(int worldSeed, int sequence) =>
        TimeSpan.FromSeconds(options.BigFollowUpMinimumSeconds +
            Roll(worldSeed, $"big-follow-up:{sequence}") %
            (uint)(options.BigFollowUpMaximumSeconds - options.BigFollowUpMinimumSeconds + 1));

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
        "ShieldAbsorbed" or "Resilience" or "ConsumableUsed" => 1.40,
        "RobotStarted" or "RobotJoined" or "RobotRound" => 1.20,
        "RobotDefeated" or "RobotEscaped" or "DefeatCargoResolved" => 2.40,
        "HazardWarning" or "ConditionImpact" => 1.80,
        "Downed" or "UnmitigatedDamage" => 2.80,
        "KnockedOut" or "HiddenPocketSalvaged" => 3.20,
        "ExtractionStarted" or "Extracted" or "DeadlineExpired" => 2.20,
        _ => 0.35
    };

    private static bool IsPriority(RaidEventView evt) =>
        evt.Kind is "Downed" or "KnockedOut" or "HiddenPocketSalvaged" or
            "ExtractionStarted" or "Extracted" or "DeadlineExpired" or
            "EncounterResolved" or "RobotDefeated" or "RobotEscaped" or
            "FoundWeapon" or "PersonalityChanged" ||
        evt.Kind == "ItemAllocated" && evt.ItemValue >= 150;

    private PendingReaction? NextEligiblePending()
    {
        var lastFamily = releasedFamilies.LastOrDefault();
        return pending.FirstOrDefault(reaction =>
            reaction.Priority || TemplateFamily(reaction.Kind) != lastFamily);
    }

    private static string TemplateFamily(string kind) => kind switch
    {
        "RobotCombatStarted" or "RobotDefeated" or "RobotEscaped" => "combat",
        "ExtractionStarted" or "Extracted" or "DeadlineExpired" => "extraction",
        "ItemAllocated" or "SearchCompleted" or "FoundWeapon" => "loot",
        "Downed" or "KnockedOut" or "UnmitigatedDamage" or "ConditionImpact" => "damage",
        _ => kind
    };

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
        bool BigEvent,
        bool Priority);

    private sealed record DiaryPacingSnapshot(
        IReadOnlyList<string> SeenSourceIds,
        IReadOnlyList<string> ReleasedSourceIds,
        IReadOnlyList<string> FactsOnlyReleaseIds,
        IReadOnlyList<PendingReaction> Pending,
        IReadOnlyList<DateTimeOffset> BurstReleases,
        IReadOnlyList<DiaryPacingRelease> Releases,
        IReadOnlyList<string> ThreadLogSourceIds,
        IReadOnlyList<DiaryPacingThreadLog> ThreadLogs,
        IReadOnlyList<string> ReleasedAsides,
        IReadOnlyList<string>? ReleasedFamilies,
        DateTimeOffset? FirstCommittedEventAt,
        DateTimeOffset? LastVisibleAt,
        DateTimeOffset? LastThreadLogAt,
        DateTimeOffset? NextSoftReleaseAt,
        DateTimeOffset? NextBigFollowUpAt,
        int RemainingBigFollowUps,
        int QuietCapSequence,
        double Pressure,
        int BurstCapBlocks,
        int QuietCapFires);
}

internal sealed record DiaryPacingRelease(
    string SourceEventId,
    string Kind,
    DateTimeOffset EventAt,
    DateTimeOffset VisibleAt,
    bool Burst,
    bool Priority);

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
