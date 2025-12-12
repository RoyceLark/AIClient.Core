using AIClient.Abstractions;
using System.Text;

namespace AIClient.Core;

/// <summary>
/// Simple token counter using whitespace and punctuation approximation
/// For production, use provider-specific tokenizers (e.g., tiktoken for OpenAI)
/// </summary>
public class SimpleTokenCounter : ITokenCounter
{
    public int CountTokens(string text, string model)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        // Rough approximation: ~4 characters per token for English
        // Split on whitespace and punctuation
        var words = text.Split(new[] { ' ', '\t', '\n', '\r', ',', '.', '!', '?', ';', ':' }, 
            StringSplitOptions.RemoveEmptyEntries);

        // Approximate tokens
        var tokenCount = 0;
        foreach (var word in words)
        {
            // Most words are 1 token, longer words may be 2-3 tokens
            tokenCount += Math.Max(1, word.Length / 4);
        }

        return tokenCount;
    }

    public int CountTokens(ChatRequest request)
    {
        var totalTokens = 0;

        foreach (var message in request.Messages)
        {
            // Account for message formatting overhead (role, separators, etc.)
            totalTokens += 4; // Per-message overhead
            totalTokens += CountTokens(message.Role, request.Model);
            totalTokens += CountTokens(message.Content, request.Model);
            
            if (!string.IsNullOrEmpty(message.Name))
            {
                totalTokens += CountTokens(message.Name, request.Model);
            }
        }

        // Account for conversation formatting
        totalTokens += 2;

        return totalTokens;
    }
}
