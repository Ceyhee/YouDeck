using System.ComponentModel;

namespace YTLite.UI.Controls;

/// <summary>
/// High-DPI custom slider with monospace readout, wheel fine-tuning, and double-click reset.
/// </summary>
public sealed class PrecisionSlider : Control
{
    private int _minimum;
    private int _maximum = 100;
    private int _value;
    private int _defaultValue;
    private bool _dragging;
    private bool _hovered;

    public PrecisionSlider()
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
        Font = Theme.UiFont(8.5f);
        Height = 44;
    }

    public event EventHandler? ValueChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string LabelText { get; set; } = string.Empty;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, string>? ValueFormatter { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Step { get; set; } = 1;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Minimum
    {
        get => _minimum;
        set { _minimum = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Maximum
    {
        get => _maximum;
        set { _maximum = Math.Max(_minimum + 1, value); Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int DefaultValue
    {
        get => _defaultValue;
        set { _defaultValue = Math.Clamp(value, _minimum, _maximum); Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(value, _minimum, _maximum);
            if (_value == clamped)
            {
                return;
            }
            _value = clamped;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetValueSilent(int value)
    {
        var clamped = Math.Clamp(value, _minimum, _maximum);
        if (_value != clamped)
        {
            _value = clamped;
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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            Capture = true;
            UpdateFromMouseX(e.X);
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging)
        {
            UpdateFromMouseX(e.X);
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_dragging)
        {
            _dragging = false;
            Capture = false;
            Invalidate();
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Value = _defaultValue;
        }
        base.OnMouseDoubleClick(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        var delta = e.Delta > 0 ? Step : -Step;
        Value += delta;
        base.OnMouseWheel(e);
    }

    private void UpdateFromMouseX(int mouseX)
    {
        var scale = DeviceDpi / 96f;
        var pad = 7f * scale;
        var usable = Math.Max(1f, Width - pad * 2f);
        var ratio = Math.Clamp((mouseX - pad) / usable, 0f, 1f);
        var next = (int)Math.Round(_minimum + ratio * (_maximum - _minimum));
        Value = next;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var scale = DeviceDpi / 96f;
        var pad = 7f * scale;

        var labelRect = new Rectangle(0, 0, Width / 2 + 24, (int)(20 * scale));
        TextRenderer.DrawText(
            g,
            LabelText,
            Font,
            labelRect,
            Theme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        var formatted = ValueFormatter is not null ? ValueFormatter(_value) : _value.ToString();
        using var mono = Theme.MonoFont(8.5f);
        var valueRect = new Rectangle(Width / 2 - 20, 0, Width - (Width / 2 - 20), (int)(20 * scale));
        TextRenderer.DrawText(
            g,
            formatted,
            mono,
            valueRect,
            _value == _defaultValue ? Theme.TextSecondary : Theme.TextPrimary,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        var trackY = Height - 12f * scale;
        var trackH = Math.Max(3f, 3.5f * scale);
        var trackW = Math.Max(1f, Width - pad * 2f);
        var trackRect = new RectangleF(pad, trackY - trackH / 2f, trackW, trackH);

        using (var bgPath = Theme.CreateRoundedPath(trackRect, trackH / 2f))
        using (var bgBrush = new SolidBrush(Color.FromArgb(46, 46, 50)))
        {
            g.FillPath(bgBrush, bgPath);
        }

        var valRatio = (_value - _minimum) / (float)Math.Max(1, _maximum - _minimum);
        var defRatio = (_defaultValue - _minimum) / (float)Math.Max(1, _maximum - _minimum);
        var valX = pad + trackW * valRatio;
        var defX = pad + trackW * defRatio;

        var fillLeft = Math.Min(valX, defX);
        var fillWidth = Math.Abs(valX - defX);
        if (fillWidth >= 1f)
        {
            var fillRect = new RectangleF(fillLeft, trackRect.Y, fillWidth, trackH);
            using var fillBrush = new SolidBrush(Theme.AccentRed);
            g.FillRectangle(fillBrush, fillRect);
        }

        var knobSize = (_dragging || _hovered ? 13f : 11f) * scale;
        var knobRect = new RectangleF(valX - knobSize / 2f, trackY - knobSize / 2f, knobSize, knobSize);
        using var knobBrush = new SolidBrush(Theme.TextPrimary);
        using var knobBorder = new Pen(Theme.DrawerBg, Math.Max(1.5f, 1.5f * scale));
        g.FillEllipse(knobBrush, knobRect);
        g.DrawEllipse(knobBorder, knobRect);
    }
}
