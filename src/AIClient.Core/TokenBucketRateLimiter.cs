using AIClient.Abstractions;

namespace AIClient.Core;

/// <summary>
/// Token bucket rate limiter implementation
/// </summary>
public class TokenBucketRateLimiter : IRateLimiter
{
    private readonly RateLimitOptions _options;
    private readonly SemaphoreSlim _semaphore;
    private readonly object _lock = new();
    
    private int _availableTokens;
    private DateTime _lastRefillTime;
    private int _requestsInWindow;
    private DateTime _windowStart;

    public TokenBucketRateLimiter(RateLimitOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _availableTokens = options.MaxTokens;
        _lastRefillTime = DateTime.UtcNow;
        _windowStart = DateTime.UtcNow;
        _semaphore = new SemaphoreSlim(1, 1);
    }

    public async Task WaitAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            await _semaphore.WaitAsync(cancellationToken);
            try
            {
                RefillTokens();
                
                if (_availableTokens > 0)
                {
                    _availableTokens--;
                    IncrementWindowCounter();
                    return;
                }
                
                var waitTime = CalculateWaitTime();
                
                if (waitTime > TimeSpan.Zero)
                {
                    await Task.Delay(waitTime, cancellationToken);
                }
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }

    public bool TryAcquire()
    {
        lock (_lock)
        {
            RefillTokens();
            
            if (_availableTokens > 0)
            {
                _availableTokens--;
                IncrementWindowCounter();
                return true;
            }
            
            return false;
        }
    }

    public RateLimitStatistics GetStatistics()
    {
        lock (_lock)
        {
            RefillTokens();
            ResetWindowIfNeeded();
            
            return new RateLimitStatistics
            {
                AvailableTokens = _availableTokens,
                RequestsInWindow = _requestsInWindow,
                WindowResetTime = _windowStart.Add(_options.WindowDuration)
            };
        }
    }

    private void RefillTokens()
    {
        var now = DateTime.UtcNow;
        var timePassed = now - _lastRefillTime;
        var tokensToAdd = (int)(timePassed.TotalMilliseconds / _options.RefillInterval.TotalMilliseconds);
        
        if (tokensToAdd > 0)
        {
            _availableTokens = Math.Min(_availableTokens + tokensToAdd, _options.MaxTokens);
            _lastRefillTime = now;
        }
    }

    private void IncrementWindowCounter()
    {
        ResetWindowIfNeeded();
        _requestsInWindow++;
    }

    private void ResetWindowIfNeeded()
    {
        var now = DateTime.UtcNow;
        if (now - _windowStart >= _options.WindowDuration)
        {
            _windowStart = now;
            _requestsInWindow = 0;
        }
    }

    private TimeSpan CalculateWaitTime()
    {
        return _options.RefillInterval;
    }
}

/// <summary>
/// Rate limit configuration options
/// </summary>
public class RateLimitOptions
{
    public int MaxTokens { get; init; } = 10;
    public TimeSpan RefillInterval { get; init; } = TimeSpan.FromSeconds(1);
    public TimeSpan WindowDuration { get; init; } = TimeSpan.FromMinutes(1);
    public int RequestsPerWindow { get; init; } = 100;
}
