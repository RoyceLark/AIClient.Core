namespace AIClient.Abstractions;

public interface IContentSafety
{
    Task<ContentModerationResult> ModerateAsync(
        string content,
        CancellationToken cancellationToken = default);
    
    bool IsContentSafe(ContentModerationResult result);
}

public class ContentModerationResult
{
    public bool Flagged { get; init; }
    public Dictionary<string, bool> Categories { get; init; } = new();
    public Dictionary<string, double> CategoryScores { get; init; } = new();
}

public class ContentSafetyOptions
{
    public bool BlockHateSpeech { get; init; } = true;
    public bool BlockSexualContent { get; init; } = true;
    public bool BlockViolence { get; init; } = true;
    public bool BlockSelfHarm { get; init; } = true;
    public HashSet<string> CustomBlockedWords { get; init; } = new();
    public bool UseOpenAIModeration { get; init; } = true;
}
