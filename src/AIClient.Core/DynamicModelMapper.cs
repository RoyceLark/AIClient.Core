namespace AIClient.Core;

using AIClient.Abstractions;
using System.Collections.Concurrent;

/// <summary>
/// Dynamic model mapper that uses model discovery instead of hardcoded mappings
/// </summary>
public class DynamicModelMapper : IModelMapper
{
    private readonly IModelDiscovery _discovery;
    private readonly ConcurrentDictionary<string, Dictionary<string, ModelMapping>> _mappings = new();
    private bool _initialized = false;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    public DynamicModelMapper(IModelDiscovery discovery)
    {
        _discovery = discovery ?? throw new ArgumentNullException(nameof(discovery));
    }

    public async Task<string> MapModelAsync(string genericOrActualModel, string? preferredProvider = null, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        if (_mappings.TryGetValue(genericOrActualModel, out var providerMappings))
        {
            // Try preferred provider first
            if (!string.IsNullOrEmpty(preferredProvider) && providerMappings.TryGetValue(preferredProvider, out var mapping))
            {
                return mapping.ActualModelId;
            }

            // Fall back to first available
            return providerMappings.Values.First().ActualModelId;
        }

        throw new InvalidOperationException($"No mapping found for generic model: {genericOrActualModel}");
    }

  
    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized) return;

        await _initLock.WaitAsync(cancellationToken);
        try
        {
            if (_initialized) return;

            await InitializeMappingsAsync(cancellationToken);
            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task InitializeMappingsAsync(CancellationToken cancellationToken)
    {
        var providers = new[] { "openai", "anthropic", "gemini" };
        var allModels = new Dictionary<string, List<ModelInfo>>();

        // Fetch all models
        foreach (var provider in providers)
        {
            try
            {
                var models = await _discovery.GetAvailableModelsAsync(provider, cancellationToken);
                allModels[provider] = models;
            }
            catch
            {
                allModels[provider] = new List<ModelInfo>();
            }
        }

        // Build "fast" mapping (cheapest models)
        BuildGenericMapping("fast", allModels, models =>
            models.Where(m => m.Capabilities.Chat && m.Pricing != null)
                  .OrderBy(m => m.Pricing!.PromptPricePer1K)
                  .FirstOrDefault());

        // Build "balanced" mapping (mid-tier performance/price)
        BuildGenericMapping("balanced", allModels, models =>
            models.Where(m => m.Capabilities.Chat && m.Pricing != null)
                  .OrderBy(m => m.Pricing!.PromptPricePer1K)
                  .Skip(models.Count / 2)
                  .FirstOrDefault());

        // Build "powerful" mapping (most capable)
        BuildGenericMapping("powerful", allModels, models =>
            models.Where(m => m.Capabilities.Chat)
                  .OrderByDescending(m => m.Limits.MaxTokens)
                  .ThenByDescending(m => m.Capabilities.FunctionCalling ? 1 : 0)
                  .FirstOrDefault());

        // Build "vision" mapping (vision-capable, cheapest)
        BuildGenericMapping("vision", allModels, models =>
            models.Where(m => m.Capabilities.Vision && m.Pricing != null)
                  .OrderBy(m => m.Pricing!.PromptPricePer1K)
                  .FirstOrDefault());

        // Build "audio" mapping (audio-capable, cheapest)
        BuildGenericMapping("audio", allModels, models =>
            models.Where(m => m.Capabilities.Audio && m.Pricing != null)
                  .OrderBy(m => m.Pricing!.PromptPricePer1K)
                  .FirstOrDefault());

        // Build "large-context" mapping (biggest context window)
        BuildGenericMapping("large-context", allModels, models =>
            models.OrderByDescending(m => m.Limits.MaxTokens)
                  .FirstOrDefault());
    }

    private void BuildGenericMapping(
        string genericName,
        Dictionary<string, List<ModelInfo>> allModels,
        Func<List<ModelInfo>, ModelInfo?> selector)
    {
        var providerMappings = new Dictionary<string, ModelMapping>();

        foreach (var (provider, models) in allModels)
        {
            var selected = selector(models);
            if (selected != null)
            {
                providerMappings[provider] = new ModelMapping
                {
                    GenericName = genericName,
                    Provider = provider,
                    ActualModelId = selected.Id,
                    Capabilities = selected.Capabilities
                };
            }
        }

        if (providerMappings.Any())
        {
            _mappings[genericName] = providerMappings;
        }
    }

    public string MapToProvider(string genericModel, string provider)
    {
        if (_mappings.TryGetValue(genericModel, out var providerMappings))
        {
            if (providerMappings.TryGetValue(provider, out var mapping))
            {
                return mapping.ActualModel ?? mapping.ActualModelId;
            }
        }

        // Return as-is if no mapping found
        return genericModel;
    }

    public IEnumerable<ProviderModel> GetEquivalentModels(string genericModel)
    {
        var equivalents = new List<ProviderModel>();

        if (_mappings.TryGetValue(genericModel, out var providerMappings))
        {
            foreach (var (provider, mapping) in providerMappings)
            {
                equivalents.Add(new ProviderModel
                {
                    Provider = provider,
                    Model = mapping.ActualModel ?? mapping.ActualModelId,
                    ModelName = mapping.ActualModel ?? mapping.ActualModelId,
                    Capabilities = mapping.Capabilities
                });
            }
        }

        return equivalents;
    }

    public void RegisterMapping(string genericModel, string provider, string providerModel, ModelCapabilities? capabilities = null)
    {
        if (!_mappings.ContainsKey(genericModel))
        {
            _mappings[genericModel] = new Dictionary<string, ModelMapping>();
        }

        _mappings[genericModel][provider] = new ModelMapping
        {
            GenericName = genericModel,
            Provider = provider,
            ActualModel = providerModel,
            ActualModelId = providerModel,
            Capabilities = capabilities
        };
    }

    public ModelCapabilities? GetCapabilities(string provider, string model)
    {
        // Try to get from discovery service
        try
        {
            var modelInfo = _discovery.GetModelInfoAsync(provider, model).GetAwaiter().GetResult();
            return modelInfo?.Capabilities;
        }
        catch
        {
            return null;
        }
    }
}