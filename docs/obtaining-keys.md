# Obtaining the PubNub keys

**English** | [Русский](obtaining-keys.ru.md)

BulletRelay needs two PubNub keys: `PublishKey` and `SubscribeKey`. This page explains what they
are, where to find them and how to tell when they have changed.

## What these keys are

The service delivers messages through [PubNub](https://www.pubnub.com/). Every PubNub app has a
pair of client keys:

| Key | Format | Used for |
|---|---|---|
| Publish Key | `pub-c-xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx` | Sending your messages and receipts |
| Subscribe Key | `sub-c-xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx` | Receiving messages addressed to you |

They are **not personal secrets**:

- They are the same for every user of the official app and are shipped inside it.
- They do not give access to anyone's messages on their own. Access to a specific account is
  controlled by a per-user `authKey`, which BulletRelay obtains automatically after you sign in
  with your phone number and password.

Even so, this project does not publish the keys. Each user takes them from their own copy of the
official app.

You need to look them up **once**, and again only if the service changes them (see
[How to tell the keys have changed](#how-to-tell-the-keys-have-changed)).

## Method 1: from the official Android app (recommended)

You need an Android phone with the official app installed, a USB cable and a Windows, macOS or
Linux computer.

### 1. Install the tools

- [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools), which contains `adb`
- [jadx](https://github.com/skylot/jadx/releases), an APK viewer; use `jadx-gui`

### 2. Enable USB debugging on the phone

Settings → About phone → tap **Build number** seven times. Then Settings → System →
Developer options → turn on **USB debugging**. Connect the phone and accept the prompt on its screen.

Check that the phone is visible:

```powershell
adb devices
```

### 3. Find the app package and copy its APK

```powershell
adb shell pm list packages | Select-String bullitt
```

This prints something like `package:<package.name>`. Then:

```powershell
adb shell pm path <package.name>
```

You get one or more paths. Copy the one that ends in `base.apk`:

```powershell
adb pull /data/app/<...>/base.apk .\base.apk
```

On macOS/Linux, use `grep bullitt` instead of `Select-String bullitt`.

### 4. Search the APK for the keys

1. Open `base.apk` in `jadx-gui`.
2. **Navigation → Text search** (Ctrl+Shift+F).
3. Search for `pub-c-`, then for `sub-c-`.

The keys are usually in string resources (`Resources → resources.arsc → res/values/strings.xml`)
or in a configuration class. Each key is a single string matching the formats above.

If you see several different pairs (for example labelled dev/staging/prod), take the
**production** pair.

Command-line alternative:

```powershell
jadx -d .\base-src .\base.apk
Get-ChildItem -Recurse .\base-src | Select-String -Pattern 'pub-c-[0-9a-f-]{36}','sub-c-[0-9a-f-]{36}' | Select-Object -Unique Line
```

Use the APK from **your own device only**. APKs from mirror websites may be modified.

## Method 2: from the app's network traffic

PubNub sends the keys in plain sight in request URLs, for example:

```
https://ps.pndsn.com/v2/subscribe/sub-c-.../bullitt.<phone>/0?...
https://ps.pndsn.com/publish/pub-c-.../sub-c-.../0/bullitt.server.<phone>/0/...
```

Any HTTPS-inspecting proxy (for example [HTTP Toolkit](https://httptoolkit.com/) or
[mitmproxy](https://mitmproxy.org/)) shows them as soon as the app sends or receives a message.

Since Android 7, apps do not trust user-installed certificates by default, so this usually
requires an Android emulator or a rooted test device. Method 1 is simpler for most people.

## The User-Agent (optional)

BulletRelay sends `BulletRelay/0.1` by default. If sign-in is rejected (HTTP 4xx from the
authentication endpoint), set `UserAgent` to the value the official Android app sends:

```
BSM_Android/<app version> (<Android version>; <device model>)
```

- **App version:** Settings → Apps → the messenger app → version, for example `3.5.1`.
- **Android version:** the major number, for example `13`.
- **Device model:** the model code. You can read it with `adb shell getprop ro.product.model`.

## Putting the values in

All sample settings, not just the keys, are described in [Running the sample](running-the-sample.md).

For the sample app, use the environment variables `BULLETRELAY_PUBNUB_PUBLISH_KEY`,
`BULLETRELAY_PUBNUB_SUBSCRIBE_KEY` and optionally `BULLETRELAY_USER_AGENT` (see
[`set-env.example.ps1`](../samples/BulletRelay.Sample/set-env.example.ps1)).

When running from Visual Studio, put the same variables into
`samples/BulletRelay.Sample/Properties/launchSettings.json`, which is git-ignored:

```json
{
  "profiles": {
    "BulletRelay.Sample": {
      "commandName": "Project",
      "environmentVariables": {
        "BULLETRELAY_PUBNUB_PUBLISH_KEY": "pub-c-...",
        "BULLETRELAY_PUBNUB_SUBSCRIBE_KEY": "sub-c-..."
      }
    }
  }
}
```

In your own code, pass them to `BulletRelayOptions`:

```csharp
var options = new BulletRelayOptions
{
    PublishKey = configuration["PubNub:PublishKey"]!,
    SubscribeKey = configuration["PubNub:SubscribeKey"]!,
};
```

Keep them in configuration (environment variables, `dotnet user-secrets`, a secrets manager),
**not** in source code.

## How to tell the keys have changed

| Symptom in the log | Likely cause |
|---|---|
| `Authentication failed: HTTP 401` | Wrong phone number or password |
| `Authentication failed: HTTP 4xx` (other than 401) | Server expects a different `UserAgent` |
| Registration succeeds, but PubNub reports `403` / `Forbidden` / access denied | PubNub keys have changed: repeat Method 1 with the latest app version |
| Everything connects but no messages arrive | Wrong `SubscribeKey`. Check that both keys come from the same app version |

Keys usually change, if at all, with a major update of the official app. After updating the app,
repeating Method 1 takes a few minutes.
