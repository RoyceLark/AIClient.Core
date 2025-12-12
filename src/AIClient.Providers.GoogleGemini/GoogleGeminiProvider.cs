using AIClient.Abstractions;
using AIClient.Core;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace AIClient.Providers.GoogleGemini;

public class GoogleGeminiProvider : BaseAIProvider
{
    private readonly HttpClient _httpClient;
    private readonly GeminiConfig _config;

    public override string Name => "gemini";
    public override string ProviderName => "gemini";

    public GoogleGeminiProvider(GeminiConfig config, ILogger<GoogleGeminiProvider>? logger = null)
        : base(logger)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(config.BaseUrl ?? "https://generativelanguage.googleapis.com/v1"),
            Timeout = TimeSpan.FromSeconds(60)
        };
    }

    public override async Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var supportedPrefixes = new[] { "gemini-" };
        if (!supportedPrefixes.Any(p => request.Model.StartsWith(p)))
        {
            throw new NotSupportedException($"Model {request.Model} is not supported by Gemini provider");
        }

        var url = $"/models/{request.Model}:generateContent?key={_config.ApiKey}";

        var payload = new
        {
            contents = request.Messages.Select(m => new
            {
                role = m.Role == "assistant" ? "model" : "user",
                parts = new[] { new { text = m.Content } }
            }),
            generationConfig = new
            {
                temperature = request.Temperature,
                maxOutputTokens = request.MaxTokens,
                topP = request.TopP
            }
        };

        var response = await _httpClient.PostAsJsonAsync(url, payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken);

        string content = "";
        string? finishReason = null;

        if (result != null && result.RootElement.TryGetProperty("candidates", out var candidates))
        {
            var candidate = candidates[0];

            if (candidate.TryGetProperty("content", out var contentProp) &&
                contentProp.TryGetProperty("parts", out var parts))
            {
                content = parts[0].GetProperty("text").GetString() ?? "";
            }

            if (candidate.TryGetProperty("finishReason", out var reason))
            {
                finishReason = reason.GetString();
            }
        }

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
        var url = $"/models/{request.Model}:streamGenerateContent?key={_config.ApiKey}";

        var payload = new
        {
            contents = request.Messages.Select(m => new
            {
                role = m.Role == "assistant" ? "model" : "user",
                parts = new[] { new { text = m.Content } }
            })
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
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
            if (string.IsNullOrWhiteSpace(line)) continue;

            ChatDelta? delta = null;

            try
            {
                var doc = JsonDocument.Parse(line);
                if (doc.RootElement.TryGetProperty("candidates", out var candidates))
                {
                    var candidate = candidates[0];

                    if (candidate.TryGetProperty("content", out var content) &&
                        content.TryGetProperty("parts", out var parts))
                    {
                        var text = parts[0].GetProperty("text").GetString();

                        delta = new ChatDelta
                        {
                            Content = text ?? "",
                            Role = null
                        };
                    }
                }
            }
            catch
            {
                // Skip malformed JSON
            }

            if (delta != null)
            {
                yield return delta;
            }
        }
    }

    public override Task<EmbeddingResponse> GetEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Gemini does not support embeddings via this provider");
    }

    public override bool SupportsModel(string model)
    {
        return model.StartsWith("gemini-");
    }
}