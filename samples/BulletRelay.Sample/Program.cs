using BulletRelay.Messaging;
using BulletRelay.Messaging.Configuration;
using BulletRelay.Messaging.Diagnostics;
using BulletRelay.Messaging.Models;

// Console sample on top of BulletRelay.Messaging: sign-in, receiving messages and sending
// messages to one peer. All credentials and keys are read from environment variables
// (see README, "Configuration"). The diagnostics log is written to %LOCALAPPDATA%\BulletRelay\logs.
//
// Console commands after sign-in:
//   <text>                   - send a plain text message
//   geo <lat> <lon>          - send a test location message
//   geo <lat> <lon> <text>   - send text and location together
//   exit                     - quit
//
// Консольный пример поверх BulletRelay.Messaging: вход, приём входящих сообщений и отправка
// сообщений одному собеседнику. Все учётные данные и ключи берутся из переменных окружения
// (см. README, раздел «Настройка»). Диагностический лог пишется в %LOCALAPPDATA%\BulletRelay\logs.
//
// Команды в консоли после входа:
//   <текст>                  — отправить обычное текстовое сообщение
//   geo <lat> <lon>          — отправить тестовое сообщение с геолокацией
//   geo <lat> <lon> <текст>  — сообщение с текстом и геолокацией одновременно
//   exit                     — выход

var phone = RequireEnv("BULLETRELAY_PHONE");          // own number, international format without "+" / свой номер в международном формате без "+"
var password = RequireEnv("BULLETRELAY_PASSWORD");    // service account password / пароль от аккаунта сервиса
var peerPhone = RequireEnv("BULLETRELAY_PEER");       // peer number without "+" / номер собеседника без "+"
var uuid = Environment.GetEnvironmentVariable("BULLETRELAY_DEVICE_UUID") is { Length: > 0 } savedUuid
    ? savedUuid
    : Guid.NewGuid().ToString("N")[..16];             // better keep it stable, otherwise every run is a new "device" / лучше задать постоянный, иначе каждый запуск — новое «устройство»

var options = new BulletRelayOptions
{
    PublishKey = RequireEnv("BULLETRELAY_PUBNUB_PUBLISH_KEY"),
    SubscribeKey = RequireEnv("BULLETRELAY_PUBNUB_SUBSCRIBE_KEY"),
    UserAgent = Environment.GetEnvironmentVariable("BULLETRELAY_USER_AGENT") is { Length: > 0 } ua
        ? ua
        : BulletRelayOptions.DefaultUserAgent
};

var logger = new FileBulletDiagnosticsLogger();
await using var service = new BulletMessagingService(options, logger);

service.MessageReceived += (_, e) =>
{
    var message = e.Message;
    Console.WriteLine();
    Console.WriteLine($"[INCOMING] ID={message.MessageId} From={message.SenderPhone} Type={message.Type}");
    if (message.Text is not null)
    {
        Console.WriteLine($"  Text: {message.Text}");
    }

    if (message.Location is { } location)
    {
        Console.WriteLine($"  Location: lat={location.Latitude}, lon={location.Longitude}, accuracy={location.Accuracy}, altitude={location.Altitude}");
    }

    Console.Write("> ");
};

service.MessageStatusChanged += (_, e) =>
{
    Console.WriteLine();
    Console.WriteLine($"[STATUS] ID={e.MessageId} -> {e.ReceiptType} ({e.Timestamp:HH:mm:ss})");
    Console.Write("> ");
};

Console.WriteLine("1. Authenticating...");
var authResult = await service.AuthenticateAsync(phone, password);
if (!authResult.IsSuccess)
{
    Console.WriteLine($"Authentication error: {authResult.ErrorMessage}");
    return;
}

Console.WriteLine("2. Registering with messaging server (PubNub)...");
var registrationResult = await service.RegisterAsync(phone, authResult.AccessToken!, uuid);
if (!registrationResult.IsSuccess)
{
    Console.WriteLine($"Registration error: {registrationResult.ErrorMessage}");
    return;
}

Console.WriteLine("Ready. Waiting for incoming messages.");
Console.WriteLine("To send: type text, or 'geo <lat> <lon> [text]' for a test location message. 'exit' to quit.");

while (true)
{
    Console.Write("> ");
    var input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input))
    {
        continue;
    }

    if (string.Equals(input, "exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    var content = ParseConsoleInput(input);
    if (content is null)
    {
        Console.WriteLine("Could not parse command. Format: geo <lat> <lon> [text]");
        continue;
    }

    var sendResult = await service.SendMessageAsync(peerPhone, content);
    Console.WriteLine(sendResult.IsSuccess
        ? $"[SENT] (ID: {sendResult.MessageId})"
        : $"[ERROR] {sendResult.ErrorMessage}");
}

static BulletMessageContent? ParseConsoleInput(string input)
{
    if (!input.StartsWith("geo ", StringComparison.OrdinalIgnoreCase))
    {
        return BulletMessageContent.FromText(input);
    }

    var parts = input.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length < 3 ||
        !double.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
        !double.TryParse(parts[2], System.Globalization.CultureInfo.InvariantCulture, out var lon))
    {
        return null;
    }

    var location = new BulletGeoLocation(lat, lon);
    var text = parts.Length == 4 ? parts[3] : null;

    return text is null
        ? BulletMessageContent.FromLocation(location)
        : BulletMessageContent.FromTextAndLocation(text, location);
}
static string RequireEnv(string name)
{
    var value = Environment.GetEnvironmentVariable(name);
    if (string.IsNullOrWhiteSpace(value))
    {
        Console.Error.WriteLine($"Environment variable not set: {name}. See README, section Configuration.");
        Environment.Exit(1);
    }

    return value;
}
