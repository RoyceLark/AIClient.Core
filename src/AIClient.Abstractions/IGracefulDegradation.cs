namespace AIClient.Abstractions;

public interface IGracefulDegradation
{
    Task<ChatResponse> ExecuteWithDegradationAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);

    string[] GetFallbackChain(string primaryModel);
    Task<string[]> GetFallbackChainAsync(string primaryModel, CancellationToken cancellationToken = default);
}

public class GracefulDegradationOptions
{
    public Dictionary<string, string[]> ModelFallbackChains { get; init; } = new()
    {
        ["gpt-4"] = new[] { "gpt-4-turbo", "gpt-3.5-turbo", "llama2" },
        ["claude-3-opus"] = new[] { "claude-3-5-sonnet", "claude-3-haiku", "gpt-3.5-turbo" },
        ["gemini-1.5-pro"] = new[] { "gemini-1.5-flash", "gpt-3.5-turbo" }
    };
    
    public bool MaxTokenDegradation { get; init; } = true;
    public bool TemperatureDegradation { get; init; } = true;
    public bool AutoRetryWithDegradation { get; init; } = true;
    public int MaxDegradationAttempts { get; init; } = 3;
}
