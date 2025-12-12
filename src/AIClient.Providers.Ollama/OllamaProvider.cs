using AIClient.Abstractions;
using AIClient.Core;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace AIClient.Providers.Ollama;

public class OllamaProvider : BaseAIProvider
{
    private readonly HttpClient _httpClient;
    private readonly OllamaConfig _config;

    public override string Name => "ollama";
    public override string ProviderName => "ollama";

    public OllamaProvider(OllamaConfig config, ILogger<OllamaProvider>? logger = null)
        : base(logger)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(config.BaseUrl),
            Timeout = config.Timeout ?? TimeSpan.FromMinutes(5)
        };
    }

    public override async Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            model = request.Model,
            messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }),
            options = new
            {
                temperature = request.Temperature,
                num_predict = request.MaxTokens
            },
            stream = false
        };

        var response = await _httpClient.PostAsJsonAsync("/api/chat", payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken);

        string content = "";
        string? finishReason = null;

        if (result != null && result.RootElement.TryGetProperty("message", out var message))
        {
            content = message.GetProperty("content").GetString() ?? "";
        }

        if (result != null && result.RootElement.TryGetProperty("done", out var done) && done.GetBoolean())
        {
            finishReason = "stop";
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
        var payload = new
        {
            model = request.Model,
            messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }),
            stream = true
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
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
                if (doc.RootElement.TryGetProperty("message", out var message) &&
                    message.TryGetProperty("content", out var content))
                {
                    delta = new ChatDelta
                    {
                        Content = content.GetString() ?? "",
                        Role = null
                    };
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
        throw new NotSupportedException("Ollama embeddings not yet implemented");
    }

    public override bool SupportsModel(string model)
    {
        // Ollama supports any model installed locally
        return true;
    }
}