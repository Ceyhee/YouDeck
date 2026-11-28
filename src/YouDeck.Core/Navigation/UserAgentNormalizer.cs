using System.Text.Json;

namespace YouDeck.Core.Navigation;

public sealed record NormalizedUserAgent(
    string UserAgent,
    string CdpOverrideJson,
    string MajorVersion,
    string FullVersion);

/// <summary>
/// Builds a clean desktop Microsoft Edge User-Agent and CDP Emulation.setUserAgentOverride payload
/// without WebView2 markers that cause Google Sign-In rejections.
/// </summary>
public static class UserAgentNormalizer
{
    public static NormalizedUserAgent BuildFromRuntimeVersion(string? browserVersionString)
    {
        var (major, full) = ParseVersion(browserVersionString);
        var userAgent =
            $"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{major}.0.0.0 Safari/537.36 Edg/{major}.0.0.0";

        var payload = new
        {
            userAgent,
            acceptLanguage = "id-ID,id;q=0.9,en-US;q=0.8,en;q=0.7",
            platform = "Win32",
            userAgentMetadata = new
            {
                brands = new[]
                {
                    new { brand = "Chromium", version = major },
                    new { brand = "Microsoft Edge", version = major },
                    new { brand = "Not-A.Brand", version = "99" }
                },
                fullVersionList = new[]
                {
                    new { brand = "Chromium", version = full },
                    new { brand = "Microsoft Edge", version = full },
                    new { brand = "Not-A.Brand", version = "99.0.0.0" }
                },
                fullVersion = full,
                platform = "Windows",
                platformVersion = "15.0.0",
                architecture = "x86",
                model = "",
                mobile = false,
                bitness = "64",
                wow64 = false
            }
        };

        var cdpJson = JsonSerializer.Serialize(payload);
        return new NormalizedUserAgent(userAgent, cdpJson, major, full);
    }

    private static (string Major, string Full) ParseVersion(string? raw)
    {
        if (!string.IsNullOrWhiteSpace(raw))
        {
            var token = raw.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            var parts = token.Split('.');
            if (parts.Length == 4 &&
                parts.All(static p => int.TryParse(p, out var n) && n >= 0))
            {
                return (parts[0], $"{parts[0]}.{parts[1]}.{parts[2]}.{parts[3]}");
            }
        }

        return ("134", "134.0.0.0");
    }
}
