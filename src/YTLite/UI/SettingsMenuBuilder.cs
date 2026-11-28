using YTLite.Core.Settings;
using YTLite.Services;

namespace YTLite.UI;

/// <summary>
/// Builds the Indonesian dark-themed Pengaturan dropdown menu with synced check states.
/// </summary>
public static class SettingsMenuBuilder
{
    public static ContextMenuStrip Build(
        AppSettings settings,
        Func<Task> onSettingsUpdatedWithReloadCheck,
        Func<Task> onResetCache,
        Func<Task> onResetSessionLogout,
        Action onOpenCustomExtensionsFolder)
    {
        var menu = new ContextMenuStrip
        {
            Renderer = DarkColors.CreateMenuRenderer(),
            ShowImageMargin = true,
            ShowCheckMargin = true,
            BackColor = DarkColors.MenuBackground,
            ForeColor = DarkColors.TextPrimary
        };

        ToolStripMenuItem AddToggle(string text, Func<bool> getter, Action<bool> setter)
        {
            var item = new ToolStripMenuItem(text)
            {
                Checked = getter(),
                CheckOnClick = true
            };
            item.Click += async (_, _) =>
            {
                setter(item.Checked);
                try
                {
                    await onSettingsUpdatedWithReloadCheck();
                }
                catch (Exception ex)
                {
                    AppLogger.Error("Settings toggle update failed", ex);
                }
            };
            menu.Items.Add(item);
            return item;
        }

        var h264Item = AddToggle(
            "Paksa Codec H.264 (maks 1080p, paling ringan)",
            () => settings.CodecMode == VideoCodecMode.LiteH264,
            v => settings.CodecMode = v ? VideoCodecMode.LiteH264 : VideoCodecMode.BalancedVp9);

        var visualBloatItem = AddToggle(
            "Matikan Efek Berat (Ambient, Preview, Animasi)",
            () => settings.DisableVisualBloat,
            v => settings.DisableVisualBloat = v);

        menu.Items.Add(new ToolStripSeparator());

        var hideShortsItem = AddToggle(
            "Sembunyikan Shorts",
            () => settings.HideShorts,
            v => settings.HideShorts = v);

        var focusModeItem = AddToggle(
            "Mode Fokus (Sembunyikan Rekomendasi & Komentar)",
            () => settings.FocusMode,
            v => settings.FocusMode = v);

        var sponsorBlockItem = AddToggle(
            "SponsorBlock (Lewati Segmen Sponsor)",
            () => settings.SponsorBlockEnabled,
            v => settings.SponsorBlockEnabled = v);

        menu.Items.Add(new ToolStripSeparator());

        var minimizeTrayItem = AddToggle(
            "Minimize ke System Tray",
            () => settings.MinimizeToTray,
            v => settings.MinimizeToTray = v);

        var closeTrayItem = AddToggle(
            "Tombol X ke System Tray",
            () => settings.CloseToTray,
            v => settings.CloseToTray = v);

        menu.Items.Add(new ToolStripSeparator());

        var resetCacheItem = new ToolStripMenuItem("Reset Cache (Tetap Login)");
        resetCacheItem.Click += async (_, _) =>
        {
            try
            {
                await onResetCache();
            }
            catch (Exception ex)
            {
                AppLogger.Error("Reset Cache menu action failed", ex);
            }
        };
        menu.Items.Add(resetCacheItem);

        var logoutItem = new ToolStripMenuItem("Reset Sesi / Logout Total...");
        logoutItem.Click += async (_, _) =>
        {
            try
            {
                await onResetSessionLogout();
            }
            catch (Exception ex)
            {
                AppLogger.Error("Logout menu action failed", ex);
            }
        };
        menu.Items.Add(logoutItem);

        var openExtItem = new ToolStripMenuItem("Buka Folder Ekstensi Kustom");
        openExtItem.Click += (_, _) => onOpenCustomExtensionsFolder();
        menu.Items.Add(openExtItem);

        menu.Opening += (_, _) =>
        {
            h264Item.Checked = settings.CodecMode == VideoCodecMode.LiteH264;
            visualBloatItem.Checked = settings.DisableVisualBloat;
            hideShortsItem.Checked = settings.HideShorts;
            focusModeItem.Checked = settings.FocusMode;
            sponsorBlockItem.Checked = settings.SponsorBlockEnabled;
            minimizeTrayItem.Checked = settings.MinimizeToTray;
            closeTrayItem.Checked = settings.CloseToTray;
        };

        return menu;
    }
}
