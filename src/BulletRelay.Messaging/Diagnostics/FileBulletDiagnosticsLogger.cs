using System.Text;

namespace BulletRelay.Messaging.Diagnostics;

/// <summary>
/// Simple thread-safe file logger. Writes one file per day into the given folder.
/// If no folder is given, uses %LOCALAPPDATA%\BulletRelay\logs.
/// Warning: logs contain phone numbers and message content; review them before sharing.
/// <para>
/// Простой потокобезопасный файловый логгер. Пишет по одному файлу на день в указанную папку.
/// По умолчанию (если папка не передана) использует %LOCALAPPDATA%\BulletRelay\logs.
/// Внимание: в лог попадают номера телефонов и содержимое сообщений — не публикуйте логи без проверки.
/// </para>
/// </summary>
public sealed class FileBulletDiagnosticsLogger : IBulletDiagnosticsLogger
{
    private readonly object _syncRoot = new();
    private readonly string _logDirectory;

    public FileBulletDiagnosticsLogger(string? logDirectory = null)
    {
        _logDirectory = logDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BulletRelay",
            "logs");

        Directory.CreateDirectory(_logDirectory);
    }

    public void LogInfo(string message) => Write("INFO", message);

    public void LogWarning(string message) => Write("WARN", message);

    public void LogError(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message} :: {exception}");

    public void LogRawMessage(string direction, string rawJson) => Write($"RAW-{direction}", rawJson);

    private void Write(string level, string message)
    {
        var line = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}] [{level}] {message}";
        var filePath = GetCurrentLogFilePath();

        lock (_syncRoot)
        {
            try
            {
                File.AppendAllText(filePath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
                // Logging must never crash the application on file system errors.
                // Логирование не должно ронять приложение при проблемах с файловой системой.
            }
        }
    }

    private string GetCurrentLogFilePath() =>
        Path.Combine(_logDirectory, $"bulletrelay-{DateTimeOffset.Now:yyyy-MM-dd}.log");
}
