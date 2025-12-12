namespace AIClient.Abstractions;

/// <summary>
/// Request for chat completion
/// </summary>
public class ChatRequest
{
    /// <summary>
    /// List of messages in the conversation
    /// </summary>
    public required List<ChatMessage> Messages { get; init; }

    /// <summary>
    /// Model identifier (provider-specific or mapped)
    /// </summary>
    public required string Model { get; init; }

    /// <summary>
    /// Temperature for response randomness (0.0-2.0)
    /// </summary>
    public double? Temperature { get; init; }

    /// <summary>
    /// Maximum tokens to generate
    /// </summary>
    public int? MaxTokens { get; init; }

    /// <summary>
    /// Top-p nucleus sampling parameter
    /// </summary>
    public double? TopP { get; init; }

    /// <summary>
    /// Enable JSON mode (force structured output)
    /// </summary>
    public bool JsonMode { get; init; }

    /// <summary>
    /// Stop sequences
    /// </summary>
    public List<string>? StopSequences { get; init; }

    /// <summary>
    /// Optional user identifier for tracking
    /// </summary>
    public string? User { get; init; }
}
