namespace AIClient.Abstractions;

public interface IDistributedResponseCache : IResponseCache
{
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
    Task<long> GetCacheSizeAsync(CancellationToken cancellationToken = default);
}

public class DistributedCacheOptions 
{
    public string ConnectionString { get; init; } = "localhost:6379";
    public string KeyPrefix { get; init; } = "coreai:";
    public int DatabaseIndex { get; init; } = 0;
    public TimeSpan DefaultExpiration { get; init; } = TimeSpan.FromMinutes(5);
    public bool Enabled { get; init; } = true;

}
