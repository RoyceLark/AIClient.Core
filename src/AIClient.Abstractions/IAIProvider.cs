namespace AIClient.Abstractions;

/// <summary>
/// Interface for AI provider implementations
/// </summary>
public interface IAIProvider
{
    /// <summary>
    /// Provider name identifier
    /// </summary>
    string ProviderName { get; }
    string Name { get; }

    /// <summary>
    /// Execute non-streaming chat completion
    /// </summary>
    Task<ChatResponse> ChatCompletionAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Execute streaming chat completion
    /// </summary>
    IAsyncEnumerable<ChatDelta> StreamChatAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generate embeddings
    /// </summary>
    Task<EmbeddingResponse> GetEmbeddingsAsync(
        EmbeddingRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if provider supports the requested model
    /// </summary>
    bool SupportsModel(string model);
}
