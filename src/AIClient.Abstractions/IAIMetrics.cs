using System.Diagnostics;

namespace AIClient.Abstractions;

/// <summary>
/// Metrics and telemetry for AI operations
/// </summary>
public interface IAIMetrics
{
    /// <summary>
    /// Record request metrics
    /// </summary>
    void RecordRequest(
        string provider,
        string model,
        int promptTokens,
        int completionTokens,
        TimeSpan duration,
        bool success);

    /// <summary>
    /// Start activity for distributed tracing
    /// </summary>
    Activity? StartActivity(string operationName);

    /// <summary>
    /// Get aggregated statistics
    /// </summary>
    MetricsSnapshot GetSnapshot();
}

/// <summary>
/// Snapshot of metrics
/// </summary>
public class MetricsSnapshot
{
    public Dictionary<string, ProviderMetrics> ProviderMetrics { get; init; } = new();
    public int TotalRequests { get; init; }
    public int TotalErrors { get; init; }
    public TimeSpan AverageDuration { get; init; }
}

/// <summary>
/// Provider-specific metrics
/// </summary>
public class ProviderMetrics
{
    public string ProviderName { get; init; } = string.Empty;
    public int RequestCount { get; init; }
    public int ErrorCount { get; init; }
    public int TotalTokensUsed { get; init; }
    public TimeSpan AverageDuration { get; init; }
    public double SuccessRate { get; init; }
}
