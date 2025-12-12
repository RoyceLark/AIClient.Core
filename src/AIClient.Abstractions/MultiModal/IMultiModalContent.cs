namespace AIClient.Abstractions.MultiModal;

/// <summary>
/// Base interface for multi-modal content
/// </summary>
public interface IMultiModalContent
{
    ContentType Type { get; }
    string? MimeType { get; }
}

public enum ContentType
{
    Text,
    Image,
    Audio,
    Video,
    Document,
    File
}

/// <summary>
/// Text content
/// </summary>
public class TextContent : IMultiModalContent
{
    public ContentType Type => ContentType.Text;
    public string? MimeType => "text/plain";
    public string Text { get; init; } = string.Empty;
}

/// <summary>
/// Image content
/// </summary>
public class ImageContent : IMultiModalContent
{
    public ContentType Type => ContentType.Image;
    public string? MimeType { get; init; }
    public string? Url { get; init; }
    public byte[]? Data { get; init; }
    public string? Base64Data { get; init; }
    public ImageDetail Detail { get; init; } = ImageDetail.Auto;
}

public enum ImageDetail
{
    Auto,
    Low,
    High
}

/// <summary>
/// Audio content
/// </summary>
public class AudioContent : IMultiModalContent
{
    public ContentType Type => ContentType.Audio;
    public string? MimeType { get; init; }
    public string? Url { get; init; }
    public byte[]? Data { get; init; }
    public string? Base64Data { get; init; }
    public TimeSpan? Duration { get; init; }
    public string? Transcription { get; init; }
}

/// <summary>
/// Video content
/// </summary>
public class VideoContent : IMultiModalContent
{
    public ContentType Type => ContentType.Video;
    public string? MimeType { get; init; }
    public string? Url { get; init; }
    public byte[]? Data { get; init; }
    public string? Base64Data { get; init; }
    public TimeSpan? Duration { get; init; }
    public int? FrameRate { get; init; }
}

/// <summary>
/// Document content (PDF, Word, etc)
/// </summary>
public class DocumentContent : IMultiModalContent
{
    public ContentType Type => ContentType.Document;
    public string? MimeType { get; init; }
    public string? Url { get; init; }
    public byte[]? Data { get; init; }
    public string? Base64Data { get; init; }
    public string? ExtractedText { get; init; }
    public int? PageCount { get; init; }
}

/// <summary>
/// Generic file content
/// </summary>
public class FileContent : IMultiModalContent
{
    public ContentType Type => ContentType.File;
    public string? MimeType { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string? Url { get; init; }
    public byte[]? Data { get; init; }
    public string? Base64Data { get; init; }
    public long? Size { get; init; }
}
