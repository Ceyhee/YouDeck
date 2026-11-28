using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using YTLite.Core.Bookmarks;
using YTLite.Core.Commands;
using YTLite.Core.Lifecycle;
using YTLite.Core.Navigation;
using YTLite.Core.Settings;
using YTLite.Services;
using YTLite.UI.Controls;
using YTLite.UI.Panels;

namespace YTLite.UI;

/// <summary>
/// Style-B Monochrome Obsidian Windows 11 desktop shell with custom borderless titlebar,
/// permanent left vector-icon rail, right-docked filter/feature studio drawer, Mini-Player,
/// Zen Mode, Sleep Timer, local timestamp bookmarks, and Ctrl+K Command Palette.
/// </summary>
public sealed class MainForm : Form
{
    private const string HomeUrl = "https://www.youtube.com";
    private const string SubsUrl = "https://www.youtube.com/feed/subscriptions";
    private const string HistoryUrl = "https://www.youtube.com/feed/history";
    private const string WatchLaterUrl = "https://www.youtube.com/playlist?list=WL";

    private readonly string _settingsPath;
    private readonly string _bookmarksPath;
    private readonly AppSettings _settings;
    private readonly List<VideoBookmark> _bookmarks;
    private readonly Icon _appIcon;
    private readonly IdleSuspendTracker _idleTracker = new(TimeSpan.FromSeconds(30));
    private readonly SleepTimerController _sleepTimer = new();
    private readonly ToolTip _toolTip = new();

    private readonly Panel _titleBar;
    private readonly FlowLayoutPanel _titleLeftFlow;
    private readonly FlowLayoutPanel _titleRightFlow;
    private readonly Panel _brandBox;
    private readonly Label _titleLabel;
    private readonly VectorIconButton _btnBack;
    private readonly VectorIconButton _btnForward;
    private readonly VectorIconButton _btnReload;
    private readonly VectorIconButton _btnPalette;
    private readonly VectorIconButton _pillAdblock;
    private readonly VectorIconButton _pillCodec;
    private readonly VectorIconButton _pillRam;
    private readonly VectorIconButton _btnMiniPlayer;
    private readonly VectorIconButton _btnZen;
    private readonly VectorIconButton _btnWinMin;
    private readonly VectorIconButton _btnWinMax;
    private readonly VectorIconButton _btnWinClose;

    private readonly Panel _leftRail;
    private readonly VectorIconButton _railHome;
    private readonly VectorIconButton _railSubs;
    private readonly VectorIconButton _railHistory;
    private readonly VectorIconButton _railWatchLater;
    private readonly VectorIconButton _railVideoFilters;
    private readonly VectorIconButton _railContentAdblock;
    private readonly VectorIconButton _railPlayerTools;
    private readonly VectorIconButton _railBookmarks;
    private readonly VectorIconButton _railSleepTimer;
    private readonly VectorIconButton _railScreenshot;
    private readonly VectorIconButton _railRamTrim;
    private readonly VectorIconButton _railSettings;

    private readonly DrawerHostPanel _drawerHost;
    private readonly VideoFilterPanel _videoFilterPanel;
    private readonly ContentAdblockPanel _contentAdblockPanel;
    private readonly PlayerToolsPanel _playerToolsPanel;
    private readonly BookmarksPanel _bookmarksPanel;
    private readonly SleepTimerPanel _sleepTimerPanel;
    private readonly SystemSettingsPanel _systemSettingsPanel;

    private readonly WebView2 _webView;
    private readonly WebView2HostService _hostService;
    private readonly NotifyIcon _trayIcon;
    private readonly System.Windows.Forms.Timer _ramTimer;
    private readonly System.Windows.Forms.Timer _idleTimer;
    private readonly System.Windows.Forms.Timer _sleepUiTimer;
    private readonly System.Windows.Forms.Timer _settingsDebounceTimer;

    private readonly EventWaitHandle? _activateEvent;
    private readonly CancellationTokenSource _activationCts = new();
    private Task? _activationListenerTask;

    private int _blockedAdsCount;
    private bool _explicitExit;
    private readonly ChromeRevealOverlayForm _chromeRevealOverlay;
    private readonly Dictionary<string, long> _lastHotkeyMs = new(StringComparer.Ordinal);
    private bool _isVideoFullscreen;
    private bool _isAppFullscreen;
    private bool IsAnyFullscreen => _isVideoFullscreen || _isAppFullscreen;
    private bool _transitioningFullscreen;
    private long _savedFullscreenStyle;
    private bool _wasTopMostBeforeFullscreen;
    private bool _isZenMode;
    private bool _isMiniPlayer;
    private bool _wasMaximizedBeforeFullscreen;
    private bool _wasMaximizedBeforeMini;
    private bool _wasMaximizedBeforeTray;
    private Rectangle _savedBoundsBeforeFullscreen;
    private Rectangle _savedBoundsBeforeMini;
    private DateTimeOffset _ramToastUntil = DateTimeOffset.MinValue;
    private string? _ramOverrideText;
    private bool _checkingIdleSuspend;
    private bool _measuringRam;
    private bool _paletteOpen;
    private bool _lastNonMinimizedMaximized;
    private string? _lastNavigatedVideoId;
    private VideoCodecMode _lastCodecMode;

    public MainForm(EventWaitHandle? activateEvent = null)
    {
        _activateEvent = activateEvent;
        var dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        _settingsPath = Path.Combine(dataDir, "settings.json");
        _bookmarksPath = Path.Combine(dataDir, "bookmarks.json");
        _settings = SettingsStore.Load(_settingsPath);
        _bookmarks = BookmarkStore.Load(_bookmarksPath);
        _lastCodecMode = _settings.CodecMode;
        _appIcon = IconFactory.CreateAppIcon();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.Sizable;
        Text = "YTLite";
        Icon = _appIcon;
        BackColor = Theme.CanvasBg;
        ForeColor = Theme.TextPrimary;
        MinimumSize = LogicalToDeviceUnits(new Size(800, 500));
        ApplySavedWindowBounds();

        // 1. Unified Borderless Titlebar (38px logical)
        _titleBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(38),
            BackColor = Theme.ChromeBg,
            Padding = ScalePadding(6, 5, 6, 5)
        };
        _titleBar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawLine(pen, 0, _titleBar.Height - 1, _titleBar.Width, _titleBar.Height - 1);
        };
        AttachWindowDrag(_titleBar);

        _titleLeftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        AttachWindowDrag(_titleLeftFlow);

        _brandBox = new Panel
        {
            Size = LogicalToDeviceUnits(new Size(74, 28)),
            BackColor = Color.Transparent,
            Margin = ScalePadding(2, 0, 6, 0)
        };
        _brandBox.Paint += (_, e) =>
        {
            var iconPx = LogicalToDeviceUnits(16);
            VectorIcons.Draw(
                e.Graphics,
                VectorIcon.BrandPlay,
                new RectangleF(LogicalToDeviceUnits(2), (_brandBox.Height - iconPx) / 2f, iconPx, iconPx),
                Theme.AccentRed);
            using var font = Theme.UiFont(9.5f, FontStyle.Bold);
            TextRenderer.DrawText(
                e.Graphics,
                "YTLite",
                font,
                new Rectangle(LogicalToDeviceUnits(22), 0, _brandBox.Width - LogicalToDeviceUnits(22), _brandBox.Height),
                Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
        AttachWindowDrag(_brandBox);

        _btnBack = CreateTitleIconButton(VectorIcon.Back, 28, "Kembali (Alt+Left)");
        _btnForward = CreateTitleIconButton(VectorIcon.Forward, 28, "Maju (Alt+Right)");
        _btnReload = CreateTitleIconButton(VectorIcon.Reload, 28, "Muat Ulang (F5)");
        _btnBack.Enabled = false;
        _btnForward.Enabled = false;

        _btnPalette = new VectorIconButton
        {
            Text = "Cari / Perintah  Ctrl+K",
            IconKind = VectorIcon.Search,
            Size = LogicalToDeviceUnits(new Size(176, 26)),
            IconSizeLogical = 13,
            CornerRadiusLogical = 6,
            Font = Theme.UiFont(8.25f),
            Margin = ScalePadding(6, 1, 6, 0)
        };
        _toolTip.SetToolTip(_btnPalette, "Buka Command Palette, cari YouTube, atau tempel URL (Ctrl+K)");

        _titleLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = string.Empty,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextMuted,
            Font = Theme.UiFont(8.25f),
            AutoEllipsis = true,
            Padding = ScalePadding(6, 0, 6, 0)
        };
        AttachWindowDrag(_titleLabel);

        _titleLeftFlow.Controls.AddRange([_brandBox, _btnBack, _btnForward, _btnReload, _btnPalette]);

        _titleRightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        _pillAdblock = CreateTitlePill("Adblock • 0", VectorIcon.Shield, 98, "Aktif/nonaktifkan Adblock");
        _pillCodec = CreateTitlePill("VP9", VectorIcon.PlayerTools, 72, "Mode Codec Video (klik untuk ubah)");
        _pillRam = CreateTitlePill("RAM --", VectorIcon.RamTrim, 88, "Klik untuk Hemat RAM tanpa keluar akun");
        _btnMiniPlayer = CreateTitleIconButton(VectorIcon.MiniPlayer, 28, "Mini-Player Always-on-Top (Ctrl+Shift+M)");
        _btnZen = CreateTitleIconButton(VectorIcon.Zen, 28, "Mode Zen / Sembunyikan Toolbar (Ctrl+Shift+T • Arahkan mouse ke atas atau tekan Esc)");

        _btnWinMin = CreateWindowCaptionButton(VectorIcon.WinMin, false, "Minimize");
        _btnWinMax = CreateWindowCaptionButton(VectorIcon.WinMax, false, "Maximize / Restore");
        _btnWinClose = CreateWindowCaptionButton(VectorIcon.WinClose, true, "Tutup");

        _titleRightFlow.Controls.AddRange([
            _pillAdblock,
            _pillCodec,
            _pillRam,
            _btnMiniPlayer,
            _btnZen,
            _btnWinMin,
            _btnWinMax,
            _btnWinClose
        ]);

        _titleBar.Controls.Add(_titleLabel);
        _titleBar.Controls.Add(_titleRightFlow);
        _titleBar.Controls.Add(_titleLeftFlow);

        // 2. Permanent Left Vector-Icon Rail (Style B, 52px logical)
        _leftRail = new Panel
        {
            Dock = DockStyle.Left,
            Width = LogicalToDeviceUnits(52),
            BackColor = Theme.ChromeBg,
            Padding = ScalePadding(4, 8, 4, 8)
        };
        _leftRail.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawLine(pen, _leftRail.Width - 1, 0, _leftRail.Width - 1, _leftRail.Height);
        };

        var railTopFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent
        };

        _railHome = CreateRailButton(VectorIcon.Home, "Beranda YouTube");
        _railSubs = CreateRailButton(VectorIcon.Subscriptions, "Subscription");
        _railHistory = CreateRailButton(VectorIcon.History, "Histori Tontonan");
        _railWatchLater = CreateRailButton(VectorIcon.WatchLater, "Tonton Nanti");

        var railDivider = new Panel
        {
            Size = new Size(LogicalToDeviceUnits(28), 1),
            BackColor = Theme.BorderHairline,
            Margin = ScalePadding(8, 6, 8, 6)
        };

        _railVideoFilters = CreateRailButton(VectorIcon.VideoFilters, "Studio Filter Video (Sharpen, Warna, Preset)");
        _railContentAdblock = CreateRailButton(VectorIcon.Shield, "Filter Konten, Keyword, SponsorBlock & Adblock");
        _railPlayerTools = CreateRailButton(VectorIcon.PlayerTools, "Pemutar, Codec 1080p/4K, Audio Booster & A-B Loop");
        _railBookmarks = CreateRailButton(VectorIcon.Bookmark, "Bookmark & Catatan Timestamp Lokal");
        _railSleepTimer = CreateRailButton(VectorIcon.SleepTimer, "Sleep Timer");

        railTopFlow.Controls.AddRange([
            _railHome,
            _railSubs,
            _railHistory,
            _railWatchLater,
            railDivider,
            _railVideoFilters,
            _railContentAdblock,
            _railPlayerTools,
            _railBookmarks,
            _railSleepTimer
        ]);

        var railBottomFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent
        };

        _railScreenshot = CreateRailButton(VectorIcon.Camera, "Screenshot Frame PNG (Ctrl+Shift+S)");
        _railRamTrim = CreateRailButton(VectorIcon.RamTrim, "Hemat RAM (Tetap Login)");
        _railSettings = CreateRailButton(VectorIcon.Settings, "Pengaturan Sistem & Pintasan");

        railBottomFlow.Controls.AddRange([_railScreenshot, _railRamTrim, _railSettings]);
        _leftRail.Controls.Add(railBottomFlow);
        _leftRail.Controls.Add(railTopFlow);

        // 3. Main WebView2 & Host Service (initialized before panels so lambdas never see null _hostService)
        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Theme.CanvasBg
        };
        _hostService = new WebView2HostService(_webView);

        // 4. Right-Docked Studio Drawer & Panels
        _drawerHost = new DrawerHostPanel();
        _drawerHost.DrawerClosed += (_, _) =>
        {
            UpdateRailActiveStates();
            FocusWebView();
        };

        _videoFilterPanel = new VideoFilterPanel(
            _settings.VideoFilters,
            onLiveApply: () => _ = RunSafeAsync(() => _hostService.ApplyLiveVideoFiltersOnlyAsync(_settings.VideoFilters), "LiveFilterApply"),
            onCommitSave: ScheduleDebouncedSettingsCommit,
            onPreviewBypass: bypass => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("setFilterPreviewBypass", bypass), "PreviewBypass"));

        _contentAdblockPanel = new ContentAdblockPanel(
            _settings,
            onSettingsChanged: () => _ = RunSafeAsync(() => ApplyFullSettingsAsync(reloadIfCodecChanged: false), "ContentFilterChanged"),
            onOpenUBlockDashboard: OpenUBlockDashboard);

        _playerToolsPanel = new PlayerToolsPanel(
            _settings,
            onCodecChanged: prev => _ = RunSafeAsync(() => ApplyFullSettingsAsync(reloadIfCodecChanged: true, prevCodecOverride: prev), "CodecChanged"),
            onSettingsChanged: () => _ = RunSafeAsync(() => ApplyFullSettingsAsync(reloadIfCodecChanged: false), "PlayerSettingsChanged"),
            onSettingsDebounced: ScheduleDebouncedSettingsCommit,
            onLiveBoostChanged: pct => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("setVolumeBoost", pct), "LiveBoost"),
            onLiveSpeedChanged: spd => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("setSpeed", spd), "LiveSpeed"),
            getCurrentTimeSecondsAsync: async () => (await _hostService.GetCurrentVideoInfoAsync())?.CurrentTime ?? 0,
            onSetAbLoop: (a, b) => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("setAbLoop", a, b), "SetAbLoop"),
            onClearAbLoop: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("clearAbLoop"), "ClearAbLoop"),
            onCaptureScreenshot: () => _ = RunSafeAsync(CaptureScreenshotAsync, "ScreenshotPanel"),
            onTogglePiP: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("togglePiP"), "TogglePiP"));

        _bookmarksPanel = new BookmarksPanel(
            _bookmarks,
            onAddCurrentBookmark: AddCurrentVideoBookmarkAsync,
            onOpenBookmark: bm =>
            {
                _hostService.Core?.Navigate(BookmarkStore.BuildWatchUrl(bm));
                FocusWebView();
            },
            onDeleteBookmark: bm =>
            {
                _bookmarks.Remove(bm);
                SaveBookmarksSafe();
            });

        _sleepTimerPanel = new SleepTimerPanel(
            _sleepTimer,
            onTimerStateChanged: UpdateStatusIndicators);

        _systemSettingsPanel = new SystemSettingsPanel(
            _settings,
            onSettingsChanged: () => _ = RunSafeAsync(() => ApplyFullSettingsAsync(reloadIfCodecChanged: false), "SystemSettingsChanged"),
            onTrimRam: () => _ = RunSafeAsync(TrimRamAsync, "SettingsTrimRam"),
            onOpenScreenshotsFolder: () => OpenFolder(GetScreenshotsDirectory()),
            onOpenExtensionsFolder: () => OpenFolder(Path.Combine(AppContext.BaseDirectory, "extensions", "custom")),
            onLogout: () => _ = RunSafeAsync(ConfirmAndLogoutAsync, "Logout"));

        _drawerHost.RegisterPanels(
            _videoFilterPanel,
            _contentAdblockPanel,
            _playerToolsPanel,
            _bookmarksPanel,
            _sleepTimerPanel,
            _systemSettingsPanel);

        // Dock order back-to-front: _titleBar -> _leftRail -> _drawerHost -> _webView
        Controls.Add(_webView);
        Controls.Add(_drawerHost);
        Controls.Add(_leftRail);
        Controls.Add(_titleBar);

        _hostService.PlaybackStateChanged += (_, playing) =>
        {
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(() =>
                {
                    if (IsDisposed) return;
                    _idleTracker.SetPlaying(playing, DateTimeOffset.UtcNow);
                });
            }
        };
        _hostService.BlockedAdsDeltaReceived += (_, delta) =>
        {
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(() =>
                {
                    if (IsDisposed) return;
                    _blockedAdsCount += delta;
                    UpdateStatusIndicators();
                    _contentAdblockPanel.UpdateBlockedCount(_blockedAdsCount);
                });
            }
        };
        _hostService.VideoEndedReceived += (_, _) =>
        {
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(() =>
                {
                    if (IsDisposed) return;
                    var action = _sleepTimer.TryTriggerOnVideoEnded();
                    if (action is SleepTimerAction act)
                    {
                        _ = RunSafeAsync(() => ExecuteSleepActionAsync(act), "SleepTimerVideoEnded");
                    }
                });
            }
        };
        _hostService.HotkeyReceived += (_, hk) =>
        {
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(() =>
                {
                    if (IsDisposed) return;
                    _ = HandleGlobalHotkey(hk.Key, hk.HadDomFullscreen);
                });
            }
        };

        _chromeRevealOverlay = new ChromeRevealOverlayForm(
            onExitMode: ExitFullscreenAndZenModes,
            onMinimize: MinimizeFromOverlay,
            onClose: CloseFromOverlay);

        _trayIcon = BuildTrayIcon();

        _ramTimer = new System.Windows.Forms.Timer { Interval = 5000 };
        _ramTimer.Tick += async (_, _) => await RunSafeAsync(RefreshRamLabelAsync, "RefreshRamLabelAsync");

        _idleTimer = new System.Windows.Forms.Timer { Interval = 5000 };
        _idleTimer.Tick += async (_, _) => await RunSafeAsync(EvaluateIdleSuspendAsync, "EvaluateIdleSuspendAsync");

        _sleepUiTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _sleepUiTimer.Tick += async (_, _) => await RunSafeAsync(TickSleepTimerAsync, "TickSleepTimerAsync");
        _sleepUiTimer.Start();

        _settingsDebounceTimer = new System.Windows.Forms.Timer { Interval = 350 };
        _settingsDebounceTimer.Tick += async (_, _) =>
        {
            _settingsDebounceTimer.Stop();
            await RunSafeAsync(() => ApplyFullSettingsAsync(reloadIfCodecChanged: false), "DebouncedFilterSave");
        };

        WireEvents();
        UpdateBorderPadding();
        UpdateWindowMaxButtonIcon();
        UpdateStatusIndicators();
        StartActivationListener();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Padding != Padding.Empty && Width > 1 && Height > 1)
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    private void UpdateBorderPadding()
    {
        var wantBorder = WindowState == FormWindowState.Normal && !IsAnyFullscreen;
        var target = wantBorder ? ScalePadding(4, 4, 4, 4) : Padding.Empty;
        if (Padding != target)
        {
            Padding = target;
            Invalidate();
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (NativeWindowHelper.HandleNcCalcSize(Handle, ref m, IsAnyFullscreen))
        {
            return;
        }

        if (m.Msg == NativeWindowHelper.WmNcHitTest)
        {
            base.WndProc(ref m);
            if (!IsAnyFullscreen && m.Result == (IntPtr)1)
            {
                var pt = new Point(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16)));
                var ht = NativeWindowHelper.HitTestResizeBorder(this, pt, LogicalToDeviceUnits(6));
                if (ht != IntPtr.Zero)
                {
                    m.Result = ht;
                }
            }
            return;
        }

        base.WndProc(ref m);
    }

    private void ApplySavedWindowBounds()
    {
        if (_settings.Window is null)
        {
            StartPosition = FormStartPosition.CenterScreen;
            Size = LogicalToDeviceUnits(new Size(1340, 820));
            return;
        }

        var screens = Screen.AllScreens
            .OrderByDescending(static s => s.Primary)
            .Select(static s => new RectBounds(s.WorkingArea.Left, s.WorkingArea.Top, s.WorkingArea.Width, s.WorkingArea.Height))
            .ToList();

        var clamped = SettingsStore.ClampWindowBounds(_settings.Window, screens);
        StartPosition = FormStartPosition.Manual;
        Bounds = new Rectangle(clamped.X, clamped.Y, clamped.Width, clamped.Height);
        if (clamped.IsMaximized)
        {
            WindowState = FormWindowState.Maximized;
            _lastNonMinimizedMaximized = true;
        }
    }

    private VectorIconButton CreateTitleIconButton(VectorIcon icon, int widthLogical, string tooltip)
    {
        var btn = new VectorIconButton
        {
            IconKind = icon,
            Size = LogicalToDeviceUnits(new Size(widthLogical, 26)),
            IconSizeLogical = 14,
            CornerRadiusLogical = 6,
            ShowBorder = false,
            Margin = ScalePadding(1, 1, 1, 0)
        };
        _toolTip.SetToolTip(btn, tooltip);
        return btn;
    }

    private VectorIconButton CreateTitlePill(string text, VectorIcon icon, int widthLogical, string tooltip)
    {
        var btn = new VectorIconButton
        {
            Text = text,
            IconKind = icon,
            Size = LogicalToDeviceUnits(new Size(widthLogical, 26)),
            IconSizeLogical = 13,
            CornerRadiusLogical = 6,
            Font = Theme.MonoFont(7.75f),
            Margin = ScalePadding(2, 1, 2, 0)
        };
        _toolTip.SetToolTip(btn, tooltip);
        return btn;
    }

    private VectorIconButton CreateWindowCaptionButton(VectorIcon icon, bool isClose, string tooltip)
    {
        var btn = new VectorIconButton
        {
            IconKind = icon,
            Size = LogicalToDeviceUnits(new Size(34, 26)),
            IconSizeLogical = 11,
            CornerRadiusLogical = 5,
            ShowBorder = false,
            IsDangerHover = isClose,
            Margin = ScalePadding(1, 1, 0, 0)
        };
        _toolTip.SetToolTip(btn, tooltip);
        return btn;
    }

    private VectorIconButton CreateRailButton(VectorIcon icon, string tooltip)
    {
        var btn = new VectorIconButton
        {
            IconKind = icon,
            Size = LogicalToDeviceUnits(new Size(42, 38)),
            IconSizeLogical = 17,
            CornerRadiusLogical = 7,
            ShowLeftActiveBar = true,
            ShowBorder = false,
            Margin = ScalePadding(1, 2, 1, 2)
        };
        _toolTip.SetToolTip(btn, tooltip);
        return btn;
    }

    private void AttachWindowDrag(Control ctrl)
    {
        ctrl.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && e.Clicks == 1 && !IsAnyFullscreen)
            {
                NativeWindowHelper.StartWindowDrag(Handle);
            }
        };
        ctrl.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && !IsAnyFullscreen && !_isMiniPlayer)
            {
                ToggleMaximize();
            }
        };
    }

    private NotifyIcon BuildTrayIcon()
    {
        var trayMenu = new ContextMenuStrip
        {
            Renderer = Theme.CreateMenuRenderer(),
            BackColor = Theme.MenuBg,
            ForeColor = Theme.TextPrimary
        };

        var openItem = new ToolStripMenuItem("Buka YTLite");
        openItem.Click += (_, _) => RestoreFromTrayAndFocus();

        var trimItem = new ToolStripMenuItem("Hemat RAM");
        trimItem.Click += async (_, _) => await RunSafeAsync(TrimRamAsync, "TrayTrimRam");

        var exitItem = new ToolStripMenuItem("Keluar");
        exitItem.Click += (_, _) =>
        {
            _explicitExit = true;
            Close();
        };

        trayMenu.Items.AddRange([openItem, trimItem, new ToolStripSeparator(), exitItem]);

        var tray = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "YTLite",
            Visible = true,
            ContextMenuStrip = trayMenu
        };
        tray.DoubleClick += (_, _) => RestoreFromTrayAndFocus();
        return tray;
    }

    private void WireEvents()
    {
        HandleCreated += (_, _) => NativeWindowHelper.ApplyWindows11Chrome(Handle);
        Shown += async (_, _) => await RunSafeAsync(InitializeBrowserAsync, "InitializeBrowserAsync");
        Resize += OnFormResize;
        FormClosing += OnMainFormClosing;

        _btnBack.Click += (_, _) => { if (_webView.CoreWebView2 is not null && _webView.CanGoBack) _webView.GoBack(); FocusWebView(); };
        _btnForward.Click += (_, _) => { if (_webView.CoreWebView2 is not null && _webView.CanGoForward) _webView.GoForward(); FocusWebView(); };
        _btnReload.Click += (_, _) => { if (_webView.CoreWebView2 is not null) _webView.Reload(); FocusWebView(); };
        _btnPalette.Click += (_, _) => ShowCommandPalette();

        _pillAdblock.Click += async (_, _) =>
        {
            _settings.AdblockEnabled = !_settings.AdblockEnabled;
            _contentAdblockPanel.SyncAdblockToggle();
            await RunSafeAsync(() => ApplyFullSettingsAsync(reloadIfCodecChanged: false), "PillAdblockToggle");
            FocusWebView();
        };
        _pillCodec.Click += (_, _) => ToggleDrawer("player-tools", "Pemutar, Codec & Audio", _playerToolsPanel);
        _pillRam.Click += async (_, _) => { await RunSafeAsync(TrimRamAsync, "PillTrimRam"); FocusWebView(); };

        _btnMiniPlayer.Click += async (_, _) => { await RunSafeAsync(ToggleMiniPlayerAsync, "ToggleMiniPlayer"); FocusWebView(); };
        _btnZen.Click += (_, _) => { ToggleZenMode(); FocusWebView(); };

        _btnWinMin.Click += (_, _) => WindowState = FormWindowState.Minimized;
        _btnWinMax.Click += (_, _) => ToggleMaximize();
        _btnWinClose.Click += (_, _) => Close();

        _railHome.Click += (_, _) => { _hostService.Core?.Navigate(HomeUrl); FocusWebView(); };
        _railSubs.Click += (_, _) => { _hostService.Core?.Navigate(SubsUrl); FocusWebView(); };
        _railHistory.Click += (_, _) => { _hostService.Core?.Navigate(HistoryUrl); FocusWebView(); };
        _railWatchLater.Click += (_, _) => { _hostService.Core?.Navigate(WatchLaterUrl); FocusWebView(); };

        _railVideoFilters.Click += (_, _) => ToggleDrawer("video-filters", "Studio Filter Gambar Video", _videoFilterPanel);
        _railContentAdblock.Click += (_, _) => ToggleDrawer("content-adblock", "Filter Konten & Adblock", _contentAdblockPanel);
        _railPlayerTools.Click += (_, _) => ToggleDrawer("player-tools", "Pemutar, Codec & Audio", _playerToolsPanel);
        _railBookmarks.Click += (_, _) => ToggleDrawer("bookmarks", "Bookmark Timestamp Lokal", _bookmarksPanel);
        _railSleepTimer.Click += (_, _) => ToggleDrawer("sleep-timer", "Sleep Timer", _sleepTimerPanel);

        _railScreenshot.Click += async (_, _) => { await RunSafeAsync(CaptureScreenshotAsync, "RailScreenshot"); FocusWebView(); };
        _railRamTrim.Click += async (_, _) => { await RunSafeAsync(TrimRamAsync, "RailTrimRam"); FocusWebView(); };
        _railSettings.Click += (_, _) => ToggleDrawer("system-settings", "Pengaturan Sistem", _systemSettingsPanel);
    }

    private void ToggleDrawer(string panelId, string title, Control content)
    {
        if (_isMiniPlayer)
        {
            return;
        }
        _drawerHost.ShowPanel(panelId, title, content);
        UpdateRailActiveStates();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
        UpdateWindowMaxButtonIcon();
    }

    private void UpdateWindowMaxButtonIcon()
    {
        _btnWinMax.IconKind = WindowState == FormWindowState.Maximized
            ? VectorIcon.WinRestore
            : VectorIcon.WinMax;
    }

    private async Task InitializeBrowserAsync()
    {
        try
        {
            await _hostService.InitializeAsync(_settings);
            if (IsDisposed)
            {
                return;
            }

            var core = _hostService.Core!;

            core.HistoryChanged += (_, _) =>
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(() =>
                    {
                        if (IsDisposed || _webView.IsDisposed) return;
                        _btnBack.Enabled = _webView.CanGoBack;
                        _btnForward.Enabled = _webView.CanGoForward;
                    });
                }
            };

            core.DocumentTitleChanged += (_, _) =>
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(() =>
                    {
                        if (IsDisposed) return;
                        var title = core.DocumentTitle;
                        Text = string.IsNullOrWhiteSpace(title) ? "YTLite" : $"{title} - YTLite";
                        _titleLabel.Text = string.IsNullOrWhiteSpace(title) ? string.Empty : title;
                    });
                }
            };

            core.SourceChanged += (_, _) =>
            {
                if (IsDisposed)
                {
                    return;
                }

                var vid = TryExtractYouTubeVideoId(core.Source);
                if (!string.Equals(_lastNavigatedVideoId, vid, StringComparison.Ordinal))
                {
                    _lastNavigatedVideoId = vid;
                    _playerToolsPanel.ClearAbLoopDisplay();
                }
            };

            core.NewWindowRequested += OnCoreNewWindowRequested;
            core.ContainsFullScreenElementChanged += OnContainsFullScreenElementChanged;

            _contentAdblockPanel.UpdateUBlockStatus(
                _hostService.IsUBlockOriginLoaded,
                _hostService.IsUBlockOriginEnabled,
                _hostService.UBlockOriginDisplayName);
            UpdateStatusIndicators();

            core.Navigate(HomeUrl);

            _ramTimer.Start();
            _idleTimer.Start();
            await RefreshRamLabelAsync();
        }
        catch (Exception ex)
        {
            AppLogger.Error("WebView2 initialization failed", ex);
            if (!IsDisposed)
            {
                MessageBox.Show(
                    this,
                    $"Gagal menjalankan WebView2 Runtime:\n{ex.Message}\n\nPastikan Microsoft Edge WebView2 Runtime terpasang di Windows.",
                    "YTLite",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }

    private void OnCoreNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        var sourceUrl = e.OriginalSourceFrameInfo?.Source ?? _webView.Source?.ToString();
        var action = UrlPolicy.ClassifyNewWindow(e.Uri, sourceUrl);

        switch (action)
        {
            case PopupAction.OpenAuthPopup:
                if (_hostService.Environment is null)
                {
                    e.Handled = true;
                    return;
                }
                var deferral = e.GetDeferral();
                var popup = new AuthPopupForm(
                    _hostService.Environment,
                    e,
                    deferral,
                    _hostService.ConfigureCoreWebViewAsync,
                    _appIcon,
                    uri =>
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke(() =>
                            {
                                if (IsDisposed) return;
                                _hostService.Core?.Navigate(uri);
                            });
                        }
                    });
                popup.Show(this);
                break;

            case PopupAction.NavigateMainWindow:
                e.Handled = true;
                _hostService.Core?.Navigate(e.Uri);
                break;

            case PopupAction.OpenExternalBrowser:
                e.Handled = true;
                if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var externalUri) &&
                    (externalUri.Scheme == Uri.UriSchemeHttp || externalUri.Scheme == Uri.UriSchemeHttps))
                {
                    Process.Start(new ProcessStartInfo(externalUri.AbsoluteUri) { UseShellExecute = true });
                }
                break;

            default:
                e.Handled = true;
                break;
        }
    }

    private void OnContainsFullScreenElementChanged(object? sender, object e)
    {
        var core = _hostService.Core;
        if (core is null || IsDisposed || !IsHandleCreated)
        {
            return;
        }

        BeginInvoke(() =>
        {
            if (IsDisposed)
            {
                return;
            }

            if (core.ContainsFullScreenElement && !_isVideoFullscreen)
            {
                EnterTrueFullscreen(isVideo: true);
            }
            else if (!core.ContainsFullScreenElement && _isVideoFullscreen)
            {
                ExitTrueFullscreen(exitVideoFlag: true, exitAppFlag: false, requestDomExitFullscreen: false);
            }
        });
    }

    private void ToggleAppFullscreen()
    {
        if (_isMiniPlayer)
        {
            return;
        }

        if (IsAnyFullscreen)
        {
            ExitTrueFullscreen(exitVideoFlag: true, exitAppFlag: true, requestDomExitFullscreen: true);
        }
        else
        {
            EnterTrueFullscreen(isVideo: false);
        }
    }

    private void EnterTrueFullscreen(bool isVideo)
    {
        if (IsDisposed || _isMiniPlayer)
        {
            return;
        }

        var alreadyAnyFullscreen = IsAnyFullscreen;
        if (isVideo)
        {
            _isVideoFullscreen = true;
        }
        else
        {
            _isAppFullscreen = true;
        }

        if (alreadyAnyFullscreen)
        {
            return;
        }

        _wasMaximizedBeforeFullscreen = WindowState == FormWindowState.Maximized;
        _savedBoundsBeforeFullscreen = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _wasTopMostBeforeFullscreen = TopMost;

        _drawerHost.CloseDrawer();
        _titleBar.Visible = false;
        _leftRail.Visible = false;
        UpdateBorderPadding();

        _transitioningFullscreen = true;
        try
        {
            if (WindowState != FormWindowState.Normal)
            {
                WindowState = FormWindowState.Normal;
            }

            var monBounds = NativeWindowHelper.GetMonitorBounds(Handle);
            _savedFullscreenStyle = NativeWindowHelper.EnterBorderlessFullscreen(Handle, monBounds);
        }
        finally
        {
            _transitioningFullscreen = false;
        }

        _chromeRevealOverlay.StartMonitoring(this, "Keluar Fullscreen (Esc)", flashNow: true);
        FocusWebView();
    }

    private void ExitTrueFullscreen(bool exitVideoFlag, bool exitAppFlag, bool requestDomExitFullscreen)
    {
        if (IsDisposed)
        {
            return;
        }

        var hadVideoFs = _isVideoFullscreen;
        if (exitVideoFlag)
        {
            _isVideoFullscreen = false;
        }
        if (exitAppFlag)
        {
            _isAppFullscreen = false;
        }

        if (requestDomExitFullscreen && hadVideoFs)
        {
            _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("exitFullscreen"), "ExitDomFullscreen");
        }

        if (IsAnyFullscreen)
        {
            return;
        }

        _transitioningFullscreen = true;
        try
        {
            NativeWindowHelper.ExitBorderlessFullscreen(Handle, _savedFullscreenStyle, _savedBoundsBeforeFullscreen);
            _savedFullscreenStyle = 0;

            if (_wasMaximizedBeforeFullscreen)
            {
                WindowState = FormWindowState.Maximized;
            }
            TopMost = _wasTopMostBeforeFullscreen;
        }
        finally
        {
            _transitioningFullscreen = false;
        }

        _titleBar.Visible = !_isZenMode;
        _leftRail.Visible = !_isZenMode && !_isMiniPlayer;
        _lastNonMinimizedMaximized = WindowState == FormWindowState.Maximized;
        UpdateBorderPadding();
        UpdateWindowMaxButtonIcon();

        if (_isZenMode)
        {
            _chromeRevealOverlay.StartMonitoring(this, "Tampilkan Toolbar (Esc)", flashNow: true);
        }
        else
        {
            _chromeRevealOverlay.StopMonitoring();
        }

        FocusWebView();
    }

    private void ExitFullscreenAndZenModes()
    {
        if (IsDisposed)
        {
            return;
        }

        if (IsAnyFullscreen)
        {
            ExitTrueFullscreen(exitVideoFlag: true, exitAppFlag: true, requestDomExitFullscreen: true);
        }

        if (_isZenMode)
        {
            _isZenMode = false;
            _titleBar.Visible = true;
            _leftRail.Visible = !_isMiniPlayer;
            _btnZen.IsActive = false;
            _chromeRevealOverlay.StopMonitoring();
        }

        FocusWebView();
    }

    private void MinimizeFromOverlay()
    {
        if (IsDisposed)
        {
            return;
        }

        if (IsAnyFullscreen)
        {
            ExitTrueFullscreen(exitVideoFlag: true, exitAppFlag: true, requestDomExitFullscreen: true);
        }

        WindowState = FormWindowState.Minimized;
    }

    private void CloseFromOverlay()
    {
        if (IsDisposed)
        {
            return;
        }

        if (IsAnyFullscreen)
        {
            ExitTrueFullscreen(exitVideoFlag: true, exitAppFlag: true, requestDomExitFullscreen: true);
        }

        Close();
    }

    private bool HandleGlobalHotkey(string key, bool hadDomFullscreen)
    {
        var nowMs = Environment.TickCount64;
        if (_lastHotkeyMs.TryGetValue(key, out var prevMs) && nowMs - prevMs < 250)
        {
            return !string.Equals(key, "Escape", StringComparison.Ordinal);
        }
        _lastHotkeyMs[key] = nowMs;

        switch (key)
        {
            case "F11":
                ToggleAppFullscreen();
                return true;

            case "CtrlShiftT":
                ToggleZenMode();
                FocusWebView();
                return true;

            case "Escape":
                if (hadDomFullscreen && !IsAnyFullscreen)
                {
                    return true;
                }
                if (IsAnyFullscreen)
                {
                    ExitTrueFullscreen(exitVideoFlag: true, exitAppFlag: true, requestDomExitFullscreen: true);
                    return true;
                }
                if (_isZenMode)
                {
                    ToggleZenMode();
                    FocusWebView();
                    return true;
                }
                if (_drawerHost.Visible)
                {
                    _drawerHost.CloseDrawer();
                    return true;
                }
                return false;

            default:
                return false;
        }
    }

    private void OpenUBlockDashboard()
    {
        if (_hostService.Environment is null || string.IsNullOrWhiteSpace(_hostService.UBlockOriginExtensionId))
        {
            ShowRamBanner("uBlock belum siap", Theme.AccentAmber);
            return;
        }

        var url = $"chrome-extension://{_hostService.UBlockOriginExtensionId}/dashboard.html";
        var win = new ExtensionPageForm(
            _hostService.Environment,
            url,
            "uBlock Origin Lite - Dashboard",
            _appIcon);
        win.Show(this);
    }

    private void ScheduleDebouncedSettingsCommit()
    {
        UpdateStatusIndicators();
        _settingsDebounceTimer.Stop();
        _settingsDebounceTimer.Start();
    }

    private async Task ApplyFullSettingsAsync(bool reloadIfCodecChanged, VideoCodecMode? prevCodecOverride = null)
    {
        var prevCodec = prevCodecOverride ?? _lastCodecMode;
        _lastCodecMode = _settings.CodecMode;

        UpdateStatusIndicators();
        SaveSettingsSafe();
        await _hostService.ApplySettingsAsync(_settings, reloadIfCodecChanged, prevCodec);
        _contentAdblockPanel.UpdateUBlockStatus(
            _hostService.IsUBlockOriginLoaded,
            _hostService.IsUBlockOriginEnabled,
            _hostService.UBlockOriginDisplayName);
        UpdateStatusIndicators();
    }

    private void UpdateStatusIndicators()
    {
        var anyAdblockActive = _settings.AdblockEnabled;
        _pillAdblock.IsActive = anyAdblockActive;
        _pillAdblock.Text = anyAdblockActive ? $"Adblock • {_blockedAdsCount}" : "Adblock OFF";
        _pillAdblock.StatusDotColor = anyAdblockActive ? Theme.AccentGreen : null;
        _toolTip.SetToolTip(
            _pillAdblock,
            anyAdblockActive && _hostService.IsUBlockOriginEnabled
                ? "Adblock + uBlock Origin Lite aktif (klik untuk matikan/nyalakan)"
                : "Aktif/nonaktifkan Adblock");

        _pillCodec.Text = _settings.CodecMode switch
        {
            VideoCodecMode.BestAuto => "AV1",
            VideoCodecMode.LiteH264 => "H.264",
            _ => "VP9"
        };

        UpdateRailActiveStates();
    }

    private void UpdateRailActiveStates()
    {
        var activeId = _drawerHost.ActivePanelId;
        _railVideoFilters.IsActive = activeId == "video-filters";
        _railVideoFilters.StatusDotColor = !_settings.VideoFilters.IsNeutral ? Theme.AccentGreen : null;

        _railContentAdblock.IsActive = activeId == "content-adblock";
        _railContentAdblock.StatusDotColor = _settings.AdblockEnabled ? Theme.AccentGreen : null;

        _railPlayerTools.IsActive = activeId == "player-tools";
        _railPlayerTools.StatusDotColor =
            (_settings.VolumeBoostPercent > 100 || Math.Abs(_settings.DefaultPlaybackSpeed - 1.0) > 0.01)
                ? Theme.AccentAmber
                : null;

        _railBookmarks.IsActive = activeId == "bookmarks";
        _railSleepTimer.IsActive = activeId == "sleep-timer";
        _railSleepTimer.StatusDotColor = _sleepTimer.IsActive ? Theme.AccentAmber : null;
        _railSettings.IsActive = activeId == "system-settings";
    }

    private async Task ToggleMiniPlayerAsync()
    {
        if (IsAnyFullscreen)
        {
            return;
        }

        if (!_isMiniPlayer)
        {
            _isMiniPlayer = true;
            _wasMaximizedBeforeMini = WindowState == FormWindowState.Maximized;
            _savedBoundsBeforeMini = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

            if (_isZenMode)
            {
                _isZenMode = false;
                _titleBar.Visible = true;
            }

            _drawerHost.CloseDrawer();
            _leftRail.Visible = false;
            _btnBack.Visible = false;
            _btnForward.Visible = false;
            _btnReload.Visible = false;
            _btnPalette.Visible = false;
            _pillAdblock.Visible = false;
            _pillCodec.Visible = false;
            _pillRam.Visible = false;
            _btnZen.Visible = false;
            _btnWinMax.Visible = false;
            _btnMiniPlayer.IsActive = true;
            _titleBar.Height = LogicalToDeviceUnits(28);
            _titleBar.Padding = ScalePadding(6, 1, 6, 1);

            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
            }

            var miniSize = LogicalToDeviceUnits(new Size(480, 298));
            MinimumSize = LogicalToDeviceUnits(new Size(320, 200));
            var area = Screen.FromControl(this).WorkingArea;
            var margin = LogicalToDeviceUnits(16);
            Bounds = new Rectangle(
                area.Right - miniSize.Width - margin,
                area.Bottom - miniSize.Height - margin,
                miniSize.Width,
                miniSize.Height);
            UpdateBorderPadding();
            TopMost = true;

            await _hostService.ExecuteCommandAsync("setMiniPlayerMode", true);
        }
        else
        {
            _isMiniPlayer = false;
            await _hostService.ExecuteCommandAsync("setMiniPlayerMode", false);

            TopMost = false;
            MinimumSize = LogicalToDeviceUnits(new Size(800, 500));
            _titleBar.Height = LogicalToDeviceUnits(38);
            _titleBar.Padding = ScalePadding(6, 5, 6, 5);
            _btnBack.Visible = true;
            _btnForward.Visible = true;
            _btnReload.Visible = true;
            _btnPalette.Visible = true;
            _pillAdblock.Visible = true;
            _pillCodec.Visible = true;
            _pillRam.Visible = true;
            _btnZen.Visible = true;
            _btnWinMax.Visible = true;
            _btnMiniPlayer.IsActive = false;
            _leftRail.Visible = true;

            Bounds = _savedBoundsBeforeMini;
            if (_wasMaximizedBeforeMini)
            {
                WindowState = FormWindowState.Maximized;
            }
            UpdateBorderPadding();
            UpdateWindowMaxButtonIcon();
        }
    }

    private void ToggleZenMode()
    {
        if (IsAnyFullscreen || _isMiniPlayer)
        {
            return;
        }

        _isZenMode = !_isZenMode;
        if (_isZenMode)
        {
            _drawerHost.CloseDrawer();
            _leftRail.Visible = false;
            _titleBar.Visible = false;
            _chromeRevealOverlay.StartMonitoring(this, "Tampilkan Toolbar (Esc)", flashNow: true);
        }
        else
        {
            _titleBar.Visible = true;
            _leftRail.Visible = true;
            _chromeRevealOverlay.StopMonitoring();
        }
        _btnZen.IsActive = _isZenMode;
    }

    private async Task<bool> AddCurrentVideoBookmarkAsync(string note)
    {
        var info = await _hostService.GetCurrentVideoInfoAsync();
        if (info is null || string.IsNullOrWhiteSpace(info.VideoId))
        {
            ShowRamBanner("Buka video dulu", Theme.AccentAmber);
            return false;
        }

        var item = new VideoBookmark(
            Id: Guid.NewGuid().ToString("N")[..10],
            VideoId: info.VideoId,
            Title: string.IsNullOrWhiteSpace(info.Title) ? info.VideoId : info.Title,
            Channel: info.Channel,
            TimestampSeconds: info.CurrentTime,
            Note: note,
            CreatedAt: DateTimeOffset.UtcNow);

        _bookmarks.Add(item);
        SaveBookmarksSafe();
        ShowRamBanner("Bookmark disimpan", Theme.AccentGreen);
        return true;
    }

    private async Task CaptureScreenshotAsync()
    {
        var bytes = await _hostService.CaptureFramePngAsync();
        if (bytes is null || bytes.Length == 0)
        {
            ShowRamBanner("Gagal screenshot", Theme.AccentAmber);
            return;
        }

        var dir = GetScreenshotsDirectory();
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"YTLite_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
        await File.WriteAllBytesAsync(path, bytes);

        try
        {
            using var ms = new MemoryStream(bytes);
            using var img = Image.FromStream(ms);
            Clipboard.SetImage(img);
        }
        catch
        {
            // Clipboard failure is non-fatal; PNG is saved to disk.
        }

        ShowRamBanner("Screenshot PNG!", Theme.AccentGreen);
    }

    private static string GetScreenshotsDirectory() =>
        Path.Combine(AppContext.BaseDirectory, "Data", "Screenshots");

    private static void OpenFolder(string dir)
    {
        Directory.CreateDirectory(dir);
        Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
    }

    private async Task TrimRamAsync()
    {
        await _hostService.TrimMemoryAsync();
        if (!IsDisposed)
        {
            ShowRamBanner("RAM Bersih", Theme.AccentGreen);
        }
    }

    private void ShowRamBanner(string text, Color dotColor)
    {
        _ramOverrideText = text;
        _ramToastUntil = DateTimeOffset.UtcNow.AddSeconds(2.5);
        _pillRam.Text = text;
        _pillRam.StatusDotColor = dotColor;
    }

    private async Task ConfirmAndLogoutAsync()
    {
        var answer = MessageBox.Show(
            this,
            "Reset seluruh sesi dan keluar dari akun Google/YouTube di YTLite?",
            "Reset Sesi / Logout Total",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (answer != DialogResult.Yes)
        {
            return;
        }

        await _hostService.ClearSessionAndLogoutAsync();
    }

    private async Task RefreshRamLabelAsync()
    {
        if (_measuringRam || IsDisposed || DateTimeOffset.UtcNow < _ramToastUntil)
        {
            return;
        }

        _ramOverrideText = null;
        _measuringRam = true;
        try
        {
            var browserPid = _hostService.BrowserProcessId;
            var mb = await Task.Run(() => MemoryMonitor.GetTotalMemoryMegabytes(browserPid));
            if (!IsDisposed && DateTimeOffset.UtcNow >= _ramToastUntil && _ramOverrideText is null)
            {
                _pillRam.Text = $"RAM {mb}M";
                _pillRam.StatusDotColor = null;
            }
        }
        finally
        {
            _measuringRam = false;
        }
    }

    private async Task EvaluateIdleSuspendAsync()
    {
        if (_checkingIdleSuspend || IsDisposed)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        if (!_idleTracker.ShouldSuspend(now))
        {
            return;
        }

        _checkingIdleSuspend = true;
        try
        {
            var actuallyPlaying = await _hostService.QueryIsPlayingAsync();
            if (IsDisposed || !_idleTracker.IsInTray)
            {
                return;
            }

            now = DateTimeOffset.UtcNow;
            if (actuallyPlaying)
            {
                _idleTracker.SetPlaying(true, now);
                return;
            }

            if (_idleTracker.ShouldSuspend(now) && await _hostService.TrySuspendAsync())
            {
                if (!_idleTracker.IsInTray)
                {
                    _hostService.Resume();
                    return;
                }

                if (_idleTracker.MarkSuspended())
                {
                    AppLogger.Info("Suspended idle WebView2 renderer while in tray.");
                }
            }
        }
        finally
        {
            _checkingIdleSuspend = false;
        }
    }

    private async Task TickSleepTimerAsync()
    {
        if (!_sleepTimer.IsActive || IsDisposed)
        {
            return;
        }

        if (_drawerHost.ActivePanelId == "sleep-timer")
        {
            _sleepTimerPanel.RefreshStatus();
        }

        var triggered = _sleepTimer.TryTriggerOnTick(DateTimeOffset.UtcNow);
        if (triggered is SleepTimerAction act)
        {
            await ExecuteSleepActionAsync(act);
        }
    }

    private async Task ExecuteSleepActionAsync(SleepTimerAction action)
    {
        _sleepTimerPanel.RefreshStatus();
        UpdateStatusIndicators();

        if (action == SleepTimerAction.PauseVideo)
        {
            await _hostService.ExecuteCommandAsync("pauseVideo");
            ShowRamBanner("Sleep: Pause", Theme.AccentAmber);
            return;
        }

        _explicitExit = true;
        Close();
    }

    private void ShowCommandPalette()
    {
        if (_paletteOpen || IsDisposed)
        {
            return;
        }

        _paletteOpen = true;
        try
        {
            var commands = BuildPaletteCommands();
            using var palette = new CommandPaletteForm(commands, _bookmarks, ExecutePaletteItem);
            palette.ShowDialog(this);
        }
        finally
        {
            _paletteOpen = false;
            FocusWebView();
        }
    }

    private IReadOnlyList<PaletteItem> BuildPaletteCommands() =>
    [
        new("nav.home", "Beranda YouTube", "Buka halaman utama YouTube", PaletteItemKind.Navigate, HomeUrl),
        new("nav.subs", "Subscription", "Feed channel yang diikuti", PaletteItemKind.Navigate, SubsUrl),
        new("nav.history", "Histori Tontonan", "Lihat video yang pernah ditonton", PaletteItemKind.Navigate, HistoryUrl),
        new("nav.wl", "Tonton Nanti (Watch Later)", "Playlist Watch Later", PaletteItemKind.Navigate, WatchLaterUrl),
        new("panel.vf", "Studio Filter Gambar Video", "Sharpen HD, brightness, contrast, gamma, preset", PaletteItemKind.Command, "panel:video-filters"),
        new("panel.cf", "Filter Konten, Keyword & Adblock", "Shorts, SponsorBlock, blokir keyword/channel, CSS", PaletteItemKind.Command, "panel:content-adblock"),
        new("panel.pt", "Pemutar, Codec (VP9/AV1/H.264) & Booster", "Perbaiki kualitas 1080p, Volume 300%, speed, A-B loop", PaletteItemKind.Command, "panel:player-tools"),
        new("panel.bm", "Bookmark Timestamp Lokal", "Simpan & buka bookmark video lokal", PaletteItemKind.Command, "panel:bookmarks"),
        new("panel.sleep", "Sleep Timer", "Atur timer pause otomatis atau tutup aplikasi", PaletteItemKind.Command, "panel:sleep-timer"),
        new("panel.sys", "Pengaturan Sistem", "Efek berat, tray, folder, logout", PaletteItemKind.Command, "panel:system-settings"),
        new("cmd.adblock", "Toggle Adblock", "Aktif/nonaktifkan pemblokir iklan & uBlock", PaletteItemKind.Command, "cmd:toggle-adblock"),
        new("cmd.ublock", "Buka Dashboard uBlock Origin Lite", "Kelola filter & aturan resmi uBlock Origin MV3", PaletteItemKind.Command, "cmd:ublock-dashboard"),
        new("cmd.fullscreen", "Toggle Fullscreen (Layar Penuh)", "F11 / Esc untuk keluar", PaletteItemKind.Command, "cmd:fullscreen"),
        new("cmd.mini", "Toggle Mini-Player Always-on-Top", "Ctrl+Shift+M", PaletteItemKind.Command, "cmd:mini-player"),
        new("cmd.zen", "Toggle Zen Mode", "Sembunyikan chrome UI (Ctrl+Shift+T)", PaletteItemKind.Command, "cmd:zen-mode"),
        new("cmd.shot", "Screenshot Frame Video PNG", "Ctrl+Shift+S", PaletteItemKind.Command, "cmd:screenshot"),
        new("cmd.ram", "Hemat RAM Sekarang", "Bersihkan cache tanpa keluar akun", PaletteItemKind.Command, "cmd:trim-ram")
    ];

    private void ExecutePaletteItem(PaletteItem item)
    {
        switch (item.Kind)
        {
            case PaletteItemKind.OpenUrl:
            case PaletteItemKind.SearchYouTube:
            case PaletteItemKind.Navigate:
            case PaletteItemKind.Bookmark:
                _hostService.Core?.Navigate(item.Payload);
                break;

            case PaletteItemKind.Command:
                switch (item.Payload)
                {
                    case "panel:video-filters": ToggleDrawer("video-filters", "Studio Filter Gambar Video", _videoFilterPanel); break;
                    case "panel:content-adblock": ToggleDrawer("content-adblock", "Filter Konten & Adblock", _contentAdblockPanel); break;
                    case "panel:player-tools": ToggleDrawer("player-tools", "Pemutar, Codec & Audio", _playerToolsPanel); break;
                    case "panel:bookmarks": ToggleDrawer("bookmarks", "Bookmark Timestamp Lokal", _bookmarksPanel); break;
                    case "panel:sleep-timer": ToggleDrawer("sleep-timer", "Sleep Timer", _sleepTimerPanel); break;
                    case "panel:system-settings": ToggleDrawer("system-settings", "Pengaturan Sistem", _systemSettingsPanel); break;
                    case "cmd:toggle-adblock":
                        _settings.AdblockEnabled = !_settings.AdblockEnabled;
                        _contentAdblockPanel.SyncAdblockToggle();
                        _ = RunSafeAsync(() => ApplyFullSettingsAsync(reloadIfCodecChanged: false), "PaletteToggleAdblock");
                        break;
                    case "cmd:ublock-dashboard":
                        OpenUBlockDashboard();
                        break;
                    case "cmd:fullscreen":
                        ToggleAppFullscreen();
                        break;
                    case "cmd:mini-player":
                        _ = RunSafeAsync(ToggleMiniPlayerAsync, "PaletteMiniPlayer");
                        break;
                    case "cmd:zen-mode":
                        ToggleZenMode();
                        break;
                    case "cmd:screenshot":
                        _ = RunSafeAsync(CaptureScreenshotAsync, "PaletteScreenshot");
                        break;
                    case "cmd:trim-ram":
                        _ = RunSafeAsync(TrimRamAsync, "PaletteTrimRam");
                        break;
                }
                break;
        }
    }

    private void OnFormResize(object? sender, EventArgs e)
    {
        if (_transitioningFullscreen)
        {
            return;
        }

        if (WindowState != FormWindowState.Minimized)
        {
            _lastNonMinimizedMaximized = WindowState == FormWindowState.Maximized;
        }
        UpdateBorderPadding();
        UpdateWindowMaxButtonIcon();
        if (WindowState == FormWindowState.Minimized && _settings.MinimizeToTray && !IsAnyFullscreen && !_isMiniPlayer)
        {
            HideToTray();
        }
    }

    private void HideToTray()
    {
        _wasMaximizedBeforeTray = _lastNonMinimizedMaximized;
        _ramTimer.Stop();
        ShowInTaskbar = false;
        Hide();
        _idleTracker.SetInTray(true, DateTimeOffset.UtcNow);
    }

    private void RestoreFromTrayAndFocus()
    {
        _hostService.Resume();
        _idleTracker.SetInTray(false, DateTimeOffset.UtcNow);
        _idleTracker.MarkResumed(DateTimeOffset.UtcNow);

        ShowInTaskbar = true;
        Show();
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = _wasMaximizedBeforeTray ? FormWindowState.Maximized : FormWindowState.Normal;
        }

        _ramTimer.Start();
        UpdateBorderPadding();
        UpdateWindowMaxButtonIcon();
        NativeWindowHelper.BringWindowToFront(Handle);
        FocusWebView();
    }

    private void OnMainFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && _settings.CloseToTray && !_explicitExit)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        if (IsAnyFullscreen)
        {
            _settings.Window = new WindowBounds(
                _savedBoundsBeforeFullscreen.X,
                _savedBoundsBeforeFullscreen.Y,
                _savedBoundsBeforeFullscreen.Width,
                _savedBoundsBeforeFullscreen.Height,
                _wasMaximizedBeforeFullscreen);
            NativeWindowHelper.SetTaskbarFullscreen(Handle, false);
        }
        else if (_isMiniPlayer)
        {
            _settings.Window = new WindowBounds(
                _savedBoundsBeforeMini.X,
                _savedBoundsBeforeMini.Y,
                _savedBoundsBeforeMini.Width,
                _savedBoundsBeforeMini.Height,
                _wasMaximizedBeforeMini);
        }
        else if (WindowState == FormWindowState.Minimized)
        {
            var r = RestoreBounds;
            _settings.Window = new WindowBounds(r.X, r.Y, r.Width, r.Height, _wasMaximizedBeforeTray);
        }
        else
        {
            var rect = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            _settings.Window = new WindowBounds(
                rect.X,
                rect.Y,
                rect.Width,
                rect.Height,
                WindowState == FormWindowState.Maximized);
        }

        _chromeRevealOverlay.StopMonitoring();
        SaveSettingsSafe();
        SaveBookmarksSafe();

        _ramTimer.Stop();
        _idleTimer.Stop();
        _sleepUiTimer.Stop();
        _settingsDebounceTimer.Stop();
        _activationCts.Cancel();
        _trayIcon.Visible = false;
    }

    private void SaveSettingsSafe()
    {
        try
        {
            SettingsStore.Save(_settingsPath, _settings);
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed saving settings", ex);
        }
    }

    private void SaveBookmarksSafe()
    {
        try
        {
            BookmarkStore.Save(_bookmarksPath, _bookmarks);
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed saving bookmarks", ex);
        }
    }

    private void FocusWebView()
    {
        if (!IsDisposed && !_webView.IsDisposed && _webView.Visible && !_paletteOpen)
        {
            _webView.Focus();
        }
    }

    private static async Task RunSafeAsync(Func<Task> action, string context)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Unhandled async UI error in {context}", ex);
        }
    }

    private void StartActivationListener()
    {
        if (_activateEvent is null)
        {
            return;
        }

        _activationListenerTask = Task.Run(() =>
        {
            WaitHandle[] handles = [_activateEvent, _activationCts.Token.WaitHandle];
            while (!_activationCts.IsCancellationRequested)
            {
                var idx = WaitHandle.WaitAny(handles);
                if (idx != 0)
                {
                    break;
                }

                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(RestoreFromTrayAndFocus);
                    }
                    catch
                    {
                        break;
                    }
                }
            }
        });
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.K))
        {
            ShowCommandPalette();
            return true;
        }

        if (keyData == (Keys.Control | Keys.Shift | Keys.M))
        {
            _ = RunSafeAsync(ToggleMiniPlayerAsync, "ShortcutMiniPlayer");
            return true;
        }

        if (keyData == Keys.F11)
        {
            _ = HandleGlobalHotkey("F11", hadDomFullscreen: false);
            return true;
        }

        if (keyData == (Keys.Control | Keys.Shift | Keys.T))
        {
            _ = HandleGlobalHotkey("CtrlShiftT", hadDomFullscreen: false);
            return true;
        }

        if (keyData == (Keys.Control | Keys.Shift | Keys.S))
        {
            _ = RunSafeAsync(CaptureScreenshotAsync, "ShortcutScreenshot");
            return true;
        }

        if (keyData == Keys.Escape)
        {
            if (HandleGlobalHotkey("Escape", hadDomFullscreen: false))
            {
                return true;
            }
        }

        if (keyData == (Keys.Alt | Keys.Left))
        {
            if (_webView.CoreWebView2 is not null && _webView.CanGoBack)
            {
                _webView.GoBack();
            }
            return true;
        }

        if (keyData == (Keys.Alt | Keys.Right))
        {
            if (_webView.CoreWebView2 is not null && _webView.CanGoForward)
            {
                _webView.GoForward();
            }
            return true;
        }

        if (keyData == Keys.F5)
        {
            if (_webView.CoreWebView2 is not null)
            {
                _webView.Reload();
            }
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _activationCts.Cancel();
            try
            {
                _activationListenerTask?.Wait(300);
            }
            catch
            {
                // Ignore timeout during shutdown.
            }
            _activationCts.Dispose();
            _ramTimer.Dispose();
            _idleTimer.Dispose();
            _sleepUiTimer.Dispose();
            _settingsDebounceTimer.Dispose();
            _trayIcon.Dispose();
            _chromeRevealOverlay.Dispose();
            _toolTip.Dispose();
            _appIcon.Dispose();
        }
        base.Dispose(disposing);
    }

    private Padding ScalePadding(int left, int top, int right, int bottom) =>
        new(
            LogicalToDeviceUnits(left),
            LogicalToDeviceUnits(top),
            LogicalToDeviceUnits(right),
            LogicalToDeviceUnits(bottom));

    private static string? TryExtractYouTubeVideoId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (string.Equals(uri.Host, "youtu.be", StringComparison.OrdinalIgnoreCase))
        {
            var seg = uri.AbsolutePath.Trim('/').Split('/')[0];
            return string.IsNullOrWhiteSpace(seg) ? null : seg;
        }

        var path = uri.AbsolutePath;
        if (path.Equals("/watch", StringComparison.OrdinalIgnoreCase))
        {
            var query = uri.Query.TrimStart('?');
            foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.StartsWith("v=", StringComparison.OrdinalIgnoreCase))
                {
                    var val = Uri.UnescapeDataString(part[2..]);
                    return string.IsNullOrWhiteSpace(val) ? null : val;
                }
            }
            return null;
        }

        var trimmed = path.Trim('/');
        if (trimmed.StartsWith("shorts/", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("live/", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("embed/", StringComparison.OrdinalIgnoreCase))
        {
            var parts = trimmed.Split('/', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 ? parts[1] : null;
        }

        return null;
    }
}
