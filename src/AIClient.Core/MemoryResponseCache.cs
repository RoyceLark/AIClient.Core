using AIClient.Abstractions;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AIClient.Core;

/// <summary>
/// In-memory cache for AI responses
/// </summary>
public class MemoryResponseCache : IResponseCache
{
    private readonly IMemoryCache _cache;
    private readonly CacheOptions _options;
    private SemanticCacheOptions options;
    private ResponseCacheOptions options1;

    public MemoryResponseCache(IMemoryCache cache, CacheOptions options)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public MemoryResponseCache(IMemoryCache cache, SemanticCacheOptions options)
    {
        _cache = cache;
        this.options = options;
    }

    public MemoryResponseCache(ResponseCacheOptions options1)
    {
        this.options1 = options1;
    }

    public Task<ChatResponse?> GetAsync(
        string cacheKey,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
            return Task.FromResult<ChatResponse?>(null);

        _cache.TryGetValue(cacheKey, out ChatResponse? response);
        return Task.FromResult(response);
    }

    public Task SetAsync(
        string cacheKey,
        ChatResponse response,
        TimeSpan expiration,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
            return Task.CompletedTask;

        var cacheExpiration = expiration == TimeSpan.Zero 
            ? _options.DefaultExpiration 
            : expiration;

        _cache.Set(cacheKey, response, cacheExpiration);
        return Task.CompletedTask;
    }

    public string GenerateCacheKey(ChatRequest request)
    {
        var keyData = new
        {
            request.Model,
            Messages = request.Messages.Select(m => new { m.Role, m.Content }),
            request.Temperature,
            request.MaxTokens,
            request.TopP,
            request.JsonMode
        };

        var json = JsonSerializer.Serialize(keyData);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        
        return Convert.ToBase64String(hash);
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

/// <summary>
/// Cache configuration options
/// </summary>
public class CacheOptions
{
    public bool Enabled { get; init; } = true;
    public TimeSpan DefaultExpiration { get; init; } = TimeSpan.FromMinutes(5);
    public int MaxCacheSize { get; init; } = 1000;
}
