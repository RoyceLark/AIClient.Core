using AIClient.Abstractions;
using AIClient.Abstractions.RAG;
using AIClient.Abstractions.VectorDB;
using AIClient.DependencyInjection;
using AIClient.Providers.Anthropic;
using AIClient.Providers.OpenAI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole();

// Register AIClient
builder.Services.AddAIClient(options =>
{
    // Add OpenAI provider
    options.AddOpenAIProvider(new OpenAIConfig
    {
        ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "your-openai-key",
        BaseUrl = "https://api.openai.com/v1",
        Organization = null,
        Timeout = TimeSpan.FromSeconds(60)
    });
    // Enable LangChain
    options.UseLangChain();
    // Enable Vector Database
    options.UseVectorDatabase(new VectorDBConfig
    {
        Provider = VectorDBProvider.InMemory,
        Dimension = 1536
    });

    // Enable RAG
    options.UseRAG(new RAGConfig
    {
        ChunkSize = 1000,
        ChunkOverlap = 200,
        TopK = 3,
        DefaultModel = "gpt-4o"
    });
    // Enable Fine-tuning
    options.UseFineTuning("your-openai-api-key");

    // Add Anthropic provider
    options.AddAnthropicProvider(new AnthropicConfig
    {
        ApiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? "your-anthropic-key",
        BaseUrl = "https://api.anthropic.com/v1",
        ApiVersion = "2023-06-01"
    });

    // Enable enterprise features (placeholders for now)
    options.UseCircuitBreaker();
    options.UseRateLimiting();
    options.UseResponseCache();
    options.UseMetrics();
    options.UseHealthChecks();
    options.UseCostTracking();
});

var host = builder.Build();

// Get the AI client
var client = host.Services.GetRequiredService<IAIClient>();

Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
Console.WriteLine("║   AIClient v3.5 - Simple Demo                         ║");
Console.WriteLine("╚════════════════════════════════════════════════════════════╝\n");

// Show available providers
Console.WriteLine("Available providers:");
foreach (var provider in client.GetAvailableProviders())
{
    Console.WriteLine($"  - {provider}");
}

Console.WriteLine("\n--- Testing OpenAI Chat ---");
try
{
    var response = await client.ChatCompletionAsync(new ChatRequest
    {
        Model = "gpt-4o",
        Messages = new List<ChatMessage>
        {
            new() { Role = "user", Content = "Say hello!" }
        },
        MaxTokens = 50
    });

    Console.WriteLine($"Response: {response.Content}");
    Console.WriteLine($"Provider: {response.Provider}");
    Console.WriteLine($"Finish Reason: {response.FinishReason}");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}

Console.WriteLine("\n--- Testing Anthropic Chat ---");
try
{
    var response = await client.ChatCompletionAsync(new ChatRequest
    {
        Model = "claude-3-5-sonnet-20241022",
        Messages = new List<ChatMessage>
        {
            new() { Role = "user", Content = "What is 2+2?" }
        },
        MaxTokens = 50
    });

    Console.WriteLine($"Response: {response.Content}");
    Console.WriteLine($"Provider: {response.Provider}");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}

Console.WriteLine("\n--- Testing Streaming ---");
try
{
    Console.Write("Streaming response: ");
    await foreach (var delta in client.StreamChatAsync(new ChatRequest
    {
        Model = "gpt-4o",
        Messages = new List<ChatMessage>
        {
            new() { Role = "user", Content = "Count to 5" }
        },
        MaxTokens = 100
    }))
    {
        Console.Write(delta.Content);
    }
    Console.WriteLine();
}
catch (Exception ex)
{
    Console.WriteLine($"\nError: {ex.Message}");
}

Console.WriteLine("\n╔════════════════════════════════════════════════════════════╗");
Console.WriteLine("║   🎉 Demo Complete!                                        ║");
Console.WriteLine("╚════════════════════════════════════════════════════════════╝\n");

Console.WriteLine("Press any key to exit...");
Console.ReadKey();
