using AIClient.Abstractions;
using Microsoft.Extensions.Logging;

namespace AIClient.Core;

public abstract class BaseAIProvider : IAIProvider
{
    protected readonly ILogger? Logger;

    public abstract string Name { get; }

    protected BaseAIProvider(ILogger? logger = null)
    {
        Logger = logger;
    }  

    // Missing property 
    public abstract string ProviderName { get; }


    // Existing abstract methods
    public abstract Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default);
    public abstract IAsyncEnumerable<ChatDelta> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default);
  
    public abstract Task<EmbeddingResponse> GetEmbeddingsAsync(
        EmbeddingRequest request,
        CancellationToken cancellationToken = default);

    // Missing method 
    public virtual Task<ChatResponse> ChatCompletionAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        // Default implementation calls ChatAsync
        return ChatAsync(request, cancellationToken);
    }

    // Missing method 
    public virtual bool SupportsModel(string model)
    {
        // Override in derived classes for specific model checking
        return true;
    }

    // Logging helpers
    protected void LogInformation(string message)
    {
        Logger?.LogInformation(message);
    }

    protected void LogError(Exception ex, string message)
    {
        Logger?.LogError(ex, message);
    }
}
