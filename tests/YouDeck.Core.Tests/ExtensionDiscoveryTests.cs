using YouDeck.Core.Extensions;

namespace YouDeck.Core.Tests;

public sealed class ExtensionDiscoveryTests : IDisposable
{
    private readonly string _tempDir;

    public ExtensionDiscoveryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "YouDeckExtTests_" + Guid.NewGuid().ToString("N"));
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
    public void Discover_FindsBuiltInAndValidCustomMv3Extensions_AndSkipsInvalidOnes()
    {
        var builtIn = Path.Combine(_tempDir, "extensions", "yt-adblock");
        Directory.CreateDirectory(builtIn);
        File.WriteAllText(Path.Combine(builtIn, "manifest.json"), """
        {
          "manifest_version": 3,
          "name": "YouDeck Adblock",
          "version": "1.0.0"
        }
        """);

        var validCustom = Path.Combine(_tempDir, "extensions", "custom", "ubol");
        Directory.CreateDirectory(validCustom);
        File.WriteAllText(Path.Combine(validCustom, "manifest.json"), """
        {
          "manifest_version": 3,
          "name": "uBlock Origin Lite",
          "version": "2026.1"
        }
        """);

        var mv2Custom = Path.Combine(_tempDir, "extensions", "custom", "legacy-mv2");
        Directory.CreateDirectory(mv2Custom);
        File.WriteAllText(Path.Combine(mv2Custom, "manifest.json"), """
        {
          "manifest_version": 2,
          "name": "Legacy MV2"
        }
        """);

        var brokenCustom = Path.Combine(_tempDir, "extensions", "custom", "broken");
        Directory.CreateDirectory(brokenCustom);
        File.WriteAllText(Path.Combine(brokenCustom, "manifest.json"), "{ invalid json");

        var emptyCustom = Path.Combine(_tempDir, "extensions", "custom", "empty");
        Directory.CreateDirectory(emptyCustom);

        var discovered = ExtensionDiscovery.Discover(_tempDir);

        Assert.Equal(2, discovered.Count);
        Assert.Equal(new DiscoveredExtension("YouDeck Adblock", builtIn, IsBuiltIn: true), discovered[0]);
        Assert.Equal(new DiscoveredExtension("uBlock Origin Lite", validCustom, IsBuiltIn: false), discovered[1]);
    }

    [Fact]
    public void Discover_ResolvesLocalizedMsgExtNameFromDefaultLocale()
    {
        var builtIn = Path.Combine(_tempDir, "extensions", "yt-adblock");
        Directory.CreateDirectory(builtIn);
        File.WriteAllText(Path.Combine(builtIn, "manifest.json"), """
        {
          "manifest_version": 3,
          "name": "YouDeck Adblock",
          "version": "1.0.0"
        }
        """);

        var ubolCustom = Path.Combine(_tempDir, "extensions", "custom", "ubol-local");
        Directory.CreateDirectory(Path.Combine(ubolCustom, "_locales", "en"));
        File.WriteAllText(Path.Combine(ubolCustom, "manifest.json"), """
        {
          "manifest_version": 3,
          "name": "__MSG_extName__",
          "default_locale": "en",
          "version": "2026.1127.1828"
        }
        """);
        File.WriteAllText(Path.Combine(ubolCustom, "_locales", "en", "messages.json"), """
        {
          "extName": {
            "message": "uBlock Origin Lite"
          }
        }
        """);

        var discovered = ExtensionDiscovery.Discover(_tempDir);

        Assert.Equal(2, discovered.Count);
        Assert.Equal(new DiscoveredExtension("uBlock Origin Lite", ubolCustom, IsBuiltIn: false), discovered[1]);
    }

    [Fact]
    public void Discover_IncludesAdditionalBuiltInExtensionDirectory()
    {
        var extraBuiltIn = Path.Combine(_tempDir, "unpacked", "ubol");
        Directory.CreateDirectory(Path.Combine(extraBuiltIn, "_locales", "en"));
        File.WriteAllText(Path.Combine(extraBuiltIn, "manifest.json"), """
        {
          "manifest_version": 3,
          "name": "__MSG_extName__",
          "default_locale": "en",
          "version": "2026.1127.1828"
        }
        """);
        File.WriteAllText(Path.Combine(extraBuiltIn, "_locales", "en", "messages.json"), """
        {
          "extName": {
            "message": "uBlock Origin Lite"
          }
        }
        """);

        var discovered = ExtensionDiscovery.Discover(_tempDir, extraBuiltIn);

        Assert.Single(discovered);
        Assert.Equal(new DiscoveredExtension("uBlock Origin Lite", extraBuiltIn, IsBuiltIn: true), discovered[0]);
    }

    [Fact]
    public void Discover_SupportsExplicitBuiltInAndDataCustomDirectories()
    {
        var unpackedAdblock = Path.Combine(_tempDir, "Data", "WebView2", "unpacked-extensions", "yt-adblock");
        Directory.CreateDirectory(unpackedAdblock);
        File.WriteAllText(Path.Combine(unpackedAdblock, "manifest.json"), """
        {
          "manifest_version": 3,
          "name": "YouDeck Adblock",
          "version": "1.0.0"
        }
        """);

        var customExt = Path.Combine(_tempDir, "Data", "Extensions", "my-sponsor");
        Directory.CreateDirectory(customExt);
        File.WriteAllText(Path.Combine(customExt, "manifest.json"), """
        {
          "manifest_version": 3,
          "name": "Custom Sponsor",
          "version": "1.0.0"
        }
        """);

        var discovered = ExtensionDiscovery.Discover(
            _tempDir,
            builtInAdblockDirectory: unpackedAdblock,
            customExtensionsDirectory: Path.Combine(_tempDir, "Data", "Extensions"));

        Assert.Equal(2, discovered.Count);
        Assert.Equal(new DiscoveredExtension("YouDeck Adblock", unpackedAdblock, IsBuiltIn: true), discovered[0]);
        Assert.Equal(new DiscoveredExtension("Custom Sponsor", customExt, IsBuiltIn: false), discovered[1]);
    }
}
