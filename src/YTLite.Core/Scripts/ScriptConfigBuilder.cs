using System.Text;
using System.Text.Json;
using YTLite.Core.Settings;

namespace YTLite.Core.Scripts;

/// <summary>
/// Builds runtime JS configuration JSON and combined document-start injection script for WebView2.
/// </summary>
public static class ScriptConfigBuilder
{
    public static string BuildConfigJson(AppSettings settings)
    {
        var vf = settings.VideoFilters ?? new VideoFilterSettings();
        var cf = settings.ContentFilters ?? new ContentFilterSettings();
        var sb = settings.SponsorBlock ?? new SponsorBlockSettings();

        var payload = new
        {
            adblockEnabled = settings.AdblockEnabled,
            codecMode = settings.EffectiveCodecModeString,
            forceH264 = settings.EffectiveForceH264,
            disableVisualBloat = settings.EffectiveDisableVisualBloat,
            preferredQuality = settings.PreferredQuality,
            volumeBoostPercent = settings.VolumeBoostPercent,
            defaultPlaybackSpeed = settings.DefaultPlaybackSpeed,
            autoTheaterMode = settings.AutoTheaterMode,
            hideYouTubeMiniGuide = settings.HideYouTubeMiniGuide,
            hideShorts = cf.HideShorts,
            focusMode = cf.FocusMode,
            sponsorBlockEnabled = sb.Enabled,
            sponsorBlockCategories = sb.GetActiveCategories(),
            videoFilters = new
            {
                enabled = vf.Enabled,
                sharpen = vf.Sharpen,
                brightness = vf.Brightness,
                contrast = vf.Contrast,
                saturation = vf.Saturation,
                gamma = vf.Gamma,
                warmth = vf.Warmth,
                hue = vf.Hue,
                grayscale = vf.Grayscale
            },
            contentFilters = new
            {
                hideShorts = cf.HideShorts,
                hideEndscreenCards = cf.HideEndscreenCards,
                hideMixes = cf.HideMixes,
                hideMerchAndJoin = cf.HideMerchAndJoin,
                hideComments = cf.HideComments,
                hideLiveChat = cf.HideLiveChat,
                focusMode = cf.FocusMode,
                returnYouTubeDislike = cf.ReturnYouTubeDislike,
                blockedTerms = cf.BlockedTerms
                    .Where(static t => !string.IsNullOrWhiteSpace(t))
                    .Select(static t => t.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
                customCss = cf.CustomCss ?? string.Empty
            }
        };

        return JsonSerializer.Serialize(payload);
    }

    public static string BuildDocumentStartScript(AppSettings settings, string coreJs, string injectJs)
    {
        var sb = new StringBuilder(coreJs.Length + injectJs.Length + 512);
        sb.Append("window.__YTLITE_CONFIG__ = ");
        sb.Append(BuildConfigJson(settings));
        sb.AppendLine(";");
        sb.AppendLine(coreJs);
        sb.AppendLine(injectJs);
        return sb.ToString();
    }
}
