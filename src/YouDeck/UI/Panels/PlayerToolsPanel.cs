using YouDeck.Core.Bookmarks;
using YouDeck.Core.Settings;
using YouDeck.Services;
using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// Controls 3-tier codec mode (fixing 1080p compression), default quality,
/// WebAudio volume boost (100-300%), speed presets, A-B loop, theater, PiP, and screenshot.
/// </summary>
public sealed class PlayerToolsPanel : FlowLayoutPanel
{
    private readonly AppSettings _settings;
    private readonly Action<VideoCodecMode> _onCodecChanged;
    private readonly Action _onSettingsChanged;
    private readonly Action _onSettingsDebounced;
    private readonly Action<int> _onLiveBoostChanged;
    private readonly Action<double> _onLiveSpeedChanged;
    private readonly Func<Task<int>> _getCurrentTimeSecondsAsync;
    private readonly Action<int, int> _onSetAbLoop;
    private readonly Action _onClearAbLoop;
    private readonly Action _onCaptureScreenshot;
    private readonly Action _onTogglePiP;

    private readonly SegmentedSelector _codecSelector;
    private readonly Label _codecHintLabel;
    private readonly SegmentedSelector _qualitySelector;
    private readonly PrecisionSlider _boostSlider;
    private readonly PrecisionSlider _speedSlider;
    private readonly Label _abStatusLabel;

    private int? _loopA;
    private int? _loopB;
    private bool _suppressEvents;

    public PlayerToolsPanel(
        AppSettings settings,
        Action<VideoCodecMode> onCodecChanged,
        Action onSettingsChanged,
        Action onSettingsDebounced,
        Action<int> onLiveBoostChanged,
        Action<double> onLiveSpeedChanged,
        Func<Task<int>> getCurrentTimeSecondsAsync,
        Action<int, int> onSetAbLoop,
        Action onClearAbLoop,
        Action onCaptureScreenshot,
        Action onTogglePiP)
    {
        _settings = settings;
        _onCodecChanged = onCodecChanged;
        _onSettingsChanged = onSettingsChanged;
        _onSettingsDebounced = onSettingsDebounced;
        _onLiveBoostChanged = onLiveBoostChanged;
        _onLiveSpeedChanged = onLiveSpeedChanged;
        _getCurrentTimeSecondsAsync = getCurrentTimeSecondsAsync;
        _onSetAbLoop = onSetAbLoop;
        _onClearAbLoop = onClearAbLoop;
        _onCaptureScreenshot = onCaptureScreenshot;
        _onTogglePiP = onTogglePiP;

        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Mode Codec Video (Ketajaman vs CPU)", 2));

        _codecSelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        };
        _codecSelector.SetOptions(
            [("vp9", "VP9 + H.264"), ("best", "Auto (AV1)"), ("h264", "H.264")],
            _settings.EffectiveCodecModeString);
        _codecSelector.SelectionChanged += (_, key) =>
        {
            if (_suppressEvents) return;
            var prev = _settings.CodecMode;
            _settings.CodecMode = key switch
            {
                "best" => VideoCodecMode.BestAuto,
                "h264" => VideoCodecMode.LiteH264,
                _ => VideoCodecMode.BalancedVp9
            };
            UpdateCodecHint();
            _onCodecChanged(prev);
        };
        Controls.Add(_codecSelector);

        _codecHintLabel = PanelLayoutHelper.CreateHintLabel(this, "");
        Controls.Add(_codecHintLabel);
        UpdateCodecHint();

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Kualitas Video Default", 6));
        _qualitySelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 8)
        };
        _qualitySelector.SetOptions(
            [("auto", "Auto"), ("hd720", "720p"), ("hd1080", "1080p"), ("hd1440", "1440p"), ("hd2160", "4K")],
            _settings.PreferredQuality);
        _qualitySelector.SelectionChanged += (_, key) =>
        {
            if (_suppressEvents) return;
            _settings.PreferredQuality = key;
            _onSettingsChanged();
        };
        Controls.Add(_qualitySelector);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Audio & Kecepatan Putar", 2));

        _boostSlider = new PrecisionSlider
        {
            LabelText = "Volume Booster",
            Minimum = 100,
            Maximum = 300,
            DefaultValue = 100,
            Step = 10,
            ValueFormatter = v => $"{v}%",
            Size = LogicalToDeviceUnits(new Size(306, 42)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        };
        _boostSlider.SetValueSilent(_settings.VolumeBoostPercent);
        _boostSlider.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _settings.VolumeBoostPercent = _boostSlider.Value;
            _onLiveBoostChanged(_boostSlider.Value);
            _onSettingsDebounced();
        };
        Controls.Add(_boostSlider);

        _speedSlider = new PrecisionSlider
        {
            LabelText = "Kecepatan Putar",
            Minimum = 50,
            Maximum = 300,
            DefaultValue = 100,
            Step = 5,
            ValueFormatter = v => $"{(v / 100.0):0.00}x",
            Size = LogicalToDeviceUnits(new Size(306, 42)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        };
        _speedSlider.SetValueSilent((int)Math.Round(_settings.DefaultPlaybackSpeed * 100));
        _speedSlider.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            var speed = Math.Round(_speedSlider.Value / 100.0, 2);
            _settings.DefaultPlaybackSpeed = speed;
            _onLiveSpeedChanged(speed);
            _onSettingsDebounced();
        };
        Controls.Add(_speedSlider);

        var speedQuickRow = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 32)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        foreach (var (label, val) in new[] { ("1.0x", 100), ("1.25x", 125), ("1.5x", 150), ("2.0x", 200) })
        {
            var btn = PanelLayoutHelper.CreateButton(this, label, VectorIcon.PlayerTools, 72, 26);
            var captured = val;
            btn.Click += (_, _) => _speedSlider.Value = captured;
            speedQuickRow.Controls.Add(btn);
        }
        Controls.Add(speedQuickRow);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "A-B Loop Segmen Video", 2));

        var abRow = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 34)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        var btnSetA = PanelLayoutHelper.CreateButton(this, "Set A", VectorIcon.Plus, 94, 28);
        btnSetA.Click += async (_, _) =>
        {
            try
            {
                var sec = await _getCurrentTimeSecondsAsync();
                if (IsDisposed)
                {
                    return;
                }
                _loopA = sec;
                if (_loopB is int b && b > sec)
                {
                    _onSetAbLoop(sec, b);
                }
                UpdateAbStatus();
            }
            catch (Exception ex)
            {
                AppLogger.Error("Set A-B loop point A failed", ex);
            }
        };

        var btnSetB = PanelLayoutHelper.CreateButton(this, "Set B", VectorIcon.Plus, 94, 28);
        btnSetB.Click += async (_, _) =>
        {
            try
            {
                var sec = await _getCurrentTimeSecondsAsync();
                if (IsDisposed)
                {
                    return;
                }
                _loopB = sec;
                if (_loopA is int a && sec > a)
                {
                    _onSetAbLoop(a, sec);
                }
                UpdateAbStatus();
            }
            catch (Exception ex)
            {
                AppLogger.Error("Set A-B loop point B failed", ex);
            }
        };

        var btnClearAb = PanelLayoutHelper.CreateButton(this, "Hapus", VectorIcon.Reset, 102, 28);
        btnClearAb.Click += (_, _) =>
        {
            _loopA = null;
            _loopB = null;
            _onClearAbLoop();
            UpdateAbStatus();
        };

        abRow.Controls.AddRange([btnSetA, btnSetB, btnClearAb]);
        Controls.Add(abRow);

        _abStatusLabel = ThemeBinder.BindFont(new Label
        {
            Text = "Loop: Nonaktif",
            AutoSize = true,
            ForeColor = Theme.TextSecondary,
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 6)
        }, 8f, FontStyle.Regular, isMono: true);
        Controls.Add(_abStatusLabel);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));

        var (theaterRow, _) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Auto Theater Mode",
            "Otomatis lebarkan player saat membuka video",
            _settings.AutoTheaterMode,
            Theme.AccentRed,
            v => { _settings.AutoTheaterMode = v; _onSettingsChanged(); });
        Controls.Add(theaterRow);

        var toolsRow = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 36)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 6, 0, 0)
        };

        var btnShot = PanelLayoutHelper.CreateButton(this, "Screenshot PNG", VectorIcon.Camera, 148, 30);
        btnShot.Click += (_, _) => _onCaptureScreenshot();

        var btnPip = PanelLayoutHelper.CreateButton(this, "Mode PiP", VectorIcon.MiniPlayer, 150, 30);
        btnPip.Click += (_, _) => _onTogglePiP();

        toolsRow.Controls.AddRange([btnShot, btnPip]);
        Controls.Add(toolsRow);
    }

    public void SyncCodecFromSettings()
    {
        _suppressEvents = true;
        try
        {
            _codecSelector.SelectedKey = _settings.EffectiveCodecModeString;
            UpdateCodecHint();
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    private void UpdateCodecHint()
    {
        _codecHintLabel.Text = _settings.CodecMode switch
        {
            VideoCodecMode.BestAuto => "Kualitas maksimal (AV1 + VP9 + H.264). Memuat ulang saat diganti.",
            VideoCodecMode.LiteH264 => "Hemat CPU ekstrem (H.264 saja, maks 1080p, lebih terkompresi).",
            _ => "Seimbang: 1080p/4K tajam pakai VP9 hardware, blokir AV1 berat. Reload saat diganti."
        };
    }

    public void RefreshTheme() => UpdateAbStatus();

    public void ClearAbLoopDisplay()
    {
        _loopA = null;
        _loopB = null;
        UpdateAbStatus();
    }

    private void UpdateAbStatus()
    {
        if (_loopA is int a && _loopB is int b && b > a)
        {
            _abStatusLabel.Text = $"Loop Aktif: {BookmarkStore.FormatTimestamp(a)}  ->  {BookmarkStore.FormatTimestamp(b)}";
            _abStatusLabel.ForeColor = Theme.AccentGreen;
        }
        else if (_loopA is int aOnly)
        {
            _abStatusLabel.Text = $"Titik A: {BookmarkStore.FormatTimestamp(aOnly)} (tentukan titik B)";
            _abStatusLabel.ForeColor = Theme.TextSecondary;
        }
        else
        {
            _abStatusLabel.Text = "Loop: Nonaktif";
            _abStatusLabel.ForeColor = Theme.TextSecondary;
        }
    }
}
