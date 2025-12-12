# AIClient Samples

## Quick Start

### 1. Set Environment Variables

```bash
# Windows (PowerShell)
$env:OPENAI_API_KEY="your-openai-api-key"
$env:ANTHROPIC_API_KEY="your-anthropic-api-key"

# Linux/Mac
export OPENAI_API_KEY="your-openai-api-key"
export ANTHROPIC_API_KEY="your-anthropic-api-key"
```

### 2. Run the Demo

```bash
cd samples/AIClient.Samples
dotnet run
```

## What the Demo Does

The sample demonstrates:

1. **Provider Registration** - Setting up OpenAI and Anthropic providers
2. **Simple Chat** - Making non-streaming chat requests
3. **Streaming Chat** - Real-time streaming responses
4. **Provider Selection** - Automatic routing based on model names

## Example Output

```
╔════════════════════════════════════════════════════════════╗
║   AIClient v3.5 - Simple Demo                         ║
╚════════════════════════════════════════════════════════════╝

Available providers:
  - openai
  - anthropic

--- Testing OpenAI Chat ---
Response: Hello! How can I assist you today?
Provider: openai
Finish Reason: stop

--- Testing Anthropic Chat ---
Response: 2+2 equals 4.
Provider: anthropic

--- Testing Streaming ---
Streaming response: 1, 2, 3, 4, 5

╔════════════════════════════════════════════════════════════╗
║   🎉 Demo Complete!                                        ║
╚════════════════════════════════════════════════════════════╝
```

## Code Structure

```csharp
// 1. Setup DI Container
var builder = Host.CreateApplicationBuilder(args);

// 2. Register AIClient
builder.Services.AddAIClient(options =>
{
    options.AddOpenAIProvider(new OpenAIConfig { ... });
    options.AddAnthropicProvider(new AnthropicConfig { ... });
    
    // Optional features
    options.UseCircuitBreaker();
    options.UseRateLimiting();
    options.UseResponseCache();
});

// 3. Build and get client
var host = builder.Build();
var client = host.Services.GetRequiredService<IAIClient>();

// 4. Make requests
var response = await client.ChatCompletionAsync(new ChatRequest
{
    Model = "gpt-4o",
    Messages = new List<ChatMessage>
    {
        new() { Role = "user", Content = "Hello!" }
    }
});
```

## Customization

### Add More Providers

```csharp
builder.Services.AddAIClient(options =>
{
    options.AddOpenAIProvider(new OpenAIConfig { ... });
    options.AddAnthropicProvider(new AnthropicConfig { ... });
    options.AddGeminiProvider(new GeminiConfig { ... });
    options.AddOllamaProvider(new OllamaConfig { ... });
});
```

### Set Preferred Provider

```csharp
// Force all requests to use Anthropic
client.SetPreferredProvider("anthropic");

var response = await client.ChatCompletionAsync(new ChatRequest
{
    Model = "claude-3-5-sonnet-20241022",
    Messages = ...
});
```

### Enable Enterprise Features

```csharp
builder.Services.AddAIClient(options =>
{
    options.AddOpenAIProvider(...);
    
    // Circuit breaker
    options.UseCircuitBreaker();
    
    // Rate limiting
    options.UseRateLimiting();
    
    // Response caching
    options.UseResponseCache();
    
    // Metrics & monitoring
    options.UseMetrics();
    options.UseHealthChecks();
    
    // Cost tracking
    options.UseCostTracking();
});
```

## Troubleshooting

### "Provider not found"
- Make sure you've added the provider in `AddAIClient`
- Check that your API keys are set correctly

### "Model not supported"
- Verify the model name matches the provider
  - OpenAI: `gpt-4o`, `gpt-4-turbo`, `gpt-3.5-turbo`
  - Anthropic: `claude-3-5-sonnet-20241022`, `claude-3-opus-20240229`
  - Gemini: `gemini-pro`, `gemini-1.5-pro`

### Authentication errors
- Double-check your API keys
- Ensure environment variables are set before running

## Next Steps

- Explore streaming with `StreamChatAsync`
- Try different models and providers
- Enable and configure enterprise features
- Build your own AI-powered application!
