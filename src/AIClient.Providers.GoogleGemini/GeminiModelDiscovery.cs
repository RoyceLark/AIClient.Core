using AIClient.Abstractions;
using AIClient.Core;
using AIClient.Core.Pricing;

namespace AIClient.Providers.GoogleGemini;

public class GeminiModelDiscovery : IProviderModelDiscovery
{
    private readonly IPricingProvider? _pricingProvider;

    public string ProviderName => "gemini";

    public GeminiModelDiscovery(IPricingProvider? pricingProvider = null)
    {
        _pricingProvider = pricingProvider;
    }

    public async Task<List<ModelInfo>> DiscoverModelsAsync(CancellationToken cancellationToken = default)
    {
        var modelIds = new[] { "gemini-1.5-pro", "gemini-1.5-flash", "gemini-pro" };
        var models = new List<ModelInfo>();

        foreach (var id in modelIds)
        {
            var pricing = _pricingProvider != null
                ? await _pricingProvider.GetPricingAsync("gemini", id, cancellationToken)
                : null;

            models.Add(new ModelInfo
            {
                Id = id,
                Provider = "gemini",
                Name = GetDisplayName(id),
                Description = GetDescription(id),
                Capabilities = GetCapabilities(id),
                Pricing = pricing,
                Limits = GetLimits(id)
            });
        }

        return models;
    }

    private string GetDisplayName(string id) => id switch
    {
        "gemini-1.5-pro" => "Gemini 1.5 Pro",
        "gemini-1.5-flash" => "Gemini 1.5 Flash",
        "gemini-pro" => "Gemini Pro",
        _ => id
    };

    private string GetDescription(string id) => id switch
    {
        "gemini-1.5-pro" => "Most capable model with 2M context",
        "gemini-1.5-flash" => "Fast and efficient",
        "gemini-pro" => "Balanced performance",
        _ => string.Empty
    };

    private ModelCapabilities GetCapabilities(string id)
    {
        return id switch
        {
            "gemini-1.5-pro" => new ModelCapabilities
            {
                Chat = true,
                Vision = true,
                Audio = true,
                Video = true,
                FunctionCalling = true,
                JsonMode = true,
                Streaming = true
            },
            "gemini-1.5-flash" => new ModelCapabilities
            {
                Chat = true,
                Vision = true,
                Audio = true,
                Video = true,
                FunctionCalling = true,
                Streaming = true
            },
            _ => new ModelCapabilities
            {
                Chat = true,
                FunctionCalling = true,
                Streaming = true
            }
        };
    }

    private ModelLimits GetLimits(string id) => id switch
    {
        "gemini-1.5-pro" => new ModelLimits { MaxTokens = 2097152, MaxOutputTokens = 8192 },
        "gemini-1.5-flash" => new ModelLimits { MaxTokens = 1048576, MaxOutputTokens = 8192 },
        _ => new ModelLimits { MaxTokens = 32768, MaxOutputTokens = 8192 }
    };
}
