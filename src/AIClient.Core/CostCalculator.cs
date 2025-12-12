using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

/// <summary>
/// Cost calculator implementation
/// </summary>
public class CostCalculator : ICostCalculator
{
    private readonly ConcurrentDictionary<string, ModelPricing> _pricingDatabase = new();
    private readonly ConcurrentDictionary<string, decimal> _costByProvider = new();
    private readonly ConcurrentDictionary<string, decimal> _costByModel = new();
    private decimal _totalCost;
    private int _totalTokens;
    private DateTime _periodStart = DateTime.UtcNow;

    public CostCalculator()
    {
        // Initialize with default pricing (as of Dec 2024)
        InitializeDefaultPricing();
    }

    public decimal CalculateCost(
        string provider,
        string model,
        int promptTokens,
        int completionTokens)
    {
        var key = $"{provider.ToLower()}:{model.ToLower()}";
        
        if (!_pricingDatabase.TryGetValue(key, out var pricing))
        {
            // Unknown model, return 0
            return 0m;
        }

        var promptCost = (promptTokens / 1000m) * pricing.PromptPricePer1KTokens;
        var completionCost = (completionTokens / 1000m) * pricing.CompletionPricePer1KTokens;
        var totalCost = promptCost + completionCost;

        // Track costs
        _totalCost += totalCost;
        _totalTokens += promptTokens + completionTokens;
        
        _costByProvider.AddOrUpdate(provider.ToLower(), totalCost, (_, existing) => existing + totalCost);
        _costByModel.AddOrUpdate(model.ToLower(), totalCost, (_, existing) => existing + totalCost);

        return totalCost;
    }

    public ModelPricing? GetPricing(string provider, string model)
    {
        var key = $"{provider.ToLower()}:{model.ToLower()}";
        _pricingDatabase.TryGetValue(key, out var pricing);
        return pricing;
    }

    public void RegisterPricing(string provider, string model, ModelPricing pricing)
    {
        var key = $"{provider.ToLower()}:{model.ToLower()}";
        _pricingDatabase[key] = pricing;
    }

    public CostSummary GetCostSummary()
    {
        return new CostSummary
        {
            TotalCost = _totalCost,
            CostByProvider = new Dictionary<string, decimal>(_costByProvider),
            CostByModel = new Dictionary<string, decimal>(_costByModel),
            TotalTokensUsed = _totalTokens,
            PeriodStart = _periodStart,
            PeriodEnd = DateTime.UtcNow
        };
    }

    public void Reset()
    {
        _totalCost = 0;
        _totalTokens = 0;
        _costByProvider.Clear();
        _costByModel.Clear();
        _periodStart = DateTime.UtcNow;
    }

    private void InitializeDefaultPricing()
    {
        // OpenAI pricing (Dec 2024)
        RegisterPricing("openai", "gpt-4", new ModelPricing
        {
            Provider = "openai",
            Model = "gpt-4",
            PromptPricePer1KTokens = 0.03m,
            CompletionPricePer1KTokens = 0.06m
        });

        RegisterPricing("openai", "gpt-4-turbo", new ModelPricing
        {
            Provider = "openai",
            Model = "gpt-4-turbo",
            PromptPricePer1KTokens = 0.01m,
            CompletionPricePer1KTokens = 0.03m
        });

        RegisterPricing("openai", "gpt-3.5-turbo", new ModelPricing
        {
            Provider = "openai",
            Model = "gpt-3.5-turbo",
            PromptPricePer1KTokens = 0.0005m,
            CompletionPricePer1KTokens = 0.0015m
        });

        // Anthropic pricing
        RegisterPricing("anthropic", "claude-3-5-sonnet-20241022", new ModelPricing
        {
            Provider = "anthropic",
            Model = "claude-3-5-sonnet-20241022",
            PromptPricePer1KTokens = 0.003m,
            CompletionPricePer1KTokens = 0.015m
        });

        RegisterPricing("anthropic", "claude-3-haiku-20240307", new ModelPricing
        {
            Provider = "anthropic",
            Model = "claude-3-haiku-20240307",
            PromptPricePer1KTokens = 0.00025m,
            CompletionPricePer1KTokens = 0.00125m
        });

        // Gemini pricing
        RegisterPricing("gemini", "gemini-1.5-pro", new ModelPricing
        {
            Provider = "gemini",
            Model = "gemini-1.5-pro",
            PromptPricePer1KTokens = 0.00125m,
            CompletionPricePer1KTokens = 0.005m
        });

        RegisterPricing("gemini", "gemini-1.5-flash", new ModelPricing
        {
            Provider = "gemini",
            Model = "gemini-1.5-flash",
            PromptPricePer1KTokens = 0.000075m,
            CompletionPricePer1KTokens = 0.0003m
        });

        // Ollama (local - free)
        RegisterPricing("ollama", "llama2", new ModelPricing
        {
            Provider = "ollama",
            Model = "llama2",
            PromptPricePer1KTokens = 0m,
            CompletionPricePer1KTokens = 0m
        });
    }
}
