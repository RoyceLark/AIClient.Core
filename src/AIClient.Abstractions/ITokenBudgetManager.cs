namespace AIClient.Abstractions;

public interface ITokenBudgetManager
{
    Task<bool> CheckBudgetAsync(string userId, int estimatedTokens, CancellationToken cancellationToken = default);
    Task RecordUsageAsync(string userId, int actualTokens, CancellationToken cancellationToken = default);
    Task<BudgetStatus> GetBudgetStatusAsync(string userId, CancellationToken cancellationToken = default);
    void ResetBudgets();
}

public class TokenBudgetOptions
{
    public long DailyTokenLimit { get; init; } = 1_000_000;
    public long PerUserTokenLimit { get; init; } = 10_000;
    public long PerRequestTokenLimit { get; init; } = 4_000;
    public Func<BudgetExceeded, BudgetAction>? OnBudgetExceeded { get; init; }
    public bool EnableWarnings { get; init; } = true;
    public double WarningThreshold { get; init; } = 0.8; // 80%
}

public class BudgetStatus
{
    public string UserId { get; init; } = string.Empty;
    public long TokensUsed { get; init; }
    public long TokensRemaining { get; init; }
    public long TokensLimit { get; init; }
    public double UsagePercentage { get; init; }
    public DateTime ResetTime { get; init; }
}

public class BudgetExceeded
{
    public string UserId { get; init; } = string.Empty;
    public long TokensRequested { get; init; }
    public long TokensAvailable { get; init; }
    public BudgetType BudgetType { get; init; }
}

public enum BudgetAction
{
    Allow,
    Block,
    Throttle
}

public enum BudgetType
{
    Daily,
    PerUser,
    PerRequest
}
