using AIClient.Abstractions;
using System.Text.RegularExpressions;

namespace AIClient.Core;

public class InputValidator : IInputValidator
{
    private readonly InputValidationOptions _options;
    private static readonly Regex HtmlRegex = new(@"<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex InjectionRegex = new(@"(ignore|disregard|forget).*(previous|above|instructions)", 
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public InputValidator(InputValidationOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public ValidationResult Validate(ChatRequest request)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        // Check message count
        if (request.Messages.Count > _options.MaxMessagesCount)
        {
            errors.Add($"Too many messages: {request.Messages.Count} (max: {_options.MaxMessagesCount})");
        }

        // Check each message
        foreach (var message in request.Messages)
        {
            // Empty messages
            if (_options.BlockEmptyMessages && string.IsNullOrWhiteSpace(message.Content))
            {
                errors.Add("Empty message detected");
            }

            // Message length
            if (message.Content.Length > _options.MaxMessageLength)
            {
                errors.Add($"Message too long: {message.Content.Length} chars (max: {_options.MaxMessageLength})");
            }

            // Prompt injection
            if (_options.BlockPromptInjection && InjectionRegex.IsMatch(message.Content))
            {
                warnings.Add("Potential prompt injection detected");
            }

            // Excessive repetition
            if (_options.BlockExcessiveRepetition && HasExcessiveRepetition(message.Content))
            {
                warnings.Add("Excessive repetition detected");
            }

            // Custom blocked patterns
            foreach (var pattern in _options.BlockedPatterns)
            {
                if (message.Content.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"Blocked pattern detected: {pattern}");
                }
            }
        }

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors,
            Warnings = warnings
        };
    }

    public ChatRequest Sanitize(ChatRequest request)
    {
        var sanitizedMessages = request.Messages.Select(m => new ChatMessage
        {
            Role = m.Role,
            Content = SanitizeContent(m.Content),
            Name = m.Name
        }).ToList();

        return new ChatRequest
        {
            Model = request.Model,
            Messages = sanitizedMessages,
            MaxTokens = request.MaxTokens,
            Temperature = request.Temperature,
            TopP = request.TopP,
            StopSequences = request.StopSequences
        };
    }

    private string SanitizeContent(string content)
    {
        var sanitized = content;

        // Remove HTML if enabled
        if (_options.SanitizeHTML)
        {
            sanitized = HtmlRegex.Replace(sanitized, string.Empty);
        }

        // Trim excessive whitespace
        sanitized = Regex.Replace(sanitized, @"\s+", " ").Trim();

        // Limit length
        if (sanitized.Length > _options.MaxMessageLength)
        {
            sanitized = sanitized.Substring(0, _options.MaxMessageLength);
        }

        return sanitized;
    }

    private bool HasExcessiveRepetition(string content)
    {
        if (content.Length < 100) return false;

        // Check for repeated patterns
        var words = content.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 10) return false;

        var wordCounts = new Dictionary<string, int>();
        foreach (var word in words)
        {
            wordCounts[word] = wordCounts.GetValueOrDefault(word, 0) + 1;
        }

        // If any word appears more than 30% of the time, it's excessive
        var maxCount = wordCounts.Values.Max();
        return (double)maxCount / words.Length > 0.3;
    }
}
