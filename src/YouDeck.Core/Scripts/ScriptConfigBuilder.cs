using System.Text;
using System.Text.Json;
using YouDeck.Core.Settings;

namespace YouDeck.Core.Scripts;

/// <summary>
/// Builds runtime JS configuration JSON and combined document-start injection script for WebView2.
/// </summary>
public static class ScriptConfigBuilder
{
    public static object BuildAppearancePayload(AppearanceSettings? appearanceSettings)
    {
        var ap = appearanceSettings ?? new AppearanceSettings();
        var pal = ThemePresets.ResolvePalette(ap);
        return new
        {
            presetId = pal.Id,
            isLight = pal.IsLight,
            useCustomColors = ap.UseCustomColors,
            syncPageColors = ap.SyncPageColors,
            accentHex = pal.AccentHex,
            chromeHex = pal.ChromeHex,
            canvasHex = pal.CanvasHex,
            surfaceHex = pal.SurfaceHex,
            textHex = pal.TextHex,
            pageFontFamily = ap.PageFontFamily ?? string.Empty,
            pageFontScalePercent = Math.Clamp(ap.PageFontScalePercent, 85, 130),
            homeGridColumns = ap.HomeGridColumns is >= 3 and <= 6 ? ap.HomeGridColumns : 0,
            thumbnailRadiusPx = Math.Clamp(ap.ThumbnailRadiusPx, -1, 20),
            playerRadiusPx = Math.Clamp(ap.PlayerRadiusPx, -1, 20),
            compactWatchLayout = ap.CompactWatchLayout
        };
    }

    public static object BuildAudioEqPayload(AudioEqSettings? eqSettings)
    {
        var eq = eqSettings ?? new AudioEqSettings();
        var bands = new int[10];
        if (eq.BandsDb is { Length: > 0 } raw)
        {
            for (var i = 0; i < Math.Min(10, raw.Length); i++)
            {
                bands[i] = Math.Clamp(raw[i], -12, 12);
            }
        }

        return new
        {
            enabled = eq.Enabled,
            compressorEnabled = eq.CompressorEnabled,
            bandsDb = bands
        };
    }

    public static object BuildMusicPayload(MusicSettings? musicSettings)
    {
        var ms = musicSettings ?? new MusicSettings();
        return new
        {
            autoConfirmStillListening = ms.AutoConfirmStillListening,
            audioOnlyMode = ms.AudioOnlyMode,
            ambientCoverGlow = ms.AmbientCoverGlow,
            skipDislikedTracks = ms.SkipDislikedTracks,
            enhancedLyricsStyle = ms.EnhancedLyricsStyle,
            syncedLyricsEnabled = ms.SyncedLyricsEnabled
        };
    }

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
            },
            appearance = BuildAppearancePayload(settings.Appearance),
            audioEq = BuildAudioEqPayload(settings.AudioEq),
            music = BuildMusicPayload(settings.Music)
        };

        return JsonSerializer.Serialize(payload);
    }

    public static string BuildDocumentStartScript(AppSettings settings, string coreJs, string injectJs)
    {
        var sb = new StringBuilder(coreJs.Length + injectJs.Length + 512);
        sb.Append("window.__YOUDECK_CONFIG__ = ");
        sb.Append(BuildConfigJson(settings));
        sb.AppendLine(";");
        sb.AppendLine(coreJs);
        sb.AppendLine(injectJs);
        return sb.ToString();
    }
}
