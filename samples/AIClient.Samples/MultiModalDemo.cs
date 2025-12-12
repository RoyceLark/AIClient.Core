using AIClient.Abstractions;
using AIClient.Abstractions.MultiModal;
using AIClient.Core.MultiModal;
using Microsoft.Extensions.DependencyInjection;

namespace AIClient.Samples;

public static class MultiModalDemo
{
    public static async Task RunAsync(IServiceProvider sp)
    {
        Console.WriteLine("=== Multi-Modal Support Demo ===\n");

        var client = sp.GetRequiredService<IAIClient>();
        var capabilities = sp.GetRequiredService<IMultiModalCapabilities>();

        // Demo 1: Image from URL
        await DemoImageFromUrl(client, capabilities);

        // Demo 2: Image from File
        await DemoImageFromFile(client);

        // Demo 3: Multiple Images
        await DemoMultipleImages(client);

        // Demo 4: Audio Transcription
        await DemoAudioTranscription(client, capabilities);

        // Demo 5: Video Analysis
        await DemoVideoAnalysis(client, capabilities);

        // Demo 6: Document Processing
        await DemoDocumentProcessing(client, capabilities);

        // Demo 7: Mixed Content
        await DemoMixedContent(client);
    }

    private static async Task DemoImageFromUrl(IAIClient client, IMultiModalCapabilities capabilities)
    {
        Console.WriteLine("📸 Demo 1: Image from URL\n");

        // Check if provider supports vision
        var caps = capabilities.GetCapabilities("openai", "gpt-4o");
        Console.WriteLine($"GPT-4o Vision Support: {caps.Vision}");
        Console.WriteLine($"Supported Formats: {string.Join(", ", caps.SupportedImageFormats)}\n");

        // Create multi-modal message with image URL
        var request = new MultiModalChatRequest
        {
            Model = "gpt-4o",
            MultiModalMessages = new List<MultiModalMessage>
            {
                MultiModalMessage.User(
                    new TextContent { Text = "What's in this image?" },
                    MultiModalExtensions.FromImageUrl("https://example.com/cat.jpg", ImageDetail.High)
                )
            },
            Messages = new List<ChatMessage>() { new ChatMessage() { Content = "Describe this image in detail", Role = "" } }
        };

        Console.WriteLine("Request created with image URL");
        Console.WriteLine("(In production, this would call the API)\n");
    }

    private static async Task DemoImageFromFile(IAIClient client)
    {
        Console.WriteLine("📁 Demo 2: Image from Local File\n");

        // Create a mock image file (in production, use real file)
        var mockImagePath = "/tmp/test-image.jpg";
        File.WriteAllBytes(mockImagePath, new byte[] { 0xFF, 0xD8, 0xFF }); // JPEG header

        var request = new MultiModalChatRequest
        {
            Model = "gpt-4-vision-preview",
            MultiModalMessages = new List<MultiModalMessage>
            {
                MultiModalMessage.User(
                    new TextContent { Text = "Describe this image in detail" },
                    MultiModalExtensions.FromImageFile(mockImagePath, ImageDetail.High)
                )
            },Messages = new List<ChatMessage>() { new ChatMessage() { Content = "Describe this image in detail", Role = "" } }
        };

        Console.WriteLine($"Loaded image from: {mockImagePath}");
        Console.WriteLine("Image converted to base64 for API\n");

        File.Delete(mockImagePath);
    }

    private static async Task DemoMultipleImages(IAIClient client)
    {
        Console.WriteLine("🖼️ Demo 3: Multiple Images\n");

        var request = new MultiModalChatRequest
        {
            Model = "claude-3-5-sonnet",
            MultiModalMessages = new List<MultiModalMessage>
            {
                MultiModalMessage.User(
                    new TextContent { Text = "Compare these two images. What are the differences?" },
                    MultiModalExtensions.FromImageUrl("https://example.com/before.jpg"),
                    MultiModalExtensions.FromImageUrl("https://example.com/after.jpg")
                )
            },
            Messages = new List<ChatMessage>() { new ChatMessage() { Content = "Describe this image in detail", Role = "" } }
        };

        Console.WriteLine("Request created with 2 images for comparison");
        Console.WriteLine("Claude 3.5 Sonnet supports multi-image analysis\n");
    }

    private static async Task DemoAudioTranscription(IAIClient client, IMultiModalCapabilities capabilities)
    {
        Console.WriteLine("🎵 Demo 4: Audio Transcription\n");

        var caps = capabilities.GetCapabilities("openai", "gpt-4o");
        Console.WriteLine($"GPT-4o Audio Support: {caps.Audio}");
        Console.WriteLine($"Max Duration: {caps.MaxAudioDuration / 60} minutes\n");

        // Create mock audio file
        var mockAudioPath = "/tmp/test-audio.mp3";
        File.WriteAllBytes(mockAudioPath, new byte[] { 0xFF, 0xFB }); // MP3 header

        var request = new MultiModalChatRequest
        {
            Model = "gpt-4o",
            AudioEnabled = true,
            MultiModalMessages = new List<MultiModalMessage>
            {
                MultiModalMessage.User(
                    new TextContent { Text = "Transcribe this audio and summarize the key points" },
                    MultiModalExtensions.FromAudioFile(mockAudioPath)
                )
            },
            Messages = new List<ChatMessage>() { new ChatMessage() { Content = "Describe this image in detail", Role = "" } }
        };

        Console.WriteLine("Audio file loaded and ready for transcription\n");

        File.Delete(mockAudioPath);
    }

    private static async Task DemoVideoAnalysis(IAIClient client, IMultiModalCapabilities capabilities)
    {
        Console.WriteLine("🎥 Demo 5: Video Analysis\n");

        var caps = capabilities.GetCapabilities("gemini", "gemini-1.5-pro");
        Console.WriteLine($"Gemini 1.5 Pro Video Support: {caps.Video}");
        Console.WriteLine($"Supported Formats: {string.Join(", ", caps.SupportedVideoFormats)}");
        Console.WriteLine($"Max Duration: {caps.MaxVideoDuration / 60} minutes\n");

        var request = new MultiModalChatRequest
        {
            Model = "gemini-1.5-pro",
            VideoEnabled = true,
            MultiModalMessages = new List<MultiModalMessage>
            {
                MultiModalMessage.User(
                    new TextContent { Text = "Analyze this video and describe what happens in each scene" },
                    MultiModalExtensions.FromVideoUrl("https://example.com/video.mp4")
                )
            },
            Messages = new List<ChatMessage>() { new ChatMessage() { Content = "Describe this image in detail", Role = "" } }
        };

        Console.WriteLine("Video URL added to request");
        Console.WriteLine("Gemini can analyze up to 1 hour of video\n");
    }

    private static async Task DemoDocumentProcessing(IAIClient client, IMultiModalCapabilities capabilities)
    {
        Console.WriteLine("📄 Demo 6: Document Processing (PDF)\n");

        var caps = capabilities.GetCapabilities("anthropic", "claude-3-opus");
        Console.WriteLine($"Claude 3 Opus Document Support: {caps.Documents}\n");

        // Create mock PDF
        var mockPdfPath = "/tmp/test-document.pdf";
        File.WriteAllBytes(mockPdfPath, new byte[] { 0x25, 0x50, 0x44, 0x46 }); // PDF header

        var request = new MultiModalChatRequest
        {
            Model = "claude-3-opus",
            MultiModalMessages = new List<MultiModalMessage>
            {
                MultiModalMessage.User(
                    new TextContent { Text = "Summarize this PDF document" },
                    MultiModalExtensions.FromPdfFile(mockPdfPath)
                )
            },
            Messages = new List<ChatMessage>() { new ChatMessage() { Content = "Describe this image in detail", Role = "" } }
        };

        Console.WriteLine("PDF document loaded and converted to base64");
        Console.WriteLine("Claude can process multi-page PDFs\n");

        File.Delete(mockPdfPath);
    }

    private static async Task DemoMixedContent(IAIClient client)
    {
        Console.WriteLine("🎨 Demo 7: Mixed Content (Text + Images + Audio)\n");

        var request = new MultiModalChatRequest
        {
            Model = "gpt-4o",
            MultiModalMessages = new List<MultiModalMessage>
            {
                MultiModalMessage.System("You are a helpful assistant analyzing multimedia content."),
                
                MultiModalMessage.User(
                    new TextContent { Text = "Here's my presentation. Can you review it?" },
                    MultiModalExtensions.FromImageUrl("https://example.com/slide1.jpg"),
                    MultiModalExtensions.FromImageUrl("https://example.com/slide2.jpg"),
                    MultiModalExtensions.FromImageUrl("https://example.com/slide3.jpg")
                ),
                
                MultiModalMessage.User(
                    new TextContent { Text = "And here's my voiceover audio" },
                    MultiModalExtensions.FromAudioUrl("https://example.com/voiceover.mp3")
                )
            },
            Messages = new List<ChatMessage>() { new ChatMessage() { Content = "Describe this image in detail", Role = "" } }
        };

        Console.WriteLine("Mixed content request created:");
        Console.WriteLine("  - 1 system message");
        Console.WriteLine("  - 3 presentation slides (images)");
        Console.WriteLine("  - 1 audio voiceover");
        Console.WriteLine("\nGPT-4o can analyze all of this together!\n");
    }

    public static void ShowCapabilitiesSummary(IMultiModalCapabilities capabilities)
    {
        Console.WriteLine("\n=== Provider Multi-Modal Capabilities ===\n");

        var providers = new[]
        {
            ("openai", "gpt-4o"),
            ("openai", "gpt-4-vision-preview"),
            ("anthropic", "claude-3-opus"),
            ("anthropic", "claude-3-5-sonnet"),
            ("gemini", "gemini-1.5-pro"),
            ("gemini", "gemini-1.5-flash")
        };

        foreach (var (provider, model) in providers)
        {
            var caps = capabilities.GetCapabilities(provider, model);
            Console.WriteLine($"{provider}/{model}:");
            Console.WriteLine($"  Vision:    {(caps.Vision ? "✅" : "❌")}");
            Console.WriteLine($"  Audio:     {(caps.Audio ? "✅" : "❌")}");
            Console.WriteLine($"  Video:     {(caps.Video ? "✅" : "❌")}");
            Console.WriteLine($"  Documents: {(caps.Documents ? "✅" : "❌")}");
            Console.WriteLine();
        }
    }
}
