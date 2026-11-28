using System.ComponentModel;

namespace YouDeck.UI.Controls;

/// <summary>
/// Clean non-selectable pill toggle switch for drawer settings.
/// </summary>
public sealed class ToggleSwitch : Control
{
    private bool _checked;
    private bool _hovered;

    public ToggleSwitch()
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
        Size = new Size(36, 20);
    }

    public event EventHandler? CheckedChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }
            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color OnColor { get; set; } = Theme.AccentRed;

    public void SetCheckedSilent(bool value)
    {
        if (_checked != value)
        {
            _checked = value;
            Invalidate();
        }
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
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var scale = DeviceDpi / 96f;
        var trackW = Math.Min(Width - 2f, 34f * scale);
        var trackH = Math.Min(Height - 2f, 18f * scale);
        var trackX = (Width - trackW) / 2f;
        var trackY = (Height - trackH) / 2f;
        var trackRect = new RectangleF(trackX, trackY, trackW, trackH);

        var trackColor = _checked
            ? OnColor
            : _hovered
                ? Theme.TrackHoverBg
                : Theme.TrackBg;

        using (var trackPath = Theme.CreateRoundedPath(trackRect, trackH / 2f))
        using (var trackBrush = new SolidBrush(trackColor))
        {
            g.FillPath(trackBrush, trackPath);
        }

        var knobPad = 2.5f * scale;
        var knobSize = trackH - knobPad * 2f;
        var knobX = _checked ? trackRect.Right - knobPad - knobSize : trackRect.Left + knobPad;
        var knobY = trackRect.Top + knobPad;

        using var knobBrush = new SolidBrush(_checked
            ? Color.White
            : Theme.IsLightTheme
                ? Color.White
                : Color.FromArgb(215, 215, 220));
        g.FillEllipse(knobBrush, knobX, knobY, knobSize, knobSize);
    }
}
