namespace AIClient.Abstractions;

/// <summary>
/// Cache for AI responses
/// </summary>
public interface IResponseCache
{
    /// <summary>
    /// Try to get cached response
    /// </summary>
    Task<ChatResponse?> GetAsync(
        string cacheKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Store response in cache
    /// </summary>
    Task SetAsync(
        string cacheKey,
        ChatResponse response,
        TimeSpan expiration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generate cache key from request
    /// </summary>
    string GenerateCacheKey(ChatRequest request);
   
    /// <summary>
    /// Clear cache
    /// </summary>
    Task ClearAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Response cache options
/// </summary>
public class ResponseCacheOptions
{
    public TimeSpan DefaultExpiration { get; init; } = TimeSpan.FromMinutes(5);
    public int MaxCacheSize { get; init; } = 1000;
    public bool Enabled { get; init; } = true;

}