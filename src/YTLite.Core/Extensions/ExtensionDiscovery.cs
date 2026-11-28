using System.Text.Json;

namespace YTLite.Core.Extensions;

public sealed record DiscoveredExtension(string Name, string DirectoryPath, bool IsBuiltIn);

/// <summary>
/// Discovers the bundled Manifest V3 adblock extension and any custom unpacked MV3 extensions.
/// </summary>
public static class ExtensionDiscovery
{
    public static IReadOnlyList<DiscoveredExtension> Discover(string baseDirectory)
    {
        var results = new List<DiscoveredExtension>();

        var builtInDir = Path.Combine(baseDirectory, "extensions", "yt-adblock");
        if (TryReadManifestName(builtInDir, out var builtInName))
        {
            results.Add(new DiscoveredExtension(builtInName, builtInDir, IsBuiltIn: true));
        }

        var customRoot = Path.Combine(baseDirectory, "extensions", "custom");
        if (Directory.Exists(customRoot))
        {
            foreach (var dir in Directory.GetDirectories(customRoot).OrderBy(static d => d, StringComparer.OrdinalIgnoreCase))
            {
                if (TryReadManifestName(dir, out var customName))
                {
                    results.Add(new DiscoveredExtension(customName, dir, IsBuiltIn: false));
                }
            }
        }

        return results;
    }

    private static bool TryReadManifestName(string extensionDir, out string name)
    {
        name = string.Empty;
        var manifestPath = Path.Combine(extensionDir, "manifest.json");
        if (!File.Exists(manifestPath))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var root = doc.RootElement;
            if (!root.TryGetProperty("manifest_version", out var versionProp) ||
                versionProp.ValueKind != JsonValueKind.Number ||
                versionProp.GetInt32() != 3)
            {
                return false;
            }

            if (root.TryGetProperty("name", out var nameProp) &&
                nameProp.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(nameProp.GetString()))
            {
                name = nameProp.GetString()!;
            }
            else
            {
                name = Path.GetFileName(extensionDir);
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
