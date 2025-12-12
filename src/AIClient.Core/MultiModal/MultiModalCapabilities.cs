using AIClient.Abstractions.MultiModal;

namespace AIClient.Core.MultiModal;

public class MultiModalCapabilities : IMultiModalCapabilities
{
    private readonly Dictionary<string, Dictionary<string, ProviderCapabilities>> _capabilities = new()
    {
        ["openai"] = new Dictionary<string, ProviderCapabilities>
        {
            ["gpt-4-vision-preview"] = new ProviderCapabilities
            {
                Vision = true,
                Audio = false,
                Video = false,
                Documents = false,
                SupportedImageFormats = new() { "image/jpeg", "image/png", "image/gif", "image/webp" },
                MaxImageSize = 20 * 1024 * 1024 // 20MB
            },
            ["gpt-4o"] = new ProviderCapabilities
            {
                Vision = true,
                Audio = true,
                Video = false,
                Documents = false,
                SupportedImageFormats = new() { "image/jpeg", "image/png", "image/gif", "image/webp" },
                SupportedAudioFormats = new() { "audio/wav", "audio/mp3", "audio/webm" },
                MaxImageSize = 20 * 1024 * 1024,
                MaxAudioDuration = 30 * 60 // 30 minutes
            }
        },
        ["anthropic"] = new Dictionary<string, ProviderCapabilities>
        {
            ["claude-3-opus"] = new ProviderCapabilities
            {
                Vision = true,
                Audio = false,
                Video = false,
                Documents = true,
                SupportedImageFormats = new() { "image/jpeg", "image/png", "image/gif", "image/webp" },
                MaxImageSize = 5 * 1024 * 1024 // 5MB
            },
            ["claude-3-5-sonnet"] = new ProviderCapabilities
            {
                Vision = true,
                Audio = false,
                Video = false,
                Documents = true,
                SupportedImageFormats = new() { "image/jpeg", "image/png", "image/gif", "image/webp" },
                MaxImageSize = 5 * 1024 * 1024
            },
            ["claude-3-haiku"] = new ProviderCapabilities
            {
                Vision = true,
                Audio = false,
                Video = false,
                Documents = false,
                SupportedImageFormats = new() { "image/jpeg", "image/png", "image/gif", "image/webp" },
                MaxImageSize = 5 * 1024 * 1024
            }
        },
        ["gemini"] = new Dictionary<string, ProviderCapabilities>
        {
            ["gemini-1.5-pro"] = new ProviderCapabilities
            {
                Vision = true,
                Audio = true,
                Video = true,
                Documents = true,
                SupportedImageFormats = new() { "image/jpeg", "image/png", "image/webp" },
                SupportedAudioFormats = new() { "audio/wav", "audio/mp3", "audio/aac" },
                SupportedVideoFormats = new() { "video/mp4", "video/webm", "video/mov" },
                MaxImageSize = 20 * 1024 * 1024,
                MaxAudioDuration = 60 * 60, // 1 hour
                MaxVideoDuration = 60 * 60  // 1 hour
            },
            ["gemini-1.5-flash"] = new ProviderCapabilities
            {
                Vision = true,
                Audio = true,
                Video = true,
                Documents = false,
                SupportedImageFormats = new() { "image/jpeg", "image/png", "image/webp" },
                SupportedAudioFormats = new() { "audio/wav", "audio/mp3" },
                SupportedVideoFormats = new() { "video/mp4", "video/webm" },
                MaxImageSize = 20 * 1024 * 1024,
                MaxAudioDuration = 30 * 60,
                MaxVideoDuration = 30 * 60
            }
        }
    };

    public bool SupportsImages(string provider, string model)
    {
        return GetCapabilities(provider, model).Vision;
    }

    public bool SupportsAudio(string provider, string model)
    {
        return GetCapabilities(provider, model).Audio;
    }

    public bool SupportsVideo(string provider, string model)
    {
        return GetCapabilities(provider, model).Video;
    }

    public bool SupportsDocuments(string provider, string model)
    {
        return GetCapabilities(provider, model).Documents;
    }

    public ProviderCapabilities GetCapabilities(string provider, string model)
    {
        if (_capabilities.TryGetValue(provider.ToLower(), out var models))
        {
            if (models.TryGetValue(model.ToLower(), out var caps))
            {
                return caps;
            }
        }

        // Default: no multi-modal support
        return new ProviderCapabilities();
    }
}
