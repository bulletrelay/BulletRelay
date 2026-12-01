namespace BulletRelay.Messaging.Internal;

/// <summary>
/// Generator and parser of Bullitt-format message IDs:
/// 00 + hex(sender phone) + "2d" + hex(unix time, 8 chars) + "2d" + hex(counter, 4 chars).
/// <para>
/// Генератор и парсер идентификаторов сообщений в формате Bullitt:
/// 00 + hex(телефон-отправитель) + "2d" + hex(unix-время, 8 знаков) + "2d" + hex(счётчик, 4 знака).
/// </para>
/// </summary>
internal static class BulletMessageIdFormatter
{
    public static string Create(string senderPhoneNumber, int counter, DateTimeOffset timestamp)
    {
        var phoneNum = long.Parse(senderPhoneNumber);
        var phoneHex = phoneNum.ToString("x");
        var timeHex = timestamp.ToUnixTimeSeconds().ToString("x8");
        return $"00{phoneHex}2d{timeHex}2d{counter:x4}";
    }
}
