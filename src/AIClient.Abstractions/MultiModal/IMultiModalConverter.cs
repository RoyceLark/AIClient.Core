namespace AIClient.Abstractions.MultiModal;

/// <summary>
/// Converts multi-modal content to provider-specific formats
/// </summary>
public interface IMultiModalConverter
{
    object ConvertToProviderFormat(IMultiModalContent content, string provider);
    ChatRequest ConvertToStandardRequest(MultiModalChatRequest request);
}
