namespace AIClient.Abstractions;

public interface IBatchProcessor
{
    Task<BatchResult[]> ProcessBatchAsync(
        ChatRequest[] requests,
        BatchOptions options,
        CancellationToken cancellationToken = default);
}

public class BatchOptions
{
    public int MaxConcurrency { get; init; } = 10;
    public bool RateLimitAware { get; init; } = true;
    public bool CostOptimized { get; init; } = true;
    public Action<int, int>? ProgressCallback { get; init; }
}

public class BatchResult
{
    public int Index { get; init; }
    public ChatResponse? Response { get; init; }
    public Exception? Error { get; init; }
    public bool Success => Error == null;
}
