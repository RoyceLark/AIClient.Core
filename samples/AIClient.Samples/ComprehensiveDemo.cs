using AIClient.Abstractions;
using AIClient.Core;
using Microsoft.Extensions.Logging;

namespace AIClient.Samples;

public static class ComprehensiveDemo
{
    public static async Task RunAllFeaturesDemo(
        IAIClient client,
        ICircuitBreaker circuitBreaker,
        IRateLimiter rateLimiter,
        IResponseCache cache,
        IAIMetrics metrics,
        IProviderHealthCheck healthCheck,
        ICostCalculator costCalculator,
        IModelMapper modelMapper)
    {
        Console.WriteLine("=== AIClient v2.0 - Complete Enterprise Features Demo ===\n");

        // 1. Health Checks
        await HealthCheckDemo(healthCheck);

        // 2. Model Mapping
        await ModelMappingDemo(modelMapper, client);

        // 3. Cost Tracking
        await CostTrackingDemo(client, costCalculator);

        // 4. Middleware Pipeline
        Console.WriteLine("\n--- Middleware Pipeline ---");
        Console.WriteLine("✅ Logging middleware active");
        Console.WriteLine("✅ Content filter middleware active");
        Console.WriteLine("All requests automatically processed through pipeline\n");

        // 5. Circuit Breaker
        CircuitBreakerDemo(circuitBreaker);

        // 6. Rate Limiting
        RateLimitingDemo(rateLimiter);

        // 7. Response Caching
        await CachingDemo(cache);

        // 8. Metrics
        MetricsDemo(metrics);
    }

    private static async Task HealthCheckDemo(IProviderHealthCheck healthCheck)
    {
        Console.WriteLine("--- Feature 1: Health Checks ---");
        
        var result = await healthCheck.CheckHealthAsync();
        
        Console.WriteLine($"Provider: {result.ProviderName}");
        Console.WriteLine($"Status: {result.Status}");
        Console.WriteLine($"Response Time: {result.ResponseTime.TotalMilliseconds}ms");
        Console.WriteLine($"Description: {result.Description}");
        Console.WriteLine($"Checked At: {result.CheckedAt}");
        Console.WriteLine();
    }

    private static async Task ModelMappingDemo(IModelMapper modelMapper, IAIClient client)
    {
        Console.WriteLine("--- Feature 2: Model Mapping ---");
        
        // Use generic model names instead of provider-specific
        Console.WriteLine("Generic model names work across all providers:");
        
        var fastModel = modelMapper.MapToProvider("fast", "openai");
        Console.WriteLine($"'fast' → OpenAI: {fastModel}");
        
        fastModel = modelMapper.MapToProvider("fast", "anthropic");
        Console.WriteLine($"'fast' → Anthropic: {fastModel}");
        
        fastModel = modelMapper.MapToProvider("fast", "gemini");
        Console.WriteLine($"'fast' → Gemini: {fastModel}");

        // Get equivalent models
        Console.WriteLine("\nEquivalent 'balanced' models:");
        var equivalents = modelMapper.GetEquivalentModels("balanced");
        foreach (var model in equivalents)
        {
            Console.WriteLine($"  {model.Provider}: {model.ModelName} (MaxTokens: {model.Capabilities.MaxTokens})");
        }
        Console.WriteLine();
    }

    private static async Task CostTrackingDemo(IAIClient client, ICostCalculator costCalculator)
    {
        Console.WriteLine("--- Feature 3: Cost Tracking ---");
        
        // Make some requests
        Console.WriteLine("Making 3 test requests...");
        
        for (int i = 0; i < 3; i++)
        {
            try
            {
                var request = new ChatRequest
                {
                    Model = "gpt-3.5-turbo",
                    Messages = new List<ChatMessage>
                    {
                        ChatMessage.User($"Test {i + 1}")
                    },
                    MaxTokens = 10
                };

                var response = await client.ChatCompletionAsync(request);
                
                if (response.Usage != null)
                {
                    var cost = costCalculator.CalculateCost(
                        "openai",
                        "gpt-3.5-turbo",
                        response.Usage.PromptTokens,
                        response.Usage.CompletionTokens);
                    
                    Console.WriteLine($"Request {i + 1}: ${cost:F6}");
                }
            }
            catch
            {
                // Ignore errors for demo
            }
        }

        // Show cost summary
        var summary = costCalculator.GetCostSummary();
        Console.WriteLine($"\n💰 Cost Summary:");
        Console.WriteLine($"Total Cost: ${summary.TotalCost:F4}");
        Console.WriteLine($"Total Tokens: {summary.TotalTokensUsed}");
        Console.WriteLine($"Period: {summary.PeriodStart:HH:mm:ss} - {summary.PeriodEnd:HH:mm:ss}");
        
        if (summary.CostByProvider.Any())
        {
            Console.WriteLine("\nCost by Provider:");
            foreach (var (provider, cost) in summary.CostByProvider)
            {
                Console.WriteLine($"  {provider}: ${cost:F4}");
            }
        }
        Console.WriteLine();
    }

    private static void CircuitBreakerDemo(ICircuitBreaker circuitBreaker)
    {
        Console.WriteLine("--- Feature 5: Circuit Breaker ---");
        
        var stats = circuitBreaker.GetStatistics();
        Console.WriteLine($"State: {circuitBreaker.State}");
        Console.WriteLine($"Failures: {stats.FailureCount}");
        Console.WriteLine($"Successes: {stats.SuccessCount}");
        Console.WriteLine("✅ Active protection against cascading failures\n");
    }

    private static void RateLimitingDemo(IRateLimiter rateLimiter)
    {
        Console.WriteLine("--- Feature 6: Rate Limiting ---");
        
        var stats = rateLimiter.GetStatistics();
        Console.WriteLine($"Available Tokens: {stats.AvailableTokens}");
        Console.WriteLine($"Requests in Window: {stats.RequestsInWindow}");
        Console.WriteLine($"Window Resets: {stats.WindowResetTime:HH:mm:ss}");
        Console.WriteLine("✅ Automatic traffic control active\n");
    }

    private static async Task CachingDemo(IResponseCache cache)
    {
        Console.WriteLine("--- Feature 7: Response Caching ---");
        
        var testRequest = new ChatRequest
        {
            Model = "test",
            Messages = new List<ChatMessage> { ChatMessage.User("cache test") }
        };
        
        var key = cache.GenerateCacheKey(testRequest);
        Console.WriteLine($"Cache Key: {key.Substring(0, 20)}...");
        Console.WriteLine("✅ Automatic caching for cost savings\n");
    }

    private static void MetricsDemo(IAIMetrics metrics)
    {
        Console.WriteLine("--- Feature 8: Metrics & Telemetry ---");
        
        var snapshot = metrics.GetSnapshot();
        Console.WriteLine($"Total Requests: {snapshot.TotalRequests}");
        Console.WriteLine($"Total Errors: {snapshot.TotalErrors}");
        Console.WriteLine($"Avg Duration: {snapshot.AverageDuration.TotalMilliseconds:F0}ms");
        Console.WriteLine("✅ Complete observability enabled\n");
    }
}
