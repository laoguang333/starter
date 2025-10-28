namespace Launcher.Logging;

using System;
using System.IO;
using System.Text;

internal static class AppLogger
{
    private static readonly object SyncRoot = new();
    private static string? _logFile;

    public static void Initialize(string logFile)
    {
        lock (SyncRoot)
        {
            var directory = Path.GetDirectoryName(logFile);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            _logFile = logFile;
            WriteLine("INFO", "日志初始化");
        }
    }

    public static void Info(string message) => WriteLine("INFO", message);

    public static void Warn(string message) => WriteLine("WARN", message);

    public static void Error(string message, Exception? exception = null)
    {
        var builder = new StringBuilder(message);
        if (exception is not null)
        {
            builder.AppendLine();
            builder.Append(exception);
        }

        WriteLine("ERROR", builder.ToString());
    }

    private static void WriteLine(string level, string message)
    {
        string? logFile;
        lock (SyncRoot)
        {
            logFile = _logFile;
        }

        if (string.IsNullOrEmpty(logFile))
        {
            return;
        }

        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {level} {message}{Environment.NewLine}";
        lock (SyncRoot)
        {
            File.AppendAllText(logFile!, line, Encoding.UTF8);
        }
    }
}
