namespace AIClient.Abstractions;

public interface ISemanticCache : IResponseCache
{
    Task<ChatResponse?> GetSimilarAsync(
        ChatRequest request,
        double similarityThreshold,
        CancellationToken cancellationToken = default);
}

public class SemanticCacheOptions : CacheOptions
{
    public double SimilarityThreshold { get; init; } = 0.95;
    public bool UseEmbeddings { get; init; } = true;
    public string EmbeddingModel { get; init; } = "text-embedding-3-small";
}
