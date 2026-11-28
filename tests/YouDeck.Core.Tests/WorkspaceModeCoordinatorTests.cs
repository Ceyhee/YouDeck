using YouDeck.Core.Navigation;
using YouDeck.Core.Settings;

namespace YouDeck.Core.Tests;

public sealed class WorkspaceModeCoordinatorTests
{
    [Fact]
    public void RequestSwitch_CancellingBeforeUnload_DoesNotMutateActiveModeOrLastUrls_AndAllowsRetry()
    {
        var coord = new WorkspaceModeCoordinator(AppWorkspaceMode.YouTubeMusic);
        const string ytmPlayingUrl = "https://music.youtube.com/watch?v=dQw4w9WgXcQ";
        coord.OnSourceCommitted(ytmPlayingUrl);

        // User clicks YouTube: should enter PendingMode without changing ActiveMode yet.
        var decision1 = coord.RequestSwitch(AppWorkspaceMode.YouTube, ytmPlayingUrl);
        Assert.Equal(WorkspaceSwitchKind.Navigate, decision1.Kind);
        Assert.Equal(WorkspaceModeCoordinator.DefaultYouTubeUrl, decision1.TargetUrl);
        Assert.Equal(AppWorkspaceMode.YouTubeMusic, coord.ActiveMode);
        Assert.Equal(AppWorkspaceMode.YouTube, coord.PendingMode);

        // User cancels beforeunload or WebView2 aborts navigation while page remains on music.youtube.com.
        var changedOnCancel = coord.CancelPendingAndSync(ytmPlayingUrl);
        Assert.True(changedOnCancel);
        Assert.Null(coord.PendingMode);
        Assert.Equal(AppWorkspaceMode.YouTubeMusic, coord.ActiveMode);
        Assert.Equal(ytmPlayingUrl, coord.LastMusicUrl);
        Assert.Equal(WorkspaceModeCoordinator.DefaultYouTubeUrl, coord.LastYouTubeUrl);

        // Retrying the switch to YouTube immediately should still navigate to YouTube (no stuck state!).
        var decision2 = coord.RequestSwitch(AppWorkspaceMode.YouTube, ytmPlayingUrl);
        Assert.Equal(WorkspaceSwitchKind.Navigate, decision2.Kind);
        Assert.Equal(WorkspaceModeCoordinator.DefaultYouTubeUrl, decision2.TargetUrl);
    }

    [Fact]
    public void RequestSwitch_ClickingCurrentActiveModeWhilePendingOtherMode_RequestsAbortPending()
    {
        var coord = new WorkspaceModeCoordinator(AppWorkspaceMode.YouTube);
        const string ytUrl = "https://www.youtube.com/watch?v=abc123def45";
        coord.OnSourceCommitted(ytUrl);

        var navDecision = coord.RequestSwitch(AppWorkspaceMode.YouTubeMusic, ytUrl);
        Assert.Equal(WorkspaceSwitchKind.Navigate, navDecision.Kind);
        Assert.Equal(AppWorkspaceMode.YouTubeMusic, coord.PendingMode);
        Assert.Equal(AppWorkspaceMode.YouTube, coord.ActiveMode);

        var abortDecision = coord.RequestSwitch(AppWorkspaceMode.YouTube, ytUrl);
        Assert.Equal(WorkspaceSwitchKind.AbortPendingNavigation, abortDecision.Kind);
        Assert.Null(coord.PendingMode);
        Assert.Equal(AppWorkspaceMode.YouTube, coord.ActiveMode);
    }

    [Fact]
    public void OnSourceCommitted_RecordsUrlsStrictlyByHost_AndIgnoresGoogleAuthOrBlank()
    {
        var coord = new WorkspaceModeCoordinator(AppWorkspaceMode.YouTube);

        Assert.False(coord.OnSourceCommitted("https://accounts.google.com/v3/signin/identifier"));
        Assert.False(coord.OnSourceCommitted("about:blank"));
        Assert.Equal(AppWorkspaceMode.YouTube, coord.ActiveMode);

        Assert.True(coord.OnSourceCommitted("https://music.youtube.com/library"));
        Assert.Equal(AppWorkspaceMode.YouTubeMusic, coord.ActiveMode);
        Assert.Equal("https://music.youtube.com/library", coord.LastMusicUrl);
        Assert.Equal(WorkspaceModeCoordinator.DefaultYouTubeUrl, coord.LastYouTubeUrl);

        // Switching directly from YT Music to a YouTube watch link preserves LastMusicUrl.
        Assert.True(coord.OnSourceCommitted("https://www.youtube.com/watch?v=9bZkp7q19f0"));
        Assert.Equal(AppWorkspaceMode.YouTube, coord.ActiveMode);
        Assert.Equal("https://www.youtube.com/watch?v=9bZkp7q19f0", coord.LastYouTubeUrl);
        Assert.Equal("https://music.youtube.com/library", coord.LastMusicUrl);

        // Switching back to YT Music resumes the saved YT Music library URL.
        var switchBack = coord.RequestSwitch(AppWorkspaceMode.YouTubeMusic, "https://www.youtube.com/watch?v=9bZkp7q19f0");
        Assert.Equal(WorkspaceSwitchKind.Navigate, switchBack.Kind);
        Assert.Equal("https://music.youtube.com/library", switchBack.TargetUrl);
    }
}
