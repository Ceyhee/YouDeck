using YTLite.Core.Settings;
using YTLite.UI.Controls;

namespace YTLite.UI.Panels;

/// <summary>
/// Full content filter, multi-category SponsorBlock, keyword/channel blocker, and custom CSS studio.
/// </summary>
public sealed class ContentAdblockPanel : FlowLayoutPanel
{
    private readonly AppSettings _settings;
    private readonly Action _onSettingsChanged;
    private readonly Label _statsLabel;
    private readonly FlowLayoutPanel _termsList;
    private readonly TextBox _termInput;
    private readonly TextBox _customCssBox;
    private readonly ToggleSwitch _adblockToggle;

    public ContentAdblockPanel(AppSettings settings, Action onSettingsChanged)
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

        _statsLabel = new Label
        {
            Text = "Iklan / slot diblokir sesi ini: 0",
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(306, 26)),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextSecondary,
            Font = Theme.MonoFont(8f),
            BackColor = Theme.SurfaceBg,
            Padding = PanelLayoutHelper.ScalePadding(this, 8, 0, 8, 0),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 4, 0, 4)
        };
        Controls.Add(_statsLabel);

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Filter Tampilan YouTube", 8));

        var cf = _settings.ContentFilters;
        AddSwitch("Sembunyikan Shorts", "Rak Shorts & hasil pencarian Shorts", cf.HideShorts, v => cf.HideShorts = v);
        AddSwitch("Sembunyikan Kartu Akhir", "Pop-up rekomendasi di akhir video", cf.HideEndscreenCards, v => cf.HideEndscreenCards = v);
        AddSwitch("Sembunyikan Mixes Otomatis", "Playlist Mix di beranda & samping", cf.HideMixes, v => cf.HideMixes = v);
        AddSwitch("Sembunyikan Join & Merch", "Tombol Gabung & rak merchandise", cf.HideMerchAndJoin, v => cf.HideMerchAndJoin = v);
        AddSwitch("Sembunyikan Komentar", null, cf.HideComments, v => cf.HideComments = v);
        AddSwitch("Sembunyikan Live Chat", null, cf.HideLiveChat, v => cf.HideLiveChat = v);
        AddSwitch("Mode Fokus", "Sembunyikan rekomendasi kanan & komentar", cf.FocusMode, v => cf.FocusMode = v);
        AddSwitch("Return YouTube Dislike", "Opsional via API returnyoutubedislikeapi.com", cf.ReturnYouTubeDislike, v => cf.ReturnYouTubeDislike = v);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "SponsorBlock (Opsional)", 2));

        var sb = _settings.SponsorBlock;
        AddSwitch("Aktifkan SponsorBlock", "Lewati segmen otomatis via sponsor.ajay.app", sb.Enabled, v => sb.Enabled = v);
        AddSwitch("  Sponsor Berbayar", null, sb.Sponsor, v => sb.Sponsor = v);
        AddSwitch("  Promosi Diri", null, sb.SelfPromo, v => sb.SelfPromo = v);
        AddSwitch("  Intro / Animasi Awal", null, sb.Intro, v => sb.Intro = v);
        AddSwitch("  Outro / Kredit Akhir", null, sb.Outro, v => sb.Outro = v);
        AddSwitch("  Pengingat Like & Subscribe", null, sb.Interaction, v => sb.Interaction = v);
        AddSwitch("  Segmen Non-Musik", null, sb.MusicOfftopic, v => sb.MusicOfftopic = v);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Blokir Kata Kunci / Channel", 2));
        Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Video di feed yang judul/channel-nya cocok akan disembunyikan."));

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
        Controls.Add(inputRow);

        _termsList = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        Controls.Add(_termsList);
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

    public void UpdateBlockedCount(int count)
    {
        _statsLabel.Text = $"Iklan / slot diblokir sesi ini: {count:N0}";
    }

    public void SyncAdblockToggle()
    {
        _adblockToggle.SetCheckedSilent(_settings.AdblockEnabled);
    }

    private void AddSwitch(string title, string? subtitle, bool initial, Action<bool> setter)
    {
        var (row, _) = PanelLayoutHelper.CreateToggleRow(
            this,
            title,
            subtitle,
            initial,
            Theme.AccentRed,
            v => { setter(v); _onSettingsChanged(); });
        Controls.Add(row);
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
                Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 2)
            };

            var lbl = new Label
            {
                Text = term,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Theme.TextPrimary,
                Font = Theme.UiFont(8.25f),
                Padding = PanelLayoutHelper.ScalePadding(this, 8, 0, 4, 0)
            };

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
