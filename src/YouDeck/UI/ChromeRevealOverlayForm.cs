using YouDeck.Core.Lifecycle;
using YouDeck.Services;
using YouDeck.UI.Controls;

namespace YouDeck.UI;

/// <summary>
/// Non-focus-stealing floating pill that auto-reveals at the top edge in Fullscreen / Zen Mode
/// so users always have mouse access to Exit Fullscreen / Show Toolbar, Minimize, and Close.
/// </summary>
public sealed class ChromeRevealOverlayForm : Form
{
    private readonly Action _onExitMode;
    private readonly Action _onMinimize;
    private readonly Action _onClose;
    private readonly ToolTip _toolTip = new();
    private readonly System.Windows.Forms.Timer _pollTimer;
    private readonly VectorIconButton _btnRestore;
    private readonly VectorIconButton _btnMinimize;
    private readonly VectorIconButton _btnClose;

    private Form? _owner;
    private bool _monitoring;
    private DateTimeOffset _flashUntil = DateTimeOffset.MinValue;
    private DateTimeOffset _holdVisibleUntil = DateTimeOffset.MinValue;

    public ChromeRevealOverlayForm(Action onExitMode, Action onMinimize, Action onClose)
    {
        _onExitMode = onExitMode;
        _onMinimize = onMinimize;
        _onClose = onClose;

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Theme.ChromeBg;
        ForeColor = Theme.TextPrimary;
        Opacity = 0.94;
        Size = LogicalToDeviceUnits(new Size(290, 34));
        Padding = new Padding(
            LogicalToDeviceUnits(8),
            LogicalToDeviceUnits(4),
            LogicalToDeviceUnits(8),
            LogicalToDeviceUnits(4));

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        _btnRestore = ThemeBinder.BindFont(new VectorIconButton
        {
            Text = "Keluar Fullscreen (Esc)",
            IconKind = VectorIcon.Zen,
            Size = LogicalToDeviceUnits(new Size(208, 26)),
            IconSizeLogical = 13,
            CornerRadiusLogical = 6,
            ShowBorder = true,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(4), 0)
        }, 8.25f, FontStyle.Bold);
        _btnRestore.Click += (_, _) => _onExitMode();
        _toolTip.SetToolTip(_btnRestore, "Keluar Fullscreen / Tampilkan Toolbar (Esc atau F11)");

        _btnMinimize = new VectorIconButton
        {
            IconKind = VectorIcon.WinMin,
            Size = LogicalToDeviceUnits(new Size(30, 26)),
            IconSizeLogical = 12,
            CornerRadiusLogical = 6,
            ShowBorder = false,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(2), 0)
        };
        _btnMinimize.Click += (_, _) => _onMinimize();
        _toolTip.SetToolTip(_btnMinimize, "Minimize");

        _btnClose = new VectorIconButton
        {
            IconKind = VectorIcon.WinClose,
            Size = LogicalToDeviceUnits(new Size(30, 26)),
            IconSizeLogical = 12,
            CornerRadiusLogical = 6,
            ShowBorder = false,
            IsDangerHover = true,
            Margin = new Padding(0)
        };
        _btnClose.Click += (_, _) => _onClose();
        _toolTip.SetToolTip(_btnClose, "Tutup YouDeck");

        flow.Controls.AddRange([_btnRestore, _btnMinimize, _btnClose]);
        Controls.Add(flow);

        HandleCreated += (_, _) => NativeWindowHelper.ApplyWindows11Chrome(Handle, !Theme.IsLightTheme, Theme.BorderSubtle);

        _pollTimer = new System.Windows.Forms.Timer { Interval = 100 };
        _pollTimer.Tick += OnPollTick;
    }

    public void RefreshTheme()
    {
        if (IsDisposed)
        {
            return;
        }
        BackColor = Theme.ChromeBg;
        ForeColor = Theme.TextPrimary;
        ThemeBinder.RefreshTree(this);
        if (IsHandleCreated)
        {
            NativeWindowHelper.ApplyWindows11Chrome(Handle, !Theme.IsLightTheme, Theme.BorderSubtle);
        }
        Invalidate(true);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeWindowHelper.WsExNoActivate | NativeWindowHelper.WsExToolWindow;
            return cp;
        }
    }

    public void StartMonitoring(Form owner, string restoreText, bool flashNow = true)
    {
        if (IsDisposed)
        {
            return;
        }

        _owner = owner;
        _monitoring = true;
        _btnRestore.Text = restoreText;
        _holdVisibleUntil = DateTimeOffset.MinValue;
        _flashUntil = flashNow
            ? DateTimeOffset.UtcNow + FullscreenOverlayPolicy.InitialFlashDuration
            : DateTimeOffset.MinValue;

        if (flashNow && owner.Visible && owner.WindowState != FormWindowState.Minimized)
        {
            PositionOnOwner();
            if (!Visible)
            {
                Show(owner);
            }
        }

        _pollTimer.Start();
    }

    public void UpdateLabel(string restoreText, bool flashNow = false)
    {
        if (IsDisposed)
        {
            return;
        }

        _btnRestore.Text = restoreText;
        if (flashNow && _monitoring)
        {
            _flashUntil = DateTimeOffset.UtcNow + FullscreenOverlayPolicy.InitialFlashDuration;
            if (_owner is not null && !_owner.IsDisposed && _owner.Visible && _owner.WindowState != FormWindowState.Minimized)
            {
                PositionOnOwner();
                if (!Visible)
                {
                    Show(_owner);
                }
            }
        }
    }

    public void StopMonitoring()
    {
        _monitoring = false;
        _flashUntil = DateTimeOffset.MinValue;
        _holdVisibleUntil = DateTimeOffset.MinValue;
        _pollTimer.Stop();
        if (!IsDisposed && Visible)
        {
            Hide();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width > 1 && Height > 1)
        {
            using var pen = new Pen(Theme.BorderSubtle, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pollTimer.Stop();
            _pollTimer.Dispose();
            _toolTip.Dispose();
        }
        base.Dispose(disposing);
    }

    private void OnPollTick(object? sender, EventArgs e)
    {
        if (IsDisposed || _owner is null || _owner.IsDisposed || !_monitoring)
        {
            StopMonitoring();
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var ownerBounds = _owner.Bounds;
        var isMinimized = _owner.WindowState == FormWindowState.Minimized || !_owner.Visible;
        var isForeground = !isMinimized && NativeWindowHelper.IsForegroundWindowAnyOf(
            _owner.Handle,
            IsHandleCreated ? Handle : IntPtr.Zero);

        var cursor = Cursor.Position;
        var topBandHeight = LogicalToDeviceUnits(14);
        var inTopTriggerZone =
            cursor.X >= ownerBounds.Left &&
            cursor.X <= ownerBounds.Right &&
            cursor.Y >= ownerBounds.Top &&
            cursor.Y <= ownerBounds.Top + topBandHeight;

        var expandedOverlay = Bounds;
        expandedOverlay.Inflate(LogicalToDeviceUnits(16), LogicalToDeviceUnits(16));
        var inOverlayZone = Visible && expandedOverlay.Contains(cursor);

        var decision = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: _monitoring,
            IsOwnerMinimized: isMinimized,
            IsOwnerOrOverlayForeground: isForeground,
            CursorInTopTriggerZone: inTopTriggerZone,
            CursorInOverlayZone: inOverlayZone,
            IsCurrentlyVisible: Visible,
            Now: now,
            FlashUntil: _flashUntil,
            HoldVisibleUntil: _holdVisibleUntil));

        _holdVisibleUntil = decision.NextHoldVisibleUntil;

        if (decision.ShouldBeVisible)
        {
            PositionOnOwner();
            if (!Visible)
            {
                Show(_owner);
            }
        }
        else if (Visible)
        {
            Hide();
        }
    }

    private void PositionOnOwner()
    {
        if (_owner is null || _owner.IsDisposed)
        {
            return;
        }

        var ownerBounds = _owner.Bounds;
        var x = ownerBounds.Left + Math.Max(0, (ownerBounds.Width - Width) / 2);
        var y = ownerBounds.Top + LogicalToDeviceUnits(8);
        var target = new Point(x, y);
        if (Location != target)
        {
            Location = target;
        }
    }
}
