using System.Text.RegularExpressions;

namespace YouDeck.Core.Settings;

public enum RailPosition
{
    Left = 0,
    Right = 1,
    Hidden = 2
}

public enum DrawerDockSide
{
    Right = 0,
    Left = 1
}

public enum TitleBarDensity
{
    Slim = 0,
    Normal = 1,
    Spacious = 2
}

/// <summary>
/// Full desktop shell and YouTube/YT Music page customization settings (themes, colors, fonts, layout).
/// </summary>
public sealed class AppearanceSettings
{
    public string ThemePresetId { get; set; } = "obsidian";
    public bool UseCustomColors { get; set; }
    public string AccentColorHex { get; set; } = "#E62E2D";
    public string ChromeColorHex { get; set; } = "#121212";
    public string CanvasColorHex { get; set; } = "#0F0F0F";
    public string TextColorHex { get; set; } = "#EDEDED";
    public bool SyncPageColors { get; set; } = true;

    public string UiFontFamily { get; set; } = "Segoe UI";
    public int UiFontScalePercent { get; set; } = 100;
    public string PageFontFamily { get; set; } = string.Empty;
    public int PageFontScalePercent { get; set; } = 100;

    public RailPosition RailPosition { get; set; } = RailPosition.Left;
    public bool RailExpanded { get; set; }
    public DrawerDockSide DrawerSide { get; set; } = DrawerDockSide.Right;
    public int DrawerWidth { get; set; } = 368;
    public TitleBarDensity TitleBarDensity { get; set; } = TitleBarDensity.Normal;
    public bool ShowStatusPills { get; set; } = true;

    public int HomeGridColumns { get; set; }
    public int ThumbnailRadiusPx { get; set; } = -1;
    public int PlayerRadiusPx { get; set; } = -1;
    public bool CompactWatchLayout { get; set; }

    public AppearanceSettings Clone() => new()
    {
        ThemePresetId = ThemePresetId,
        UseCustomColors = UseCustomColors,
        AccentColorHex = AccentColorHex,
        ChromeColorHex = ChromeColorHex,
        CanvasColorHex = CanvasColorHex,
        TextColorHex = TextColorHex,
        SyncPageColors = SyncPageColors,
        UiFontFamily = UiFontFamily,
        UiFontScalePercent = UiFontScalePercent,
        PageFontFamily = PageFontFamily,
        PageFontScalePercent = PageFontScalePercent,
        RailPosition = RailPosition,
        RailExpanded = RailExpanded,
        DrawerSide = DrawerSide,
        DrawerWidth = DrawerWidth,
        TitleBarDensity = TitleBarDensity,
        ShowStatusPills = ShowStatusPills,
        HomeGridColumns = HomeGridColumns,
        ThumbnailRadiusPx = ThumbnailRadiusPx,
        PlayerRadiusPx = PlayerRadiusPx,
        CompactWatchLayout = CompactWatchLayout
    };
}

/// <summary>
/// Named theme color palette shared by the native WinForms shell and injected page CSS.
/// </summary>
public sealed record ThemePresetDefinition(
    string Id,
    string Label,
    bool IsLight,
    string AccentHex,
    string ChromeHex,
    string CanvasHex,
    string DrawerHex,
    string SurfaceHex,
    string TextHex);

/// <summary>
/// Built-in curated theme catalog and hex color math helpers.
/// </summary>
public static partial class ThemePresets
{
    public static IReadOnlyList<ThemePresetDefinition> All { get; } =
    [
        new("obsidian", "Obsidian", false, "#E62E2D", "#121212", "#0F0F0F", "#161616", "#1C1C1C", "#EDEDED"),
        new("oled", "OLED Black", false, "#FF2E43", "#050506", "#000000", "#0A0A0C", "#121215", "#F2F2F4"),
        new("nord", "Nord Frost", false, "#88C0D0", "#242B38", "#1E2430", "#293140", "#323C4E", "#ECEFF4"),
        new("midnight", "Midnight", false, "#6366F1", "#141926", "#0F131D", "#181E2E", "#20283D", "#E8ECF6"),
        new("tokyo", "Tokyo", false, "#F7768E", "#171923", "#13141C", "#1B1E2B", "#232738", "#E6EAF5"),
        new("emerald", "Emerald", false, "#10B981", "#101915", "#0C1310", "#14201B", "#1B2B24", "#EAF4EF"),
        new("espresso", "Espresso", false, "#F59E0B", "#1A1512", "#14100E", "#201A16", "#2A221D", "#F3ECE6"),
        new("daylight", "Daylight", true, "#D92B2A", "#FFFFFF", "#F4F5F7", "#F9FAFB", "#ECEEF2", "#18181C")
    ];

    public static ThemePresetDefinition GetById(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            foreach (var preset in All)
            {
                if (string.Equals(preset.Id, id.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return preset;
                }
            }
        }
        return All[0];
    }

    public static string NormalizeHex(string? hex, string fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return fallback;
        }

        var trimmed = hex.Trim();
        return HexColorRegex().IsMatch(trimmed)
            ? trimmed.ToUpperInvariant()
            : fallback;
    }

    public static ThemePresetDefinition ResolvePalette(AppearanceSettings? settings)
    {
        var basePreset = GetById(settings?.ThemePresetId);
        if (settings is null || !settings.UseCustomColors)
        {
            return basePreset;
        }

        var accent = NormalizeHex(settings.AccentColorHex, basePreset.AccentHex);
        var chrome = NormalizeHex(settings.ChromeColorHex, basePreset.ChromeHex);
        var canvas = NormalizeHex(settings.CanvasColorHex, basePreset.CanvasHex);
        var text = NormalizeHex(settings.TextColorHex, basePreset.TextHex);

        var isLight = ComputeRelativeLuminance(canvas) >= 0.45;
        var drawer = BlendHex(chrome, text, isLight ? 0.03 : 0.04);
        var surface = BlendHex(chrome, text, isLight ? 0.07 : 0.08);

        return new ThemePresetDefinition(
            basePreset.Id,
            "Custom",
            isLight,
            accent,
            chrome,
            canvas,
            drawer,
            surface,
            text);
    }

    public static (int R, int G, int B) ParseHexRgb(string hex)
    {
        var clean = hex.TrimStart('#');
        return (
            Convert.ToInt32(clean[..2], 16),
            Convert.ToInt32(clean.Substring(2, 2), 16),
            Convert.ToInt32(clean.Substring(4, 2), 16));
    }

    public static string FormatRgbHex(int r, int g, int b) =>
        $"#{Math.Clamp(r, 0, 255):X2}{Math.Clamp(g, 0, 255):X2}{Math.Clamp(b, 0, 255):X2}";

    public static string BlendHex(string hexA, string hexB, double t)
    {
        var clamped = Math.Clamp(t, 0.0, 1.0);
        var (ar, ag, ab) = ParseHexRgb(hexA);
        var (br, bg, bb) = ParseHexRgb(hexB);
        var r = (int)Math.Round(ar + (br - ar) * clamped);
        var g = (int)Math.Round(ag + (bg - ag) * clamped);
        var b = (int)Math.Round(ab + (bb - ab) * clamped);
        return FormatRgbHex(r, g, b);
    }

    private static double ComputeRelativeLuminance(string hex)
    {
        var (r, g, b) = ParseHexRgb(hex);
        return (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255.0;
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColorRegex();
}
