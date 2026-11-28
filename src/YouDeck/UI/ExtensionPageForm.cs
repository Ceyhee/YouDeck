using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using YouDeck.Services;

namespace YouDeck.UI;

/// <summary>
/// Child Obsidian window hosting an extension's dashboard/options page in the shared WebView2 profile.
/// </summary>
public sealed class ExtensionPageForm : Form
{
    private readonly CoreWebView2Environment _sharedEnvironment;
    private readonly string _targetUrl;
    private readonly WebView2 _webView;

    public ExtensionPageForm(
        CoreWebView2Environment sharedEnvironment,
        string targetUrl,
        string title,
        Icon? appIcon)
    {
        _sharedEnvironment = sharedEnvironment;
        _targetUrl = targetUrl;

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = title;
        Size = LogicalToDeviceUnits(new Size(900, 660));
        MinimumSize = LogicalToDeviceUnits(new Size(640, 480));
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.ChromeBg;
        ForeColor = Theme.TextPrimary;
        Icon = appIcon;

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Theme.CanvasBg
        };
        Controls.Add(_webView);

        HandleCreated += (_, _) => NativeWindowHelper.ApplyWindows11Chrome(Handle, !Theme.IsLightTheme, Theme.BorderHairline);
        Shown += async (_, _) => await InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            await _webView.EnsureCoreWebView2Async(_sharedEnvironment);
            if (IsDisposed)
            {
                return;
            }

            var core = _webView.CoreWebView2!;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Navigate(_targetUrl);
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed opening extension dashboard window", ex);
            if (!IsDisposed)
            {
                MessageBox.Show(
                    this,
                    $"Gagal membuka dashboard ekstensi:\n{ex.Message}",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                Close();
            }
        }
    }
}
