namespace YouDeck.Services;

/// <summary>
/// Bounded file logger writing runtime diagnostics to Data\app.log without risking crashes.
/// </summary>
public static class AppLogger
{
    private const long MaxLogBytes = 512 * 1024;
    private static readonly object Sync = new();

    public static bool FileLoggingEnabled { get; set; } = true;

    private static string LogPath => Path.Combine(AppContext.BaseDirectory, "Data", "app.log");

    public static void Info(string message) => Write("INFO", message);

    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception? ex = null)
    {
        var full = ex is null ? message : $"{message}: {ex.GetType().Name} - {ex.Message}";
        Write("ERROR", full);
    }

    private static void Write(string level, string message)
    {
        if (!FileLoggingEnabled)
        {
            return;
        }
        try
        {
            lock (Sync)
            {
                var dir = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                if (File.Exists(LogPath) && new FileInfo(LogPath).Length > MaxLogBytes)
                {
                    var backup = LogPath + ".old";
                    File.Move(LogPath, backup, overwrite: true);
                }

                var line = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}";
                File.AppendAllText(LogPath, line);
            }
        }
        catch
        {
            // Logging must never crash the desktop host.
        }
    }
}
