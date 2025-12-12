using AIClient.Abstractions;
using Microsoft.Extensions.Caching.Memory;

namespace AIClient.Core;

public class SemanticCache : MemoryResponseCache, ISemanticCache
{
    private readonly SemanticCacheOptions _semanticOptions;
    private readonly Dictionary<string, float[]> _embeddings = new();

    public SemanticCache(IMemoryCache cache, SemanticCacheOptions options)
        : base(cache, options)
    {
        _semanticOptions = options;
    }

    public async Task<ChatResponse?> GetSimilarAsync(
        ChatRequest request,
        double similarityThreshold,
        CancellationToken cancellationToken = default)
    {
        if (!_semanticOptions.UseEmbeddings)
            return await GetAsync(GenerateCacheKey(request), cancellationToken);

        var requestText = string.Join(" ", request.Messages.Select(m => m.Content));
        var requestEmbedding = await GenerateEmbeddingAsync(requestText, cancellationToken);

        // Find most similar cached entry
        var mostSimilar = _embeddings
            .Select(kvp => new { Key = kvp.Key, Similarity = CosineSimilarity(requestEmbedding, kvp.Value) })
            .Where(x => x.Similarity >= similarityThreshold)
            .OrderByDescending(x => x.Similarity)
            .FirstOrDefault();

        if (mostSimilar != null)
        {
            return await GetAsync(mostSimilar.Key, cancellationToken);
        }

        return null;
    }

    private async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken)
    {
        // Simplified - in production, call actual embedding API
        return text.Select(c => (float)c).Take(100).ToArray();
    }

    private double CosineSimilarity(float[] a, float[] b)
    {
        var dotProduct = a.Zip(b, (x, y) => x * y).Sum();
        var magnitudeA = Math.Sqrt(a.Sum(x => x * x));
        var magnitudeB = Math.Sqrt(b.Sum(x => x * x));
        return dotProduct / (magnitudeA * magnitudeB);
    }
}
