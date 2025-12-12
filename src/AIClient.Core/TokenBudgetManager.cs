using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

public class TokenBudgetManager : ITokenBudgetManager
{
    private readonly TokenBudgetOptions _options;
    private readonly ConcurrentDictionary<string, UserBudget> _userBudgets = new();
    private long _dailyTokensUsed;
    private DateTime _dailyResetTime = DateTime.UtcNow.Date.AddDays(1);

    public TokenBudgetManager(TokenBudgetOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<bool> CheckBudgetAsync(string userId, int estimatedTokens, CancellationToken cancellationToken = default)
    {
        ResetIfNeeded();

        // Check per-request limit
        if (estimatedTokens > _options.PerRequestTokenLimit)
        {
            var exceeded = new BudgetExceeded
            {
                UserId = userId,
                TokensRequested = estimatedTokens,
                TokensAvailable = _options.PerRequestTokenLimit,
                BudgetType = BudgetType.PerRequest
            };

            var action = _options.OnBudgetExceeded?.Invoke(exceeded) ?? BudgetAction.Block;
            if (action == BudgetAction.Block)
            {
                return Task.FromResult(false);
            }
        }

        // Check daily limit
        if (_dailyTokensUsed + estimatedTokens > _options.DailyTokenLimit)
        {
            var exceeded = new BudgetExceeded
            {
                UserId = userId,
                TokensRequested = estimatedTokens,
                TokensAvailable = _options.DailyTokenLimit - _dailyTokensUsed,
                BudgetType = BudgetType.Daily
            };

            var action = _options.OnBudgetExceeded?.Invoke(exceeded) ?? BudgetAction.Block;
            if (action == BudgetAction.Block)
            {
                return Task.FromResult(false);
            }
        }

        // Check per-user limit
        var userBudget = _userBudgets.GetOrAdd(userId, _ => new UserBudget());
        if (userBudget.TokensUsed + estimatedTokens > _options.PerUserTokenLimit)
        {
            var exceeded = new BudgetExceeded
            {
                UserId = userId,
                TokensRequested = estimatedTokens,
                TokensAvailable = _options.PerUserTokenLimit - userBudget.TokensUsed,
                BudgetType = BudgetType.PerUser
            };

            var action = _options.OnBudgetExceeded?.Invoke(exceeded) ?? BudgetAction.Block;
            if (action == BudgetAction.Block)
            {
                return Task.FromResult(false);
            }
        }

        return Task.FromResult(true);
    }

    public Task RecordUsageAsync(string userId, int actualTokens, CancellationToken cancellationToken = default)
    {
        Interlocked.Add(ref _dailyTokensUsed, actualTokens);
        
        var userBudget = _userBudgets.GetOrAdd(userId, _ => new UserBudget());
        userBudget.AddTokens(actualTokens);

        return Task.CompletedTask;
    }

    public Task<BudgetStatus> GetBudgetStatusAsync(string userId, CancellationToken cancellationToken = default)
    {
        ResetIfNeeded();

        var userBudget = _userBudgets.GetOrAdd(userId, _ => new UserBudget());
        
        var status = new BudgetStatus
        {
            UserId = userId,
            TokensUsed = userBudget.TokensUsed,
            TokensLimit = _options.PerUserTokenLimit,
            TokensRemaining = Math.Max(0, _options.PerUserTokenLimit - userBudget.TokensUsed),
            UsagePercentage = (double)userBudget.TokensUsed / _options.PerUserTokenLimit,
            ResetTime = _dailyResetTime
        };

        return Task.FromResult(status);
    }

    public void ResetBudgets()
    {
        _dailyTokensUsed = 0;
        _userBudgets.Clear();
        _dailyResetTime = DateTime.UtcNow.Date.AddDays(1);
    }

    private void ResetIfNeeded()
    {
        if (DateTime.UtcNow >= _dailyResetTime)
        {
            ResetBudgets();
        }
    }

    private class UserBudget
    {
        private long _tokensUsed;

        public long TokensUsed => _tokensUsed;

        public void AddTokens(int tokens)
        {
            Interlocked.Add(ref _tokensUsed, tokens);
        }
    }
}
