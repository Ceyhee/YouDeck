namespace YTLite.Core.Settings;

/// <summary>
/// Persisted main window geometry and maximized state.
/// </summary>
public sealed record WindowBounds(int X, int Y, int Width, int Height, bool IsMaximized);

/// <summary>
/// Represents a screen working-area rectangle used for bounds validation.
/// </summary>
public sealed record RectBounds(int Left, int Top, int Width, int Height);

/// <summary>
/// User-configurable preferences persisted to Data\settings.json.
/// </summary>
public sealed class AppSettings
{
    public bool AdblockEnabled { get; set; } = true;
    public bool AntiLagEnabled { get; set; } = true;
    public bool ForceH264 { get; set; } = true;
    public bool DisableVisualBloat { get; set; } = true;
    public bool HideShorts { get; set; } = false;
    public bool FocusMode { get; set; } = false;
    public bool SponsorBlockEnabled { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public bool CloseToTray { get; set; } = false;
    public WindowBounds? Window { get; set; }

    public bool EffectiveForceH264 => AntiLagEnabled && ForceH264;
    public bool EffectiveDisableVisualBloat => AntiLagEnabled && DisableVisualBloat;
}
