using AIClient.Abstractions;
using Microsoft.Extensions.Logging;

namespace AIClient.Core;

public class GracefulDegradationService : IGracefulDegradation
{
    private readonly IAIClient _client;
    private readonly GracefulDegradationOptions _options;
    private readonly ILogger<GracefulDegradationService> _logger;

    public GracefulDegradationService(
        IAIClient client,
        GracefulDegradationOptions options,
        ILogger<GracefulDegradationService> logger)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    public Task<string[]> GetFallbackChainAsync(
    string primaryModel,
    CancellationToken cancellationToken = default)
    {
        var chain = GetFallbackChain(primaryModel);
        return Task.FromResult(chain);
    }
    public async Task<ChatResponse> ExecuteWithDegradationAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        var fallbackChain = GetFallbackChain(request.Model);
        Exception? lastException = null;

        foreach (var model in fallbackChain)
        {
            try
            {
                _logger.LogInformation("Attempting request with model: {Model}", model);

                var degradedRequest = DegradeRequest(request, model);
                var response = await _client.ChatCompletionAsync(degradedRequest, cancellationToken);

                if (model != request.Model)
                {
                    _logger.LogWarning(
                        "Successfully degraded from {Original} to {Fallback}",
                        request.Model, model);
                }

                return response;
            }
            catch (Exception ex)
            {
                lastException = ex;
                _logger.LogWarning(
                    ex,
                    "Failed with model {Model}, trying next fallback",
                    model);
            }
        }

        throw new AIProviderException(
            $"All fallback models failed for original model {request.Model}",
            lastException);
    }

    public string[] GetFallbackChain(string primaryModel)
    {
        if (_options.ModelFallbackChains.TryGetValue(primaryModel, out var chain))
        {
            return new[] { primaryModel }.Concat(chain).ToArray();
        }

        // Default fallback: try original model only
        return new[] { primaryModel };
    }

    private ChatRequest DegradeRequest(ChatRequest original, string newModel)
    {
        var degraded = new ChatRequest
        {
            Model = newModel,
            Messages = original.Messages,
            MaxTokens = original.MaxTokens,
            Temperature = original.Temperature,
            TopP = original.TopP,
            StopSequences = original.StopSequences
        };

        // Degrade max tokens if enabled
        if (_options.MaxTokenDegradation && original.MaxTokens.HasValue)
        {
            // Reduce by 25% for each degradation
            degraded = new ChatRequest
            {
                Model = degraded.Model,
                Messages = degraded.Messages,
                MaxTokens = (int)(original.MaxTokens.Value * 0.75),
                Temperature = degraded.Temperature,
                TopP = degraded.TopP,
                StopSequences = degraded.StopSequences
            };
        }

        // Increase temperature slightly for more creative fallback models
        if (_options.TemperatureDegradation && original.Temperature.HasValue)
        {
            degraded = new ChatRequest
            {
                Model = degraded.Model,
                Messages = degraded.Messages,
                MaxTokens = degraded.MaxTokens,
                Temperature = Math.Min(original.Temperature.Value + 0.1, 1.0),
                TopP = degraded.TopP,
                StopSequences = degraded.StopSequences
            };
        }

        return degraded;
    }
}
