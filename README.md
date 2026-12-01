# BulletRelay

**English** | [Русский](README.ru.md)

An unofficial .NET library for the **Bullitt Satellite Messenger** service. It lets your own software,
such as a desktop app, a home server or a bot, exchange messages with people in the field who use an
ordinary smartphone paired with a **Motorola Defy Satellite Link**.

> **Not affiliated with, endorsed by or supported by Bullitt or RCD Bullitt Limited.**
> "Bullitt" and related names are trademarks of their respective owners and are used here only to
> describe what this library is compatible with.

## How it works

You do not need a satellite phone. The person in the field carries:

- an **ordinary smartphone** (Android or iPhone) with the official Bullitt Satellite Messenger app, and
- a **Motorola Defy Satellite Link**, a small device that connects to the phone over **Bluetooth**
  and talks to the satellite.

With an active **Bullitt subscription**, the phone sends and receives short messages through the
Satellite Link when there is no mobile network or Wi-Fi. On the other side, the message is delivered
over the internet to the recipient, and that is where BulletRelay comes in:

```
  In the field:  ordinary smartphone + official Bullitt app
                          ▲
                          │  Bluetooth
                          ▼
                 Motorola Defy Satellite Link
                          ▲
                          │  satellite
                          ▼
                 Bullitt servers
                          ▲
                          │  internet
                          ▼
  At home:       BulletRelay (your desktop app, bot or server)
```

Messages flow both ways: from the field to your software and back.

The field side is charged against the sender's Bullitt subscription, exactly as with the official
app. The receiving side only needs a free account and an internet connection.

## Why

Today, a message sent this way can only be read in the official mobile app, and every recipient
has to install that app and register. BulletRelay makes the service interoperable with software
you run yourself:

- **Personal gateway.** Forward incoming satellite messages to your family chat, e-mail or a
  dashboard.
- **Remote control.** Send a short command from the backcountry over satellite and have your
  server act on it and reply.
- **Desktop client.** Read and answer messages from a PC instead of a phone.

The library uses the service exactly like the official app does. Sender and recipient are charged
as usual. It does not bypass subscriptions, message allowances or any other limit.

## Compared to an SMS gateway

The official app can also deliver some messages, such as check-ins, as an ordinary SMS to a phone
number. A common workaround is to point that at a virtual number from an SMS provider (for example
Twilio) and parse the text in a webhook; [Sat2APRS](https://github.com/na7q/Sat2APRS) does this to
forward check-in positions to APRS.

| | SMS gateway | BulletRelay |
|---|---|---|
| Cost on the receiving side | Virtual number plus a fee per SMS | Free account, internet only |
| Direction | Receive only | Receive **and** send back to the field |
| Location | Parsed out of the SMS text | Structured latitude/longitude fields |
| Delivery and read receipts | No | Yes |
| Server requirements | Public HTTPS endpoint for the webhook | Outgoing connection only, works behind NAT |
| Official support | Uses a documented feature of the app | Unofficial, may break if the protocol changes |

If you only need positions or check-ins, an SMS gateway is simple and officially supported. For
two-way conversations, receipts or structured data, use BulletRelay.

## Status

Early, experimental and reverse-engineered from observable client behaviour. The protocol may change
without notice and break this library.

## Features

- Sign in with phone number and password
- Register with the messaging backend and subscribe to incoming messages
- Send text, location (latitude/longitude), or both
- Receive messages, with delivery and read receipts
- Pluggable diagnostics logging (off by default)

## Requirements

- .NET 10 SDK
- An account for the service (the free app account is enough to send and receive over the internet)
- The two PubNub client keys used by the service (see **Configuration**)

## Quick start

```csharp
using BulletRelay.Messaging;
using BulletRelay.Messaging.Configuration;
using BulletRelay.Messaging.Models;

var options = new BulletRelayOptions
{
    PublishKey   = Environment.GetEnvironmentVariable("BULLETRELAY_PUBNUB_PUBLISH_KEY")!,
    SubscribeKey = Environment.GetEnvironmentVariable("BULLETRELAY_PUBNUB_SUBSCRIBE_KEY")!,
};

await using var service = new BulletMessagingService(options);

service.MessageReceived += (_, e) =>
    Console.WriteLine($"{e.Message.SenderPhone}: {e.Message.Text}");

var auth = await service.AuthenticateAsync(phone, password);
if (!auth.IsSuccess) throw new Exception(auth.ErrorMessage);

var reg = await service.RegisterAsync(phone, auth.AccessToken!, deviceUuid);
if (!reg.IsSuccess) throw new Exception(reg.ErrorMessage);

await service.SendMessageAsync(peerPhone, BulletMessageContent.FromText("Hello from BulletRelay"));
```

Phone numbers use international format **without** the leading `+`, for example `15551234567`.

## Configuration

The library ships **no credentials and no service keys**. You supply them:

| Setting | Where it comes from |
|---|---|
| Phone number and password | Your own account for the service. |
| Device UUID | Any stable identifier you choose (for example 16 hex characters). Keep it the same across runs, or every run looks like a new device. |
| `PublishKey`, `SubscribeKey` | The PubNub client keys the service uses (`pub-c-…`, `sub-c-…`). They are the same for every user and are embedded in the official app. **Step-by-step guide: [Obtaining the PubNub keys](docs/obtaining-keys.md).** |
| `UserAgent` (optional) | Defaults to `BulletRelay/0.1`. If sign-in is rejected, see [The User-Agent](docs/obtaining-keys.md#the-user-agent-optional). |

The sample app reads everything from environment variables. **Full walkthrough, including the device UUID and Visual Studio `launchSettings.json`: [Running the sample](docs/running-the-sample.md).**

Quick version: copy
[`samples/BulletRelay.Sample/set-env.example.ps1`](samples/BulletRelay.Sample/set-env.example.ps1)
to `set-env.ps1` (git-ignored), fill it in, then run:

```powershell
. .\samples\BulletRelay.Sample\set-env.ps1
dotnet run --project samples/BulletRelay.Sample
```

## Security notes

- **Never commit** passwords, tokens or keys. `set-env.ps1`, `.env*` and `*.local.json` are git-ignored.
- Store passwords with an OS facility (Windows DPAPI/Credential Locker, macOS Keychain, a secrets manager), not in plain config files.
- `FileBulletDiagnosticsLogger` writes raw message payloads, including phone numbers, text and
  location, to `%LOCALAPPDATA%\BulletRelay\logs`. Access tokens are not logged. Review logs before
  sharing them.

## Privacy

Messages can contain precise location. If you forward them to other people or services (chats,
e-mail, dashboards), you are responsible for doing so lawfully and with the consent of the people
involved.

## Terms of service

Using third-party software with an online service may conflict with that service's terms. This
library is intended for personal, non-commercial interoperability. Do not use it to resell the
service, to send unsolicited messages, or to put excessive load on the service. You are responsible
for how you use your account.

## Building and testing

```powershell
dotnet build BulletRelay.slnx
dotnet test BulletRelay.slnx
```

## License

[MIT](LICENSE)
