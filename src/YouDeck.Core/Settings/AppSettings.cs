using System.Text.Json.Serialization;

namespace YouDeck.Core.Settings;

/// <summary>
/// Persisted main window geometry and maximized state.
/// </summary>
public sealed record WindowBounds(int X, int Y, int Width, int Height, bool IsMaximized);

/// <summary>
/// Represents a screen working-area rectangle used for bounds validation.
/// </summary>
public sealed record RectBounds(int Left, int Top, int Width, int Height);

/// <summary>
/// Controls which video codecs YouDeck advertises to YouTube.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum VideoCodecMode
{
    BalancedVp9 = 0,
    BestAuto = 1,
    LiteH264 = 2
}

/// <summary>
/// Real-time GPU/SVG video appearance filters.
/// </summary>
public sealed class VideoFilterSettings
{
    public bool Enabled { get; set; } = true;
    public string ActivePreset { get; set; } = "normal";
    public int Sharpen { get; set; } = 0;
    public int Brightness { get; set; } = 100;
    public int Contrast { get; set; } = 100;
    public int Saturation { get; set; } = 100;
    public int Gamma { get; set; } = 100;
    public int Warmth { get; set; } = 0;
    public int Hue { get; set; } = 0;
    public int Grayscale { get; set; } = 0;

    [JsonIgnore]
    public bool IsNeutral =>
        !Enabled ||
        (Sharpen == 0 &&
         Brightness == 100 &&
         Contrast == 100 &&
         Saturation == 100 &&
         Gamma == 100 &&
         Warmth == 0 &&
         Hue == 0 &&
         Grayscale == 0);

    public VideoFilterSettings Clone() => new()
    {
        Enabled = Enabled,
        ActivePreset = ActivePreset,
        Sharpen = Sharpen,
        Brightness = Brightness,
        Contrast = Contrast,
        Saturation = Saturation,
        Gamma = Gamma,
        Warmth = Warmth,
        Hue = Hue,
        Grayscale = Grayscale
    };
}

/// <summary>
/// Opt-in SponsorBlock skip categories.
/// </summary>
public sealed class SponsorBlockSettings
{
    public bool Enabled { get; set; } = false;
    public bool Sponsor { get; set; } = true;
    public bool SelfPromo { get; set; } = true;
    public bool Intro { get; set; } = false;
    public bool Outro { get; set; } = false;
    public bool Interaction { get; set; } = false;
    public bool MusicOfftopic { get; set; } = false;

    public IReadOnlyList<string> GetActiveCategories()
    {
        var list = new List<string>(6);
        if (Sponsor) list.Add("sponsor");
        if (SelfPromo) list.Add("selfpromo");
        if (Intro) list.Add("intro");
        if (Outro) list.Add("outro");
        if (Interaction) list.Add("interaction");
        if (MusicOfftopic) list.Add("music_offtopic");
        return list;
    }
}

/// <summary>
/// YouTube UI distraction, keyword/channel, and custom CSS content filters.
/// </summary>
public sealed class ContentFilterSettings
{
    public bool HideShorts { get; set; } = false;
    public bool HideEndscreenCards { get; set; } = false;
    public bool HideMixes { get; set; } = false;
    public bool HideMerchAndJoin { get; set; } = false;
    public bool HideComments { get; set; } = false;
    public bool HideLiveChat { get; set; } = false;
    public bool FocusMode { get; set; } = false;
    public bool ReturnYouTubeDislike { get; set; } = false;
    public List<string> BlockedTerms { get; set; } = [];
    public string CustomCss { get; set; } = string.Empty;
}

/// <summary>
/// User-configurable preferences persisted to Data\settings.json.
/// </summary>
public sealed class AppSettings
{
    public const int CurrentSettingsVersion = 31;

    public int SettingsVersion { get; set; } = CurrentSettingsVersion;
    public bool AdblockEnabled { get; set; } = true;
    public bool UBlockOriginEnabled { get; set; } = true;
    public bool AntiLagEnabled { get; set; } = true;
    public VideoCodecMode CodecMode { get; set; } = VideoCodecMode.BalancedVp9;
    public bool DisableVisualBloat { get; set; } = true;
    public string PreferredQuality { get; set; } = "auto";
    public int VolumeBoostPercent { get; set; } = 100;
    public double DefaultPlaybackSpeed { get; set; } = 1.0;
    public bool AutoTheaterMode { get; set; } = false;
    public bool HideYouTubeMiniGuide { get; set; } = false;
    public VideoFilterSettings VideoFilters { get; set; } = new();
    public ContentFilterSettings ContentFilters { get; set; } = new();
    public SponsorBlockSettings SponsorBlock { get; set; } = new();
    public AppearanceSettings Appearance { get; set; } = new();
    public AudioEqSettings AudioEq { get; set; } = new();
    public MusicSettings Music { get; set; } = new();
    public bool MinimizeToTray { get; set; } = true;
    public bool CloseToTray { get; set; } = false;
    public WindowBounds? Window { get; set; }

    [JsonIgnore]
    public bool HideShorts
    {
        get => ContentFilters.HideShorts;
        set => ContentFilters.HideShorts = value;
    }

    [JsonIgnore]
    public bool FocusMode
    {
        get => ContentFilters.FocusMode;
        set => ContentFilters.FocusMode = value;
    }

    [JsonIgnore]
    public bool SponsorBlockEnabled
    {
        get => SponsorBlock.Enabled;
        set => SponsorBlock.Enabled = value;
    }

    [JsonIgnore]
    public bool EffectiveForceH264 => AntiLagEnabled && CodecMode == VideoCodecMode.LiteH264;

    [JsonIgnore]
    public bool EffectiveDisableVisualBloat => DisableVisualBloat;

    [JsonIgnore]
    public string EffectiveCodecModeString => CodecMode switch
    {
        VideoCodecMode.BestAuto => "best",
        VideoCodecMode.LiteH264 => "h264",
        _ => "vp9"
    };
}
