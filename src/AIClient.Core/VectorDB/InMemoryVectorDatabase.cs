using AIClient.Abstractions;
using AIClient.Abstractions.VectorDB;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace AIClient.Core.VectorDB;

/// <summary>
/// In-memory vector database implementation
/// </summary>
public class InMemoryVectorDatabase : IVectorDatabase
{
    private readonly ConcurrentDictionary<string, VectorDocument> _documents = new();
    private readonly IEmbeddingGenerator? _embeddingGenerator;

    public InMemoryVectorDatabase(IEmbeddingGenerator? embeddingGenerator = null)
    {
        _embeddingGenerator = embeddingGenerator;
    }

    public Task<string> UpsertAsync(VectorDocument document, CancellationToken cancellationToken = default)
    {
        _documents[document.Id] = document;
        return Task.FromResult(document.Id);
    }

    public Task<List<string>> UpsertBatchAsync(IEnumerable<VectorDocument> documents, CancellationToken cancellationToken = default)
    {
        var ids = new List<string>();

        foreach (var doc in documents)
        {
            _documents[doc.Id] = doc;
            ids.Add(doc.Id);
        }

        return Task.FromResult(ids);
    }

    public async Task<VectorSearchResult> SearchAsync(VectorSearchRequest request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        float[] queryVector;

        // Generate embedding if query text is provided
        if (request.QueryVector == null && !string.IsNullOrEmpty(request.QueryText))
        {
            if (_embeddingGenerator == null)
            {
                throw new InvalidOperationException("Embedding generator required for text search");
            }

            queryVector = await _embeddingGenerator.GenerateEmbeddingAsync(request.QueryText, cancellationToken);
        }
        else if (request.QueryVector != null)
        {
            queryVector = request.QueryVector;
        }
        else
        {
            throw new ArgumentException("Either QueryVector or QueryText must be provided");
        }

        // Calculate similarities
        var scored = new List<ScoredDocument>();

        foreach (var doc in _documents.Values)
        {
            // Apply metadata filter if provided
            if (request.MetadataFilter != null && !MatchesFilter(doc.Metadata, request.MetadataFilter))
            {
                continue;
            }

            var score = CosineSimilarity(queryVector, doc.Vector);

            if (score >= request.MinimumScore)
            {
                scored.Add(new ScoredDocument
                {
                    Document = doc,
                    Score = score
                });
            }
        }

        // Sort by score and take top K
        var topResults = scored
            .OrderByDescending(x => x.Score)
            .Take(request.TopK)
            .ToList();

        stopwatch.Stop();

        return new VectorSearchResult
        {
            Results = topResults,
            TotalResults = topResults.Count,
            QueryTime = stopwatch.Elapsed
        };
    }

    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_documents.TryRemove(id, out _));
    }

    public Task<VectorDocument?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        _documents.TryGetValue(id, out var document);
        return Task.FromResult(document);
    }

    private static float CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
        {
            throw new ArgumentException("Vectors must have the same dimension");
        }

        float dotProduct = 0;
        float magnitudeA = 0;
        float magnitudeB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            magnitudeA += a[i] * a[i];
            magnitudeB += b[i] * b[i];
        }

        if (magnitudeA == 0 || magnitudeB == 0)
        {
            return 0;
        }

        return dotProduct / (float)(Math.Sqrt(magnitudeA) * Math.Sqrt(magnitudeB));
    }

    private static bool MatchesFilter(Dictionary<string, object> metadata, Dictionary<string, object> filter)
    {
        foreach (var (key, value) in filter)
        {
            if (!metadata.TryGetValue(key, out var metaValue) || !metaValue.Equals(value))
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>
/// OpenAI embedding generator
/// </summary>
public class OpenAIEmbeddingGenerator : IEmbeddingGenerator
{
    private readonly IAIClient _client;
    private readonly string _model;

    public OpenAIEmbeddingGenerator(IAIClient client, string model = "text-embedding-3-small")
    {
        _client = client;
        _model = model;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        var response = await _client.GetEmbeddingsAsync(new EmbeddingRequest
        {
            Model = _model,
            Input = new List<string> { text }
        }, cancellationToken);

        return response.Embeddings.FirstOrDefault()?.Vector ?? Array.Empty<float>();
    }

    public async Task<List<float[]>> GenerateBatchEmbeddingsAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default)
    {
        var textList = texts.ToList();
        var response = await _client.GetEmbeddingsAsync(new EmbeddingRequest
        {
            Model = _model,
            Input = textList
        }, cancellationToken);

        return response.Embeddings.Select(e => e.Vector).ToList();
    }
}

/// <summary>
/// Document chunker for splitting large documents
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

    public List<string> ChunkText(string text)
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
}