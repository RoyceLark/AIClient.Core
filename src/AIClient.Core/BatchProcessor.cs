using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

public class BatchProcessor : IBatchProcessor
{
    private readonly IAIClient _client;
    private readonly IRateLimiter? _rateLimiter;

    public BatchProcessor(IAIClient client, IRateLimiter? rateLimiter = null)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _rateLimiter = rateLimiter;
    }

    public async Task<BatchResult[]> ProcessBatchAsync(
        ChatRequest[] requests,
        BatchOptions options,
        CancellationToken cancellationToken = default)
    {
        var results = new ConcurrentBag<BatchResult>();
        var completed = 0;

        var semaphore = new SemaphoreSlim(options.MaxConcurrency);
        var tasks = requests.Select(async (request, index) =>
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                if (options.RateLimitAware && _rateLimiter != null)
                {
                    await _rateLimiter.WaitAsync(cancellationToken);
                }

                var response = await _client.ChatCompletionAsync(request, cancellationToken);
                results.Add(new BatchResult { Index = index, Response = response });
            }
            catch (Exception ex)
            {
                results.Add(new BatchResult { Index = index, Error = ex });
            }
            finally
            {
                semaphore.Release();
                var current = Interlocked.Increment(ref completed);
                options.ProgressCallback?.Invoke(current, requests.Length);
            }
        });

        await Task.WhenAll(tasks);
        return results.OrderBy(r => r.Index).ToArray();
    }
}
