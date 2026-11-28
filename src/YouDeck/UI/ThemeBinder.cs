using System.Runtime.CompilerServices;
using YouDeck.UI.Controls;

namespace YouDeck.UI;

/// <summary>
/// Tracks base font specs and semantic color roles so theme, custom color, and font changes
/// propagate cleanly across all live WinForms controls without compounding scaling or leaking GDI handles.
/// </summary>
internal static class ThemeBinder
{
    public const string RoleCanvas = "theme:canvas";
    public const string RoleChrome = "theme:chrome";
    public const string RoleDrawer = "theme:drawer";
    public const string RoleSurface = "theme:surface";
    public const string RoleSurfaceBg = "theme:surface-bg";
    public const string RoleDivider = "theme:divider";
    public const string RoleTextPrimary = "theme:text-primary";
    public const string RoleTextSecondary = "theme:text-secondary";
    public const string RoleTextMuted = "theme:text-muted";
    public const string RoleToggleAccent = "theme:toggle-accent";
    public const string RoleToggleGreen = "theme:toggle-green";

    private sealed class FontBinding(float pt, FontStyle style, bool isMono, Font? ownedFont)
    {
        public float Pt { get; } = pt;
        public FontStyle Style { get; } = style;
        public bool IsMono { get; } = isMono;
        public Font? OwnedFont { get; set; } = ownedFont;
    }

    private static readonly ConditionalWeakTable<Control, FontBinding> BaseFonts = new();

    public static T BindFont<T>(T control, float logicalPt, FontStyle style = FontStyle.Regular, bool isMono = false)
        where T : Control
    {
        var prevOwned = BaseFonts.TryGetValue(control, out var existing) ? existing.OwnedFont : null;
        var nextFont = isMono ? Theme.MonoFont(logicalPt, style) : Theme.UiFont(logicalPt, style);
        BaseFonts.AddOrUpdate(control, new FontBinding(logicalPt, style, isMono, nextFont));
        control.Font = nextFont;
        if (prevOwned is not null && !ReferenceEquals(prevOwned, nextFont))
        {
            prevOwned.Dispose();
        }
        return control;
    }

    public static void RefreshTree(Control root)
    {
        if (root.IsDisposed)
        {
            return;
        }

        root.SuspendLayout();
        try
        {
            ApplyNode(root);
        }
        finally
        {
            root.ResumeLayout(performLayout: true);
            root.Invalidate(true);
        }
    }

    private static void ApplyNode(Control ctrl)
    {
        if (BaseFonts.TryGetValue(ctrl, out var binding))
        {
            var nextFont = binding.IsMono
                ? Theme.MonoFont(binding.Pt, binding.Style)
                : Theme.UiFont(binding.Pt, binding.Style);
            var prevOwned = binding.OwnedFont;
            binding.OwnedFont = nextFont;
            ctrl.Font = nextFont;
            if (prevOwned is not null && !ReferenceEquals(prevOwned, nextFont))
            {
                prevOwned.Dispose();
            }
        }
        else if (ctrl is VectorIconButton or PrecisionSlider or SegmentedSelector)
        {
            var style = ctrl is VectorIconButton { Font.Bold: true } ? FontStyle.Bold : FontStyle.Regular;
            BindFont(ctrl, 8.25f, style);
        }

        if (ctrl.Tag is string role)
        {
            switch (role)
            {
                case RoleCanvas:
                    ctrl.BackColor = Theme.CanvasBg;
                    if (ctrl is TextBox tb) tb.ForeColor = Theme.TextPrimary;
                    break;
                case RoleChrome:
                    ctrl.BackColor = Theme.ChromeBg;
                    ctrl.ForeColor = Theme.TextPrimary;
                    break;
                case RoleDrawer:
                    ctrl.BackColor = Theme.DrawerBg;
                    break;
                case RoleSurface:
                    ctrl.BackColor = Theme.SurfaceBg;
                    ctrl.ForeColor = Theme.TextSecondary;
                    break;
                case RoleSurfaceBg:
                    ctrl.BackColor = Theme.SurfaceBg;
                    break;
                case RoleDivider:
                    ctrl.BackColor = Theme.BorderHairline;
                    break;
                case RoleTextPrimary:
                    ctrl.ForeColor = Theme.TextPrimary;
                    break;
                case RoleTextSecondary:
                    ctrl.ForeColor = Theme.TextSecondary;
                    break;
                case RoleTextMuted:
                    ctrl.ForeColor = Theme.TextMuted;
                    break;
                case RoleToggleAccent when ctrl is ToggleSwitch tsA:
                    tsA.OnColor = Theme.AccentRed;
                    break;
                case RoleToggleGreen when ctrl is ToggleSwitch tsG:
                    tsG.OnColor = Theme.AccentGreen;
                    break;
            }
        }

        if (ctrl is ComboBox cb)
        {
            cb.BackColor = Theme.SurfaceBg;
            cb.ForeColor = Theme.TextPrimary;
        }

        foreach (Control child in ctrl.Controls)
        {
            ApplyNode(child);
        }
    }
}
