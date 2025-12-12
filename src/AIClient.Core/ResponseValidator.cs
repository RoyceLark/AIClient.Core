using AIClient.Abstractions;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AIClient.Core;

public class ResponseValidator : IResponseValidator
{
    private readonly ResponseValidationOptions _options;

    public ResponseValidator(ResponseValidationOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<ResponseValidationResult> ValidateAsync(
        ChatResponse response,
        ChatRequest originalRequest,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        var shouldRetry = false;

        // Check if response exists
        if (string.IsNullOrWhiteSpace(response.Content))
        {
            errors.Add("Response is empty");
            shouldRetry = true;
        }
        else
        {
            // Minimum length
            if (response.Content.Length < _options.MinLength)
            {
                warnings.Add($"Response is very short: {response.Content.Length} chars");
            }

            // Complete sentences
            if (_options.RequireCompleteSentences && !EndsWithSentence(response.Content))
            {
                warnings.Add("Response does not end with complete sentence");
            }

            // Refusal detection
            if (_options.BlockRefusals && IsRefusal(response.Content))
            {
                errors.Add("Response is a refusal");
                shouldRetry = true;
            }

            // JSON mode validation
            if (originalRequest.JsonMode && _options.ValidateJSONMode)
            {
                if (!IsValidJSON(response.Content))
                {
                    errors.Add("Response is not valid JSON despite JSON mode");
                    shouldRetry = true;
                }
            }

            // Check finish reason
            if (response.FinishReason == "length")
            {
                warnings.Add("Response was cut off due to length limit");
            }
        }

        // Run custom validators
        foreach (var validator in _options.CustomValidators)
        {
            var customResult = validator.ValidateAsync(response, originalRequest, cancellationToken).Result;
            errors.AddRange(customResult.Errors);
            warnings.AddRange(customResult.Warnings);
            shouldRetry = shouldRetry || customResult.ShouldRetry;
        }

        var severity = errors.Any() ? ValidationSeverity.Error : 
                      warnings.Any() ? ValidationSeverity.Warning : 
                      ValidationSeverity.Info;

        return Task.FromResult(new ResponseValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors,
            Warnings = warnings,
            ShouldRetry = shouldRetry && errors.Count > 0,
            Severity = severity
        });
    }

    public bool ShouldRetry(ResponseValidationResult result)
    {
        return result.ShouldRetry;
    }

    private bool EndsWithSentence(string content)
    {
        var trimmed = content.TrimEnd();
        return trimmed.EndsWith('.') || 
               trimmed.EndsWith('!') || 
               trimmed.EndsWith('?');
    }

    private bool IsRefusal(string content)
    {
        var lowerContent = content.ToLower();
        return _options.RefusalPatterns.Any(pattern => 
            lowerContent.Contains(pattern));
    }

    private bool IsValidJSON(string content)
    {
        try
        {
            JsonDocument.Parse(content);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
