namespace AIClient.Core.Pricing;

using AIClient.Abstractions;

/// <summary>
/// Provides pricing information for models
/// </summary>
public interface IPricingProvider
{
    Task<ModelPricing?> GetPricingAsync(string provider, string modelId, CancellationToken cancellationToken = default);
    Task RefreshPricingAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Pricing configuration options
/// </summary>
public class PricingProviderOptions
{
    public string? PricingConfigPath { get; init; }
    public string? PricingApiUrl { get; init; }
    public TimeSpan CacheDuration { get; init; } = TimeSpan.FromHours(24);
    public bool UseEmbeddedDefaults { get; init; } = true;
}
