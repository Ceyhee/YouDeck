using YouDeck.Core.Settings;

namespace YouDeck.Core.Tests;

public sealed class VideoFilterPresetsTests
{
    [Fact]
    public void All_IncludesNormalAndSpecializedPresets()
    {
        var ids = VideoFilterPresets.All.Select(static p => p.Id).ToList();

        Assert.Contains("normal", ids);
        Assert.Contains("sharp_hd", ids);
        Assert.Contains("cinematic", ids);
        Assert.Contains("vibrant", ids);
        Assert.Contains("night_warm", ids);
        Assert.Contains("crisp_text", ids);
    }

    [Fact]
    public void ApplyPreset_Normal_ReturnsNeutralSettings()
    {
        var normal = VideoFilterPresets.ApplyPreset("normal");

        Assert.True(normal.IsNeutral);
        Assert.Equal("normal", normal.ActivePreset);
        Assert.Equal(0, normal.Sharpen);
        Assert.Equal(100, normal.Brightness);
        Assert.Equal(100, normal.Contrast);
        Assert.Equal(100, normal.Saturation);
        Assert.Equal(100, normal.Gamma);
    }

    [Fact]
    public void ApplyPreset_SharpHd_ReturnsClonedNonNeutralSettings()
    {
        var first = VideoFilterPresets.ApplyPreset("sharp_hd");
        first.Sharpen = 99;

        var second = VideoFilterPresets.ApplyPreset("sharp_hd");

        Assert.False(second.IsNeutral);
        Assert.Equal("sharp_hd", second.ActivePreset);
        Assert.Equal(35, second.Sharpen);
        Assert.Equal(106, second.Contrast);
        Assert.Equal(104, second.Saturation);
    }

    [Fact]
    public void ApplyPreset_UnknownId_FallsBackToNormal()
    {
        var fallback = VideoFilterPresets.ApplyPreset("does_not_exist");

        Assert.True(fallback.IsNeutral);
        Assert.Equal("normal", fallback.ActivePreset);
    }
}
