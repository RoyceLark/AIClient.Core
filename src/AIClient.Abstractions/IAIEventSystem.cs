namespace AIClient.Abstractions;

public interface IAIEventSystem
{
    event EventHandler<RequestStartedEventArgs>? RequestStarted;
    event EventHandler<RequestCompletedEventArgs>? RequestCompleted;
    event EventHandler<RateLimitEventArgs>? RateLimitHit;
    event EventHandler<CostThresholdEventArgs>? CostThresholdExceeded;
    event EventHandler<ErrorEventArgs>? ErrorOccurred;
}

public class RequestStartedEventArgs : EventArgs
{
    public string Provider { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

public class RequestCompletedEventArgs : EventArgs
{
    public string Provider { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public TimeSpan Duration { get; init; }
    public decimal Cost { get; init; }
    public int Tokens { get; init; }
    public bool Success { get; init; }
}

public class RateLimitEventArgs : EventArgs
{
    public string Provider { get; init; } = string.Empty;
    public TimeSpan RetryAfter { get; init; }
}

public class CostThresholdEventArgs : EventArgs
{
    public decimal TotalCost { get; init; }
    public decimal Threshold { get; init; }
    public TimeSpan Period { get; init; }
}

public class ErrorEventArgs : EventArgs
{
    public Exception Exception { get; init; } = new Exception();
    public string Provider { get; init; } = string.Empty;
    public string Operation { get; init; } = string.Empty;
}
