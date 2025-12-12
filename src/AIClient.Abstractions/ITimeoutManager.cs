namespace AIClient.Abstractions;

/// <summary>
/// Manages request timeouts
/// </summary>
public interface ITimeoutManager
{
    Task<T> ExecuteWithTimeoutAsync<T>(
        Func<CancellationToken, Task<T>> action,
        TimeSpan timeout,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Request options with timeout support
/// </summary>
public class RequestOptions
{
    public TimeSpan? Timeout { get; init; }
    public CancellationToken CancellationToken { get; init; }
    public int? MaxTokenBudget { get; init; }
    public Action<TokenUsage>? OnBudgetWarning { get; init; }
}

/// <summary>
/// Timeout configuration
/// </summary>
public class TimeoutOptions
{
    public TimeSpan DefaultTimeout { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan StreamingTimeout { get; init; } = TimeSpan.FromMinutes(5);
    public TimeSpan EmbeddingTimeout { get; init; } = TimeSpan.FromSeconds(10);
    public bool ThrowOnTimeout { get; init; } = true;
}
