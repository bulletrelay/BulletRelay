namespace BulletRelay.Messaging.Models;

/// <summary>
/// Unified content of an outgoing message: text, location, or both.
/// Lets callers use a single send method for all message kinds.
/// <para>
/// Унифицированное содержимое для отправки исходящего сообщения: текст, геолокация или их комбинация.
/// Позволяет вызывающему коду использовать единый метод отправки для разных типов сообщений.
/// </para>
/// </summary>
public sealed class BulletMessageContent
{
    /// <summary>Message text (may be absent for a location-only message).<para>Текст сообщения (может отсутствовать для "чистого" сообщения с геолокацией).</para></summary>
    public string? Text { get; init; }

    /// <summary>Location coordinates (may be absent for a plain text message).<para>Координаты геолокации (может отсутствовать для обычного текстового сообщения).</para></summary>
    public BulletGeoLocation? Location { get; init; }

    /// <summary>True if the content includes a location.<para>Истинно, если содержимое включает геолокацию.</para></summary>
    public bool HasLocation => Location is not null;

    /// <summary>Creates plain text content.<para>Создаёт обычное текстовое содержимое.</para></summary>
    public static BulletMessageContent FromText(string text) => new() { Text = text };

    /// <summary>Creates location-only content (no text).<para>Создаёт содержимое с геолокацией (без текста).</para></summary>
    public static BulletMessageContent FromLocation(BulletGeoLocation location) => new() { Location = location };

    /// <summary>Creates content with both text and location.<para>Создаёт содержимое, включающее и текст, и геолокацию.</para></summary>
    public static BulletMessageContent FromTextAndLocation(string text, BulletGeoLocation location) =>
        new() { Text = text, Location = location };
}
