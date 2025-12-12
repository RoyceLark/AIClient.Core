using AIClient.Abstractions;

namespace AIClient.Core;

public class SimpleAIClient : IAIClient
{
    private readonly IEnumerable<IAIProvider> _providers;
    private string? _preferredProvider;

    public SimpleAIClient(IEnumerable<IAIProvider> providers)
    {
        _providers = providers ?? throw new ArgumentNullException(nameof(providers));
        if (!_providers.Any())
            throw new InvalidOperationException("No AI providers registered");
    }

    public async Task<ChatResponse> ChatCompletionAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var provider = GetProviderForModel(request.Model);
        return await provider.ChatCompletionAsync(request, cancellationToken);
    }

    public IAsyncEnumerable<ChatDelta> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var provider = GetProviderForModel(request.Model);
        return provider.StreamChatAsync(request, cancellationToken);
    }

    public async Task<EmbeddingResponse> GetEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        var provider = GetProviderForModel(request.Model);
        return await provider.GetEmbeddingsAsync(request, cancellationToken);
    }

    public IEnumerable<string> GetAvailableProviders()
    {
        return _providers.Select(p => p.ProviderName);
    }

    public void SetPreferredProvider(string providerName)
    {
        _preferredProvider = providerName;
    }

    private IAIProvider GetProviderForModel(string model)
    {
        if (!string.IsNullOrEmpty(_preferredProvider))
        {
            var preferred = _providers.FirstOrDefault(p => p.ProviderName == _preferredProvider);
            if (preferred != null && preferred.SupportsModel(model))
                return preferred;
        }

        if (model.StartsWith("gpt-") || model.StartsWith("o1-"))
            return GetProviderByName("openai");
        if (model.StartsWith("claude-"))
            return GetProviderByName("anthropic");
        if (model.StartsWith("gemini-"))
            return GetProviderByName("gemini");

        return _providers.FirstOrDefault(p => p.SupportsModel(model)) ?? _providers.First();
    }

    private IAIProvider GetProviderByName(string name)
    {
        return _providers.FirstOrDefault(p => p.ProviderName.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Provider '{name}' not found");
    }
}