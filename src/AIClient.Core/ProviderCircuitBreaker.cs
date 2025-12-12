using AIClient.Abstractions;
using Microsoft.Extensions.Logging;

namespace AIClient.Core;

/// <summary>
/// Circuit breaker implementation for provider fault tolerance
/// </summary>
public class ProviderCircuitBreaker : ICircuitBreaker
{
    private readonly ILogger<ProviderCircuitBreaker> _logger;
    private readonly CircuitBreakerOptions _options;
    private readonly object _lock = new();
    
    private CircuitState _state = CircuitState.Closed;
    private int _failureCount;
    private int _successCount;
    private DateTime? _lastFailureTime;
    private DateTime? _openedAt;

    public CircuitState State => _state;

    public ProviderCircuitBreaker(
        CircuitBreakerOptions options,
        ILogger<ProviderCircuitBreaker> logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<T> ExecuteAsync<T>(
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        // Check if circuit is open
        if (_state == CircuitState.Open)
        {
            if (ShouldAttemptReset())
            {
                TransitionToHalfOpen();
            }
            else
            {
                throw new CircuitBreakerOpenException(
                    $"Circuit breaker is open. Retry after {GetTimeUntilRetry()}");
            }
        }

        try
        {
            var result = await action();
            OnSuccess();
            return result;
        }
        catch (Exception ex)
        {
            OnFailure(ex);
            throw;
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _state = CircuitState.Closed;
            _failureCount = 0;
            _successCount = 0;
            _lastFailureTime = null;
            _openedAt = null;
            
            _logger.LogInformation("Circuit breaker reset to closed state");
        }
    }

    public CircuitBreakerStatistics GetStatistics()
    {
        lock (_lock)
        {
            return new CircuitBreakerStatistics
            {
                FailureCount = _failureCount,
                SuccessCount = _successCount,
                LastFailureTime = _lastFailureTime,
                TimeUntilRetry = GetTimeUntilRetry()
            };
        }
    }

    private void OnSuccess()
    {
        lock (_lock)
        {
            _successCount++;
            
            if (_state == CircuitState.HalfOpen)
            {
                if (_successCount >= _options.SuccessThreshold)
                {
                    TransitionToClosed();
                }
            }
            else if (_state == CircuitState.Closed)
            {
                _failureCount = Math.Max(0, _failureCount - 1);
            }
        }
    }

    private void OnFailure(Exception exception)
    {
        lock (_lock)
        {
            _failureCount++;
            _lastFailureTime = DateTime.UtcNow;
            
            _logger.LogWarning(exception, 
                "Circuit breaker failure {Count}/{Threshold}", 
                _failureCount, _options.FailureThreshold);

            if (_state == CircuitState.HalfOpen)
            {
                TransitionToOpen();
            }
            else if (_failureCount >= _options.FailureThreshold)
            {
                TransitionToOpen();
            }
        }
    }

    private bool ShouldAttemptReset()
    {
        if (_openedAt == null) return false;
        return DateTime.UtcNow - _openedAt.Value >= _options.ResetTimeout;
    }

    private void TransitionToOpen()
    {
        _state = CircuitState.Open;
        _openedAt = DateTime.UtcNow;
        _logger.LogError("Circuit breaker opened after {Count} failures", _failureCount);
    }

    private void TransitionToHalfOpen()
    {
        _state = CircuitState.HalfOpen;
        _successCount = 0;
        _logger.LogInformation("Circuit breaker transitioned to half-open state");
    }

    private void TransitionToClosed()
    {
        _state = CircuitState.Closed;
        _failureCount = 0;
        _successCount = 0;
        _openedAt = null;
        _logger.LogInformation("Circuit breaker closed after successful recovery");
    }

    private TimeSpan? GetTimeUntilRetry()
    {
        if (_state != CircuitState.Open || _openedAt == null)
            return null;
            
        var elapsed = DateTime.UtcNow - _openedAt.Value;
        var remaining = _options.ResetTimeout - elapsed;
        
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }
}

/// <summary>
/// Circuit breaker configuration options
/// </summary>
public class CircuitBreakerOptions
{
    public int FailureThreshold { get; init; } = 5;
    public int SuccessThreshold { get; init; } = 2;
    public TimeSpan ResetTimeout { get; init; } = TimeSpan.FromSeconds(30);
}

/// <summary>
/// Exception thrown when circuit breaker is open
/// </summary>
public class CircuitBreakerOpenException : AIException
{
    public CircuitBreakerOpenException(string message) : base(message) { }
}
