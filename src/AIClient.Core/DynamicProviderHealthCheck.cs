using AIClient.Abstractions;

namespace AIClient.Core;

/// <summary>
/// Dynamic health check that uses cheapest model from discovery
/// </summary>
public class DynamicProviderHealthCheck : IProviderHealthCheck
{
    private readonly IEnumerable<IAIProvider> _providers;
    private readonly IModelDiscovery _discovery;

    public DynamicProviderHealthCheck(
        IEnumerable<IAIProvider> providers,
        IModelDiscovery discovery)
    {
        _providers = providers ?? throw new ArgumentNullException(nameof(providers));
        _discovery = discovery ?? throw new ArgumentNullException(nameof(discovery));
    }

    // Add ProviderName property if required by another interface
    public string ProviderName => "DynamicHealthCheck";

    public async Task<Dictionary<string, ProviderHealth>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, ProviderHealth>();

        foreach (var provider in _providers)
        {
            results[provider.ProviderName] = await CheckProviderAsync(provider.ProviderName, cancellationToken);
        }

        return results;
    }
    public async Task<HealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var allResults = await CheckAllAsync(cancellationToken);

        var healthyCount = allResults.Values.Count(h => h.Status == HealthStatus.Healthy);
        var degradedCount = allResults.Values.Count(h => h.Status == HealthStatus.Degraded);
        var unhealthyCount = allResults.Values.Count(h => h.Status == HealthStatus.Unhealthy);

        var allHealthy = unhealthyCount == 0 && degradedCount == 0;
        var anyHealthy = healthyCount > 0;

        var statusDetails = new List<string>();
        foreach (var result in allResults)
        {
            if (result.Value.Status != HealthStatus.Healthy)
            {
                statusDetails.Add($"{result.Key}: {result.Value.Status}" +
                                (result.Value.ErrorMessage != null ? $" - {result.Value.ErrorMessage}" : ""));
            }
        }

        string message;
        if (allHealthy)
        {
            message = $"All {allResults.Count} providers are healthy";
        }
        else if (anyHealthy)
        {
            message = $"Partially healthy: {healthyCount} healthy, {degradedCount} degraded, {unhealthyCount} unhealthy. " +
                     $"Issues: {string.Join("; ", statusDetails)}";
        }
        else
        {
            message = $"All providers unhealthy: {string.Join("; ", statusDetails)}";
        }

        return new HealthCheckResult
        {
            IsHealthy = allHealthy,
            Message = message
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
