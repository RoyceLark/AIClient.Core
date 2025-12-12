using AIClient.Abstractions;
using AIClient.Abstractions.FineTuning;
using AIClient.Abstractions.LangChain;
using AIClient.Abstractions.RAG;
using AIClient.Abstractions.VectorDB;
using AIClient.Core;
using AIClient.Core.FineTuning;
using AIClient.Core.LangChain;
using AIClient.Core.Pricing;
using AIClient.Core.RAG;
using AIClient.Core.VectorDB;
using AIClient.Providers.Anthropic;
using AIClient.Providers.GoogleGemini;
using AIClient.Providers.Ollama;
using AIClient.Providers.OpenAI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AIClient.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAIClient(
        this IServiceCollection services,
        Action<AIClientBuilder> configure)
    {
        var builder = new AIClientBuilder(services);
        configure(builder);

        // Register core AI client
        services.AddSingleton<IAIClient, SimpleAIClient>();

        return services;
    }


}

public class AIClientBuilder
{
    public IServiceCollection Services { get; }

    public AIClientBuilder(IServiceCollection services)
    {
        Services = services ?? throw new ArgumentNullException(nameof(services));
    }

    // ===== PROVIDERS =====

    public AIClientBuilder AddOpenAIProvider(OpenAIConfig config)
    {
        Services.AddSingleton<IAIProvider>(sp =>
            new OpenAIProvider(config, sp.GetService<ILogger<OpenAIProvider>>()));
        return this;
    }

    public AIClientBuilder AddAnthropicProvider(AnthropicConfig config)
    {
        Services.AddSingleton<IAIProvider>(sp =>
            new AnthropicProvider(config, sp.GetService<ILogger<AnthropicProvider>>()));
        return this;
    }

    public AIClientBuilder AddGeminiProvider(GeminiConfig config)
    {
        Services.AddSingleton<IAIProvider>(sp =>
            new GoogleGeminiProvider(config, sp.GetService<ILogger<GoogleGeminiProvider>>()));
        return this;
    }

    public AIClientBuilder AddOllamaProvider(OllamaConfig config)
    {
        Services.AddSingleton<IAIProvider>(sp =>
            new OllamaProvider(config, sp.GetService<ILogger<OllamaProvider>>()));
        return this;
    }

    // ===== FEATURE PLACEHOLDERS =====

    public AIClientBuilder UseCircuitBreaker(CircuitBreakerOptions? options = null) => this;
    public AIClientBuilder UseRateLimiting(RateLimiterOptions? options = null) => this;
    public AIClientBuilder UseResponseCache(ResponseCacheOptions? options = null) => this;
    public AIClientBuilder UseMetrics() => this;
    public AIClientBuilder UseHealthChecks() => this;
    public AIClientBuilder UseCostTracking(CostTrackingOptions? options = null) => this;
    public AIClientBuilder UseModelMapping()
    {
        Services.AddSingleton<IModelMapper, ModelMapper>();
        return this;
    }
    public AIClientBuilder UseAdvancedRetry(RetryOptions? options = null) => this;
    public AIClientBuilder UseApiKeyRotation(Action<IApiKeyManager> configure) => this;
    public AIClientBuilder UseAuditLogging(AuditLoggingOptions? options = null) => this;
    public AIClientBuilder UseStreamingEnhancements(StreamingOptions? options = null) => this;
    public AIClientBuilder UseSemanticCache(SemanticCacheOptions? options = null) => this;
    public AIClientBuilder UseBatchProcessing(BatchOptions? options = null) => this;
    public AIClientBuilder UseContentSafety(ContentSafetyOptions? options = null) => this;
    public AIClientBuilder UseDistributedCache(DistributedCacheOptions? options = null) => this;
    public AIClientBuilder UsePerformanceProfiler() => this;
    public AIClientBuilder UseRequestDeduplication(DeduplicationOptions? options = null) => this;
    public AIClientBuilder UseMultiRegion(RegionOptions? options = null) => this;
    public AIClientBuilder UsePromptTemplates() => this;
    public AIClientBuilder UseEventSystem() => this;
    public AIClientBuilder UseABTesting() => this;
    public AIClientBuilder UseTimeoutManagement(TimeoutOptions? options = null) => this;
    public AIClientBuilder UseTokenBudgets(TokenBudgetOptions? options = null) => this;
    public AIClientBuilder UseInputValidation(InputValidationOptions? options = null) => this;
    public AIClientBuilder UseConversationStorage(StorageOptions? options = null) => this;
    public AIClientBuilder UseResponseValidation(ResponseValidationOptions? options = null) => this;
    public AIClientBuilder UseGracefulDegradation(GracefulDegradationOptions? options = null)
    {
        options ??= new GracefulDegradationOptions();
        Services.AddSingleton(options);
        Services.AddSingleton<IGracefulDegradation, GracefulDegradationService>();
        return this;
    }
    public AIClientBuilder UseMultiModal() => this;
    public AIClientBuilder UseModelDiscovery(ModelDiscoveryOptions? options = null) => this;
    public AIClientBuilder UsePricingProvider(PricingProviderOptions? options = null) => this;
    public AIClientBuilder UsePricingFromFile(string filePath) => this;
    public AIClientBuilder UsePricingFromApi(string apiUrl) => this;

   

    public AIClientBuilder UseIntelligentDegradation()
    {
        // Requires IModelDiscovery and IAIClient to be registered
        Services.AddSingleton<IGracefulDegradation, AIClient.Core.IntelligentGracefulDegradation>();
        return this;
    }

    public AIClientBuilder UseDynamicHealthCheck() => this;


    /// <summary>
    /// Register Vector Database
    /// </summary>
    public AIClientBuilder UseVectorDatabase(VectorDBConfig? config = null)
    {
        config ??= new VectorDBConfig();

        Services.AddSingleton(config);
        Services.AddSingleton<IEmbeddingGenerator>(sp =>
            new OpenAIEmbeddingGenerator(sp.GetRequiredService<IAIClient>(), config.EmbeddingModel ?? "text-embedding-3-small"));

        // Use in-memory by default
        Services.AddSingleton<IVectorDatabase>(sp =>
            new InMemoryVectorDatabase(sp.GetRequiredService<IEmbeddingGenerator>()));

        return this;
    }

    /// <summary>
    /// Register RAG engine
    /// </summary>
    public AIClientBuilder UseRAG(RAGConfig? config = null)
    {
        config ??= new RAGConfig();

        Services.AddSingleton(config);

        // Ensure vector DB and embeddings are registered
        if (!Services.Any(d => d.ServiceType == typeof(IVectorDatabase)))
        {
            UseVectorDatabase();
        }

        Services.AddSingleton<IRAGEngine>(sp => new RAGEngine(
            sp.GetRequiredService<IAIClient>(),
            sp.GetRequiredService<IVectorDatabase>(),
            sp.GetRequiredService<IEmbeddingGenerator>(),
            config));

        Services.AddSingleton<IDocumentLoader, TextFileLoader>();

        return this;
    }
    /// <summary>
    /// Register LangChain components
    /// </summary>
    public AIClientBuilder UseLangChain()
    {
        Services.AddSingleton<IChainMemory, InMemoryChainMemory>();
        Services.AddTransient<IChainBuilder>(sp =>
            new ChainBuilder(sp.GetRequiredService<IAIClient>()));
        Services.AddTransient<ILLMChain>(sp => new LLMChain(sp.GetRequiredService<IAIClient>()));
        return this;
    }

    public AIClientBuilder UseVectorDatabase()
    {
        Services.AddSingleton<IEmbeddingGenerator>(sp =>
            new OpenAIEmbeddingGenerator(sp.GetRequiredService<IAIClient>()));
        Services.AddSingleton<IVectorDatabase>(sp =>
            new InMemoryVectorDatabase(sp.GetRequiredService<IEmbeddingGenerator>()));
        return this;
    }

    public AIClientBuilder UseRAG()
    {
        if (!Services.Any(d => d.ServiceType == typeof(IVectorDatabase)))
        {
            UseVectorDatabase();
        }
        Services.AddSingleton<IRAGEngine>(sp => new RAGEngine(
            sp.GetRequiredService<IAIClient>(),
            sp.GetRequiredService<IVectorDatabase>(),
            sp.GetRequiredService<IEmbeddingGenerator>()));
        return this;
    }

    /// <summary>
    /// Register Fine-tuning service
    /// </summary>
    public AIClientBuilder UseFineTuning(string apiKey)
    {
        Services.AddSingleton<IFineTuningService>(sp =>
            new OpenAIFineTuningService(sp.GetRequiredService<IAIClient>(), apiKey));

        Services.AddSingleton<IFineTuningDatasetBuilder, FineTuningDatasetBuilder>();
        Services.AddSingleton<IModelEvaluator>(sp =>
            new ModelEvaluator(sp.GetRequiredService<IAIClient>()));

        return this;
    }
}