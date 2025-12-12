namespace AIClient.Abstractions;

/// <summary>
/// Base cache options
/// </summary>
public class CacheOptions
{
    public TimeSpan DefaultExpiration { get; init; } = TimeSpan.FromMinutes(5);
    public int MaxCacheSize { get; init; } = 1000;
    public bool Enabled { get; init; } = true;
    public TimeSpan Expiration { get; init; } = TimeSpan.FromHours(1);
}