namespace AIClient.Abstractions;

/// <summary>
/// Represents a streaming chunk from chat completion
/// </summary>
public class ChatDelta
{
    /// <summary>
    /// Incremental content delta
    /// </summary>
    public string? Content { get; init; }

    /// <summary>
    /// Role (typically only in first chunk)
    /// </summary>
    public string? Role { get; init; }

    /// <summary>
    /// Finish reason (only in final chunk)
    /// </summary>
    public string? FinishReason { get; init; }

    /// <summary>
    /// Whether this is the final chunk
    /// </summary>
    public bool IsComplete { get; init; }

    public int? Index { get; init; }
}