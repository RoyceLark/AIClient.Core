using CoreAIClient;
using CoreAIClient.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CoreAIClient.Examples;

/// <summary>
/// Example console application demonstrating CoreAIClient usage.
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        // Setup dependency injection
        var services = new ServiceCollection();

        // Configure logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // Configure CoreAIClient with multiple providers
        services.AddCoreAIClient(options =>
        {
            options.EnableFallback = true;
            options.LoadBalancingStrategy = "priority";
        })
        .AddOpenAIProvider(config =>
        {
            config.ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") 
                ?? throw new InvalidOperationException("OPENAI_API_KEY not set");
            config.DefaultModel = "gpt-4";
            config.Priority = 1;
            config.MaxRetries = 3;
        })
        .AddAnthropicProvider(config =>
        {
            config.ApiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") 
                ?? throw new InvalidOperationException("ANTHROPIC_API_KEY not set");
            config.DefaultModel = "claude-3-sonnet-20240229";
            config.Priority = 2;
        });

        var serviceProvider = services.BuildServiceProvider();
        var client = serviceProvider.GetRequiredService<IAIClient>();

        Console.WriteLine("CoreAIClient Example Application");
        Console.WriteLine("================================\n");

        // Example 1: Simple chat completion
        await SimpleChatExample(client);

        // Example 2: Streaming chat
        await StreamingChatExample(client);

        // Example 3: System prompts
        await SystemPromptExample(client);

        // Example 4: JSON mode
        await JsonModeExample(client);

        // Example 5: Token counting
        await TokenCountingExample(client);

        // Example 6: Embeddings
        await EmbeddingsExample(client);

        Console.WriteLine("\nAll examples completed!");
    }

    static async Task SimpleChatExample(IAIClient client)
    {
        Console.WriteLine("Example 1: Simple Chat Completion");
        Console.WriteLine("----------------------------------");

        var request = new ChatRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage>
            {
                ChatMessage.User("What is the capital of France?")
            },
            Temperature = 0.7,
            MaxTokens = 100
        };

        var response = await client.ChatCompletionAsync(request);

        Console.WriteLine($"Response: {response.Content}");
        Console.WriteLine($"Provider: {response.Provider}");
        Console.WriteLine($"Tokens used: {response.Usage.TotalTokens}");
        Console.WriteLine();
    }

    static async Task StreamingChatExample(IAIClient client)
    {
        Console.WriteLine("Example 2: Streaming Chat");
        Console.WriteLine("-------------------------");

        var request = new ChatRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage>
            {
                ChatMessage.User("Write a haiku about programming")
            }
        };

        Console.Write("Response: ");

        await foreach (var delta in client.StreamChatAsync(request))
        {
            if (delta.Content != null)
            {
                Console.Write(delta.Content);
            }

            if (delta.IsComplete)
            {
                Console.WriteLine($"\n\nFinish reason: {delta.FinishReason}");
                if (delta.Usage != null)
                {
                    Console.WriteLine($"Tokens: {delta.Usage.TotalTokens}");
                }
            }
        }

        Console.WriteLine();
    }

    static async Task SystemPromptExample(IAIClient client)
    {
        Console.WriteLine("Example 3: System Prompts");
        Console.WriteLine("------------------------");

        var request = new ChatRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage>
            {
                ChatMessage.System("You are a helpful coding assistant. Respond concisely."),
                ChatMessage.User("What is async/await in C#?")
            },
            MaxTokens = 150
        };

        var response = await client.ChatCompletionAsync(request);

        Console.WriteLine($"Response: {response.Content}");
        Console.WriteLine();
    }

    static async Task JsonModeExample(IAIClient client)
    {
        Console.WriteLine("Example 4: JSON Mode");
        Console.WriteLine("-------------------");

        var request = new ChatRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage>
            {
                ChatMessage.System("You are a JSON API. Respond only in JSON format."),
                ChatMessage.User("Create a user profile for Jane Smith, age 28, email jane@example.com")
            },
            JsonMode = true,
            Temperature = 0.3
        };

        var response = await client.ChatCompletionAsync(request);

        Console.WriteLine($"JSON Response:\n{response.Content}");

        // Parse JSON
        if (CoreAIClient.Utilities.SafeJsonMode.TryParseJson<UserProfile>(
            response.Content, 
            out var profile))
        {
            Console.WriteLine($"\nParsed: {profile.Name}, Age {profile.Age}");
        }

        Console.WriteLine();
    }

    static async Task TokenCountingExample(IAIClient client)
    {
        Console.WriteLine("Example 5: Token Counting");
        Console.WriteLine("------------------------");

        var text = "The quick brown fox jumps over the lazy dog. " +
                   "This is a test sentence for token counting.";

        var tokens = await client.CountTokensAsync(text, "gpt-4");

        Console.WriteLine($"Text: {text}");
        Console.WriteLine($"Estimated tokens: {tokens}");
        Console.WriteLine();
    }

    static async Task EmbeddingsExample(IAIClient client)
    {
        Console.WriteLine("Example 6: Embeddings");
        Console.WriteLine("--------------------");

        try
        {
            var request = new EmbeddingRequest
            {
                Model = "text-embedding-ada-002",
                Inputs = new List<string>
                {
                    "The quick brown fox",
                    "jumps over the lazy dog"
                }
            };

            var response = await client.GetEmbeddingsAsync(request);

            Console.WriteLine($"Generated {response.Embeddings.Count} embeddings");
            Console.WriteLine($"Vector dimension: {response.Embeddings[0].Vector.Length}");
            Console.WriteLine($"Tokens used: {response.Usage.TotalTokens}");
        }
        catch (NotSupportedException ex)
        {
            Console.WriteLine($"Embeddings not supported: {ex.Message}");
        }

        Console.WriteLine();
    }

    class UserProfile
    {
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public string Email { get; set; } = string.Empty;
    }
}
