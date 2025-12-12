using AIClient.Abstractions;

namespace AIClient.Core;

public class ContentSafetyService : IContentSafety
{
    private readonly ContentSafetyOptions _options;

    public ContentSafetyService(ContentSafetyOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<ContentModerationResult> ModerateAsync(
        string content,
        CancellationToken cancellationToken = default)
    {
        var result = new ContentModerationResult
        {
            Flagged = false,
            Categories = new Dictionary<string, bool>
            {
                ["hate"] = CheckHateSpeech(content),
                ["sexual"] = CheckSexualContent(content),
                ["violence"] = CheckViolence(content),
                ["self-harm"] = CheckSelfHarm(content),
                ["custom"] = CheckCustomWords(content)
            }
        };

        return new ContentModerationResult()
        {
            Flagged = result.Categories.Values.Any(v => v)
        };
        
    }

    public bool IsContentSafe(ContentModerationResult result)
    {
        return !result.Flagged;
    }

    private bool CheckHateSpeech(string content)
    {
        if (!_options.BlockHateSpeech) return false;
        // Simplified - production would use ML model
        var hateWords = new[] { "hate", "offensive" };
        return hateWords.Any(w => content.Contains(w, StringComparison.OrdinalIgnoreCase));
    }

    private bool CheckSexualContent(string content)
    {
        if (!_options.BlockSexualContent) return false;
        return false; // Simplified
    }

    private bool CheckViolence(string content)
    {
        if (!_options.BlockViolence) return false;
        return false; // Simplified
    }

    private bool CheckSelfHarm(string content)
    {
        if (!_options.BlockSelfHarm) return false;
        return false; // Simplified
    }

    private bool CheckCustomWords(string content)
    {
        return _options.CustomBlockedWords.Any(w => 
            content.Contains(w, StringComparison.OrdinalIgnoreCase));
    }
}
