using AIClient.Abstractions;
using System.Text.Json;

namespace AIClient.Core;

public class FileConversationStorage : IConversationStorage
{
    private readonly ConversationStorageOptions _options;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public FileConversationStorage(ConversationStorageOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        Directory.CreateDirectory(_options.StoragePath);
    }

    public async Task SaveConversationAsync(
        string conversationId,
        ChatRequest request,
        ChatResponse? response,
        Exception? error,
        CancellationToken cancellationToken = default)
    {
        var conversation = new StoredConversation
        {
            Id = conversationId,
            Timestamp = DateTime.UtcNow,
            Provider = ExtractProvider(request),
            Model = request.Model,
            Request = request,
            Response = response,
            Error = error
        };

        var json = JsonSerializer.Serialize(conversation, new JsonSerializerOptions 
        { 
            WriteIndented = true 
        });

        var filename = GetFilePath(conversationId);
        
        await _lock.WaitAsync(cancellationToken);
        try
        {
            await File.WriteAllTextAsync(filename, json, cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoredConversation?> GetConversationAsync(
        string conversationId,
        CancellationToken cancellationToken = default)
    {
        var filename = GetFilePath(conversationId);
        
        if (!File.Exists(filename))
            return null;

        var json = await File.ReadAllTextAsync(filename, cancellationToken);
        return JsonSerializer.Deserialize<StoredConversation>(json);
    }

    public async Task<IEnumerable<StoredConversation>> QueryAsync(
        ConversationQuery query,
        CancellationToken cancellationToken = default)
    {
        var results = new List<StoredConversation>();
        var files = Directory.GetFiles(_options.StoragePath, "*.json");

        foreach (var file in files)
        {
            var json = await File.ReadAllTextAsync(file, cancellationToken);
            var conversation = JsonSerializer.Deserialize<StoredConversation>(json);
            
            if (conversation != null && MatchesQuery(conversation, query))
            {
                results.Add(conversation);
                
                if (results.Count >= query.MaxResults)
                    break;
            }
        }

        return results.OrderByDescending(c => c.Timestamp);
    }

    public async Task<ChatResponse> ReplayConversationAsync(
        string conversationId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await GetConversationAsync(conversationId, cancellationToken);
        
        if (conversation?.Response == null)
        {
            throw new InvalidOperationException($"Conversation {conversationId} not found or has no response");
        }

        return conversation.Response;
    }

    public Task DeleteConversationAsync(string conversationId, CancellationToken cancellationToken = default)
    {
        var filename = GetFilePath(conversationId);
        
        if (File.Exists(filename))
        {
            File.Delete(filename);
        }

        return Task.CompletedTask;
    }

    private string GetFilePath(string conversationId)
    {
        var safeId = string.Join("_", conversationId.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_options.StoragePath, $"{safeId}.json");
    }

    private bool MatchesQuery(StoredConversation conversation, ConversationQuery query)
    {
        if (query.StartDate.HasValue && conversation.Timestamp < query.StartDate.Value)
            return false;
        
        if (query.EndDate.HasValue && conversation.Timestamp > query.EndDate.Value)
            return false;
        
        if (query.Provider != null && conversation.Provider != query.Provider)
            return false;
        
        if (query.Model != null && conversation.Model != query.Model)
            return false;
        
        if (query.Success.HasValue && conversation.Success != query.Success.Value)
            return false;

        if (query.SearchText != null)
        {
            var searchLower = query.SearchText.ToLower();
            var hasMatch = conversation.Request.Messages.Any(m => 
                m.Content.Contains(searchLower, StringComparison.OrdinalIgnoreCase));
            
            if (!hasMatch)
                return false;
        }

        return true;
    }

    private string ExtractProvider(ChatRequest request)
    {
        // Try to extract from model name
        var model = request.Model.ToLower();
        if (model.Contains("gpt")) return "openai";
        if (model.Contains("claude")) return "anthropic";
        if (model.Contains("gemini")) return "gemini";
        if (model.Contains("llama")) return "ollama";
        return "unknown";
    }
}
