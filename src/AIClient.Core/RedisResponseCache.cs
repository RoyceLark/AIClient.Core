using AIClient.Abstractions;
using System.Text.Json;

namespace AIClient.Core;

public class RedisResponseCache : IDistributedResponseCache
{
    private readonly DistributedCacheOptions _options;
    private readonly Dictionary<string, (ChatResponse Response, DateTime Expiry)> _mockRedis = new();

    public RedisResponseCache(DistributedCacheOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<ChatResponse?> GetAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        var key = _options.KeyPrefix + cacheKey;
        
        if (_mockRedis.TryGetValue(key, out var cached))
        {
            if (cached.Expiry > DateTime.UtcNow)
            {
                return Task.FromResult<ChatResponse?>(cached.Response);
            }
            _mockRedis.Remove(key);
        }
        
        return Task.FromResult<ChatResponse?>(null);
    }

    public Task SetAsync(
        string cacheKey,
        ChatResponse response,
        TimeSpan expiration,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled) return Task.CompletedTask;

        var key = _options.KeyPrefix + cacheKey;
        var exp = expiration == TimeSpan.Zero ? _options.DefaultExpiration : expiration;
        
        _mockRedis[key] = (response, DateTime.UtcNow.Add(exp));
        return Task.CompletedTask;
    }

    public string GenerateCacheKey(ChatRequest request)
    {
        var keyData = new { request.Model, request.Messages, request.Temperature };
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(keyData)));
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _mockRedis.Clear();
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        var fullKey = _options.KeyPrefix + key;
        return Task.FromResult(_mockRedis.ContainsKey(fullKey));
    }

    public Task<long> GetCacheSizeAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult((long)_mockRedis.Count);
    }
}
