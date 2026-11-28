using YouDeck.Core.Lifecycle;

namespace YouDeck.Core.Tests;

public sealed class SleepTimerControllerTests
{
    [Fact]
    public void Countdown_TriggersExactlyOnceAtExpiryAndResets()
    {
        var t0 = DateTimeOffset.UtcNow;
        var controller = new SleepTimerController();

        controller.StartCountdown(TimeSpan.FromMinutes(15), SleepTimerAction.PauseVideo, t0);
        Assert.True(controller.IsActive);
        Assert.Equal(SleepTimerMode.Countdown, controller.Mode);
        Assert.Null(controller.TryTriggerOnTick(t0.AddMinutes(14).AddSeconds(59)));
        Assert.Equal(TimeSpan.FromSeconds(1), controller.GetRemaining(t0.AddMinutes(14).AddSeconds(59)));

        var action = controller.TryTriggerOnTick(t0.AddMinutes(15));
        Assert.Equal(SleepTimerAction.PauseVideo, action);
        Assert.False(controller.IsActive);
        Assert.Null(controller.TryTriggerOnTick(t0.AddMinutes(16)));
    }

    [Fact]
    public void EndOfVideo_TriggersOnVideoEndedAndIgnoresTick()
    {
        var t0 = DateTimeOffset.UtcNow;
        var controller = new SleepTimerController();

        controller.StartEndOfVideo(SleepTimerAction.CloseApp);
        Assert.True(controller.IsActive);
        Assert.Equal(SleepTimerMode.EndOfVideo, controller.Mode);
        Assert.Null(controller.TryTriggerOnTick(t0.AddHours(2)));

        var action = controller.TryTriggerOnVideoEnded();
        Assert.Equal(SleepTimerAction.CloseApp, action);
        Assert.False(controller.IsActive);
        Assert.Null(controller.TryTriggerOnVideoEnded());
    }

    [Fact]
    public void Cancel_PreventsCountdownOrEndOfVideoFromTriggering()
    {
        var t0 = DateTimeOffset.UtcNow;
        var controller = new SleepTimerController();

        controller.StartCountdown(TimeSpan.FromMinutes(10), SleepTimerAction.PauseVideo, t0);
        controller.Cancel();

        Assert.False(controller.IsActive);
        Assert.Equal(SleepTimerMode.None, controller.Mode);
        Assert.Null(controller.TryTriggerOnTick(t0.AddMinutes(20)));
        Assert.Null(controller.TryTriggerOnVideoEnded());
    }

    [Fact]
    public void SetAction_WhileTimerActive_UpdatesActionBeforeTrigger()
    {
        var t0 = DateTimeOffset.UtcNow;
        var controller = new SleepTimerController();

        controller.StartCountdown(TimeSpan.FromMinutes(10), SleepTimerAction.PauseVideo, t0);
        controller.SetAction(SleepTimerAction.CloseApp);

        var action = controller.TryTriggerOnTick(t0.AddMinutes(10));
        Assert.Equal(SleepTimerAction.CloseApp, action);
    }
}
