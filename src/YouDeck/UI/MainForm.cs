using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using YouDeck.Core;
using YouDeck.Core.Bookmarks;
using YouDeck.Core.Commands;
using YouDeck.Core.Lifecycle;
using YouDeck.Core.Navigation;
using YouDeck.Core.Settings;
using YouDeck.Services;
using YouDeck.UI.Controls;
using YouDeck.UI.Panels;

namespace YouDeck.UI;

/// <summary>
/// YouDeck v3.0 — Multi-theme Windows 11 borderless YouTube + YouTube Music desktop studio
/// with live appearance/font/layout customization, 10-band WebAudio EQ, Video Filter Studio,
/// Dual Adblock + uBlock Origin Lite MV3, Floating Screenshot Toasts, and True Fullscreen.
/// </summary>
public sealed class MainForm : Form
{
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
    private readonly SegmentedSelector _modeSelector;
    private readonly VectorIconButton _btnPalette;
    private readonly VectorIconButton _pillAdblock;
    private readonly VectorIconButton _pillCodec;
    private readonly VectorIconButton _pillEq;
    private readonly VectorIconButton _pillRam;
    private readonly VectorIconButton _btnMiniPlayer;
    private readonly VectorIconButton _btnZen;
    private readonly VectorIconButton _btnWinMin;
    private readonly VectorIconButton _btnWinMax;
    private readonly VectorIconButton _btnWinClose;

    private readonly Panel _leftRail;
    private readonly Dictionary<VectorIconButton, string> _railLabels = [];
    private readonly VectorIconButton _railVideoFilters;
    private readonly VectorIconButton _railContentAdblock;
    private readonly VectorIconButton _railPlayerTools;
    private readonly VectorIconButton _railMusicStudio;
    private readonly VectorIconButton _railMusicLyrics;
    private readonly VectorIconButton _railBookmarks;
    private readonly VectorIconButton _railSleepTimer;
    private readonly VectorIconButton _railAppearance;
    private readonly VectorIconButton _railScreenshot;
    private readonly VectorIconButton _railRamTrim;
    private readonly VectorIconButton _railSettings;
    private readonly VectorIconButton _railAbout;

    private readonly DrawerHostPanel _drawerHost;
    private readonly VideoFilterPanel _videoFilterPanel;
    private readonly ContentAdblockPanel _contentAdblockPanel;
    private readonly PlayerToolsPanel _playerToolsPanel;
    private readonly MusicStudioPanel _musicStudioPanel;
    private readonly BookmarksPanel _bookmarksPanel;
    private readonly SleepTimerPanel _sleepTimerPanel;
    private readonly AppearanceStudioPanel _appearanceStudioPanel;
    private readonly SystemSettingsPanel _systemSettingsPanel;
    private readonly AboutPanel _aboutPanel;
    private readonly NowPlayingBar _musicDockBar;
    private readonly ToastNotificationForm _toastOverlay;

    private readonly WebView2 _webView;
    private readonly WebView2HostService _hostService;
    private readonly NotifyIcon _trayIcon;
    private readonly System.Windows.Forms.Timer _ramTimer;
    private readonly System.Windows.Forms.Timer _idleTimer;
    private readonly System.Windows.Forms.Timer _sleepUiTimer;
    private readonly System.Windows.Forms.Timer _settingsDebounceTimer;
    private readonly System.Windows.Forms.Timer _modeSwitchGuardTimer;

    private readonly EventWaitHandle? _activateEvent;
    private readonly CancellationTokenSource _activationCts = new();
    private Task? _activationListenerTask;

    private int _blockedAdsCount;
    private bool _explicitExit;
    private readonly ChromeRevealOverlayForm _chromeRevealOverlay;
    private readonly Dictionary<string, long> _lastHotkeyMs = new(StringComparer.Ordinal);
    private readonly WorkspaceModeCoordinator _modeCoordinator;
    private AppWorkspaceMode ActiveWorkspaceMode => _modeCoordinator.ActiveMode;
    private bool _isWebViewNavigating;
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
    private readonly string? _initialNavigateUrl;
    private readonly string? _captureShotPath;
    private System.Windows.Forms.Timer? _captureFailsafeTimer;
    private bool _captureTriggered;

    public MainForm(
        EventWaitHandle? activateEvent = null,
        string? initialUrl = null,
        string? initialPanelId = null,
        string? captureShotPath = null)
    {
        _captureShotPath = string.IsNullOrWhiteSpace(captureShotPath) ? null : Path.GetFullPath(captureShotPath);
        _activateEvent = activateEvent;
        var dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        _settingsPath = Path.Combine(dataDir, "settings.json");
        _bookmarksPath = Path.Combine(dataDir, "bookmarks.json");
        _settings = SettingsStore.Load(_settingsPath);
        _bookmarks = BookmarkStore.Load(_bookmarksPath);
        _lastCodecMode = _settings.CodecMode;

        var initialMode = _settings.Music.StartupMode;
        if (!string.IsNullOrWhiteSpace(initialUrl) &&
            WorkspaceModeCoordinator.TryClassifyUrl(initialUrl) is AppWorkspaceMode parsedMode)
        {
            _initialNavigateUrl = initialUrl.Trim();
            initialMode = parsedMode;
        }
        _modeCoordinator = new WorkspaceModeCoordinator(initialMode);
        if (_initialNavigateUrl is not null)
        {
            _modeCoordinator.RecordActualUrl(_initialNavigateUrl);
        }

        Theme.Apply(_settings.Appearance);
        _appIcon = IconFactory.CreateAppIcon();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.Sizable;
        Text = "YouDeck";
        Icon = _appIcon;
        BackColor = Theme.CanvasBg;
        ForeColor = Theme.TextPrimary;
        MinimumSize = LogicalToDeviceUnits(new Size(800, 500));
        ApplySavedWindowBounds();
        if (_captureShotPath is not null)
        {
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            WindowState = FormWindowState.Normal;
            Bounds = new Rectangle(40, 40, LogicalToDeviceUnits(1340), LogicalToDeviceUnits(820));
        }

        // 1. Unified Borderless Titlebar
        _titleBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(GetTitleBarHeightLogical()),
            BackColor = Theme.ChromeBg,
            Tag = ThemeBinder.RoleChrome,
            Padding = GetTitleBarPaddingForDensity()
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
            Size = LogicalToDeviceUnits(new Size(86, 28)),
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
                "YouDeck",
                font,
                new Rectangle(LogicalToDeviceUnits(22), 0, _brandBox.Width - LogicalToDeviceUnits(22), _brandBox.Height),
                Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
        _toolTip.SetToolTip(_brandBox, $"{AppMetadata.AppName} {AppMetadata.VersionTag} • Dibuat oleh {AppMetadata.AuthorName}");
        AttachWindowDrag(_brandBox);

        _btnBack = CreateTitleIconButton(VectorIcon.Back, 28, "Kembali (Alt+Left)");
        _btnForward = CreateTitleIconButton(VectorIcon.Forward, 28, "Maju (Alt+Right)");
        _btnReload = CreateTitleIconButton(VectorIcon.Reload, 28, "Muat Ulang (F5)");
        _btnBack.Enabled = false;
        _btnForward.Enabled = false;

        _modeSelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(146, 26)),
            AutoSelectOnClick = false,
            Margin = ScalePadding(4, 1, 2, 0)
        };
        _modeSelector.SetOptions(
            [("youtube", "YouTube"), ("music", "YT Music")],
            ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic ? "music" : "youtube");
        _modeSelector.OptionClicked += (_, key) =>
        {
            RequestWorkspaceModeSwitch(key == "music" ? AppWorkspaceMode.YouTubeMusic : AppWorkspaceMode.YouTube);
        };
        _toolTip.SetToolTip(_modeSelector, "Pindah cepat YouTube ↔ YouTube Music (Ctrl+1 / Ctrl+2)");

        _btnPalette = ThemeBinder.BindFont(new VectorIconButton
        {
            Text = "Cari / Perintah  Ctrl+K",
            IconKind = VectorIcon.Search,
            Size = LogicalToDeviceUnits(new Size(170, 26)),
            IconSizeLogical = 13,
            CornerRadiusLogical = 6,
            Margin = ScalePadding(6, 1, 6, 0)
        }, 8.25f);
        _toolTip.SetToolTip(_btnPalette, "Buka Command Palette, cari YouTube, atau tempel URL (Ctrl+K)");

        _titleLabel = ThemeBinder.BindFont(new Label
        {
            Dock = DockStyle.Fill,
            Text = string.Empty,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextMuted,
            Tag = ThemeBinder.RoleTextMuted,
            AutoEllipsis = true,
            Padding = ScalePadding(6, 0, 6, 0)
        }, 8.25f);
        AttachWindowDrag(_titleLabel);

        _titleLeftFlow.Controls.AddRange([_brandBox, _btnBack, _btnForward, _btnReload, _modeSelector, _btnPalette]);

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
        _pillEq = CreateTitlePill("EQ Flat", VectorIcon.Equalizer, 84, "Studio 10-Band Equalizer & Musik");
        _pillRam = CreateTitlePill("RAM --", VectorIcon.RamTrim, 88, "Klik untuk Hemat RAM tanpa keluar akun");
        _btnMiniPlayer = CreateTitleIconButton(VectorIcon.MiniPlayer, 28, "Mini-Player Always-on-Top (Ctrl+Shift+M)");
        _btnZen = CreateTitleIconButton(VectorIcon.Zen, 28, "Mode Zen / Sembunyikan Toolbar (Ctrl+Shift+T • Arahkan mouse ke atas atau tekan Esc)");

        _btnWinMin = CreateWindowCaptionButton(VectorIcon.WinMin, false, "Minimize");
        _btnWinMax = CreateWindowCaptionButton(VectorIcon.WinMax, false, "Maximize / Restore");
        _btnWinClose = CreateWindowCaptionButton(VectorIcon.WinClose, true, "Tutup");

        _titleRightFlow.Controls.AddRange([
            _pillAdblock,
            _pillCodec,
            _pillEq,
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

        // 2. Navigation & Studio Rail (configurable Left/Right/Hidden, Compact/Expanded)
        _leftRail = new Panel
        {
            Dock = DockStyle.Left,
            Width = LogicalToDeviceUnits(52),
            BackColor = Theme.ChromeBg,
            Tag = ThemeBinder.RoleChrome,
            Padding = ScalePadding(4, 6, 4, 6)
        };
        _leftRail.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            var x = _leftRail.Dock == DockStyle.Right ? 0 : _leftRail.Width - 1;
            e.Graphics.DrawLine(pen, x, 0, x, _leftRail.Height);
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

        _railVideoFilters = CreateRailButton(VectorIcon.VideoFilters, "Filter Video", "Studio Filter Video (Sharpen, Warna, Preset)");
        _railContentAdblock = CreateRailButton(VectorIcon.Shield, "Adblock & Konten", "Filter Konten, Keyword, uBlock Origin Lite & Adblock");
        _railPlayerTools = CreateRailButton(VectorIcon.PlayerTools, "Pemutar & Codec", "Pemutar, Codec 1080p/4K, Audio Booster & A-B Loop");
        _railMusicStudio = CreateRailButton(VectorIcon.Equalizer, "Musik & EQ", "Studio YT Music, Equalizer 10-Band & Lirik");
        _railMusicLyrics = CreateRailButton(VectorIcon.Lyrics, "Lirik", "Buka Tab Lirik YouTube Music");
        _railBookmarks = CreateRailButton(VectorIcon.Bookmark, "Bookmark", "Bookmark & Catatan Timestamp Lokal");
        _railSleepTimer = CreateRailButton(VectorIcon.SleepTimer, "Sleep Timer", "Sleep Timer");
        _railAppearance = CreateRailButton(VectorIcon.Palette, "Tema & Layout", "Tema, Warna, Font & Modifikasi Layout");

        railTopFlow.Controls.AddRange([
            _railVideoFilters,
            _railContentAdblock,
            _railPlayerTools,
            _railMusicStudio,
            _railMusicLyrics,
            _railBookmarks,
            _railSleepTimer,
            _railAppearance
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

        _railScreenshot = CreateRailButton(VectorIcon.Camera, "Screenshot", "Screenshot Frame PNG (Ctrl+Shift+S)");
        _railRamTrim = CreateRailButton(VectorIcon.RamTrim, "Hemat RAM", "Hemat RAM (Tetap Login)");
        _railSettings = CreateRailButton(VectorIcon.Settings, "Pengaturan", "Pengaturan Sistem & Pintasan");
        _railAbout = CreateRailButton(VectorIcon.Info, "Tentang", $"Tentang {AppMetadata.AppName} {AppMetadata.VersionTag} & Cek Pembaruan");

        railBottomFlow.Controls.AddRange([_railScreenshot, _railRamTrim, _railSettings, _railAbout]);
        _leftRail.Controls.Add(railBottomFlow);
        _leftRail.Controls.Add(railTopFlow);

        // 3. Main WebView2 & Host Service
        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Theme.CanvasBg
        };
        _hostService = new WebView2HostService(_webView);

        // 4. Studio Drawer & Panels + Music Dock + Floating Toast
        _drawerHost = new DrawerHostPanel();
        _drawerHost.DrawerClosed += (_, _) =>
        {
            UpdateRailActiveStates();
            FocusWebView();
        };

        _musicDockBar = new NowPlayingBar(
            onPrev: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicPrev"), "DockPrev"),
            onPlayPause: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicTogglePlay"), "DockPlay"),
            onNext: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicNext"), "DockNext"),
            onLike: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicToggleLike"), "DockLike"),
            onDislike: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicToggleDislike"), "DockDislike"),
            onShuffle: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicToggleShuffle"), "DockShuffle"),
            onRepeat: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicToggleRepeat"), "DockRepeat"),
            onOpenLyrics: () => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicOpenLyricsTab"), "DockLyrics"),
            onOpenEq: OpenMusicStudioDrawer);
        _musicDockBar.SetEqIndicator(!_settings.AudioEq.IsNeutral);

        _toastOverlay = new ToastNotificationForm();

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
            onOpenExtensionsFolder: () => OpenFolder(Path.Combine(AppContext.BaseDirectory, "Data", "Extensions")),
            onLogout: () => _ = RunSafeAsync(ConfirmAndLogoutAsync, "Logout"),
            onOpenAbout: OpenAboutDrawer);

        _aboutPanel = new AboutPanel(
            onOpenExternalUrl: OpenExternalUrl,
            onVersionCopied: () => _toastOverlay.ShowNotice(
                this,
                "Info Versi Disalin",
                AppMetadata.BuildDiagnosticSummary(),
                Theme.AccentGreen,
                GetToastBottomOffsetLogical()));

        _musicStudioPanel = new MusicStudioPanel(
            _settings.AudioEq,
            _settings.Music,
            onLiveEqChanged: () =>
            {
                _musicDockBar.SetEqIndicator(!_settings.AudioEq.IsNeutral);
                UpdateRailActiveStates();
                _ = RunSafeAsync(() => _hostService.ApplyLiveAudioEqOnlyAsync(_settings.AudioEq), "LiveEqChanged");
                ScheduleDebouncedSettingsCommit();
            },
            onLiveMusicChanged: () =>
            {
                _ = RunSafeAsync(() => _hostService.ApplyLiveMusicOnlyAsync(_settings.Music), "LiveMusicChanged");
                ScheduleDebouncedSettingsCommit();
            },
            onToggleDockVisibility: () =>
            {
                UpdateMusicDockVisibility();
                ScheduleDebouncedSettingsCommit();
            },
            onRunMusicCmd: cmd => RunSafeAsync(() => _hostService.ExecuteCommandAsync(cmd), $"MusicCmd:{cmd}"));

        _appearanceStudioPanel = new AppearanceStudioPanel(
            _settings.Appearance,
            onThemeOrFontChanged: () => ApplyThemeAndFontChange(commitSettings: true),
            onLayoutChanged: () => ApplyLayoutChange(commitSettings: true),
            onPageAppearanceLive: () =>
            {
                _ = RunSafeAsync(() => _hostService.ApplyLiveAppearanceOnlyAsync(_settings), "LivePageAppearance");
                ScheduleDebouncedSettingsCommit();
            });

        _drawerHost.RegisterPanels(
            _videoFilterPanel,
            _contentAdblockPanel,
            _playerToolsPanel,
            _musicStudioPanel,
            _bookmarksPanel,
            _sleepTimerPanel,
            _appearanceStudioPanel,
            _systemSettingsPanel,
            _aboutPanel);

        // Dock order back-to-front: _titleBar -> _leftRail -> _musicDockBar -> _drawerHost -> _webView
        Controls.Add(_webView);
        Controls.Add(_drawerHost);
        Controls.Add(_musicDockBar);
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
        _hostService.MusicStateReceived += (_, snap) =>
        {
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(() =>
                {
                    if (IsDisposed) return;
                    _musicDockBar.UpdateState(snap);
                    _musicStudioPanel.UpdateNowPlaying(snap);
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

        _modeSwitchGuardTimer = new System.Windows.Forms.Timer { Interval = 1800 };
        _modeSwitchGuardTimer.Tick += (_, _) =>
        {
            _modeSwitchGuardTimer.Stop();
            if (!IsDisposed && _modeCoordinator.PendingMode is not null && !_isWebViewNavigating)
            {
                _modeCoordinator.CancelPendingAndSync(_hostService.Core?.Source);
                ApplyWorkspaceModeChrome();
            }
        };

        WireEvents();
        ApplyLayoutChange(commitSettings: false);
        UpdateBorderPadding();
        UpdateWindowMaxButtonIcon();
        UpdateStatusIndicators();
        if (!string.IsNullOrWhiteSpace(initialPanelId))
        {
            OpenPanelById(initialPanelId.Trim());
        }
        if (_captureShotPath is not null)
        {
            _captureFailsafeTimer = new System.Windows.Forms.Timer { Interval = 22_000 };
            _captureFailsafeTimer.Tick += (_, _) =>
            {
                _captureFailsafeTimer?.Stop();
                if (IsDisposed || _captureTriggered)
                {
                    return;
                }

                _captureTriggered = true;
                _ = RunSafeAsync(() => CaptureCompositeShowcaseAndExitAsync(_captureShotPath, waitBeforeCaptureMs: 500), "CaptureShowcaseFailsafe");
            };
            _captureFailsafeTimer.Start();
        }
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
        var btn = ThemeBinder.BindFont(new VectorIconButton
        {
            Text = text,
            IconKind = icon,
            Size = LogicalToDeviceUnits(new Size(widthLogical, 26)),
            IconSizeLogical = 13,
            CornerRadiusLogical = 6,
            Margin = ScalePadding(2, 1, 2, 0)
        }, 7.75f, FontStyle.Regular, isMono: true);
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

    private VectorIconButton CreateRailButton(VectorIcon icon, string shortLabel, string tooltip)
    {
        var btn = ThemeBinder.BindFont(new VectorIconButton
        {
            IconKind = icon,
            Size = LogicalToDeviceUnits(new Size(42, 30)),
            IconSizeLogical = 16,
            CornerRadiusLogical = 6,
            ShowLeftActiveBar = true,
            ShowBorder = false,
            Margin = ScalePadding(1, 1, 1, 1)
        }, 8.25f);
        _railLabels[btn] = shortLabel;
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

        var openItem = new ToolStripMenuItem("Buka YouDeck");
        openItem.Click += (_, _) => RestoreFromTrayAndFocus();

        var ytItem = new ToolStripMenuItem("Mode YouTube");
        ytItem.Click += (_, _) => { RestoreFromTrayAndFocus(); RequestWorkspaceModeSwitch(AppWorkspaceMode.YouTube); };

        var ytmItem = new ToolStripMenuItem("Mode YT Music");
        ytmItem.Click += (_, _) => { RestoreFromTrayAndFocus(); RequestWorkspaceModeSwitch(AppWorkspaceMode.YouTubeMusic); };

        var playItem = new ToolStripMenuItem("Play / Pause Musik");
        playItem.Click += (_, _) => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicTogglePlay"), "TrayPlayPause");

        var nextItem = new ToolStripMenuItem("Lagu Berikutnya");
        nextItem.Click += (_, _) => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicNext"), "TrayNext");

        var prevItem = new ToolStripMenuItem("Lagu Sebelumnya");
        prevItem.Click += (_, _) => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicPrev"), "TrayPrev");

        var trimItem = new ToolStripMenuItem("Hemat RAM");
        trimItem.Click += async (_, _) => await RunSafeAsync(TrimRamAsync, "TrayTrimRam");

        var aboutItem = new ToolStripMenuItem($"Tentang {AppMetadata.AppName} ({AppMetadata.VersionTag})");
        aboutItem.Click += (_, _) => { RestoreFromTrayAndFocus(); OpenAboutDrawer(); };

        var exitItem = new ToolStripMenuItem("Keluar");
        exitItem.Click += (_, _) =>
        {
            _explicitExit = true;
            Close();
        };

        trayMenu.Items.AddRange([
            openItem,
            new ToolStripSeparator(),
            ytItem,
            ytmItem,
            playItem,
            nextItem,
            prevItem,
            new ToolStripSeparator(),
            trimItem,
            aboutItem,
            exitItem
        ]);

        var tray = new NotifyIcon
        {
            Icon = _appIcon,
            Text = $"{AppMetadata.AppName} {AppMetadata.VersionTag}",
            Visible = true,
            ContextMenuStrip = trayMenu
        };
        tray.DoubleClick += (_, _) => RestoreFromTrayAndFocus();
        return tray;
    }

    private void WireEvents()
    {
        HandleCreated += (_, _) => NativeWindowHelper.ApplyWindows11Chrome(Handle, !Theme.IsLightTheme, Theme.BorderHairline);
        Shown += async (_, _) => await RunSafeAsync(InitializeBrowserAsync, "InitializeBrowserAsync");
        Activated += (_, _) =>
        {
            if (!IsDisposed && _modeCoordinator.PendingMode is not null && !_isWebViewNavigating)
            {
                _modeSwitchGuardTimer.Stop();
                _modeSwitchGuardTimer.Interval = 220;
                _modeSwitchGuardTimer.Start();
            }
        };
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
        _pillEq.Click += (_, _) => OpenMusicStudioDrawer();
        _pillRam.Click += async (_, _) => { await RunSafeAsync(TrimRamAsync, "PillTrimRam"); FocusWebView(); };

        _btnMiniPlayer.Click += async (_, _) => { await RunSafeAsync(ToggleMiniPlayerAsync, "ToggleMiniPlayer"); FocusWebView(); };
        _btnZen.Click += (_, _) => { ToggleZenMode(); FocusWebView(); };

        _btnWinMin.Click += (_, _) => WindowState = FormWindowState.Minimized;
        _btnWinMax.Click += (_, _) => ToggleMaximize();
        _btnWinClose.Click += (_, _) => Close();

        _railVideoFilters.Click += (_, _) => ToggleDrawer("video-filters", "Studio Filter Gambar Video", _videoFilterPanel);
        _railContentAdblock.Click += (_, _) => ToggleDrawer(
            "content-adblock",
            ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic ? "Adblock & uBlock Origin Lite" : "Filter Konten & Adblock",
            _contentAdblockPanel);
        _railPlayerTools.Click += (_, _) => ToggleDrawer("player-tools", "Pemutar, Codec & Audio", _playerToolsPanel);
        _railMusicStudio.Click += (_, _) => OpenMusicStudioDrawer();
        _railMusicLyrics.Click += (_, _) => _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicOpenLyricsTab"), "RailMusicLyrics");
        _railBookmarks.Click += (_, _) => ToggleDrawer("bookmarks", "Bookmark Timestamp Lokal", _bookmarksPanel);
        _railSleepTimer.Click += (_, _) => ToggleDrawer("sleep-timer", "Sleep Timer", _sleepTimerPanel);
        _railAppearance.Click += (_, _) => ToggleDrawer("appearance-studio", "Tema, Warna, Font & Layout", _appearanceStudioPanel);

        _railScreenshot.Click += async (_, _) => { await RunSafeAsync(CaptureScreenshotAsync, "RailScreenshot"); FocusWebView(); };
        _railRamTrim.Click += async (_, _) => { await RunSafeAsync(TrimRamAsync, "RailTrimRam"); FocusWebView(); };
        _railSettings.Click += (_, _) => ToggleDrawer("system-settings", "Pengaturan Sistem", _systemSettingsPanel);
        _railAbout.Click += (_, _) => OpenAboutDrawer();
    }

    private void OpenMusicStudioDrawer() =>
        ToggleDrawer("music-studio", "Studio YT Music & 10-Band EQ", _musicStudioPanel);

    private void OpenAboutDrawer() =>
        ToggleDrawer("about", $"Tentang {AppMetadata.AppName} {AppMetadata.VersionTag}", _aboutPanel);

    private static void OpenExternalUrl(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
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
                        Text = string.IsNullOrWhiteSpace(title) ? "YouDeck" : $"{title} - YouDeck";
                        _titleLabel.Text = string.IsNullOrWhiteSpace(title) ? string.Empty : title;
                    });
                }
            };

            core.NavigationStarting += (_, _) =>
            {
                if (IsDisposed)
                {
                    return;
                }
                _isWebViewNavigating = true;
            };

            core.SourceChanged += (_, _) =>
            {
                if (IsDisposed)
                {
                    return;
                }

                var source = core.Source;
                var vid = TryExtractYouTubeVideoId(source);
                if (!string.Equals(_lastNavigatedVideoId, vid, StringComparison.Ordinal))
                {
                    _lastNavigatedVideoId = vid;
                    _playerToolsPanel.ClearAbLoopDisplay();
                }

                if (_modeCoordinator.OnSourceCommitted(source))
                {
                    _modeSwitchGuardTimer.Stop();
                    ApplyWorkspaceModeChrome();
                }
                else
                {
                    SyncModeSelectorVisuals();
                }
            };

            core.NavigationCompleted += (_, e) =>
            {
                if (IsDisposed)
                {
                    return;
                }

                _isWebViewNavigating = false;
                _modeSwitchGuardTimer.Stop();
                if (_modeCoordinator.OnNavigationCompleted(core.Source))
                {
                    ApplyWorkspaceModeChrome();
                }
                else
                {
                    SyncModeSelectorVisuals();
                }

                if (_captureShotPath is not null
                    && !_captureTriggered
                    && e.IsSuccess
                    && WorkspaceModeCoordinator.TryClassifyUrl(core.Source) is not null)
                {
                    _captureTriggered = true;
                    _captureFailsafeTimer?.Stop();
                    _ = RunSafeAsync(() => CaptureCompositeShowcaseAndExitAsync(_captureShotPath, waitBeforeCaptureMs: 3500), "CaptureShowcase");
                }
            };

            core.NewWindowRequested += OnCoreNewWindowRequested;
            core.ContainsFullScreenElementChanged += OnContainsFullScreenElementChanged;

            _contentAdblockPanel.UpdateUBlockStatus(
                _hostService.IsUBlockOriginLoaded,
                _hostService.IsUBlockOriginEnabled,
                _hostService.UBlockOriginDisplayName);
            UpdateStatusIndicators();

            core.Navigate(_initialNavigateUrl ?? (ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic
                ? _modeCoordinator.LastMusicUrl
                : _modeCoordinator.LastYouTubeUrl));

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
                    "YouDeck",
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
        _toastOverlay.Dismiss();
        _titleBar.Visible = false;
        _leftRail.Visible = false;
        _musicDockBar.Visible = false;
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

        _lastNonMinimizedMaximized = WindowState == FormWindowState.Maximized;
        ApplyLayoutChange(commitSettings: false);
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
            _btnZen.IsActive = false;
            ApplyLayoutChange(commitSettings: false);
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

            case "SwitchYouTube":
                RequestWorkspaceModeSwitch(AppWorkspaceMode.YouTube);
                return true;

            case "SwitchMusic":
                RequestWorkspaceModeSwitch(AppWorkspaceMode.YouTubeMusic);
                return true;

            case "MusicPlayPause":
                _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicTogglePlay"), "HotkeyMusicPlayPause");
                return true;

            case "MusicNext":
                _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicNext"), "HotkeyMusicNext");
                return true;

            case "MusicPrev":
                _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicPrev"), "HotkeyMusicPrev");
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

        var eqActive = !_settings.AudioEq.IsNeutral;
        _pillEq.IsActive = eqActive;
        _pillEq.Text = eqActive ? "EQ ON" : "EQ Flat";
        _pillEq.StatusDotColor = eqActive ? Theme.AccentGreen : null;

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

        _railMusicStudio.IsActive = activeId == "music-studio";
        _railMusicStudio.StatusDotColor = !_settings.AudioEq.IsNeutral ? Theme.AccentGreen : null;

        _railBookmarks.IsActive = activeId == "bookmarks";
        _railSleepTimer.IsActive = activeId == "sleep-timer";
        _railSleepTimer.StatusDotColor = _sleepTimer.IsActive ? Theme.AccentAmber : null;
        _railAppearance.IsActive = activeId == "appearance-studio";
        _railAppearance.StatusDotColor = _settings.Appearance.UseCustomColors || _settings.Appearance.ThemePresetId != "obsidian"
            ? Theme.AccentRed
            : null;
        _railSettings.IsActive = activeId == "system-settings";
        _railAbout.IsActive = activeId == "about";
    }

    private void RequestWorkspaceModeSwitch(AppWorkspaceMode targetMode)
    {
        if (_isMiniPlayer && targetMode == AppWorkspaceMode.YouTubeMusic)
        {
            _ = RunSafeAsync(async () =>
            {
                await ToggleMiniPlayerAsync();
                RequestWorkspaceModeSwitch(AppWorkspaceMode.YouTubeMusic);
            }, "ExitMiniBeforeMusic");
            return;
        }

        var decision = _modeCoordinator.RequestSwitch(targetMode, _hostService.Core?.Source);
        SyncModeSelectorVisuals();

        switch (decision.Kind)
        {
            case WorkspaceSwitchKind.AbortPendingNavigation:
                _modeSwitchGuardTimer.Stop();
                try
                {
                    _hostService.Core?.Stop();
                }
                catch
                {
                    // Ignore stop failures when no navigation is active.
                }
                ApplyWorkspaceModeChrome();
                FocusWebView();
                break;

            case WorkspaceSwitchKind.NoOpSyncOnly:
                _modeSwitchGuardTimer.Stop();
                ApplyWorkspaceModeChrome();
                FocusWebView();
                break;

            case WorkspaceSwitchKind.Navigate when decision.TargetUrl is not null:
                if (_hostService.Core is null)
                {
                    _modeCoordinator.OnSourceCommitted(decision.TargetUrl);
                    ApplyWorkspaceModeChrome();
                    return;
                }

                _modeSwitchGuardTimer.Stop();
                _modeSwitchGuardTimer.Interval = 1800;
                _modeSwitchGuardTimer.Start();
                _hostService.Core.Navigate(decision.TargetUrl);
                FocusWebView();
                break;
        }
    }

    private void SyncModeSelectorVisuals()
    {
        _modeSelector.SelectedKey = ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic ? "music" : "youtube";
        _modeSelector.PendingKey = _modeCoordinator.PendingMode switch
        {
            AppWorkspaceMode.YouTubeMusic => "music",
            AppWorkspaceMode.YouTube => "youtube",
            _ => null
        };
    }

    private void ApplyWorkspaceModeChrome()
    {
        SuspendLayout();
        try
        {
            ApplyWorkspaceModeChromeCore();
        }
        finally
        {
            ResumeLayout(performLayout: true);
        }
    }

    private void ApplyWorkspaceModeChromeCore()
    {
        SyncModeSelectorVisuals();
        var isMusic = ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic;

        if (isMusic && _drawerHost.ActivePanelId is "video-filters" or "player-tools" or "bookmarks")
        {
            _drawerHost.CloseDrawer();
        }
        else if (!isMusic && _drawerHost.ActivePanelId is "music-studio")
        {
            _drawerHost.CloseDrawer();
        }

        _railVideoFilters.Visible = !isMusic;
        _railPlayerTools.Visible = !isMusic;
        _railBookmarks.Visible = !isMusic;
        _railScreenshot.Visible = !isMusic;
        _railMusicStudio.Visible = isMusic;
        _railMusicLyrics.Visible = isMusic;

        _railLabels[_railContentAdblock] = isMusic ? "Adblock" : "Adblock & Konten";
        _railContentAdblock.Text = _settings.Appearance.RailExpanded ? _railLabels[_railContentAdblock] : string.Empty;
        _toolTip.SetToolTip(
            _railContentAdblock,
            isMusic
                ? "Pemblokir Iklan & uBlock Origin Lite"
                : "Filter Konten, Keyword, uBlock Origin Lite & Adblock");

        var showPills = _settings.Appearance.ShowStatusPills && !_isMiniPlayer;
        _pillAdblock.Visible = showPills;
        _pillCodec.Visible = showPills && !isMusic;
        _pillEq.Visible = showPills && isMusic;
        _pillRam.Visible = showPills;
        _btnMiniPlayer.Visible = !isMusic || _isMiniPlayer;

        _toolTip.SetToolTip(
            _btnPalette,
            isMusic
                ? "Buka Command Palette, cari YT Music, atau tempel URL (Ctrl+K)"
                : "Buka Command Palette, cari YouTube, atau tempel URL (Ctrl+K)");

        _contentAdblockPanel.SetWorkspaceMode(ActiveWorkspaceMode);
        _appearanceStudioPanel.SetWorkspaceMode(ActiveWorkspaceMode);
        _sleepTimerPanel.SetWorkspaceMode(ActiveWorkspaceMode);

        UpdateMusicDockVisibility();
        UpdateStatusIndicators();
    }

    private void ApplyThemeAndFontChange(bool commitSettings)
    {
        Theme.Apply(_settings.Appearance);
        BackColor = Theme.CanvasBg;
        ForeColor = Theme.TextPrimary;
        _webView.DefaultBackgroundColor = Theme.CanvasBg;
        if (IsHandleCreated)
        {
            NativeWindowHelper.ApplyWindows11Chrome(Handle, !Theme.IsLightTheme, Theme.BorderHairline);
        }

        _titleBar.BackColor = Theme.ChromeBg;
        _leftRail.BackColor = Theme.ChromeBg;
        _musicDockBar.BackColor = Theme.ChromeBg;
        if (_trayIcon.ContextMenuStrip is { } trayMenu)
        {
            trayMenu.Renderer = Theme.CreateMenuRenderer();
            trayMenu.BackColor = Theme.MenuBg;
            trayMenu.ForeColor = Theme.TextPrimary;
        }

        ThemeBinder.RefreshTree(this);
        _chromeRevealOverlay.RefreshTheme();
        _contentAdblockPanel.RefreshTheme();
        _playerToolsPanel.RefreshTheme();
        _sleepTimerPanel.RefreshStatus();
        _brandBox.Invalidate();
        UpdateStatusIndicators();
        _ = RunSafeAsync(() => _hostService.ApplyLiveAppearanceOnlyAsync(_settings), "ApplyThemePageCss");
        if (commitSettings)
        {
            ScheduleDebouncedSettingsCommit();
        }
    }

    private void ApplyLayoutChange(bool commitSettings)
    {
        SuspendLayout();
        try
        {
            var ap = _settings.Appearance;
            var hideChrome = IsAnyFullscreen || _isZenMode;
            _titleBar.Visible = !hideChrome;
            if (!_isMiniPlayer)
            {
                _titleBar.Height = LogicalToDeviceUnits(GetTitleBarHeightLogical());
                _titleBar.Padding = GetTitleBarPaddingForDensity();
            }

            _modeSelector.Visible = !_isMiniPlayer;

            var showRail = ap.RailPosition != RailPosition.Hidden && !hideChrome && !_isMiniPlayer;
            _leftRail.Visible = showRail;
            if (showRail)
            {
                _leftRail.Dock = ap.RailPosition == RailPosition.Right ? DockStyle.Right : DockStyle.Left;
                _leftRail.Width = LogicalToDeviceUnits(ap.RailExpanded ? 168 : 52);
                foreach (var kv in _railLabels)
                {
                    kv.Key.Text = ap.RailExpanded ? kv.Value : string.Empty;
                    kv.Key.Size = LogicalToDeviceUnits(new Size(ap.RailExpanded ? 156 : 42, 30));
                }
                _leftRail.Invalidate();
            }

            _drawerHost.ConfigureLayout(
                ap.DrawerSide == DrawerDockSide.Left ? DockStyle.Left : DockStyle.Right,
                ap.DrawerWidth);

            ApplyWorkspaceModeChromeCore();
        }
        finally
        {
            ResumeLayout(performLayout: true);
        }

        if (commitSettings)
        {
            ScheduleDebouncedSettingsCommit();
        }
    }

    private void UpdateMusicDockVisibility()
    {
        _musicDockBar.Visible =
            ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic &&
            _settings.Music.ShowMusicDockBar &&
            !IsAnyFullscreen &&
            !_isZenMode &&
            !_isMiniPlayer;
    }

    private int GetTitleBarHeightLogical() => _settings.Appearance.TitleBarDensity switch
    {
        TitleBarDensity.Slim => 32,
        TitleBarDensity.Spacious => 44,
        _ => 38
    };

    private Padding GetTitleBarPaddingForDensity() => _settings.Appearance.TitleBarDensity switch
    {
        TitleBarDensity.Slim => ScalePadding(6, 2, 6, 2),
        TitleBarDensity.Spacious => ScalePadding(6, 8, 6, 8),
        _ => ScalePadding(6, 5, 6, 5)
    };

    private int GetToastBottomOffsetLogical() => _musicDockBar.Visible ? 64 : 18;

    private async Task ToggleMiniPlayerAsync()
    {
        if (IsAnyFullscreen || (!_isMiniPlayer && ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic))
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
                _btnZen.IsActive = false;
                _chromeRevealOverlay.StopMonitoring();
                _titleBar.Visible = true;
            }

            _drawerHost.CloseDrawer();
            _leftRail.Visible = false;
            _musicDockBar.Visible = false;
            _btnBack.Visible = false;
            _btnForward.Visible = false;
            _btnReload.Visible = false;
            _modeSelector.Visible = false;
            _btnPalette.Visible = false;
            _pillAdblock.Visible = false;
            _pillCodec.Visible = false;
            _pillEq.Visible = false;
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
            _btnBack.Visible = true;
            _btnForward.Visible = true;
            _btnReload.Visible = true;
            _modeSelector.Visible = true;
            _btnPalette.Visible = true;
            _btnZen.Visible = true;
            _btnWinMax.Visible = true;
            _btnMiniPlayer.IsActive = false;

            Bounds = _savedBoundsBeforeMini;
            if (_wasMaximizedBeforeMini)
            {
                WindowState = FormWindowState.Maximized;
            }
            ApplyLayoutChange(commitSettings: false);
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
            _musicDockBar.Visible = false;
            _chromeRevealOverlay.StartMonitoring(this, "Tampilkan Toolbar (Esc)", flashNow: true);
        }
        else
        {
            ApplyLayoutChange(commitSettings: false);
            _chromeRevealOverlay.StopMonitoring();
        }
        _btnZen.IsActive = _isZenMode;
    }

    private async Task<bool> AddCurrentVideoBookmarkAsync(string note)
    {
        var info = await _hostService.GetCurrentVideoInfoAsync();
        if (info is null || string.IsNullOrWhiteSpace(info.VideoId))
        {
            _toastOverlay.ShowNotice(this, "Buka Video Dulu", "Bookmark tersedia saat memutar video.", Theme.AccentAmber, GetToastBottomOffsetLogical());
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
        _toastOverlay.ShowNotice(this, "Bookmark Disimpan", $"{BookmarkStore.FormatTimestamp(item.TimestampSeconds)} • {item.Title}", Theme.AccentGreen, GetToastBottomOffsetLogical());
        return true;
    }

    private async Task CaptureScreenshotAsync()
    {
        var bytes = await _hostService.CaptureFramePngAsync();
        if (bytes is null || bytes.Length == 0)
        {
            _toastOverlay.ShowNotice(this, "Gagal Screenshot", "Tidak dapat mengambil gambar layar/video.", Theme.AccentAmber, GetToastBottomOffsetLogical());
            return;
        }

        var dir = GetScreenshotsDirectory();
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"YouDeck_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
        await File.WriteAllBytesAsync(path, bytes);

        var copiedToClipboard = false;
        try
        {
            using var ms = new MemoryStream(bytes);
            using var img = Image.FromStream(ms);
            Clipboard.SetImage(img);
            copiedToClipboard = true;
        }
        catch
        {
            // Clipboard failure is non-fatal; PNG is saved to disk.
        }

        if (!IsDisposed)
        {
            _toastOverlay.ShowScreenshotSaved(this, bytes, path, copiedToClipboard, GetToastBottomOffsetLogical());
            ShowRamBanner("Screenshot OK", Theme.AccentGreen);
        }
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
            _toastOverlay.ShowNotice(this, "RAM Dibersihkan", "Cache memori WebView2 dibersihkan tanpa keluar akun.", Theme.AccentGreen, GetToastBottomOffsetLogical());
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
            "Reset seluruh sesi dan keluar dari akun Google/YouTube di YouDeck?",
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
            var isMusic = ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic;
            var commands = BuildPaletteCommands();
            using var palette = new CommandPaletteForm(commands, _bookmarks, ExecutePaletteItem, isMusicMode: isMusic);
            palette.ShowDialog(this);
        }
        finally
        {
            _paletteOpen = false;
            FocusWebView();
        }
    }

    private IReadOnlyList<PaletteItem> BuildPaletteCommands()
    {
        var isMusic = ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic;
        var items = new List<PaletteItem>();

        if (isMusic)
        {
            items.Add(new("mode.yt", "Mode YouTube (Video)", "Pindah ke antarmuka utama YouTube (Ctrl+1)", PaletteItemKind.Command, "cmd:mode-youtube"));
            items.Add(new("panel.ym", "Studio YT Music & 10-Band EQ", "Equalizer 10-band, kompresor, lirik & fitur musik", PaletteItemKind.Command, "panel:music-studio"));
            items.Add(new("cmd.mplay", "Musik: Play / Pause", "Alt+Shift+P", PaletteItemKind.Command, "cmd:music-play"));
            items.Add(new("cmd.mnext", "Musik: Lagu Berikutnya", "Alt+Shift+Panah Kanan", PaletteItemKind.Command, "cmd:music-next"));
            items.Add(new("cmd.mlyrics", "Musik: Buka Tab Lirik", "Tampilkan lirik di YouTube Music", PaletteItemKind.Command, "cmd:music-lyrics"));
        }
        else
        {
            items.Add(new("mode.ytm", "Mode YouTube Music", "Pindah ke pemutar & library YouTube Music (Ctrl+2)", PaletteItemKind.Command, "cmd:mode-music"));
            items.Add(new("panel.vf", "Studio Filter Gambar Video", "Sharpen HD, brightness, contrast, gamma, preset", PaletteItemKind.Command, "panel:video-filters"));
            items.Add(new("panel.pt", "Pemutar, Codec (VP9/AV1/H.264) & Booster", "Perbaiki kualitas 1080p, Volume 300%, speed, A-B loop", PaletteItemKind.Command, "panel:player-tools"));
            items.Add(new("panel.bm", "Bookmark Timestamp Lokal", "Simpan & buka bookmark video lokal", PaletteItemKind.Command, "panel:bookmarks"));
            items.Add(new("cmd.mini", "Toggle Mini-Player Always-on-Top", "Ctrl+Shift+M", PaletteItemKind.Command, "cmd:mini-player"));
            items.Add(new("cmd.shot", "Screenshot Frame Video PNG", "Ctrl+Shift+S", PaletteItemKind.Command, "cmd:screenshot"));
        }

        items.Add(new("panel.cf", isMusic ? "Adblock & uBlock Origin Lite" : "Filter Konten, Keyword & Adblock", isMusic ? "Pemblokir iklan, uBlock MV3 & CSS kustom" : "Shorts, SponsorBlock, blokir keyword/channel, CSS", PaletteItemKind.Command, "panel:content-adblock"));
        items.Add(new("panel.ap", "Tema, Warna, Font & Layout", "Ubah tema preset/kustom, font, posisi panel & layout", PaletteItemKind.Command, "panel:appearance-studio"));
        items.Add(new("panel.sleep", "Sleep Timer", "Atur timer pause otomatis atau tutup aplikasi", PaletteItemKind.Command, "panel:sleep-timer"));
        items.Add(new("panel.sys", "Pengaturan Sistem", "Efek berat, tray, folder, logout", PaletteItemKind.Command, "panel:system-settings"));
        items.Add(new("panel.about", $"Tentang {AppMetadata.AppName} ({AppMetadata.VersionTag}) & Cek Update", $"Info pembuat ({AppMetadata.AuthorName}), versi & GitHub Releases", PaletteItemKind.Command, "panel:about"));
        items.Add(new("cmd.adblock", "Toggle Adblock", "Aktif/nonaktifkan pemblokir iklan & uBlock", PaletteItemKind.Command, "cmd:toggle-adblock"));
        items.Add(new("cmd.ublock", "Buka Dashboard uBlock Origin Lite", "Kelola filter & aturan resmi uBlock Origin MV3", PaletteItemKind.Command, "cmd:ublock-dashboard"));
        items.Add(new("cmd.fullscreen", "Toggle Fullscreen (Layar Penuh)", "F11 / Esc untuk keluar", PaletteItemKind.Command, "cmd:fullscreen"));
        items.Add(new("cmd.zen", "Toggle Zen Mode", "Sembunyikan chrome UI (Ctrl+Shift+T)", PaletteItemKind.Command, "cmd:zen-mode"));
        items.Add(new("cmd.ram", "Hemat RAM Sekarang", "Bersihkan cache tanpa keluar akun", PaletteItemKind.Command, "cmd:trim-ram"));

        return items;
    }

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
                    case "cmd:mode-youtube": RequestWorkspaceModeSwitch(AppWorkspaceMode.YouTube); break;
                    case "cmd:mode-music": RequestWorkspaceModeSwitch(AppWorkspaceMode.YouTubeMusic); break;
                    case var p when p.StartsWith("panel:", StringComparison.Ordinal):
                        OpenPanelById(p["panel:".Length..]);
                        break;
                    case "cmd:music-play": _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicTogglePlay"), "PaletteMusicPlay"); break;
                    case "cmd:music-next": _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicNext"), "PaletteMusicNext"); break;
                    case "cmd:music-lyrics": _ = RunSafeAsync(() => _hostService.ExecuteCommandAsync("musicOpenLyricsTab"), "PaletteMusicLyrics"); break;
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

    private void OpenPanelById(string panelId)
    {
        switch (panelId)
        {
            case "appearance-studio":
                ToggleDrawer("appearance-studio", "Tema, Warna, Font & Layout", _appearanceStudioPanel);
                break;
            case "music-studio":
                OpenMusicStudioDrawer();
                break;
            case "video-filters":
                ToggleDrawer("video-filters", "Studio Filter Gambar Video", _videoFilterPanel);
                break;
            case "content-adblock":
                ToggleDrawer(
                    "content-adblock",
                    ActiveWorkspaceMode == AppWorkspaceMode.YouTubeMusic ? "Adblock & uBlock Origin Lite" : "Filter Konten & Adblock",
                    _contentAdblockPanel);
                break;
            case "player-tools":
                ToggleDrawer("player-tools", "Pemutar, Codec & Audio", _playerToolsPanel);
                break;
            case "bookmarks":
                ToggleDrawer("bookmarks", "Bookmark Timestamp Lokal", _bookmarksPanel);
                break;
            case "sleep-timer":
                ToggleDrawer("sleep-timer", "Sleep Timer", _sleepTimerPanel);
                break;
            case "system-settings":
                ToggleDrawer("system-settings", "Pengaturan Sistem", _systemSettingsPanel);
                break;
            case "about":
                OpenAboutDrawer();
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
        _toastOverlay.Dismiss();
        SaveSettingsSafe();
        SaveBookmarksSafe();

        _ramTimer.Stop();
        _idleTimer.Stop();
        _sleepUiTimer.Stop();
        _settingsDebounceTimer.Stop();
        _modeSwitchGuardTimer.Stop();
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

        if (keyData == (Keys.Control | Keys.D1))
        {
            _ = HandleGlobalHotkey("SwitchYouTube", hadDomFullscreen: false);
            return true;
        }

        if (keyData == (Keys.Control | Keys.D2))
        {
            _ = HandleGlobalHotkey("SwitchMusic", hadDomFullscreen: false);
            return true;
        }

        if (keyData == (Keys.Alt | Keys.Shift | Keys.P))
        {
            _ = HandleGlobalHotkey("MusicPlayPause", hadDomFullscreen: false);
            return true;
        }

        if (keyData == (Keys.Alt | Keys.Shift | Keys.Right))
        {
            _ = HandleGlobalHotkey("MusicNext", hadDomFullscreen: false);
            return true;
        }

        if (keyData == (Keys.Alt | Keys.Shift | Keys.Left))
        {
            _ = HandleGlobalHotkey("MusicPrev", hadDomFullscreen: false);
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

    private async Task CaptureCompositeShowcaseAndExitAsync(string outputPath, int waitBeforeCaptureMs)
    {
        try
        {
            if (waitBeforeCaptureMs > 0)
            {
                await Task.Delay(waitBeforeCaptureMs);
            }

            if (IsDisposed)
            {
                return;
            }

            PerformLayout();
            Refresh();

            var width = Math.Max(1, ClientSize.Width);
            var height = Math.Max(1, ClientSize.Height);
            using var composite = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(composite);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.Clear(Theme.CanvasBg);

            if (_webView.CoreWebView2 is not null
                && _webView.Visible
                && _webView.Width > 0
                && _webView.Height > 0)
            {
                using var webStream = new MemoryStream();
                await _webView.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, webStream);
                if (IsDisposed)
                {
                    return;
                }

                if (webStream.Length > 0)
                {
                    webStream.Position = 0;
                    using var webBitmap = new Bitmap(webStream);
                    g.DrawImage(webBitmap, _webView.Bounds);
                }
            }

            Control[] chromePanels = [_drawerHost, _musicDockBar, _leftRail, _titleBar];
            foreach (var panel in chromePanels)
            {
                if (!panel.IsDisposed && panel.Visible && panel.Width > 0 && panel.Height > 0)
                {
                    using var panelBmp = new Bitmap(panel.Width, panel.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    panel.DrawToBitmap(panelBmp, new Rectangle(0, 0, panel.Width, panel.Height));
                    g.DrawImageUnscaled(panelBmp, panel.Left, panel.Top);
                }
            }

            using var borderPen = new Pen(Theme.BorderSubtle, 1f);
            g.DrawRectangle(borderPen, 0, 0, composite.Width - 1, composite.Height - 1);

            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            composite.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);
        }
        finally
        {
            _explicitExit = true;
            if (!IsDisposed)
            {
                Close();
            }
        }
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
            _captureFailsafeTimer?.Stop();
            _captureFailsafeTimer?.Dispose();
            _ramTimer.Dispose();
            _idleTimer.Dispose();
            _sleepUiTimer.Dispose();
            _settingsDebounceTimer.Dispose();
            _modeSwitchGuardTimer.Dispose();
            _trayIcon.Dispose();
            _chromeRevealOverlay.Dispose();
            _toastOverlay.Dispose();
            _musicDockBar.Dispose();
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
