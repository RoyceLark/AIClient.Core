using AIClient.Abstractions;
using AIClient.Abstractions.RAG;
using AIClient.Abstractions.VectorDB;
using System.Diagnostics;
using System.Text;

namespace AIClient.Core.RAG;

/// <summary>
/// RAG engine implementation
/// </summary>
public class RAGEngine : IRAGEngine
{
    private readonly IAIClient _client;
    private readonly IVectorDatabase _vectorDB;
    private readonly IEmbeddingGenerator _embeddingGenerator;
    private readonly RAGConfig _config;
    private readonly DocumentChunker _chunker;

    public RAGEngine(
        IAIClient client,
        IVectorDatabase vectorDB,
        IEmbeddingGenerator embeddingGenerator,
        RAGConfig? config = null)
    {
        _client = client;
        _vectorDB = vectorDB;
        _embeddingGenerator = embeddingGenerator;
        _config = config ?? new RAGConfig();
        _chunker = new DocumentChunker(_config.ChunkSize, _config.ChunkOverlap);
    }

    public async Task<RAGResponse> QueryAsync(RAGRequest request, CancellationToken cancellationToken = default)
    {
        var retrievalStopwatch = Stopwatch.StartNew();

        // Generate embedding for query
        var queryEmbedding = await _embeddingGenerator.GenerateEmbeddingAsync(request.Query, cancellationToken);

        // Retrieve relevant documents
        var searchResult = await _vectorDB.SearchAsync(new VectorSearchRequest
        {
            QueryVector = queryEmbedding,
            TopK = request.TopK,
            MetadataFilter = request.MetadataFilter
        }, cancellationToken);

        retrievalStopwatch.Stop();

        // Build context from retrieved documents
        var context = BuildContext(searchResult.Results);

        // Generate answer
        var generationStopwatch = Stopwatch.StartNew();

        var systemPrompt = request.SystemPrompt ?? _config.DefaultSystemPrompt;
        var prompt = $@"{systemPrompt}

Context:
{context}

Question: {request.Query}

Answer:";

        var response = await _client.ChatCompletionAsync(new ChatRequest
        {
            Model = request.Model,
            Messages = new List<ChatMessage>
            {
                new() { Role = "system", Content = systemPrompt },
                new() { Role = "user", Content = $"Context:\n{context}\n\nQuestion: {request.Query}" }
            }
        }, cancellationToken);

        generationStopwatch.Stop();

        return new RAGResponse
        {
            Answer = response.Content,
            Sources = request.IncludeSources ? searchResult.Results.Select(r => new RetrievedDocument
            {
                Id = r.Document.Id,
                Content = r.Document.Content,
                RelevanceScore = r.Score,
                Metadata = r.Document.Metadata
            }).ToList() : new List<RetrievedDocument>(),
            RetrievalTime = retrievalStopwatch.Elapsed,
            GenerationTime = generationStopwatch.Elapsed
        };
    }

    public async Task<string> IndexDocumentAsync(string content, Dictionary<string, object>? metadata = null, CancellationToken cancellationToken = default)
    {
        // Chunk the document
        var chunks = _chunker.ChunkDocument(content, metadata);

        // Generate embeddings for each chunk
        var texts = chunks.Select(c => c.Content).ToList();
        var embeddings = await _embeddingGenerator.GenerateBatchEmbeddingsAsync(texts, cancellationToken);

        // Create vector documents
        for (int i = 0; i < chunks.Count; i++)
        {
            chunks[i].Vector = embeddings[i];
        }

        // Upsert to vector database
        var ids = await _vectorDB.UpsertBatchAsync(chunks, cancellationToken);

        return ids.FirstOrDefault() ?? string.Empty;
    }

    public async Task<List<string>> IndexDocumentsAsync(IEnumerable<string> contents, CancellationToken cancellationToken = default)
    {
        var ids = new List<string>();

        foreach (var content in contents)
        {
            var id = await IndexDocumentAsync(content, null, cancellationToken);
            ids.Add(id);
        }

        return ids;
    }

    private string BuildContext(List<ScoredDocument> documents)
    {
        var sb = new StringBuilder();

        for (int i = 0; i < documents.Count; i++)
        {
            sb.AppendLine($"[Source {i + 1}] (Relevance: {documents[i].Score:F2})");
            sb.AppendLine(documents[i].Document.Content);
            sb.AppendLine();
        }

        return sb.ToString();
    }
}

/// <summary>
/// Document chunker helper
/// </summary>
public class DocumentChunker
{
    private readonly int _chunkSize;
    private readonly int _chunkOverlap;

    public DocumentChunker(int chunkSize = 1000, int chunkOverlap = 200)
    {
        _chunkSize = chunkSize;
        _chunkOverlap = chunkOverlap;
    }

    public List<VectorDocument> ChunkDocument(string content, Dictionary<string, object>? metadata = null)
    {
        var chunks = ChunkText(content);
        var documents = new List<VectorDocument>();

        for (int i = 0; i < chunks.Count; i++)
        {
            var doc = new VectorDocument
            {
                Content = chunks[i],
                Metadata = new Dictionary<string, object>(metadata ?? new())
                {
                    ["chunk_index"] = i,
                    ["total_chunks"] = chunks.Count
                }
            };

            documents.Add(doc);
        }

        return documents;
    }

    private List<string> ChunkText(string text)
    {
        var chunks = new List<string>();
        var start = 0;

        while (start < text.Length)
        {
            var length = Math.Min(_chunkSize, text.Length - start);
            var chunk = text.Substring(start, length);
            chunks.Add(chunk);

            start += _chunkSize - _chunkOverlap;

            if (start >= text.Length)
            {
                break;
            }
        }

        return chunks;
    }
}

/// <summary>
/// Text file document loader
/// </summary>
public class TextFileLoader : IDocumentLoader
{
    public async Task<List<Document>> LoadAsync(string source, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(source))
        {
            throw new FileNotFoundException($"File not found: {source}");
        }

        var content = await File.ReadAllTextAsync(source, cancellationToken);

        return new List<Document>
        {
            new Document
            {
                Content = content,
                Source = source,
                Metadata = new Dictionary<string, object>
                {
                    ["filename"] = Path.GetFileName(source),
                    ["file_type"] = Path.GetExtension(source)
                }
            }
        };
    }
}

/// <summary>
/// Directory document loader
/// </summary>
public class DirectoryLoader : IDocumentLoader
{
    private readonly string _pattern;

    public DirectoryLoader(string pattern = "*.txt")
    {
        _pattern = pattern;
    }

    public async Task<List<Document>> LoadAsync(string source, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(source))
        {
            throw new DirectoryNotFoundException($"Directory not found: {source}");
        }

        var documents = new List<Document>();
        var files = Directory.GetFiles(source, _pattern, SearchOption.AllDirectories);

        foreach (var file in files)
        {
            var content = await File.ReadAllTextAsync(file, cancellationToken);

            documents.Add(new Document
            {
                Content = content,
                Source = file,
                Metadata = new Dictionary<string, object>
                {
                    ["filename"] = Path.GetFileName(file),
                    ["file_type"] = Path.GetExtension(file),
                    ["directory"] = Path.GetDirectoryName(file) ?? string.Empty
                }
            });
        }

        return documents;
    }
}

/// <summary>
/// Simple reranker based on relevance scores
/// </summary>
public class ScoreBasedReranker : IReranker
{
    public Task<List<RetrievedDocument>> Rerank(string query, List<RetrievedDocument> documents, CancellationToken cancellationToken = default)
    {
        // Already sorted by score in vector search
        return Task.FromResult(documents);
    }
}