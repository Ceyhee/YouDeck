using YouDeck.Core.Bookmarks;

namespace YouDeck.Core.Commands;

public enum PaletteItemKind
{
    OpenUrl,
    SearchYouTube,
    Navigate,
    Command,
    Bookmark
}

public sealed record PaletteItem(
    string Id,
    string Title,
    string Subtitle,
    PaletteItemKind Kind,
    string Payload);

/// <summary>
/// Filters commands, local bookmarks, direct YouTube URLs, and fallback YouTube searches for Ctrl+K.
/// </summary>
public static class CommandPaletteMatcher
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "youtube.com",
        "www.youtube.com",
        "m.youtube.com",
        "music.youtube.com",
        "youtu.be"
    };

    public static string? TryNormalizeDirectYouTubeUrl(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var trimmed = input.Trim();
        var candidate = trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? trimmed
            : $"https://{trimmed}";

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
        {
            return null;
        }

        if (!AllowedHosts.Contains(uri.Host))
        {
            return null;
        }

        return uri.AbsoluteUri;
    }

    public static IReadOnlyList<PaletteItem> Search(
        string? query,
        IReadOnlyList<PaletteItem> commands,
        IReadOnlyList<VideoBookmark> bookmarks,
        bool isMusicMode = false)
    {
        var results = new List<PaletteItem>();
        var trimmed = (query ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            results.AddRange(commands);
            foreach (var b in bookmarks.Take(8))
            {
                results.Add(ToPaletteItem(b));
            }
            return results;
        }

        var directUrl = TryNormalizeDirectYouTubeUrl(trimmed);
        if (directUrl is not null)
        {
            results.Add(new PaletteItem(
                "url.direct",
                $"Buka URL: {directUrl}",
                "Navigasi langsung di YouDeck",
                PaletteItemKind.OpenUrl,
                directUrl));
        }

        var scored = new List<(int Score, PaletteItem Item)>();
        foreach (var cmd in commands)
        {
            var score = ScoreMatch(trimmed, cmd.Title, cmd.Subtitle);
            if (score > 0)
            {
                scored.Add((score, cmd));
            }
        }

        foreach (var b in bookmarks)
        {
            var item = ToPaletteItem(b);
            var score = ScoreMatch(trimmed, item.Title, $"{b.Channel} {b.Note}");
            if (score > 0)
            {
                scored.Add((score, item));
            }
        }

        foreach (var entry in scored.OrderByDescending(static s => s.Score).ThenBy(static s => s.Item.Title, StringComparer.OrdinalIgnoreCase))
        {
            results.Add(entry.Item);
        }

        if (directUrl is null)
        {
            if (isMusicMode)
            {
                var musicSearchUrl = $"https://music.youtube.com/search?q={Uri.EscapeDataString(trimmed)}";
                results.Add(new PaletteItem(
                    "search.ytm",
                    $"Cari di YT Music: \"{trimmed}\"",
                    "Buka hasil pencarian YouTube Music",
                    PaletteItemKind.SearchYouTube,
                    musicSearchUrl));
            }
            else
            {
                var searchUrl = $"https://www.youtube.com/results?search_query={Uri.EscapeDataString(trimmed)}";
                results.Add(new PaletteItem(
                    "search.yt",
                    $"Cari di YouTube: \"{trimmed}\"",
                    "Buka hasil pencarian YouTube",
                    PaletteItemKind.SearchYouTube,
                    searchUrl));
            }
        }

        return results;
    }

    private static PaletteItem ToPaletteItem(VideoBookmark b)
    {
        var ts = BookmarkStore.FormatTimestamp(b.TimestampSeconds);
        var subtitle = string.IsNullOrWhiteSpace(b.Note)
            ? $"Bookmark • {b.Channel} • {ts}"
            : $"Bookmark • {ts} • {b.Note}";
        return new PaletteItem(
            $"bm.{b.Id}",
            b.Title,
            subtitle,
            PaletteItemKind.Bookmark,
            BookmarkStore.BuildWatchUrl(b));
    }

    private static int ScoreMatch(string query, string primary, string secondary)
    {
        if (primary.StartsWith(query, StringComparison.OrdinalIgnoreCase))
        {
            return 100;
        }
        if (primary.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return 60;
        }
        if (secondary.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return 30;
        }
        return 0;
    }
}
