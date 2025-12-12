namespace AIClient.Abstractions.MultiModal;

/// <summary>
/// Multi-modal chat message supporting text, images, audio, video
/// </summary>
public class MultiModalMessage
{
    public string Role { get; init; } = "user";
    public List<IMultiModalContent> Content { get; init; } = new();
    public string? Name { get; init; }

    public static MultiModalMessage User(params IMultiModalContent[] content)
    {
        return new MultiModalMessage
        {
            Role = "user",
            Content = content.ToList()
        };
    }

    public static MultiModalMessage Assistant(params IMultiModalContent[] content)
    {
        return new MultiModalMessage
        {
            Role = "assistant",
            Content = content.ToList()
        };
    }

    public static MultiModalMessage System(string text)
    {
        return new MultiModalMessage
        {
            Role = "system",
            Content = new List<IMultiModalContent> { new TextContent { Text = text } }
        };
    }
}

/// <summary>
/// Multi-modal chat request
/// </summary>
public class MultiModalChatRequest : ChatRequest
{
    public List<MultiModalMessage> MultiModalMessages { get; init; } = new();
    public bool VisionEnabled { get; init; } = true;
    public bool AudioEnabled { get; init; } = false;
    public bool VideoEnabled { get; init; } = false;
}
