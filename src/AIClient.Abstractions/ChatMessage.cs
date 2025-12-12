namespace AIClient.Abstractions;

/// <summary>
/// Represents a single message in a chat conversation
/// </summary>
public class ChatMessage
{
    /// <summary>
    /// Role of the message sender (system, user, assistant, tool)
    /// </summary>
    public required string Role { get; init; }

    /// <summary>
    /// Content of the message
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Optional name identifier for the message sender
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Optional tool call ID (for tool responses)
    /// </summary>
    public string? ToolCallId { get; init; }

    public static ChatMessage System(string content) => 
        new() { Role = "system", Content = content };

    public static ChatMessage User(string content) => 
        new() { Role = "user", Content = content };

    public static ChatMessage Assistant(string content) => 
        new() { Role = "assistant", Content = content };


}
