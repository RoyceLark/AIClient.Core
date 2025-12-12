
namespace AIClient.Abstractions;

/// <summary>
/// Maps model names between providers
/// </summary>
public interface IModelMapper
{
    /// <summary>
    /// Map generic model name to provider-specific name
    /// </summary>
    string MapToProvider(string genericModel, string provider);

    /// <summary>
    /// Get equivalent models across providers
    /// </summary>
    IEnumerable<ProviderModel> GetEquivalentModels(string genericModel);

    /// <summary>
    /// Register custom model mapping
    /// </summary>
    void RegisterMapping(string genericModel, string provider, string providerModel, ModelCapabilities? capabilities = null);
    Task<string> MapModelAsync(string genericOrActualModel, string? preferredProvider = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get model capabilities
    /// </summary>
    ModelCapabilities? GetCapabilities(string provider, string model);
}

/// <summary>
/// Provider model information
/// </summary>
public class ProviderModel
{
    public string Provider { get; init; } = string.Empty;
    public string ModelName { get; init; } = string.Empty;
    public ModelCapabilities Capabilities { get; init; } = new();
    public string Model { get; set; }
}

///// <summary>
///// Model capabilities
///// </summary>
//public class ModelCapabilities
//{
//    public int MaxTokens { get; init; }
//    public bool SupportsStreaming { get; init; } = true;
//    public bool SupportsJsonMode { get; init; }
//    public bool SupportsFunctionCalling { get; init; }
//    public bool SupportsVision { get; init; }
//}
/// <summary>
/// Model mapping configuration
/// </summary>
public class ModelMapping
{
    public string GenericName { get; init; } = string.Empty;
    public string ActualModel { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public ModelCapabilities? Capabilities { get; init; }
    public string ActualModelId { get; set; }
}