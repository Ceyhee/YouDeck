using System.Text.Json;
using YouDeck.Core;

namespace YouDeck.Services;

public sealed record UpdateCheckResult(
    bool Success,
    bool UpdateAvailable,
    string LatestTag,
    string ReleaseUrl,
    string Message);

/// <summary>
/// Checks GitHub Releases API for newer versions of YouDeck without blocking UI responsiveness.
/// </summary>
public static class UpdateCheckerService
{
    private static readonly HttpClient Http = CreateHttpClient();

    public static async Task<UpdateCheckResult> CheckLatestReleaseAsync(CancellationToken ct = default)
    {
        try
        {
            using var resp = await Http.GetAsync(AppMetadata.LatestReleaseApiUrl, ct);
            if (!resp.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(
                    Success: false,
                    UpdateAvailable: false,
                    LatestTag: AppMetadata.VersionTag,
                    ReleaseUrl: AppMetadata.ReleasesUrl,
                    Message: $"Gagal memeriksa pembaruan (HTTP {(int)resp.StatusCode}).");
            }

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var rawTag = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() : null;
            var latestTag = AppMetadata.NormalizeVersionTag(rawTag);
            var releaseUrl = root.TryGetProperty("html_url", out var urlProp) &&
                             !string.IsNullOrWhiteSpace(urlProp.GetString())
                ? urlProp.GetString()!
                : AppMetadata.ReleasesUrl;

            var hasUpdate = AppMetadata.IsNewerVersion(latestTag, AppMetadata.Version);
            var message = hasUpdate
                ? $"Tersedia pembaruan baru: {latestTag} (saat ini {AppMetadata.VersionTag})"
                : $"Sudah versi terbaru ({AppMetadata.VersionTag})";

            return new UpdateCheckResult(
                Success: true,
                UpdateAvailable: hasUpdate,
                LatestTag: latestTag,
                ReleaseUrl: releaseUrl,
                Message: message);
        }
        catch (OperationCanceledException)
        {
            return new UpdateCheckResult(
                Success: false,
                UpdateAvailable: false,
                LatestTag: AppMetadata.VersionTag,
                ReleaseUrl: AppMetadata.ReleasesUrl,
                Message: "Pemeriksaan pembaruan dibatalkan.");
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Update check failed: {ex.Message}");
            return new UpdateCheckResult(
                Success: false,
                UpdateAvailable: false,
                LatestTag: AppMetadata.VersionTag,
                ReleaseUrl: AppMetadata.ReleasesUrl,
                Message: "Tidak dapat terhubung ke GitHub Releases.");
        }
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"{AppMetadata.AppName}/{AppMetadata.Version}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }
}
