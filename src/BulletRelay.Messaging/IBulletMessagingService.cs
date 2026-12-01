using BulletRelay.Messaging.Models;

namespace BulletRelay.Messaging;

/// <summary>
/// Client for the Bullitt messaging servers: login/password authentication,
/// registration (obtaining a PubNub authKey and subscribing to the inbox channel), unified sending
/// of messages (text and/or location) and delivery/read receipts.
/// <para>
/// Сервис взаимодействия с серверами обмена сообщениями Bullitt: аутентификация по логину/паролю,
/// регистрация (получение PubNub authKey и подписка на канал приёма), унифицированная отправка
/// сообщений (текст и/или геолокация) и получение служебных квитанций о доставке/прочтении.
/// </para>
/// </summary>
public interface IBulletMessagingService : IAsyncDisposable
{
    /// <summary>Raised when a new incoming message (text and/or location) arrives.<para>Возникает при получении нового входящего сообщения (текст и/или геолокация).</para></summary>
    event EventHandler<BulletMessageReceivedEventArgs>? MessageReceived;

    /// <summary>Raised when a delivery/read receipt arrives for a message we sent.<para>Возникает при получении квитанции о доставке/прочтении ранее отправленного нами сообщения.</para></summary>
    event EventHandler<BulletMessageStatusChangedEventArgs>? MessageStatusChanged;

    /// <summary>True if the service is authenticated and registered (subscribed to its channel).<para>Истинно, если сервис прошёл аутентификацию и зарегистрирован (подписан на канал).</para></summary>
    bool IsRegistered { get; }

    /// <summary>
    /// Authenticates with phone number and password and obtains a Bearer (JWT) token.
    /// Does not register with the messaging server; call <see cref="RegisterAsync"/> for that.
    /// <para>
    /// Выполняет аутентификацию по номеру телефона и паролю, получая Bearer(JWT) токен.
    /// Не выполняет регистрацию на сервере сообщений — для этого нужно отдельно вызвать <see cref="RegisterAsync"/>.
    /// </para>
    /// </summary>
    Task<BulletAuthResult> AuthenticateAsync(string phoneNumber, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers with the messaging server: exchanges the JWT for a PubNub authKey and subscribes to the
    /// inbox channel for incoming messages/receipts of the given phone number.
    /// <para>
    /// Регистрируется на сервере сообщений: обменивает JWT на PubNub authKey и подписывается на канал
    /// приёма входящих сообщений/квитанций для указанного номера телефона.
    /// </para>
    /// </summary>
    /// <param name="phoneNumber">Own phone number (used as the channel identifier and in MessageId).<para>Собственный номер телефона (используется как идентификатор канала и в MessageId).</para></param>
    /// <param name="accessToken">JWT obtained from <see cref="AuthenticateAsync"/>.<para>JWT, полученный из <see cref="AuthenticateAsync"/>.</para></param>
    /// <param name="deviceUuid">Stable device/installation identifier used as PubNub UserId (generated and stored by the caller).<para>Постоянный идентификатор устройства/установки для PubNub UserId (хранится и генерируется вызывающей стороной).</para></param>
    Task<BulletRegistrationResult> RegisterAsync(string phoneNumber, string accessToken, string deviceUuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a message (text and/or location, see <see cref="BulletMessageContent"/>) to the given recipient.
    /// <para>
    /// Отправляет сообщение (текст и/или геолокацию, см. <see cref="BulletMessageContent"/>) указанному получателю.
    /// </para>
    /// </summary>
    Task<BulletSendResult> SendMessageAsync(string recipientPhoneNumber, BulletMessageContent content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a read receipt for a received message. The delivery receipt is sent
    /// automatically on receipt and needs no separate call.
    /// <para>
    /// Отправляет квитанцию о прочтении ранее полученного сообщения. Квитанция о доставке отправляется
    /// сервисом автоматически сразу при получении сообщения и отдельного вызова не требует.
    /// </para>
    /// </summary>
    Task SendReadReceiptAsync(string messageId, CancellationToken cancellationToken = default);

    /// <summary>Stops the subscription and releases PubNub resources without waiting for Dispose.<para>Останавливает подписку и освобождает ресурсы PubNub без ожидания Dispose.</para></summary>
    Task UnregisterAsync();
}
