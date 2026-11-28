using System.IO.Compression;
using YouDeck.Core.Extensions;

namespace YouDeck.Core.Tests;

public sealed class ExtensionArchiveExtractorTests : IDisposable
{
    private readonly string _tempDir;

    public ExtensionArchiveExtractorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "YouDeckExtExtractTests_" + Guid.NewGuid().ToString("N"));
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
    public void EnsureExtracted_ExtractsValidZip_SkipsSecondCall_AndReExtractsWhenArchiveChanges()
    {
        var zipPath = Path.Combine(_tempDir, "ext.zip");
        var targetDir = Path.Combine(_tempDir, "unpacked");

        CreateZip(zipPath, new Dictionary<string, string>
        {
            ["manifest.json"] = """{ "manifest_version": 3, "name": "TestExt", "version": "1.0" }""",
            ["rulesets/main.json"] = "[1, 2, 3]"
        });

        var first = ExtensionArchiveExtractor.EnsureExtracted(zipPath, targetDir);
        Assert.True(first.ExtractedFresh);
        Assert.Equal(targetDir, first.DirectoryPath);
        Assert.True(File.Exists(Path.Combine(targetDir, "manifest.json")));
        Assert.Equal("[1, 2, 3]", File.ReadAllText(Path.Combine(targetDir, "rulesets", "main.json")));

        var second = ExtensionArchiveExtractor.EnsureExtracted(zipPath, targetDir);
        Assert.False(second.ExtractedFresh);
        Assert.Equal(targetDir, second.DirectoryPath);

        CreateZip(zipPath, new Dictionary<string, string>
        {
            ["manifest.json"] = """{ "manifest_version": 3, "name": "TestExt", "version": "2.0.0" }""",
            ["rulesets/main.json"] = "[4, 5, 6]"
        });
        File.SetLastWriteTimeUtc(zipPath, DateTime.UtcNow.AddSeconds(10));

        var third = ExtensionArchiveExtractor.EnsureExtracted(zipPath, targetDir);
        Assert.True(third.ExtractedFresh);
        Assert.Equal(targetDir, third.DirectoryPath);
        Assert.Equal("[4, 5, 6]", File.ReadAllText(Path.Combine(targetDir, "rulesets", "main.json")));
    }

    [Fact]
    public void EnsureExtracted_RejectsZipSlipTraversalEntry()
    {
        var zipPath = Path.Combine(_tempDir, "malicious.zip");
        var targetDir = Path.Combine(_tempDir, "unpacked-evil");

        using (var fs = File.Create(zipPath))
        using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("../evil.txt");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("pwned");
        }

        Assert.Throws<InvalidDataException>(() => ExtensionArchiveExtractor.EnsureExtracted(zipPath, targetDir));
        Assert.False(File.Exists(Path.Combine(_tempDir, "evil.txt")));
        Assert.False(Directory.Exists(targetDir));
    }

    [Fact]
    public void EnsureExtracted_FromStream_ExtractsValidZip_AndSkipsWhenStampMatches()
    {
        var zipPath = Path.Combine(_tempDir, "embedded.zip");
        var targetDir = Path.Combine(_tempDir, "unpacked-stream");
        CreateZip(zipPath, new Dictionary<string, string>
        {
            ["manifest.json"] = """{ "manifest_version": 3, "name": "StreamExt", "version": "1.0" }""",
            ["rules/set.json"] = "[7, 8]"
        });

        using (var fs = File.OpenRead(zipPath))
        {
            var first = ExtensionArchiveExtractor.EnsureExtracted(fs, "SHA256_A", targetDir);
            Assert.True(first.ExtractedFresh);
            Assert.Equal("[7, 8]", File.ReadAllText(Path.Combine(targetDir, "rules", "set.json")));
        }

        using (var fs2 = File.OpenRead(zipPath))
        {
            var second = ExtensionArchiveExtractor.EnsureExtracted(fs2, "SHA256_A", targetDir);
            Assert.False(second.ExtractedFresh);
        }

        using (var fs3 = File.OpenRead(zipPath))
        {
            var third = ExtensionArchiveExtractor.EnsureExtracted(fs3, "SHA256_B", targetDir);
            Assert.True(third.ExtractedFresh);
        }
    }

    private static void CreateZip(string zipPath, IReadOnlyDictionary<string, string> files)
    {
        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
        }

        using var fs = File.Create(zipPath);
        using var archive = new ZipArchive(fs, ZipArchiveMode.Create);
        foreach (var (name, content) in files)
        {
            var entry = archive.CreateEntry(name);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }
    }
}
