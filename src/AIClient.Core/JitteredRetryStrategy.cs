using AIClient.Abstractions;

namespace AIClient.Core;

/// <summary>
/// Jittered exponential backoff retry strategy
/// </summary>
public class JitteredRetryStrategy : IRetryStrategy
{
    private readonly RetryStrategyOptions _options;
    private readonly Random _random = new();

    public int MaxAttempts => _options.MaxAttempts;

    public JitteredRetryStrategy(RetryStrategyOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public TimeSpan CalculateDelay(int attemptNumber, Exception? lastException = null)
    {
        // Check for Retry-After header in exception
        if (_options.RespectRetryAfterHeader && lastException != null)
        {
            var retryAfter = ExtractRetryAfter(lastException);
            if (retryAfter.HasValue)
            {
                return retryAfter.Value;
            }
        }

        // Exponential backoff: 2^attempt * base delay
        var exponentialDelay = Math.Pow(2, attemptNumber) * _options.BaseDelay.TotalMilliseconds;

        // Add jitter to prevent thundering herd
        if (_options.UseJitteredBackoff)
        {
            var jitter = _random.NextDouble() * 1000; // 0-1000ms jitter
            exponentialDelay += jitter;
        }

        // Adaptive retry: increase delay for rate limit errors
        if (_options.UseAdaptiveRetry && IsRateLimitError(lastException))
        {
            exponentialDelay *= 2; // Double the delay for rate limits
        }

        return TimeSpan.FromMilliseconds(Math.Min(exponentialDelay, 60000)); // Max 60s
    }

    public bool ShouldRetry(Exception exception, int attemptNumber)
    {
        if (attemptNumber >= MaxAttempts)
            return false;

        // Retry on transient errors
        return exception is HttpRequestException ||
               exception is TaskCanceledException ||
               IsRateLimitError(exception) ||
               IsServerError(exception);
    }

    private TimeSpan? ExtractRetryAfter(Exception exception)
    {
        // Would parse Retry-After header from exception message
        // Simplified for demo
        return null;
    }

    private bool IsRateLimitError(Exception? exception)
    {
        return exception?.Message.Contains("429") == true ||
               exception?.Message.Contains("rate limit") == true;
    }

    private bool IsServerError(Exception? exception)
    {
        return exception?.Message.Contains("500") == true ||
               exception?.Message.Contains("502") == true ||
               exception?.Message.Contains("503") == true;
    }
}
