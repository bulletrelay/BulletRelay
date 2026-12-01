namespace BulletRelay.Messaging.Configuration;

/// <summary>
/// Public protocol parameters of the Bullitt Satellite Messenger service (REST API endpoints, client
/// identifiers, channel format). PubNub keys and the User-Agent are deliberately not stored here; they are
/// supplied by the caller via <see cref="BulletRelayOptions"/>.
/// <para>
/// Публичные параметры протокола сервиса Bullitt Satellite Messenger (адреса REST API, идентификаторы
/// клиента, формат каналов). Ключи PubNub и User-Agent здесь намеренно не хранятся — они задаются
/// вызывающей стороной через <see cref="BulletRelayOptions"/>.
/// </para>
/// </summary>
public static class BulletApiConstants
{
    /// <summary>Endpoint that issues a Bearer (JWT) token for login/password.<para>Эндпоинт получения Bearer(JWT) токена по логину/паролю.</para></summary>
    public const string AuthTokenUrl = "https://api.bullitt.com/auth/v1/token?&grant_type=password";

    /// <summary>Endpoint that exchanges the JWT for a PubNub authKey ("registration" with the messaging server).<para>Эндпоинт обмена JWT на PubNub authKey ("регистрация" на сервере сообщений).</para></summary>
    public const string PubnubGenerateTokenUrl = "https://prod.ott-cloud.bullitt.com/api/v1/pubnub/generate-token";

    public const string AppBrand = "bullitt";
    public const string AppType = "bsm";
    public const string DeviceType = "android";

    /// <summary>Message retention time in PubNub history (hours).<para>Время жизни сообщения в истории PubNub (часы).</para></summary>
    public const int MessageStorageTtlHours = 168;

    /// <summary>Channel the user subscribes to for incoming messages and receipts.<para>Канал, на который подписывается сам пользователь для приёма входящих сообщений/квитанций.</para></summary>
    public static string GetOwnChannel(string phoneNumber) => $"bullitt.{phoneNumber}";

    /// <summary>Server channel used to publish outgoing messages and receipts.<para>Канал сервера, используемый для публикации исходящих сообщений/квитанций.</para></summary>
    public static string GetServerChannel(string phoneNumber) => $"bullitt.server.{phoneNumber}";
}
