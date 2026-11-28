using YouDeck.Core.Lifecycle;

namespace YouDeck.Core.Tests;

public sealed class FullscreenOverlayPolicyTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 11, 28, 3, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Evaluate_WhenNotMonitoringOrMinimizedOrNotForeground_HidesImmediatelyEvenDuringFlash()
    {
        var flashUntil = BaseNow.AddSeconds(3);
        var holdUntil = BaseNow.AddMilliseconds(500);

        var notMonitoring = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: false,
            IsOwnerMinimized: false,
            IsOwnerOrOverlayForeground: true,
            CursorInTopTriggerZone: true,
            CursorInOverlayZone: false,
            IsCurrentlyVisible: true,
            Now: BaseNow,
            FlashUntil: flashUntil,
            HoldVisibleUntil: holdUntil));
        Assert.False(notMonitoring.ShouldBeVisible);
        Assert.Equal(DateTimeOffset.MinValue, notMonitoring.NextHoldVisibleUntil);

        var minimized = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: true,
            IsOwnerMinimized: true,
            IsOwnerOrOverlayForeground: true,
            CursorInTopTriggerZone: true,
            CursorInOverlayZone: true,
            IsCurrentlyVisible: true,
            Now: BaseNow,
            FlashUntil: flashUntil,
            HoldVisibleUntil: holdUntil));
        Assert.False(minimized.ShouldBeVisible);
        Assert.Equal(DateTimeOffset.MinValue, minimized.NextHoldVisibleUntil);

        var notForeground = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: true,
            IsOwnerMinimized: false,
            IsOwnerOrOverlayForeground: false,
            CursorInTopTriggerZone: true,
            CursorInOverlayZone: true,
            IsCurrentlyVisible: true,
            Now: BaseNow,
            FlashUntil: flashUntil,
            HoldVisibleUntil: holdUntil));
        Assert.False(notForeground.ShouldBeVisible);
        Assert.Equal(DateTimeOffset.MinValue, notForeground.NextHoldVisibleUntil);
    }

    [Fact]
    public void Evaluate_WhenCursorInTopTriggerZone_ShowsAndExtendsHoldGrace()
    {
        var decision = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: true,
            IsOwnerMinimized: false,
            IsOwnerOrOverlayForeground: true,
            CursorInTopTriggerZone: true,
            CursorInOverlayZone: false,
            IsCurrentlyVisible: false,
            Now: BaseNow,
            FlashUntil: BaseNow.AddSeconds(-1),
            HoldVisibleUntil: DateTimeOffset.MinValue));

        Assert.True(decision.ShouldBeVisible);
        Assert.Equal(BaseNow + FullscreenOverlayPolicy.HoverHideGrace, decision.NextHoldVisibleUntil);
    }

    [Fact]
    public void Evaluate_WhenCurrentlyVisibleAndCursorInOverlayZone_StaysVisibleAndExtendsHoldGrace()
    {
        var decision = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: true,
            IsOwnerMinimized: false,
            IsOwnerOrOverlayForeground: true,
            CursorInTopTriggerZone: false,
            CursorInOverlayZone: true,
            IsCurrentlyVisible: true,
            Now: BaseNow,
            FlashUntil: BaseNow.AddSeconds(-5),
            HoldVisibleUntil: DateTimeOffset.MinValue));

        Assert.True(decision.ShouldBeVisible);
        Assert.Equal(BaseNow + FullscreenOverlayPolicy.HoverHideGrace, decision.NextHoldVisibleUntil);
    }

    [Fact]
    public void Evaluate_WhenHiddenAndCursorOnlyInOverlayZone_DoesNotReveal()
    {
        var prevHold = BaseNow.AddSeconds(-2);
        var decision = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: true,
            IsOwnerMinimized: false,
            IsOwnerOrOverlayForeground: true,
            CursorInTopTriggerZone: false,
            CursorInOverlayZone: true,
            IsCurrentlyVisible: false,
            Now: BaseNow,
            FlashUntil: BaseNow.AddSeconds(-2),
            HoldVisibleUntil: prevHold));

        Assert.False(decision.ShouldBeVisible);
        Assert.Equal(prevHold, decision.NextHoldVisibleUntil);
    }

    [Fact]
    public void Evaluate_DuringInitialFlashWindow_StaysVisible()
    {
        var prevHold = DateTimeOffset.MinValue;
        var decision = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: true,
            IsOwnerMinimized: false,
            IsOwnerOrOverlayForeground: true,
            CursorInTopTriggerZone: false,
            CursorInOverlayZone: false,
            IsCurrentlyVisible: true,
            Now: BaseNow,
            FlashUntil: BaseNow.AddMilliseconds(500),
            HoldVisibleUntil: prevHold));

        Assert.True(decision.ShouldBeVisible);
        Assert.Equal(prevHold, decision.NextHoldVisibleUntil);
    }

    [Fact]
    public void Evaluate_DuringHoverGraceOrAfterExpiration_BehavesCorrectly()
    {
        var holdUntil = BaseNow.AddMilliseconds(300);
        var duringGrace = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: true,
            IsOwnerMinimized: false,
            IsOwnerOrOverlayForeground: true,
            CursorInTopTriggerZone: false,
            CursorInOverlayZone: false,
            IsCurrentlyVisible: true,
            Now: BaseNow,
            FlashUntil: BaseNow.AddSeconds(-1),
            HoldVisibleUntil: holdUntil));

        Assert.True(duringGrace.ShouldBeVisible);
        Assert.Equal(holdUntil, duringGrace.NextHoldVisibleUntil);

        var expired = FullscreenOverlayPolicy.Evaluate(new OverlayRevealInput(
            IsMonitoring: true,
            IsOwnerMinimized: false,
            IsOwnerOrOverlayForeground: true,
            CursorInTopTriggerZone: false,
            CursorInOverlayZone: false,
            IsCurrentlyVisible: true,
            Now: BaseNow.AddMilliseconds(300),
            FlashUntil: BaseNow.AddSeconds(-1),
            HoldVisibleUntil: holdUntil));

        Assert.False(expired.ShouldBeVisible);
        Assert.Equal(holdUntil, expired.NextHoldVisibleUntil);
    }
}
