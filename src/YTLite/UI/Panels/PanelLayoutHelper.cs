using YTLite.UI.Controls;

namespace YTLite.UI.Panels;

/// <summary>
/// Shared high-DPI dark UI builders for right-docked feature panels.
/// </summary>
internal static class PanelLayoutHelper
{
    public static Label CreateSectionHeader(Control owner, string text, int topMarginLogical = 10)
    {
        var label = new Label
        {
            Text = text.ToUpperInvariant(),
            AutoSize = true,
            ForeColor = Theme.TextMuted,
            Font = Theme.UiFont(7.75f, FontStyle.Bold),
            Margin = ScalePadding(owner, 0, topMarginLogical, 0, 6)
        };
        return label;
    }

    public static Label CreateHintLabel(Control owner, string text, int maxWidthLogical = 304)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = owner.LogicalToDeviceUnits(new Size(maxWidthLogical, 0)),
            ForeColor = Theme.TextSecondary,
            Font = Theme.UiFont(8f),
            Margin = ScalePadding(owner, 0, 2, 0, 6)
        };
    }

    public static Panel CreateDivider(Control owner, int widthLogical = 306)
    {
        return new Panel
        {
            Size = new Size(owner.LogicalToDeviceUnits(widthLogical), 1),
            BackColor = Theme.BorderHairline,
            Margin = ScalePadding(owner, 0, 8, 0, 8)
        };
    }

    public static (Panel Row, ToggleSwitch Toggle) CreateToggleRow(
        Control owner,
        string title,
        string? subtitle,
        bool initialValue,
        Color onColor,
        Action<bool> onChanged,
        int widthLogical = 306)
    {
        var rowHeight = string.IsNullOrWhiteSpace(subtitle) ? 30 : 42;
        var row = new Panel
        {
            Size = owner.LogicalToDeviceUnits(new Size(widthLogical, rowHeight)),
            BackColor = Color.Transparent,
            Margin = ScalePadding(owner, 0, 2, 0, 2)
        };

        var toggle = new ToggleSwitch
        {
            Size = owner.LogicalToDeviceUnits(new Size(36, 20)),
            Location = new Point(
                owner.LogicalToDeviceUnits(widthLogical - 36),
                owner.LogicalToDeviceUnits((rowHeight - 20) / 2)),
            OnColor = onColor
        };
        toggle.SetCheckedSilent(initialValue);
        toggle.CheckedChanged += (_, _) => onChanged(toggle.Checked);

        var titleLabel = new Label
        {
            Text = title,
            AutoSize = false,
            Size = owner.LogicalToDeviceUnits(new Size(widthLogical - 44, string.IsNullOrWhiteSpace(subtitle) ? rowHeight : 20)),
            Location = new Point(0, owner.LogicalToDeviceUnits(string.IsNullOrWhiteSpace(subtitle) ? 0 : 2)),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextPrimary,
            Font = Theme.UiFont(8.5f),
            Cursor = Cursors.Hand
        };
        titleLabel.Click += (_, _) => toggle.Checked = !toggle.Checked;

        row.Controls.Add(titleLabel);
        row.Controls.Add(toggle);

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            var subLabel = new Label
            {
                Text = subtitle,
                AutoSize = false,
                Size = owner.LogicalToDeviceUnits(new Size(widthLogical - 44, 16)),
                Location = new Point(0, owner.LogicalToDeviceUnits(22)),
                TextAlign = ContentAlignment.TopLeft,
                ForeColor = Theme.TextMuted,
                Font = Theme.UiFont(7.5f)
            };
            row.Controls.Add(subLabel);
        }

        return (row, toggle);
    }

    public static VectorIconButton CreateButton(
        Control owner,
        string text,
        VectorIcon icon,
        int widthLogical,
        int heightLogical = 30)
    {
        return new VectorIconButton
        {
            Text = text,
            IconKind = icon,
            Size = owner.LogicalToDeviceUnits(new Size(widthLogical, heightLogical)),
            IconSizeLogical = 14,
            CornerRadiusLogical = 6,
            Font = Theme.UiFont(8.25f),
            Margin = ScalePadding(owner, 0, 2, 4, 4)
        };
    }

    public static (Panel Wrapper, TextBox Input) CreateDarkTextBox(
        Control owner,
        string placeholder,
        int widthLogical,
        int heightLogical = 30,
        bool multiline = false)
    {
        var wrapper = new Panel
        {
            Size = owner.LogicalToDeviceUnits(new Size(widthLogical, heightLogical)),
            BackColor = Theme.CanvasBg,
            Padding = ScalePadding(owner, 8, 5, 8, 5),
            Margin = ScalePadding(owner, 0, 2, 0, 6)
        };
        wrapper.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderSubtle, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, wrapper.Width - 1, wrapper.Height - 1);
        };

        var tb = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.CanvasBg,
            ForeColor = Theme.TextPrimary,
            Font = multiline ? Theme.MonoFont(8.25f) : Theme.UiFont(8.5f),
            PlaceholderText = placeholder,
            Multiline = multiline,
            AcceptsReturn = multiline,
            ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
        };
        wrapper.Controls.Add(tb);
        return (wrapper, tb);
    }

    public static Padding ScalePadding(Control owner, int left, int top, int right, int bottom) =>
        new(
            owner.LogicalToDeviceUnits(left),
            owner.LogicalToDeviceUnits(top),
            owner.LogicalToDeviceUnits(right),
            owner.LogicalToDeviceUnits(bottom));
}
