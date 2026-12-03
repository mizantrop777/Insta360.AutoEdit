using System.Text;
using Insta360.AutoEdit.Core.Services;

namespace Insta360.AutoEdit.Desktop;

internal static class DesktopErrorLog
{
    private static readonly object Sync = new();
    private static readonly string LogDirectory = ApplicationStoragePaths.Logs;

    public static string LogPath { get; } = Path.Combine(LogDirectory, "desktop.log");

    public static void Initialize()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
        {
            var exception = eventArgs.ExceptionObject as Exception
                ?? new InvalidOperationException(eventArgs.ExceptionObject?.ToString() ?? "Unknown fatal error.");
            Write("Unhandled application exception", exception);
        };
        TaskScheduler.UnobservedTaskException += (_, eventArgs) =>
        {
            Write("Unobserved task exception", eventArgs.Exception);
            eventArgs.SetObserved();
        };
    }

    public static void Write(string context, Exception exception)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(LogDirectory);
                var entry = new StringBuilder()
                    .AppendLine($"[{DateTimeOffset.Now:O}] {context}")
                    .AppendLine(exception.ToString())
                    .AppendLine();
                File.AppendAllText(LogPath, entry.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Logging must never create another crash while handling the original one.
        }
    }
}
