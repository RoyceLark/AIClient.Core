namespace AIClient.Abstractions;

/// <summary>
/// Circuit breaker for provider fault tolerance
/// </summary>
public interface ICircuitBreaker
{
    /// <summary>
    /// Circuit breaker state
    /// </summary>
    CircuitState State { get; }

    /// <summary>
    /// Execute action with circuit breaker protection
    /// </summary>
    Task<T> ExecuteAsync<T>(
        Func<Task<T>> action,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reset circuit breaker to closed state
    /// </summary>
    void Reset();

    /// <summary>
    /// Get failure statistics
    /// </summary>
    CircuitBreakerStatistics GetStatistics();
}

/// <summary>
/// Circuit breaker state
/// </summary>
public enum CircuitState
{
    Closed,
    Open,
    HalfOpen
}

/// <summary>
/// Circuit breaker statistics
/// </summary>
public class CircuitBreakerStatistics
{
    public int FailureCount { get; init; }
    public int SuccessCount { get; init; }
    public DateTime? LastFailureTime { get; init; }
    public TimeSpan? TimeUntilRetry { get; init; }
    public int FailureThreshold { get; init; } = 5;
    public TimeSpan ResetTimeout { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan SamplingDuration { get; init; } = TimeSpan.FromMinutes(1);
}
