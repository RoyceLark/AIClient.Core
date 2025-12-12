using AIClient.Abstractions;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace AIClient.Core;

/// <summary>
/// Health check implementation for providers
/// </summary>
public class ProviderHealthCheck : IProviderHealthCheck
{
    private readonly IAIProvider _provider;
    private readonly ILogger<ProviderHealthCheck> _logger;

    private readonly IEnumerable<IAIProvider> _providers;
    private readonly IModelDiscovery _discovery;


    public string ProviderName => _provider.ProviderName;

    public ProviderHealthCheck(IAIProvider provider, ILogger<ProviderHealthCheck> logger)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<HealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var checkedAt = DateTime.UtcNow;

        try
        {
            // Try a minimal request to check provider health
            var testRequest = new ChatRequest
            {
                Model = GetTestModel(),
                Messages = new List<ChatMessage>
                {
                    ChatMessage.User("ping")
                },
                MaxTokens = 5
            };

            await _provider.ChatCompletionAsync(testRequest, cancellationToken);
            
            stopwatch.Stop();

            _logger.LogInformation(
                "Health check passed for {Provider} in {Ms}ms",
                ProviderName, stopwatch.ElapsedMilliseconds);

            return new HealthCheckResult
            {
                ProviderName = ProviderName,
                Status = stopwatch.Elapsed < TimeSpan.FromSeconds(5) 
                    ? HealthStatus.Healthy 
                    : HealthStatus.Degraded,
                Description = stopwatch.Elapsed < TimeSpan.FromSeconds(5)
                    ? "Provider is healthy"
                    : "Provider is slow but responsive",
                ResponseTime = stopwatch.Elapsed,
                CheckedAt = checkedAt,
                Data = new Dictionary<string, object>
                {
                    ["responseTimeMs"] = stopwatch.ElapsedMilliseconds
                }
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            _logger.LogError(ex, "Health check failed for {Provider}", ProviderName);

            return new HealthCheckResult
            {
                ProviderName = ProviderName,
                Status = HealthStatus.Unhealthy,
                Description = $"Provider is unhealthy: {ex.Message}",
                ResponseTime = stopwatch.Elapsed,
                CheckedAt = checkedAt,
                Data = new Dictionary<string, object>
                {
                    ["error"] = ex.Message,
                    ["exceptionType"] = ex.GetType().Name
                }
            };
        }
    }

    private string GetTestModel()
    {
        // Return a lightweight model based on provider
        return ProviderName.ToLowerInvariant() switch
        {
            "openai" => "gpt-3.5-turbo",
            "anthropic" => "claude-3-haiku-20240307",
            "gemini" => "gemini-1.5-flash",
            "ollama" => "llama2",
            _ => "default"
        };
    }

    public async Task<ProviderHealth> CheckProviderAsync(string providerName, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;

        try
        {
            var models = await _discovery.GetAvailableModelsAsync(providerName, cancellationToken);
            var cheapestModel = models
                .Where(m => m.Capabilities.Chat && m.Pricing != null)
                .OrderBy(m => m.Pricing!.PromptPricePer1K)
                .FirstOrDefault();

            if (cheapestModel == null)
            {
                return new ProviderHealth
                {
                    Provider = providerName,
                    Status = HealthStatus.Unhealthy,
                    ResponseTime = DateTime.UtcNow - startTime,
                    ErrorMessage = "No models available"
                };
            }

            var provider = _providers.FirstOrDefault(p => p.ProviderName == providerName);
            if (provider == null)
            {
                return new ProviderHealth
                {
                    Provider = providerName,
                    Status = HealthStatus.Unhealthy,
                    ResponseTime = DateTime.UtcNow - startTime,
                    ErrorMessage = "Provider not found"
                };
            }

            var testRequest = new ChatRequest
            {
                Model = cheapestModel.Id,
                Messages = new List<ChatMessage>
                {
                    new ChatMessage { Role = "user", Content = "test" }
                },
                MaxTokens = 5
            };

            await provider.ChatCompletionAsync(testRequest, cancellationToken);

            var responseTime = DateTime.UtcNow - startTime;

            return new ProviderHealth
            {
                Provider = providerName,
                Status = responseTime.TotalSeconds < 5 ? HealthStatus.Healthy : HealthStatus.Degraded,
                ResponseTime = responseTime
            };
        }
        catch (Exception ex)
        {
            return new ProviderHealth
            {
                Provider = providerName,
                Status = HealthStatus.Unhealthy,
                ResponseTime = DateTime.UtcNow - startTime,
                ErrorMessage = ex.Message
            };
        }
    }
}
