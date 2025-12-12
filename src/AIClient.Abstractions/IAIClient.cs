namespace AIClient.Abstractions;

/// <summary>
/// Unified AI client interface
/// </summary>
public interface IAIClient
{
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
    /// Get list of available providers
    /// </summary>
    IEnumerable<string> GetAvailableProviders();

    /// <summary>
    /// Set preferred provider for next request
    /// </summary>
    void SetPreferredProvider(string providerName);
}
