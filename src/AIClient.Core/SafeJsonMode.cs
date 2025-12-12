using System.Text.Json;
using System.Text.RegularExpressions;

namespace AIClient.Core;

/// <summary>
/// Utilities for enforcing and repairing JSON outputs
/// </summary>
public static partial class SafeJsonMode
{
    /// <summary>
    /// Attempt to extract and repair JSON from text that may contain markdown or other noise
    /// </summary>
    public static string? ExtractAndRepairJson(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        // Try to find JSON in markdown code blocks
        var jsonMatch = JsonCodeBlockRegex().Match(text);
        if (jsonMatch.Success)
        {
            text = jsonMatch.Groups[1].Value;
        }

        // Try to find JSON object/array bounds
        var firstBrace = text.IndexOf('{');
        var firstBracket = text.IndexOf('[');
        
        int startIndex = -1;
        char endChar = '\0';

        if (firstBrace >= 0 && (firstBracket < 0 || firstBrace < firstBracket))
        {
            startIndex = firstBrace;
            endChar = '}';
        }
        else if (firstBracket >= 0)
        {
            startIndex = firstBracket;
            endChar = ']';
        }

        if (startIndex < 0)
            return null;

        var lastIndex = text.LastIndexOf(endChar);
        if (lastIndex < startIndex)
            return null;

        var json = text.Substring(startIndex, lastIndex - startIndex + 1);

        // Validate and return
        try
        {
            using var doc = JsonDocument.Parse(json);
            return json;
        }
        catch
        {
            // Attempt basic repairs
            return AttemptBasicRepairs(json);
        }
    }

    private static string? AttemptBasicRepairs(string json)
    {
        try
        {
            // Remove trailing commas before closing braces/brackets
            json = TrailingCommaRegex().Replace(json, "$1");
            
            // Validate repaired JSON
            using var doc = JsonDocument.Parse(json);
            return json;
        }
        catch
        {
            return null;
        }
    }

    [GeneratedRegex(@"```(?:json)?\s*(\{[\s\S]*?\}|\[[\s\S]*?\])\s*```", RegexOptions.Singleline)]
    private static partial Regex JsonCodeBlockRegex();

    [GeneratedRegex(@",(\s*[\]}])", RegexOptions.Multiline)]
    private static partial Regex TrailingCommaRegex();
}
