namespace AIClient.Abstractions;

/// <summary>
/// Base exception for AI client errors
/// </summary>
public class AIException : Exception
{
    public string? ProviderName { get; init; }
    public int? StatusCode { get; init; }
    public string? ErrorCode { get; init; }

    public AIException(string message) : base(message) { }

    public AIException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// Exception thrown when all provider fallbacks fail
/// </summary>
public class AIProviderException : AIException
{
    public AIProviderException(string message) : base(message) { }
    public AIProviderException(string message, Exception inner) : base(message, inner) { }
}
