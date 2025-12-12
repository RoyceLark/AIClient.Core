namespace AIClient.Abstractions;

public interface IRequestDeduplicator
{
    Task<ChatResponse> ExecuteOrWaitAsync(
        ChatRequest request,
        Func<Task<ChatResponse>> executor,
        CancellationToken cancellationToken = default);
}
/// <summary>
/// Deduplication options
/// </summary>
public class DeduplicationOptions
{
    public TimeSpan TimeWindow { get; init; } = TimeSpan.FromSeconds(5);
    public bool Enabled { get; init; } = true;
}

public class StorageOptions
{
    public string StorageDirectory { get; init; } = "/var/data/conversations";
    public TimeSpan RetentionPeriod { get; init; } = TimeSpan.FromDays(30);
    public bool Enabled { get; init; } = true;
}