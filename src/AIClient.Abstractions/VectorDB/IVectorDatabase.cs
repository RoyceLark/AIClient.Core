namespace AIClient.Abstractions.VectorDB;

/// <summary>
/// Vector database interface
/// </summary>
public interface IVectorDatabase
{
    Task<string> UpsertAsync(VectorDocument document, CancellationToken cancellationToken = default);
    Task<List<string>> UpsertBatchAsync(IEnumerable<VectorDocument> documents, CancellationToken cancellationToken = default);
    Task<VectorSearchResult> SearchAsync(VectorSearchRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
    Task<VectorDocument?> GetAsync(string id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Vector document
/// </summary>
public class VectorDocument
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public float[] Vector { get; set; } = Array.Empty<float>();
    public string Content { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Vector search request
/// </summary>
public class VectorSearchRequest
{
    public float[]? QueryVector { get; set; }
    public string? QueryText { get; set; }
    public int TopK { get; set; } = 10;
    public Dictionary<string, object>? MetadataFilter { get; set; }
    public float MinimumScore { get; set; } = 0.0f;
}

/// <summary>
/// Vector search result
/// </summary>
public class VectorSearchResult
{
    public List<ScoredDocument> Results { get; set; } = new();
    public int TotalResults { get; set; }
    public TimeSpan QueryTime { get; set; }
}

/// <summary>
/// Document with similarity score
/// </summary>
public class ScoredDocument
{
    public VectorDocument Document { get; set; } = new();
    public float Score { get; set; }
}

/// <summary>
/// Vector database provider types
/// </summary>
public enum VectorDBProvider
{
    InMemory,
    Pinecone,
    Weaviate,
    Qdrant,
    Milvus,
    ChromaDB
}

/// <summary>
/// Vector database configuration
/// </summary>
public class VectorDBConfig
{
    public VectorDBProvider Provider { get; set; } = VectorDBProvider.InMemory;
    public string? ApiKey { get; set; }
    public string? Endpoint { get; set; }
    public string? IndexName { get; set; }
    public int Dimension { get; set; } = 1536; // OpenAI embedding dimension
    public string? MetricType { get; set; } = "cosine"; // cosine, euclidean, dotProduct
    public string? EmbeddingModel { get; set; }
}

/// <summary>
/// Embedding generator interface
/// </summary>
public interface IEmbeddingGenerator
{
    Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default);
    Task<List<float[]>> GenerateBatchEmbeddingsAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default);
}