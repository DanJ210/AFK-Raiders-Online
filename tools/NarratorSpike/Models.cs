using System.Text.Json;
using System.Text.Json.Serialization;

namespace NarratorSpike;

public sealed record SpikeConfig(
    string? FoundryEndpoint,
    string TokenResource,
    string? Phi35ModelPath,
    string OutputDirectory,
    int ShuffleSeed,
    int DefaultTimeoutSeconds,
    int ExpectedAverageInputTokens,
    int ExpectedAverageOutputTokens,
    IReadOnlyList<ModelConfig> Models)
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };
}

public sealed record ModelConfig(
    string Id,
    string Deployment,
    string Tier,
    decimal InputUsdPerMillion,
    decimal OutputUsdPerMillion,
    int MaxOutputTokens,
    int TimeoutSeconds,
    bool Reasoning = false);

public sealed record FactItem(
    string CatalogId,
    string Name,
    int Quantity,
    int Value,
    string Recipient,
    string OwnershipOutcome);

public sealed record FactPacket(
    string Id,
    string Moment,
    string RaiderToken,
    string Trait,
    int Mood,
    int Greed,
    string Location,
    string PrivacyClass,
    IReadOnlyDictionary<string, object?> Event,
    IReadOnlyList<FactItem> Items,
    IReadOnlyList<string> Memory,
    IReadOnlyList<string> BlockedOpenings,
    IReadOnlyList<string> ForbiddenClaims,
    string TemplateProse,
    int MaxCharacters = 400)
{
    [JsonIgnore]
    public IReadOnlyList<string> AllowedProperNouns { get; init; } = [];
}

public sealed record PacketCase(FactPacket Packet, string CaseId, string RunKind, int SequenceIndex);

public sealed record ModelGeneration(
    string Text,
    long InputTokens,
    long OutputTokens,
    long LatencyMilliseconds,
    int HttpStatus,
    string? FailureReason);

public sealed record ValidationResult(
    bool FactsPass,
    bool ArcPass,
    bool ProperNounsPass,
    bool SafetyPass,
    bool LengthPass,
    string[] Failures)
{
    public bool Pass => FactsPass && ArcPass && ProperNounsPass && SafetyPass && LengthPass;
}

public sealed record ReviewRow(
    string RunKind,
    string CaseId,
    string PacketId,
    string Moment,
    string Candidate,
    string ModelId,
    string Deployment,
    bool Hosted,
    string TemplatePrompt,
    string Output,
    ModelGeneration Generation,
    ValidationResult Validation,
    int Attempt,
    string? RetryReason);

public sealed record CandidateAlias(
    string Alias,
    string ModelId,
    string Deployment,
    bool Hosted);

public sealed record MetricRow(
    string ModelId,
    string Alias,
    string Deployment,
    int Requests,
    int SuccessfulRequests,
    int ValidationPasses,
    long TotalInputTokens,
    long TotalOutputTokens,
    double P50Milliseconds,
    double P95Milliseconds,
    long MaxMilliseconds,
    decimal CostUsd,
    int RateLimitCount,
    int TimeoutCount,
    int ProviderErrorCount,
    int SimilarityRetries);

public static class JsonFiles
{
    public static SpikeConfig Load(string path)
    {
        var config = JsonSerializer.Deserialize<SpikeConfig>(File.ReadAllText(path), SpikeConfig.JsonOptions)
            ?? throw new InvalidDataException("Configuration is empty.");
        if (config.Models is null || config.Models.Count == 0)
            throw new InvalidDataException("Configuration must contain at least one model.");
        return config;
    }

    public static string WriteJson(object value) =>
        JsonSerializer.Serialize(value, SpikeConfig.JsonOptions);
}
