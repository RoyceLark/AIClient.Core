using AIClient.Abstractions;
using AIClient.Core;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace AIClient.Providers.OpenAI;

public class OpenAIProvider : BaseAIProvider
{
    private const string DefaultBaseUrl = "https://api.openai.com/v1";
    private readonly HttpClient _httpClient;
    public readonly OpenAIConfig Config;

    public override string Name => "openai";
    public override string ProviderName => "openai";

    public OpenAIProvider(OpenAIConfig config, ILogger<OpenAIProvider>? logger = null)
        : base(logger)
    {
        Config = config ?? throw new ArgumentNullException(nameof(config));
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(config.BaseUrl ?? DefaultBaseUrl),
            Timeout = config.Timeout ?? TimeSpan.FromSeconds(60)
        };
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {config.ApiKey}");
        if (!string.IsNullOrEmpty(config.Organization))
        {
            _httpClient.DefaultRequestHeaders.Add("OpenAI-Organization", config.Organization);
        }
    }

    public override async Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            model = request.Model,
            messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }),
            temperature = request.Temperature,
            max_tokens = request.MaxTokens,
            top_p = request.TopP,
            stop = request.StopSequences
        };

        var response = await _httpClient.PostAsJsonAsync("/chat/completions", payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken);
        var choice = result?.RootElement.GetProperty("choices")[0];
        var content = choice?.GetProperty("message").GetProperty("content").GetString() ?? "";
        var finishReason = choice?.TryGetProperty("finish_reason", out var reason) == true
            ? reason.GetString()
            : "stop";

        return new ChatResponse
        {
            Content = content,
            Model = request.Model,
            Provider = Name,
            FinishReason = finishReason ?? "stop"
        };
    }

    public override Task<ChatResponse> ChatCompletionAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        return ChatAsync(request, cancellationToken);
    }

    public override async IAsyncEnumerable<ChatDelta> StreamChatAsync(
        ChatRequest request,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            model = request.Model,
            messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }),
            temperature = request.Temperature,
            max_tokens = request.MaxTokens,
            stream = true
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/chat/completions")
        {
            Content = JsonContent.Create(payload)
        };

        var response = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: ")) continue;
            if (line.Contains("[DONE]")) break;

            var json = line.Substring(6);
            var doc = JsonDocument.Parse(json);
            var delta = doc.RootElement.GetProperty("choices")[0].GetProperty("delta");

            if (delta.TryGetProperty("content", out var content))
            {
                yield return new ChatDelta
                {
                    Content = content.GetString() ?? "",
                    Role = delta.TryGetProperty("role", out var role) ? role.GetString() : null
                };
            }
        }
    }

    public override async Task<EmbeddingResponse> GetEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            model = request.Model,
            input = request.Input
        };

        var response = await _httpClient.PostAsJsonAsync("/embeddings", payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken);

        var embeddings = new List<Embedding>();

        if (result != null && result.RootElement.TryGetProperty("data", out var data))
        {
            foreach (var item in data.EnumerateArray())
            {
                var vector = item.GetProperty("embedding")
                                .EnumerateArray()
                                .Select(e => (float)e.GetDouble())
                                .ToArray();

                embeddings.Add(new Embedding
                {
                    Vector = vector,
                    Index = item.GetProperty("index").GetInt32()
                });
            }
        }

        return new EmbeddingResponse
        {
            Embeddings = embeddings,
            Model = request.Model,
            Provider = Name
        };
    }

    public override bool SupportsModel(string model)
    {
        return model.StartsWith("gpt-") || model.StartsWith("o1-") || model.StartsWith("text-embedding-");
    }
}