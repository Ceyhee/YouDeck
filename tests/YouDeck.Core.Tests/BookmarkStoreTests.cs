using YouDeck.Core.Bookmarks;

namespace YouDeck.Core.Tests;

public sealed class BookmarkStoreTests : IDisposable
{
    private readonly string _tempDir;

    public BookmarkStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "YouDeckBookmarks_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Load_WhenMissing_ReturnsEmptyList()
    {
        var path = Path.Combine(_tempDir, "Data", "bookmarks.json");

        var list = BookmarkStore.Load(path);

        Assert.Empty(list);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsBookmarksAtomically()
    {
        var path = Path.Combine(_tempDir, "Data", "bookmarks.json");
        var items = new[]
        {
            new VideoBookmark("1", "dQw4w9WgXcQ", "Tutorial C#", "ChannelA", 125, "Bagian penting", DateTimeOffset.UtcNow),
            new VideoBookmark("2", "abcdefghijk", "Musik Santai", "ChannelB", 0, "", DateTimeOffset.UtcNow)
        };

        BookmarkStore.Save(path, items);
        var loaded = BookmarkStore.Load(path);

        Assert.Equal(2, loaded.Count);
        Assert.Equal("dQw4w9WgXcQ", loaded[0].VideoId);
        Assert.Equal(125, loaded[0].TimestampSeconds);
        Assert.Equal("Bagian penting", loaded[0].Note);
    }

    [Fact]
    public void Load_WhenCorruptJson_BacksUpCorruptFileAndReturnsEmpty()
    {
        var path = Path.Combine(_tempDir, "bookmarks.json");
        File.WriteAllText(path, "[ { broken json");

        var loaded = BookmarkStore.Load(path);

        Assert.Empty(loaded);
        Assert.True(File.Exists(path + ".corrupt"));
    }

    [Theory]
    [InlineData(0, "https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData(125, "https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=125s")]
    public void BuildWatchUrl_FormatsTimestampCorrectly(int seconds, string expectedUrl)
    {
        var item = new VideoBookmark("1", "dQw4w9WgXcQ", "Title", "Chan", seconds, "", DateTimeOffset.UtcNow);

        Assert.Equal(expectedUrl, BookmarkStore.BuildWatchUrl(item));
    }

    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(65, "01:05")]
    [InlineData(3725, "1:02:05")]
    public void FormatTimestamp_FormatsMinutesAndHours(int seconds, string expected)
    {
        Assert.Equal(expected, BookmarkStore.FormatTimestamp(seconds));
    }
}
