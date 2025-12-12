namespace AIClient.Abstractions;

public interface IStreamingAggregator
{
    IAsyncEnumerable<ChatDelta> AggregateAsync(
        IAsyncEnumerable<ChatDelta> stream,
        AggregationOptions options,
        CancellationToken cancellationToken = default);
}

public class AggregationOptions
{
    public TimeSpan BufferInterval { get; init; } = TimeSpan.FromMilliseconds(100);
    public bool CountTokens { get; init; } = true;
    public bool TrackCost { get; init; } = true;
}
/// <summary>
/// Streaming chat response chunk
/// </summary>
public class StreamingChatResponse
{
    public ChatMessage? Delta { get; init; }
    public string Model { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public string? FinishReason { get; init; }
    public bool IsFinal { get; init; }
    public int? TokenCount { get; init; }
}

/// <summary>
/// Streaming options
/// </summary>
public class StreamingOptions
{
    public TimeSpan BufferInterval { get; init; } = TimeSpan.FromMilliseconds(100);
    public bool EnableAggregation { get; init; } = true;
    public int BufferSize { get; init; } = 10;
}














