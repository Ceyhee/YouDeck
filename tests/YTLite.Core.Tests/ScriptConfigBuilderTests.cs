using System.Text.Json;
using YTLite.Core.Scripts;
using YTLite.Core.Settings;

namespace YTLite.Core.Tests;

public sealed class ScriptConfigBuilderTests
{
    [Fact]
    public void BuildConfigJson_RespectsEffectiveAntiLagFlags()
    {
        var settings = new AppSettings
        {
            AdblockEnabled = true,
            AntiLagEnabled = false,
            ForceH264 = true,
            DisableVisualBloat = true,
            HideShorts = true,
            FocusMode = true,
            SponsorBlockEnabled = true
        };

        var json = ScriptConfigBuilder.BuildConfigJson(settings);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.GetProperty("adblockEnabled").GetBoolean());
        Assert.False(root.GetProperty("forceH264").GetBoolean());
        Assert.False(root.GetProperty("disableVisualBloat").GetBoolean());
        Assert.True(root.GetProperty("hideShorts").GetBoolean());
        Assert.True(root.GetProperty("focusMode").GetBoolean());
        Assert.True(root.GetProperty("sponsorBlockEnabled").GetBoolean());
    }

    [Fact]
    public void BuildDocumentStartScript_EmbedsConfigBeforeCoreAndInjectScripts()
    {
        var settings = new AppSettings { AntiLagEnabled = true, ForceH264 = true };

        var script = ScriptConfigBuilder.BuildDocumentStartScript(
            settings,
            "// CORE_JS",
            "// INJECT_JS");

        var cfgIndex = script.IndexOf("window.__YTLITE_CONFIG__ =", StringComparison.Ordinal);
        var coreIndex = script.IndexOf("// CORE_JS", StringComparison.Ordinal);
        var injectIndex = script.IndexOf("// INJECT_JS", StringComparison.Ordinal);

        Assert.True(cfgIndex >= 0);
        Assert.True(coreIndex > cfgIndex);
        Assert.True(injectIndex > coreIndex);
    }
}
