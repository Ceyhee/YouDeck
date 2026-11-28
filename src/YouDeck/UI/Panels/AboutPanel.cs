using YouDeck.Core;
using YouDeck.Services;
using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// Application information, version, author credits, and GitHub Release update checker panel.
/// </summary>
public sealed class AboutPanel : FlowLayoutPanel
{
    private readonly Action<string> _onOpenExternalUrl;
    private readonly Action _onVersionCopied;

    private readonly Panel _heroCard;
    private readonly Label _updateStatusLabel;
    private readonly VectorIconButton _btnCheckUpdate;
    private readonly VectorIconButton _btnOpenRelease;

    private string _latestReleaseUrl = AppMetadata.ReleasesUrl;
    private bool _checkingUpdate;

    public AboutPanel(Action<string> onOpenExternalUrl, Action onVersionCopied)
    {
        _onOpenExternalUrl = onOpenExternalUrl;
        _onVersionCopied = onVersionCopied;

        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        _heroCard = new Panel
        {
            Size = LogicalToDeviceUnits(new Size(306, 76)),
            BackColor = Theme.SurfaceBg,
            Tag = ThemeBinder.RoleSurface,
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 6)
        };
        _heroCard.Paint += OnPaintHeroCard;

        var appTitle = ThemeBinder.BindFont(new Label
        {
            Text = AppMetadata.AppName,
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(150, 24)),
            Location = new Point(LogicalToDeviceUnits(60), LogicalToDeviceUnits(14)),
            ForeColor = Theme.TextPrimary,
            Tag = ThemeBinder.RoleTextPrimary,
            TextAlign = ContentAlignment.MiddleLeft
        }, 12f, FontStyle.Bold);

        var versionBadge = ThemeBinder.BindFont(new Label
        {
            Text = AppMetadata.VersionTag,
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(68, 20)),
            Location = new Point(LogicalToDeviceUnits(226), LogicalToDeviceUnits(16)),
            BackColor = Theme.ChromeBg,
            ForeColor = Theme.AccentGreen,
            TextAlign = ContentAlignment.MiddleCenter
        }, 8f, FontStyle.Bold, isMono: true);

        var appTagline = ThemeBinder.BindFont(new Label
        {
            Text = "YouTube & YouTube Music Desktop Studio",
            UseMnemonic = false,
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(236, 18)),
            Location = new Point(LogicalToDeviceUnits(60), LogicalToDeviceUnits(42)),
            ForeColor = Theme.TextSecondary,
            Tag = ThemeBinder.RoleTextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        }, 8f);

        _heroCard.Controls.AddRange([appTitle, versionBadge, appTagline]);
        Controls.Add(_heroCard);

        Controls.Add(PanelLayoutHelper.CreateHintLabel(
            this,
            "Aplikasi desktop portable ringan dengan Dual Adblock MV3, Studio Filter Video GPU, Equalizer 10-Band, Kustomisasi Tema & Layout, serta penyimpanan mandiri di folder Data\\."));

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Informasi Aplikasi & Pembuat", 2));

        var infoCard = new Panel
        {
            Size = LogicalToDeviceUnits(new Size(306, 152)),
            BackColor = Theme.SurfaceBg,
            Tag = ThemeBinder.RoleSurface,
            Padding = PanelLayoutHelper.ScalePadding(this, 10, 8, 10, 8),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 6)
        };
        infoCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, infoCard.Width - 1, infoCard.Height - 1);
        };

        AddInfoRow(infoCard, 8, "Pembuat", AppMetadata.AuthorName);
        AddInfoRow(infoCard, 31, "Versi", AppMetadata.VersionTag, isMono: true);
        AddInfoRow(infoCard, 54, "Target", "Win x64 Standalone (R2R)");
        AddInfoRow(infoCard, 77, "Engine", ".NET 10 • WebView2 • uBOL MV3");
        AddInfoRow(infoCard, 100, "Data", "Portable (Data\\ sebelah EXE)");
        AddInfoRow(infoCard, 123, "Lisensi", AppMetadata.LicenseName);
        Controls.Add(infoCard);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Pembaruan (GitHub Releases)", 2));

        _updateStatusLabel = ThemeBinder.BindFont(new Label
        {
            Text = $"Versi terpasang: {AppMetadata.VersionTag} • Siap cek update",
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(306, 34)),
            BackColor = Theme.SurfaceBg,
            ForeColor = Theme.TextSecondary,
            Tag = ThemeBinder.RoleSurfaceBg,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = PanelLayoutHelper.ScalePadding(this, 8, 0, 8, 0),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 6)
        }, 7.75f, FontStyle.Regular, isMono: true);
        Controls.Add(_updateStatusLabel);

        _btnCheckUpdate = PanelLayoutHelper.CreateButton(this, "Cek Pembaruan dari GitHub", VectorIcon.Reload, 306, 30);
        _btnCheckUpdate.Click += async (_, _) => await CheckUpdatesAsync();
        Controls.Add(_btnCheckUpdate);

        _btnOpenRelease = PanelLayoutHelper.CreateButton(this, "Unduh Rilis Terbaru di GitHub", VectorIcon.ExternalOpen, 306, 30);
        _btnOpenRelease.IsActive = true;
        _btnOpenRelease.Visible = false;
        _btnOpenRelease.Click += (_, _) => _onOpenExternalUrl(_latestReleaseUrl);
        Controls.Add(_btnOpenRelease);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Tautan Resmi & Diagnostik", 2));

        var linksRow1 = CreatePairRow();
        var btnRepo = PanelLayoutHelper.CreateButton(this, "Repository GitHub", VectorIcon.ExternalOpen, 151, 28);
        btnRepo.Click += (_, _) => _onOpenExternalUrl(AppMetadata.RepositoryUrl);
        var btnAuthor = PanelLayoutHelper.CreateButton(this, $"GitHub {AppMetadata.AuthorName}", VectorIcon.Bookmark, 151, 28);
        btnAuthor.Click += (_, _) => _onOpenExternalUrl(AppMetadata.AuthorGitHubUrl);
        linksRow1.Controls.AddRange([btnRepo, btnAuthor]);
        Controls.Add(linksRow1);

        var linksRow2 = CreatePairRow();
        var btnReleases = PanelLayoutHelper.CreateButton(this, "Halaman Rilis", VectorIcon.FolderOpen, 151, 28);
        btnReleases.Click += (_, _) => _onOpenExternalUrl(AppMetadata.ReleasesUrl);
        var btnCopy = PanelLayoutHelper.CreateButton(this, "Salin Info Versi", VectorIcon.Compare, 151, 28);
        btnCopy.Click += (_, _) => CopyVersionInfo();
        linksRow2.Controls.AddRange([btnReleases, btnCopy]);
        Controls.Add(linksRow2);
    }

    private void OnPaintHeroCard(object? sender, PaintEventArgs e)
    {
        using (var pen = new Pen(Theme.BorderHairline, 1f))
        {
            e.Graphics.DrawRectangle(pen, 0, 0, _heroCard.Width - 1, _heroCard.Height - 1);
        }

        var box = new RectangleF(
            LogicalToDeviceUnits(12),
            LogicalToDeviceUnits(16),
            LogicalToDeviceUnits(38),
            LogicalToDeviceUnits(38));

        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var path = Theme.CreateRoundedPath(box, LogicalToDeviceUnits(9)))
        using (var bgBrush = new SolidBrush(Theme.ChromeBg))
        using (var borderPen = new Pen(Theme.BorderSubtle, 1f))
        {
            e.Graphics.FillPath(bgBrush, path);
            e.Graphics.DrawPath(borderPen, path);
        }

        var iconPx = LogicalToDeviceUnits(24);
        VectorIcons.Draw(
            e.Graphics,
            VectorIcon.BrandPlay,
            new RectangleF(
                box.X + (box.Width - iconPx) / 2f,
                box.Y + (box.Height - iconPx) / 2f,
                iconPx,
                iconPx),
            Theme.AccentRed);
    }

    private FlowLayoutPanel CreatePairRow() => new()
    {
        Size = LogicalToDeviceUnits(new Size(310, 34)),
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        BackColor = Color.Transparent,
        Margin = new Padding(0)
    };

    private void AddInfoRow(Panel card, int yLogical, string key, string value, bool isMono = false)
    {
        var keyLbl = ThemeBinder.BindFont(new Label
        {
            Text = key,
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(84, 20)),
            Location = new Point(LogicalToDeviceUnits(10), LogicalToDeviceUnits(yLogical)),
            ForeColor = Theme.TextMuted,
            Tag = ThemeBinder.RoleTextMuted,
            TextAlign = ContentAlignment.MiddleLeft
        }, 8f);

        var valLbl = ThemeBinder.BindFont(new Label
        {
            Text = value,
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(202, 20)),
            Location = new Point(LogicalToDeviceUnits(94), LogicalToDeviceUnits(yLogical)),
            ForeColor = Theme.TextPrimary,
            Tag = ThemeBinder.RoleTextPrimary,
            TextAlign = ContentAlignment.MiddleRight,
            AutoEllipsis = true
        }, 8f, isMono ? FontStyle.Bold : FontStyle.Regular, isMono);

        card.Controls.AddRange([keyLbl, valLbl]);
    }

    private async Task CheckUpdatesAsync()
    {
        if (_checkingUpdate || IsDisposed)
        {
            return;
        }

        _checkingUpdate = true;
        _btnCheckUpdate.Enabled = false;
        _updateStatusLabel.Text = "Memeriksa pembaruan di GitHub...";
        _updateStatusLabel.ForeColor = Theme.TextSecondary;

        try
        {
            var res = await UpdateCheckerService.CheckLatestReleaseAsync();
            if (IsDisposed)
            {
                return;
            }

            _latestReleaseUrl = res.ReleaseUrl;
            _updateStatusLabel.Text = res.Message;
            _updateStatusLabel.ForeColor = !res.Success
                ? Theme.AccentAmber
                : res.UpdateAvailable
                    ? Theme.AccentAmber
                    : Theme.AccentGreen;
            _btnOpenRelease.Visible = res.UpdateAvailable;
            if (res.UpdateAvailable)
            {
                _btnOpenRelease.Text = $"Unduh {res.LatestTag} di GitHub";
            }
            PerformLayout();
        }
        finally
        {
            _checkingUpdate = false;
            if (!IsDisposed)
            {
                _btnCheckUpdate.Enabled = true;
            }
        }
    }

    private void CopyVersionInfo()
    {
        try
        {
            Clipboard.SetText(AppMetadata.BuildDiagnosticSummary());
            _onVersionCopied();
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Failed copying version info: {ex.Message}");
        }
    }
}
