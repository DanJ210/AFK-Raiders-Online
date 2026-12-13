using System.Security.Cryptography;
using System.Text;

namespace AFKRaiders.Server.Domain;

public sealed record DeadlineBeatStageContent(
    string Id,
    string Fact,
    IReadOnlyList<string> Lines,
    IReadOnlyList<string> SharedExitLines);

/// <summary>
/// Authored Raider-voice lines for the raid-deadline Diary beats. Selection is stateless and
/// deterministic: it never advances Raider narration memory or consumes gameplay randomness.
/// </summary>
public sealed class DeadlineBeatCatalog
{
    public static DeadlineBeatCatalog Default { get; } = Content.CatalogContent.LoadDeadlineBeats();

    public string ContentVersion { get; }
    public IReadOnlyList<DeadlineBeatStageContent> Stages { get; }
    public IReadOnlyList<string> LandedLines { get; }

    internal DeadlineBeatCatalog(
        string contentVersion,
        IReadOnlyList<DeadlineBeatStageContent> stages,
        IReadOnlyList<string> landedLines)
    {
        ContentVersion = contentVersion;
        Stages = stages;
        LandedLines = landedLines;
    }

    public DeadlineBeatStageContent Stage(string stageId) =>
        Stages.SingleOrDefault(stage => stage.Id == stageId)
        ?? throw new KeyNotFoundException($"Unknown deadline stage '{stageId}'.");

    public string Line(string stageId, string raidId, string playerId, bool sharedExit)
    {
        var stage = Stage(stageId);
        var pool = sharedExit ? stage.SharedExitLines : stage.Lines;
        return Pick(pool, $"deadline-beat:{(sharedExit ? "shared" : "solo")}:{stageId}:{raidId}:{playerId}");
    }

    public string LandedLine(string raidId, string playerId) =>
        Pick(LandedLines, $"deadline-landed:{raidId}:{playerId}");

    private static string Pick(IReadOnlyList<string> pool, string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return pool[(int)(BitConverter.ToUInt32(hash, 0) % (uint)pool.Count)];
    }
}
