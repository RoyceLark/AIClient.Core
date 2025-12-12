namespace AIClient.Providers.OpenAI;

public class OpenAIConfig
{
    public string ApiKey { get; init; } = string.Empty;
    public string? BaseUrl { get; init; }
    public string? Organization { get; init; }
    public TimeSpan? Timeout { get; init; }
}
