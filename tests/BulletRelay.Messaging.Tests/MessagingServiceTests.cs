using System.Net;
using System.Text.Json;
using BulletRelay.Messaging.Configuration;
using BulletRelay.Messaging.Models;
using FluentAssertions;
using Moq;
using Moq.Protected;
using Xunit;

namespace BulletRelay.Messaging.Tests;

public class MessagingServiceTests
{
    private static readonly BulletRelayOptions TestOptions = new()
    {
        PublishKey = "pub-c-test",
        SubscribeKey = "sub-c-test"
    };

    [Fact]
    public async Task AuthenticateAsync_ReturnsSuccess_WhenApiResponseIsOk()
    {
        // Arrange
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    access_token = "mock-token"
                }))
            });

        var httpClient = new HttpClient(handlerMock.Object);
        var service = new BulletMessagingService(TestOptions, null, httpClient);

        // Act
        var result = await service.AuthenticateAsync("+1234567890", "password");

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.AccessToken.Should().Be("mock-token");
    }

    [Fact]
    public async Task AuthenticateAsync_ReturnsFailure_WhenApiResponseIsUnauthorized()
    {
        // Arrange
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Unauthorized,
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    error = "invalid_credentials"
                }))
            });

        var httpClient = new HttpClient(handlerMock.Object);
        var service = new BulletMessagingService(TestOptions, null, httpClient);

        // Act
        var result = await service.AuthenticateAsync("+1234567890", "wrong_password");

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.AccessToken.Should().BeNull();
    }
}
