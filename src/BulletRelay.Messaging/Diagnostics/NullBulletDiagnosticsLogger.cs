namespace BulletRelay.Messaging.Diagnostics;

/// <summary>Logger that writes nothing. Used by default.<para>Логгер, который ничего не записывает. Используется по умолчанию.</para></summary>
public sealed class NullBulletDiagnosticsLogger : IBulletDiagnosticsLogger
{
    public static NullBulletDiagnosticsLogger Instance { get; } = new();

    private NullBulletDiagnosticsLogger()
    {
    }

    public void LogInfo(string message)
    {
    }

    public void LogWarning(string message)
    {
    }

    public void LogError(string message, Exception? exception = null)
    {
    }

    public void LogRawMessage(string direction, string rawJson)
    {
    }
}
