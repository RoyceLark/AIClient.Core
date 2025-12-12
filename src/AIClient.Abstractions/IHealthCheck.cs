namespace AIClient.Abstractions;

/// <summary>
/// Health check for AI providers
/// </summary>
public interface IProviderHealthCheck
{
    /// <summary>
    /// Check provider health
    /// </summary>
    Task<HealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Provider name being checked
    /// </summary>
    string ProviderName { get; }
    Task<ProviderHealth> CheckProviderAsync(string providerName, CancellationToken cancellationToken = default);
}

/// <summary>
/// Health check result
/// </summary>
public class HealthCheckResult
{
    public string ProviderName { get; init; } = string.Empty;
    public HealthStatus Status { get; init; }
    public string? Description { get; init; }
    public TimeSpan ResponseTime { get; init; }
    public DateTime CheckedAt { get; init; }
    public Dictionary<string, object>? Data { get; init; }
    public bool IsHealthy { get; init; }
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// Health status enumeration
/// </summary>
public enum HealthStatus
{
    Healthy,
    Degraded,
    Unhealthy
}
