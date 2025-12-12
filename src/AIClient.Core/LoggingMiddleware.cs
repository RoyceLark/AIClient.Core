using AIClient.Abstractions;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace AIClient.Core;

/// <summary>
/// Middleware for logging requests and responses
/// </summary>
public class LoggingMiddleware : IMiddleware
{
    private readonly ILogger<LoggingMiddleware> _logger;

    public int Order => 1;

    public LoggingMiddleware(ILogger<LoggingMiddleware> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<ChatRequest> ProcessRequestAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing request: Model={Model}, Messages={Count}",
            request.Model, request.Messages.Count);

        return Task.FromResult(request);
    }

    public Task<ChatResponse> ProcessResponseAsync(
        ChatResponse response,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Response received: Model={Model}, Tokens={Tokens}, FinishReason={Reason}",
            response.Model, response.Usage?.TotalTokens ?? 0, response.FinishReason);

        return Task.FromResult(response);
    }

    public Task<ChatResponse?> HandleErrorAsync(
        Exception exception,
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogError(exception, "Request failed for model {Model}", request.Model);
        return Task.FromResult<ChatResponse?>(null);
    }
}
