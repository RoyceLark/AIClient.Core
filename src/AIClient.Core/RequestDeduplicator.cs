using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

public class RequestDeduplicator : IRequestDeduplicator
{
    private readonly ConcurrentDictionary<string, Task<ChatResponse>> _inFlightRequests = new();

    public async Task<ChatResponse> ExecuteOrWaitAsync(
        ChatRequest request,
        Func<Task<ChatResponse>> executor,
        CancellationToken cancellationToken = default)
    {
        var key = GenerateKey(request);

        // Try to get existing in-flight request
        if (_inFlightRequests.TryGetValue(key, out var existingTask))
        {
            return await existingTask;
        }

        // Start new request
        var task = executor();
        _inFlightRequests[key] = task;

        try
        {
            var result = await task;
            return result;
        }
        finally
        {
            // Remove from in-flight after completion
            _inFlightRequests.TryRemove(key, out _);
        }
    }

    private string GenerateKey(ChatRequest request)
    {
        var keyParts = $"{request.Model}:{string.Join("|", request.Messages.Select(m => m.Content))}";
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(keyParts));
    }
}
