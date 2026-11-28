using System.Drawing.Drawing2D;

namespace YTLite.UI;

/// <summary>
/// Monochrome Obsidian palette, typography, and geometry helpers for YTLite's native shell.
/// </summary>
public static class Theme
{
    private static readonly string MonoFontFamily = ResolveMonoFontFamily();

    public static readonly Color CanvasBg = Color.FromArgb(15, 15, 15);          // #0F0F0F
    public static readonly Color ChromeBg = Color.FromArgb(18, 18, 18);          // #121212
    public static readonly Color DrawerBg = Color.FromArgb(22, 22, 22);          // #161616
    public static readonly Color SurfaceBg = Color.FromArgb(28, 28, 28);         // #1C1C1C
    public static readonly Color ControlBg = Color.FromArgb(30, 30, 30);         // #1E1E1E
    public static readonly Color ControlHoverBg = Color.FromArgb(40, 40, 40);    // #282828
    public static readonly Color ControlActiveBg = Color.FromArgb(46, 46, 50);   // #2E2E32
    public static readonly Color BorderHairline = Color.FromArgb(37, 37, 37);    // #252525
    public static readonly Color BorderSubtle = Color.FromArgb(50, 50, 54);      // #323236

    public static readonly Color TextPrimary = Color.FromArgb(237, 237, 237);    // #EDEDED
    public static readonly Color TextSecondary = Color.FromArgb(154, 154, 160);  // #9A9AA0
    public static readonly Color TextMuted = Color.FromArgb(110, 110, 117);      // #6E6E75

    public static readonly Color AccentRed = Color.FromArgb(230, 46, 45);        // #E62E2D
    public static readonly Color AccentRedHover = Color.FromArgb(240, 68, 67);   // #F04443
    public static readonly Color AccentGreen = Color.FromArgb(48, 209, 88);      // #30D158
    public static readonly Color AccentAmber = Color.FromArgb(245, 166, 35);     // #F5A623
    public static readonly Color DangerHover = Color.FromArgb(196, 43, 28);      // #C42B1C

    public static readonly Color MenuBg = Color.FromArgb(26, 26, 26);
    public static readonly Color MenuHover = Color.FromArgb(42, 42, 44);
    public static readonly Color MenuBorder = Color.FromArgb(46, 46, 48);

    public static Font UiFont(float pt, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI", pt, style);

    public static Font MonoFont(float pt, FontStyle style = FontStyle.Regular) =>
        new(MonoFontFamily, pt, style);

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

    public static ToolStripProfessionalRenderer CreateMenuRenderer() => new ObsidianMenuRenderer();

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

    private sealed class ObsidianMenuRenderer : ToolStripProfessionalRenderer
    {
        public ObsidianMenuRenderer() : base(new ObsidianColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = TextPrimary;
            base.OnRenderItemText(e);
        }
    }

    private sealed class ObsidianColorTable : ProfessionalColorTable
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
