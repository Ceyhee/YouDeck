using YTLite.UI.Controls;

namespace YTLite.UI.Panels;

/// <summary>
/// Right-docked obsidian drawer host keeping feature panels crisp and never occluded by WebView2.
/// </summary>
public sealed class DrawerHostPanel : Panel
{
    private readonly Label _titleLabel;
    private readonly VectorIconButton _closeButton;
    private readonly Panel _header;
    private readonly Panel _bodyContainer;
    private string? _activePanelId;

    public DrawerHostPanel()
    {
        Dock = DockStyle.Right;
        Width = LogicalToDeviceUnits(348);
        BackColor = Theme.DrawerBg;
        Visible = false;
        Padding = new Padding(1, 0, 0, 0);

        _header = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(42),
            BackColor = Theme.DrawerBg,
            Padding = PanelLayoutHelper.ScalePadding(this, 16, 6, 10, 6)
        };
        _header.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawLine(pen, 0, _header.Height - 1, _header.Width, _header.Height - 1);
        };

        _titleLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextPrimary,
            Font = Theme.UiFont(9.5f, FontStyle.Bold)
        };

        _closeButton = new VectorIconButton
        {
            Dock = DockStyle.Right,
            Width = LogicalToDeviceUnits(30),
            IconKind = VectorIcon.WinClose,
            IconSizeLogical = 12,
            ShowBorder = false
        };
        _closeButton.Click += (_, _) => CloseDrawer();

        _header.Controls.Add(_titleLabel);
        _header.Controls.Add(_closeButton);

        _bodyContainer = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Theme.DrawerBg,
            Padding = PanelLayoutHelper.ScalePadding(this, 16, 10, 12, 16)
        };

        Controls.Add(_bodyContainer);
        Controls.Add(_header);
    }

    public event EventHandler? DrawerClosed;

    public string? ActivePanelId => Visible ? _activePanelId : null;

    public void ShowPanel(string panelId, string title, Control panelContent)
    {
        if (Visible && string.Equals(_activePanelId, panelId, StringComparison.Ordinal))
        {
            CloseDrawer();
            return;
        }

        _activePanelId = panelId;
        _titleLabel.Text = title;

        _bodyContainer.SuspendLayout();
        _bodyContainer.Controls.Clear();
        panelContent.Dock = DockStyle.Top;
        _bodyContainer.Controls.Add(panelContent);
        _bodyContainer.ResumeLayout(performLayout: true);

        Visible = true;
    }

    public void CloseDrawer()
    {
        if (!Visible)
        {
            return;
        }
        Visible = false;
        _activePanelId = null;
        DrawerClosed?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.BorderHairline, 1f);
        e.Graphics.DrawLine(pen, 0, 0, 0, Height);
    }
}
