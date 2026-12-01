# Запуск примера

[English](running-the-sample.md) | **Русский**

Консольный пример `samples/BulletRelay.Sample` входит в аккаунт, показывает входящие сообщения и
позволяет отправлять одному собеседнику текст или геолокацию. Все настройки он берёт из переменных
окружения. Здесь описана каждая переменная и как задать их для Visual Studio или командной строки.

## Параметры

| Переменная | Обязательна | Что указать | Пример |
|---|---|---|---|
| `BULLETRELAY_PHONE` | да | Номер телефона **вашего** аккаунта сервиса в международном формате, только цифры, **без `+`** и пробелов | `15551234567` |
| `BULLETRELAY_PASSWORD` | да | Пароль от этого аккаунта (тот же, что в официальном приложении) | `<ваш пароль>` |
| `BULLETRELAY_PEER` | да | Номер собеседника в том же формате. У собеседника тоже должен быть аккаунт | `15557654321` |
| `BULLETRELAY_DEVICE_UUID` | желательно | Идентификатор устройства, который вы один раз генерируете сами (см. ниже) | `9f3b2c7d1a4e8f60` |
| `BULLETRELAY_PUBNUB_PUBLISH_KEY` | да | PubNub Publish Key, `pub-c-…` | см. [Как получить ключи PubNub](obtaining-keys.ru.md) |
| `BULLETRELAY_PUBNUB_SUBSCRIBE_KEY` | да | PubNub Subscribe Key, `sub-c-…` | см. [Как получить ключи PubNub](obtaining-keys.ru.md) |
| `BULLETRELAY_USER_AGENT` | нет | Оставьте пустым, тогда используется `BulletRelay/0.1`. Задавайте, только если сервер отклоняет вход | см. [User-Agent](obtaining-keys.ru.md#user-agent-необязательно) |

### Формат номера телефона

Код страны и номер без `+`, пробелов, скобок и ведущего `0`:

| Как записано | Что вводить |
|---|---|
| `+1 (555) 123-4567` | `15551234567` |
| `+49 (0)30 0000000` | `49300000000` |
| `+7 (999) 000-00-00` | `79990000000` |

### UUID устройства

UUID устройства обозначает для сервера сообщений **эту установку** (он используется как
идентификатор пользователя PubNub). Правила:

- **Сгенерируйте один раз и не меняйте.** Если он меняется при каждом запуске, каждый запуск
  выглядит как новое устройство.
- **Для каждого места, где работает BulletRelay, — свой** (компьютер, сервер и т. д.).
- **Не копируйте идентификатор телефона**, на котором стоит официальное приложение. Два клиента с
  одинаковым идентификатором могут мешать соединению друг друга.
- Формат: 16 шестнадцатеричных символов в нижнем регистре, как Android ID.

Сгенерировать в PowerShell:

```powershell
[guid]::NewGuid().ToString('N').Substring(0, 16)
```

или в bash:

```bash
openssl rand -hex 8
```

Если оставить `BULLETRELAY_DEVICE_UUID` пустым, пример будет генерировать случайный UUID при
каждом запуске. Для быстрой проверки этого хватит, но так делать не рекомендуется.

## Visual Studio

1. Скопируйте шаблон:
   `samples/BulletRelay.Sample/Properties/launchSettings.example.json` →
   `samples/BulletRelay.Sample/Properties/launchSettings.json`.
   Копию git **игнорирует**, так что пароль в репозиторий не попадёт.
2. Откройте копию и замените все заглушки `<...>` по таблице выше.
3. В Solution Explorer щёлкните правой кнопкой по **BulletRelay.Sample** → **Set as Startup Project**.
4. Нажмите **F5**.

Заполненный файл выглядит так:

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

Если не хотите хранить пароль в файле, уберите `BULLETRELAY_PASSWORD` из `launchSettings.json` и
задайте его как переменную среды пользователя Windows (Пуск → «Изменение переменных среды для
вашей учётной записи»). После этого перезапустите Visual Studio.

## Командная строка

```powershell
Copy-Item samples\BulletRelay.Sample\set-env.example.ps1 samples\BulletRelay.Sample\set-env.ps1
```

Заполните `set-env.ps1` (git его тоже игнорирует), затем:

```powershell
. .\samples\BulletRelay.Sample\set-env.ps1
```

```powershell
dotnet run --project samples/BulletRelay.Sample
```

## Что должно появиться

```
1. Authenticating...
2. Registering with messaging server (PubNub)...
Ready. Waiting for incoming messages.
```

Дальше вводите:

| Ввод | Что произойдёт |
|---|---|
| любой текст | отправится текстовое сообщение |
| `geo 50.7399 8.0901` | отправится геолокация |
| `geo 50.7399 8.0901 Я здесь` | отправятся текст и геолокация вместе |
| `exit` | выход |

Входящие сообщения показываются как `[INCOMING] ...`, квитанции — как `[STATUS] ... -> Delivered` / `Read`.

Подробный лог пишется в `%LOCALAPPDATA%\BulletRelay\logs`. В нём есть номера телефонов и текст
сообщений, но нет токенов и паролей.

## Если что-то не работает

| Сообщение | Что сделать |
|---|---|
| `Environment variable not set: BULLETRELAY_...` | Переменная не задана или пустая. Проверьте `launchSettings.json` / `set-env.ps1` и что стартовый проект — **BulletRelay.Sample** |
| `Authentication error: HTTP 401` | Неверный номер (проверьте формат) или пароль |
| `Authentication error: HTTP 4xx` | Попробуйте задать `BULLETRELAY_USER_AGENT`, см. [User-Agent](obtaining-keys.ru.md#user-agent-необязательно) |
| Ошибка регистрации или PubNub `403` | Неверные или устаревшие ключи PubNub, см. [Как получить ключи PubNub](obtaining-keys.ru.md) |
| Сообщения уходят, но ничего не приходит | Проверьте `BULLETRELAY_PEER` и что у собеседника есть аккаунт |
