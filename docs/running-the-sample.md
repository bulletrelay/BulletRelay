# Running the sample

**English** | [Русский](running-the-sample.ru.md)

The sample console app `samples/BulletRelay.Sample` signs in, prints incoming messages and lets
you send text or location messages to one contact. It reads all settings from environment
variables. This page explains every variable and how to set them for Visual Studio or for the
command line.

## Settings

| Variable | Required | What to put there | Example |
|---|---|---|---|
| `BULLETRELAY_PHONE` | yes | Phone number of **your** service account, international format, digits only, **no `+`**, no spaces | `15551234567` |
| `BULLETRELAY_PASSWORD` | yes | Password of that account (the one you use in the official app) | `<your password>` |
| `BULLETRELAY_PEER` | yes | Phone number of the contact you want to chat with, same format. The contact must have an account too | `15557654321` |
| `BULLETRELAY_DEVICE_UUID` | recommended | A device identifier you generate once (see below) | `9f3b2c7d1a4e8f60` |
| `BULLETRELAY_PUBNUB_PUBLISH_KEY` | yes | PubNub Publish Key, `pub-c-…` | see [Obtaining the PubNub keys](obtaining-keys.md) |
| `BULLETRELAY_PUBNUB_SUBSCRIBE_KEY` | yes | PubNub Subscribe Key, `sub-c-…` | see [Obtaining the PubNub keys](obtaining-keys.md) |
| `BULLETRELAY_USER_AGENT` | no | Leave empty to use `BulletRelay/0.1`. Set it only if sign-in is rejected | see [The User-Agent](obtaining-keys.md#the-user-agent-optional) |

### Phone number format

Country code followed by the national number, without `+`, spaces, brackets or a leading `0`:

| You see | You enter |
|---|---|
| `+1 (555) 123-4567` | `15551234567` |
| `+49 (0)30 0000000` | `49300000000` |
| `+7 (999) 000-00-00` | `79990000000` |

### Device UUID

The device UUID identifies **this installation** to the messaging backend (it is used as the
PubNub user ID). Rules:

- **Generate it once and keep it.** If it changes on every start, every run looks like a new device.
- **Use a different value for each place you run BulletRelay** (your PC, your server, etc.).
- **Do not copy the ID of the phone** that runs the official app. Two clients with the same ID can
  disturb each other's connection.
- Format: 16 lowercase hexadecimal characters, like an Android device ID.

Generate one in PowerShell:

```powershell
[guid]::NewGuid().ToString('N').Substring(0, 16)
```

or in bash:

```bash
openssl rand -hex 8
```

If you leave `BULLETRELAY_DEVICE_UUID` empty, the sample generates a random one on every start.
That works for a quick test but is not recommended.

## Visual Studio

1. Copy the template:
   `samples/BulletRelay.Sample/Properties/launchSettings.example.json` →
   `samples/BulletRelay.Sample/Properties/launchSettings.json`.
   The copy is **git-ignored**, so your password never ends up in the repository.
2. Open the copy and replace every `<...>` placeholder using the table above.
3. In Solution Explorer, right-click **BulletRelay.Sample** → **Set as Startup Project**.
4. Press **F5**.

A filled-in file looks like this:

```json
{
  "profiles": {
    "BulletRelay.Sample": {
      "commandName": "Project",
      "environmentVariables": {
        "BULLETRELAY_PHONE": "15551234567",
        "BULLETRELAY_PASSWORD": "correct horse battery staple",
        "BULLETRELAY_PEER": "15557654321",
        "BULLETRELAY_DEVICE_UUID": "9f3b2c7d1a4e8f60",
        "BULLETRELAY_PUBNUB_PUBLISH_KEY": "pub-c-xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
        "BULLETRELAY_PUBNUB_SUBSCRIBE_KEY": "sub-c-xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
        "BULLETRELAY_USER_AGENT": ""
      }
    }
  }
}
```

If you would rather not keep the password in a file, remove `BULLETRELAY_PASSWORD` from
`launchSettings.json` and set it as a Windows user environment variable instead
(Start → "Edit environment variables for your account"). Restart Visual Studio afterwards.

## Command line

```powershell
Copy-Item samples\BulletRelay.Sample\set-env.example.ps1 samples\BulletRelay.Sample\set-env.ps1
```

Fill in `set-env.ps1` (also git-ignored), then:

```powershell
. .\samples\BulletRelay.Sample\set-env.ps1
```

```powershell
dotnet run --project samples/BulletRelay.Sample
```

## What you should see

```
1. Authenticating...
2. Registering with messaging server (PubNub)...
Ready. Waiting for incoming messages.
```

Then type:

| Input | Effect |
|---|---|
| any text | sends it as a text message |
| `geo 50.7399 8.0901` | sends a location |
| `geo 50.7399 8.0901 I am here` | sends text and location together |
| `exit` | quits |

Incoming messages appear as `[INCOMING] ...`, receipts as `[STATUS] ... -> Delivered` / `Read`.

A detailed log is written to `%LOCALAPPDATA%\BulletRelay\logs`. It contains phone numbers and
message text, but no tokens or passwords.

## Troubleshooting

| Message | Fix |
|---|---|
| `Environment variable not set: BULLETRELAY_...` | The variable is missing or empty. Check `launchSettings.json` / `set-env.ps1` and that **BulletRelay.Sample** is the startup project |
| `Authentication error: HTTP 401` | Wrong phone number (check the format) or password |
| `Authentication error: HTTP 4xx` | Try setting `BULLETRELAY_USER_AGENT`, see [The User-Agent](obtaining-keys.md#the-user-agent-optional) |
| Registration error, or PubNub `403` | Wrong or outdated PubNub keys, see [Obtaining the PubNub keys](obtaining-keys.md) |
| Messages are sent, but nothing arrives | Check `BULLETRELAY_PEER` and that the contact has an account |
