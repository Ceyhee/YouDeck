using System.Drawing.Drawing2D;
using YouDeck.Core.Settings;

namespace YouDeck.UI;

/// <summary>
/// Live reactive palette, typography, and geometry tokens for YouDeck's desktop shell.
/// </summary>
public static class Theme
{
    private static readonly string MonoFontFamily = ResolveMonoFontFamily();

    public static bool IsLightTheme { get; private set; }
    public static string UiFontFamily { get; private set; } = "Segoe UI";
    public static float UiFontScale { get; private set; } = 1.0f;

    public static Color CanvasBg { get; private set; } = Color.FromArgb(15, 15, 15);
    public static Color ChromeBg { get; private set; } = Color.FromArgb(18, 18, 18);
    public static Color DrawerBg { get; private set; } = Color.FromArgb(22, 22, 22);
    public static Color SurfaceBg { get; private set; } = Color.FromArgb(28, 28, 28);
    public static Color ControlBg { get; private set; } = Color.FromArgb(30, 30, 30);
    public static Color ControlHoverBg { get; private set; } = Color.FromArgb(40, 40, 40);
    public static Color ControlActiveBg { get; private set; } = Color.FromArgb(46, 46, 50);
    public static Color BorderHairline { get; private set; } = Color.FromArgb(37, 37, 37);
    public static Color BorderSubtle { get; private set; } = Color.FromArgb(50, 50, 54);
    public static Color TrackBg { get; private set; } = Color.FromArgb(44, 44, 48);
    public static Color TrackHoverBg { get; private set; } = Color.FromArgb(56, 56, 60);
    public static Color SegmentWellBg { get; private set; } = Color.FromArgb(20, 20, 22);
    public static Color PaletteBg { get; private set; } = Color.FromArgb(20, 20, 22);

    public static Color TextPrimary { get; private set; } = Color.FromArgb(237, 237, 237);
    public static Color TextSecondary { get; private set; } = Color.FromArgb(154, 154, 160);
    public static Color TextMuted { get; private set; } = Color.FromArgb(110, 110, 117);

    public static Color AccentRed { get; private set; } = Color.FromArgb(230, 46, 45);
    public static Color AccentRedHover { get; private set; } = Color.FromArgb(240, 68, 67);
    public static Color AccentGreen { get; private set; } = Color.FromArgb(48, 209, 88);
    public static Color AccentAmber { get; private set; } = Color.FromArgb(245, 166, 35);
    public static Color DangerHover { get; private set; } = Color.FromArgb(196, 43, 28);

    public static Color MenuBg { get; private set; } = Color.FromArgb(26, 26, 26);
    public static Color MenuHover { get; private set; } = Color.FromArgb(42, 42, 44);
    public static Color MenuBorder { get; private set; } = Color.FromArgb(46, 46, 48);

    public static void Apply(AppearanceSettings? settings)
    {
        var ap = settings ?? new AppearanceSettings();
        var pal = ThemePresets.ResolvePalette(ap);

        IsLightTheme = pal.IsLight;
        AccentRed = ColorFromHex(pal.AccentHex);
        ChromeBg = ColorFromHex(pal.ChromeHex);
        CanvasBg = ColorFromHex(pal.CanvasHex);
        DrawerBg = ColorFromHex(pal.DrawerHex);
        SurfaceBg = ColorFromHex(pal.SurfaceHex);
        TextPrimary = ColorFromHex(pal.TextHex);

        if (pal.IsLight)
        {
            AccentRedHover = Blend(AccentRed, Color.Black, 0.12);
            AccentGreen = Color.FromArgb(22, 163, 74);
            AccentAmber = Color.FromArgb(217, 119, 6);
            ControlBg = Blend(ChromeBg, TextPrimary, 0.05);
            ControlHoverBg = Blend(ChromeBg, TextPrimary, 0.10);
            ControlActiveBg = Blend(ChromeBg, TextPrimary, 0.16);
            BorderHairline = Blend(ChromeBg, TextPrimary, 0.12);
            BorderSubtle = Blend(ChromeBg, TextPrimary, 0.24);
            TrackBg = Blend(ChromeBg, TextPrimary, 0.20);
            TrackHoverBg = Blend(ChromeBg, TextPrimary, 0.28);
            SegmentWellBg = Blend(CanvasBg, ChromeBg, 0.45);
            PaletteBg = ChromeBg;
            TextSecondary = Blend(TextPrimary, CanvasBg, 0.36);
            TextMuted = Blend(TextPrimary, CanvasBg, 0.56);
            MenuBg = ChromeBg;
            MenuHover = ControlHoverBg;
            MenuBorder = BorderSubtle;
        }
        else
        {
            AccentRedHover = Blend(AccentRed, Color.White, 0.16);
            AccentGreen = Color.FromArgb(48, 209, 88);
            AccentAmber = Color.FromArgb(245, 166, 35);
            ControlBg = Blend(ChromeBg, TextPrimary, 0.08);
            ControlHoverBg = Blend(ChromeBg, TextPrimary, 0.14);
            ControlActiveBg = Blend(ChromeBg, TextPrimary, 0.19);
            BorderHairline = Blend(ChromeBg, TextPrimary, 0.10);
            BorderSubtle = Blend(ChromeBg, TextPrimary, 0.20);
            TrackBg = Blend(ChromeBg, TextPrimary, 0.16);
            TrackHoverBg = Blend(ChromeBg, TextPrimary, 0.24);
            SegmentWellBg = Blend(CanvasBg, ChromeBg, 0.60);
            PaletteBg = DrawerBg;
            TextSecondary = Blend(TextPrimary, CanvasBg, 0.35);
            TextMuted = Blend(TextPrimary, CanvasBg, 0.55);
            MenuBg = SurfaceBg;
            MenuHover = ControlHoverBg;
            MenuBorder = BorderSubtle;
        }

        UiFontFamily = ResolveUiFontFamily(ap.UiFontFamily);
        UiFontScale = Math.Clamp(ap.UiFontScalePercent, 85, 130) / 100f;
    }

    public static Color ColorFromHex(string hex)
    {
        var (r, g, b) = ThemePresets.ParseHexRgb(ThemePresets.NormalizeHex(hex, "#121212"));
        return Color.FromArgb(r, g, b);
    }

    public static Font UiFont(float pt, FontStyle style = FontStyle.Regular) =>
        new(UiFontFamily, Math.Max(6.5f, pt * UiFontScale), style);

    public static Font MonoFont(float pt, FontStyle style = FontStyle.Regular) =>
        new(MonoFontFamily, Math.Max(6.5f, pt * UiFontScale), style);

    public static IReadOnlyList<string> GetInstalledFontFamilies()
    {
        var preferred = new[]
        {
            "Segoe UI",
            "Segoe UI Variable Text",
            "Inter",
            "Roboto",
            "Calibri",
            "Arial",
            "Consolas",
            "Cascadia Mono"
        };

        try
        {
            var allNames = FontFamily.Families
                .Select(static f => f.Name)
                .Where(static n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var ordered = new List<string>(allNames.Count);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in preferred)
            {
                var match = allNames.FirstOrDefault(n => string.Equals(n, p, StringComparison.OrdinalIgnoreCase));
                if (match is not null && seen.Add(match))
                {
                    ordered.Add(match);
                }
            }

            foreach (var name in allNames.OrderBy(static n => n, StringComparer.OrdinalIgnoreCase))
            {
                if (seen.Add(name))
                {
                    ordered.Add(name);
                }
            }
            return ordered;
        }
        catch
        {
            return ["Segoe UI", "Consolas"];
        }
    }

    public static GraphicsPath CreateRoundedPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var r = Math.Max(0f, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f));
        if (r <= 0.1f)
        {
            path.AddRectangle(rect);
            return path;
        }

        var d = r * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static ToolStripProfessionalRenderer CreateMenuRenderer() => new DynamicMenuRenderer();

    private static Color Blend(Color a, Color b, double t)
    {
        var clamped = Math.Clamp(t, 0.0, 1.0);
        return Color.FromArgb(
            (int)Math.Round(a.R + (b.R - a.R) * clamped),
            (int)Math.Round(a.G + (b.G - a.G) * clamped),
            (int)Math.Round(a.B + (b.B - a.B) * clamped));
    }

    private static string ResolveUiFontFamily(string? candidate)
    {
        if (!string.IsNullOrWhiteSpace(candidate))
        {
            try
            {
                var match = FontFamily.Families.FirstOrDefault(f =>
                    string.Equals(f.Name, candidate.Trim(), StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    return match.Name;
                }
            }
            catch
            {
                // Fall back cleanly.
            }
        }
        return "Segoe UI";
    }

    private static string ResolveMonoFontFamily()
    {
        try
        {
            if (FontFamily.Families.Any(static f =>
                string.Equals(f.Name, "Cascadia Mono", StringComparison.OrdinalIgnoreCase)))
            {
                return "Cascadia Mono";
            }
        }
        catch
        {
            // Fall back safely.
        }
        return "Consolas";
    }

    private sealed class DynamicMenuRenderer : ToolStripProfessionalRenderer
    {
        public DynamicMenuRenderer() : base(new DynamicColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = TextPrimary;
            base.OnRenderItemText(e);
        }
    }

    private sealed class DynamicColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => MenuBg;
        public override Color ImageMarginGradientBegin => MenuBg;
        public override Color ImageMarginGradientMiddle => MenuBg;
        public override Color ImageMarginGradientEnd => MenuBg;
        public override Color MenuBorder => Theme.MenuBorder;
        public override Color MenuItemBorder => MenuHover;
        public override Color MenuItemSelected => MenuHover;
        public override Color MenuItemSelectedGradientBegin => MenuHover;
        public override Color MenuItemSelectedGradientEnd => MenuHover;
        public override Color SeparatorDark => Theme.MenuBorder;
        public override Color SeparatorLight => Theme.MenuBorder;
    }
}
