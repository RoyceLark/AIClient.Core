using AIClient.Abstractions;

namespace AIClient.Core;

public class AIEventSystem : IAIEventSystem
{
    public event EventHandler<RequestStartedEventArgs>? RequestStarted;
    public event EventHandler<RequestCompletedEventArgs>? RequestCompleted;
    public event EventHandler<RateLimitEventArgs>? RateLimitHit;
    public event EventHandler<CostThresholdEventArgs>? CostThresholdExceeded;
    public event EventHandler<AIClient.Abstractions.ErrorEventArgs>? ErrorOccurred;

    public void OnRequestStarted(RequestStartedEventArgs args)
    {
        RequestStarted?.Invoke(this, args);
    }

    public void OnRequestCompleted(RequestCompletedEventArgs args)
    {
        RequestCompleted?.Invoke(this, args);
    }

    public void OnRateLimitHit(RateLimitEventArgs args)
    {
        RateLimitHit?.Invoke(this, args);
    }

    public void OnCostThresholdExceeded(CostThresholdEventArgs args)
    {
        CostThresholdExceeded?.Invoke(this, args);
    }

    public void OnErrorOccurred(AIClient.Abstractions.ErrorEventArgs args)
    {
        ErrorOccurred?.Invoke(this, args);
    }
}
