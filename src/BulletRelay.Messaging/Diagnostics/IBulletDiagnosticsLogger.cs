namespace BulletRelay.Messaging.Diagnostics;

/// <summary>
/// Diagnostics logger for the messaging service. During early integration it is useful to log
/// as much as possible (including raw JSON packets of incoming messages) in order to
/// analyse the actual field schema (e.g. for location messages) from submitted logs.
/// <para>
/// Диагностический логгер сервиса обмена сообщениями. На первом этапе интеграции нужно логировать
/// максимум информации (в т.ч. сырые JSON-пакеты входящих сообщений), чтобы иметь возможность
/// проанализировать реальную схему полей (например, для геолокационных сообщений) по присланным логам.
/// </para>
/// </summary>
public interface IBulletDiagnosticsLogger
{
    void LogInfo(string message);

    void LogWarning(string message);

    void LogError(string message, Exception? exception = null);

    /// <summary>Logs a whole raw message (JSON) received or sent via PubNub.<para>Логирует сырое сообщение целиком (JSON), полученное или отправленное через PubNub.</para></summary>
    void LogRawMessage(string direction, string rawJson);
}
