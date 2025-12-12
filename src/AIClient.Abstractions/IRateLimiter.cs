namespace AIClient.Abstractions;

/// <summary>
/// Rate limiter for controlling request throughput
/// </summary>
public interface IRateLimiter
{
    /// <summary>
    /// Wait for permission to proceed with request
    /// </summary>
    Task WaitAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Try to acquire permission without waiting
    /// </summary>
    bool TryAcquire();

    /// <summary>
    /// Get current rate limit statistics
    /// </summary>
    RateLimitStatistics GetStatistics();
}

/// <summary>
/// Rate limit statistics
/// </summary>
public class RateLimitStatistics
{
    public int AvailableTokens { get; init; }
    public int RequestsInWindow { get; init; }
    public DateTime WindowResetTime { get; init; }
}
/// <summary>
/// Rate limiter options
/// </summary>
public class RateLimiterOptions
{
    public int MaxTokens { get; init; } = 10;
    public TimeSpan RefillInterval { get; init; } = TimeSpan.FromSeconds(1);
    public TimeSpan WindowDuration { get; init; } = TimeSpan.FromMinutes(1);
}
