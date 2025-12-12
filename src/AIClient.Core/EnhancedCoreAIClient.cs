//using AIClient.Abstractions;

//namespace AIClient.Core;

//public class EnhancedAIClient : IAIClient
//{
//    private readonly IEnumerable<IAIProvider> _providers;

//    public EnhancedAIClient(IEnumerable<IAIProvider> providers)
//    {
//        _providers = providers ?? throw new ArgumentNullException(nameof(providers));
//    }

//    public async Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
//    {
//        var provider = GetProvider(request.Model);
//        return await provider.ChatAsync(request, cancellationToken);
//    }

//    public IAsyncEnumerable<StreamingChatResponse> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
//    {
//        var provider = GetProvider(request.Model);
//        return provider.StreamChatAsync(request, cancellationToken);
//    }

//    public async Task<EmbeddingResponse> GetEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
//    {
//        var provider = GetProvider(request.Model);
//        return await provider.GetEmbeddingsAsync(request, cancellationToken);
//    }

//    private IAIProvider GetProvider(string model)
//    {
//        // Simple model prefix matching
//        if (model.StartsWith("gpt-")) return GetProviderByName("openai");
//        if (model.StartsWith("claude-")) return GetProviderByName("anthropic");
//        if (model.StartsWith("gemini-")) return GetProviderByName("gemini");
//        if (model.Contains("llama") || model.Contains("mistral")) return GetProviderByName("ollama");

//        // Default to first provider
//        return _providers.FirstOrDefault() 
//            ?? throw new InvalidOperationException("No providers registered");
//    }

//    private IAIProvider GetProviderByName(string name)
//    {
//        return _providers.FirstOrDefault(p => p.Name == name)
//            ?? throw new InvalidOperationException($"Provider '{name}' not found");
//    }
//}
