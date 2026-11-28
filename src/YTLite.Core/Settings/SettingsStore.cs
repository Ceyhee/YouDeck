using System.Text.Json;

namespace YTLite.Core.Settings;

/// <summary>
/// Loads, atomically saves, and validates portable application settings.
/// </summary>
public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static AppSettings Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(filePath);
            var parsed = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (parsed is null)
            {
                BackupCorruptFile(filePath);
                return new AppSettings();
            }

            return parsed;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            BackupCorruptFile(filePath);
            return new AppSettings();
        }
    }

    public static void Save(string filePath, AppSettings settings)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, filePath, overwrite: true);
    }

    public static WindowBounds ClampWindowBounds(
        WindowBounds saved,
        IReadOnlyList<RectBounds> screens,
        int minWidth = 800,
        int minHeight = 500)
    {
        var width = Math.Max(saved.Width, minWidth);
        var height = Math.Max(saved.Height, minHeight);

        if (screens.Count == 0)
        {
            return new WindowBounds(saved.X, saved.Y, width, height, saved.IsMaximized);
        }

        var titleBarStripHeight = Math.Min(40, height);
        foreach (var screen in screens)
        {
            if (saved.Y < screen.Top - 8)
            {
                continue;
            }

            var intersectW = Math.Min(saved.X + width, screen.Left + screen.Width) - Math.Max(saved.X, screen.Left);
            var intersectTitleH = Math.Min(saved.Y + titleBarStripHeight, screen.Top + screen.Height) - Math.Max(saved.Y, screen.Top);

            if (intersectW >= 100 && intersectTitleH >= 24)
            {
                var clampedWidth = Math.Min(width, screen.Width);
                var clampedHeight = Math.Min(height, screen.Height);
                var clampedX = Math.Clamp(saved.X, screen.Left, screen.Left + screen.Width - clampedWidth);
                var clampedY = Math.Clamp(saved.Y, screen.Top, screen.Top + screen.Height - clampedHeight);
                return new WindowBounds(clampedX, clampedY, clampedWidth, clampedHeight, saved.IsMaximized);
            }
        }

        var primary = screens[0];
        var fallbackWidth = Math.Min(width, primary.Width);
        var fallbackHeight = Math.Min(height, primary.Height);
        var centeredX = primary.Left + (primary.Width - fallbackWidth) / 2;
        var centeredY = primary.Top + (primary.Height - fallbackHeight) / 2;

        return new WindowBounds(centeredX, centeredY, fallbackWidth, fallbackHeight, saved.IsMaximized);
    }

    private static void BackupCorruptFile(string filePath)
    {
        try
        {
            File.Copy(filePath, filePath + ".corrupt", overwrite: true);
        }
        catch
        {
            // Best-effort backup; never crash on recovery.
        }
    }
}
