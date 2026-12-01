namespace BulletRelay.Messaging.Models;

/// <summary>
/// Result of registering with the messaging server: JWT exchanged for a PubNub authKey and inbox channel subscribed.
/// <para>
/// Результат регистрации на сервере сообщений: обмен JWT на PubNub authKey и подписка на канал приёма сообщений.
/// </para>
/// </summary>
public sealed class BulletRegistrationResult
{
    public bool IsSuccess { get; init; }

    public string? ErrorMessage { get; init; }

    public static BulletRegistrationResult Success() => new() { IsSuccess = true };

    public static BulletRegistrationResult Failure(string errorMessage) => new() { IsSuccess = false, ErrorMessage = errorMessage };
}
