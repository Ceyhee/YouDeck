using YouDeck.Core.Lifecycle;
using YouDeck.Core.Settings;
using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// Sleep timer drawer panel supporting fixed countdowns and End-of-Video/Track mode.
/// </summary>
public sealed class SleepTimerPanel : FlowLayoutPanel
{
    private readonly SleepTimerController _controller;
    private readonly Action _onTimerStateChanged;

    private readonly SegmentedSelector _actionSelector;
    private readonly Label _statusReadout;
    private readonly VectorIconButton _btnEov;
    private readonly VectorIconButton _btnCancel;
    private SleepTimerAction _selectedAction = SleepTimerAction.PauseVideo;
    private AppWorkspaceMode _workspaceMode = AppWorkspaceMode.YouTube;

    public SleepTimerPanel(SleepTimerController controller, Action onTimerStateChanged)
    {
        _controller = controller;
        _onTimerStateChanged = onTimerStateChanged;

        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Pilih Durasi Timer", 2));

        var presetGrid = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 72)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        foreach (var minutes in new[] { 15, 30, 45, 60 })
        {
            var btn = PanelLayoutHelper.CreateButton(this, $"{minutes} Menit", VectorIcon.SleepTimer, 98, 28);
            var m = minutes;
            btn.Click += (_, _) =>
            {
                _controller.StartCountdown(TimeSpan.FromMinutes(m), _selectedAction, DateTimeOffset.UtcNow);
                RefreshStatus();
                _onTimerStateChanged();
            };
            presetGrid.Controls.Add(btn);
        }

        _btnEov = PanelLayoutHelper.CreateButton(this, "Akhir Video", VectorIcon.SleepTimer, 198, 28);
        _btnEov.Click += (_, _) =>
        {
            _controller.StartEndOfVideo(_selectedAction);
            RefreshStatus();
            _onTimerStateChanged();
        };
        presetGrid.Controls.Add(_btnEov);
        Controls.Add(presetGrid);

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Aksi Saat Timer Habis", 8));
        _actionSelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 10)
        };
        _actionSelector.SetOptions(
            [("pause", "Pause Video"), ("close", "Tutup YouDeck")],
            "pause");
        _actionSelector.SelectionChanged += (_, key) =>
        {
            _selectedAction = key == "close" ? SleepTimerAction.CloseApp : SleepTimerAction.PauseVideo;
            if (_controller.IsActive)
            {
                _controller.SetAction(_selectedAction);
                _onTimerStateChanged();
            }
        };
        Controls.Add(_actionSelector);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));

        _statusReadout = ThemeBinder.BindFont(new Label
        {
            Text = "Timer: Nonaktif",
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(306, 44)),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Theme.SurfaceBg,
            ForeColor = Theme.TextSecondary,
            Tag = ThemeBinder.RoleSurfaceBg,
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 4, 0, 8)
        }, 11f, FontStyle.Bold, isMono: true);
        Controls.Add(_statusReadout);

        _btnCancel = PanelLayoutHelper.CreateButton(this, "Batalkan Sleep Timer", VectorIcon.WinClose, 306, 30);
        _btnCancel.Click += (_, _) =>
        {
            _controller.Cancel();
            RefreshStatus();
            _onTimerStateChanged();
        };
        Controls.Add(_btnCancel);

        RefreshStatus();
    }

    public void SetWorkspaceMode(AppWorkspaceMode mode)
    {
        _workspaceMode = mode;
        var isMusic = mode == AppWorkspaceMode.YouTubeMusic;
        _btnEov.Text = isMusic ? "Akhir Lagu" : "Akhir Video";
        _actionSelector.SetOptions(
            [("pause", isMusic ? "Pause Musik" : "Pause Video"), ("close", "Tutup YouDeck")],
            _actionSelector.SelectedKey);
        RefreshStatus();
    }

    public void RefreshStatus()
    {
        if (!_controller.IsActive)
        {
            _statusReadout.Text = "Timer: Nonaktif";
            _statusReadout.ForeColor = Theme.TextSecondary;
            _btnCancel.Enabled = false;
            return;
        }

        _btnCancel.Enabled = true;
        _statusReadout.ForeColor = Theme.AccentAmber;
        if (_controller.Mode == SleepTimerMode.EndOfVideo)
        {
            _statusReadout.Text = _workspaceMode == AppWorkspaceMode.YouTubeMusic
                ? "Aktif: Akhir Lagu"
                : "Aktif: Akhir Video";
            return;
        }

        var rem = _controller.GetRemaining(DateTimeOffset.UtcNow);
        _statusReadout.Text = rem.TotalHours >= 1
            ? $"{(int)rem.TotalHours}:{rem.Minutes:D2}:{rem.Seconds:D2}"
            : $"{rem.Minutes:D2}:{rem.Seconds:D2}";
    }
}
