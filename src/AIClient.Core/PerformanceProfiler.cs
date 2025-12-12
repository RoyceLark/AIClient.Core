using AIClient.Abstractions;

namespace AIClient.Core;

public class PerformanceProfiler : IPerformanceProfiler
{
    private readonly IAIMetrics _metrics;
    private readonly ICostCalculator _costCalculator;

    public PerformanceProfiler(IAIMetrics metrics, ICostCalculator costCalculator)
    {
        _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
        _costCalculator = costCalculator ?? throw new ArgumentNullException(nameof(costCalculator));
    }

    public PerformanceReport GenerateReport()
    {
        var metricsSnapshot = _metrics.GetSnapshot();
        var costSummary = _costCalculator.GetCostSummary();

        return new PerformanceReport
        {
            ProviderLatency = metricsSnapshot.ProviderMetrics.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.AverageDuration),
            ProviderCosts = costSummary.CostByProvider,
            MostExpensiveModels = costSummary.CostByModel
                .OrderByDescending(kvp => kvp.Value)
                .Take(5)
                .Select(kvp => new ModelStats
                {
                    Model = kvp.Key,
                    TotalCost = kvp.Value,
                    CostPerRequest = kvp.Value / Math.Max(1, metricsSnapshot.TotalRequests)
                })
                .ToList()
        };
    }

    public IEnumerable<PerformanceRecommendation> GetRecommendations()
    {
        var report = GenerateReport();
        var recommendations = new List<PerformanceRecommendation>();

        // Check for slow providers
        var slowestProvider = report.ProviderLatency.OrderByDescending(kvp => kvp.Value).FirstOrDefault();
        if (slowestProvider.Value > TimeSpan.FromSeconds(3))
        {
            recommendations.Add(new PerformanceRecommendation
            {
                Type = "Performance",
                Description = $"Provider '{slowestProvider.Key}' has high latency ({slowestProvider.Value.TotalMilliseconds}ms avg)",
                Impact = "High",
                EstimatedSavings = null
            });
        }

        // Check for expensive models
        if (report.MostExpensiveModels.Any())
        {
            var expensive = report.MostExpensiveModels.First();
            recommendations.Add(new PerformanceRecommendation
            {
                Type = "Cost",
                Description = $"Model '{expensive.Model}' is expensive (${expensive.TotalCost:F2} total)",
                Impact = "High",
                EstimatedSavings = expensive.TotalCost * 0.5m
            });
        }

        return recommendations;
    }
}
