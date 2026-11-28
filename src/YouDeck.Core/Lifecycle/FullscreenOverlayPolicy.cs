namespace YouDeck.Core.Lifecycle;

/// <summary>
/// Input state snapshot evaluated to decide whether the floating top-edge overlay pill should be shown.
/// </summary>
public readonly record struct OverlayRevealInput(
    bool IsMonitoring,
    bool IsOwnerMinimized,
    bool IsOwnerOrOverlayForeground,
    bool CursorInTopTriggerZone,
    bool CursorInOverlayZone,
    bool IsCurrentlyVisible,
    DateTimeOffset Now,
    DateTimeOffset FlashUntil,
    DateTimeOffset HoldVisibleUntil);

/// <summary>
/// Pure visibility decision and updated hover-grace timestamp for the top-edge reveal pill.
/// </summary>
public readonly record struct OverlayRevealDecision(
    bool ShouldBeVisible,
    DateTimeOffset NextHoldVisibleUntil);

/// <summary>
/// Pure state machine governing auto-hide, initial flash, hover grace, and foreground gating
/// for the borderless Fullscreen / Zen Mode reveal toolbar pill.
/// </summary>
public static class FullscreenOverlayPolicy
{
    public static readonly TimeSpan InitialFlashDuration = TimeSpan.FromMilliseconds(3500);
    public static readonly TimeSpan HoverHideGrace = TimeSpan.FromMilliseconds(650);

    public static OverlayRevealDecision Evaluate(OverlayRevealInput input)
    {
        if (!input.IsMonitoring || input.IsOwnerMinimized || !input.IsOwnerOrOverlayForeground)
        {
            return new OverlayRevealDecision(false, DateTimeOffset.MinValue);
        }

        if (input.CursorInTopTriggerZone || (input.IsCurrentlyVisible && input.CursorInOverlayZone))
        {
            return new OverlayRevealDecision(true, input.Now + HoverHideGrace);
        }

        if (input.Now < input.FlashUntil)
        {
            return new OverlayRevealDecision(true, input.HoldVisibleUntil);
        }

        if (input.IsCurrentlyVisible && input.Now < input.HoldVisibleUntil)
        {
            return new OverlayRevealDecision(true, input.HoldVisibleUntil);
        }

        return new OverlayRevealDecision(false, input.HoldVisibleUntil);
    }
}
