using System.ComponentModel;

namespace YouDeck.UI.Controls;

/// <summary>
/// Non-selectable custom-drawn GDI+ vector button supporting rail icon mode and compact pill mode.
/// </summary>
public sealed class VectorIconButton : Control
{
    private bool _hovered;
    private bool _pressed;
    private VectorIcon _icon = VectorIcon.Home;
    private bool _isActive;
    private bool _showLeftActiveBar;
    private bool _isDangerHover;
    private Color? _statusDotColor;
    private bool _showBorder = true;

    public VectorIconButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor,
            true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
        ForeColor = Theme.TextPrimary;
        Font = Theme.UiFont(8.5f);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VectorIcon IconKind
    {
        get => _icon;
        set { _icon = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActive
    {
        get => _isActive;
        set { _isActive = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowLeftActiveBar
    {
        get => _showLeftActiveBar;
        set { _showLeftActiveBar = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDangerHover
    {
        get => _isDangerHover;
        set { _isDangerHover = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? StatusDotColor
    {
        get => _statusDotColor;
        set { _statusDotColor = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowBorder
    {
        get => _showBorder;
        set { _showBorder = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int IconSizeLogical { get; set; } = 15;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadiusLogical { get; set; } = 6;

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var scale = DeviceDpi / 96f;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        var radius = CornerRadiusLogical * scale;

        var fill = Color.Transparent;
        if (!Enabled)
        {
            fill = Color.Transparent;
        }
        else if (_isDangerHover && (_hovered || _pressed))
        {
            fill = Theme.DangerHover;
        }
        else if (_pressed)
        {
            fill = Theme.ControlActiveBg;
        }
        else if (_isActive)
        {
            fill = _hovered ? Theme.ControlActiveBg : Theme.ControlHoverBg;
        }
        else if (_hovered)
        {
            fill = Theme.ControlBg;
        }
        else if (!string.IsNullOrEmpty(Text) && _showBorder)
        {
            fill = Theme.ControlBg;
        }

        if (fill != Color.Transparent)
        {
            using var bgPath = Theme.CreateRoundedPath(rect, radius);
            using var bgBrush = new SolidBrush(fill);
            g.FillPath(bgBrush, bgPath);
        }

        if (_showBorder && !string.IsNullOrEmpty(Text))
        {
            using var borderPath = Theme.CreateRoundedPath(rect, radius);
            using var borderPen = new Pen(_isActive ? Theme.BorderSubtle : Theme.BorderHairline, 1f);
            g.DrawPath(borderPen, borderPath);
        }

        if (_showLeftActiveBar && _isActive)
        {
            var barW = Math.Max(2f, 3f * scale);
            var barH = Height * 0.52f;
            var barY = (Height - barH) / 2f;
            using var barBrush = new SolidBrush(Theme.AccentRed);
            using var barPath = Theme.CreateRoundedPath(new RectangleF(1f, barY, barW, barH), barW / 2f);
            g.FillPath(barBrush, barPath);
        }

        var iconColor = !Enabled
            ? Theme.TextMuted
            : (_isDangerHover && _hovered) || _isActive
                ? Theme.TextPrimary
                : _hovered
                    ? Theme.TextPrimary
                    : Theme.TextSecondary;

        var iconPx = IconSizeLogical * scale;

        if (string.IsNullOrEmpty(Text))
        {
            var iconRect = new RectangleF((Width - iconPx) / 2f, (Height - iconPx) / 2f, iconPx, iconPx);
            VectorIcons.Draw(g, _icon, iconRect, iconColor, Math.Max(1.35f, 1.45f * scale));

            if (_statusDotColor is Color dotCol)
            {
                var dotSize = Math.Max(5f, 5.5f * scale);
                var dotX = iconRect.Right - dotSize * 0.35f;
                var dotY = iconRect.Top - dotSize * 0.25f;
                using var dotBrush = new SolidBrush(dotCol);
                g.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);
            }
            return;
        }

        var padX = 8f * scale;
        var gap = 6f * scale;
        var textColor = Enabled ? (_isActive ? Theme.TextPrimary : Theme.TextSecondary) : Theme.TextMuted;
        if (_hovered && Enabled)
        {
            textColor = Theme.TextPrimary;
        }

        var iconX = padX;
        var iconY = (Height - iconPx) / 2f;
        VectorIcons.Draw(g, _icon, new RectangleF(iconX, iconY, iconPx, iconPx), iconColor, Math.Max(1.35f, 1.4f * scale));

        var textRect = new Rectangle(
            (int)(iconX + iconPx + gap),
            0,
            Math.Max(1, Width - (int)(iconX + iconPx + gap + padX * 0.5f)),
            Height);

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            textRect,
            textColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
