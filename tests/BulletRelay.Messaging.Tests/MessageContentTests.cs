using BulletRelay.Messaging.Models;
using FluentAssertions;
using Xunit;

namespace BulletRelay.Messaging.Tests;

public class MessageContentTests
{
    [Fact]
    public void FromText_ShouldInitializeCorrectly()
    {
        // Arrange
        var text = "Hello, World!";

        // Act
        var content = BulletMessageContent.FromText(text);

        // Assert
        content.Text.Should().Be(text);
        content.Location.Should().BeNull();
        content.HasLocation.Should().BeFalse();
    }

    [Fact]
    public void FromLocation_ShouldInitializeCorrectly()
    {
        // Arrange
        var location = new BulletGeoLocation(55.7558, 37.6173, 15);

        // Act
        var content = BulletMessageContent.FromLocation(location);

        // Assert
        content.Text.Should().BeNull();
        content.Location.Should().BeEquivalentTo(location);
        content.HasLocation.Should().BeTrue();
    }

    [Fact]
    public void FromTextAndLocation_ShouldInitializeBoth()
    {
        // Arrange
        var text = "I am here!";
        var location = new BulletGeoLocation(40.7128, -74.0060, 10);

        // Act
        var content = BulletMessageContent.FromTextAndLocation(text, location);

        // Assert
        content.Text.Should().Be(text);
        content.Location.Should().BeEquivalentTo(location);
        content.HasLocation.Should().BeTrue();
    }
}
