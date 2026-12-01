using System;
using BulletRelay.Messaging.Internal;
using FluentAssertions;
using Xunit;

namespace BulletRelay.Messaging.Tests;

public class MessageIdTests
{
    [Fact]
    public void Create_ShouldGenerateCorrectFormat()
    {
        // Arrange
        string senderPhoneNumber = "1234567890";
        int counter = 42;
        var timestamp = new DateTimeOffset(2023, 1, 1, 0, 0, 0, TimeSpan.Zero);

        // Act
        string messageId = BulletMessageIdFormatter.Create(senderPhoneNumber, counter, timestamp);

        // Assert
        // Phone: 1234567890 (dec) -> 499602d2 (hex)
        // Time: timestamp.ToUnixTimeSeconds() -> hex
        // Counter: 42 (dec) -> 002a (hex)
        string expected = $"00499602d22d{timestamp.ToUnixTimeSeconds():x8}2d002a";
        messageId.Should().Be(expected);
    }

    [Fact]
    public void Create_ShouldIncrementCounterCorrectly()
    {
        // Arrange
        string senderPhoneNumber = "9876543210";
        var timestamp = DateTimeOffset.UtcNow;

        // Act
        string id1 = BulletMessageIdFormatter.Create(senderPhoneNumber, 1, timestamp);
        string id2 = BulletMessageIdFormatter.Create(senderPhoneNumber, 255, timestamp);

        // Assert
        id1.Should().EndWith("2d0001");
        id2.Should().EndWith("2d00ff");
    }
}
