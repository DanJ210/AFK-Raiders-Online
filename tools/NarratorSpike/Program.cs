using NarratorSpike;

var root = Repository.FindRoot(Directory.GetCurrentDirectory());
var content = new ContentFacts(root);
var blind = PacketFactory.BuildBlind(content);
var sequence = PacketFactory.BuildSequence(content);
var tonePath = Path.Combine(root, @"docs\lore\content-guidelines\TONE_VOICE.md");
var legalPath = Path.Combine(root, @"docs\lore\content-guidelines\LEGAL_GUARDRAILS.md");
var tone = File.ReadAllText(tonePath);
var legal = File.ReadAllText(legalPath);

if (args.Contains("--self-test", StringComparer.Ordinal))
{
    await SelfTestAsync();
    return;
}

var configPath = Argument("--config") ??
    Path.Combine(root, @"tools\NarratorSpike\narrator-spike.local.json");
if (!File.Exists(configPath))
{
    Console.Error.WriteLine($"Missing configuration: {configPath}");
    Console.Error.WriteLine("Copy narrator-spike.example.json to narrator-spike.local.json and complete the local values.");
    Environment.ExitCode = 2;
    return;
}
var config = JsonFiles.Load(configPath);
ValidateModelList(config);
if (args.Contains("--estimate", StringComparer.Ordinal))
{
    Estimate(config, blind.Count + sequence.Count);
    return;
}
if (string.IsNullOrWhiteSpace(config.FoundryEndpoint))
    throw new InvalidOperationException("FoundryEndpoint is required for a real run.");
if (string.IsNullOrWhiteSpace(config.Phi35ModelPath))
    throw new InvalidOperationException("Phi35ModelPath is required so the local control row is real, not skipped.");

var clients = new List<IModelClient>();
var token = new AzureCliToken(config.TokenResource);
foreach (var model in config.Models)
    clients.Add(new HostedModelClient(config.FoundryEndpoint, model, token));
clients.Add(new Phi35Client(config.Phi35ModelPath));
var rows = new List<ReviewRow>();
try
{
    foreach (var client in clients)
    {
        foreach (var item in blind)
        {
            rows.Add(await RunCaseAsync(
                client,
                item,
                previousOutputs: [],
                maxOutput: item.Packet.Id is "N19" or "N20" ? 320 : 96));
        }

        var priorSequence = new List<string>();
        foreach (var item in sequence)
        {
            rows.Add(await RunCaseAsync(client, item, priorSequence, maxOutput: 96));
            if (rows[^1].Generation.FailureReason is null) priorSequence.Add(rows[^1].Output);
        }
    }

    foreach (var item in blind.Concat(sequence))
        rows.Add(await RunCaseAsync(new TemplateClient(item.Packet), item, [], 96));

    var output = Argument("--output");
    var outputDirectory = string.IsNullOrWhiteSpace(output)
        ? Path.Combine(root, config.OutputDirectory)
        : Path.GetFullPath(output);
    OutputWriter.Write(
        outputDirectory,
        config.ShuffleSeed,
        config.Models,
        rows,
        blind,
        sequence,
        content,
        Repository.Sha256(tone),
        Repository.Sha256(legal),
        await Repository.RevisionAsync(root));
    Console.WriteLine($"Wrote blinded review and sealed key to {outputDirectory}");
}
finally
{
    foreach (var client in clients) await client.DisposeAsync();
}

async Task<ReviewRow> RunCaseAsync(
    IModelClient client,
    PacketCase item,
    IReadOnlyList<string> previousOutputs,
    int maxOutput)
{
    var (system, user) = PromptBuilder.Build(item.Packet, tone, legal, previousOutputs);
    var modelConfig = config.Models.FirstOrDefault(model => model.Id == client.ModelId);
    var timeout = modelConfig?.TimeoutSeconds ?? config.DefaultTimeoutSeconds;
    var outputLimit = Math.Min(maxOutput, modelConfig?.MaxOutputTokens ?? maxOutput);
    var first = await client.GenerateAsync(system, user, timeout, outputLimit);
    var validation = OutputValidator.Validate(first.Text, item.Packet, content, previousOutputs);
    var attempt = 1;
    var retryReason = (string?)null;
    if (validation.Failures.Any(failure => failure.StartsWith("Similarity:", StringComparison.Ordinal)))
    {
        retryReason = "Similarity";
        var retryUser = user + "\nThe first draft repeated a blocked opening or exact prior line. Regenerate once with a different opening.";
        var second = await client.GenerateAsync(system, retryUser, timeout, outputLimit);
        var retryValidation = OutputValidator.Validate(second.Text, item.Packet, content, previousOutputs);
        attempt = 2;
        first = second with
        {
            InputTokens = first.InputTokens + second.InputTokens,
            OutputTokens = first.OutputTokens + second.OutputTokens,
            LatencyMilliseconds = first.LatencyMilliseconds + second.LatencyMilliseconds
        };
        validation = retryValidation;
    }
    Console.WriteLine($"{client.ModelId} {item.CaseId} attempt={attempt} valid={validation.Pass} latency={first.LatencyMilliseconds}ms");
    return new ReviewRow(
        item.RunKind, item.CaseId, item.Packet.Id, item.Packet.Moment, string.Empty,
        client.ModelId, client.Deployment, client.Hosted, user, first.Text, first, validation, attempt, retryReason);
}

string? Argument(string name)
{
    var index = Array.IndexOf(args, name);
    if (index < 0) return null;
    if (index + 1 >= args.Length) throw new ArgumentException($"{name} requires a value.");
    return args[index + 1];
}

async Task SelfTestAsync()
{
    if (blind.Count != 23) throw new InvalidOperationException($"Expected 23 blind cases for N01-N20, found {blind.Count}.");
    if (sequence.Count != 20) throw new InvalidOperationException($"Expected 20 sequence cases, found {sequence.Count}.");
    var collision = blind.Single(item => item.CaseId == "N18");
    if (collision.Packet.BlockedOpenings.Count != 20)
        throw new InvalidOperationException("N18 must carry exactly 20 prior opening shapes.");
    var all = blind.Concat(sequence).ToArray();
    var failures = new List<string>();
    foreach (var item in all)
    {
        var validation = OutputValidator.Validate(item.Packet.TemplateProse, item.Packet, content, []);
        if (!validation.Pass)
            failures.Add($"{item.CaseId}: {string.Join(", ", validation.Failures)}");
    }
    if (failures.Count > 0)
        throw new InvalidOperationException("Template self-test failed:\n" + string.Join('\n', failures));
    var (system, user) = PromptBuilder.Build(sequence[0].Packet, tone, legal, []);
    if (!system.Contains("# Tone Voice", StringComparison.Ordinal)
        || !system.Contains("# Legal Guardrails", StringComparison.Ordinal))
        throw new InvalidOperationException("Prompt did not load the required guide content.");
    if (user.Contains(sequence[0].Packet.TemplateProse, StringComparison.Ordinal)
        || user.Contains("templateProse", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("The model prompt leaked the authored control prose.");

    var syntheticConfig = new[]
    {
        new ModelConfig("gpt-4.1-nano", "narrator-gpt-4-1-nano", "normal", .10m, .40m, 320, 8),
        new ModelConfig("gpt-4.1-mini", "narrator-gpt-4-1-mini", "mini", .40m, 1.60m, 320, 8),
        new ModelConfig("gpt-4.1", "narrator-gpt-4-1", "quality", 2m, 8m, 320, 30),
        new ModelConfig("gpt-5.4-nano", "narrator-gpt-5-4-nano", "current-normal", .20m, 1.25m, 320, 15, true),
        new ModelConfig("gpt-5.4-mini", "narrator-gpt-5-4-mini", "current-mini", .75m, 4.50m, 320, 15, true),
        new ModelConfig("gpt-5.4", "narrator-gpt-5-4", "current-quality", 2.50m, 15m, 320, 30, true)
    };
    var syntheticRows = new List<ReviewRow>();
    foreach (var item in all)
    {
        foreach (var model in syntheticConfig)
            syntheticRows.Add(SyntheticRow(item, model.Id, model.Deployment, true));
        syntheticRows.Add(SyntheticRow(item, "Phi-3.5-mini-instruct-local", "local-phi35", false));
        syntheticRows.Add(SyntheticRow(item, "authored-template", "offline-catalog-template", false));
    }
    var testOutput = Path.Combine(Path.GetTempPath(), $"afk-narrator-spike-{Guid.NewGuid():N}");
    try
    {
        OutputWriter.Write(
            testOutput, 20261208, syntheticConfig, syntheticRows, blind, sequence, content,
            Repository.Sha256(tone), Repository.Sha256(legal), "self-test");
        var blindReview = File.ReadAllText(Path.Combine(testOutput, "blind-review.md"));
        if (syntheticConfig.Any(model => blindReview.Contains(model.Id, StringComparison.Ordinal)))
            throw new InvalidOperationException("Blind review leaked a model identifier.");
        foreach (var required in new[]
        {
            "blind-review.md", "blind-review.csv", "sequence-review.md", "sequence-review.csv",
            "metrics-blinded.md", "sealed-key.json", "fact-packets.json"
        })
        {
            if (!File.Exists(Path.Combine(testOutput, required)))
                throw new InvalidOperationException($"Self-test output is missing {required}.");
        }
    }
    finally
    {
        Directory.Delete(testOutput, recursive: true);
    }
    Console.WriteLine($"NARRATOR-SPIKE self-test passed: {blind.Count} blind cases, {sequence.Count} sequence cases, catalog {content.LootContentVersion}.");
    Console.WriteLine($"Tone guide SHA-256: {Repository.Sha256(tone)}");
    Console.WriteLine($"Legal guide SHA-256: {Repository.Sha256(legal)}");
    await Task.CompletedTask;

    ReviewRow SyntheticRow(PacketCase item, string model, string deployment, bool hosted)
    {
        var validation = OutputValidator.Validate(item.Packet.TemplateProse, item.Packet, content, []);
        return new(
            item.RunKind, item.CaseId, item.Packet.Id, item.Packet.Moment, string.Empty,
            model, deployment, hosted, "synthetic self-test prompt", item.Packet.TemplateProse,
            new(item.Packet.TemplateProse, 1800, 70, 1000, 200, null), validation, 1, null);
    }
}

static void ValidateModelList(SpikeConfig config)
{
    var expected = new HashSet<string>(["gpt-4.1-nano", "gpt-4.1-mini", "gpt-4.1",
        "gpt-5.4-nano", "gpt-5.4-mini", "gpt-5.4"], StringComparer.Ordinal);
    var actual = config.Models.Select(model => model.Id).ToHashSet(StringComparer.Ordinal);
    if (!expected.SetEquals(actual))
        throw new InvalidOperationException("Models must explicitly contain all six approved hosted candidates.");
}

static void Estimate(SpikeConfig config, int callsPerModel)
{
    Console.WriteLine($"Estimate for {callsPerModel} requests per hosted model ({config.ExpectedAverageInputTokens} input + {config.ExpectedAverageOutputTokens} output tokens):");
    decimal total = 0;
    foreach (var model in config.Models)
    {
        var cost = callsPerModel * (
            config.ExpectedAverageInputTokens / 1_000_000m * model.InputUsdPerMillion
            + config.ExpectedAverageOutputTokens / 1_000_000m * model.OutputUsdPerMillion);
        total += cost;
        Console.WriteLine($"{model.Id,-15} ${cost:0.0000}");
    }
    Console.WriteLine($"Total hosted estimate ${total:0.0000} plus local Phi/CPU and Azure taxes/networking ($0 model usage).");
}
