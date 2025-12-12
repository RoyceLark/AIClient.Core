namespace AIClient.Core.Pricing;

using AIClient.Abstractions;
using System.Collections.Concurrent;
using System.Text.Json;

public class ConfigurablePricingProvider : IPricingProvider
{
    private readonly PricingProviderOptions _options;
    private readonly ConcurrentDictionary<string, ModelPricing> _pricingCache = new();
    private DateTime _lastRefresh = DateTime.MinValue;

    public ConfigurablePricingProvider(PricingProviderOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<ModelPricing?> GetPricingAsync(string provider, string modelId, CancellationToken cancellationToken = default)
    {
        // Check cache
        var key = $"{provider}:{modelId}";
        if (_pricingCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        // Load if needed
        if (DateTime.UtcNow - _lastRefresh > _options.CacheDuration)
        {
            await RefreshPricingAsync(cancellationToken);
        }

        _pricingCache.TryGetValue(key, out var pricing);
        return pricing;
    }

    public async Task RefreshPricingAsync(CancellationToken cancellationToken = default)
    {
        var allPricing = new Dictionary<string, ModelPricing>();

        // Try loading from file
        if (!string.IsNullOrEmpty(_options.PricingConfigPath) && File.Exists(_options.PricingConfigPath))
        {
            var config = await LoadFromFileAsync(_options.PricingConfigPath, cancellationToken);
            foreach (var (key, value) in config)
            {
                allPricing[key] = value;
            }
        }

        // Try loading from API
        if (!string.IsNullOrEmpty(_options.PricingApiUrl))
        {
            var apiPricing = await LoadFromApiAsync(_options.PricingApiUrl, cancellationToken);
            foreach (var (key, value) in apiPricing)
            {
                allPricing[key] = value; // API overrides file
            }
        }

        // Use embedded defaults if nothing else available
        if (allPricing.Count == 0 && _options.UseEmbeddedDefaults)
        {
            allPricing = GetEmbeddedDefaults();
        }

        // Update cache
        _pricingCache.Clear();
        foreach (var (key, value) in allPricing)
        {
            _pricingCache[key] = value;
        }

        _lastRefresh = DateTime.UtcNow;
    }

    private async Task<Dictionary<string, ModelPricing>> LoadFromFileAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var json = await File.ReadAllTextAsync(path, cancellationToken);
            var config = JsonSerializer.Deserialize<PricingConfig>(json);
            return ConvertToDictionary(config);
        }
        catch
        {
            return new Dictionary<string, ModelPricing>();
        }
    }

    private async Task<Dictionary<string, ModelPricing>> LoadFromApiAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var client = new HttpClient();
            var json = await client.GetStringAsync(url, cancellationToken);
            var config = JsonSerializer.Deserialize<PricingConfig>(json);
            return ConvertToDictionary(config);
        }
        catch
        {
            return new Dictionary<string, ModelPricing>();
        }
    }

    private Dictionary<string, ModelPricing> ConvertToDictionary(PricingConfig? config)
    {
        var result = new Dictionary<string, ModelPricing>();
        
        if (config == null) return result;

        foreach (var (provider, models) in config.Providers)
        {
            foreach (var (modelId, pricing) in models)
            {
                var key = $"{provider}:{modelId}";
                result[key] = new ModelPricing
                {
                    PromptPricePer1K = pricing.Prompt,
                    CompletionPricePer1K = pricing.Completion,
                    Currency = pricing.Currency ?? "USD"
                };
            }
        }

        return result;
    }

    private Dictionary<string, ModelPricing> GetEmbeddedDefaults()
    {
        // Embedded fallback pricing (updated 2024-12)
        return new Dictionary<string, ModelPricing>
        {
            // OpenAI
            ["openai:gpt-4o"] = new() { PromptPricePer1K = 0.0025m, CompletionPricePer1K = 0.01m },
            ["openai:gpt-4-turbo"] = new() { PromptPricePer1K = 0.01m, CompletionPricePer1K = 0.03m },
            ["openai:gpt-4"] = new() { PromptPricePer1K = 0.03m, CompletionPricePer1K = 0.06m },
            ["openai:gpt-3.5-turbo"] = new() { PromptPricePer1K = 0.0005m, CompletionPricePer1K = 0.0015m },
            
            // Anthropic
            ["anthropic:claude-3-5-sonnet-20241022"] = new() { PromptPricePer1K = 0.003m, CompletionPricePer1K = 0.015m },
            ["anthropic:claude-3-opus-20240229"] = new() { PromptPricePer1K = 0.015m, CompletionPricePer1K = 0.075m },
            ["anthropic:claude-3-haiku-20240307"] = new() { PromptPricePer1K = 0.00025m, CompletionPricePer1K = 0.00125m },
            
            // Gemini
            ["gemini:gemini-1.5-pro"] = new() { PromptPricePer1K = 0.00125m, CompletionPricePer1K = 0.005m },
            ["gemini:gemini-1.5-flash"] = new() { PromptPricePer1K = 0.000075m, CompletionPricePer1K = 0.0003m },
            ["gemini:gemini-pro"] = new() { PromptPricePer1K = 0.0005m, CompletionPricePer1K = 0.0015m }
        };
    }

    private class PricingConfig
    {
        public Dictionary<string, Dictionary<string, PricingEntry>> Providers { get; init; } = new();
    }

    private class PricingEntry
    {
        public decimal Prompt { get; init; }
        public decimal Completion { get; init; }
        public string? Currency { get; init; }
    }
}
