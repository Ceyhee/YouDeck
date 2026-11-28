namespace YouDeck.Core;

/// <summary>
/// Centralized application identity, semantic version comparison, and GitHub release metadata.
/// </summary>
public static class AppMetadata
{
    public const string AppName = "YouDeck";
    public const string Version = "3.2.0";
    public const string VersionTag = "v" + Version;
    public const string AuthorName = "Ceyhee";
    public const string AuthorGitHubUrl = "https://github.com/Ceyhee";
    public const string RepositoryOwner = "Ceyhee";
    public const string RepositoryName = "YouDeck";
    public const string RepositoryUrl = "https://github.com/Ceyhee/YouDeck";
    public const string ReleasesUrl = "https://github.com/Ceyhee/YouDeck/releases";
    public const string LatestReleaseApiUrl = "https://api.github.com/repos/Ceyhee/YouDeck/releases/latest";
    public const string LicenseName = "MIT License";
    public const string BuildTarget = "Windows x64 Standalone (ReadyToRun)";
    public const string TechStack = ".NET 10 WinForms • Edge WebView2 • uBlock Origin Lite";

    public static string NormalizeVersionTag(string? rawTag)
    {
        if (string.IsNullOrWhiteSpace(rawTag))
        {
            return VersionTag;
        }

        var trimmed = rawTag.Trim().TrimStart('v', 'V');
        return string.IsNullOrWhiteSpace(trimmed) ? VersionTag : $"v{trimmed}";
    }

    public static bool IsNewerVersion(string? latestTag, string currentVersion)
    {
        if (!TryParseNumericVersion(latestTag, out var latest) ||
            !TryParseNumericVersion(currentVersion, out var current))
        {
            return false;
        }

        return latest > current;
    }

    public static string BuildDiagnosticSummary() =>
        $"{AppName} {VersionTag} ({BuildTarget}) • Author: {AuthorName} • {RepositoryUrl}";

    private static bool TryParseNumericVersion(string? raw, out System.Version version)
    {
        version = new System.Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var clean = raw.Trim().TrimStart('v', 'V');
        var suffixIdx = clean.IndexOfAny(['-', '+']);
        if (suffixIdx >= 0)
        {
            clean = clean[..suffixIdx];
        }

        if (!System.Version.TryParse(clean, out var parsed) || parsed is null)
        {
            return false;
        }

        version = new System.Version(
            Math.Max(0, parsed.Major),
            Math.Max(0, parsed.Minor),
            Math.Max(0, parsed.Build));
        return true;
    }
}
