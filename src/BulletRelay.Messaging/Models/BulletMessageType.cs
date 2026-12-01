namespace BulletRelay.Messaging.Models;

/// <summary>
/// Message type in the Bullitt messaging protocol.
/// <para>
/// Тип сообщения в протоколе обмена Bullitt.
/// </para>
/// </summary>
public enum BulletMessageType
{
    /// <summary>Unknown/unrecognised message type (see RawJson).<para>Неизвестный/нераспознанный тип сообщения (см. RawJson для разбора).</para></summary>
    Unknown = 0,

    /// <summary>Plain text message.<para>Обычное текстовое сообщение.</para></summary>
    Regular = 1,

    /// <summary>Message with a location.<para>Сообщение с геолокацией.</para></summary>
    Location = 2,

    /// <summary>Delivery receipt.<para>Служебная квитанция о доставке сообщения.</para></summary>
    DeliveryReceipt = 3,

    /// <summary>Read receipt.<para>Служебная квитанция о прочтении сообщения.</para></summary>
    ReadReceipt = 4
}
