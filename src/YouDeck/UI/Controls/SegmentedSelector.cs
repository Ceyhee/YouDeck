using System.ComponentModel;

namespace YouDeck.UI.Controls;

/// <summary>
/// Clean pill-style segmented control for discrete codec, quality, and speed options.
/// </summary>
public sealed class SegmentedSelector : Control
{
    private readonly List<(string Key, string Label)> _options = [];
    private string _selectedKey = string.Empty;
    private string? _pendingKey;
    private int _hoverIndex = -1;
    private bool _autoSelectOnClick = true;

    public SegmentedSelector()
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
        Font = Theme.UiFont(8.25f);
        Height = 30;
    }

    public event EventHandler<string>? SelectionChanged;
    public event EventHandler<string>? OptionClicked;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool AutoSelectOnClick
    {
        get => _autoSelectOnClick;
        set => _autoSelectOnClick = value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? PendingKey
    {
        get => _pendingKey;
        set
        {
            if (string.Equals(_pendingKey, value, StringComparison.Ordinal))
            {
                return;
            }
            _pendingKey = value;
            Invalidate();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SelectedKey
    {
        get => _selectedKey;
        set
        {
            if (string.Equals(_selectedKey, value, StringComparison.Ordinal))
            {
                return;
            }
            _selectedKey = value;
            Invalidate();
        }
    }

    public void SetOptions(IReadOnlyList<(string Key, string Label)> options, string selectedKey)
    {
        _options.Clear();
        _options.AddRange(options);
        _selectedKey = selectedKey;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var idx = HitTestIndex(e.X);
        if (idx != _hoverIndex)
        {
            _hoverIndex = idx;
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hoverIndex = -1;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            var idx = HitTestIndex(e.X);
            if (idx >= 0 && idx < _options.Count)
            {
                var nextKey = _options[idx].Key;
                OptionClicked?.Invoke(this, nextKey);
                if (_autoSelectOnClick && !string.Equals(_selectedKey, nextKey, StringComparison.Ordinal))
                {
                    _selectedKey = nextKey;
                    Invalidate();
                    SelectionChanged?.Invoke(this, nextKey);
                }
            }
        }
        base.OnMouseDown(e);
    }

    private int HitTestIndex(int mouseX)
    {
        if (_options.Count == 0 || Width <= 0)
        {
            return -1;
        }
        var segW = Width / (float)_options.Count;
        return Math.Clamp((int)(mouseX / segW), 0, _options.Count - 1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var scale = DeviceDpi / 96f;
        var outerRect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        var radius = 6f * scale;

        using (var bgPath = Theme.CreateRoundedPath(outerRect, radius))
        using (var bgBrush = new SolidBrush(Theme.SegmentWellBg))
        using (var borderPen = new Pen(Theme.BorderHairline, 1f))
        {
            g.FillPath(bgBrush, bgPath);
            g.DrawPath(borderPen, bgPath);
        }

        if (_options.Count == 0)
        {
            return;
        }

        var pad = 2f * scale;
        var segW = (Width - pad * 2f) / _options.Count;
        var segH = Height - pad * 2f;

        for (var i = 0; i < _options.Count; i++)
        {
            var opt = _options[i];
            var isSelected = string.Equals(opt.Key, _selectedKey, StringComparison.Ordinal);
            var isPending = !isSelected &&
                            !string.IsNullOrEmpty(_pendingKey) &&
                            string.Equals(opt.Key, _pendingKey, StringComparison.Ordinal);
            var isHovered = i == _hoverIndex;
            var segRect = new RectangleF(pad + i * segW, pad, segW, segH);

            if (isSelected || isPending || isHovered)
            {
                using var segPath = Theme.CreateRoundedPath(segRect, 4.5f * scale);
                using var segBrush = new SolidBrush(isSelected ? Theme.ControlActiveBg : Theme.ControlBg);
                g.FillPath(segBrush, segPath);
                if (isSelected)
                {
                    using var segPen = new Pen(Theme.BorderSubtle, 1f);
                    g.DrawPath(segPen, segPath);
                }
            }

            if (isPending)
            {
                var accentH = Math.Max(2f, 2f * scale);
                var accentRect = new RectangleF(
                    segRect.X + 4f * scale,
                    segRect.Bottom - accentH - 1f,
                    Math.Max(4f, segRect.Width - 8f * scale),
                    accentH);
                using var accentBrush = new SolidBrush(Theme.AccentRed);
                g.FillRectangle(accentBrush, accentRect);
            }

            var textColor = isSelected || isPending || isHovered
                ? Theme.TextPrimary
                : Theme.TextSecondary;

            TextRenderer.DrawText(
                g,
                opt.Label,
                Font,
                Rectangle.Round(segRect),
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
