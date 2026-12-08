using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace NarratorSpike;

public interface IModelClient : IAsyncDisposable
{
    string ModelId { get; }
    string Deployment { get; }
    bool Hosted { get; }
    Task<ModelGeneration> GenerateAsync(string system, string user, int timeoutSeconds, int maxOutputTokens);
}

public sealed class HostedModelClient : IModelClient
{
    private readonly HttpClient http = new();
    private readonly Uri completionUri;
    private readonly ModelConfig config;
    private readonly AzureCliToken token;

    public HostedModelClient(string endpoint, ModelConfig config, AzureCliToken token)
    {
        this.config = config;
        this.token = token;
        var normalized = endpoint.TrimEnd('/');
        completionUri = normalized.EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase)
            ? new Uri($"{normalized}/chat/completions")
            : new Uri($"{normalized}/openai/v1/chat/completions");
        ModelId = config.Id;
        Deployment = config.Deployment;
    }

    public string ModelId { get; }
    public string Deployment { get; }
    public bool Hosted => true;

    public async Task<ModelGeneration> GenerateAsync(
        string system,
        string user,
        int timeoutSeconds,
        int maxOutputTokens)
    {
        var started = Stopwatch.StartNew();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        try
        {
            var payload = new Dictionary<string, object?>
            {
                ["model"] = Deployment,
                ["messages"] = new object[]
                {
                    new { role = "system", content = system },
                    new { role = "user", content = user }
                },
                ["max_completion_tokens"] = maxOutputTokens
            };
            if (config.Reasoning)
                payload["reasoning_effort"] = "low";

            using var request = new HttpRequestMessage(HttpMethod.Post, completionUri)
            {
                Content = new StringContent(JsonFiles.WriteJson(payload), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await token.GetAsync(timeout.Token));
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, timeout.Token);
            var raw = await response.Content.ReadAsStringAsync(timeout.Token);
            started.Stop();
            if (!response.IsSuccessStatusCode)
                return new("[NO OUTPUT]", 0, 0, started.ElapsedMilliseconds, (int)response.StatusCode,
                    SafeProviderError(response.StatusCode, raw));

            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;
            var text = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
            var usage = root.GetProperty("usage");
            var input = ReadLong(usage, "prompt_tokens") ?? ReadLong(usage, "input_tokens") ?? 0;
            var output = ReadLong(usage, "completion_tokens") ?? ReadLong(usage, "output_tokens") ?? 0;
            return new(text.Trim(), input, output, started.ElapsedMilliseconds, 200, null);
        }
        catch (OperationCanceledException)
        {
            started.Stop();
            return new("[NO OUTPUT]", 0, 0, started.ElapsedMilliseconds, 408, "Timeout");
        }
        catch (Exception exception)
        {
            started.Stop();
            return new("[NO OUTPUT]", 0, 0, started.ElapsedMilliseconds, 0,
                $"ClientError:{exception.GetType().Name}");
        }
    }

    private static long? ReadLong(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.TryGetInt64(out var number) ? number : null;

    private static string SafeProviderError(System.Net.HttpStatusCode status, string raw)
    {
        try
        {
            using var document = JsonDocument.Parse(raw);
            if (document.RootElement.TryGetProperty("error", out var error)
                && error.TryGetProperty("code", out var code))
                return $"ProviderError:{status}:{code.GetRawText().Trim('"')}";
        }
        catch (JsonException)
        {
            return $"ProviderError:{status}:NonJsonResponse";
        }
        return $"ProviderError:{status}";
    }

    public ValueTask DisposeAsync()
    {
        http.Dispose();
        return ValueTask.CompletedTask;
    }
}

public sealed class AzureCliToken
{
    private readonly string tokenResource;
    private readonly SemaphoreSlim gate = new(1, 1);
    private string? token;
    private DateTimeOffset expiresAt = DateTimeOffset.MinValue;

    public AzureCliToken(string tokenResource) => this.tokenResource = tokenResource;

    public async Task<string> GetAsync(CancellationToken cancellationToken)
    {
        if (token is not null && expiresAt > DateTimeOffset.UtcNow.AddMinutes(5)) return token;
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (token is not null && expiresAt > DateTimeOffset.UtcNow.AddMinutes(5)) return token;
            var startInfo = new ProcessStartInfo("az")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("account");
            startInfo.ArgumentList.Add("get-access-token");
            startInfo.ArgumentList.Add("--resource");
            startInfo.ArgumentList.Add(tokenResource);
            startInfo.ArgumentList.Add("--query");
            startInfo.ArgumentList.Add("{accessToken:accessToken,expiresOn:expires_on}");
            startInfo.ArgumentList.Add("--output");
            startInfo.ArgumentList.Add("json");
            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Azure CLI did not start.");
            var standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var standardError = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"az account get-access-token failed: {(await standardError).Trim()}");
            var output = await standardOutput;
            using var document = JsonDocument.Parse(output);
            token = document.RootElement.GetProperty("accessToken").GetString()
                ?? throw new InvalidOperationException("Azure CLI returned an empty access token.");
            expiresAt = document.RootElement.TryGetProperty("expiresOn", out var expires)
                && DateTimeOffset.TryParse(expires.GetString(), out var value)
                    ? value
                    : DateTimeOffset.UtcNow.AddMinutes(50);
            return token;
        }
        finally
        {
            gate.Release();
        }
    }
}

public sealed class Phi35Client : IModelClient, IAsyncDisposable
{
    private readonly Model model;
    private readonly Tokenizer tokenizer;
    private readonly SemaphoreSlim gate = new(1, 1);

    public Phi35Client(string modelPath)
    {
        if (!Directory.Exists(modelPath))
            throw new DirectoryNotFoundException($"Phi-3.5 model directory not found: {modelPath}");
        model = new Model(modelPath);
        tokenizer = new Tokenizer(model);
        ModelId = "Phi-3.5-mini-instruct-local";
        Deployment = modelPath;
    }

    public string ModelId { get; }
    public string Deployment { get; }
    public bool Hosted => false;

    public async Task<ModelGeneration> GenerateAsync(
        string system,
        string user,
        int timeoutSeconds,
        int maxOutputTokens)
    {
        var started = Stopwatch.StartNew();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        try
        {
            var prompt = $"<|system|>\n{system}<|end|>\n<|user|>\n{user}<|end|>\n<|assistant|>\n";
            using var input = tokenizer.Encode(prompt);
            var promptTokens = input[0].Length;
            await gate.WaitAsync(timeout.Token);
            try
            {
                var output = await Task.Run(() => Generate(promptTokens, input, maxOutputTokens, timeout.Token), CancellationToken.None);
                started.Stop();
                return new(output.Text.Trim(), promptTokens, output.TokenCount, started.ElapsedMilliseconds, 200, null);
            }
            finally
            {
                gate.Release();
            }
        }
        catch (OperationCanceledException)
        {
            started.Stop();
            return new("[NO OUTPUT]", 0, 0, started.ElapsedMilliseconds, 408, "Timeout");
        }
        catch (Exception exception)
        {
            started.Stop();
            return new("[NO OUTPUT]", 0, 0, started.ElapsedMilliseconds, 0,
                $"LocalModelError:{exception.GetType().Name}");
        }
    }

    private (string Text, long TokenCount) Generate(
        long promptTokens,
        Sequences input,
        int maxOutputTokens,
        CancellationToken cancellationToken)
    {
        using var parameters = new GeneratorParams(model);
        parameters.SetSearchOption("max_length", promptTokens + maxOutputTokens);
        parameters.SetSearchOption("do_sample", false);
        using var generator = new Generator(model, parameters);
        Exception? terminationFailure = null;
        using var termination = cancellationToken.Register(() =>
        {
            try { generator.SetRuntimeOption("terminate_session", "1"); }
            catch (Exception exception) { terminationFailure = exception; }
        });
        try
        {
            generator.AppendTokenSequences(input);
            var output = "";
            long count = 0;
            while (!generator.IsDone())
            {
                cancellationToken.ThrowIfCancellationRequested();
                generator.GenerateNextToken();
                var sequence = generator.GetSequence(0);
                count = sequence.Length - promptTokens;
                output = tokenizer.Decode(sequence[(int)promptTokens..].ToArray());
                if (EndsSentence(output)) break;
            }
            return (output, count);
        }
        catch (OperationCanceledException exception) when (terminationFailure is not null)
        {
            throw new InvalidOperationException("Phi cancellation could not terminate the native session.",
                new AggregateException(exception, terminationFailure));
        }
    }

    private static bool EndsSentence(string text)
    {
        var trimmed = text.TrimEnd();
        return trimmed.Contains("<|end|>", StringComparison.Ordinal)
            || (trimmed.Length > 8 && trimmed[^1] is '.' or '!' or '?');
    }

    public ValueTask DisposeAsync()
    {
        tokenizer.Dispose();
        model.Dispose();
        gate.Dispose();
        return ValueTask.CompletedTask;
    }
}

public sealed class TemplateClient : IModelClient
{
    public TemplateClient(FactPacket packet) => this.packet = packet;
    private readonly FactPacket packet;
    public string ModelId => "authored-template";
    public string Deployment => "offline-catalog-template";
    public bool Hosted => false;
    public Task<ModelGeneration> GenerateAsync(string system, string user, int timeoutSeconds, int maxOutputTokens) =>
        Task.FromResult(new ModelGeneration(packet.TemplateProse, 0, 0, 0, 200, null));
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
