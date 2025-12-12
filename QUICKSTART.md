# CoreAIClient Quick Start Guide

Get up and running with CoreAIClient in 5 minutes!

## Step 1: Install

```bash
dotnet new console -n MyAIApp
cd MyAIApp
dotnet add package CoreAIClient
dotnet add package CoreAIClient.Providers.OpenAI
dotnet add package CoreAIClient.DependencyInjection
```

## Step 2: Basic Setup

Create `Program.cs`:

```csharp
using CoreAIClient.Abstractions;
using CoreAIClient.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddCoreAIClient(options =>
{
    options.AddOpenAIProvider(new ProviderConfig
    {
        ProviderName = "openai",
        ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")!,
        DefaultModel = "gpt-4"
    });
});

var host = builder.Build();
var client = host.Services.GetRequiredService<IAIClient>();

// Your first AI chat!
var request = new ChatRequest
{
    Model = "gpt-4",
    Messages = new List<ChatMessage>
    {
        ChatMessage.User("Say hello!")
    }
};

var response = await client.ChatCompletionAsync(request);
Console.WriteLine(response.Content);
```

## Step 3: Set Your API Key

```bash
# Linux/Mac
export OPENAI_API_KEY="your-key-here"

# Windows (PowerShell)
$env:OPENAI_API_KEY="your-key-here"

# Windows (CMD)
set OPENAI_API_KEY=your-key-here
```

## Step 4: Run

```bash
dotnet run
```

## Next Steps

- Try streaming: Replace `ChatCompletionAsync` with `StreamChatAsync`
- Add more providers: Anthropic, Gemini, Ollama
- Explore the [full documentation](README.md)

That's it! You now have a working AI client. 🎉
