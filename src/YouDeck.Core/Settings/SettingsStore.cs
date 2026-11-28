using System.Text.Json;

namespace YouDeck.Core.Settings;

/// <summary>
/// Loads, atomically saves, migrates v1 settings, and validates window bounds.
/// </summary>
public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static AppSettings Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(filePath);
            var parsed = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (parsed is null)
            {
                BackupCorruptFile(filePath);
                return new AppSettings();
            }

            NormalizeAndMigrate(json, parsed);
            return parsed;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            BackupCorruptFile(filePath);
            return new AppSettings();
        }
    }

    public static void Save(string filePath, AppSettings settings)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, filePath, overwrite: true);
    }

    public static WindowBounds ClampWindowBounds(
        WindowBounds saved,
        IReadOnlyList<RectBounds> screens,
        int minWidth = 800,
        int minHeight = 500)
    {
        var width = Math.Max(saved.Width, minWidth);
        var height = Math.Max(saved.Height, minHeight);

        if (screens.Count == 0)
        {
            return new WindowBounds(saved.X, saved.Y, width, height, saved.IsMaximized);
        }

        var titleBarStripHeight = Math.Min(40, height);
        foreach (var screen in screens)
        {
            if (saved.Y < screen.Top - 8)
            {
                continue;
            }

            var intersectW = Math.Min(saved.X + width, screen.Left + screen.Width) - Math.Max(saved.X, screen.Left);
            var intersectTitleH = Math.Min(saved.Y + titleBarStripHeight, screen.Top + screen.Height) - Math.Max(saved.Y, screen.Top);

            if (intersectW >= 100 && intersectTitleH >= 24)
            {
                var clampedWidth = Math.Min(width, screen.Width);
                var clampedHeight = Math.Min(height, screen.Height);
                var clampedX = Math.Clamp(saved.X, screen.Left, screen.Left + screen.Width - clampedWidth);
                var clampedY = Math.Clamp(saved.Y, screen.Top, screen.Top + screen.Height - clampedHeight);
                return new WindowBounds(clampedX, clampedY, clampedWidth, clampedHeight, saved.IsMaximized);
            }
        }

        var primary = screens[0];
        var fallbackWidth = Math.Min(width, primary.Width);
        var fallbackHeight = Math.Min(height, primary.Height);
        var centeredX = primary.Left + (primary.Width - fallbackWidth) / 2;
        var centeredY = primary.Top + (primary.Height - fallbackHeight) / 2;

        return new WindowBounds(centeredX, centeredY, fallbackWidth, fallbackHeight, saved.IsMaximized);
    }

    private static void NormalizeAndMigrate(string rawJson, AppSettings settings)
    {
        settings.VideoFilters ??= new VideoFilterSettings();
        settings.ContentFilters ??= new ContentFilterSettings();
        settings.SponsorBlock ??= new SponsorBlockSettings();
        settings.Appearance ??= new AppearanceSettings();
        settings.AudioEq ??= new AudioEqSettings();
        settings.Music ??= new MusicSettings();
        settings.ContentFilters.BlockedTerms ??= [];
        settings.ContentFilters.CustomCss ??= string.Empty;

        using var doc = JsonDocument.Parse(rawJson);
        var root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Object)
        {
            if (!HasPropertyIgnoreCase(root, "ContentFilters"))
            {
                if (TryGetBoolIgnoreCase(root, "HideShorts", out var hideShorts))
                {
                    settings.ContentFilters.HideShorts = hideShorts;
                }
                if (TryGetBoolIgnoreCase(root, "FocusMode", out var focusMode))
                {
                    settings.ContentFilters.FocusMode = focusMode;
                }
            }

            if (!HasPropertyIgnoreCase(root, "SponsorBlock") &&
                TryGetBoolIgnoreCase(root, "SponsorBlockEnabled", out var sbEnabled))
            {
                settings.SponsorBlock.Enabled = sbEnabled;
            }

            var hasV31Migration = TryGetInt32IgnoreCase(root, "SettingsVersion", out var ver) &&
                                  ver >= AppSettings.CurrentSettingsVersion;
            if (!hasV31Migration)
            {
                settings.HideYouTubeMiniGuide = false;
            }
            settings.SettingsVersion = AppSettings.CurrentSettingsVersion;
        }

        settings.VolumeBoostPercent = Math.Clamp(settings.VolumeBoostPercent, 100, 300);
        settings.DefaultPlaybackSpeed = Math.Clamp(settings.DefaultPlaybackSpeed, 0.25, 4.0);
        settings.VideoFilters.Sharpen = Math.Clamp(settings.VideoFilters.Sharpen, 0, 100);
        settings.VideoFilters.Brightness = Math.Clamp(settings.VideoFilters.Brightness, 50, 150);
        settings.VideoFilters.Contrast = Math.Clamp(settings.VideoFilters.Contrast, 50, 160);
        settings.VideoFilters.Saturation = Math.Clamp(settings.VideoFilters.Saturation, 0, 200);
        settings.VideoFilters.Gamma = Math.Clamp(settings.VideoFilters.Gamma, 60, 160);
        settings.VideoFilters.Warmth = Math.Clamp(settings.VideoFilters.Warmth, 0, 60);
        settings.VideoFilters.Hue = Math.Clamp(settings.VideoFilters.Hue, -180, 180);
        settings.VideoFilters.Grayscale = Math.Clamp(settings.VideoFilters.Grayscale, 0, 100);

        var ap = settings.Appearance;
        var basePreset = ThemePresets.GetById(ap.ThemePresetId);
        ap.ThemePresetId = basePreset.Id;
        ap.AccentColorHex = ThemePresets.NormalizeHex(ap.AccentColorHex, basePreset.AccentHex);
        ap.ChromeColorHex = ThemePresets.NormalizeHex(ap.ChromeColorHex, basePreset.ChromeHex);
        ap.CanvasColorHex = ThemePresets.NormalizeHex(ap.CanvasColorHex, basePreset.CanvasHex);
        ap.TextColorHex = ThemePresets.NormalizeHex(ap.TextColorHex, basePreset.TextHex);
        ap.UiFontFamily = string.IsNullOrWhiteSpace(ap.UiFontFamily) ? "Segoe UI" : ap.UiFontFamily.Trim();
        ap.UiFontScalePercent = Math.Clamp(ap.UiFontScalePercent, 85, 130);
        ap.PageFontFamily = ap.PageFontFamily?.Trim() ?? string.Empty;
        ap.PageFontScalePercent = Math.Clamp(ap.PageFontScalePercent, 85, 130);
        ap.DrawerWidth = Math.Clamp(ap.DrawerWidth, 340, 440);
        ap.HomeGridColumns = ap.HomeGridColumns is >= 3 and <= 6 ? ap.HomeGridColumns : 0;
        ap.ThumbnailRadiusPx = Math.Clamp(ap.ThumbnailRadiusPx, -1, 20);
        ap.PlayerRadiusPx = Math.Clamp(ap.PlayerRadiusPx, -1, 20);

        var bands = new int[10];
        if (settings.AudioEq.BandsDb is { Length: > 0 } rawBands)
        {
            var copyLen = Math.Min(10, rawBands.Length);
            for (var i = 0; i < copyLen; i++)
            {
                bands[i] = Math.Clamp(rawBands[i], -12, 12);
            }
        }
        settings.AudioEq.BandsDb = bands;
        settings.AudioEq.ActivePreset = string.IsNullOrWhiteSpace(settings.AudioEq.ActivePreset)
            ? "flat"
            : settings.AudioEq.ActivePreset.Trim();
    }

    private static bool HasPropertyIgnoreCase(JsonElement obj, string name)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static bool TryGetBoolIgnoreCase(JsonElement obj, string name, out bool value)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase) &&
                (prop.Value.ValueKind is JsonValueKind.True or JsonValueKind.False))
            {
                value = prop.Value.GetBoolean();
                return true;
            }
        }
        value = false;
        return false;
    }

    private static bool TryGetInt32IgnoreCase(JsonElement obj, string name, out int value)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase) &&
                prop.Value.ValueKind == JsonValueKind.Number &&
                prop.Value.TryGetInt32(out var parsed))
            {
                value = parsed;
                return true;
            }
        }
        value = 0;
        return false;
    }

    private static void BackupCorruptFile(string filePath)
    {
        try
        {
            File.Copy(filePath, filePath + ".corrupt", overwrite: true);
        }
        catch
        {
            // Best-effort backup; never crash on recovery.
        }
    }
}
