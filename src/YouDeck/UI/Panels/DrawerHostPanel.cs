using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// Right-docked obsidian drawer host keeping feature panels crisp and never occluded by WebView2.
/// Keeps all registered panels in the live control tree (toggling Visible) for clean DPI scaling and disposal.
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
        Width = LogicalToDeviceUnits(368);
        BackColor = Theme.DrawerBg;
        Tag = ThemeBinder.RoleDrawer;
        Visible = false;
        Padding = new Padding(1, 0, 0, 0);

        _header = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(42),
            BackColor = Theme.DrawerBg,
            Tag = ThemeBinder.RoleDrawer,
            Padding = PanelLayoutHelper.ScalePadding(this, 16, 6, 10, 6)
        };
        _header.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawLine(pen, 0, _header.Height - 1, _header.Width, _header.Height - 1);
        };

        _titleLabel = ThemeBinder.BindFont(new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextPrimary,
            Tag = ThemeBinder.RoleTextPrimary
        }, 9.5f, FontStyle.Bold);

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
            Tag = ThemeBinder.RoleDrawer,
            Padding = PanelLayoutHelper.ScalePadding(this, 16, 10, 12, 16)
        };

        Controls.Add(_bodyContainer);
        Controls.Add(_header);
    }

    public event EventHandler? DrawerClosed;

    public string? ActivePanelId => Visible ? _activePanelId : null;

    public void ConfigureLayout(DockStyle dockSide, int logicalWidth)
    {
        Dock = dockSide == DockStyle.Left ? DockStyle.Left : DockStyle.Right;
        Padding = Dock == DockStyle.Left ? new Padding(0, 0, 1, 0) : new Padding(1, 0, 0, 0);
        Width = LogicalToDeviceUnits(Math.Clamp(logicalWidth, 340, 440));
        Invalidate(true);
    }

    public void RegisterPanels(params Control[] panels)
    {
        _bodyContainer.SuspendLayout();
        foreach (var panel in panels)
        {
            panel.Tag ??= ThemeBinder.RoleDrawer;
            if (!_bodyContainer.Controls.Contains(panel))
            {
                panel.Dock = DockStyle.Top;
                panel.Visible = false;
                _bodyContainer.Controls.Add(panel);
            }
        }
        _bodyContainer.ResumeLayout(performLayout: false);
    }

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
        if (!_bodyContainer.Controls.Contains(panelContent))
        {
            panelContent.Dock = DockStyle.Top;
            _bodyContainer.Controls.Add(panelContent);
        }

        foreach (Control child in _bodyContainer.Controls)
        {
            child.Visible = ReferenceEquals(child, panelContent);
        }
        _bodyContainer.AutoScrollPosition = Point.Empty;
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
        var x = Dock == DockStyle.Left ? Math.Max(0, Width - 1) : 0;
        e.Graphics.DrawLine(pen, x, 0, x, Height);
    }
}
