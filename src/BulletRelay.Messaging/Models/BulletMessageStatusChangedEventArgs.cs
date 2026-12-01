namespace BulletRelay.Messaging.Models;

/// <summary>
/// Event arguments for a status change of a message we SENT
/// (a delivery or read receipt arrived from the peer).
/// <para>
/// Аргументы события изменения статуса ранее ОТПРАВЛЕННОГО нами сообщения
/// (пришла квитанция о доставке или прочтении от собеседника).
/// </para>
/// </summary>
public sealed class BulletMessageStatusChangedEventArgs : EventArgs
{
    /// <summary>ID of the message the receipt refers to.<para>Идентификатор сообщения, к которому относится квитанция.</para></summary>
    public required string MessageId { get; init; }

    public required BulletReceiptType ReceiptType { get; init; }

    public DateTimeOffset Timestamp { get; init; }
}
