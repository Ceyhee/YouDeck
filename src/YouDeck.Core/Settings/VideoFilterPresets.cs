namespace YouDeck.Core.Settings;

/// <summary>
/// Curated real-time video filter presets designed for sharpness, cinema, and low-strain viewing.
/// </summary>
public static class VideoFilterPresets
{
    public sealed record FilterPreset(string Id, string Label, VideoFilterSettings Values);

    public static IReadOnlyList<FilterPreset> All { get; } =
    [
        new("normal", "Normal", new VideoFilterSettings
        {
            Enabled = true,
            ActivePreset = "normal"
        }),
        new("sharp_hd", "Tajam HD", new VideoFilterSettings
        {
            Enabled = true,
            ActivePreset = "sharp_hd",
            Sharpen = 35,
            Contrast = 106,
            Saturation = 104
        }),
        new("cinematic", "Sinematik", new VideoFilterSettings
        {
            Enabled = true,
            ActivePreset = "cinematic",
            Sharpen = 15,
            Brightness = 97,
            Contrast = 114,
            Saturation = 108,
            Gamma = 96
        }),
        new("vibrant", "Vibrant", new VideoFilterSettings
        {
            Enabled = true,
            ActivePreset = "vibrant",
            Sharpen = 20,
            Contrast = 108,
            Saturation = 124
        }),
        new("night_warm", "Malam Hangat", new VideoFilterSettings
        {
            Enabled = true,
            ActivePreset = "night_warm",
            Brightness = 92,
            Contrast = 98,
            Saturation = 95,
            Warmth = 28
        }),
        new("crisp_text", "Teks / Coding", new VideoFilterSettings
        {
            Enabled = true,
            ActivePreset = "crisp_text",
            Sharpen = 55,
            Brightness = 102,
            Contrast = 112,
            Saturation = 100
        })
    ];

    public static VideoFilterSettings ApplyPreset(string? presetId)
    {
        var match = All.FirstOrDefault(p => string.Equals(p.Id, presetId, StringComparison.OrdinalIgnoreCase))
            ?? All[0];
        return match.Values.Clone();
    }
}
