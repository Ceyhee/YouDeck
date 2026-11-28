using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using YouDeck.Core.Settings;

namespace YouDeck.Services;

/// <summary>
/// Headless/off-screen live WebView2 verification invoked via `YouDeck.exe --self-check`.
/// Verifies embedded MV3 extension loading, clean Edge UA/CDP override, BalancedVp9 codec behavior
/// (blocking AV1 while keeping VP9 & H.264), YouDeck command bridge, YT Music bridge, and Google Sign-In.
/// </summary>
public static class SelfCheckRunner
{
    public static int Run(string? logPath)
    {
        var exitCode = 1;
        var prevLogging = AppLogger.FileLoggingEnabled;
        AppLogger.FileLoggingEnabled = false;

        using var hostForm = new Form
        {
            ShowInTaskbar = false,
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-20000, -20000),
            Size = new Size(1024, 768),
            Opacity = 0
        };

        var webView = new WebView2 { Dock = DockStyle.Fill };
        hostForm.Controls.Add(webView);

        hostForm.Shown += async (_, _) =>
        {
            try
            {
                exitCode = await ExecuteChecksAsync(webView, logPath);
            }
            catch (Exception ex)
            {
                WriteLog(logPath, JsonSerializer.Serialize(new { ok = false, error = ex.ToString() }));
                exitCode = 1;
            }
            finally
            {
                hostForm.Close();
            }
        };

        try
        {
            Application.Run(hostForm);
            return exitCode;
        }
        finally
        {
            AppLogger.FileLoggingEnabled = prevLogging;
        }
    }

    private static async Task<int> ExecuteChecksAsync(WebView2 webView, string? logPath)
    {
        var tempUserData = Path.Combine(Path.GetTempPath(), $"YouDeck_SelfCheck_{Guid.NewGuid():N}");
        var host = new WebView2HostService(webView, userDataFolderOverride: tempUserData);
        var browserPid = 0;

        try
        {
            await host.InitializeAsync(new AppSettings());
            browserPid = host.BrowserProcessId;
            var core = host.Core ?? throw new InvalidOperationException("CoreWebView2 was null after initialization.");

            var extensions = await core.Profile.GetBrowserExtensionsAsync();
            var adblockExt = extensions.FirstOrDefault(e =>
                string.Equals(e.Name, "YouDeck Adblock", StringComparison.OrdinalIgnoreCase));
            var uBlockExt = extensions.FirstOrDefault(e =>
                e.Name.Contains("uBlock Origin", StringComparison.OrdinalIgnoreCase));
            var extensionLoaded = adblockExt is not null && adblockExt.IsEnabled;
            var uBlockLoaded = uBlockExt is not null && uBlockExt.IsEnabled;

            var (youtubeLoaded, youtubeNavStatus) = await NavigateAndWaitAsync(
                core,
                "https://www.youtube.com",
                "youtube.com",
                TimeSpan.FromSeconds(25));

            var ytInjected = false;
            for (var i = 0; i < 20; i++)
            {
                ytInjected = await EvalBoolAsync(core, "Boolean(window.__YOUDECK_LOADED__)");
                if (ytInjected)
                {
                    break;
                }
                await Task.Delay(250);
            }

            var av1Blocked = await EvalBoolAsync(core, "!MediaSource.isTypeSupported('video/mp4; codecs=\"av01.0.04M.08\"')");
            var vp9Allowed = await EvalBoolAsync(core, "MediaSource.isTypeSupported('video/webm; codecs=\"vp9\"')");
            var h264Allowed = await EvalBoolAsync(core, "MediaSource.isTypeSupported('video/mp4; codecs=\"avc1.42E01E\"')");
            var commandBridgeReady = await EvalBoolAsync(
                core,
                "Boolean(window.__YOUDECK_CMD__ && typeof window.__YOUDECK_CMD__.setVolumeBoost === 'function' && typeof window.__YOUDECK_CMD__.captureFramePng === 'function' && typeof window.__YOUDECK_APPLY_APPEARANCE__ === 'function' && typeof window.__YOUDECK_APPLY_AUDIO_EQ__ === 'function')");
            var uaHasWebView2 = await EvalBoolAsync(
                core,
                "(navigator.userAgentData?.brands || []).some(b => /WebView2/i.test(b.brand)) || /WebView/i.test(navigator.userAgent)");

            var (ytMusicLoaded, ytMusicNavStatus) = await NavigateAndWaitAsync(
                core,
                "https://music.youtube.com",
                "music.youtube.com",
                TimeSpan.FromSeconds(25));

            var ytInjectedOnMusic = false;
            for (var i = 0; i < 20; i++)
            {
                ytInjectedOnMusic = await EvalBoolAsync(core, "Boolean(window.__YOUDECK_LOADED__)");
                if (ytInjectedOnMusic)
                {
                    break;
                }
                await Task.Delay(250);
            }

            var musicBridgeReady = await EvalBoolAsync(
                core,
                "Boolean(window.__YOUDECK_CMD__ && typeof window.__YOUDECK_CMD__.musicTogglePlay === 'function' && typeof window.__YOUDECK_CMD__.musicNext === 'function' && typeof window.__YOUDECK_APPLY_MUSIC__ === 'function')");

            var (googleAuthLoaded, googleNavStatus) = await NavigateAndWaitAsync(
                core,
                "https://accounts.google.com/ServiceLogin?service=youtube",
                "accounts.google.com",
                TimeSpan.FromSeconds(25));

            for (var i = 0; i < 20; i++)
            {
                var ready = await EvalBoolAsync(
                    core,
                    "document.readyState === 'complete' && ((document.body && document.body.innerText.trim().length > 20) || Boolean(document.querySelector('input[type=\"email\"], #identifierId')))");
                if (ready)
                {
                    break;
                }
                await Task.Delay(250);
            }

            var ytInjectedOnAuth = await EvalBoolAsync(core, "Boolean(window.__YOUDECK_LOADED__)");
            var authCheckJson = await core.ExecuteScriptAsync("""
                (() => {
                  const text = (document.body && document.body.innerText ? document.body.innerText : "").toLowerCase();
                  const href = location.href.toLowerCase();
                  const blocked =
                    text.includes("browser or app may not be secure") ||
                    text.includes("browser atau aplikasi ini mungkin tidak aman") ||
                    text.includes("disallowed_useragent") ||
                    href.includes("disallowed_useragent");
                  const hasEmailInput = Boolean(document.querySelector('input[type="email"], #identifierId'));
                  return {
                    url: location.href,
                    title: document.title,
                    blocked,
                    hasEmailInput
                  };
                })()
                """);

            using var authDoc = JsonDocument.Parse(authCheckJson);
            var authRoot = authDoc.RootElement;
            var googleAuthBlocked = authRoot.GetProperty("blocked").GetBoolean();
            var googleAuthHasEmailInput = authRoot.GetProperty("hasEmailInput").GetBoolean();
            var finalGoogleAuthUrl = authRoot.GetProperty("url").GetString();
            var googleAuthTitle = authRoot.GetProperty("title").GetString();

            var allPassed =
                extensionLoaded &&
                uBlockLoaded &&
                !uaHasWebView2 &&
                youtubeLoaded &&
                ytInjected &&
                av1Blocked &&
                vp9Allowed &&
                h264Allowed &&
                commandBridgeReady &&
                ytMusicLoaded &&
                ytInjectedOnMusic &&
                musicBridgeReady &&
                googleAuthLoaded &&
                !ytInjectedOnAuth &&
                !googleAuthBlocked;

            var report = JsonSerializer.Serialize(new
            {
                ok = allPassed,
                loadedExtensionCount = extensions.Count,
                extensionLoaded,
                extensionName = adblockExt?.Name,
                uBlockLoaded,
                uBlockName = uBlockExt?.Name,
                uBlockId = uBlockExt?.Id,
                uaHasWebView2,
                youtubeLoaded,
                youtubeNavStatus,
                youDeckInjectedOnYouTube = ytInjected,
                av1Blocked,
                vp9Allowed,
                h264Allowed,
                commandBridgeReady,
                ytMusicLoaded,
                ytMusicNavStatus,
                youDeckInjectedOnMusic = ytInjectedOnMusic,
                musicBridgeReady,
                googleAuthLoaded,
                googleNavStatus,
                googleAuthHasEmailInput,
                youDeckInjectedOnGoogleAuth = ytInjectedOnAuth,
                googleAuthBlockedBySecurityCheck = googleAuthBlocked,
                finalGoogleAuthUrl,
                googleAuthTitle
            }, new JsonSerializerOptions { WriteIndented = true });

            WriteLog(logPath, report);
            return allPassed ? 0 : 1;
        }
        finally
        {
            try
            {
                webView.Dispose();
            }
            catch
            {
                // Ignore dispose errors during cleanup.
            }

            if (browserPid > 0)
            {
                try
                {
                    using var proc = Process.GetProcessById(browserPid);
                    proc.WaitForExit(3000);
                }
                catch
                {
                    // Process already exited.
                }
            }

            for (var attempt = 0; attempt < 15; attempt++)
            {
                try
                {
                    if (Directory.Exists(tempUserData))
                    {
                        Directory.Delete(tempUserData, recursive: true);
                    }
                    break;
                }
                catch
                {
                    await Task.Delay(250);
                }
            }
        }
    }

    private static async Task<(bool Success, string Status)> NavigateAndWaitAsync(
        CoreWebView2 core,
        string url,
        string expectedHostContains,
        TimeSpan timeout)
    {
        var tcs = new TaskCompletionSource<(bool, string)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var seenStatuses = new List<string>();

        void Handler(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            seenStatuses.Add($"{(e.IsSuccess ? "OK" : "ERR")}:{e.WebErrorStatus}({core.Source})");

            if (!e.IsSuccess &&
                (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled ||
                 e.WebErrorStatus == CoreWebView2WebErrorStatus.ConnectionAborted))
            {
                return;
            }

            if (e.IsSuccess && !core.Source.Contains(expectedHostContains, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            tcs.TrySetResult((e.IsSuccess, string.Join(" -> ", seenStatuses)));
        }

        core.NavigationCompleted += Handler;
        try
        {
            core.Navigate(url);
            var completed = await Task.WhenAny(tcs.Task, Task.Delay(timeout));
            if (completed == tcs.Task)
            {
                return await tcs.Task;
            }
            return (false, $"Timeout({string.Join(" -> ", seenStatuses)})");
        }
        finally
        {
            core.NavigationCompleted -= Handler;
        }
    }

    private static async Task<bool> EvalBoolAsync(CoreWebView2 core, string expression)
    {
        var raw = await core.ExecuteScriptAsync(expression);
        return string.Equals(raw?.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    private static void WriteLog(string? logPath, string content)
    {
        if (!string.IsNullOrWhiteSpace(logPath))
        {
            var dir = Path.GetDirectoryName(logPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(logPath, content);
        }

        Console.WriteLine(content);
    }
}
