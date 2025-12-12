namespace AIClient.Abstractions;

/// <summary>
/// Response containing embeddings
/// </summary>
public class EmbeddingResponse
{
    /// <summary>
    /// Generated embeddings
    /// </summary>
    public required List<Embedding> Embeddings { get; init; }

    /// <summary>
    /// Model used
    /// </summary>
    public required string Model { get; init; }

    /// <summary>
    /// Token usage
    /// </summary>
    public TokenUsage? Usage { get; init; }
    public string Provider { get; set; }
}

/// <summary>
/// Single embedding vector
/// </summary>
public class Embedding
{
    /// <summary>
    /// Index in the request
    /// </summary>
    public int Index { get; init; }

    /// <summary>
    /// Embedding vector
    /// </summary>
    public required float[] Vector { get; init; }
}
