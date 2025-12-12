using AIClient.Abstractions;
using AIClient.Core;
using AIClient.Core.Pricing;
using System.Net.Http.Json;

namespace AIClient.Providers.OpenAI;

public class OpenAIModelDiscovery : IProviderModelDiscovery
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly IPricingProvider? _pricingProvider;

    public string ProviderName => "openai";

    public OpenAIModelDiscovery(HttpClient httpClient, string apiKey, IPricingProvider? pricingProvider = null)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
        _pricingProvider = pricingProvider;
    }

    public async Task<List<ModelInfo>> DiscoverModelsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "https://api.openai.com/v1/models");
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");

            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<OpenAIModelsResponse>(cancellationToken);
            
            if (result?.Data == null)
                return await GetFallbackModelsAsync(cancellationToken);

            var models = new List<ModelInfo>();
            foreach (var m in result.Data)
            {
                var pricing = _pricingProvider != null
                    ? await _pricingProvider.GetPricingAsync("openai", m.Id, cancellationToken)
                    : null;

                models.Add(new ModelInfo
                {
                    Id = m.Id,
                    Provider = "openai",
                    Name = m.Id,
                    CreatedAt = DateTimeOffset.FromUnixTimeSeconds(m.Created).DateTime,
                    OwnedBy = m.OwnedBy,
                    Capabilities = DetermineCapabilities(m.Id),
                    Pricing = pricing,
                    Limits = GetLimits(m.Id),
                    Metadata = new Dictionary<string, object>
                    {
                        ["object"] = m.Object,
                        ["permission"] = m.Permission
                    }
                });
            }

            return models;
        }
        catch
        {
            return await GetFallbackModelsAsync(cancellationToken);
        }
    }

    private async Task<List<ModelInfo>> GetFallbackModelsAsync(CancellationToken cancellationToken)
    {
        // Minimal fallback - just essential models
        var fallbackIds = new[] { "gpt-4o", "gpt-4-turbo", "gpt-3.5-turbo" };
        var models = new List<ModelInfo>();

        foreach (var id in fallbackIds)
        {
            var pricing = _pricingProvider != null
                ? await _pricingProvider.GetPricingAsync("openai", id, cancellationToken)
                : null;

            models.Add(new ModelInfo
            {
                Id = id,
                Provider = "openai",
                Name = id,
                Capabilities = DetermineCapabilities(id),
                Pricing = pricing,
                Limits = GetLimits(id)
            });
        }

        return models;
    }

    private ModelCapabilities DetermineCapabilities(string modelId)
    {
        var id = modelId.ToLower();
        return new ModelCapabilities
        {
            Chat = true,
            Vision = id.Contains("vision") || id.Contains("gpt-4o"),
            Audio = id.Contains("gpt-4o"),
            FunctionCalling = id.Contains("gpt-4") || id.Contains("gpt-3.5"),
            JsonMode = id.Contains("gpt-4") || id.Contains("gpt-3.5"),
            Streaming = true,
            Embedding = id.Contains("embedding")
        };
    }

    private ModelLimits GetLimits(string modelId)
    {
        return modelId.ToLower() switch
        {
            var m when m.Contains("gpt-4o") => new ModelLimits { MaxTokens = 128000, MaxOutputTokens = 16384 },
            var m when m.Contains("gpt-4-turbo") => new ModelLimits { MaxTokens = 128000, MaxOutputTokens = 4096 },
            var m when m.Contains("gpt-4") => new ModelLimits { MaxTokens = 8192, MaxOutputTokens = 4096 },
            var m when m.Contains("gpt-3.5") => new ModelLimits { MaxTokens = 16385, MaxOutputTokens = 4096 },
            _ => new ModelLimits { MaxTokens = 4096 }
        };
    }

    private class OpenAIModelsResponse
    {
        public string Object { get; set; } = string.Empty;
        public List<OpenAIModel> Data { get; set; } = new();
    }

    private class OpenAIModel
    {
        public string Id { get; set; } = string.Empty;
        public string Object { get; set; } = string.Empty;
        public long Created { get; set; }
        public string OwnedBy { get; set; } = string.Empty;
        public List<object> Permission { get; set; } = new();
    }
}
