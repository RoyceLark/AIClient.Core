namespace AIClient.Abstractions;

/// <summary>
/// Response from chat completion
/// </summary>
public class ChatResponse
{
    /// <summary>
    /// Generated content
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Finish reason (stop, length, content_filter, etc.)
    /// </summary>
    public required string FinishReason { get; init; }

    /// <summary>
    /// Model used for generation
    /// </summary>
    public required string Model { get; init; }

    /// <summary>
    /// Token usage information
    /// </summary>
    public TokenUsage? Usage { get; init; }

    /// <summary>
    /// Provider-specific metadata
    /// </summary>
    public Dictionary<string, object>? Metadata { get; init; }
    public string Provider { get; set; }
}
