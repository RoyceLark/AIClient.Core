namespace AIClient.Providers.Ollama;

public class OllamaConfig
{
    public string BaseUrl { get; init; } = "http://localhost:11434";
    public TimeSpan? Timeout { get; init; }
}
