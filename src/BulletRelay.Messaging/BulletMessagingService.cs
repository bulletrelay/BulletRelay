using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BulletRelay.Messaging.Configuration;
using BulletRelay.Messaging.Diagnostics;
using BulletRelay.Messaging.Internal;
using BulletRelay.Messaging.Models;
using PubnubApi;

namespace BulletRelay.Messaging;

/// <summary>
/// Implementation of <see cref="IBulletMessagingService"/> on top of the Bullitt authentication REST API and PubNub
/// for message transport.
/// <para>
/// Реализация <see cref="IBulletMessagingService"/> на основе REST API аутентификации Bullitt и PubNub
/// для передачи сообщений.
/// </para>
/// </summary>
public sealed class BulletMessagingService : IBulletMessagingService
{
    private readonly BulletRelayOptions _options;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly IBulletDiagnosticsLogger _logger;
    private readonly object _processedLock = new();
    private readonly HashSet<string> _processedKeys = new();

    private Pubnub? _pubnub;
    private string? _ownPhoneNumber;
    private string? _serverChannel;
    private int _messageCounter;

    public event EventHandler<BulletMessageReceivedEventArgs>? MessageReceived;
    public event EventHandler<BulletMessageStatusChangedEventArgs>? MessageStatusChanged;

    public bool IsRegistered => _pubnub is not null;

    /// <param name="options">PubNub keys and other connection settings (see README).<para>Ключи PubNub и прочие параметры подключения (см. README).</para></param>
    /// <param name="logger">Diagnostics logger. Logging is disabled by default.<para>Диагностический логгер. По умолчанию логирование отключено.</para></param>
    /// <param name="httpClient">External HttpClient. If omitted, the library creates its own.<para>Внешний HttpClient. Если не задан, библиотека создаёт собственный.</para></param>
    public BulletMessagingService(BulletRelayOptions options, IBulletDiagnosticsLogger? logger = null, HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        _options = options;
        _logger = logger ?? NullBulletDiagnosticsLogger.Instance;
        _ownsHttpClient = httpClient is null;
        _httpClient = httpClient ?? new HttpClient();

        if (_ownsHttpClient && !string.IsNullOrWhiteSpace(options.UserAgent))
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
        }
    }

    public async Task<BulletAuthResult> AuthenticateAsync(string phoneNumber, string password, CancellationToken cancellationToken = default)
    {
        _logger.LogInfo($"Authenticating: phone={phoneNumber}");

        try
        {
            var authPayload = new
            {
                appBrand = BulletApiConstants.AppBrand,
                appType = BulletApiConstants.AppType,
                deviceType = BulletApiConstants.DeviceType,
                password,
                phone = phoneNumber
            };

            using var response = await _httpClient
                .PostAsJsonAsync(BulletApiConstants.AuthTokenUrl, authPayload, cancellationToken)
                .ConfigureAwait(false);

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            // A successful response body contains the access_token, so only error responses are logged in full.
            // Тело успешного ответа содержит access_token, поэтому целиком логируется только ответ с ошибкой.
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogRawMessage("AUTH-RESPONSE", body);
                _logger.LogWarning($"Authentication failed: HTTP {(int)response.StatusCode}");
                return BulletAuthResult.Failure($"Authentication error: HTTP {(int)response.StatusCode}");
            }

            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("access_token", out var tokenProp))
            {
                _logger.LogWarning("Authentication response has no access_token.");
                return BulletAuthResult.Failure("Server response has no access_token.");
            }

            var token = tokenProp.GetString();
            if (string.IsNullOrWhiteSpace(token))
            {
                return BulletAuthResult.Failure("Received an empty access_token.");
            }

            _logger.LogInfo("Authentication succeeded.");
            return BulletAuthResult.Success(token);
        }
        catch (Exception ex)
        {
            _logger.LogError("Authentication error", ex);
            return BulletAuthResult.Failure($"Network error: {ex.Message}");
        }
    }

    public async Task<BulletRegistrationResult> RegisterAsync(string phoneNumber, string accessToken, string deviceUuid, CancellationToken cancellationToken = default)
    {
        _logger.LogInfo($"Registering with messaging server: phone={phoneNumber}, uuid={deviceUuid}");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, BulletApiConstants.PubnubGenerateTokenUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.Add("Uuid", deviceUuid);
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            // A successful response body contains the authKey, so only error responses are logged in full.
            // Тело успешного ответа содержит authKey, поэтому целиком логируется только ответ с ошибкой.
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogRawMessage("PUBNUB-TOKEN-RESPONSE", body);
                _logger.LogWarning($"Obtaining PubNub authKey failed: HTTP {(int)response.StatusCode}");
                return BulletRegistrationResult.Failure($"PubNub token error: HTTP {(int)response.StatusCode}");
            }

            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("authKey", out var authKeyProp))
            {
                _logger.LogWarning("Server response has no authKey.");
                return BulletRegistrationResult.Failure("Server response has no authKey.");
            }

            var authKey = authKeyProp.GetString();
            if (string.IsNullOrWhiteSpace(authKey))
            {
                return BulletRegistrationResult.Failure("Received an empty authKey.");
            }

            // In case of re-registration (e.g. switching accounts), stop the previous subscription first.
            // На случай повторной регистрации (например, смена аккаунта) — сначала останавливаем предыдущую подписку.
            await TeardownPubnubAsync().ConfigureAwait(false);

            var pnConfiguration = new PNConfiguration(new UserId(deviceUuid))
            {
                PublishKey = _options.PublishKey,
                SubscribeKey = _options.SubscribeKey,
                AuthKey = authKey
            };

            _ownPhoneNumber = phoneNumber;
            _serverChannel = BulletApiConstants.GetServerChannel(phoneNumber);
            var ownChannel = BulletApiConstants.GetOwnChannel(phoneNumber);

            var pubnub = new Pubnub(pnConfiguration);
            pubnub.AddListener(new SubscribeCallbackExt(HandlePubnubMessage, HandlePubnubPresence, HandlePubnubStatus));
            pubnub.Subscribe<string>().Channels(new[] { ownChannel }).Execute();

            _pubnub = pubnub;

            _logger.LogInfo($"Registration succeeded, subscribed to channel {ownChannel}.");
            return BulletRegistrationResult.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError("Error registering with messaging server", ex);
            return BulletRegistrationResult.Failure($"Network error: {ex.Message}");
        }
    }

    public async Task<BulletSendResult> SendMessageAsync(string recipientPhoneNumber, BulletMessageContent content, CancellationToken cancellationToken = default)
    {
        if (_pubnub is null || _ownPhoneNumber is null || _serverChannel is null)
        {
            throw new InvalidOperationException("Service is not registered. Call RegisterAsync first.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var counter = Interlocked.Increment(ref _messageCounter);
        var timestamp = DateTimeOffset.UtcNow;
        var messageId = BulletMessageIdFormatter.Create(_ownPhoneNumber, counter, timestamp);

        var payload = BuildOutgoingPayload(messageId, recipientPhoneNumber, content);
        _logger.LogRawMessage("OUT", JsonSerializer.Serialize(payload));

        try
        {
            var result = await _pubnub.Publish()
                .Channel(_serverChannel)
                .Message(payload)
                .ShouldStore(true)
                .Ttl(BulletApiConstants.MessageStorageTtlHours)
                .ExecuteAsync()
                .ConfigureAwait(false);

            if (result.Status.Error)
            {
                var errorInfo = result.Status.ErrorData?.Information ?? "Unknown PubNub error.";
                _logger.LogWarning($"Failed to send message {messageId}: {errorInfo}");
                return BulletSendResult.Failure(messageId, errorInfo);
            }

            _logger.LogInfo($"Message sent (ID: {messageId}).");
            return BulletSendResult.Success(messageId);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Exception while sending message {messageId}", ex);
            return BulletSendResult.Failure(messageId, ex.Message);
        }
    }

    public Task SendReadReceiptAsync(string messageId, CancellationToken cancellationToken = default) =>
        SendReceiptAsync(messageId, BulletReceiptType.Read, cancellationToken);

    public Task UnregisterAsync() => TeardownPubnubAsync();

    public async ValueTask DisposeAsync()
    {
        await TeardownPubnubAsync().ConfigureAwait(false);

        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    // --- Sending receipts ---
    // --- Отправка служебных квитанций ---

    private async Task SendReceiptAsync(string originalMessageId, BulletReceiptType receiptType, CancellationToken cancellationToken)
    {
        if (_pubnub is null || _serverChannel is null || _ownPhoneNumber is null)
        {
            throw new InvalidOperationException("Service is not registered. Call RegisterAsync first.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var typeName = receiptType == BulletReceiptType.Delivered 
            ? "DeliveryReceipt" 
            : "ReadReceipt";

        var payload = new
        {
            messageId = originalMessageId,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            type = typeName
        };

        _logger.LogRawMessage("OUT", JsonSerializer.Serialize(payload));

        var result = await _pubnub.Publish()
            .Channel(_serverChannel)
            .Message(payload)
            .ShouldStore(true)
            .Ttl(BulletApiConstants.MessageStorageTtlHours)
            .ExecuteAsync()
            .ConfigureAwait(false);

        if (result.Status.Error)
        {
            _logger.LogWarning($"Failed to send receipt {typeName} for {originalMessageId}: {result.Status.ErrorData?.Information}");
        }
        else
        {
            _logger.LogInfo($"Receipt {typeName} sent (ID: {originalMessageId}).");
        }
    }

    private async Task SendDeliveryReceiptSafeAsync(string messageId)
    {
        try
        {
            await SendReceiptAsync(messageId, BulletReceiptType.Delivered, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to send DeliveryReceipt for {messageId}", ex);
        }
    }

    // --- PubNub handlers ---
    // --- Обработчики PubNub ---

    private void HandlePubnubMessage(Pubnub pubnubObj, PNMessageResult<object> messageResult)
    {
        var rawJson = messageResult.Message?.ToString() ?? string.Empty;
        _logger.LogRawMessage("IN", rawJson);

        var message = TryParseIncoming(rawJson);
        if (message is null)
        {
            return;
        }

        switch (message.Type)
        {
            case BulletMessageType.Regular:
            case BulletMessageType.Location:
                if (TryMarkProcessed($"MSG:{message.MessageId}"))
                {
                    MessageReceived?.Invoke(this, new BulletMessageReceivedEventArgs { Message = message });
                    _ = SendDeliveryReceiptSafeAsync(message.MessageId);
                }
                break;

            case BulletMessageType.DeliveryReceipt:
                if (TryMarkProcessed($"DLV:{message.MessageId}"))
                {
                    MessageStatusChanged?.Invoke(this, new BulletMessageStatusChangedEventArgs
                    {
                        MessageId = message.MessageId,
                        ReceiptType = BulletReceiptType.Delivered,
                        Timestamp = message.Timestamp
                    });
                }
                break;

            case BulletMessageType.ReadReceipt:
                if (TryMarkProcessed($"READ:{message.MessageId}"))
                {
                    MessageStatusChanged?.Invoke(this, new BulletMessageStatusChangedEventArgs
                    {
                        MessageId = message.MessageId,
                        ReceiptType = BulletReceiptType.Read,
                        Timestamp = message.Timestamp
                    });
                }
                break;

            default:
                _logger.LogWarning($"Received packet of unknown/unrecognised type: {rawJson}");
                break;
        }
    }

    private void HandlePubnubPresence(Pubnub pubnubObj, PNPresenceEventResult presence)
    {
        // Presence events are not used yet; kept as an extension point.
        // Presence-события пока не требуются бизнес-логике; оставлено как точка расширения.
    }

    private void HandlePubnubStatus(Pubnub pubnubObj, PNStatus status)
    {
        if (status.Category == PNStatusCategory.PNConnectedCategory)
        {
            _logger.LogInfo("PubNub: connected.");
        }
        else if (status.Error)
        {
            _logger.LogWarning($"PubNub error status: {status.Category}, {status.ErrorData?.Information}");
        }
    }

    private bool TryMarkProcessed(string key)
    {
        lock (_processedLock)
        {
            return _processedKeys.Add(key);
        }
    }

    private Task TeardownPubnubAsync()
    {
        var pubnub = _pubnub;
        _pubnub = null;
        _serverChannel = null;

        if (pubnub is null)
        {
            return Task.CompletedTask;
        }

        try
        {
            pubnub.UnsubscribeAll<string>();
            pubnub.Destroy();
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Error stopping PubNub connection: {ex.Message}");
        }

        return Task.CompletedTask;
    }

    // --- Building outgoing packets ---
    // --- Построение исходящих пакетов ---

    private static object BuildOutgoingPayload(string messageId, string recipientPhoneNumber, BulletMessageContent content)
    {
        if (content.HasLocation)
        {
            return new
            {
                messageId,
                payload = content.Text ?? string.Empty,
                recipient = recipientPhoneNumber,
                type = "REGULAR",
                messageType = "ContentTextMessageAndLocation",
                location = new
                {
                    latitude = content.Location!.Latitude,
                    longitude = content.Location!.Longitude
                },
                latitude = content.Location.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture),
                longitude = content.Location.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
        }

        return new
        {
            messageId,
            payload = content.Text ?? string.Empty,
            recipient = recipientPhoneNumber,
            type = "REGULAR"
        };
    }

    // --- Parsing incoming packets ---
    // --- Разбор входящих пакетов ---

    private BulletMessage? TryParseIncoming(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;
            var payloadNode = root;

            if (root.TryGetProperty("pn_gcm", out var gcmProp) && gcmProp.TryGetProperty("data", out var gcmData))
            {
                payloadNode = gcmData;
            }
            else if (root.TryGetProperty("data", out var directData))
            {
                payloadNode = directData;
            }

            if (!payloadNode.TryGetProperty("messageId", out var idProp) || !payloadNode.TryGetProperty("type", out var typeProp))
            {
                _logger.LogWarning($"Unrecognised incoming packet structure (no messageId/type): {rawJson}");
                return null;
            }

            var messageId = idProp.GetString() ?? string.Empty;
            var typeText = typeProp.GetString() ?? string.Empty;
            var type = ParseMessageType(typeText);

            var text = payloadNode.TryGetProperty("payload", out var payloadProp) && payloadProp.ValueKind == JsonValueKind.String
                ? payloadProp.GetString()
                : null;

            var location = TryParseLocation(payloadNode);

            var senderPhone = TryGetExplicitSenderPhone(payloadNode) ?? TryDecodeSenderPhoneFromMessageId(messageId);
            var timestamp = TryGetTimestamp(payloadNode) ?? DateTimeOffset.UtcNow;

            if (type == BulletMessageType.Unknown)
            {
                _logger.LogWarning($"Unknown message type '{typeText}' (ID: {messageId}): {rawJson}");
            }
            else if (type == BulletMessageType.Location && location is null)
            {
                _logger.LogWarning($"Location message without recognisable coordinates (ID: {messageId}): {rawJson}");
            }

            return new BulletMessage
            {
                MessageId = messageId,
                Type = type,
                Text = string.IsNullOrEmpty(text) ? null : text,
                Location = location,
                SenderPhone = senderPhone,
                RecipientPhone = _ownPhoneNumber,
                IsIncoming = true,
                Timestamp = timestamp,
                RawJson = rawJson
            };
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error parsing incoming packet: {rawJson}", ex);
            return null;
        }
    }

    private static BulletMessageType ParseMessageType(string typeText) => typeText.ToUpperInvariant() switch
    {
        "REGULAR" => BulletMessageType.Regular,
        "LOCATION" => BulletMessageType.Location,
        "DELIVERYRECEIPT" or "SDR" => BulletMessageType.DeliveryReceipt,
        "READRECEIPT" or "SRR" => BulletMessageType.ReadReceipt,
        _ => BulletMessageType.Unknown
    };

    private static BulletGeoLocation? TryParseLocation(JsonElement node)
    {
        if (node.TryGetProperty("location", out var locationNode) &&
            TryExtractLocation(locationNode, out var nestedLocation))
        {
            return nestedLocation;
        }

        if (TryExtractLocation(node, out var flatLocation))
        {
            return flatLocation;
        }

        if (node.TryGetProperty("payload", out var payloadProp) && payloadProp.ValueKind == JsonValueKind.String)
        {
            var payloadText = payloadProp.GetString();
            if (!string.IsNullOrWhiteSpace(payloadText) && payloadText.TrimStart().StartsWith('{'))
            {
                try
                {
                    using var nestedDoc = JsonDocument.Parse(payloadText);
                    if (TryExtractLocation(nestedDoc.RootElement, out var embeddedLocation))
                    {
                        return embeddedLocation;
                    }
                }
                catch (JsonException)
                {
                    // payload is plain text, not JSON with location data; ignore.
                    // payload — обычный текст, а не JSON с геоданными; игнорируем.
                }
            }
        }

        return null;
    }

    private static bool TryExtractLocation(JsonElement node, out BulletGeoLocation? location)
    {
        location = null;
        if (node.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var latitude = TryGetDouble(node, "latitude", "lat", "Latitude", "Lat");
        var longitude = TryGetDouble(node, "longitude", "lon", "lng", "Longitude", "Lon", "Lng");

        if (latitude is null || longitude is null)
        {
            return false;
        }

        var accuracy = TryGetDouble(node, "accuracy", "Accuracy");
        var altitude = TryGetDouble(node, "altitude", "Altitude");

        location = new BulletGeoLocation(latitude.Value, longitude.Value, accuracy, altitude);
        return true;
    }

    private static double? TryGetDouble(JsonElement node, params string[] propertyNames)
    {
        foreach (var name in propertyNames)
        {
            if (!node.TryGetProperty(name, out var prop))
            {
                continue;
            }

            if (prop.ValueKind == JsonValueKind.Number && prop.TryGetDouble(out var numberValue))
            {
                return numberValue;
            }

            if (prop.ValueKind == JsonValueKind.String &&
                double.TryParse(prop.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedValue))
            {
                return parsedValue;
            }
        }

        return null;
    }

    private static string? TryGetExplicitSenderPhone(JsonElement node)
    {
        foreach (var name in new[] { "sender", "senderPhone", "from", "phone" })
        {
            if (node.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                var value = prop.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        return null;
    }

    private static DateTimeOffset? TryGetTimestamp(JsonElement node)
    {
        if (node.TryGetProperty("timestamp", out var tsProp) &&
            tsProp.ValueKind == JsonValueKind.Number &&
            tsProp.TryGetInt64(out var unixSeconds))
        {
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        }

        return null;
    }

    /// <summary>
    /// Decodes the sender phone number from a Bullitt message ID
    /// (format: 00 + hex(phone) + "2d" + hex(unix time, 8 chars) + "2d" + hex(counter, 4 chars)).
    /// Used when the packet body has no explicit sender field.
    /// <para>
    /// Декодирует номер телефона отправителя из идентификатора сообщения Bullitt
    /// (формат: 00 + hex(телефон) + "2d" + hex(unix-время, 8 знаков) + "2d" + hex(счётчик, 4 знака)).
    /// Используется, когда явное поле отправителя отсутствует в теле пакета.
    /// </para>
    /// </summary>
    private static string? TryDecodeSenderPhoneFromMessageId(string messageId)
    {
        try
        {
            if (string.IsNullOrEmpty(messageId) || !messageId.StartsWith("00", StringComparison.Ordinal))
            {
                return null;
            }

            const string separator = "2d";
            const int counterHexLength = 4;
            const int timeHexLength = 8;

            var body = messageId[2..];
            var counterStart = body.Length - counterHexLength;
            var sep2Start = counterStart - separator.Length;
            var timeStart = sep2Start - timeHexLength;
            var sep1Start = timeStart - separator.Length;

            if (sep1Start <= 0)
            {
                return null;
            }

            var sep1 = body.Substring(sep1Start, separator.Length);
            var sep2 = body.Substring(sep2Start, separator.Length);
            if (!string.Equals(sep1, separator, StringComparison.Ordinal) ||
                !string.Equals(sep2, separator, StringComparison.Ordinal))
            {
                return null;
            }

            var phoneHex = body[..sep1Start];
            if (phoneHex.Length == 0)
            {
                return null;
            }

            var phoneNumber = Convert.ToInt64(phoneHex, 16);
            return phoneNumber.ToString(CultureInfo.InvariantCulture);
        }
        catch
        {
            return null;
        }
    }
}
