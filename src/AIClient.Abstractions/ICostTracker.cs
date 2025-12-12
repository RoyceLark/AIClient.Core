namespace AIClient.Abstractions;

/// <summary>
/// Cost tracker interface
/// </summary>
public interface ICostTracker
{
    void RecordCost(string provider, string model, decimal cost);
    decimal GetTotalCost();
    decimal GetCostByProvider(string provider);
    decimal GetCostByModel(string model);
    void Reset();
}

/// <summary>
/// Cost tracking options
/// </summary>
public class CostTrackingOptions
{
    public bool EnableTracking { get; init; } = true;
    public decimal AlertThreshold { get; init; } = 100.0m;
    public bool LogCosts { get; init; } = true;
}