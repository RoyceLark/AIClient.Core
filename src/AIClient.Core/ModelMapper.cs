using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

/// <summary>
/// Model mapper implementation
/// </summary>
public class ModelMapper : IModelMapper
{
    private readonly ConcurrentDictionary<string, Dictionary<string, string>> _mappings = new();
    private readonly ConcurrentDictionary<string, ModelCapabilities> _capabilities = new();

    public ModelMapper()
    {
        InitializeDefaultMappings();
    }

    public Task<string> MapModelAsync(string genericOrActualModel, string? preferredProvider = null, CancellationToken cancellationToken = default)
    {
        var key = genericOrActualModel.ToLower();

        // If we have mappings for this generic name
        if (_mappings.TryGetValue(key, out var providerMappings))
        {
            // Try preferred provider first
            if (!string.IsNullOrEmpty(preferredProvider) &&
                providerMappings.TryGetValue(preferredProvider.ToLower(), out var providerModel))
            {
                return Task.FromResult(providerModel);
            }

            // Return first available mapping
            var firstMapping = providerMappings.FirstOrDefault();
            if (firstMapping.Value != null)
            {
                return Task.FromResult(firstMapping.Value);
            }
        }

        // No mapping found, return original model name
        return Task.FromResult(genericOrActualModel);
    }

    public string MapToProvider(string genericModel, string provider)
    {
        var key = genericModel.ToLower();

        if (_mappings.TryGetValue(key, out var providerMappings))
        {
            if (providerMappings.TryGetValue(provider.ToLower(), out var providerModel))
            {
                return providerModel;
            }
        }

        // No mapping found, return original
        return genericModel;
    }

    public IEnumerable<ProviderModel> GetEquivalentModels(string genericModel)
    {
        var key = genericModel.ToLower();

        if (_mappings.TryGetValue(key, out var providerMappings))
        {
            return providerMappings.Select(kvp => new ProviderModel
            {
                Provider = kvp.Key,
                Model = kvp.Value,
                ModelName = kvp.Value,
                Capabilities = GetCapabilities(kvp.Key, kvp.Value)
            });
        }

        return Enumerable.Empty<ProviderModel>();
    }

    public void RegisterMapping(string genericModel, string provider, string providerModel, ModelCapabilities? capabilities = null)
    {
        var key = genericModel.ToLower();

        _mappings.AddOrUpdate(key,
            _ => new Dictionary<string, string> { [provider.ToLower()] = providerModel },
            (_, existing) =>
            {
                existing[provider.ToLower()] = providerModel;
                return existing;
            });

        if (capabilities != null)
        {
            var capKey = $"{provider.ToLower()}:{providerModel.ToLower()}";
            _capabilities[capKey] = capabilities;
        }
    }

    public ModelCapabilities? GetCapabilities(string provider, string model)
    {
        var key = $"{provider.ToLower()}:{model.ToLower()}";
        _capabilities.TryGetValue(key, out var capabilities);
        return capabilities;
    }

    private void InitializeDefaultMappings()
    {
        // Fast models
        RegisterMapping("fast", "openai", "gpt-3.5-turbo", new ModelCapabilities
        {
            MaxTokens = 4096,
            SupportsStreaming = true,
            SupportsJsonMode = true
        });
        RegisterMapping("fast", "anthropic", "claude-3-haiku-20240307", new ModelCapabilities
        {
            MaxTokens = 4096,
            SupportsStreaming = true
        });
        RegisterMapping("fast", "gemini", "gemini-1.5-flash", new ModelCapabilities
        {
            MaxTokens = 8192,
            SupportsStreaming = true
        });

        // Balanced models
        RegisterMapping("balanced", "openai", "gpt-4-turbo", new ModelCapabilities
        {
            MaxTokens = 4096,
            SupportsStreaming = true,
            SupportsJsonMode = true
        });
        RegisterMapping("balanced", "anthropic", "claude-3-5-sonnet-20241022", new ModelCapabilities
        {
            MaxTokens = 8192,
            SupportsStreaming = true
        });
        RegisterMapping("balanced", "gemini", "gemini-1.5-pro", new ModelCapabilities
        {
            MaxTokens = 8192,
            SupportsStreaming = true
        });

        // Powerful models
        RegisterMapping("powerful", "openai", "gpt-4", new ModelCapabilities
        {
            MaxTokens = 8192,
            SupportsStreaming = true,
            SupportsJsonMode = true
        });
        RegisterMapping("powerful", "anthropic", "claude-3-opus-20240229", new ModelCapabilities
        {
            MaxTokens = 4096,
            SupportsStreaming = true
        });
        RegisterMapping("powerful", "gemini", "gemini-1.5-pro", new ModelCapabilities
        {
            MaxTokens = 8192,
            SupportsStreaming = true
        });
    }
}