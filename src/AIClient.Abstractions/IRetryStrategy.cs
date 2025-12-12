namespace AIClient.Abstractions;

/// <summary>
/// Advanced retry strategy
/// </summary>
public interface IRetryStrategy
{
    /// <summary>
    /// Calculate next retry delay
    /// </summary>
    TimeSpan CalculateDelay(int attemptNumber, Exception? lastException = null);

    /// <summary>
    /// Should retry this exception
    /// </summary>
    bool ShouldRetry(Exception exception, int attemptNumber);

    /// <summary>
    /// Maximum retry attempts
    /// </summary>
    int MaxAttempts { get; }
 
}
/// <summary>
/// Retry options
/// </summary>
public class RetryOptions
{
    public int MaxAttempts { get; init; } = 3;
    public RetryStrategy Strategy { get; init; } = RetryStrategy.JitteredExponential;
    public TimeSpan BaseDelay { get; init; } = TimeSpan.FromSeconds(1);
    public TimeSpan MaxDelay { get; init; } = TimeSpan.FromSeconds(30);
}
public enum RetryStrategy
{
    None,
    Linear,
    Exponential,
    JitteredExponential
}
/// <summary>
/// Retry strategy options
/// </summary>
public class RetryStrategyOptions
{
    public bool UseJitteredBackoff { get; init; } = true;
    public bool RespectRetryAfterHeader { get; init; } = true;
    public bool UseAdaptiveRetry { get; init; } = true;
    public int MaxAttempts { get; init; } = 5;
    public TimeSpan BaseDelay { get; init; } = TimeSpan.FromSeconds(1);
}
