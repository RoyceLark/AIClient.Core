namespace AIClient.Abstractions;

/// <summary>
/// Discovers available models from providers
/// </summary>
public interface IModelDiscovery
{
    Task<List<ModelInfo>> GetAvailableModelsAsync(string provider, CancellationToken cancellationToken = default);
    Task<ModelInfo?> GetModelInfoAsync(string provider, string modelId, CancellationToken cancellationToken = default);
    Task RefreshModelsAsync(string provider, CancellationToken cancellationToken = default);
    List<ModelInfo> GetCachedModels(string provider);
}

/// <summary>
/// Model information
/// </summary>
public class ModelInfo
{
    public string Id { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime CreatedAt { get; init; }
    public string OwnedBy { get; init; } = string.Empty;
    public ModelCapabilities Capabilities { get; init; } = new();
    public ModelPricing? Pricing { get; init; }
    public ModelLimits Limits { get; init; } = new();
    public bool IsDeprecated { get; init; }
    public DateTime? DeprecationDate { get; init; }
    public string? ReplacementModel { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
}

/// <summary>
/// Model capabilities
/// </summary>
public class ModelCapabilities
{
    public bool Chat { get; init; } = true;
    public bool Completion { get; init; }
    public bool Embedding { get; init; }
    public bool Vision { get; init; }
    public bool Audio { get; init; }
    public bool Video { get; init; }
    public bool FunctionCalling { get; init; }
    public bool JsonMode { get; init; }
    public bool Streaming { get; init; } = true;
    public List<string> SupportedLanguages { get; init; } = new();
    public int MaxTokens { get; init; }
    public bool SupportsStreaming { get; init; } = true;
    public bool SupportsJsonMode { get; init; }
    public bool SupportsFunctionCalling { get; init; }
    public bool SupportsVision { get; init; }
}

/// <summary>
/// Model limits
/// </summary>
public class ModelLimits
{
    public int MaxTokens { get; init; }
    public int? MaxContextWindow { get; init; }
    public int? MaxOutputTokens { get; init; }
    public int? RequestsPerMinute { get; init; }
    public int? TokensPerMinute { get; init; }
}

/// <summary>
/// Model discovery options
/// </summary>
public class ModelDiscoveryOptions
{
    public TimeSpan CacheDuration { get; init; } = TimeSpan.FromHours(24);
    public bool AutoRefresh { get; init; } = true;
    public bool IncludeDeprecated { get; init; } = false;
    public bool FetchPricing { get; init; } = true;
}
