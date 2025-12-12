namespace AIClient.Abstractions;

public interface IAuditLogger
{
    Task LogRequestAsync(AuditLogEntry entry, CancellationToken cancellationToken = default);
    Task<IEnumerable<AuditLogEntry>> QueryLogsAsync(AuditLogQuery query, CancellationToken cancellationToken = default);
}

public class AuditLogEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string Provider { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
    public int PromptTokens { get; init; }
    public int CompletionTokens { get; init; }
    public TimeSpan Duration { get; init; }
    public decimal Cost { get; init; }
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
}

public class AuditLogQuery
{
    public DateTime? StartTime { get; init; }
    public DateTime? EndTime { get; init; }
    public string? Provider { get; init; }
    public string? UserId { get; init; }
    public bool? Success { get; init; }
    public int MaxResults { get; init; } = 100;
}

public class AuditLogOptions
{
    public bool Enabled { get; init; } = true;
    public bool RedactPII { get; init; } = true;
    public bool IncludePrompts { get; init; } = false;
    public bool IncludeResponses { get; init; } = false;
    public string StoragePath { get; init; } = "./audit-logs";
}


public class AuditEntry
{
    public DateTime Timestamp { get; init; }
    public string Provider { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string Request { get; init; } = string.Empty;
    public string Response { get; init; } = string.Empty;
    public decimal Cost { get; init; }
    public TimeSpan Duration { get; init; }
    public bool Success { get; init; }
    public string? Error { get; init; }
}

public class AuditQuery
{
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public string? Provider { get; init; }
    public string? Model { get; init; }
    public bool? OnlyErrors { get; init; }
}

/// <summary>
/// Audit logging options
/// </summary>
public class AuditLoggingOptions
{
    public string LogDirectory { get; init; } = "/var/log/ai-audit";
    public bool RedactPII { get; init; } = true;
    public TimeSpan RetentionPeriod { get; init; } = TimeSpan.FromDays(90);
}














