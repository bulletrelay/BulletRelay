namespace BulletRelay.Messaging.Models;

/// <summary>Result of a send attempt.<para>Результат попытки отправки сообщения.</para></summary>
public sealed class BulletSendResult
{
    public bool IsSuccess { get; init; }

    /// <summary>ID of the sent message (set even on failure so it can be logged).<para>Идентификатор отправленного сообщения (заполняется даже при ошибке, чтобы можно было залогировать).</para></summary>
    public required string MessageId { get; init; }

    public string? ErrorMessage { get; init; }

    public static BulletSendResult Success(string messageId) => new() { IsSuccess = true, MessageId = messageId };

    public static BulletSendResult Failure(string messageId, string errorMessage) =>
        new() { IsSuccess = false, MessageId = messageId, ErrorMessage = errorMessage };
}
