namespace AIClient.Abstractions.MultiModal;

/// <summary>
/// Multi-modal capabilities per provider
/// </summary>
public interface IMultiModalCapabilities
{
    bool SupportsImages(string provider, string model);
    bool SupportsAudio(string provider, string model);
    bool SupportsVideo(string provider, string model);
    bool SupportsDocuments(string provider, string model);
    ProviderCapabilities GetCapabilities(string provider, string model);
}

public class ProviderCapabilities
{
    public bool Vision { get; init; }
    public bool Audio { get; init; }
    public bool Video { get; init; }
    public bool Documents { get; init; }
    public List<string> SupportedImageFormats { get; init; } = new();
    public List<string> SupportedAudioFormats { get; init; } = new();
    public List<string> SupportedVideoFormats { get; init; } = new();
    public int? MaxImageSize { get; init; }
    public int? MaxAudioDuration { get; init; }
    public int? MaxVideoDuration { get; init; }
}
