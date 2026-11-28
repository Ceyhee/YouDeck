using YouDeck.Core.Lifecycle;

namespace YouDeck.Core.Tests;

public sealed class IdleSuspendTrackerTests
{
    private static readonly TimeSpan Threshold = TimeSpan.FromSeconds(30);

    [Fact]
    public void ShouldSuspend_FalseWhenNotInTray()
    {
        var t0 = DateTimeOffset.UtcNow;
        var tracker = new IdleSuspendTracker(Threshold);
        tracker.SetPlaying(false, t0);

        Assert.False(tracker.ShouldSuspend(t0.AddMinutes(5)));
    }

    [Fact]
    public void ShouldSuspend_FalseWhenInTrayAndActivelyPlaying()
    {
        var t0 = DateTimeOffset.UtcNow;
        var tracker = new IdleSuspendTracker(Threshold);
        tracker.SetPlaying(true, t0);
        tracker.SetInTray(true, t0);

        Assert.False(tracker.ShouldSuspend(t0.AddMinutes(10)));
    }

    [Fact]
    public void ShouldSuspend_FalseBeforeThresholdElapses()
    {
        var t0 = DateTimeOffset.UtcNow;
        var tracker = new IdleSuspendTracker(Threshold);
        tracker.SetPlaying(false, t0);
        tracker.SetInTray(true, t0);

        Assert.False(tracker.ShouldSuspend(t0.AddSeconds(29)));
    }

    [Fact]
    public void ShouldSuspend_TrueAfterThresholdElapsesWhenInTrayAndPaused()
    {
        var t0 = DateTimeOffset.UtcNow;
        var tracker = new IdleSuspendTracker(Threshold);
        tracker.SetPlaying(false, t0);
        tracker.SetInTray(true, t0);

        Assert.True(tracker.ShouldSuspend(t0.AddSeconds(30)));
    }

    [Fact]
    public void TransitioningPlayingToPausedInTray_StartsCountdownFromPauseTime()
    {
        var t0 = DateTimeOffset.UtcNow;
        var tracker = new IdleSuspendTracker(Threshold);
        tracker.SetPlaying(true, t0);
        tracker.SetInTray(true, t0);

        var tPause = t0.AddMinutes(2);
        tracker.SetPlaying(false, tPause);

        Assert.False(tracker.ShouldSuspend(tPause.AddSeconds(29)));
        Assert.True(tracker.ShouldSuspend(tPause.AddSeconds(30)));
    }

    [Fact]
    public void TransitioningPausedToPlaying_ResetsCountdown()
    {
        var t0 = DateTimeOffset.UtcNow;
        var tracker = new IdleSuspendTracker(Threshold);
        tracker.SetPlaying(false, t0);
        tracker.SetInTray(true, t0);

        tracker.SetPlaying(true, t0.AddSeconds(25));
        Assert.False(tracker.ShouldSuspend(t0.AddSeconds(35)));

        var tSecondPause = t0.AddSeconds(40);
        tracker.SetPlaying(false, tSecondPause);
        Assert.False(tracker.ShouldSuspend(tSecondPause.AddSeconds(10)));
        Assert.True(tracker.ShouldSuspend(tSecondPause.AddSeconds(30)));
    }

    [Fact]
    public void MarkSuspended_PreventsDuplicateSuspendUntilResumedOrRestored()
    {
        var t0 = DateTimeOffset.UtcNow;
        var tracker = new IdleSuspendTracker(Threshold);
        tracker.SetPlaying(false, t0);
        tracker.SetInTray(true, t0);

        Assert.True(tracker.ShouldSuspend(t0.AddSeconds(31)));
        tracker.MarkSuspended();
        Assert.True(tracker.IsSuspended);
        Assert.False(tracker.ShouldSuspend(t0.AddSeconds(60)));

        tracker.SetInTray(false, t0.AddSeconds(61));
        tracker.MarkResumed(t0.AddSeconds(61));
        Assert.False(tracker.IsSuspended);
    }

    [Fact]
    public void MarkSuspended_WhenNoLongerInTray_DoesNotStickIsSuspendedAndAllowsFutureSuspend()
    {
        var t0 = DateTimeOffset.UtcNow;
        var tracker = new IdleSuspendTracker(Threshold);
        tracker.SetPlaying(false, t0);
        tracker.SetInTray(true, t0);

        Assert.True(tracker.ShouldSuspend(t0.AddSeconds(31)));

        // Simulate user restoring from tray while async TrySuspendAsync was in flight.
        tracker.SetInTray(false, t0.AddSeconds(32));
        var marked = tracker.MarkSuspended();

        Assert.False(marked);
        Assert.False(tracker.IsSuspended);

        // Minimizing to tray again later must still allow auto-suspend after 30s.
        var tSecondTray = t0.AddMinutes(1);
        tracker.SetInTray(true, tSecondTray);
        Assert.True(tracker.ShouldSuspend(tSecondTray.AddSeconds(30)));
    }
}
