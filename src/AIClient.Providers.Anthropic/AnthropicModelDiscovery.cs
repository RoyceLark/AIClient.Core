using AIClient.Abstractions;
using AIClient.Core;
using AIClient.Core.Pricing;

namespace AIClient.Providers.Anthropic;

public class AnthropicModelDiscovery : IProviderModelDiscovery
{
    private readonly IPricingProvider? _pricingProvider;

    public string ProviderName => "anthropic";

    public AnthropicModelDiscovery(IPricingProvider? pricingProvider = null)
    {
        _pricingProvider = pricingProvider;
    }

    public async Task<List<ModelInfo>> DiscoverModelsAsync(CancellationToken cancellationToken = default)
    {
        var modelIds = new[]
        {
            "claude-3-5-sonnet-20241022",
            "claude-3-opus-20240229",
            "claude-3-haiku-20240307"
        };

        var models = new List<ModelInfo>();

        foreach (var id in modelIds)
        {
            var pricing = _pricingProvider != null
                ? await _pricingProvider.GetPricingAsync("anthropic", id, cancellationToken)
                : null;

            models.Add(new ModelInfo
            {
                Id = id,
                Provider = "anthropic",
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
        "claude-3-5-sonnet-20241022" => "Claude 3.5 Sonnet",
        "claude-3-opus-20240229" => "Claude 3 Opus",
        "claude-3-haiku-20240307" => "Claude 3 Haiku",
        _ => id
    };

    private string GetDescription(string id) => id switch
    {
        "claude-3-5-sonnet-20241022" => "Most intelligent model",
        "claude-3-opus-20240229" => "Most powerful model",
        "claude-3-haiku-20240307" => "Fastest model",
        _ => string.Empty
    };

    private ModelCapabilities GetCapabilities(string id)
    {
        return new ModelCapabilities
        {
            Chat = true,
            Vision = true,
            FunctionCalling = !id.Contains("haiku"),
            JsonMode = !id.Contains("haiku"),
            Streaming = true
        };
    }

    private ModelLimits GetLimits(string id)
    {
        return new ModelLimits
        {
            MaxTokens = 200000,
            MaxOutputTokens = id.Contains("sonnet") ? 8192 : 4096
        };
    }
}
