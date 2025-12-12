namespace AIClient.Abstractions.RAG;

/// <summary>
/// RAG (Retrieval-Augmented Generation) engine interface
/// </summary>
public interface IRAGEngine
{
    Task<RAGResponse> QueryAsync(RAGRequest request, CancellationToken cancellationToken = default);
    Task<string> IndexDocumentAsync(string content, Dictionary<string, object>? metadata = null, CancellationToken cancellationToken = default);
    Task<List<string>> IndexDocumentsAsync(IEnumerable<string> contents, CancellationToken cancellationToken = default);
}

/// <summary>
/// RAG request
/// </summary>
public class RAGRequest
{
    public string Query { get; set; } = string.Empty;
    public int TopK { get; set; } = 5;
    public string Model { get; set; } = "gpt-4o";
    public Dictionary<string, object>? MetadataFilter { get; set; }
    public bool IncludeSources { get; set; } = true;
    public string? SystemPrompt { get; set; }
}

/// <summary>
/// RAG response
/// </summary>
public class RAGResponse
{
    public string Answer { get; set; } = string.Empty;
    public List<RetrievedDocument> Sources { get; set; } = new();
    public int TokensUsed { get; set; }
    public TimeSpan RetrievalTime { get; set; }
    public TimeSpan GenerationTime { get; set; }
}

/// <summary>
/// Retrieved document with score
/// </summary>
public class RetrievedDocument
{
    public string Id { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public float RelevanceScore { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Document loader interface
/// </summary>
public interface IDocumentLoader
{
    Task<List<Document>> LoadAsync(string source, CancellationToken cancellationToken = default);
}

/// <summary>
/// Document representation
/// </summary>
public class Document
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Content { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
    public string Source { get; set; } = string.Empty;
}

/// <summary>
/// RAG configuration
/// </summary>
public class RAGConfig
{
    public int ChunkSize { get; set; } = 1000;
    public int ChunkOverlap { get; set; } = 200;
    public int TopK { get; set; } = 5;
    public string DefaultModel { get; set; } = "gpt-4o";
    public string EmbeddingModel { get; set; } = "text-embedding-3-small";
    public string DefaultSystemPrompt { get; set; } = "You are a helpful assistant. Answer the question based on the provided context.";
}

/// <summary>
/// Reranker interface for improving retrieval results
/// </summary>
public interface IReranker
{
    Task<List<RetrievedDocument>> Rerank(string query, List<RetrievedDocument> documents, CancellationToken cancellationToken = default);
}