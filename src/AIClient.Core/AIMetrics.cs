using AIClient.Abstractions;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace AIClient.Core;

/// <summary>
/// Metrics implementation for AI operations
/// </summary>
public class AIMetrics : IAIMetrics
{
    private static readonly ActivitySource ActivitySource = new("AIClient", "1.0.0");
    
    private readonly ConcurrentDictionary<string, ProviderStats> _providerStats = new();
    private int _totalRequests;
    private int _totalErrors;
    private readonly ConcurrentQueue<TimeSpan> _durations = new();

    public void RecordRequest(
        string provider,
        string model,
        int promptTokens,
        int completionTokens,
        TimeSpan duration,
        bool success)
    {
        Interlocked.Increment(ref _totalRequests);
        
        if (!success)
        {
            Interlocked.Increment(ref _totalErrors);
        }

        _durations.Enqueue(duration);
        
        // Keep only last 1000 durations
        while (_durations.Count > 1000)
        {
            _durations.TryDequeue(out _);
        }

        var stats = _providerStats.GetOrAdd(provider, _ => new ProviderStats());
        stats.RecordRequest(promptTokens + completionTokens, duration, success);
    }

    public Activity? StartActivity(string operationName)
    {
        return ActivitySource.StartActivity(operationName);
    }

    public MetricsSnapshot GetSnapshot()
    {
        var avgDuration = _durations.Any() 
            ? TimeSpan.FromMilliseconds(_durations.Average(d => d.TotalMilliseconds))
            : TimeSpan.Zero;

        return new MetricsSnapshot
        {
            ProviderMetrics = _providerStats.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.ToProviderMetrics(kvp.Key)),
            TotalRequests = _totalRequests,
            TotalErrors = _totalErrors,
            AverageDuration = avgDuration
        };
    }

    private class ProviderStats
    {
        private int _requestCount;
        private int _errorCount;
        private int _totalTokens;
        private readonly ConcurrentQueue<TimeSpan> _durations = new();

        public void RecordRequest(int tokens, TimeSpan duration, bool success)
        {
            Interlocked.Increment(ref _requestCount);
            Interlocked.Add(ref _totalTokens, tokens);
            
            if (!success)
            {
                Interlocked.Increment(ref _errorCount);
            }

            _durations.Enqueue(duration);
            
            while (_durations.Count > 100)
            {
                _durations.TryDequeue(out _);
            }
        }

        public ProviderMetrics ToProviderMetrics(string providerName)
        {
            var avgDuration = _durations.Any()
                ? TimeSpan.FromMilliseconds(_durations.Average(d => d.TotalMilliseconds))
                : TimeSpan.Zero;

            var successRate = _requestCount > 0
                ? (double)(_requestCount - _errorCount) / _requestCount
                : 0;

            return new ProviderMetrics
            {
                ProviderName = providerName,
                RequestCount = _requestCount,
                ErrorCount = _errorCount,
                TotalTokensUsed = _totalTokens,
                AverageDuration = avgDuration,
                SuccessRate = successRate
            };
        }
    }
}
