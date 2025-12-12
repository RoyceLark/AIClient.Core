using AIClient.Abstractions;
using AIClient.Core;
using FluentAssertions;
using Xunit;

namespace AIClient.Tests;

public class SimpleTokenCounterTests
{
    private readonly SimpleTokenCounter _counter = new();

    [Theory]
    [InlineData("", 0)]
    [InlineData("Hello", 1)]
    [InlineData("Hello world", 2)]
    [InlineData("This is a test sentence.", 5)]
    public void CountTokens_WithVariousInputs_ReturnsApproximateCount(string text, int expectedMin)
    {
        // Act
        var count = _counter.CountTokens(text, "test-model");

        // Assert
        count.Should().BeGreaterThanOrEqualTo(expectedMin);
    }

    [Fact]
    public void CountTokens_WithChatRequest_IncludesOverhead()
    {
        // Arrange
        var request = new ChatRequest
        {
            Model = "test",
            Messages = new List<ChatMessage>
            {
                ChatMessage.System("You are helpful"),
                ChatMessage.User("Hello")
            }
        };

        // Act
        var count = _counter.CountTokens(request);

        // Assert
        count.Should().BeGreaterThan(0);
    }
}
