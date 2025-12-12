namespace AIClient.Abstractions;

/// <summary>
/// Configuration for an AI provider
/// </summary>
public class ProviderConfig
{
    /// <summary>
    /// Provider name (openai, anthropic, gemini, ollama, etc.)
    /// </summary>
    public required string ProviderName { get; init; }

    /// <summary>
    /// API key (if required)
    /// </summary>
    public string? ApiKey { get; init; }

    /// <summary>
    /// Base URL for API endpoint
    /// </summary>
    public string? BaseUrl { get; init; }

    /// <summary>
    /// Default model to use
    /// </summary>
    public string? DefaultModel { get; init; }

    /// <summary>
    /// Request timeout in seconds
    /// </summary>
    public int TimeoutSeconds { get; init; } = 60;

    /// <summary>
    /// Maximum retry attempts
    /// </summary>
    public int MaxRetries { get; init; } = 3;

    /// <summary>
    /// Additional provider-specific settings
    /// </summary>
    public Dictionary<string, object>? AdditionalSettings { get; init; }
}

/// <summary>
/// Provider health status
/// </summary>
public class ProviderHealth
{
    public string Provider { get; init; } = string.Empty;
    public HealthStatus Status { get; init; }
    public TimeSpan ResponseTime { get; init; }
    public DateTime CheckedAt { get; init; } = DateTime.UtcNow;
    public string? ErrorMessage { get; init; }
    public bool IsHealthy { get; set; }
    public string Error { get; set; }
    public DateTime LastCheck { get; set; }
    public string Description { get; set; }
}