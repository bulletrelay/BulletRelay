namespace BulletRelay.Messaging.Configuration;

/// <summary>
/// Connection settings that the library does not ship and that the user provides for
/// their account: PubNub keys and, if needed, the User-Agent for HTTP requests.
/// <para>
/// Параметры подключения, которые библиотека не поставляет сама и которые пользователь задаёт для
/// своего аккаунта: ключи PubNub и (при необходимости) User-Agent HTTP-запросов.
/// </para>
/// </summary>
public sealed class BulletRelayOptions
{
    /// <summary>Default User-Agent.<para>User-Agent по умолчанию.</para></summary>
    public const string DefaultUserAgent = "BulletRelay/0.1";

    /// <summary>PubNub Publish Key used by the messaging service (format <c>pub-c-…</c>).<para>PubNub Publish Key, используемый сервисом сообщений (формат <c>pub-c-…</c>).</para></summary>
    public required string PublishKey { get; init; }

    /// <summary>PubNub Subscribe Key used by the messaging service (format <c>sub-c-…</c>).<para>PubNub Subscribe Key, используемый сервисом сообщений (формат <c>sub-c-…</c>).</para></summary>
    public required string SubscribeKey { get; init; }

    /// <summary>
    /// User-Agent for REST API requests. Applied only to an <see cref="HttpClient"/>
    /// created by the library itself.
    /// <para>
    /// User-Agent для HTTP-запросов к REST API. Применяется только к <see cref="HttpClient"/>,
    /// созданному самой библиотекой.
    /// </para>
    /// </summary>
    public string UserAgent { get; init; } = DefaultUserAgent;

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(PublishKey))
        {
            throw new ArgumentException("PublishKey is not set.", nameof(PublishKey));
        }

        if (string.IsNullOrWhiteSpace(SubscribeKey))
        {
            throw new ArgumentException("SubscribeKey is not set.", nameof(SubscribeKey));
        }
    }
}
