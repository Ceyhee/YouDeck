using System.IO.Compression;

namespace YTLite.Core.Extensions;

/// <summary>
/// Result of ensuring an unpacked directory exists for a bundled browser extension zip archive.
/// </summary>
public readonly record struct ExtractionResult(string? DirectoryPath, bool ExtractedFresh);

/// <summary>
/// Extracts bundled MV3 extension archives into a persistent unpacked folder once per archive stamp
/// with zip-slip traversal protection.
/// </summary>
public static class ExtensionArchiveExtractor
{
    private const string StampFileName = ".ytlite-archive-stamp";

    public static ExtractionResult EnsureExtracted(string zipPath, string targetDirectory)
    {
        if (string.IsNullOrWhiteSpace(targetDirectory))
        {
            throw new ArgumentException("Target directory cannot be empty.", nameof(targetDirectory));
        }

        if (!File.Exists(zipPath))
        {
            return File.Exists(Path.Combine(targetDirectory, "manifest.json"))
                ? new ExtractionResult(targetDirectory, ExtractedFresh: false)
                : new ExtractionResult(null, ExtractedFresh: false);
        }

        var zipInfo = new FileInfo(zipPath);
        var stamp = $"{zipInfo.Length}:{zipInfo.LastWriteTimeUtc.Ticks}";
        var manifestPath = Path.Combine(targetDirectory, "manifest.json");
        var stampPath = Path.Combine(targetDirectory, StampFileName);

        if (File.Exists(manifestPath) && File.Exists(stampPath))
        {
            try
            {
                var existingStamp = File.ReadAllText(stampPath).Trim();
                if (string.Equals(existingStamp, stamp, StringComparison.Ordinal))
                {
                    return new ExtractionResult(targetDirectory, ExtractedFresh: false);
                }
            }
            catch
            {
                // Fall through to clean re-extraction.
            }
        }

        var normalizedTarget = Path.GetFullPath(targetDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var parentDir = Path.GetDirectoryName(normalizedTarget);
        if (!string.IsNullOrEmpty(parentDir))
        {
            Directory.CreateDirectory(parentDir);
        }

        var tempDir = $"{normalizedTarget}.tmp.{Guid.NewGuid():N}";
        Directory.CreateDirectory(tempDir);

        try
        {
            var tempRoot = Path.GetFullPath(tempDir);
            if (!tempRoot.EndsWith(Path.DirectorySeparatorChar))
            {
                tempRoot += Path.DirectorySeparatorChar;
            }

            using (var archive = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.FullName) ||
                        entry.FullName.EndsWith('/') ||
                        entry.FullName.EndsWith('\\'))
                    {
                        continue;
                    }

                    var destinationPath = Path.GetFullPath(Path.Combine(tempRoot, entry.FullName));
                    if (!destinationPath.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException($"Zip entry attempts path traversal: {entry.FullName}");
                    }

                    var entryParent = Path.GetDirectoryName(destinationPath);
                    if (!string.IsNullOrEmpty(entryParent))
                    {
                        Directory.CreateDirectory(entryParent);
                    }

                    using var source = entry.Open();
                    using var dest = File.Create(destinationPath);
                    source.CopyTo(dest);
                }
            }

            File.WriteAllText(Path.Combine(tempDir, StampFileName), stamp);

            if (Directory.Exists(normalizedTarget))
            {
                Directory.Delete(normalizedTarget, recursive: true);
            }
            Directory.Move(tempDir, normalizedTarget);

            return new ExtractionResult(targetDirectory, ExtractedFresh: true);
        }
        catch
        {
            TryDeleteDirectory(tempDir);
            throw;
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup.
        }
    }
}
