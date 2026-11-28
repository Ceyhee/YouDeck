using System.Text.Json.Serialization;

namespace YouDeck.Core.Settings;

public enum AppWorkspaceMode
{
    YouTube = 0,
    YouTubeMusic = 1
}

/// <summary>
/// 10-band WebAudio ISO graphic equalizer and dynamics compressor preferences.
/// </summary>
public sealed class AudioEqSettings
{
    public bool Enabled { get; set; }
    public string ActivePreset { get; set; } = "flat";
    public bool CompressorEnabled { get; set; }
    public int[] BandsDb { get; set; } = new int[10];

    [JsonIgnore]
    public bool IsNeutral =>
        !CompressorEnabled &&
        (!Enabled || BandsDb.All(static b => b == 0));
}

public sealed record AudioEqPresetDefinition(string Id, string Label, int[] BandsDb);

/// <summary>
/// Curated 10-band equalizer frequencies (32 Hz - 16 kHz) and audio presets.
/// </summary>
public static class AudioEqPresets
{
    public static readonly int[] FrequenciesHz = [32, 64, 125, 250, 500, 1000, 2000, 4000, 8000, 16000];
    public static readonly string[] FrequencyLabels = ["32", "64", "125", "250", "500", "1K", "2K", "4K", "8K", "16K"];

    public static IReadOnlyList<AudioEqPresetDefinition> All { get; } =
    [
        new("flat", "Flat", [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]),
        new("bass", "Bass Boost", [7, 6, 5, 3, 1, 0, 0, 1, 2, 2]),
        new("vocal", "Vocal", [-2, -2, -1, 1, 4, 5, 4, 3, 1, 0]),
        new("pop", "Pop", [-1, 2, 4, 4, 2, 0, -1, 1, 3, 3]),
        new("rock", "Rock", [5, 4, 2, -1, -2, 0, 2, 4, 5, 5]),
        new("electronic", "EDM", [6, 5, 2, 0, -2, 2, 1, 3, 5, 6]),
        new("acoustic", "Acoustic", [3, 3, 2, 1, 2, 2, 3, 3, 2, 1]),
        new("late_night", "Malam", [4, 3, 2, 0, 1, 1, 0, -1, -2, -3])
    ];

    public static int[] ApplyPreset(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            foreach (var preset in All)
            {
                if (string.Equals(preset.Id, id.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return (int[])preset.BandsDb.Clone();
                }
            }
        }
        return new int[10];
    }
}

/// <summary>
/// YouTube Music playback, audio-only savings, anti-idle prompt, and lyrics features.
/// </summary>
public sealed class MusicSettings
{
    public AppWorkspaceMode StartupMode { get; set; } = AppWorkspaceMode.YouTube;
    public bool ShowMusicDockBar { get; set; } = true;
    public bool AutoConfirmStillListening { get; set; } = true;
    public bool AudioOnlyMode { get; set; }
    public bool AmbientCoverGlow { get; set; } = true;
    public bool SkipDislikedTracks { get; set; }
    public bool EnhancedLyricsStyle { get; set; } = true;
    public bool SyncedLyricsEnabled { get; set; }
}
