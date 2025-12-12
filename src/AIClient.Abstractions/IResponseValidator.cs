namespace AIClient.Abstractions;

public interface IResponseValidator
{
    Task<ResponseValidationResult> ValidateAsync(
        ChatResponse response,
        ChatRequest originalRequest,
        CancellationToken cancellationToken = default);

    bool ShouldRetry(ResponseValidationResult result);
}

public class ResponseValidationOptions
{
    public int MinLength { get; init; } = 10;
    public bool RequireCompleteSentences { get; init; } = true;
    public bool BlockRefusals { get; init; } = true;
    public bool ValidateJSONMode { get; init; } = true;
    public int MaxRetries { get; init; } = 3;
    public List<IResponseValidator> CustomValidators { get; init; } = new();
    public HashSet<string> RefusalPatterns { get; init; } = new()
    {
        "i cannot", "i can't", "i'm sorry", "i am sorry",
        "i'm unable", "i am unable", "i don't have access"
    };
}

public class ResponseValidationResult
{
    public bool IsValid { get; init; }
    public List<string> Errors { get; init; } = new();
    public List<string> Warnings { get; init; } = new();
    public bool ShouldRetry { get; init; }
    public ValidationSeverity Severity { get; init; }
}

public enum ValidationSeverity
{
    Info,
    Warning,
    Error,
    Critical
}
