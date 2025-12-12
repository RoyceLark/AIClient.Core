using AIClient.Abstractions;
using AIClient.Abstractions.MultiModal;
using System.Text.Json;

namespace AIClient.Core.MultiModal;

public class MultiModalConverter : IMultiModalConverter
{
    public object ConvertToProviderFormat(IMultiModalContent content, string provider)
    {
        return provider.ToLower() switch
        {
            "openai" => ConvertToOpenAIFormat(content),
            "anthropic" => ConvertToAnthropicFormat(content),
            "gemini" => ConvertToGeminiFormat(content),
            _ => ConvertToGenericFormat(content)
        };
    }

    public ChatRequest ConvertToStandardRequest(MultiModalChatRequest request)
    {
        // Convert multi-modal messages to standard chat messages
        var messages = new List<ChatMessage>();

        foreach (var multiModalMsg in request.MultiModalMessages)
        {
            // Combine all text content
            var textParts = multiModalMsg.Content
                .OfType<TextContent>()
                .Select(t => t.Text);

            var combinedText = string.Join("\n", textParts);

            // Add image references
            var images = multiModalMsg.Content.OfType<ImageContent>().ToList();
            if (images.Any())
            {
                combinedText += $"\n[Contains {images.Count} image(s)]";
            }

            // Add audio references
            var audio = multiModalMsg.Content.OfType<AudioContent>().ToList();
            if (audio.Any())
            {
                combinedText += $"\n[Contains {audio.Count} audio file(s)]";
            }

            messages.Add(new ChatMessage
            {
                Role = multiModalMsg.Role,
                Content = combinedText,
                Name = multiModalMsg.Name
            });
        }

        return new ChatRequest { Model = request.Model, Messages = messages, MaxTokens = request.MaxTokens, Temperature = request.Temperature, TopP = request.TopP, StopSequences = request.StopSequences };
    }

    private object ConvertToOpenAIFormat(IMultiModalContent content)
    {
        return content switch
        {
            TextContent text => new { type = "text", text = text.Text },
            
            ImageContent image => new
            {
                type = "image_url",
                image_url = new
                {
                    url = image.Url ?? $"data:{image.MimeType ?? "image/jpeg"};base64,{image.Base64Data}",
                    detail = image.Detail.ToString().ToLower()
                }
            },
            
            AudioContent audio => new
            {
                type = "input_audio",
                input_audio = new
                {
                    data = audio.Base64Data ?? Convert.ToBase64String(audio.Data ?? Array.Empty<byte>()),
                    format = GetAudioFormat(audio.MimeType)
                }
            },
            
            _ => new { type = "text", text = content.ToString() }
        };
    }

    private object ConvertToAnthropicFormat(IMultiModalContent content)
    {
        return content switch
        {
            TextContent text => new { type = "text", text = text.Text },
            
            ImageContent image => new
            {
                type = "image",
                source = new
                {
                    type = image.Url != null ? "url" : "base64",
                    media_type = image.MimeType ?? "image/jpeg",
                    data = image.Base64Data ?? (image.Url != null ? null : Convert.ToBase64String(image.Data ?? Array.Empty<byte>())),
                    url = image.Url
                }
            },
            
            DocumentContent doc => new
            {
                type = "document",
                source = new
                {
                    type = doc.Url != null ? "url" : "base64",
                    media_type = doc.MimeType ?? "application/pdf",
                    data = doc.Base64Data
                }
            },
            
            _ => new { type = "text", text = content.ToString() }
        };
    }

    private object ConvertToGeminiFormat(IMultiModalContent content)
    {
        return content switch
        {
            TextContent text => new { text = text.Text },
            
            ImageContent image => new
            {
                inline_data = new
                {
                    mime_type = image.MimeType ?? "image/jpeg",
                    data = image.Base64Data ?? Convert.ToBase64String(image.Data ?? Array.Empty<byte>())
                }
            },
            
            VideoContent video => new
            {
                inline_data = new
                {
                    mime_type = video.MimeType ?? "video/mp4",
                    data = video.Base64Data ?? Convert.ToBase64String(video.Data ?? Array.Empty<byte>())
                }
            },
            
            _ => new { text = content.ToString() }
        };
    }

    private object ConvertToGenericFormat(IMultiModalContent content)
    {
        return new
        {
            type = content.Type.ToString().ToLower(),
            content = content
        };
    }

    private string GetAudioFormat(string? mimeType)
    {
        return mimeType switch
        {
            "audio/wav" => "wav",
            "audio/mp3" => "mp3",
            "audio/mpeg" => "mp3",
            "audio/webm" => "webm",
            _ => "mp3"
        };
    }
}
