using AIClient.Abstractions;
using Microsoft.Extensions.Logging;

namespace AIClient.Core;

/// <summary>
/// Main AI client façade that routes requests to appropriate providers
/// </summary>
public class AIClientImplementation : IAIClient
{
    private readonly IEnumerable<IAIProvider> _providers;
    private readonly ILogger<AIClientImplementation> _logger;
    private string? _preferredProvider;

    public AIClientImplementation(
        IEnumerable<IAIProvider> providers,
        ILogger<AIClientImplementation> logger)
    {
        _providers = providers ?? throw new ArgumentNullException(nameof(providers));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        if (!_providers.Any())
        {
            throw new InvalidOperationException("At least one AI provider must be registered");
        }
    }

    public async Task<ChatResponse> ChatCompletionAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        var provider = SelectProvider(request.Model);
        
        try
        {
            _logger.LogInformation(
                "Executing chat completion with provider {Provider} and model {Model}",
                provider.ProviderName, request.Model);
            
            return await provider.ChatCompletionAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Chat completion failed with provider {Provider}", provider.ProviderName);
            
            // Attempt fallback to next available provider
            var fallbackProvider = GetFallbackProvider(provider.ProviderName, request.Model);
            if (fallbackProvider != null)
            {
                _logger.LogWarning(
                    "Attempting fallback from {Primary} to {Fallback}",
                    provider.ProviderName, fallbackProvider.ProviderName);
                
                return await fallbackProvider.ChatCompletionAsync(request, cancellationToken);
            }

            throw new AIProviderException(
                $"Chat completion failed and no fallback provider available", ex);
        }
    }
    //public async Task<EmbeddingResponse> GetEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
    //{
    //    var provider = GetProvider(request.Model);
    //    return await provider.GetEmbeddingsAsync(request, cancellationToken);
    //}

    private IAIProvider GetProvider(string model)
    {
        // Simple model prefix matching
        if (model.StartsWith("gpt-")) return GetProviderByName("openai");
        if (model.StartsWith("claude-")) return GetProviderByName("anthropic");
        if (model.StartsWith("gemini-")) return GetProviderByName("gemini");
        if (model.Contains("llama") || model.Contains("mistral")) return GetProviderByName("ollama");

        // Default to first provider
        return _providers.FirstOrDefault()
            ?? throw new InvalidOperationException("No providers registered");
    }

    private IAIProvider GetProviderByName(string name)
    {
        return _providers.FirstOrDefault(p => p.Name == name)
            ?? throw new InvalidOperationException($"Provider '{name}' not found");
    }
    public async IAsyncEnumerable<ChatDelta> StreamChatAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        var provider = SelectProvider(request.Model);

        _logger.LogInformation(
            "Executing streaming chat with provider {Provider} and model {Model}",
            provider.ProviderName, request.Model);

        await foreach (var delta in provider.StreamChatAsync(request, cancellationToken))
        {
            yield return delta;
        }
    }

    public async Task<EmbeddingResponse> GetEmbeddingsAsync(
        EmbeddingRequest request,
        CancellationToken cancellationToken = default)
    {
        var provider = SelectProvider(request.Model);

        try
        {
            _logger.LogInformation(
                "Generating embeddings with provider {Provider} and model {Model}",
                provider.ProviderName, request.Model);
            
            return await provider.GetEmbeddingsAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Embedding generation failed with provider {Provider}", provider.ProviderName);
            
            var fallbackProvider = GetFallbackProvider(provider.ProviderName, request.Model);
            if (fallbackProvider != null)
            {
                _logger.LogWarning(
                    "Attempting fallback from {Primary} to {Fallback}",
                    provider.ProviderName, fallbackProvider.ProviderName);
                
                return await fallbackProvider.GetEmbeddingsAsync(request, cancellationToken);
            }

            throw new AIProviderException(
                $"Embedding generation failed and no fallback provider available", ex);
        }
    }

    public IEnumerable<string> GetAvailableProviders()
    {
        return _providers.Select(p => p.ProviderName);
    }

    public void SetPreferredProvider(string providerName)
    {
        if (!_providers.Any(p => p.ProviderName.Equals(providerName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"Provider '{providerName}' is not registered", nameof(providerName));
        }

        _preferredProvider = providerName;
        _logger.LogInformation("Preferred provider set to {Provider}", providerName);
    }

    private IAIProvider SelectProvider(string model)
    {
        // If preferred provider is set and supports the model, use it
        if (_preferredProvider != null)
        {
            var preferred = _providers.FirstOrDefault(p => 
                p.ProviderName.Equals(_preferredProvider, StringComparison.OrdinalIgnoreCase) &&
                p.SupportsModel(model));
            
            if (preferred != null)
            {
                return preferred;
            }
        }

        // Find first provider that supports the model
        var provider = _providers.FirstOrDefault(p => p.SupportsModel(model));
        
        if (provider == null)
        {
            throw new AIProviderException($"No provider found that supports model '{model}'");
        }

        return provider;
    }

    private IAIProvider? GetFallbackProvider(string currentProvider, string model)
    {
        return _providers
            .Where(p => !p.ProviderName.Equals(currentProvider, StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault(p => p.SupportsModel(model));
    }
}
