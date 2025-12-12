using AIClient.Abstractions;
using Microsoft.Extensions.Logging;

namespace AIClient.Core;

public class TimeoutManager : ITimeoutManager
{
    private readonly TimeoutOptions _options;
    private readonly ILogger<TimeoutManager> _logger;

    public TimeoutManager(TimeoutOptions options, ILogger<TimeoutManager> logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<T> ExecuteWithTimeoutAsync<T>(
        Func<CancellationToken, Task<T>> action,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts = new CancellationTokenSource(timeout);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, timeoutCts.Token);

        try
        {
            return await action(linkedCts.Token);
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested)
        {
            _logger.LogError("Operation timed out after {Timeout}", timeout);
            
            if (_options.ThrowOnTimeout)
            {
                throw new TimeoutException($"Operation timed out after {timeout}");
            }
            
            throw;
        }
    }
}
