namespace YouDeck.Core.Lifecycle;

/// <summary>
/// Tracks tray visibility and media playback state to determine when WebView2 can be safely suspended.
/// </summary>
public sealed class IdleSuspendTracker(TimeSpan threshold)
{
    private DateTimeOffset? _idleSince;

    public bool IsInTray { get; private set; }
    public bool IsPlaying { get; private set; }
    public bool IsSuspended { get; private set; }

    public void SetInTray(bool inTray, DateTimeOffset now)
    {
        IsInTray = inTray;
        if (!inTray)
        {
            _idleSince = null;
            return;
        }

        RefreshIdleTimer(now);
    }

    public void SetPlaying(bool playing, DateTimeOffset now)
    {
        IsPlaying = playing;
        if (playing)
        {
            _idleSince = null;
            return;
        }

        RefreshIdleTimer(now);
    }

    public bool ShouldSuspend(DateTimeOffset now)
    {
        if (!IsInTray || IsPlaying || IsSuspended || _idleSince is null)
        {
            return false;
        }

        return now - _idleSince.Value >= threshold;
    }

    public bool MarkSuspended()
    {
        if (!IsInTray || IsPlaying)
        {
            return false;
        }

        IsSuspended = true;
        _idleSince = null;
        return true;
    }

    public void MarkResumed(DateTimeOffset now)
    {
        IsSuspended = false;
        RefreshIdleTimer(now);
    }

    private void RefreshIdleTimer(DateTimeOffset now)
    {
        if (IsInTray && !IsPlaying && !IsSuspended)
        {
            _idleSince ??= now;
        }
        else
        {
            _idleSince = null;
        }
    }
}
