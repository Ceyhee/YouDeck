using YouDeck.Core.Bookmarks;
using YouDeck.Core.Commands;

namespace YouDeck.Core.Tests;

public sealed class CommandPaletteMatcherTests
{
    private static readonly PaletteItem[] SampleCommands =
    [
        new("cmd.filters", "Studio Filter Gambar", "Sharpen, brightness, contrast, preset", PaletteItemKind.Command, "panel:video-filters"),
        new("cmd.adblock", "Toggle Adblock", "Aktif/nonaktifkan pemblokir iklan", PaletteItemKind.Command, "toggle:adblock"),
        new("cmd.mini", "Mini-Player Always on Top", "Ctrl+Shift+M", PaletteItemKind.Command, "toggle:mini-player")
    ];

    private static readonly VideoBookmark[] SampleBookmarks =
    [
        new("b1", "dQw4w9WgXcQ", "DotNet Performance Deep Dive", "TechChannel", 185, "gc tuning", DateTimeOffset.UtcNow)
    ];

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", "https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("youtube.com/watch?v=dQw4w9WgXcQ", "https://youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("youtu.be/dQw4w9WgXcQ?t=10", "https://youtu.be/dQw4w9WgXcQ?t=10")]
    [InlineData("not a youtube url", null)]
    [InlineData("https://evil.example.com/watch?v=1", null)]
    public void TryNormalizeDirectYouTubeUrl_ValidatesAndNormalizes(string input, string? expected)
    {
        Assert.Equal(expected, CommandPaletteMatcher.TryNormalizeDirectYouTubeUrl(input));
    }

    [Fact]
    public void Search_DirectYouTubeUrl_PlacesOpenUrlFirst()
    {
        var results = CommandPaletteMatcher.Search("youtu.be/dQw4w9WgXcQ", SampleCommands, SampleBookmarks);

        Assert.NotEmpty(results);
        Assert.Equal(PaletteItemKind.OpenUrl, results[0].Kind);
        Assert.Equal("https://youtu.be/dQw4w9WgXcQ", results[0].Payload);
    }

    [Fact]
    public void Search_QueryMatchesCommandAndBookmarkAndIncludesYouTubeSearchOption()
    {
        var results = CommandPaletteMatcher.Search("Deep Dive", SampleCommands, SampleBookmarks);

        Assert.Contains(results, r => r.Kind == PaletteItemKind.Bookmark && r.Payload.Contains("t=185s"));
        Assert.Contains(results, r => r.Kind == PaletteItemKind.SearchYouTube && r.Payload.Contains("search_query=Deep%20Dive"));
    }

    [Fact]
    public void Search_EmptyQuery_ReturnsAllCommandsAndRecentBookmarks()
    {
        var results = CommandPaletteMatcher.Search("", SampleCommands, SampleBookmarks);

        Assert.Equal(4, results.Count);
    }

    [Fact]
    public void Search_MusicModeQuery_EmitsYouTubeMusicSearchItem()
    {
        var results = CommandPaletteMatcher.Search("lofi beats", SampleCommands, SampleBookmarks, isMusicMode: true);

        Assert.Contains(results, r =>
            r.Kind == PaletteItemKind.SearchYouTube &&
            r.Payload == "https://music.youtube.com/search?q=lofi%20beats");
    }
}
