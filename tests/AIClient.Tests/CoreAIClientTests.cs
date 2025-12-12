using AIClient.Abstractions;
using AIClient.Core;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace AIClient.Tests;

public class AIClientTests
{
    [Fact]
    public void Constructor_WithNoProviders_ThrowsException()
    {
        // Arrange
        var providers = Enumerable.Empty<IAIProvider>();
        var logger = Mock.Of<ILogger<AIClientImplementation>>();

        // Act & Assert
        var act = () => new AIClientImplementation(providers, logger);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("At least one AI provider must be registered");
    }

    [Fact]
    public async Task ChatCompletionAsync_WithValidProvider_ReturnsResponse()
    {
        // Arrange
        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(p => p.ProviderName).Returns("test");
        mockProvider.Setup(p => p.SupportsModel(It.IsAny<string>())).Returns(true);
        mockProvider.Setup(p => p.ChatCompletionAsync(It.IsAny<ChatRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatResponse
            {
                Content = "Test response",
                FinishReason = "stop",
                Model = "test-model"
            });

        var client = new AIClientImplementation(
            new[] { mockProvider.Object },
            Mock.Of<ILogger<AIClientImplementation>>());

        var request = new ChatRequest
        {
            Model = "test-model",
            Messages = new List<ChatMessage> { ChatMessage.User("Test") }
        };

        // Act
        var response = await client.ChatCompletionAsync(request);

        // Assert
        response.Should().NotBeNull();
        response.Content.Should().Be("Test response");
        response.FinishReason.Should().Be("stop");
    }

    [Fact]
    public void SetPreferredProvider_WithValidProvider_Succeeds()
    {
        // Arrange
        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(p => p.ProviderName).Returns("test");

        var client = new AIClientImplementation(
            new[] { mockProvider.Object },
            Mock.Of<ILogger<AIClientImplementation>>());

        // Act
        var act = () => client.SetPreferredProvider("test");

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void SetPreferredProvider_WithInvalidProvider_ThrowsException()
    {
        // Arrange
        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(p => p.ProviderName).Returns("test");

        var client = new AIClientImplementation(
            new[] { mockProvider.Object },
            Mock.Of<ILogger<AIClientImplementation>>());

        // Act & Assert
        var act = () => client.SetPreferredProvider("nonexistent");
        act.Should().Throw<ArgumentException>();
    }
}
