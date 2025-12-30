using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace PosApp.Helpers;

public static class Logger
{
    private static readonly string LogPath = InitializeLogPath();
    private static readonly ConcurrentQueue<string> _logQueue = new ConcurrentQueue<string>();

    private static string InitializeLogPath()
    {
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (string.IsNullOrEmpty(baseDir))
            {
                baseDir = Directory.GetCurrentDirectory();
            }
            return Path.Combine(baseDir, "pos-app.log");
        }
        catch
        {
            return "pos-app.log";
        }
    }

    static Logger()
    {
        // Start background logging thread - non-blocking
        _ = Task.Run(async () =>
        {
            while (true)
            {
                if (_logQueue.TryDequeue(out var logEntry))
                {
                    try
                    {
                        await File.AppendAllTextAsync(LogPath, logEntry, Encoding.UTF8);
                    }
                    catch { }
                }
                else
                {
                    await Task.Delay(10);
                }
            }
        });
    }

    public static void Log(string message)
    {
        var timestamp = GetTimestampSafe();
        var logEntry = $"[{timestamp}] {message}{Environment.NewLine}";
        _logQueue.Enqueue(logEntry);
    }

    public static void LogError(string message, Exception? ex = null)
    {
        var timestamp = GetTimestampSafe();
        var errorMessage = $"[{timestamp}] [ERROR] {message}";
        if (ex != null)
        {
            errorMessage += $"{Environment.NewLine}Exception: {ex.GetType().Name}";
            errorMessage += $"{Environment.NewLine}Message: {ex.Message}";
            errorMessage += $"{Environment.NewLine}Stack Trace: {ex.StackTrace}";
            if (ex.InnerException != null)
            {
                errorMessage += $"{Environment.NewLine}Inner Exception: {ex.InnerException.Message}";
            }
        }
        errorMessage += Environment.NewLine;
        _logQueue.Enqueue(errorMessage);
    }

    private static string GetTimestampSafe()
    {
        try
        {
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
        catch
        {
            return "N/A";
        }
    }

    public static string GetLogPath() => LogPath;
}
