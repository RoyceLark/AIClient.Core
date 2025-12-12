namespace AIClient.Abstractions;

/// <summary>
/// Interface for counting tokens in text
/// </summary>
public interface ITokenCounter
{
    /// <summary>
    /// Count tokens in the given text
    /// </summary>
    int CountTokens(string text, string model);

    /// <summary>
    /// Count tokens for a chat request
    /// </summary>
    int CountTokens(ChatRequest request);
}
