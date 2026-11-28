using System.Text.Json;

namespace YouDeck.Core.Bookmarks;

/// <summary>
/// Locally stored YouTube video bookmark with exact timestamp and personal note.
/// </summary>
public sealed record VideoBookmark(
    string Id,
    string VideoId,
    string Title,
    string Channel,
    int TimestampSeconds,
    string Note,
    DateTimeOffset CreatedAt);

/// <summary>
/// Atomic JSON store for local video/timestamp bookmarks.
/// </summary>
public static class BookmarkStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static List<VideoBookmark> Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        try
        {
            var json = File.ReadAllText(filePath);
            var parsed = JsonSerializer.Deserialize<List<VideoBookmark>>(json, JsonOptions);
            if (parsed is null)
            {
                BackupCorruptFile(filePath);
                return [];
            }

            return parsed;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            BackupCorruptFile(filePath);
            return [];
        }
    }

    public static void Save(string filePath, IReadOnlyList<VideoBookmark> items)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(items, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, filePath, overwrite: true);
    }

    public static string BuildWatchUrl(VideoBookmark item)
    {
        var sec = Math.Max(0, item.TimestampSeconds);
        return sec > 0
            ? $"https://www.youtube.com/watch?v={Uri.EscapeDataString(item.VideoId)}&t={sec}s"
            : $"https://www.youtube.com/watch?v={Uri.EscapeDataString(item.VideoId)}";
    }

    public static string FormatTimestamp(int seconds)
    {
        var clamped = Math.Max(0, seconds);
        var ts = TimeSpan.FromSeconds(clamped);
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private static void BackupCorruptFile(string filePath)
    {
        try
        {
            File.Copy(filePath, filePath + ".corrupt", overwrite: true);
        }
        catch
        {
            // Best-effort backup.
        }
    }
}
