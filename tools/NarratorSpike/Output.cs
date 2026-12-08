using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NarratorSpike;

public static class OutputWriter
{
    public static void Write(
        string outputDirectory,
        int seed,
        IReadOnlyList<ModelConfig> modelConfig,
        IReadOnlyList<ReviewRow> rows,
        IReadOnlyList<PacketCase> blind,
        IReadOnlyList<PacketCase> sequence,
        ContentFacts content,
        string toneHash,
        string legalHash,
        string repositoryRevision)
    {
        Directory.CreateDirectory(outputDirectory);
        var models = rows.Select(row => (row.ModelId, row.Deployment, row.Hosted)).Distinct().ToArray();
        var aliases = AssignAliases(models, seed);
        var aliasByModel = aliases.ToDictionary(alias => alias.ModelId, alias => alias.Alias, StringComparer.Ordinal);
        var blindedRows = rows.Select(row => row with { Candidate = aliasByModel[row.ModelId] }).ToArray();
        var shuffledBlind = blindedRows.Where(row => row.RunKind == "blind")
            .OrderBy(row => StableScore(seed, row.CaseId, row.ModelId)).ToArray();
        var sequenceRows = blindedRows.Where(row => row.RunKind == "sequence")
            .OrderBy(row => row.Candidate, StringComparer.Ordinal)
            .ThenBy(row => row.Generation.LatencyMilliseconds == -1 ? int.MaxValue : ExtractSequence(row.CaseId))
            .ToArray();

        var blindMarkdown = BuildReviewMarkdown("Blind packet review", shuffledBlind, includeMoment: true, seed);
        var sequenceMarkdown = BuildReviewMarkdown("Twenty-entry Raider sequence review", sequenceRows,
            includeMoment: true, seed);
        File.WriteAllText(Path.Combine(outputDirectory, "blind-review.md"), blindMarkdown, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(outputDirectory, "sequence-review.md"), sequenceMarkdown, new UTF8Encoding(false));
        WriteCsv(Path.Combine(outputDirectory, "blind-review.csv"), shuffledBlind);
        WriteCsv(Path.Combine(outputDirectory, "sequence-review.csv"), sequenceRows);

        var metrics = BuildMetrics(rows, aliases, modelConfig);
        var key = new
        {
            Sealed = true,
            Warning = "Open only after completing and saving all blind scores.",
            ShuffleSeed = seed,
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            RepositoryRevision = repositoryRevision,
            Catalog = new { content.LootContentVersion, ToneVoiceSha256 = toneHash, LegalGuardrailsSha256 = legalHash },
            Candidates = aliases,
            Metrics = metrics
        };
        File.WriteAllText(Path.Combine(outputDirectory, "sealed-key.json"),
            JsonFiles.WriteJson(key), new UTF8Encoding(false));

        var corpus = new
        {
            Source = "docs/AI-2-narrator-design.md Appendix A; offline synthetic spike only",
            RepositoryRevision = repositoryRevision,
            Blind = blind.Select(item => item.Packet),
            Sequence = sequence.Select(item => item.Packet)
        };
        File.WriteAllText(Path.Combine(outputDirectory, "fact-packets.json"),
            JsonFiles.WriteJson(corpus), new UTF8Encoding(false));

        var metricsMarkdown = new StringBuilder()
            .AppendLine("# Blinded model metrics")
            .AppendLine()
            .AppendLine("Candidate labels stay blinded here. `sealed-key.json` maps them to models.")
            .AppendLine()
            .AppendLine("| Candidate | Requests | Valid | Input tokens | Output tokens | p50 ms | p95 ms | Max ms | Cost USD | 429 | Timeout | Provider error | Similarity retries |")
            .AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var metric in metrics)
        {
            metricsMarkdown.Append('|').Append(metric.Alias).Append('|')
                .Append(metric.Requests).Append('|')
                .Append(metric.ValidationPasses).Append('|')
                .Append(metric.TotalInputTokens).Append('|')
                .Append(metric.TotalOutputTokens).Append('|')
                .Append(metric.P50Milliseconds.ToString("0.0", CultureInfo.InvariantCulture)).Append('|')
                .Append(metric.P95Milliseconds.ToString("0.0", CultureInfo.InvariantCulture)).Append('|')
                .Append(metric.MaxMilliseconds).Append('|')
                .Append('$').Append(metric.CostUsd.ToString("0.0000", CultureInfo.InvariantCulture)).Append('|')
                .Append(metric.RateLimitCount).Append('|')
                .Append(metric.TimeoutCount).Append('|')
                .Append(metric.ProviderErrorCount).Append('|')
                .Append(metric.SimilarityRetries).AppendLine("|");
        }
        File.WriteAllText(Path.Combine(outputDirectory, "metrics-blinded.md"), metricsMarkdown.ToString(),
            new UTF8Encoding(false));
    }

    private static string BuildReviewMarkdown(
        string title,
        IReadOnlyList<ReviewRow> rows,
        bool includeMoment,
        int seed)
    {
        var builder = new StringBuilder()
            .AppendLine($"# {title}")
            .AppendLine()
            .AppendLine($"Shuffle seed `{seed}`. Keep this document and score it before opening `sealed-key.json`.")
            .AppendLine()
            .AppendLine("Scores are 1-5. Any factual failure is a model failure, regardless of humor.")
            .AppendLine("Passing averages: voice >= 4, variety >= 4, humor >= 3.5.")
            .AppendLine()
            .AppendLine("| Review ID | Case | Candidate | Output | Voice | Variety | Facts | Humor | Facts validator | A.R.C. | Proper nouns | Safety | Length | Notes |")
            .AppendLine("|---|---|---|---|---:|---:|---:|---:|---|---|---|---|---|---|");
        var reviewNumber = 1;
        foreach (var row in rows)
        {
            builder.Append('|').Append($"R{reviewNumber++:D3}").Append('|')
                .Append(Escape($"{row.CaseId}{(includeMoment ? $" — {row.Moment}" : string.Empty)}")).Append('|')
                .Append(row.Candidate).Append('|')
                .Append(Escape(row.Output)).Append('|')
                .Append(" | | | |")
                .Append(Pass(row.Validation.FactsPass)).Append('|')
                .Append(Pass(row.Validation.ArcPass)).Append('|')
                .Append(Pass(row.Validation.ProperNounsPass)).Append('|')
                .Append(Pass(row.Validation.SafetyPass)).Append('|')
                .Append(Pass(row.Validation.LengthPass)).AppendLine("| |");
        }
        return builder.ToString();
    }

    private static void WriteCsv(string path, IReadOnlyList<ReviewRow> rows)
    {
        var builder = new StringBuilder()
            .AppendLine("ReviewId,CaseId,Moment,Candidate,Output,VoiceScore,VarietyScore,FactScore,HumorScore,FactsValidator,ArcValidator,ProperNounValidator,SafetyValidator,LengthValidator,Notes");
        var index = 1;
        foreach (var row in rows)
        {
            var values = new[]
            {
                $"R{index++:D3}", row.CaseId, row.Moment, row.Candidate, row.Output, "", "", "", "",
                row.Validation.FactsPass ? "PASS" : "FAIL",
                row.Validation.ArcPass ? "PASS" : "FAIL",
                row.Validation.ProperNounsPass ? "PASS" : "FAIL",
                row.Validation.SafetyPass ? "PASS" : "FAIL",
                row.Validation.LengthPass ? "PASS" : "FAIL", ""
            };
            builder.AppendLine(string.Join(',', values.Select(Csv)));
        }
        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
    }

    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    private static string Escape(string value) => value.Replace("|", "\\|", StringComparison.Ordinal)
        .Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
    private static string Pass(bool value) => value ? "PASS" : "FAIL";

    private static IReadOnlyList<CandidateAlias> AssignAliases(
        IEnumerable<(string ModelId, string Deployment, bool Hosted)> models,
        int seed)
    {
        var shuffled = models.OrderBy(model => StableScore(seed, model.ModelId, model.Deployment)).ToArray();
        return shuffled.Select((model, index) =>
            new CandidateAlias($"Candidate-{(char)('A' + index)}", model.ModelId, model.Deployment, model.Hosted)).ToArray();
    }

    private static MetricRow[] BuildMetrics(
        IReadOnlyList<ReviewRow> rows,
        IReadOnlyList<CandidateAlias> aliases,
        IReadOnlyList<ModelConfig> configs)
    {
        return aliases.Select(alias =>
        {
            var selected = rows.Where(row => row.ModelId == alias.ModelId).ToArray();
            var latencies = selected.Where(row => row.Generation.HttpStatus is >= 200 and < 300)
                .Select(row => (double)row.Generation.LatencyMilliseconds).OrderBy(value => value).ToArray();
            var config = configs.FirstOrDefault(item => item.Id == alias.ModelId);
            var cost = config is null
                ? 0m
                : (selected.Sum(row => row.Generation.InputTokens) / 1_000_000m * config.InputUsdPerMillion)
                    + (selected.Sum(row => row.Generation.OutputTokens) / 1_000_000m * config.OutputUsdPerMillion);
            return new MetricRow(
                alias.ModelId,
                alias.Alias,
                alias.Deployment,
                selected.Sum(row => row.Attempt),
                selected.Count(row => row.Generation.HttpStatus is >= 200 and < 300),
                selected.Count(row => row.Validation.Pass),
                selected.Sum(row => row.Generation.InputTokens),
                selected.Sum(row => row.Generation.OutputTokens),
                Percentile(latencies, .50),
                Percentile(latencies, .95),
                latencies.Length == 0 ? 0 : (long)latencies[^1],
                cost,
                selected.Count(row => row.Generation.HttpStatus == 429),
                selected.Count(row => row.Generation.FailureReason == "Timeout"),
                selected.Count(row => row.Generation.FailureReason?.StartsWith("ProviderError:", StringComparison.Ordinal) == true
                    || row.Generation.FailureReason?.StartsWith("ClientError:", StringComparison.Ordinal) == true),
                selected.Count(row => row.Attempt > 1));
        }).ToArray();
    }

    private static double Percentile(double[] values, double percentile)
    {
        if (values.Length == 0) return 0;
        var index = Math.Max(0, (int)Math.Ceiling(values.Length * percentile) - 1);
        return values[Math.Min(index, values.Length - 1)];
    }

    private static int StableScore(int seed, string first, string second)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{seed}:{first}:{second}"));
        return BitConverter.ToInt32(bytes, 0);
    }

    private static int ExtractSequence(string caseId)
    {
        var value = caseId.AsSpan(1);
        return int.TryParse(value, out var number) ? number : int.MaxValue;
    }
}

public static class Repository
{
    public static string FindRoot(string start)
    {
        for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AFKRaidersOnline.slnx"))
                && Directory.Exists(Path.Combine(directory.FullName, "server")))
                return directory.FullName;
        }
        throw new DirectoryNotFoundException("Run NarratorSpike from within the AFK Raiders Online repository.");
    }

    public static async Task<string> RevisionAsync(string root)
    {
        var start = new System.Diagnostics.ProcessStartInfo("git")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("rev-parse");
        start.ArgumentList.Add("HEAD");
        using var process = System.Diagnostics.Process.Start(start)!;
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"git rev-parse HEAD failed: {error.Trim()}");
        return output.Trim();
    }

    public static string Sha256(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}
