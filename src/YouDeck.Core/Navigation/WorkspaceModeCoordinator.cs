using YouDeck.Core.Settings;

namespace YouDeck.Core.Navigation;

public enum WorkspaceSwitchKind
{
    NoOpSyncOnly = 0,
    Navigate = 1,
    AbortPendingNavigation = 2
}

public sealed record WorkspaceSwitchDecision(WorkspaceSwitchKind Kind, string? TargetUrl = null);

/// <summary>
/// Tracks committed vs pending YouTube/YT Music workspace state so cancelled or aborted navigations
/// never desync chrome UI from the actually loaded page or corrupt per-mode last-visited URLs.
/// </summary>
public sealed class WorkspaceModeCoordinator
{
    public const string DefaultYouTubeUrl = "https://www.youtube.com";
    public const string DefaultMusicUrl = "https://music.youtube.com";

    public WorkspaceModeCoordinator(AppWorkspaceMode initialMode)
    {
        ActiveMode = initialMode;
    }

    public AppWorkspaceMode ActiveMode { get; private set; }
    public AppWorkspaceMode? PendingMode { get; private set; }
    public string LastYouTubeUrl { get; private set; } = DefaultYouTubeUrl;
    public string LastMusicUrl { get; private set; } = DefaultMusicUrl;

    public static AppWorkspaceMode? TryClassifyUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (UrlPolicy.IsGoogleAuthHost(uri.Host) || !UrlPolicy.IsYouTubeAppHost(uri.Host))
        {
            return null;
        }

        return uri.Host.Equals("music.youtube.com", StringComparison.OrdinalIgnoreCase)
            ? AppWorkspaceMode.YouTubeMusic
            : AppWorkspaceMode.YouTube;
    }

    public AppWorkspaceMode? RecordActualUrl(string? url)
    {
        var classified = TryClassifyUrl(url);
        if (classified == AppWorkspaceMode.YouTubeMusic)
        {
            LastMusicUrl = url!;
        }
        else if (classified == AppWorkspaceMode.YouTube)
        {
            LastYouTubeUrl = url!;
        }
        return classified;
    }

    public WorkspaceSwitchDecision RequestSwitch(AppWorkspaceMode targetMode, string? actualCurrentUrl)
    {
        var actual = RecordActualUrl(actualCurrentUrl);
        if (actual is AppWorkspaceMode m)
        {
            ActiveMode = m;
        }

        if (ActiveMode == targetMode)
        {
            if (PendingMode is not null)
            {
                PendingMode = null;
                return new WorkspaceSwitchDecision(WorkspaceSwitchKind.AbortPendingNavigation);
            }
            return new WorkspaceSwitchDecision(WorkspaceSwitchKind.NoOpSyncOnly);
        }

        PendingMode = targetMode;
        var targetUrl = targetMode == AppWorkspaceMode.YouTubeMusic
            ? (TryClassifyUrl(LastMusicUrl) == AppWorkspaceMode.YouTubeMusic ? LastMusicUrl : DefaultMusicUrl)
            : (TryClassifyUrl(LastYouTubeUrl) == AppWorkspaceMode.YouTube ? LastYouTubeUrl : DefaultYouTubeUrl);

        return new WorkspaceSwitchDecision(WorkspaceSwitchKind.Navigate, targetUrl);
    }

    public bool OnSourceCommitted(string? committedUrl)
    {
        var classified = RecordActualUrl(committedUrl);
        if (classified is not AppWorkspaceMode m)
        {
            return false;
        }

        var changed = ActiveMode != m || PendingMode == m;
        ActiveMode = m;
        if (PendingMode == m)
        {
            PendingMode = null;
        }
        return changed;
    }

    public bool OnNavigationCompleted(string? actualCurrentUrl)
    {
        var hadPending = PendingMode is not null;
        PendingMode = null;

        var classified = RecordActualUrl(actualCurrentUrl);
        var modeChanged = false;
        if (classified is AppWorkspaceMode m && m != ActiveMode)
        {
            ActiveMode = m;
            modeChanged = true;
        }

        return hadPending || modeChanged;
    }

    public bool CancelPendingAndSync(string? actualCurrentUrl) =>
        OnNavigationCompleted(actualCurrentUrl);
}
