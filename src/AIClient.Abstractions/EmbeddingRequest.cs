namespace AIClient.Abstractions;

/// <summary>
/// Request for generating embeddings
/// </summary>
public class EmbeddingRequest
{
    /// <summary>
    /// Input text or texts to embed
    /// </summary>
    public List<string> Inputs { get; init; }

    /// <summary>
    /// Model identifier for embeddings
    /// </summary>
    public required string Model { get; init; }

    /// <summary>
    /// Optional user identifier
    /// </summary>
    public string? User { get; init; }
    public object Input { get; set; }
}
