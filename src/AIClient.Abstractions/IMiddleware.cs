namespace AIClient.Abstractions;

/// <summary>
/// Middleware for request/response pipeline
/// </summary>
public interface IMiddleware
{
    /// <summary>
    /// Process request before it reaches provider
    /// </summary>
    Task<ChatRequest> ProcessRequestAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Process response before returning to client
    /// </summary>
    Task<ChatResponse> ProcessResponseAsync(
        ChatResponse response,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Handle errors in the pipeline
    /// </summary>
    Task<ChatResponse?> HandleErrorAsync(
        Exception exception,
        ChatRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Middleware execution order (lower = earlier)
    /// </summary>
    int Order { get; }
}
