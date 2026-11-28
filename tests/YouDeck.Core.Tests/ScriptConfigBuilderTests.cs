using System.Text.Json;
using YouDeck.Core.Scripts;
using YouDeck.Core.Settings;

namespace YouDeck.Core.Tests;

public sealed class ScriptConfigBuilderTests
{
    [Fact]
    public void BuildConfigJson_SerializesCodecVideoFiltersContentFiltersAndPlayerOptions()
    {
        var settings = new AppSettings
        {
            AdblockEnabled = true,
            AntiLagEnabled = false,
            CodecMode = VideoCodecMode.BalancedVp9,
            DisableVisualBloat = false,
            PreferredQuality = "hd1080",
            VolumeBoostPercent = 160,
            DefaultPlaybackSpeed = 1.25,
            AutoTheaterMode = true,
            HideYouTubeMiniGuide = true
        };
        settings.VideoFilters.Sharpen = 35;
        settings.VideoFilters.Contrast = 110;
        settings.ContentFilters.HideShorts = true;
        settings.ContentFilters.HideEndscreenCards = true;
        settings.ContentFilters.FocusMode = true;
        settings.ContentFilters.BlockedTerms.Add("sponsor");
        settings.SponsorBlock.Enabled = true;
        settings.SponsorBlock.Intro = true;

        var json = ScriptConfigBuilder.BuildConfigJson(settings);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.GetProperty("adblockEnabled").GetBoolean());
        Assert.Equal("vp9", root.GetProperty("codecMode").GetString());
        Assert.False(root.GetProperty("disableVisualBloat").GetBoolean());
        Assert.Equal("hd1080", root.GetProperty("preferredQuality").GetString());
        Assert.Equal(160, root.GetProperty("volumeBoostPercent").GetInt32());
        Assert.Equal(1.25, root.GetProperty("defaultPlaybackSpeed").GetDouble());
        Assert.True(root.GetProperty("autoTheaterMode").GetBoolean());
        Assert.True(root.GetProperty("hideYouTubeMiniGuide").GetBoolean());
        Assert.True(root.GetProperty("hideShorts").GetBoolean());
        Assert.True(root.GetProperty("focusMode").GetBoolean());
        Assert.True(root.GetProperty("sponsorBlockEnabled").GetBoolean());

        var sbCats = root.GetProperty("sponsorBlockCategories").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Contains("sponsor", sbCats);
        Assert.Contains("intro", sbCats);

        var vf = root.GetProperty("videoFilters");
        Assert.Equal(35, vf.GetProperty("sharpen").GetInt32());
        Assert.Equal(110, vf.GetProperty("contrast").GetInt32());

        var cf = root.GetProperty("contentFilters");
        Assert.True(cf.GetProperty("hideEndscreenCards").GetBoolean());
        Assert.Equal("sponsor", cf.GetProperty("blockedTerms")[0].GetString());
    }

    [Fact]
    public void BuildDocumentStartScript_EmbedsConfigBeforeCoreAndInjectScripts()
    {
        var settings = new AppSettings { AntiLagEnabled = true, CodecMode = VideoCodecMode.BalancedVp9 };

        var script = ScriptConfigBuilder.BuildDocumentStartScript(
            settings,
            "// CORE_JS",
            "// INJECT_JS");

        var cfgIndex = script.IndexOf("window.__YOUDECK_CONFIG__ =", StringComparison.Ordinal);
        var coreIndex = script.IndexOf("// CORE_JS", StringComparison.Ordinal);
        var injectIndex = script.IndexOf("// INJECT_JS", StringComparison.Ordinal);

        Assert.True(cfgIndex >= 0);
        Assert.True(coreIndex > cfgIndex);
        Assert.True(injectIndex > coreIndex);
    }
}
