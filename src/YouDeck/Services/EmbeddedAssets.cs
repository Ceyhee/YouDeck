using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using YouDeck.Core.Extensions;

namespace YouDeck.Services;

/// <summary>
/// Loads embedded application assets (icon, injected scripts, MV3 extensions) directly from the
/// compiled single-file assembly and materializes extension manifests only into Data\WebView2.
/// </summary>
public static class EmbeddedAssets
{
    public const string IconResource = "YouDeck.assets.youdeck.ico";
    public const string CoreJsResource = "YouDeck.assets.youdeck-core.js";
    public const string InjectJsResource = "YouDeck.assets.youdeck-inject.js";
    public const string AdblockManifestResource = "YouDeck.extensions.yt-adblock.manifest.json";
    public const string AdblockRulesResource = "YouDeck.extensions.yt-adblock.rules.json";
    public const string UBlockZipResource = "YouDeck.extensions.ublock-origin-lite.zip";

    private static readonly Assembly ResourceAssembly = typeof(EmbeddedAssets).Assembly;

    public static Stream OpenRequiredStream(string resourceName)
    {
        return ResourceAssembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' was not found.");
    }

    public static string ReadText(string resourceName)
    {
        using var stream = OpenRequiredStream(resourceName);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    public static void EnsureExtractedBuiltInAdblock(string targetDirectory)
    {
        Directory.CreateDirectory(targetDirectory);
        WriteResourceFileIfChanged(AdblockManifestResource, Path.Combine(targetDirectory, "manifest.json"));
        WriteResourceFileIfChanged(AdblockRulesResource, Path.Combine(targetDirectory, "rules.json"));
    }

    public static ExtractionResult EnsureExtractedUBlockArchive(string targetDirectory)
    {
        using var stream = OpenRequiredStream(UBlockZipResource);
        var hashBytes = SHA256.HashData(stream);
        var stamp = Convert.ToHexString(hashBytes);
        if (stream.CanSeek)
        {
            stream.Position = 0;
            return ExtensionArchiveExtractor.EnsureExtracted(stream, stamp, targetDirectory);
        }

        using var seekStream = OpenRequiredStream(UBlockZipResource);
        return ExtensionArchiveExtractor.EnsureExtracted(seekStream, stamp, targetDirectory);
    }

    private static void WriteResourceFileIfChanged(string resourceName, string destinationPath)
    {
        using var stream = OpenRequiredStream(resourceName);
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        var desiredBytes = ms.ToArray();

        if (File.Exists(destinationPath))
        {
            try
            {
                var existingBytes = File.ReadAllBytes(destinationPath);
                if (existingBytes.AsSpan().SequenceEqual(desiredBytes))
                {
                    return;
                }
            }
            catch
            {
                // Rewrite on read error.
            }
        }

        var tempPath = $"{destinationPath}.{Guid.NewGuid():N}.tmp";
        File.WriteAllBytes(tempPath, desiredBytes);
        File.Move(tempPath, destinationPath, overwrite: true);
    }
}
