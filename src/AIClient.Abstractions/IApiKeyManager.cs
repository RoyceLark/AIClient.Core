namespace AIClient.Abstractions;

/// <summary>
/// Manages API key rotation
/// </summary>
public interface IApiKeyManager
{
    /// <summary>
    /// Get next API key using rotation strategy
    /// </summary>
    string GetNextKey(string provider);

    /// <summary>
    /// Mark key as rate limited
    /// </summary>
    void MarkKeyAsRateLimited(string provider, string apiKey, TimeSpan cooldown);

    /// <summary>
    /// Register API keys for a provider
    /// </summary>
    void RegisterKeys(string provider, string[] apiKeys, RotationStrategy strategy = RotationStrategy.RoundRobin);

    /// <summary>
    /// Get key statistics
    /// </summary>
    ApiKeyStatistics GetStatistics(string provider);
}

public enum RotationStrategy
{
    RoundRobin,
    LeastUsed,
    Random
}

public class ApiKeyStatistics
{
    public int TotalKeys { get; init; }
    public int AvailableKeys { get; init; }
    public int RateLimitedKeys { get; init; }
    public Dictionary<string, int> UsageByKey { get; init; } = new();
}
