using YouDeck.Core.Settings;
using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// Full content filter, multi-category SponsorBlock, keyword/channel blocker, and custom CSS studio.
/// </summary>
public sealed class ContentAdblockPanel : FlowLayoutPanel
{
    private readonly AppSettings _settings;
    private readonly Action _onSettingsChanged;
    private readonly Label _statsLabel;
    private readonly Label _uBlockStatusLabel;
    private readonly VectorIconButton _btnOpenUBlock;
    private readonly FlowLayoutPanel _youtubeOnlyContainer;
    private readonly FlowLayoutPanel _termsList;
    private readonly TextBox _termInput;
    private readonly TextBox _customCssBox;
    private readonly ToggleSwitch _adblockToggle;
    private readonly ToggleSwitch _uBlockToggle;
    private bool _uBlockLoaded;
    private bool _uBlockEnabled;
    private string? _uBlockName;

    public ContentAdblockPanel(
        AppSettings settings,
        Action onSettingsChanged,
        Action onOpenUBlockDashboard)
    {
        _settings = settings;
        _onSettingsChanged = onSettingsChanged;

        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        var (adRow, adToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Adblock Jaringan & Player",
            "Blokir iklan MV3 + bersihkan slot iklan YouTube",
            _settings.AdblockEnabled,
            Theme.AccentGreen,
            v => { _settings.AdblockEnabled = v; _onSettingsChanged(); });
        _adblockToggle = adToggle;
        Controls.Add(adRow);

        var (ubolRow, ubolToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "uBlock Origin Lite (MV3)",
            "Blokir iklan & tracker pakai filter resmi uBlock Origin",
            _settings.UBlockOriginEnabled,
            Theme.AccentGreen,
            v => { _settings.UBlockOriginEnabled = v; _onSettingsChanged(); });
        _uBlockToggle = ubolToggle;
        Controls.Add(ubolRow);

        _uBlockStatusLabel = ThemeBinder.BindFont(new Label
        {
            Text = "uBlock Origin Lite • Memuat...",
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(306, 24)),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextSecondary,
            BackColor = Theme.SurfaceBg,
            Tag = ThemeBinder.RoleSurfaceBg,
            Padding = PanelLayoutHelper.ScalePadding(this, 8, 0, 8, 0),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        }, 7.75f, FontStyle.Regular, isMono: true);
        Controls.Add(_uBlockStatusLabel);

        _btnOpenUBlock = PanelLayoutHelper.CreateButton(this, "Buka Dashboard uBlock Origin", VectorIcon.Shield, 306, 28);
        _btnOpenUBlock.Enabled = false;
        _btnOpenUBlock.Click += (_, _) => onOpenUBlockDashboard();
        Controls.Add(_btnOpenUBlock);

        _statsLabel = ThemeBinder.BindFont(new Label
        {
            Text = "Iklan / slot diblokir sesi ini: 0",
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(306, 26)),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextSecondary,
            BackColor = Theme.SurfaceBg,
            Tag = ThemeBinder.RoleSurface,
            Padding = PanelLayoutHelper.ScalePadding(this, 8, 0, 8, 0),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 4, 0, 4)
        }, 8f, FontStyle.Regular, isMono: true);
        Controls.Add(_statsLabel);

        _youtubeOnlyContainer = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        Controls.Add(_youtubeOnlyContainer);

        _youtubeOnlyContainer.Controls.Add(PanelLayoutHelper.CreateDivider(this));
        _youtubeOnlyContainer.Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Filter Tampilan YouTube", 2));

        var cf = _settings.ContentFilters;
        AddSwitchTo(_youtubeOnlyContainer, "Sembunyikan Shorts", "Rak Shorts & hasil pencarian Shorts", cf.HideShorts, v => cf.HideShorts = v);
        AddSwitchTo(_youtubeOnlyContainer, "Sembunyikan Kartu Akhir", "Pop-up rekomendasi di akhir video", cf.HideEndscreenCards, v => cf.HideEndscreenCards = v);
        AddSwitchTo(_youtubeOnlyContainer, "Sembunyikan Mixes Otomatis", "Playlist Mix di beranda & samping", cf.HideMixes, v => cf.HideMixes = v);
        AddSwitchTo(_youtubeOnlyContainer, "Sembunyikan Join & Merch", "Tombol Gabung & rak merchandise", cf.HideMerchAndJoin, v => cf.HideMerchAndJoin = v);
        AddSwitchTo(_youtubeOnlyContainer, "Sembunyikan Komentar", null, cf.HideComments, v => cf.HideComments = v);
        AddSwitchTo(_youtubeOnlyContainer, "Sembunyikan Live Chat", null, cf.HideLiveChat, v => cf.HideLiveChat = v);
        AddSwitchTo(_youtubeOnlyContainer, "Mode Fokus", "Sembunyikan rekomendasi kanan & komentar", cf.FocusMode, v => cf.FocusMode = v);
        AddSwitchTo(_youtubeOnlyContainer, "Return YouTube Dislike", "Opsional via API returnyoutubedislikeapi.com", cf.ReturnYouTubeDislike, v => cf.ReturnYouTubeDislike = v);

        _youtubeOnlyContainer.Controls.Add(PanelLayoutHelper.CreateDivider(this));
        _youtubeOnlyContainer.Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "SponsorBlock (Opsional)", 2));

        var sb = _settings.SponsorBlock;
        AddSwitchTo(_youtubeOnlyContainer, "Aktifkan SponsorBlock", "Lewati segmen otomatis via sponsor.ajay.app", sb.Enabled, v => sb.Enabled = v);
        AddSwitchTo(_youtubeOnlyContainer, "  Sponsor Berbayar", null, sb.Sponsor, v => sb.Sponsor = v);
        AddSwitchTo(_youtubeOnlyContainer, "  Promosi Diri", null, sb.SelfPromo, v => sb.SelfPromo = v);
        AddSwitchTo(_youtubeOnlyContainer, "  Intro / Animasi Awal", null, sb.Intro, v => sb.Intro = v);
        AddSwitchTo(_youtubeOnlyContainer, "  Outro / Kredit Akhir", null, sb.Outro, v => sb.Outro = v);
        AddSwitchTo(_youtubeOnlyContainer, "  Pengingat Like & Subscribe", null, sb.Interaction, v => sb.Interaction = v);
        AddSwitchTo(_youtubeOnlyContainer, "  Segmen Non-Musik", null, sb.MusicOfftopic, v => sb.MusicOfftopic = v);

        _youtubeOnlyContainer.Controls.Add(PanelLayoutHelper.CreateDivider(this));
        _youtubeOnlyContainer.Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Blokir Kata Kunci / Channel", 2));
        _youtubeOnlyContainer.Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Video di feed yang judul/channel-nya cocok akan disembunyikan."));

        var inputRow = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 34)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        var (termWrapper, termInput) = PanelLayoutHelper.CreateDarkTextBox(this, "cth: spoiler, clickbait...", 216, 30);
        _termInput = termInput;
        _termInput.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                AddBlockedTerm();
            }
        };

        var btnAdd = PanelLayoutHelper.CreateButton(this, "Tambah", VectorIcon.Plus, 86, 30);
        btnAdd.Click += (_, _) => AddBlockedTerm();

        inputRow.Controls.Add(termWrapper);
        inputRow.Controls.Add(btnAdd);
        _youtubeOnlyContainer.Controls.Add(inputRow);

        _termsList = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        _youtubeOnlyContainer.Controls.Add(_termsList);
        RebuildTermsList();

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Custom CSS (Lanjutan)", 2));

        var (cssWrapper, cssBox) = PanelLayoutHelper.CreateDarkTextBox(
            this,
            "/* CSS khusus untuk youtube.com */",
            306,
            84,
            multiline: true);
        _customCssBox = cssBox;
        _customCssBox.Text = cf.CustomCss;
        Controls.Add(cssWrapper);

        var btnSaveCss = PanelLayoutHelper.CreateButton(this, "Terapkan CSS Kustom", VectorIcon.Shield, 170, 28);
        btnSaveCss.Click += (_, _) =>
        {
            _settings.ContentFilters.CustomCss = _customCssBox.Text;
            _onSettingsChanged();
        };
        Controls.Add(btnSaveCss);
    }

    public void SetWorkspaceMode(AppWorkspaceMode mode)
    {
        var isYoutube = mode == AppWorkspaceMode.YouTube;
        if (_youtubeOnlyContainer.Visible != isYoutube)
        {
            _youtubeOnlyContainer.Visible = isYoutube;
            _youtubeOnlyContainer.PerformLayout();
            PerformLayout();
            Parent?.PerformLayout();
        }
        _customCssBox.PlaceholderText = isYoutube
            ? "/* CSS khusus untuk youtube.com */"
            : "/* CSS khusus untuk music.youtube.com */";
    }

    public void RefreshTheme()
    {
        UpdateUBlockStatus(_uBlockLoaded, _uBlockEnabled, _uBlockName);
    }

    public void UpdateBlockedCount(int count)
    {
        _statsLabel.Text = $"Iklan / slot diblokir sesi ini: {count:N0}";
    }

    public void SyncAdblockToggle()
    {
        _adblockToggle.SetCheckedSilent(_settings.AdblockEnabled);
        _uBlockToggle.SetCheckedSilent(_settings.UBlockOriginEnabled);
    }

    public void UpdateUBlockStatus(bool loaded, bool enabled, string? name)
    {
        _uBlockLoaded = loaded;
        _uBlockEnabled = enabled;
        _uBlockName = name;

        var labelName = string.IsNullOrWhiteSpace(name) ? "uBlock Origin Lite" : name;
        if (!loaded)
        {
            _uBlockStatusLabel.Text = $"{labelName} • Belum dimuat";
            _uBlockStatusLabel.ForeColor = Theme.AccentAmber;
            _btnOpenUBlock.Enabled = false;
        }
        else if (enabled)
        {
            _uBlockStatusLabel.Text = $"{labelName} • Aktif";
            _uBlockStatusLabel.ForeColor = Theme.AccentGreen;
            _btnOpenUBlock.Enabled = true;
        }
        else
        {
            _uBlockStatusLabel.Text = $"{labelName} • Nonaktif";
            _uBlockStatusLabel.ForeColor = Theme.TextSecondary;
            _btnOpenUBlock.Enabled = false;
        }
    }

    private void AddSwitchTo(Control container, string title, string? subtitle, bool initial, Action<bool> setter)
    {
        var (row, _) = PanelLayoutHelper.CreateToggleRow(
            this,
            title,
            subtitle,
            initial,
            Theme.AccentRed,
            v => { setter(v); _onSettingsChanged(); });
        container.Controls.Add(row);
    }

    private void AddBlockedTerm()
    {
        var term = _termInput.Text.Trim();
        if (string.IsNullOrEmpty(term))
        {
            return;
        }

        if (!_settings.ContentFilters.BlockedTerms.Any(t => string.Equals(t, term, StringComparison.OrdinalIgnoreCase)))
        {
            _settings.ContentFilters.BlockedTerms.Add(term);
            _onSettingsChanged();
            RebuildTermsList();
        }
        _termInput.Clear();
    }

    private void RebuildTermsList()
    {
        _termsList.SuspendLayout();
        while (_termsList.Controls.Count > 0)
        {
            var old = _termsList.Controls[0];
            _termsList.Controls.RemoveAt(0);
            old.Dispose();
        }

        foreach (var term in _settings.ContentFilters.BlockedTerms.ToList())
        {
            var row = new Panel
            {
                Size = LogicalToDeviceUnits(new Size(306, 26)),
                BackColor = Theme.SurfaceBg,
                Tag = ThemeBinder.RoleSurface,
                Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 2)
            };

            var lbl = ThemeBinder.BindFont(new Label
            {
                Text = term,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Theme.TextPrimary,
                Tag = ThemeBinder.RoleTextPrimary,
                Padding = PanelLayoutHelper.ScalePadding(this, 8, 0, 4, 0)
            }, 8.25f);

            var btnRemove = new VectorIconButton
            {
                Dock = DockStyle.Right,
                Width = LogicalToDeviceUnits(26),
                IconKind = VectorIcon.WinClose,
                IconSizeLogical = 10,
                ShowBorder = false,
                IsDangerHover = true
            };
            btnRemove.Click += (_, _) =>
            {
                _settings.ContentFilters.BlockedTerms.Remove(term);
                _onSettingsChanged();
                RebuildTermsList();
            };

            row.Controls.Add(lbl);
            row.Controls.Add(btnRemove);
            _termsList.Controls.Add(row);
        }

        _termsList.ResumeLayout(performLayout: true);
    }
}
