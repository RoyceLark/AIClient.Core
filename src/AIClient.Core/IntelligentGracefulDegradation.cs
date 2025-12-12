namespace AIClient.Core;

using AIClient.Abstractions;
using System.Collections.Concurrent;

/// <summary>
/// Intelligent graceful degradation that builds fallback chains dynamically
/// </summary>
public class IntelligentGracefulDegradation : IGracefulDegradation
{
    private readonly IModelDiscovery _discovery;
    private readonly IAIClient _client;
    private readonly ConcurrentDictionary<string, string[]> _fallbackCache = new();

    public IntelligentGracefulDegradation(IModelDiscovery discovery, IAIClient client)
    {
        _discovery = discovery ?? throw new ArgumentNullException(nameof(discovery));
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public async Task<T> ExecuteWithFallbackAsync<T>(
        Func<CancellationToken, Task<T>> action,
        Func<Exception, bool> shouldFallback,
        CancellationToken cancellationToken = default)
    {
        var exceptions = new List<Exception>();

        try
        {
            return await action(cancellationToken);
        }
        catch (Exception ex)
        {
            exceptions.Add(ex);
            if (!shouldFallback(ex))
            {
                throw;
            }

            // If no fallback worked, throw aggregate exception
            throw new AggregateException("All fallback attempts failed", exceptions);
        }
    }

    public async Task<ChatResponse> ExecuteWithDegradationAsync(
     ChatRequest request,
     CancellationToken cancellationToken = default)
    {
        var fallbacks = await GetFallbackChainAsync(request.Model, cancellationToken);
        var exceptions = new List<Exception>();

        foreach (var fallbackModel in fallbacks)
        {
            try
            {
                var degradedRequest = new ChatRequest
                {
                    Model = fallbackModel,
                    Messages = request.Messages,
                    MaxTokens = await GetDegradedMaxTokensAsync(request.Model, fallbackModel, request.MaxTokens, cancellationToken),
                    Temperature = GetDegradedTemperature(request.Temperature),
                    TopP = request.TopP,
                    StopSequences = request.StopSequences,
                    User = request.User
                };

                return await _client.ChatCompletionAsync(degradedRequest, cancellationToken);
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
                // Continue to next fallback
            }
        }

        throw new AggregateException($"All fallback attempts failed for model {request.Model}", exceptions);
    }

    public string[] GetFallbackChain(string primaryModel)
    {
        // Synchronous version - return cached or build synchronously
        if (_fallbackCache.TryGetValue(primaryModel, out var cached))
        {
            return cached;
        }

        // Build synchronously (blocking)
        var chain = GetFallbackChainAsync(primaryModel, CancellationToken.None).GetAwaiter().GetResult();
        return chain;
    }
    

    public async Task<string[]> GetFallbackChainAsync(string primaryModel, CancellationToken cancellationToken = default)
    {
        // Check cache
        if (_fallbackCache.TryGetValue(primaryModel, out var cached))
        {
            return cached;
        }

        // Build chain dynamically
        var chain = await BuildFallbackChainAsync(primaryModel, cancellationToken);
        _fallbackCache[primaryModel] = chain;
        return chain;
    }

    public bool CanDegrade(ChatRequest request)
    {
        return !string.IsNullOrEmpty(request.Model);
    }

    public void ClearCache()
    {
        _fallbackCache.Clear();
    }

    private async Task<string[]> BuildFallbackChainAsync(string primaryModel, CancellationToken cancellationToken)
    {
        // Extract provider
        var provider = ExtractProvider(primaryModel);
        if (string.IsNullOrEmpty(provider))
        {
            return new[] { primaryModel };
        }

        // Get primary model info
        var primaryInfo = await _discovery.GetModelInfoAsync(provider, primaryModel, cancellationToken);
        if (primaryInfo == null)
        {
            return new[] { primaryModel };
        }

        // Get all models from same provider
        var allModels = await _discovery.GetAvailableModelsAsync(provider, cancellationToken);

        // Build fallback chain:
        // 1. Same capabilities, cheaper
        // 2. Similar capabilities, much cheaper
        // 3. Different provider, similar capabilities
        var chain = new List<string> { primaryModel };

        // Same provider, same capabilities, cheaper
        var sameCapsCheaper = allModels
            .Where(m => m.Id != primaryModel &&
                       HasSameCapabilities(m.Capabilities, primaryInfo.Capabilities) &&
                       m.Pricing != null && primaryInfo.Pricing != null &&
                       m.Pricing.PromptPricePer1K < primaryInfo.Pricing.PromptPricePer1K)
            .OrderBy(m => m.Pricing!.PromptPricePer1K)
            .Take(2)
            .Select(m => m.Id);

        chain.AddRange(sameCapsCheaper);

        // Same provider, reduced capabilities, much cheaper
        var reducedCaps = allModels
            .Where(m => !chain.Contains(m.Id) &&
                       HasMinimalCapabilities(m.Capabilities, primaryInfo.Capabilities) &&
                       m.Pricing != null && primaryInfo.Pricing != null &&
                       m.Pricing.PromptPricePer1K < primaryInfo.Pricing.PromptPricePer1K * 0.5m)
            .OrderBy(m => m.Pricing!.PromptPricePer1K)
            .Take(1)
            .Select(m => m.Id);

        chain.AddRange(reducedCaps);

        // Cross-provider fallbacks
        var otherProviders = new[] { "openai", "anthropic", "gemini" }.Where(p => p != provider);
        foreach (var otherProvider in otherProviders)
        {
            try
            {
                var otherModels = await _discovery.GetAvailableModelsAsync(otherProvider, cancellationToken);
                var crossProvider = otherModels
                    .Where(m => HasMinimalCapabilities(m.Capabilities, primaryInfo.Capabilities))
                    .OrderBy(m => m.Pricing?.PromptPricePer1K ?? decimal.MaxValue)
                    .FirstOrDefault();

                if (crossProvider != null)
                {
                    chain.Add(crossProvider.Id);
                }
            }
            catch
            {
                // Skip provider if discovery fails
            }
        }

        return chain.ToArray();
    }

    private async Task<int?> GetDegradedMaxTokensAsync(
        string fromModel,
        string toModel,
        int? originalMaxTokens,
        CancellationToken cancellationToken)
    {
        if (originalMaxTokens == null) return null;

        var provider = ExtractProvider(toModel);
        var toInfo = await _discovery.GetModelInfoAsync(provider, toModel, cancellationToken);

        if (toInfo == null) return (int)(originalMaxTokens * 0.75);

        // Respect target model's limits
        var degraded = (int)(originalMaxTokens * 0.75);
        if (toInfo.Limits.MaxOutputTokens.HasValue)
        {
            return Math.Min(degraded, toInfo.Limits.MaxOutputTokens.Value);
        }

        return degraded;
    }

    private double? GetDegradedTemperature(double? originalTemperature)
    {
        if (originalTemperature == null) return null;
        return Math.Max(0.1, originalTemperature.Value * 0.9);
    }

    private string ExtractProvider(string modelId)
    {
        if (modelId.StartsWith("gpt-")) return "openai";
        if (modelId.StartsWith("claude-")) return "anthropic";
        if (modelId.StartsWith("gemini-")) return "gemini";
        return string.Empty;
    }

    private bool HasSameCapabilities(ModelCapabilities a, ModelCapabilities b)
    {
        return a.Chat == b.Chat &&
               a.Vision == b.Vision &&
               a.Audio == b.Audio &&
               a.FunctionCalling == b.FunctionCalling;
    }

    private bool HasMinimalCapabilities(ModelCapabilities model, ModelCapabilities required)
    {
        // Must at least support chat if required
        if (required.Chat && !model.Chat) return false;

        // Other capabilities are nice-to-have
        return true;
    }
}