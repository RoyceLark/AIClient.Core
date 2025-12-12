namespace AIClient.Abstractions;

public interface IConversationStorage
{
    Task SaveConversationAsync(
        string conversationId,
        ChatRequest request,
        ChatResponse? response,
        Exception? error,
        CancellationToken cancellationToken = default);

    Task<StoredConversation?> GetConversationAsync(
        string conversationId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<StoredConversation>> QueryAsync(
        ConversationQuery query,
        CancellationToken cancellationToken = default);

    Task<ChatResponse> ReplayConversationAsync(
        string conversationId,
        CancellationToken cancellationToken = default);

    Task DeleteConversationAsync(string conversationId, CancellationToken cancellationToken = default);
}

public class StoredConversation
{
    public string Id { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
    public string Provider { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public ChatRequest Request { get; init; } 
    public ChatResponse? Response { get; init; }
    public Exception? Error { get; init; }
    public bool Success => Error == null;
    public TimeSpan? Duration { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
}

public class ConversationQuery
{
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public string? Provider { get; init; }
    public string? Model { get; init; }
    public bool? Success { get; init; }
    public string? UserId { get; init; }
    public int MaxResults { get; init; } = 100;
    public string? SearchText { get; init; }
}

public class ConversationStorageOptions
{
    public string StoragePath { get; init; } = "./conversations";
    public bool CompressOldConversations { get; init; } = true;
    public TimeSpan RetentionPeriod { get; init; } = TimeSpan.FromDays(30);
    public bool EnableFullTextSearch { get; init; } = true;
}
