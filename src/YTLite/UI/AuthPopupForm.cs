using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using YTLite.Core.Navigation;
using YTLite.Services;

namespace YTLite.UI;

/// <summary>
/// Minimal child browser window sharing the main WebView2 environment so Google Sign-In,
/// 2FA, and nested third-party SSO popups preserve window.opener and session cookies.
/// </summary>
public sealed class AuthPopupForm : Form
{
    private readonly CoreWebView2Environment _sharedEnvironment;
    private readonly CoreWebView2NewWindowRequestedEventArgs _requestArgs;
    private readonly CoreWebView2Deferral _deferral;
    private readonly Func<CoreWebView2, Task> _configureCore;
    private readonly Action<string>? _navigateMainWindow;
    private readonly WebView2 _webView;
    private bool _deferralCompleted;

    public AuthPopupForm(
        CoreWebView2Environment sharedEnvironment,
        CoreWebView2NewWindowRequestedEventArgs requestArgs,
        CoreWebView2Deferral deferral,
        Func<CoreWebView2, Task> configureCore,
        Icon? appIcon,
        Action<string>? navigateMainWindow = null)
    {
        _sharedEnvironment = sharedEnvironment;
        _requestArgs = requestArgs;
        _deferral = deferral;
        _configureCore = configureCore;
        _navigateMainWindow = navigateMainWindow;

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Login Google - YTLite";
        Size = LogicalToDeviceUnits(new Size(520, 680));
        StartPosition = FormStartPosition.CenterParent;
        BackColor = DarkColors.ToolbarBackground;
        ForeColor = DarkColors.TextPrimary;
        Icon = appIcon;

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = DarkColors.ToolbarBackground
        };
        Controls.Add(_webView);

        HandleCreated += (_, _) => NativeWindowHelper.ApplyDarkTitleBar(Handle);
        Shown += async (_, _) => await InitializePopupAsync();
        FormClosed += (_, _) => CompleteDeferralSafe();
    }

    private async Task InitializePopupAsync()
    {
        try
        {
            await _webView.EnsureCoreWebView2Async(_sharedEnvironment);
            if (IsDisposed)
            {
                _requestArgs.Handled = true;
                return;
            }

            var core = _webView.CoreWebView2!;
            await _configureCore(core);

            core.DocumentTitleChanged += (_, _) =>
            {
                if (!IsDisposed && !string.IsNullOrWhiteSpace(core.DocumentTitle))
                {
                    Text = $"{core.DocumentTitle} - YTLite";
                }
            };

            core.WindowCloseRequested += (_, _) =>
            {
                if (!IsDisposed)
                {
                    BeginInvoke(Close);
                }
            };

            core.NewWindowRequested += OnNestedNewWindowRequested;
            _requestArgs.NewWindow = core;
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed to initialize Google Auth popup", ex);
            _requestArgs.Handled = true;
            if (!IsDisposed)
            {
                BeginInvoke(Close);
            }
        }
        finally
        {
            CompleteDeferralSafe();
        }
    }

    private void OnNestedNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        var sourceUrl = e.OriginalSourceFrameInfo?.Source ?? _webView.Source?.ToString();
        var action = UrlPolicy.ClassifyNewWindow(e.Uri, sourceUrl, inAuthChain: true);

        if (action == PopupAction.OpenAuthPopup)
        {
            var nestedDeferral = e.GetDeferral();
            var nested = new AuthPopupForm(
                _sharedEnvironment,
                e,
                nestedDeferral,
                _configureCore,
                Icon,
                _navigateMainWindow);
            nested.Show(this);
            return;
        }

        e.Handled = true;
        if (action == PopupAction.NavigateMainWindow)
        {
            _navigateMainWindow?.Invoke(e.Uri);
            return;
        }

        if (action == PopupAction.OpenExternalBrowser &&
            Uri.TryCreate(e.Uri, UriKind.Absolute, out var externalUri) &&
            (externalUri.Scheme == Uri.UriSchemeHttp || externalUri.Scheme == Uri.UriSchemeHttps))
        {
            Process.Start(new ProcessStartInfo(externalUri.AbsoluteUri) { UseShellExecute = true });
        }
    }

    private void CompleteDeferralSafe()
    {
        if (_deferralCompleted)
        {
            return;
        }
        _deferralCompleted = true;
        try
        {
            _deferral.Complete();
        }
        catch
        {
            // Already completed or disposed.
        }
    }
}
