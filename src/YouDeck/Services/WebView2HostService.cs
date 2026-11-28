using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using YouDeck.Core.Extensions;
using YouDeck.Core.Navigation;
using YouDeck.Core.Scripts;
using YouDeck.Core.Settings;

namespace YouDeck.Services;

public sealed record VideoInfoSnapshot(
    string VideoId,
    string Title,
    string Channel,
    int CurrentTime,
    int Duration,
    double PlaybackRate,
    bool Paused);

public sealed record HostHotkeyMessage(string Key, bool HadDomFullscreen);

public sealed record MusicStateSnapshot(
    bool IsMusicHost,
    string Title,
    string Artist,
    string CoverUrl,
    int CurrentTime,
    int Duration,
    bool Paused,
    bool Liked,
    bool Disliked,
    string RepeatMode,
    bool Shuffled);

/// <summary>
/// Manages WebView2 environment creation, clean Edge UA/CDP masking, MV3 extension lifecycle,
/// script injection, command bridge, RAM trimming, and tray suspension.
/// </summary>
public sealed class WebView2HostService
{
    private readonly WebView2 _webView;
    private readonly string _baseDirectory;
    private readonly string _userDataFolder;
    private CoreWebView2Environment? _environment;
    private CoreWebView2BrowserExtension? _builtInAdblockExtension;
    private CoreWebView2BrowserExtension? _uBlockOriginExtension;
    private NormalizedUserAgent? _normalizedUserAgent;
    private string? _currentScriptId;
    private string _coreJs = string.Empty;
    private string _injectJs = string.Empty;

    public WebView2HostService(WebView2 webView, string? baseDirectoryOverride = null, string? userDataFolderOverride = null)
    {
        _webView = webView;
        _baseDirectory = baseDirectoryOverride ?? AppContext.BaseDirectory;
        _userDataFolder = userDataFolderOverride ?? Path.Combine(_baseDirectory, "Data", "WebView2");
    }

    public CoreWebView2Environment? Environment => _environment;
    public CoreWebView2? Core => _webView.CoreWebView2;
    public int BrowserProcessId => _webView.CoreWebView2 is null ? 0 : unchecked((int)_webView.CoreWebView2.BrowserProcessId);
    public bool IsUBlockOriginLoaded => _uBlockOriginExtension is not null;
    public bool IsUBlockOriginEnabled => _uBlockOriginExtension?.IsEnabled == true;
    public string? UBlockOriginExtensionId => _uBlockOriginExtension?.Id;
    public string? UBlockOriginDisplayName => _uBlockOriginExtension?.Name;

    public event EventHandler<bool>? PlaybackStateChanged;
    public event EventHandler<int>? BlockedAdsDeltaReceived;
    public event EventHandler? VideoEndedReceived;
    public event EventHandler<HostHotkeyMessage>? HotkeyReceived;
    public event EventHandler<MusicStateSnapshot>? MusicStateReceived;

    public async Task InitializeAsync(AppSettings settings)
    {
        Directory.CreateDirectory(_userDataFolder);
        Directory.CreateDirectory(Path.Combine(_baseDirectory, "Data", "Extensions"));

        _coreJs = EmbeddedAssets.ReadText(EmbeddedAssets.CoreJsResource);
        _injectJs = EmbeddedAssets.ReadText(EmbeddedAssets.InjectJsResource);

        var options = new CoreWebView2EnvironmentOptions
        {
            AreBrowserExtensionsEnabled = true,
            AdditionalBrowserArguments =
                "--disable-features=msEdgeSidebarV2,msEdgeShopping,Translate,MediaRouter " +
                "--disable-component-update --disable-breakpad --no-pings --disable-domain-reliability"
        };

        _environment = await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: _userDataFolder,
            options: options);

        await _webView.EnsureCoreWebView2Async(_environment);

        var core = _webView.CoreWebView2!;
        _normalizedUserAgent = UserAgentNormalizer.BuildFromRuntimeVersion(_environment.BrowserVersionString);

        await ConfigureCoreWebViewAsync(core);
        await SyncExtensionsAsync(core, settings);

        var script = ScriptConfigBuilder.BuildDocumentStartScript(settings, _coreJs, _injectJs);
        _currentScriptId = await core.AddScriptToExecuteOnDocumentCreatedAsync(script);

        core.WebMessageReceived += OnWebMessageReceived;
    }

    public async Task ConfigureCoreWebViewAsync(CoreWebView2 targetCore)
    {
        targetCore.Settings.IsStatusBarEnabled = false;
        targetCore.Settings.AreDefaultContextMenusEnabled = true;
        targetCore.Settings.IsSwipeNavigationEnabled = false;
        targetCore.Settings.AreDevToolsEnabled = false;

        if (_normalizedUserAgent is not null)
        {
            targetCore.Settings.UserAgent = _normalizedUserAgent.UserAgent;
            try
            {
                await targetCore.CallDevToolsProtocolMethodAsync(
                    "Emulation.setUserAgentOverride",
                    _normalizedUserAgent.CdpOverrideJson);
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"CDP Emulation.setUserAgentOverride warning: {ex.Message}");
            }
        }
    }

    public Task ApplyLiveVideoFiltersOnlyAsync(VideoFilterSettings filters) =>
        ExecuteLiveUpdaterAsync("__YOUDECK_APPLY_VIDEO_FILTERS__", new
        {
            enabled = filters.Enabled,
            sharpen = filters.Sharpen,
            brightness = filters.Brightness,
            contrast = filters.Contrast,
            saturation = filters.Saturation,
            gamma = filters.Gamma,
            warmth = filters.Warmth,
            hue = filters.Hue,
            grayscale = filters.Grayscale
        }, nameof(ApplyLiveVideoFiltersOnlyAsync));

    public Task ApplyLiveAppearanceOnlyAsync(AppSettings settings) =>
        ExecuteLiveUpdaterAsync(
            "__YOUDECK_APPLY_APPEARANCE__",
            ScriptConfigBuilder.BuildAppearancePayload(settings.Appearance),
            nameof(ApplyLiveAppearanceOnlyAsync));

    public Task ApplyLiveAudioEqOnlyAsync(AudioEqSettings eq) =>
        ExecuteLiveUpdaterAsync(
            "__YOUDECK_APPLY_AUDIO_EQ__",
            ScriptConfigBuilder.BuildAudioEqPayload(eq),
            nameof(ApplyLiveAudioEqOnlyAsync));

    public Task ApplyLiveMusicOnlyAsync(MusicSettings music) =>
        ExecuteLiveUpdaterAsync(
            "__YOUDECK_APPLY_MUSIC__",
            ScriptConfigBuilder.BuildMusicPayload(music),
            nameof(ApplyLiveMusicOnlyAsync));

    private async Task ExecuteLiveUpdaterAsync(string fnName, object payload, string callerName)
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(payload);
            await core.ExecuteScriptAsync($"window.{fnName}?.({json});");
        }
        catch (Exception ex)
        {
            AppLogger.Error($"{callerName} failed", ex);
        }
    }

    public async Task ApplyLiveConfigOnlyAsync(AppSettings settings)
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return;
        }

        try
        {
            var configJson = ScriptConfigBuilder.BuildConfigJson(settings);
            await core.ExecuteScriptAsync($"window.__YOUDECK_APPLY_CONFIG__?.({configJson});");
        }
        catch (Exception ex)
        {
            AppLogger.Error("ApplyLiveConfigOnlyAsync failed", ex);
        }
    }

    public async Task ApplySettingsAsync(
        AppSettings settings,
        bool reloadIfCodecChanged,
        VideoCodecMode previousCodecMode)
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return;
        }

        try
        {
            if (_builtInAdblockExtension is not null &&
                _builtInAdblockExtension.IsEnabled != settings.AdblockEnabled)
            {
                await _builtInAdblockExtension.EnableAsync(settings.AdblockEnabled);
            }

            if (_uBlockOriginExtension is not null)
            {
                var wantUbol = settings.AdblockEnabled && settings.UBlockOriginEnabled;
                if (_uBlockOriginExtension.IsEnabled != wantUbol)
                {
                    await _uBlockOriginExtension.EnableAsync(wantUbol);
                }
            }

            if (!string.IsNullOrEmpty(_currentScriptId))
            {
                core.RemoveScriptToExecuteOnDocumentCreated(_currentScriptId);
            }

            var nextScript = ScriptConfigBuilder.BuildDocumentStartScript(settings, _coreJs, _injectJs);
            _currentScriptId = await core.AddScriptToExecuteOnDocumentCreatedAsync(nextScript);

            var configJson = ScriptConfigBuilder.BuildConfigJson(settings);
            await core.ExecuteScriptAsync($"window.__YOUDECK_APPLY_CONFIG__?.({configJson});");

            if (reloadIfCodecChanged && previousCodecMode != settings.CodecMode)
            {
                core.Reload();
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error("ApplySettingsAsync failed", ex);
        }
    }

    public async Task ExecuteCommandAsync(string methodName, params object?[] args)
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return;
        }

        try
        {
            var serializedArgs = string.Join(", ", args.Select(static a => JsonSerializer.Serialize(a)));
            await core.ExecuteScriptAsync($"window.__YOUDECK_CMD__?.{methodName}?.({serializedArgs});");
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"ExecuteCommandAsync({methodName}) failed: {ex.Message}");
        }
    }

    public async Task<VideoInfoSnapshot?> GetCurrentVideoInfoAsync()
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return null;
        }

        try
        {
            var raw = await core.ExecuteScriptAsync("window.__YOUDECK_CMD__?.getVideoInfo?.() ?? null");
            if (string.IsNullOrWhiteSpace(raw) || raw == "null")
            {
                return null;
            }

            using var doc = JsonDocument.Parse(raw);
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            return new VideoInfoSnapshot(
                VideoId: r.TryGetProperty("videoId", out var vid) ? vid.GetString() ?? "" : "",
                Title: r.TryGetProperty("title", out var title) ? title.GetString() ?? "" : "",
                Channel: r.TryGetProperty("channel", out var chan) ? chan.GetString() ?? "" : "",
                CurrentTime: r.TryGetProperty("currentTime", out var ct) && ct.TryGetInt32(out var cti) ? cti : 0,
                Duration: r.TryGetProperty("duration", out var dur) && dur.TryGetInt32(out var duri) ? duri : 0,
                PlaybackRate: r.TryGetProperty("playbackRate", out var pr) && pr.TryGetDouble(out var prd) ? prd : 1.0,
                Paused: r.TryGetProperty("paused", out var pa) && pa.ValueKind == JsonValueKind.True);
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"GetCurrentVideoInfoAsync failed: {ex.Message}");
            return null;
        }
    }

    public async Task<byte[]?> CaptureFramePngAsync()
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return null;
        }

        try
        {
            var raw = await core.ExecuteScriptAsync("window.__YOUDECK_CMD__?.captureFramePng?.() ?? null");
            if (!string.IsNullOrWhiteSpace(raw) && raw != "null")
            {
                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;
                if (root.TryGetProperty("ok", out var okProp) &&
                    okProp.ValueKind == JsonValueKind.True &&
                    root.TryGetProperty("dataUrl", out var dataProp))
                {
                    var dataUrl = dataProp.GetString();
                    const string prefix = "data:image/png;base64,";
                    if (!string.IsNullOrEmpty(dataUrl) && dataUrl.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        return Convert.FromBase64String(dataUrl[prefix.Length..]);
                    }
                }
            }

            using var ms = new MemoryStream();
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
            return ms.ToArray();
        }
        catch (Exception ex)
        {
            AppLogger.Error("CaptureFramePngAsync failed", ex);
            return null;
        }
    }

    public async Task TrimMemoryAsync()
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return;
        }

        try
        {
            core.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low;
            await core.Profile.ClearBrowsingDataAsync(
                CoreWebView2BrowsingDataKinds.DiskCache |
                CoreWebView2BrowsingDataKinds.CacheStorage);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        catch (Exception ex)
        {
            AppLogger.Error("TrimMemoryAsync failed", ex);
        }
    }

    public async Task ClearSessionAndLogoutAsync()
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return;
        }

        try
        {
            await core.Profile.ClearBrowsingDataAsync(
                CoreWebView2BrowsingDataKinds.Cookies |
                CoreWebView2BrowsingDataKinds.AllDomStorage |
                CoreWebView2BrowsingDataKinds.PasswordAutosave |
                CoreWebView2BrowsingDataKinds.GeneralAutofill |
                CoreWebView2BrowsingDataKinds.DiskCache |
                CoreWebView2BrowsingDataKinds.CacheStorage);

            core.Navigate("https://www.youtube.com");
        }
        catch (Exception ex)
        {
            AppLogger.Error("ClearSessionAndLogoutAsync failed", ex);
        }
    }

    public async Task<bool> QueryIsPlayingAsync()
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return false;
        }

        try
        {
            var raw = await core.ExecuteScriptAsync(
                "Boolean(window.__YOUDECK_IS_PLAYING__ && window.__YOUDECK_IS_PLAYING__())");
            return string.Equals(raw?.Trim(), "true", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> TrySuspendAsync()
    {
        var core = _webView.IsDisposed ? null : _webView.CoreWebView2;
        if (core is null)
        {
            return false;
        }

        _webView.Visible = false;
        try
        {
            var ok = await core.TrySuspendAsync();
            if (!ok)
            {
                _webView.Visible = true;
            }
            return ok;
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"TrySuspendAsync failed: {ex.Message}");
            _webView.Visible = true;
            return false;
        }
    }

    public void Resume()
    {
        if (_webView.IsDisposed)
        {
            return;
        }

        var core = _webView.CoreWebView2;
        _webView.Visible = true;
        if (core is not null)
        {
            core.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Normal;
            core.Resume();
        }
    }

    private async Task SyncExtensionsAsync(CoreWebView2 core, AppSettings settings)
    {
        var adblockTarget = Path.Combine(_userDataFolder, "unpacked-extensions", "yt-adblock");
        EmbeddedAssets.EnsureExtractedBuiltInAdblock(adblockTarget);

        ExtractionResult ubolExtract = default;
        try
        {
            var ubolTarget = Path.Combine(_userDataFolder, "unpacked-extensions", "ublock-origin-lite");
            ubolExtract = EmbeddedAssets.EnsureExtractedUBlockArchive(ubolTarget);
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed extracting bundled uBlock Origin Lite archive", ex);
        }

        var customExtensionsDir = Path.Combine(_baseDirectory, "Data", "Extensions");
        Directory.CreateDirectory(customExtensionsDir);

        var discovered = ExtensionDiscovery.Discover(
            _baseDirectory,
            additionalBuiltInDirectory: ubolExtract.DirectoryPath,
            builtInAdblockDirectory: adblockTarget,
            customExtensionsDirectory: customExtensionsDir);
        var installed = await core.Profile.GetBrowserExtensionsAsync();

        foreach (var item in discovered)
        {
            if (item.IsBuiltIn)
            {
                var dirName = Path.GetFileName(item.DirectoryPath);
                var isYtAdblock = string.Equals(dirName, "yt-adblock", StringComparison.OrdinalIgnoreCase);

                if (isYtAdblock)
                {
                    foreach (var existing in installed.Where(e =>
                        string.Equals(e.Name, item.Name, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(e.Name, "YTLite Adblock", StringComparison.OrdinalIgnoreCase)))
                    {
                        await existing.RemoveAsync();
                    }

                    _builtInAdblockExtension = await core.Profile.AddBrowserExtensionAsync(item.DirectoryPath);
                    if (_builtInAdblockExtension.IsEnabled != settings.AdblockEnabled)
                    {
                        await _builtInAdblockExtension.EnableAsync(settings.AdblockEnabled);
                    }
                    AppLogger.Info($"Loaded built-in extension: {_builtInAdblockExtension.Name} (Enabled={_builtInAdblockExtension.IsEnabled})");
                }
                else
                {
                    var matchingInstalled = installed.Where(e =>
                        string.Equals(e.Name, item.Name, StringComparison.OrdinalIgnoreCase) ||
                        e.Name.Contains("uBlock Origin", StringComparison.OrdinalIgnoreCase)).ToList();

                    if (matchingInstalled.Count > 0 && !ubolExtract.ExtractedFresh)
                    {
                        _uBlockOriginExtension = matchingInstalled[0];
                    }
                    else
                    {
                        foreach (var existing in matchingInstalled)
                        {
                            await existing.RemoveAsync();
                        }

                        try
                        {
                            _uBlockOriginExtension = await core.Profile.AddBrowserExtensionAsync(item.DirectoryPath);
                        }
                        catch (Exception ex)
                        {
                            AppLogger.Error($"Failed loading uBlock Origin Lite from '{item.DirectoryPath}'", ex);
                            _uBlockOriginExtension = null;
                        }
                    }

                    if (_uBlockOriginExtension is not null)
                    {
                        var wantUbol = settings.AdblockEnabled && settings.UBlockOriginEnabled;
                        if (_uBlockOriginExtension.IsEnabled != wantUbol)
                        {
                            await _uBlockOriginExtension.EnableAsync(wantUbol);
                        }
                        AppLogger.Info($"Loaded uBlock Origin extension: {_uBlockOriginExtension.Name} (Id={_uBlockOriginExtension.Id}, Enabled={_uBlockOriginExtension.IsEnabled})");
                    }
                }
                continue;
            }

            if (installed.Any(e => string.Equals(e.Name, item.Name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            try
            {
                var customExt = await core.Profile.AddBrowserExtensionAsync(item.DirectoryPath);
                AppLogger.Info($"Loaded custom extension: {customExt.Name}");
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Skipped custom extension at '{item.DirectoryPath}': {ex.Message}");
            }
        }
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            if (!root.TryGetProperty("type", out var typeProp))
            {
                return;
            }

            var type = typeProp.GetString();
            if (string.Equals(type, "playback", StringComparison.Ordinal) &&
                root.TryGetProperty("playing", out var playingProp) &&
                (playingProp.ValueKind is JsonValueKind.True or JsonValueKind.False))
            {
                PlaybackStateChanged?.Invoke(this, playingProp.GetBoolean());
            }
            else if (string.Equals(type, "stats", StringComparison.Ordinal) &&
                     root.TryGetProperty("blockedDelta", out var deltaProp) &&
                     deltaProp.TryGetInt32(out var delta) &&
                     delta > 0)
            {
                BlockedAdsDeltaReceived?.Invoke(this, delta);
            }
            else if (string.Equals(type, "videoEnded", StringComparison.Ordinal))
            {
                VideoEndedReceived?.Invoke(this, EventArgs.Empty);
            }
            else if (string.Equals(type, "hotkey", StringComparison.Ordinal) &&
                     root.TryGetProperty("key", out var keyProp) &&
                     keyProp.ValueKind == JsonValueKind.String)
            {
                var key = keyProp.GetString();
                if (!string.IsNullOrEmpty(key))
                {
                    var hadDomFs = root.TryGetProperty("hadDomFullscreen", out var fsProp) &&
                                   fsProp.ValueKind == JsonValueKind.True;
                    HotkeyReceived?.Invoke(this, new HostHotkeyMessage(key, hadDomFs));
                }
            }
            else if (string.Equals(type, "musicState", StringComparison.Ordinal))
            {
                var snapshot = new MusicStateSnapshot(
                    IsMusicHost: root.TryGetProperty("isMusicHost", out var mh) && mh.ValueKind == JsonValueKind.True,
                    Title: root.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "",
                    Artist: root.TryGetProperty("artist", out var a) ? a.GetString() ?? "" : "",
                    CoverUrl: root.TryGetProperty("coverUrl", out var cu) ? cu.GetString() ?? "" : "",
                    CurrentTime: root.TryGetProperty("currentTime", out var ct) && ct.TryGetInt32(out var cti) ? cti : 0,
                    Duration: root.TryGetProperty("duration", out var d) && d.TryGetInt32(out var di) ? di : 0,
                    Paused: root.TryGetProperty("paused", out var p) && p.ValueKind == JsonValueKind.True,
                    Liked: root.TryGetProperty("liked", out var l) && l.ValueKind == JsonValueKind.True,
                    Disliked: root.TryGetProperty("disliked", out var dl) && dl.ValueKind == JsonValueKind.True,
                    RepeatMode: root.TryGetProperty("repeatMode", out var rm) ? rm.GetString() ?? "OFF" : "OFF",
                    Shuffled: root.TryGetProperty("shuffled", out var sh) && sh.ValueKind == JsonValueKind.True);
                MusicStateReceived?.Invoke(this, snapshot);
            }
        }
        catch
        {
            // Ignore malformed messages from page scripts.
        }
    }
}
