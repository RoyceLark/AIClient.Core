using AIClient.Abstractions;
using System.Text.Json;

namespace AIClient.Core;

public class FileAuditLogger : IAuditLogger
{
    private readonly AuditLogOptions _options;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public FileAuditLogger(AuditLogOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        Directory.CreateDirectory(_options.StoragePath);
    }

    public async Task LogRequestAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled) return;

        var filename = Path.Combine(_options.StoragePath, $"audit-{DateTime.UtcNow:yyyy-MM-dd}.jsonl");
        var json = JsonSerializer.Serialize(entry);

        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(filename, json + Environment.NewLine, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<IEnumerable<AuditLogEntry>> QueryLogsAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        var results = new List<AuditLogEntry>();
        var files = Directory.GetFiles(_options.StoragePath, "audit-*.jsonl");

        foreach (var file in files)
        {
            var lines = await File.ReadAllLinesAsync(file, cancellationToken);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var entry = JsonSerializer.Deserialize<AuditLogEntry>(line);
                if (entry != null && MatchesQuery(entry, query))
                {
                    results.Add(entry);
                    if (results.Count >= query.MaxResults) return results;
                }
            }
        }

        return results;
    }

    private bool MatchesQuery(AuditLogEntry entry, AuditLogQuery query)
    {
        if (query.StartTime.HasValue && entry.Timestamp < query.StartTime.Value) return false;
        if (query.EndTime.HasValue && entry.Timestamp > query.EndTime.Value) return false;
        if (query.Provider != null && entry.Provider != query.Provider) return false;
        if (query.UserId != null && entry.UserId != query.UserId) return false;
        if (query.Success.HasValue && entry.Success != query.Success.Value) return false;
        return true;
    }
}
