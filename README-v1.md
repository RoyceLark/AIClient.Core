# CoreAIClient

[![NuGet](https://img.shields.io/nuget/v/CoreAIClient.svg)](https://www.nuget.org/packages/CoreAIClient/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

**CoreAIClient** is a unified, provider-agnostic AI/LLM client library for .NET 8+. It provides a single consistent API for interacting with multiple AI providers including OpenAI, Anthropic, Google Gemini, and local models via Ollama.

## Features

- ✅ **Unified API** - Single `IAIClient` interface for all providers
- ✅ **Multiple Providers** - OpenAI, Anthropic, Google Gemini, Ollama support
- ✅ **Streaming Support** - Real-time streaming responses with `IAsyncEnumerable`
- ✅ **Automatic Fallback** - Seamless provider switching on failures
- ✅ **Retry Logic** - Built-in retry policies using Polly
- ✅ **Token Counting** - Pluggable token counter implementations
- ✅ **JSON Mode** - Force structured JSON outputs
- ✅ **Full DI Support** - First-class dependency injection integration
- ✅ **Comprehensive Logging** - Built-in logging and telemetry hooks
- ✅ **Modern .NET** - Built for .NET 8 with async/await throughout

## Installation

Install the main package:

```bash
dotnet add package CoreAIClient
```

Install provider packages as needed:

```bash
dotnet add package CoreAIClient.Providers.OpenAI
dotnet add package CoreAIClient.Providers.Anthropic
dotnet add package CoreAIClient.Providers.GoogleGemini
dotnet add package CoreAIClient.Providers.Ollama
```

For dependency injection support:

```bash
dotnet add package CoreAIClient.DependencyInjection
```

## Quick Start

### Basic Setup with Dependency Injection

```csharp
using CoreAIClient.Abstractions;
using CoreAIClient.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

services.AddCoreAIClient(builder =>
{
    // Add OpenAI provider
    builder.AddOpenAIProvider(new ProviderConfig
    {
        ProviderName = "openai",
        ApiKey = "your-api-key",
        DefaultModel = "gpt-4"
    });

    // Add Anthropic provider
    builder.AddAnthropicProvider(new ProviderConfig
    {
        ProviderName = "anthropic",
        ApiKey = "your-api-key",
        DefaultModel = "claude-3-5-sonnet-20241022"
    });

    // Add local Ollama
    builder.AddOllamaProvider(new ProviderConfig
    {
        ProviderName = "ollama",
        BaseUrl = "http://localhost:11434",
        DefaultModel = "llama2"
    });
});

var serviceProvider = services.BuildServiceProvider();
var client = serviceProvider.GetRequiredService<IAIClient>();
```

### Simple Chat Completion

```csharp
var request = new ChatRequest
{
    Model = "gpt-4",
    Messages = new List<ChatMessage>
    {
        ChatMessage.System("You are a helpful assistant."),
        ChatMessage.User("What is the capital of France?")
    },
    Temperature = 0.7,
    MaxTokens = 150
};

var response = await client.ChatCompletionAsync(request);
Console.WriteLine(response.Content);
Console.WriteLine($"Tokens used: {response.Usage?.TotalTokens}");
```

### Streaming Chat

```csharp
var request = new ChatRequest
{
    Model = "gpt-4",
    Messages = new List<ChatMessage>
    {
        ChatMessage.User("Tell me a story about a robot.")
    }
};

await foreach (var delta in client.StreamChatAsync(request))
{
    if (delta.Content != null)
    {
        Console.Write(delta.Content);
    }
}
```

### Generate Embeddings

```csharp
var request = new EmbeddingRequest
{
    Model = "text-embedding-3-small",
    Inputs = new List<string>
    {
        "The quick brown fox",
        "jumps over the lazy dog"
    }
};

var response = await client.GetEmbeddingsAsync(request);
foreach (var embedding in response.Embeddings)
{
    Console.WriteLine($"Embedding {embedding.Index}: {embedding.Vector.Length} dimensions");
}
```

### Provider Fallback

The client automatically tries alternative providers if the primary one fails:

```csharp
// This will try Anthropic first, then fall back to OpenAI if it fails
var request = new ChatRequest
{
    Model = "claude-3-5-sonnet-20241022",
    Messages = new List<ChatMessage> { ChatMessage.User("Hello!") }
};

try
{
    var response = await client.ChatCompletionAsync(request);
}
catch (AIProviderException ex)
{
    // All providers failed
    Console.WriteLine($"Error: {ex.Message}");
}
```

### Set Preferred Provider

```csharp
// Force the client to use a specific provider
client.SetPreferredProvider("anthropic");

var response = await client.ChatCompletionAsync(request);
```

### JSON Mode

Force the model to return valid JSON:

```csharp
var request = new ChatRequest
{
    Model = "gpt-4",
    Messages = new List<ChatMessage>
    {
        ChatMessage.User("List 3 colors in JSON format with name and hex code")
    },
    JsonMode = true
};

var response = await client.ChatCompletionAsync(request);
// response.Content will be valid JSON
```

## Configuration

### Provider Configuration

Each provider supports the following configuration options:

```csharp
var config = new ProviderConfig
{
    ProviderName = "openai",          // Provider identifier
    ApiKey = "your-api-key",          // API key (if required)
    BaseUrl = "https://api.custom.com", // Custom base URL (optional)
    DefaultModel = "gpt-4",           // Default model to use
    TimeoutSeconds = 60,              // Request timeout
    MaxRetries = 3,                   // Number of retry attempts
    AdditionalSettings = new Dictionary<string, object>
    {
        ["CustomSetting"] = "value"
    }
};
```

### Environment Variables

Set API keys via environment variables:

```bash
export OPENAI_API_KEY="your-openai-key"
export ANTHROPIC_API_KEY="your-anthropic-key"
```

Then use in configuration:

```csharp
builder.AddOpenAIProvider(new ProviderConfig
{
    ProviderName = "openai",
    ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
});
```

## Supported Models

### OpenAI
- GPT-4 family: `gpt-4`, `gpt-4-turbo`, `gpt-4o`
- GPT-3.5 family: `gpt-3.5-turbo`
- O1 series: `o1-preview`, `o1-mini`
- Embeddings: `text-embedding-3-small`, `text-embedding-3-large`

### Anthropic
- Claude 3.5: `claude-3-5-sonnet-20241022`, `claude-3-5-haiku-20241022`
- Claude 3: `claude-3-opus-20240229`, `claude-3-sonnet-20240229`, `claude-3-haiku-20240307`

### Google Gemini
- Gemini Pro: `gemini-1.5-pro`, `gemini-1.5-flash`
- Gemini: `gemini-1.0-pro`

### Ollama (Local Models)
- Any model available locally: `llama2`, `llama3`, `mistral`, `mixtral`, etc.

## Error Handling

```csharp
try
{
    var response = await client.ChatCompletionAsync(request);
}
catch (AIException ex)
{
    Console.WriteLine($"Provider: {ex.ProviderName}");
    Console.WriteLine($"Status Code: {ex.StatusCode}");
    Console.WriteLine($"Error: {ex.Message}");
}
catch (AIProviderException ex)
{
    // All fallback providers failed
    Console.WriteLine($"All providers failed: {ex.Message}");
}
```

## Token Counting

Use the built-in token counter:

```csharp
var tokenCounter = serviceProvider.GetRequiredService<ITokenCounter>();

var count = tokenCounter.CountTokens("Hello, world!", "gpt-4");
Console.WriteLine($"Tokens: {count}");

// Count tokens for entire request
var requestTokens = tokenCounter.CountTokens(chatRequest);
```

## Advanced Usage

### Custom Token Counter

Implement your own token counter:

```csharp
public class MyTokenCounter : ITokenCounter
{
    public int CountTokens(string text, string model)
    {
        // Your implementation
        return text.Length / 4; // Simple approximation
    }

    public int CountTokens(ChatRequest request)
    {
        return request.Messages.Sum(m => CountTokens(m.Content, request.Model));
    }
}

// Register it
services.AddSingleton<ITokenCounter, MyTokenCounter>();
```

### Custom HTTP Configuration

```csharp
services.AddCoreAIClient(builder =>
{
    builder.Services.AddHttpClient<IAIProvider, OpenAIProvider>()
        .ConfigureHttpClient(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(120);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            Proxy = new WebProxy("http://proxy:8080")
        });
});
```

## Logging

CoreAIClient uses `Microsoft.Extensions.Logging`:

```csharp
services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Information);
});
```

Log output includes:
- Provider selection and fallback decisions
- Request/response timing
- Retry attempts
- Error details

## Roadmap

### Version 1.1
- [ ] Add Mistral AI provider
- [ ] Add DeepSeek provider
- [ ] Add Azure OpenAI support
- [ ] Enhanced token counting (tiktoken integration)
- [ ] Rate limiting support

### Version 1.2
- [ ] Function calling support
- [ ] Vision API support
- [ ] Audio API support
- [ ] Batch request support
- [ ] Caching layer

### Version 2.0
- [ ] Plugin system for custom providers
- [ ] Advanced load balancing (weighted round-robin)
- [ ] Request/response middleware pipeline
- [ ] OpenTelemetry integration

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

1. Fork the repository
2. Create your feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

- 📖 [Documentation](https://github.com/yourusername/CoreAIClient/wiki)
- 🐛 [Issue Tracker](https://github.com/yourusername/CoreAIClient/issues)
- 💬 [Discussions](https://github.com/yourusername/CoreAIClient/discussions)

## Acknowledgments

- Built with ❤️ for the .NET community
- Powered by [Polly](https://github.com/App-vNext/Polly) for resilience
- Inspired by the need for a unified AI client interface
