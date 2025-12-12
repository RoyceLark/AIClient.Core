using AIClient.Abstractions;
using Microsoft.Extensions.Logging;

namespace AIClient.Core;

/// <summary>
/// Middleware for content filtering
/// </summary>
public class ContentFilterMiddleware : IMiddleware
{
    private readonly ILogger<ContentFilterMiddleware> _logger;
    private readonly HashSet<string> _blockedWords;

    public int Order => 2;

    public ContentFilterMiddleware(ILogger<ContentFilterMiddleware> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _blockedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // Add content filtering rules here
        };
    }

    public Task<ChatRequest> ProcessRequestAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        // Check for blocked content
        foreach (var message in request.Messages)
        {
            foreach (var word in _blockedWords)
            {
                if (message.Content.Contains(word, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Blocked word detected in request: {Word}", word);
                }
            }
        }

        return Task.FromResult(request);
    }

    public Task<ChatResponse> ProcessResponseAsync(
        ChatResponse response,
        CancellationToken cancellationToken = default)
    {
        // Filter response content if needed
        return Task.FromResult(response);
    }

    public Task<ChatResponse?> HandleErrorAsync(
        Exception exception,
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<ChatResponse?>(null);
    }
}
