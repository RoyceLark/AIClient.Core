using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

public class ModelDiscoveryService : IModelDiscovery
{
    private readonly ConcurrentDictionary<string, CachedModels> _modelCache = new();
    private readonly ModelDiscoveryOptions _options;
    private readonly Dictionary<string, IProviderModelDiscovery> _providerDiscoverers;

    public ModelDiscoveryService(
        ModelDiscoveryOptions options,
        IEnumerable<IProviderModelDiscovery> discoverers)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _providerDiscoverers = discoverers?.ToDictionary(d => d.ProviderName) ?? new();
    }

    public async Task<List<ModelInfo>> GetAvailableModelsAsync(string provider, CancellationToken cancellationToken = default)
    {
        // Check cache first
        if (_modelCache.TryGetValue(provider, out var cached))
        {
            if (DateTime.UtcNow - cached.LastUpdated < _options.CacheDuration)
            {
                return cached.Models;
            }
        }

        // Fetch from provider
        await RefreshModelsAsync(provider, cancellationToken);
        return GetCachedModels(provider);
    }

    public async Task<ModelInfo?> GetModelInfoAsync(string provider, string modelId, CancellationToken cancellationToken = default)
    {
        var models = await GetAvailableModelsAsync(provider, cancellationToken);
        return models.FirstOrDefault(m => m.Id == modelId);
    }

    public async Task RefreshModelsAsync(string provider, CancellationToken cancellationToken = default)
    {
        if (!_providerDiscoverers.TryGetValue(provider, out var discoverer))
        {
            throw new InvalidOperationException($"No model discoverer for provider: {provider}");
        }

        var models = await discoverer.DiscoverModelsAsync(cancellationToken);

        // Filter deprecated if needed
        if (!_options.IncludeDeprecated)
        {
            models = models.Where(m => !m.IsDeprecated).ToList();
        }

        _modelCache[provider] = new CachedModels
        {
            Models = models,
            LastUpdated = DateTime.UtcNow
        };
    }

    public List<ModelInfo> GetCachedModels(string provider)
    {
        if (_modelCache.TryGetValue(provider, out var cached))
        {
            return cached.Models;
        }
        return new List<ModelInfo>();
    }

    private class CachedModels
    {
        public List<ModelInfo> Models { get; init; } = new();
        public DateTime LastUpdated { get; init; }
    }
}

/// <summary>
/// Provider-specific model discovery
/// </summary>
public interface IProviderModelDiscovery
{
    string ProviderName { get; }
    Task<List<ModelInfo>> DiscoverModelsAsync(CancellationToken cancellationToken = default);
}
