namespace AIClient.Abstractions;

/// <summary>
/// Calculate costs for AI operations
/// </summary>
public interface ICostCalculator
{
    /// <summary>
    /// Calculate cost for a completed request
    /// </summary>
    decimal CalculateCost(
        string provider,
        string model,
        int promptTokens,
        int completionTokens);

    /// <summary>
    /// Get pricing information for a model
    /// </summary>
    ModelPricing? GetPricing(string provider, string model);

    /// <summary>
    /// Register custom pricing
    /// </summary>
    void RegisterPricing(string provider, string model, ModelPricing pricing);

    /// <summary>
    /// Get total costs across all requests
    /// </summary>
    CostSummary GetCostSummary();

    /// <summary>
    /// Reset cost tracking
    /// </summary>
    void Reset();
}

/// <summary>
/// Model pricing information
/// </summary>
public class ModelPricing
{
    public string Provider { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public decimal PromptPricePer1KTokens { get; init; }
    public decimal CompletionPricePer1KTokens { get; init; }
    public string Currency { get; init; } = "USD";
    public decimal PromptPricePer1K { get; init; }
    public decimal CompletionPricePer1K { get; init; }
}

/// <summary>
/// Cost summary across all operations
/// </summary>
public class CostSummary
{
    public decimal TotalCost { get; init; }
    public Dictionary<string, decimal> CostByProvider { get; init; } = new();
    public Dictionary<string, decimal> CostByModel { get; init; } = new();
    public int TotalTokensUsed { get; init; }
    public DateTime PeriodStart { get; init; }
    public DateTime PeriodEnd { get; init; }
}
