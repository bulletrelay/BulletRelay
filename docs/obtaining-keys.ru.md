# Как получить ключи PubNub

[English](obtaining-keys.md) | **Русский**

BulletRelay нужны два ключа PubNub: `PublishKey` и `SubscribeKey`. Здесь объясняется, что это за
ключи, где их найти и как понять, что их сменили.

## Что это за ключи

Сервис доставляет сообщения через [PubNub](https://www.pubnub.com/). У каждого приложения на
PubNub есть пара клиентских ключей:

| Ключ | Формат | Для чего |
|---|---|---|
| Publish Key | `pub-c-xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx` | Отправка ваших сообщений и квитанций |
| Subscribe Key | `sub-c-xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx` | Приём сообщений, адресованных вам |

Это **не личные секреты**:

- Они одинаковы для всех пользователей официального приложения и поставляются внутри него.
- Сами по себе они не дают доступа к чужим сообщениям. Доступ к конкретному аккаунту определяет
  личный `authKey`, который BulletRelay получает автоматически после входа по номеру и паролю.

Тем не менее этот проект ключи не публикует: каждый пользователь берёт их из своей копии
официального приложения.

Искать их нужно **один раз** и повторно только если сервис их сменит (см.
[Как понять, что ключи сменились](#как-понять-что-ключи-сменились)).

## Способ 1: из официального Android-приложения (рекомендуется)

Понадобятся Android-телефон с установленным официальным приложением, USB-кабель и компьютер с
Windows, macOS или Linux.

### 1. Установите инструменты

- [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools), в них есть `adb`
- [jadx](https://github.com/skylot/jadx/releases) — просмотрщик APK, используйте `jadx-gui`

### 2. Включите отладку по USB на телефоне

Настройки → О телефоне → семь раз нажмите **Номер сборки**. Затем Настройки → Система →
Для разработчиков → включите **Отладку по USB**. Подключите телефон и подтвердите запрос на его экране.

Проверьте, что телефон виден:

```powershell
adb devices
```

### 3. Найдите пакет приложения и скопируйте APK

```powershell
adb shell pm list packages | Select-String bullitt
```

Команда выведет строку вида `package:<имя.пакета>`. Затем:

```powershell
adb shell pm path <имя.пакета>
```

Вы получите один или несколько путей. Скопируйте тот, что заканчивается на `base.apk`:

```powershell
adb pull /data/app/<...>/base.apk .\base.apk
```

На macOS и Linux вместо `Select-String bullitt` используйте `grep bullitt`.

### 4. Найдите ключи в APK

1. Откройте `base.apk` в `jadx-gui`.
2. **Navigation → Text search** (Ctrl+Shift+F).
3. Поищите `pub-c-`, затем `sub-c-`.

Обычно ключи лежат в строковых ресурсах (`Resources → resources.arsc → res/values/strings.xml`)
или в классе с конфигурацией. Каждый ключ — одна строка в формате из таблицы выше.

Если найдётся несколько разных пар (например, с пометками dev/staging/prod), берите
**production**.

Вариант из командной строки:

```powershell
jadx -d .\base-src .\base.apk
Get-ChildItem -Recurse .\base-src | Select-String -Pattern 'pub-c-[0-9a-f-]{36}','sub-c-[0-9a-f-]{36}' | Select-Object -Unique Line
```

Используйте APK **только со своего устройства**. APK с сайтов-зеркал могут быть изменены.

## Способ 2: из сетевого трафика приложения

PubNub передаёт ключи открыто, прямо в адресах запросов, например:

```
https://ps.pndsn.com/v2/subscribe/sub-c-.../bullitt.<номер>/0?...
https://ps.pndsn.com/publish/pub-c-.../sub-c-.../0/bullitt.server.<номер>/0/...
```

Любой прокси с разбором HTTPS (например, [HTTP Toolkit](https://httptoolkit.com/) или
[mitmproxy](https://mitmproxy.org/)) покажет их, как только приложение отправит или получит сообщение.

Начиная с Android 7 приложения по умолчанию не доверяют сертификатам, установленным
пользователем, поэтому обычно нужен эмулятор Android или тестовое устройство с root.
Большинству проще способ 1.

## User-Agent (необязательно)

По умолчанию BulletRelay отправляет `BulletRelay/0.1`. Если сервер отклоняет вход (ошибка HTTP 4xx
от сервера аутентификации), задайте в `UserAgent` значение, которое отправляет официальное
Android-приложение:

```
BSM_Android/<версия приложения> (<версия Android>; <модель устройства>)
```

- **Версия приложения:** Настройки → Приложения → мессенджер → версия, например `3.5.1`.
- **Версия Android:** основной номер, например `13`.
- **Модель устройства:** код модели. Его можно узнать командой `adb shell getprop ro.product.model`.

## Куда вписать значения

Все параметры примера, а не только ключи, описаны в [Запуск примера](running-the-sample.ru.md).

Для примера используйте переменные окружения `BULLETRELAY_PUBNUB_PUBLISH_KEY`,
`BULLETRELAY_PUBNUB_SUBSCRIBE_KEY` и при необходимости `BULLETRELAY_USER_AGENT` (см.
[`set-env.example.ps1`](../samples/BulletRelay.Sample/set-env.example.ps1)).

Для запуска из Visual Studio впишите те же переменные в
`samples/BulletRelay.Sample/Properties/launchSettings.json` (git этот файл игнорирует):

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

В своём коде передайте их в `BulletRelayOptions`:

```csharp
var options = new BulletRelayOptions
{
    PublishKey = configuration["PubNub:PublishKey"]!,
    SubscribeKey = configuration["PubNub:SubscribeKey"]!,
};
```

Храните их в конфигурации (переменные окружения, `dotnet user-secrets`, менеджер секретов), а
**не** в исходном коде.

## Как понять, что ключи сменились

| Что в логе | Вероятная причина |
|---|---|
| `Authentication failed: HTTP 401` | Неверный номер или пароль |
| `Authentication failed: HTTP 4xx` (кроме 401) | Сервер ожидает другой `UserAgent` |
| Регистрация прошла, но PubNub сообщает `403` / `Forbidden` / access denied | Ключи PubNub сменились: повторите способ 1 с последней версией приложения |
| Всё подключается, но сообщения не приходят | Неверный `SubscribeKey`. Проверьте, что оба ключа взяты из одной версии приложения |

Если ключи и меняются, то обычно с крупным обновлением официального приложения. После обновления
повторить способ 1 — дело нескольких минут.
