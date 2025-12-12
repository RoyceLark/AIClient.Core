using AIClient.Abstractions.MultiModal;

namespace AIClient.Core.MultiModal;

/// <summary>
/// Extension methods for creating multi-modal content
/// </summary>
public static class MultiModalExtensions
{
    // ===== IMAGE HELPERS =====
    
    public static ImageContent FromImageUrl(string url, ImageDetail detail = ImageDetail.Auto)
    {
        return new ImageContent
        {
            Url = url,
            Detail = detail,
            MimeType = GuessImageMimeType(url)
        };
    }

    public static ImageContent FromImageFile(string filePath, ImageDetail detail = ImageDetail.Auto)
    {
        var data = File.ReadAllBytes(filePath);
        var mimeType = GuessImageMimeType(filePath);
        
        return new ImageContent
        {
            Data = data,
            Base64Data = Convert.ToBase64String(data),
            MimeType = mimeType,
            Detail = detail
        };
    }

    public static ImageContent FromImageBytes(byte[] data, string mimeType = "image/jpeg", ImageDetail detail = ImageDetail.Auto)
    {
        return new ImageContent
        {
            Data = data,
            Base64Data = Convert.ToBase64String(data),
            MimeType = mimeType,
            Detail = detail
        };
    }

    // ===== AUDIO HELPERS =====
    
    public static AudioContent FromAudioUrl(string url)
    {
        return new AudioContent
        {
            Url = url,
            MimeType = GuessAudioMimeType(url)
        };
    }

    public static AudioContent FromAudioFile(string filePath, string? transcription = null)
    {
        var data = File.ReadAllBytes(filePath);
        var mimeType = GuessAudioMimeType(filePath);
        
        return new AudioContent
        {
            Data = data,
            Base64Data = Convert.ToBase64String(data),
            MimeType = mimeType,
            Transcription = transcription
        };
    }

    public static AudioContent FromAudioBytes(byte[] data, string mimeType = "audio/mp3")
    {
        return new AudioContent
        {
            Data = data,
            Base64Data = Convert.ToBase64String(data),
            MimeType = mimeType
        };
    }

    // ===== VIDEO HELPERS =====
    
    public static VideoContent FromVideoUrl(string url)
    {
        return new VideoContent
        {
            Url = url,
            MimeType = GuessVideoMimeType(url)
        };
    }

    public static VideoContent FromVideoFile(string filePath)
    {
        var data = File.ReadAllBytes(filePath);
        var mimeType = GuessVideoMimeType(filePath);
        
        return new VideoContent
        {
            Data = data,
            Base64Data = Convert.ToBase64String(data),
            MimeType = mimeType
        };
    }

    public static VideoContent FromVideoBytes(byte[] data, string mimeType = "video/mp4")
    {
        return new VideoContent
        {
            Data = data,
            Base64Data = Convert.ToBase64String(data),
            MimeType = mimeType
        };
    }

    // ===== DOCUMENT HELPERS =====
    
    public static DocumentContent FromPdfFile(string filePath)
    {
        var data = File.ReadAllBytes(filePath);
        
        return new DocumentContent
        {
            Data = data,
            Base64Data = Convert.ToBase64String(data),
            MimeType = "application/pdf"
        };
    }

    public static DocumentContent FromDocumentFile(string filePath)
    {
        var data = File.ReadAllBytes(filePath);
        var mimeType = GuessDocumentMimeType(filePath);
        
        return new DocumentContent
        {
            Data = data,
            Base64Data = Convert.ToBase64String(data),
            MimeType = mimeType
        };
    }

    // ===== MIME TYPE DETECTION =====
    
    private static string GuessImageMimeType(string path)
    {
        var ext = Path.GetExtension(path).ToLower();
        return ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".svg" => "image/svg+xml",
            _ => "image/jpeg"
        };
    }

    private static string GuessAudioMimeType(string path)
    {
        var ext = Path.GetExtension(path).ToLower();
        return ext switch
        {
            ".mp3" => "audio/mp3",
            ".wav" => "audio/wav",
            ".ogg" => "audio/ogg",
            ".webm" => "audio/webm",
            ".m4a" => "audio/mp4",
            _ => "audio/mp3"
        };
    }

    private static string GuessVideoMimeType(string path)
    {
        var ext = Path.GetExtension(path).ToLower();
        return ext switch
        {
            ".mp4" => "video/mp4",
            ".webm" => "video/webm",
            ".mov" => "video/quicktime",
            ".avi" => "video/x-msvideo",
            ".mkv" => "video/x-matroska",
            _ => "video/mp4"
        };
    }

    private static string GuessDocumentMimeType(string path)
    {
        var ext = Path.GetExtension(path).ToLower();
        return ext switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".txt" => "text/plain",
            ".md" => "text/markdown",
            _ => "application/octet-stream"
        };
    }
}
