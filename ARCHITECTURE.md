# CoreAIClient Architecture

## Overview

CoreAIClient is designed with a clean, layered architecture that separates concerns and allows for easy extensibility.

## Project Structure

```
CoreAIClient/
├── src/
│   ├── CoreAIClient.Abstractions/         # Core interfaces and models
│   ├── CoreAIClient.Core/                 # Main implementation
│   ├── CoreAIClient.Providers.OpenAI/     # OpenAI provider
│   ├── CoreAIClient.Providers.Anthropic/  # Anthropic provider
│   ├── CoreAIClient.Providers.GoogleGemini/ # Google Gemini provider
│   ├── CoreAIClient.Providers.Ollama/     # Ollama provider
│   └── CoreAIClient.DependencyInjection/  # DI extensions
├── tests/
│   └── CoreAIClient.Tests/                # Unit tests
└── samples/
    └── CoreAIClient.Samples/              # Sample application
```

## Layer Descriptions

### 1. Abstractions Layer (`CoreAIClient.Abstractions`)

Contains all interfaces and models that define the contract:

- **Interfaces:**
  - `IAIClient` - Main client interface
  - `IAIProvider` - Provider implementation interface
  - `ITokenCounter` - Token counting interface

- **Models:**
  - `ChatMessage`, `ChatRequest`, `ChatResponse`, `ChatDelta`
  - `EmbeddingRequest`, `EmbeddingResponse`, `Embedding`
  - `ProviderConfig`, `TokenUsage`
  - `AIException`, `AIProviderException`

**No dependencies** on other layers or external packages.

### 2. Core Layer (`CoreAIClient.Core`)

Contains the main implementation:

- **CoreAIClientImplementation** - Main façade that routes requests to providers
- **BaseAIProvider** - Base class for provider implementations with common functionality
- **StreamingHelper** - Utilities for parsing SSE and NDJSON streams
- **SafeJsonMode** - JSON extraction and repair utilities
- **SimpleTokenCounter** - Basic token counting implementation
- **RetryPolicies** - Polly-based retry logic

**Dependencies:** Abstractions, Microsoft.Extensions, Polly

### 3. Provider Layer

Each provider is a separate project implementing `BaseAIProvider`:

#### OpenAI Provider
- Implements chat completions, streaming, and embeddings
- Handles OpenAI-specific API format and SSE streaming
- Supports GPT-4, GPT-3.5, O1 series

#### Anthropic Provider  
- Implements chat completions and streaming
- Handles Anthropic's message format with separate system messages
- Supports Claude 3 and 3.5 models

#### Google Gemini Provider
- Implements chat completions and streaming
- Handles Gemini's content/parts format
- Supports Gemini 1.5 Pro and Flash

#### Ollama Provider
- Implements chat completions, streaming, and embeddings
- Connects to local Ollama instance
- Supports any locally available model

**Dependencies:** Abstractions, Core, Microsoft.Extensions.Http

### 4. Dependency Injection Layer (`CoreAIClient.DependencyInjection`)

Provides extension methods for easy DI registration:

- `AddCoreAIClient()` - Registers the main client
- `AddOpenAIProvider()` - Registers OpenAI provider
- `AddAnthropicProvider()` - Registers Anthropic provider
- `AddGeminiProvider()` - Registers Gemini provider
- `AddOllamaProvider()` - Registers Ollama provider

**Dependencies:** All provider packages, Microsoft.Extensions.DependencyInjection

## Key Design Patterns

### 1. Façade Pattern
`CoreAIClientImplementation` acts as a façade, providing a simple unified interface while managing complex provider routing internally.

### 2. Strategy Pattern
Each provider is a strategy implementation of `IAIProvider`, allowing runtime provider selection and swapping.

### 3. Chain of Responsibility
Provider fallback mechanism tries providers in sequence until one succeeds.

### 4. Dependency Injection
Full constructor injection throughout, making the library testable and flexible.

### 5. Builder Pattern
`CoreAIClientBuilder` provides a fluent API for configuration.

## Data Flow

### Chat Completion Flow

```
User Request
    ↓
IAIClient.ChatCompletionAsync()
    ↓
CoreAIClientImplementation
    ↓
Select Provider (based on model)
    ↓
IAIProvider.ChatCompletionAsync()
    ↓
HTTP Request with Retry Policy
    ↓
Parse Provider-Specific Response
    ↓
Map to ChatResponse
    ↓
Return to User
```

### Streaming Flow

```
User Request
    ↓
IAIClient.StreamChatAsync()
    ↓
CoreAIClientImplementation
    ↓
Select Provider
    ↓
IAIProvider.StreamChatAsync()
    ↓
HTTP Streaming Request
    ↓
Parse SSE/NDJSON Stream
    ↓
Yield ChatDelta items
    ↓
IAsyncEnumerable<ChatDelta> to User
```

### Fallback Flow

```
Primary Provider Request
    ↓
Exception Occurs
    ↓
Log Error
    ↓
Get Fallback Provider
    ↓
Retry with Fallback
    ↓
Success or AIProviderException
```

## Extension Points

### Adding a New Provider

1. Create new project: `CoreAIClient.Providers.YourProvider`
2. Reference Abstractions and Core
3. Create provider class extending `BaseAIProvider`
4. Implement required methods
5. Add extension method in DI project
6. Add tests

### Custom Token Counter

Implement `ITokenCounter` interface and register in DI:

```csharp
services.AddSingleton<ITokenCounter, YourTokenCounter>();
```

### Custom Retry Policy

Override in provider constructor:

```csharp
RetryPolicy = Policy<HttpResponseMessage>
    .Handle<HttpRequestException>()
    .WaitAndRetryAsync(/* your policy */);
```

## Testing Strategy

- Unit tests for core logic (provider selection, fallback)
- Mock providers for testing client behavior
- Integration tests for actual provider implementations (optional)
- Use `Moq` for mocking dependencies

## Performance Considerations

- HttpClient reuse via IHttpClientFactory
- Streaming to avoid memory bloat on large responses
- Async/await throughout for scalability
- Retry policies prevent cascading failures

## Security Considerations

- API keys never logged
- HTTPS enforced for all providers
- No credentials in source code
- Environment variable support for secrets
- Request/response sanitization in logs

## Future Enhancements

- Plugin architecture for custom providers
- Advanced load balancing (weighted, round-robin)
- Request/response middleware pipeline
- Caching layer
- OpenTelemetry integration
- Circuit breaker pattern
