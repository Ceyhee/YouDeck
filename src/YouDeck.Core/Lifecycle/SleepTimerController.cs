namespace YouDeck.Core.Lifecycle;

public enum SleepTimerMode
{
    None,
    Countdown,
    EndOfVideo
}

public enum SleepTimerAction
{
    PauseVideo,
    CloseApp
}

/// <summary>
/// Manages countdown and end-of-video sleep timers with single-shot trigger semantics.
/// </summary>
public sealed class SleepTimerController
{
    private DateTimeOffset? _targetTime;

    public SleepTimerMode Mode { get; private set; } = SleepTimerMode.None;
    public SleepTimerAction Action { get; private set; } = SleepTimerAction.PauseVideo;
    public bool IsActive => Mode != SleepTimerMode.None;

    public void StartCountdown(TimeSpan duration, SleepTimerAction action, DateTimeOffset now)
    {
        if (duration <= TimeSpan.Zero)
        {
            Cancel();
            return;
        }

        Mode = SleepTimerMode.Countdown;
        Action = action;
        _targetTime = now + duration;
    }

    public void StartEndOfVideo(SleepTimerAction action)
    {
        Mode = SleepTimerMode.EndOfVideo;
        Action = action;
        _targetTime = null;
    }

    public void SetAction(SleepTimerAction action)
    {
        Action = action;
    }

    public void Cancel()
    {
        Mode = SleepTimerMode.None;
        _targetTime = null;
    }

    public TimeSpan GetRemaining(DateTimeOffset now)
    {
        if (Mode != SleepTimerMode.Countdown || _targetTime is null)
        {
            return TimeSpan.Zero;
        }

        var remaining = _targetTime.Value - now;
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    public SleepTimerAction? TryTriggerOnTick(DateTimeOffset now)
    {
        if (Mode != SleepTimerMode.Countdown || _targetTime is null || now < _targetTime.Value)
        {
            return null;
        }

        var action = Action;
        Cancel();
        return action;
    }

    public SleepTimerAction? TryTriggerOnVideoEnded()
    {
        if (Mode != SleepTimerMode.EndOfVideo)
        {
            return null;
        }

        var action = Action;
        Cancel();
        return action;
    }
}
