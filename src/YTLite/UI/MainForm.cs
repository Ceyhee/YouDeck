using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using YTLite.Core.Lifecycle;
using YTLite.Core.Navigation;
using YTLite.Core.Settings;
using YTLite.Services;

namespace YTLite.UI;

/// <summary>
/// Main dark-themed WinForms shell hosting YouTube inside WebView2 with adblock,
/// anti-lag toggles, RAM monitoring/trimming, fullscreen support, and system tray.
/// </summary>
public sealed class MainForm : Form
{
    private const string HomeUrl = "https://www.youtube.com";

    private readonly string _settingsPath;
    private readonly AppSettings _settings;
    private readonly Icon _appIcon;
    private readonly IdleSuspendTracker _idleTracker = new(TimeSpan.FromSeconds(30));

    private readonly Panel _toolbar;
    private readonly Button _btnBack;
    private readonly Button _btnForward;
    private readonly Button _btnReload;
    private readonly Button _btnHome;
    private readonly Button _btnAdblock;
    private readonly Button _btnAntiLag;
    private readonly Label _lblRam;
    private readonly Button _btnTrimRam;
    private readonly Button _btnSettings;
    private readonly ToolTip _toolTip;
    private readonly WebView2 _webView;
    private readonly WebView2HostService _hostService;
    private readonly ContextMenuStrip _settingsMenu;
    private readonly NotifyIcon _trayIcon;
    private readonly System.Windows.Forms.Timer _ramTimer;
    private readonly System.Windows.Forms.Timer _idleTimer;

    private readonly EventWaitHandle? _activateEvent;
    private readonly CancellationTokenSource _activationCts = new();

    private bool _explicitExit;
    private bool _isFullscreen;
    private bool _wasMaximizedBeforeFullscreen;
    private FormBorderStyle _savedBorderBeforeFullscreen = FormBorderStyle.Sizable;
    private Rectangle _savedBoundsBeforeFullscreen;
    private DateTimeOffset _ramToastUntil = DateTimeOffset.MinValue;
    private bool _checkingIdleSuspend;
    private bool _measuringRam;
    private bool _lastEffectiveForceH264 = true;

    public MainForm(EventWaitHandle? activateEvent = null)
    {
        _activateEvent = activateEvent;
        _settingsPath = Path.Combine(AppContext.BaseDirectory, "Data", "settings.json");
        _settings = SettingsStore.Load(_settingsPath);
        _appIcon = IconFactory.CreateAppIcon();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "YTLite";
        Icon = _appIcon;
        BackColor = DarkColors.ToolbarBackground;
        ForeColor = DarkColors.TextPrimary;
        MinimumSize = LogicalToDeviceUnits(new Size(800, 500));
        ApplySavedWindowBounds();

        _toolTip = new ToolTip();

        _toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(38),
            BackColor = DarkColors.ToolbarBackground,
            Padding = ScalePadding(8, 5, 8, 6)
        };
        _toolbar.Paint += (_, e) =>
        {
            using var pen = new Pen(DarkColors.ToolbarBorder, 1);
            e.Graphics.DrawLine(pen, 0, _toolbar.Height - 1, _toolbar.Width, _toolbar.Height - 1);
        };

        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        var brandLabel = new Label
        {
            Text = "YTLite",
            AutoSize = true,
            MinimumSize = LogicalToDeviceUnits(new Size(50, 26)),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.White,
            Margin = ScalePadding(0, 0, 6, 0)
        };

        _btnBack = CreateToolbarButton("←", 30, "Kembali (Alt+Left)");
        _btnForward = CreateToolbarButton("→", 30, "Maju (Alt+Right)");
        _btnReload = CreateToolbarButton("↻", 30, "Muat Ulang (F5)");
        _btnHome = CreateToolbarButton("Beranda", 68, "Beranda YouTube");

        _btnBack.Enabled = false;
        _btnForward.Enabled = false;

        leftFlow.Controls.AddRange([brandLabel, _btnBack, _btnForward, _btnReload, _btnHome]);

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        _btnAdblock = CreateToolbarButton("", 92, "Aktif/nonaktifkan pemblokir iklan YouTube");
        _btnAntiLag = CreateToolbarButton("", 94, "Saklar utama Anti-Lag (H.264 & matikan efek berat)");

        _lblRam = new Label
        {
            Text = "RAM: -- MB",
            AutoSize = true,
            MinimumSize = LogicalToDeviceUnits(new Size(96, 26)),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            ForeColor = DarkColors.TextMuted,
            Margin = ScalePadding(6, 0, 6, 0)
        };
        _toolTip.SetToolTip(_lblRam, "Total pemakaian RAM YTLite + WebView2");

        _btnTrimRam = CreateToolbarButton("Hemat RAM", 84, "Bersihkan cache & pangkas memori tanpa keluar akun");
        _btnSettings = CreateToolbarButton("Pengaturan ▾", 98, "Pengaturan codec, Shorts, Focus Mode, & Tray");

        rightFlow.Controls.AddRange([_btnAdblock, _btnAntiLag, _lblRam, _btnTrimRam, _btnSettings]);

        _toolbar.Controls.Add(rightFlow);
        _toolbar.Controls.Add(leftFlow);

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(15, 15, 15)
        };

        Controls.Add(_webView);
        Controls.Add(_toolbar);

        _hostService = new WebView2HostService(_webView);
        _hostService.PlaybackStateChanged += (_, playing) =>
        {
            if (!IsDisposed)
            {
                BeginInvoke(() => _idleTracker.SetPlaying(playing, DateTimeOffset.UtcNow));
            }
        };

        _settingsMenu = SettingsMenuBuilder.Build(
            _settings,
            onSettingsUpdatedWithReloadCheck: ApplySettingsWithReloadCheckAsync,
            onResetCache: TrimRamAsync,
            onResetSessionLogout: ConfirmAndLogoutAsync,
            onOpenCustomExtensionsFolder: OpenCustomExtensionsFolder);
        _settingsMenu.Closed += (_, _) => FocusWebView();

        _trayIcon = BuildTrayIcon();

        _ramTimer = new System.Windows.Forms.Timer { Interval = 5000 };
        _ramTimer.Tick += async (_, _) => await RunSafeAsync(RefreshRamLabelAsync, "RefreshRamLabelAsync");

        _idleTimer = new System.Windows.Forms.Timer { Interval = 5000 };
        _idleTimer.Tick += async (_, _) => await RunSafeAsync(EvaluateIdleSuspendAsync, "EvaluateIdleSuspendAsync");

        WireEvents();
        UpdateToggleButtons();
        StartActivationListener();
    }

    private void ApplySavedWindowBounds()
    {
        if (_settings.Window is null)
        {
            StartPosition = FormStartPosition.CenterScreen;
            Size = LogicalToDeviceUnits(new Size(1280, 780));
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
        }
    }

    private Button CreateToolbarButton(string text, int minWidth, string tooltip)
    {
        var btn = new NonSelectableButton
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = LogicalToDeviceUnits(new Size(minWidth, 26)),
            Padding = ScalePadding(6, 1, 6, 1),
            FlatStyle = FlatStyle.Flat,
            BackColor = DarkColors.ButtonBackground,
            ForeColor = DarkColors.TextPrimary,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            Cursor = Cursors.Hand,
            TabStop = false,
            Margin = ScalePadding(2, 0, 2, 0)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = DarkColors.ButtonHover;
        btn.FlatAppearance.MouseDownBackColor = DarkColors.ButtonHover;
        _toolTip.SetToolTip(btn, tooltip);
        return btn;
    }

    private NotifyIcon BuildTrayIcon()
    {
        var trayMenu = new ContextMenuStrip
        {
            Renderer = DarkColors.CreateMenuRenderer(),
            BackColor = DarkColors.MenuBackground,
            ForeColor = DarkColors.TextPrimary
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
        HandleCreated += (_, _) => NativeWindowHelper.ApplyDarkTitleBar(Handle);
        Shown += async (_, _) => await RunSafeAsync(InitializeBrowserAsync, "InitializeBrowserAsync");
        Resize += OnFormResize;
        FormClosing += OnMainFormClosing;

        _btnBack.Click += (_, _) =>
        {
            if (_webView.CoreWebView2 is not null && _webView.CanGoBack)
            {
                _webView.GoBack();
            }
            FocusWebView();
        };
        _btnForward.Click += (_, _) =>
        {
            if (_webView.CoreWebView2 is not null && _webView.CanGoForward)
            {
                _webView.GoForward();
            }
            FocusWebView();
        };
        _btnReload.Click += (_, _) =>
        {
            if (_webView.CoreWebView2 is not null)
            {
                _webView.Reload();
            }
            FocusWebView();
        };
        _btnHome.Click += (_, _) =>
        {
            _webView.CoreWebView2?.Navigate(HomeUrl);
            FocusWebView();
        };

        _btnAdblock.Click += async (_, _) =>
        {
            _settings.AdblockEnabled = !_settings.AdblockEnabled;
            UpdateToggleButtons();
            SaveSettingsSafe();
            await RunSafeAsync(
                () => _hostService.ApplySettingsAsync(_settings, reloadIfCodecChanged: false, _settings.EffectiveForceH264),
                "ToggleAdblock");
            FocusWebView();
        };

        _btnAntiLag.Click += async (_, _) =>
        {
            var prevH264 = _settings.EffectiveForceH264;
            _settings.AntiLagEnabled = !_settings.AntiLagEnabled;
            UpdateToggleButtons();
            SaveSettingsSafe();
            await RunSafeAsync(
                () => _hostService.ApplySettingsAsync(_settings, reloadIfCodecChanged: true, prevH264),
                "ToggleAntiLag");
            FocusWebView();
        };

        _btnTrimRam.Click += async (_, _) =>
        {
            await RunSafeAsync(TrimRamAsync, "TrimRamClick");
            FocusWebView();
        };

        _btnSettings.Click += (_, _) => _settingsMenu.Show(_btnSettings, new Point(0, _btnSettings.Height));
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
                if (!IsDisposed)
                {
                    BeginInvoke(() =>
                    {
                        _btnBack.Enabled = _webView.CanGoBack;
                        _btnForward.Enabled = _webView.CanGoForward;
                    });
                }
            };

            core.DocumentTitleChanged += (_, _) =>
            {
                if (!IsDisposed)
                {
                    BeginInvoke(() =>
                    {
                        var title = core.DocumentTitle;
                        Text = string.IsNullOrWhiteSpace(title) ? "YTLite" : $"{title} - YTLite";
                    });
                }
            };

            core.NewWindowRequested += OnCoreNewWindowRequested;
            core.ContainsFullScreenElementChanged += OnContainsFullScreenElementChanged;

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
                        if (!IsDisposed)
                        {
                            BeginInvoke(() => _hostService.Core?.Navigate(uri));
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
        if (core is null || IsDisposed)
        {
            return;
        }

        BeginInvoke(() =>
        {
            if (IsDisposed)
            {
                return;
            }

            if (core.ContainsFullScreenElement && !_isFullscreen)
            {
                _isFullscreen = true;
                _wasMaximizedBeforeFullscreen = WindowState == FormWindowState.Maximized;
                _savedBorderBeforeFullscreen = FormBorderStyle;
                _savedBoundsBeforeFullscreen = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

                _toolbar.Visible = false;
                FormBorderStyle = FormBorderStyle.None;
                if (WindowState == FormWindowState.Maximized)
                {
                    WindowState = FormWindowState.Normal;
                }
                WindowState = FormWindowState.Maximized;
            }
            else if (!core.ContainsFullScreenElement && _isFullscreen)
            {
                _isFullscreen = false;
                FormBorderStyle = _savedBorderBeforeFullscreen;
                WindowState = _wasMaximizedBeforeFullscreen ? FormWindowState.Maximized : FormWindowState.Normal;
                if (!_wasMaximizedBeforeFullscreen)
                {
                    Bounds = _savedBoundsBeforeFullscreen;
                }
                _toolbar.Visible = true;
            }
        });
    }

    private async Task ApplySettingsWithReloadCheckAsync()
    {
        var prev = _lastEffectiveForceH264;
        _lastEffectiveForceH264 = _settings.EffectiveForceH264;

        UpdateToggleButtons();
        SaveSettingsSafe();
        await _hostService.ApplySettingsAsync(_settings, reloadIfCodecChanged: true, prev);
    }

    private async Task TrimRamAsync()
    {
        await _hostService.TrimMemoryAsync();
        if (IsDisposed)
        {
            return;
        }

        _ramToastUntil = DateTimeOffset.UtcNow.AddSeconds(3);
        _lblRam.Text = "RAM dibersihkan";
        _lblRam.ForeColor = Color.FromArgb(130, 220, 155);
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

    private static void OpenCustomExtensionsFolder()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "extensions", "custom");
        Directory.CreateDirectory(dir);
        Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
    }

    private void UpdateToggleButtons()
    {
        _lastEffectiveForceH264 = _settings.EffectiveForceH264;

        ApplyPillStyle(_btnAdblock, "Adblock", _settings.AdblockEnabled);
        ApplyPillStyle(_btnAntiLag, "Anti-Lag", _settings.AntiLagEnabled);
    }

    private static void ApplyPillStyle(Button button, string label, bool isOn)
    {
        button.Text = isOn ? $"{label}: ON" : $"{label}: OFF";
        button.BackColor = isOn ? DarkColors.ActiveGreenBackground : DarkColors.ButtonBackground;
        button.FlatAppearance.MouseOverBackColor = isOn ? DarkColors.ActiveGreenHover : DarkColors.ButtonHover;
        button.FlatAppearance.MouseDownBackColor = button.FlatAppearance.MouseOverBackColor;
    }

    private async Task RefreshRamLabelAsync()
    {
        if (_measuringRam || IsDisposed)
        {
            return;
        }

        if (DateTimeOffset.UtcNow < _ramToastUntil)
        {
            return;
        }

        _measuringRam = true;
        try
        {
            var browserPid = _hostService.BrowserProcessId;
            var mb = await Task.Run(() => MemoryMonitor.GetTotalMemoryMegabytes(browserPid));
            if (!IsDisposed && DateTimeOffset.UtcNow >= _ramToastUntil)
            {
                _lblRam.Text = $"RAM: {mb} MB";
                _lblRam.ForeColor = DarkColors.TextMuted;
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

    private void OnFormResize(object? sender, EventArgs e)
    {
        if (WindowState == FormWindowState.Minimized && _settings.MinimizeToTray && !_isFullscreen)
        {
            HideToTray();
        }
    }

    private void HideToTray()
    {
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
            WindowState = FormWindowState.Normal;
        }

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

        var rect = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _settings.Window = new WindowBounds(
            rect.X,
            rect.Y,
            rect.Width,
            rect.Height,
            WindowState == FormWindowState.Maximized);

        SaveSettingsSafe();

        _ramTimer.Stop();
        _idleTimer.Stop();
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

    private void FocusWebView()
    {
        if (!IsDisposed && !_webView.IsDisposed && _webView.Visible)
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

        Task.Run(() =>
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
            _activationCts.Dispose();
            _ramTimer.Dispose();
            _idleTimer.Dispose();
            _trayIcon.Dispose();
            _settingsMenu.Dispose();
            _toolTip.Dispose();
            _appIcon.Dispose();
        }
        base.Dispose(disposing);
    }

    private Padding ScalePadding(int left, int top, int right, int bottom)
    {
        return new Padding(
            LogicalToDeviceUnits(left),
            LogicalToDeviceUnits(top),
            LogicalToDeviceUnits(right),
            LogicalToDeviceUnits(bottom));
    }

    private sealed class NonSelectableButton : Button
    {
        public NonSelectableButton()
        {
            SetStyle(ControlStyles.Selectable, false);
        }
    }
}
