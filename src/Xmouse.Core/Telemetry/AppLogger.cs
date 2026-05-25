using System.Globalization;

namespace Xmouse.Core.Telemetry;

public sealed class AppLogger
{
    private readonly string _logFile;
    private readonly object _syncRoot = new();

    public AppLogger(string logsDirectory)
    {
        Directory.CreateDirectory(logsDirectory);
        _logFile = Path.Combine(logsDirectory, $"xmouse-{DateTimeOffset.Now:yyyyMMdd}.log");
    }

    public void Info(string message)
    {
        Write("INFO", message);
    }

    public void Warning(string message)
    {
        Write("WARN", message);
    }

    public void Error(Exception exception, string message)
    {
        Write("ERROR", $"{message}: {exception}");
    }

    private void Write(string level, string message)
    {
        var line = $"{DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)} [{level}] {message}";
        lock (_syncRoot)
        {
            File.AppendAllLines(_logFile, [line]);
        }
    }
}
