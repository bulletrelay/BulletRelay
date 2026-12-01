namespace BulletRelay.Messaging.Models;

/// <summary>Type of a status receipt for a previously sent message.<para>Тип служебной квитанции о статусе ранее отправленного сообщения.</para></summary>
public enum BulletReceiptType
{
    /// <summary>Message delivered to the peer's device.<para>Сообщение доставлено на устройство собеседника.</para></summary>
    Delivered = 1,

    /// <summary>Message read by the peer.<para>Сообщение прочитано собеседником.</para></summary>
    Read = 2
}
