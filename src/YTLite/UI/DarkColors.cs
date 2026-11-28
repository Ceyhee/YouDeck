namespace YTLite.UI;

/// <summary>
/// Dark palette and menu renderer matching YouTube's dark surface without visual clutter.
/// </summary>
public static class DarkColors
{
    public static readonly Color ToolbarBackground = Color.FromArgb(18, 18, 18);
    public static readonly Color ToolbarBorder = Color.FromArgb(42, 42, 42);
    public static readonly Color ButtonBackground = Color.FromArgb(34, 34, 34);
    public static readonly Color ButtonHover = Color.FromArgb(52, 52, 52);
    public static readonly Color ActiveGreenBackground = Color.FromArgb(31, 111, 61);
    public static readonly Color ActiveGreenHover = Color.FromArgb(39, 134, 74);
    public static readonly Color TextPrimary = Color.FromArgb(240, 240, 240);
    public static readonly Color TextMuted = Color.FromArgb(165, 165, 165);
    public static readonly Color MenuBackground = Color.FromArgb(28, 28, 28);
    public static readonly Color MenuHover = Color.FromArgb(50, 50, 50);
    public static readonly Color MenuBorder = Color.FromArgb(58, 58, 58);

    public static ToolStripProfessionalRenderer CreateMenuRenderer()
    {
        return new DarkToolStripRenderer();
    }

    private sealed class DarkToolStripRenderer : ToolStripProfessionalRenderer
    {
        public DarkToolStripRenderer() : base(new DarkColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = TextPrimary;
            base.OnRenderItemText(e);
        }
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => MenuBackground;
        public override Color ImageMarginGradientBegin => MenuBackground;
        public override Color ImageMarginGradientMiddle => MenuBackground;
        public override Color ImageMarginGradientEnd => MenuBackground;
        public override Color MenuBorder => DarkColors.MenuBorder;
        public override Color MenuItemBorder => MenuHover;
        public override Color MenuItemSelected => MenuHover;
        public override Color MenuItemSelectedGradientBegin => MenuHover;
        public override Color MenuItemSelectedGradientEnd => MenuHover;
        public override Color SeparatorDark => DarkColors.MenuBorder;
        public override Color SeparatorLight => DarkColors.MenuBorder;
        public override Color CheckBackground => ActiveGreenBackground;
        public override Color CheckSelectedBackground => ActiveGreenHover;
    }
}
