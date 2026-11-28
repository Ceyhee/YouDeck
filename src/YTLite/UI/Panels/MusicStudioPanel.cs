using YTLite.Core.Bookmarks;
using YTLite.Core.Settings;
using YTLite.Services;
using YTLite.UI.Controls;

namespace YTLite.UI.Panels;

/// <summary>
/// Full YouTube Music studio & 10-band WebAudio graphic equalizer panel.
/// </summary>
public sealed class MusicStudioPanel : FlowLayoutPanel
{
    private readonly AudioEqSettings _eq;
    private readonly MusicSettings _music;
    private readonly Action _onLiveEqChanged;
    private readonly Action _onLiveMusicChanged;
    private readonly Action _onToggleDockVisibility;
    private readonly Action _onSwitchToMusicMode;
    private readonly Func<string, Task> _onRunMusicCmd;

    private readonly Label _nowPlayingTitle;
    private readonly Label _nowPlayingArtist;
    private readonly ToggleSwitch _eqEnabledToggle;
    private readonly ToggleSwitch _compressorToggle;
    private readonly Dictionary<string, VectorIconButton> _eqPresetButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly PrecisionSlider[] _bandSliders = new PrecisionSlider[10];
    private readonly SegmentedSelector _startupModeSelector;

    private bool _suppressEvents;

    public MusicStudioPanel(
        AudioEqSettings eq,
        MusicSettings music,
        Action onLiveEqChanged,
        Action onLiveMusicChanged,
        Action onToggleDockVisibility,
        Action onSwitchToMusicMode,
        Func<string, Task> onRunMusicCmd)
    {
        _eq = eq;
        _music = music;
        _onLiveEqChanged = onLiveEqChanged;
        _onLiveMusicChanged = onLiveMusicChanged;
        _onToggleDockVisibility = onToggleDockVisibility;
        _onSwitchToMusicMode = onSwitchToMusicMode;
        _onRunMusicCmd = onRunMusicCmd;

        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "YouTube Music & Now Playing", 2));

        var npCard = new Panel
        {
            Size = LogicalToDeviceUnits(new Size(306, 56)),
            BackColor = Theme.SurfaceBg,
            Tag = ThemeBinder.RoleSurface,
            Padding = PanelLayoutHelper.ScalePadding(this, 10, 6, 10, 6),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 6)
        };
        npCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, npCard.Width - 1, npCard.Height - 1);
        };

        _nowPlayingTitle = ThemeBinder.BindFont(new Label
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(22),
            Text = "YouTube Music",
            ForeColor = Theme.TextPrimary,
            Tag = ThemeBinder.RoleTextPrimary,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.BottomLeft
        }, 9f, FontStyle.Bold);

        _nowPlayingArtist = ThemeBinder.BindFont(new Label
        {
            Dock = DockStyle.Fill,
            Text = "Putar lagu di mode YT Music",
            ForeColor = Theme.TextSecondary,
            Tag = ThemeBinder.RoleTextSecondary,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.TopLeft
        }, 7.75f);

        npCard.Controls.Add(_nowPlayingArtist);
        npCard.Controls.Add(_nowPlayingTitle);
        Controls.Add(npCard);

        var navRow = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 34)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        var btnOpenYtm = PanelLayoutHelper.CreateButton(this, "Buka YT Music", VectorIcon.MusicNote, 134, 28);
        btnOpenYtm.Click += (_, _) => _onSwitchToMusicMode();
        var btnLyrics = PanelLayoutHelper.CreateButton(this, "Lirik", VectorIcon.Lyrics, 80, 28);
        btnLyrics.Click += async (_, _) => await _onRunMusicCmd("musicOpenLyricsTab");
        var btnQueue = PanelLayoutHelper.CreateButton(this, "Antrean", VectorIcon.Library, 84, 28);
        btnQueue.Click += async (_, _) => await _onRunMusicCmd("musicOpenQueueTab");
        navRow.Controls.AddRange([btnOpenYtm, btnLyrics, btnQueue]);
        Controls.Add(navRow);

        var transportRow = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 34)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        AddTransportButton(transportRow, VectorIcon.PrevTrack, 47, "musicPrev");
        AddTransportButton(transportRow, VectorIcon.Play, 54, "musicTogglePlay");
        AddTransportButton(transportRow, VectorIcon.NextTrack, 47, "musicNext");
        AddTransportButton(transportRow, VectorIcon.ThumbsUp, 47, "musicToggleLike");
        AddTransportButton(transportRow, VectorIcon.Shuffle, 47, "musicToggleShuffle");
        AddTransportButton(transportRow, VectorIcon.Repeat, 47, "musicToggleRepeat");
        Controls.Add(transportRow);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "10-Band Audio Equalizer", 2));

        var (eqRow, eqToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Aktifkan 10-Band Equalizer",
            "Otomatis hemat CPU jika seluruh band di 0 dB",
            _eq.Enabled,
            Theme.AccentRed,
            v =>
            {
                if (_suppressEvents) return;
                _eq.Enabled = v;
                _onLiveEqChanged();
            });
        _eqEnabledToggle = eqToggle;
        Controls.Add(eqRow);

        var (compRow, compToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Loudness Normalizer (Compressor)",
            "Stabilkan volume vokal/musik agar merata",
            _eq.CompressorEnabled,
            Theme.AccentGreen,
            v =>
            {
                if (_suppressEvents) return;
                _eq.CompressorEnabled = v;
                _onLiveEqChanged();
            });
        _compressorToggle = compToggle;
        Controls.Add(compRow);

        var eqPresetGrid = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 68)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 4, 0, 4)
        };
        foreach (var preset in AudioEqPresets.All)
        {
            var btn = PanelLayoutHelper.CreateButton(this, preset.Label, VectorIcon.Equalizer, 73, 26);
            btn.IconSizeLogical = 11;
            var id = preset.Id;
            btn.Click += (_, _) => ApplyEqPreset(id);
            _eqPresetButtons[id] = btn;
            eqPresetGrid.Controls.Add(btn);
        }
        Controls.Add(eqPresetGrid);

        for (var i = 0; i < 10; i++)
        {
            var bandIdx = i;
            var slider = new PrecisionSlider
            {
                LabelText = $"{AudioEqPresets.FrequencyLabels[bandIdx]} Hz",
                Minimum = -12,
                Maximum = 12,
                DefaultValue = 0,
                ValueFormatter = static v => $"{(v > 0 ? "+" : "")}{v} dB",
                Size = LogicalToDeviceUnits(new Size(306, 36)),
                Margin = PanelLayoutHelper.ScalePadding(this, 0, 1, 0, 1)
            };
            slider.ValueChanged += (_, _) =>
            {
                if (_suppressEvents) return;
                _eq.BandsDb[bandIdx] = slider.Value;
                _eq.Enabled = true;
                _eq.ActivePreset = "custom";
                _eqEnabledToggle.SetCheckedSilent(true);
                UpdateEqPresetHighlights();
                _onLiveEqChanged();
            };
            _bandSliders[bandIdx] = slider;
            Controls.Add(slider);
        }

        var btnResetEq = PanelLayoutHelper.CreateButton(this, "Reset EQ Flat", VectorIcon.Reset, 306, 28);
        btnResetEq.Click += (_, _) => ApplyEqPreset("flat");
        Controls.Add(btnResetEq);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Fitur Khusus YouTube Music", 2));

        AddMusicSwitch("Tampilkan Bar Pemutar Musik Bawah", "Kontrol cepat lagu di bagian bawah jendela",
            _music.ShowMusicDockBar, v => { _music.ShowMusicDockBar = v; _onToggleDockVisibility(); });
        AddMusicSwitch("Auto-Lanjutkan \"Masih Mendengarkan?\"", "Konfirmasi dialog jeda idle secara otomatis",
            _music.AutoConfirmStillListening, v => { _music.AutoConfirmStillListening = v; _onLiveMusicChanged(); });
        AddMusicSwitch("Mode Audio-Only (Hemat CPU/GPU)", "Sembunyikan stream video musik, tampilkan cover album",
            _music.AudioOnlyMode, v => { _music.AudioOnlyMode = v; _onLiveMusicChanged(); });
        AddMusicSwitch("Ambient Glow Cover Album", "Cahaya latar lembut mengikuti warna aksen tema",
            _music.AmbientCoverGlow, v => { _music.AmbientCoverGlow = v; _onLiveMusicChanged(); });
        AddMusicSwitch("Auto-Lewati Lagu yang Di-Dislike", "Otomatis lompat ke lagu berikutnya jika di-dislike",
            _music.SkipDislikedTracks, v => { _music.SkipDislikedTracks = v; _onLiveMusicChanged(); });
        AddMusicSwitch("Tipografi Lirik Jelas & Besar", "Perbesar teks tab Lyrics agar nyaman dibaca",
            _music.EnhancedLyricsStyle, v => { _music.EnhancedLyricsStyle = v; _onLiveMusicChanged(); });
        AddMusicSwitch("Lirik Karaoke Sinkron (LRCLIB)", "Tampilkan lirik sinkron waktu nyata + klik untuk seek",
            _music.SyncedLyricsEnabled, v => { _music.SyncedLyricsEnabled = v; _onLiveMusicChanged(); });

        Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Mode Awal Saat YouDeck Dibuka:"));
        _startupModeSelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 0, 0, 6)
        };
        _startupModeSelector.SetOptions([("youtube", "YouTube"), ("music", "YT Music")], "youtube");
        _startupModeSelector.SelectionChanged += (_, key) =>
        {
            if (_suppressEvents) return;
            _music.StartupMode = key == "music" ? AppWorkspaceMode.YouTubeMusic : AppWorkspaceMode.YouTube;
            _onLiveMusicChanged();
        };
        Controls.Add(_startupModeSelector);

        SyncControlsFromModel();
    }

    public void UpdateNowPlaying(MusicStateSnapshot snap)
    {
        if (IsDisposed || !snap.IsMusicHost)
        {
            return;
        }

        _nowPlayingTitle.Text = string.IsNullOrWhiteSpace(snap.Title) ? "YouTube Music" : snap.Title;
        var timePart = snap.Duration > 0
            ? $" ({BookmarkStore.FormatTimestamp(snap.CurrentTime)} / {BookmarkStore.FormatTimestamp(snap.Duration)})"
            : string.Empty;
        _nowPlayingArtist.Text = (string.IsNullOrWhiteSpace(snap.Artist) ? "Siap diputar" : snap.Artist) + timePart;
    }

    public void SyncControlsFromModel()
    {
        _suppressEvents = true;
        try
        {
            _eqEnabledToggle.SetCheckedSilent(_eq.Enabled);
            _compressorToggle.SetCheckedSilent(_eq.CompressorEnabled);
            for (var i = 0; i < 10; i++)
            {
                _bandSliders[i].SetValueSilent(_eq.BandsDb[i]);
            }
            UpdateEqPresetHighlights();
            _startupModeSelector.SelectedKey = _music.StartupMode == AppWorkspaceMode.YouTubeMusic ? "music" : "youtube";
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    private void ApplyEqPreset(string presetId)
    {
        _eq.BandsDb = AudioEqPresets.ApplyPreset(presetId);
        _eq.ActivePreset = presetId;
        _eq.Enabled = !string.Equals(presetId, "flat", StringComparison.OrdinalIgnoreCase);

        SyncControlsFromModel();
        _onLiveEqChanged();
    }

    private void UpdateEqPresetHighlights()
    {
        foreach (var kv in _eqPresetButtons)
        {
            kv.Value.IsActive = string.Equals(kv.Key, _eq.ActivePreset, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void AddTransportButton(FlowLayoutPanel parent, VectorIcon icon, int widthLogical, string cmd)
    {
        var btn = new VectorIconButton
        {
            IconKind = icon,
            Size = LogicalToDeviceUnits(new Size(widthLogical, 28)),
            IconSizeLogical = 14,
            CornerRadiusLogical = 6,
            ShowBorder = true,
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 0, 4, 2)
        };
        btn.Click += async (_, _) => await _onRunMusicCmd(cmd);
        parent.Controls.Add(btn);
    }

    private void AddMusicSwitch(string title, string subtitle, bool initial, Action<bool> setter)
    {
        var (row, _) = PanelLayoutHelper.CreateToggleRow(
            this,
            title,
            subtitle,
            initial,
            Theme.AccentGreen,
            v =>
            {
                if (_suppressEvents) return;
                setter(v);
            });
        Controls.Add(row);
    }
}
