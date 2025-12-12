using System.Runtime.CompilerServices;
using System.Text;

namespace AIClient.Core;

/// <summary>
/// Helper utilities for processing streaming responses
/// </summary>
public static class StreamingHelper
{
    /// <summary>
    /// Parse Server-Sent Events (SSE) stream
    /// </summary>
    public static async IAsyncEnumerable<string> ParseSSEStreamAsync(
        Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var currentEvent = new StringBuilder();

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            
            if (line == null)
                break;

            // SSE format: "data: {...}"
            if (line.StartsWith("data: "))
            {
                var data = line.Substring(6);
                
                // Check for stream end marker
                if (data == "[DONE]")
                    yield break;

                yield return data;
            }
            else if (string.IsNullOrWhiteSpace(line))
            {
                // Empty line signals end of event
                if (currentEvent.Length > 0)
                {
                    currentEvent.Clear();
                }
            }
        }
    }

    /// <summary>
    /// Parse newline-delimited JSON stream
    /// </summary>
    public static async IAsyncEnumerable<string> ParseNDJsonStreamAsync(
        Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            
            if (!string.IsNullOrWhiteSpace(line))
            {
                yield return line;
            }
        }
    }
}
