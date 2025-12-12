namespace AIClient.Abstractions;

public interface IPerformanceProfiler
{
    PerformanceReport GenerateReport();
    IEnumerable<PerformanceRecommendation> GetRecommendations();
}

public class PerformanceReport
{
    public List<OperationStats> SlowestOperations { get; init; } = new();
    public List<ModelStats> MostExpensiveModels { get; init; } = new();
    public Dictionary<string, TimeSpan> ProviderLatency { get; init; } = new();
    public Dictionary<string, decimal> ProviderCosts { get; init; } = new();
}

public class OperationStats
{
    public string Operation { get; init; } = string.Empty;
    public TimeSpan AverageDuration { get; init; }
    public TimeSpan P95Duration { get; init; }
    public int CallCount { get; init; }
}

public class ModelStats
{
    public string Model { get; init; } = string.Empty;
    public decimal TotalCost { get; init; }
    public int RequestCount { get; init; }
    public decimal CostPerRequest { get; init; }
}

public class PerformanceRecommendation
{
    public string Type { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Impact { get; init; } = string.Empty;
    public decimal? EstimatedSavings { get; init; }
}
