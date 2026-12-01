namespace BulletRelay.Messaging.Models;

/// <summary>
/// A Bullitt protocol message, either incoming (received via PubNub) or outgoing (sent by us).
/// <para>
/// Сообщение протокола Bullitt — как входящее (полученное по PubNub), так и исходящее (отправленное нами).
/// </para>
/// </summary>
public sealed class BulletMessage
{
    /// <summary>
    /// Message ID in Bullitt format: 00 + hex(phone) + "2d" + hex(unix time) + "2d" + hex(counter).
    /// Used to match delivery/read receipts to the original message.
    /// <para>
    /// Идентификатор сообщения в формате Bullitt: 00 + hex(телефон) + "2d" + hex(unix-время) + "2d" + hex(счётчик).
    /// Используется для сопоставления служебных квитанций (Delivery/Read) с исходным сообщением.
    /// </para>
    /// </summary>
    public required string MessageId { get; init; }

    /// <summary>Message type.<para>Тип сообщения.</para></summary>
    public required BulletMessageType Type { get; init; }

    /// <summary>Message text, if any.<para>Текст сообщения, если есть.</para></summary>
    public string? Text { get; init; }

    /// <summary>Location, if the message contains one.<para>Геолокация, если сообщение её содержит.</para></summary>
    public BulletGeoLocation? Location { get; init; }

    /// <summary>Sender phone number in international format without "+".<para>Номер телефона отправителя в международном формате без "+".</para></summary>
    public string? SenderPhone { get; init; }

    /// <summary>Recipient phone number in international format without "+" (for outgoing messages).<para>Номер телефона получателя в международном формате без "+" (для исходящих сообщений).</para></summary>
    public string? RecipientPhone { get; init; }

    /// <summary>True if the message was received from the peer; false if we sent it.<para>Истинно, если сообщение получено от собеседника; ложно — если отправлено нами.</para></summary>
    public bool IsIncoming { get; init; }

    /// <summary>Time the message was received/sent (UTC).<para>Момент получения/отправки сообщения (UTC).</para></summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <summary>Original raw JSON of the packet, kept for diagnostics (including unknown location schemas).<para>Исходный "сырой" JSON пакета — сохраняется для диагностики (в т.ч. неизвестных схем геосообщений).</para></summary>
    public string? RawJson { get; init; }
}
