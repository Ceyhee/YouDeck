using System.Text.Json;

namespace YouDeck.Core.Extensions;

public sealed record DiscoveredExtension(string Name, string DirectoryPath, bool IsBuiltIn);

/// <summary>
/// Discovers bundled Manifest V3 adblock extensions (including unpacked archives) and custom unpacked MV3 extensions.
/// </summary>
public static class ExtensionDiscovery
{
    public static IReadOnlyList<DiscoveredExtension> Discover(
        string baseDirectory,
        string? additionalBuiltInDirectory = null,
        string? builtInAdblockDirectory = null,
        string? customExtensionsDirectory = null)
    {
        var results = new List<DiscoveredExtension>();

        var builtInDir = !string.IsNullOrWhiteSpace(builtInAdblockDirectory)
            ? builtInAdblockDirectory
            : Path.Combine(baseDirectory, "extensions", "yt-adblock");
        if (TryReadManifestName(builtInDir, out var builtInName))
        {
            results.Add(new DiscoveredExtension(builtInName, builtInDir, IsBuiltIn: true));
        }

        var extraBuiltInDir = !string.IsNullOrWhiteSpace(additionalBuiltInDirectory)
            ? additionalBuiltInDirectory
            : Path.Combine(baseDirectory, "extensions", "ublock-origin-lite");
        if (!string.Equals(Path.GetFullPath(extraBuiltInDir), Path.GetFullPath(builtInDir), StringComparison.OrdinalIgnoreCase) &&
            TryReadManifestName(extraBuiltInDir, out var extraBuiltInName))
        {
            results.Add(new DiscoveredExtension(extraBuiltInName, extraBuiltInDir, IsBuiltIn: true));
        }

        var customRoot = !string.IsNullOrWhiteSpace(customExtensionsDirectory)
            ? customExtensionsDirectory
            : Path.Combine(baseDirectory, "extensions", "custom");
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

            var defaultLocale = root.TryGetProperty("default_locale", out var localeProp) &&
                                localeProp.ValueKind == JsonValueKind.String
                ? localeProp.GetString()
                : null;

            if (root.TryGetProperty("name", out var nameProp) &&
                nameProp.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(nameProp.GetString()))
            {
                var rawName = nameProp.GetString()!;
                if (rawName.StartsWith("__MSG_", StringComparison.Ordinal) &&
                    rawName.EndsWith("__", StringComparison.Ordinal) &&
                    rawName.Length > 8)
                {
                    var key = rawName[6..^2];
                    name = ResolveLocalizedMessage(extensionDir, defaultLocale, key)
                        ?? Path.GetFileName(extensionDir);
                }
                else
                {
                    name = rawName;
                }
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

    private static string? ResolveLocalizedMessage(string extensionDir, string? defaultLocale, string key)
    {
        var localesToTry = new List<string>(2);
        if (!string.IsNullOrWhiteSpace(defaultLocale))
        {
            localesToTry.Add(defaultLocale.Trim());
        }
        if (!localesToTry.Any(static l => string.Equals(l, "en", StringComparison.OrdinalIgnoreCase)))
        {
            localesToTry.Add("en");
        }

        foreach (var locale in localesToTry)
        {
            var messagesPath = Path.Combine(extensionDir, "_locales", locale, "messages.json");
            if (!File.Exists(messagesPath))
            {
                continue;
            }

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(messagesPath));
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    if (string.Equals(prop.Name, key, StringComparison.OrdinalIgnoreCase) &&
                        prop.Value.ValueKind == JsonValueKind.Object &&
                        prop.Value.TryGetProperty("message", out var msgProp) &&
                        msgProp.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrWhiteSpace(msgProp.GetString()))
                    {
                        return msgProp.GetString()!.Trim();
                    }
                }
            }
            catch
            {
                // Ignore malformed locale file and continue fallback.
            }
        }

        return null;
    }
}
