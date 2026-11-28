using YouDeck.Core;
using YouDeck.Core.Settings;
using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// System behavior, performance, storage cleanup, and keyboard shortcut reference panel.
/// </summary>
public sealed class SystemSettingsPanel : FlowLayoutPanel
{
    private readonly AppSettings _settings;
    private readonly ToggleSwitch _hideMiniGuideToggle;

    public SystemSettingsPanel(
        AppSettings settings,
        Action onSettingsChanged,
        Action onTrimRam,
        Action onOpenScreenshotsFolder,
        Action onOpenExtensionsFolder,
        Action onLogout,
        Action? onOpenAbout = null)
    {
        _settings = settings;
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Performa & Tampilan", 2));

        AddToggle("Matikan Efek Berat", "Ambient mode, preview hover, & animasi UI", settings.DisableVisualBloat, v => settings.DisableVisualBloat = v);
        _hideMiniGuideToggle = AddToggle("Sembunyikan Sidebar Mini YouTube", "Opsional: sembunyikan bilah navigasi kiri bawaan YouTube", settings.HideYouTubeMiniGuide, v => settings.HideYouTubeMiniGuide = v);
        AddToggle("Minimize ke System Tray", "Audio tetap jalan saat jendela di-minimize", settings.MinimizeToTray, v => settings.MinimizeToTray = v);
        AddToggle("Tombol X ke System Tray", "Klik X menyembunyikan jendela alih-alih keluar", settings.CloseToTray, v => settings.CloseToTray = v);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Memori, Folder & Sesi Akun", 2));

        var btnRam = PanelLayoutHelper.CreateButton(this, "Hemat RAM & Bersihkan Cache (Tetap Login)", VectorIcon.RamTrim, 306, 30);
        btnRam.Click += (_, _) => onTrimRam();
        Controls.Add(btnRam);

        var btnShots = PanelLayoutHelper.CreateButton(this, "Buka Folder Screenshot", VectorIcon.Camera, 306, 30);
        btnShots.Click += (_, _) => onOpenScreenshotsFolder();
        Controls.Add(btnShots);

        var btnExt = PanelLayoutHelper.CreateButton(this, "Buka Folder Ekstensi Kustom", VectorIcon.Settings, 306, 30);
        btnExt.Click += (_, _) => onOpenExtensionsFolder();
        Controls.Add(btnExt);

        var btnLogout = PanelLayoutHelper.CreateButton(this, "Reset Sesi / Logout Total...", VectorIcon.Trash, 306, 30);
        btnLogout.IsDangerHover = true;
        btnLogout.Click += (_, _) => onLogout();
        Controls.Add(btnLogout);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Pintasan Keyboard Cepat", 2));

        var shortcutBox = ThemeBinder.BindFont(new Label
        {
            Text =
                "Ctrl + K          Command Palette & Cari URL\n" +
                "Ctrl + 1 / Ctrl+2 Pindah Mode YouTube ↔ YT Music\n" +
                "Alt+Shift+P / ◄ ► Play/Pause, Prev, Next Musik\n" +
                "F11               Fullscreen Layar Penuh\n" +
                "Esc               Keluar Fullscreen / Zen / Panel\n" +
                "Arahkan Mouse     Ke tepi atas saat Fullscreen/Zen\n" +
                "Ctrl + Shift + M  Mini-Player Always on Top\n" +
                "Ctrl + Shift + T  Zen Mode (Sembunyikan Chrome)\n" +
                "Ctrl + Shift + S  Screenshot Frame Video PNG\n" +
                "Alt + Panah       Kembali / Maju Halaman\n" +
                "F5                Muat Ulang Halaman",
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(306, 178)),
            BackColor = Theme.SurfaceBg,
            ForeColor = Theme.TextSecondary,
            Tag = ThemeBinder.RoleSurface,
            Padding = PanelLayoutHelper.ScalePadding(this, 10, 8, 10, 8),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        }, 7.75f, FontStyle.Regular, isMono: true);
        Controls.Add(shortcutBox);

        if (onOpenAbout is not null)
        {
            var btnAbout = PanelLayoutHelper.CreateButton(
                this,
                $"Tentang {AppMetadata.AppName} {AppMetadata.VersionTag} • oleh {AppMetadata.AuthorName}",
                VectorIcon.Info,
                306,
                28);
            btnAbout.Margin = PanelLayoutHelper.ScalePadding(this, 0, 6, 0, 2);
            btnAbout.Click += (_, _) => onOpenAbout();
            Controls.Add(btnAbout);
        }

        ToggleSwitch AddToggle(string title, string subtitle, bool initial, Action<bool> setter)
        {
            var (row, toggle) = PanelLayoutHelper.CreateToggleRow(
                this,
                title,
                subtitle,
                initial,
                Theme.AccentRed,
                v => { setter(v); onSettingsChanged(); });
            Controls.Add(row);
            return toggle;
        }
    }

    public void SyncFromSettings()
    {
        _hideMiniGuideToggle.SetCheckedSilent(_settings.HideYouTubeMiniGuide);
    }
}
