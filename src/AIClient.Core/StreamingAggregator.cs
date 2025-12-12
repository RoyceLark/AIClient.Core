using AIClient.Abstractions;
using System.Runtime.CompilerServices;

namespace AIClient.Core;

public class StreamingAggregator : IStreamingAggregator
{
    public async IAsyncEnumerable<ChatDelta> AggregateAsync(
        IAsyncEnumerable<ChatDelta> stream,
        AggregationOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var buffer = new List<ChatDelta>();
        var lastEmit = DateTime.UtcNow;

        await foreach (var delta in stream.WithCancellation(cancellationToken))
        {
            buffer.Add(delta);

            if (DateTime.UtcNow - lastEmit >= options.BufferInterval || delta.FinishReason != null)
            {
                if (buffer.Any())
                {
                    yield return AggregateDeltas(buffer);
                    buffer.Clear();
                    lastEmit = DateTime.UtcNow;
                }
            }
        }

        if (buffer.Any())
        {
            yield return AggregateDeltas(buffer);
        }
    }

    private ChatDelta AggregateDeltas(List<ChatDelta> deltas)
    {
        return new ChatDelta
        {
            Content = string.Concat(deltas.Select(d => d.Content)),
            Role = deltas.FirstOrDefault()?.Role ?? "assistant",
            FinishReason = deltas.LastOrDefault()?.FinishReason
        };
    }
}
