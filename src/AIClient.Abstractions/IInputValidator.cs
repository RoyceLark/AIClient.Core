namespace AIClient.Abstractions;

public interface IInputValidator
{
    ValidationResult Validate(ChatRequest request);
    ChatRequest Sanitize(ChatRequest request);
}

public class InputValidationOptions
{
    public int MaxMessageLength { get; init; } = 10000;
    public int MaxMessagesCount { get; init; } = 50;
    public bool BlockPromptInjection { get; init; } = true;
    public bool SanitizeHTML { get; init; } = true;
    public bool BlockExcessiveRepetition { get; init; } = true;
    public bool BlockEmptyMessages { get; init; } = true;
    public HashSet<string> BlockedPatterns { get; init; } = new();
}

public class ValidationResult
{
    public bool IsValid { get; init; }
    public List<string> Errors { get; init; } = new();
    public List<string> Warnings { get; init; } = new();
}

public class ValidationException : AIException
{
    public ValidationResult ValidationResult { get; }

    public ValidationException(ValidationResult result) 
        : base($"Validation failed: {string.Join(", ", result.Errors)}")
    {
        ValidationResult = result;
    }
}
