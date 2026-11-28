using System.Runtime.CompilerServices;
using YTLite.UI.Controls;

namespace YTLite.UI;

/// <summary>
/// Tracks base font specs and semantic color roles so theme, custom color, and font changes
/// propagate cleanly across all live WinForms controls without compounding font scaling.
/// </summary>
internal static class ThemeBinder
{
    public const string RoleCanvas = "theme:canvas";
    public const string RoleChrome = "theme:chrome";
    public const string RoleDrawer = "theme:drawer";
    public const string RoleSurface = "theme:surface";
    public const string RoleDivider = "theme:divider";
    public const string RoleTextPrimary = "theme:text-primary";
    public const string RoleTextSecondary = "theme:text-secondary";
    public const string RoleTextMuted = "theme:text-muted";
    public const string RoleToggleAccent = "theme:toggle-accent";
    public const string RoleToggleGreen = "theme:toggle-green";

    private sealed record BaseFontSpec(float Pt, FontStyle Style, bool IsMono);

    private static readonly ConditionalWeakTable<Control, BaseFontSpec> BaseFonts = new();

    public static T BindFont<T>(T control, float logicalPt, FontStyle style = FontStyle.Regular, bool isMono = false)
        where T : Control
    {
        BaseFonts.AddOrUpdate(control, new BaseFontSpec(logicalPt, style, isMono));
        control.Font = isMono ? Theme.MonoFont(logicalPt, style) : Theme.UiFont(logicalPt, style);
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
        if (BaseFonts.TryGetValue(ctrl, out var spec))
        {
            var nextFont = spec.IsMono
                ? Theme.MonoFont(spec.Pt, spec.Style)
                : Theme.UiFont(spec.Pt, spec.Style);
            var oldFont = ctrl.Font;
            ctrl.Font = nextFont;
            oldFont?.Dispose();
        }
        else if (ctrl is VectorIconButton or PrecisionSlider or SegmentedSelector)
        {
            var scaleBase = ctrl is VectorIconButton { Font.Bold: true } ? FontStyle.Bold : FontStyle.Regular;
            ctrl.Font = Theme.UiFont(8.25f, scaleBase);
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
