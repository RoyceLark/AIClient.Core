using AIClient.Abstractions;
using AIClient.Core;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace AIClient.Providers.Anthropic;

public class AnthropicProvider : BaseAIProvider
{
    private const string DefaultBaseUrl = "https://api.anthropic.com/v1";
    private readonly HttpClient _httpClient;
    private readonly AnthropicConfig _config;

    public override string Name => "anthropic";
    public override string ProviderName => "anthropic";

    public AnthropicProvider(AnthropicConfig config, ILogger<AnthropicProvider>? logger = null)
        : base(logger)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(config.BaseUrl ?? DefaultBaseUrl),
            Timeout = TimeSpan.FromSeconds(60)
        };
        _httpClient.DefaultRequestHeaders.Add("x-api-key", config.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", config.ApiVersion ?? "2023-06-01");
    }

    public override async Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var supportedPrefixes = new[] { "claude-" };
        if (!supportedPrefixes.Any(p => request.Model.StartsWith(p)))
        {
            throw new NotSupportedException($"Model {request.Model} is not supported by Anthropic provider");
        }

        var payload = new
        {
            model = request.Model,
            messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }),
            max_tokens = request.MaxTokens ?? 4096,
            temperature = request.Temperature,
            top_p = request.TopP,
            stop_sequences = request.StopSequences
        };

        var response = await _httpClient.PostAsJsonAsync("/messages", payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken);
        var content = result?.RootElement.GetProperty("content")[0].GetProperty("text").GetString() ?? "";
        return new ChatResponse
        {
            Content = content,
            Model = request.Model,
            Provider = Name,
            FinishReason = "stop"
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
            max_tokens = request.MaxTokens ?? 4096,
            stream = true
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/messages")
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

            var json = line.Substring(6);
            if (json == "[DONE]") break;

            var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("delta", out var delta) &&
                delta.TryGetProperty("text", out var text))
            {
                yield return new ChatDelta
                {
                    Content = text.GetString() ?? "",
                    Role = null
                };
            }
        }
    }

    public override Task<EmbeddingResponse> GetEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Anthropic does not support embeddings");
    }

    public override bool SupportsModel(string model)
    {
        return model.StartsWith("claude-");
    }
}