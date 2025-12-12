namespace AIClient.Providers.Anthropic;

public class AnthropicConfig
{
    public string ApiKey { get; init; } = string.Empty;
    public string? BaseUrl { get; init; }
    public string? ApiVersion { get; init; }
}
