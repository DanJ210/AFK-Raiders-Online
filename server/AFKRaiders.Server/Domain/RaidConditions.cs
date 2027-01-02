using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AFKRaiders.Server.Domain;

public sealed record ZoneConditionView(string Id, string Name, string Description, string Danger);
public sealed record WorldZoneDefinition(string Id, string Name);
public sealed record DangerProfile(int MinimumExtractSeconds, double HazardChance, int HazardDamage,
    int RobotHealth, int RobotDamage, int RobotRounds, string RobotId, string RobotName, string RobotFlavor);
public sealed record RaiderPersonality(int Greed, int Mood);
public sealed record RaiderVoiceState(IReadOnlyDictionary<string, long> Counts, string? LastLine,
    IReadOnlyDictionary<string, long>? LineUses = null, long QuoteCount = 0,
    IReadOnlyDictionary<string, DateTimeOffset>? LifeLineUses = null);
public sealed record HazardWarningView(string Location, DateTimeOffset ResolvesAt, int RawDamage);
public sealed record DeadlineStageDefinition(string Id, string Label, int StartsAtSeconds);
public sealed record DeadlineStageView(int Stage, string Label, int BarPercent);

public static class RaidConditions
{
    public const string CurrentMapId = "desperanza-surface-route-v1";
    public const int DeadlineSeconds = 1320;
    public const int LastAdmissionSeconds = 300;

    // UI-FIX-2 presentation thresholds. Each start is a multiple of the 30 s decision interval,
    // so a crossing always lands on a simulation iteration. They carry no gameplay effect.
    public static readonly IReadOnlyList<DeadlineStageDefinition> DeadlineStages =
    [
        new("sky_clear", "Sky clear", 0),
        new("siren_testing", "Siren testing", 720),
        new("warheads_warming", "Warheads warming", 990),
        new("inbound", "Inbound", 1140)
    ];
    public static readonly IReadOnlyList<ZoneConditionView> Conditions =
    [
        new("light_fog", "Light Fog", "A gentle haze. My confidence has requested brighter working conditions.", "Low"),
        new("apology_weather", "Apology Weather", "The drizzle appears apologetic. The footing is not accepting apologies.", "Medium"),
        new("overtime_red", "Overtime Red", "Even the exit signs look like they stayed past closing and want compensation.", "High")
    ];
    public static readonly IReadOnlyList<WorldZoneDefinition> Zones =
    [
        new("damp_battlegrounds", "Damp Battlegrounds"),
        new("arc_ruins", "Chassis Graveyard"),
        new("stella", "The Staycation Celebration")
    ];

    // BAL-4 Arm 1 experimental profiles: Low 12 HP / 8 raw / 3 rounds, Medium 22 / 12 / 3,
    // High 45 / 18 / 4 (the first arm's 45 -> 40 HP change is reversed; nothing else moves).
    // Rounds every 5s; hazards unchanged from BAL-1.
    public static DangerProfile Profile(string danger) => danger switch
    {
        "Low" => new(900, 0.025, 10, 12, 8, 3, "anxietick", "Anxietick",
            "It approaches, reconsiders, then files a worried metronome report."),
        "Medium" => new(960, 0.16, 22, 22, 12, 3, "passive_aggressor", "Passive-Aggressor Drone",
            "It emits a disappointed sigh at industrial efficiency."),
        "High" => new(1020, 0.20, 30, 45, 18, 4, "roomba_prime", "Roomba Prime",
            "Its cleaning mandate has escalated into a workplace grievance."),
        _ => throw new ArgumentException("Unknown danger profile.", nameof(danger))
    };

    public static double Roll(int seed, string key) =>
        BinaryPrimitives.ReadUInt32LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes($"g6:{seed}:{key}"))) /
        ((double)uint.MaxValue + 1);

    public static double Exposure(DateTimeOffset startsAt, DateTimeOffset at) =>
        Math.Clamp((at - startsAt).TotalSeconds / DeadlineSeconds, 0, 1);

    public static int DeadlineStageIndex(double elapsedSeconds)
    {
        var index = 0;
        for (var candidate = 1; candidate < DeadlineStages.Count; candidate++)
            if (elapsedSeconds >= DeadlineStages[candidate].StartsAtSeconds)
                index = candidate;
        return index;
    }

    // Words plus a bar quantized to 5% steps; never seconds, a timestamp or the exposure value.
    public static DeadlineStageView DeadlineStage(DateTimeOffset startsAt, DateTimeOffset at)
    {
        var elapsed = Math.Clamp((at - startsAt).TotalSeconds, 0, DeadlineSeconds);
        var index = DeadlineStageIndex(elapsed);
        var bar = (int)Math.Floor(elapsed * 20 / DeadlineSeconds) * 5;
        return new DeadlineStageView(index, DeadlineStages[index].Label, bar);
    }

    // The stage whose start instant is exactly `at`, or -1 when `at` is not a stage start.
    public static int DeadlineStageStartingAt(DateTimeOffset startsAt, DateTimeOffset at)
    {
        for (var index = 1; index < DeadlineStages.Count; index++)
            if (at == startsAt.AddSeconds(DeadlineStages[index].StartsAtSeconds))
                return index;
        return -1;
    }

    public static double HazardOdds(string danger, double exposure) =>
        Profile(danger).HazardChance * (1 + Math.Clamp(exposure, 0, 1) * 0.5);

    public static int Resilience(int mood) => Math.Clamp(mood, 0, 10) / 2;

    public static double Appetite(int greed, int mood) =>
        Math.Clamp(greed, 0, 100) / 100.0 + Math.Clamp(mood, -10, 10) / 50.0;

    public static double ExtractChance(int greed, int health, bool urgent, double urgency)
    {
        var chance = urgent ? 0.25 + Math.Clamp(urgency, 0, 1) * 0.65 : 0.45;
        chance -= Math.Clamp(greed, 0, 100) * 0.003;
        if (health <= 18) chance += 0.10;
        return Math.Clamp(chance, 0.05, 0.95);
    }
}
