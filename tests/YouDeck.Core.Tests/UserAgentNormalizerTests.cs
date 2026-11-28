using System.Text.Json;
using YouDeck.Core.Navigation;

namespace YouDeck.Core.Tests;

public sealed class UserAgentNormalizerTests
{
    [Fact]
    public void BuildFromRuntimeVersion_ValidVersion_ProducesCleanEdgeUaAndCdpMetadata()
    {
        var result = UserAgentNormalizer.BuildFromRuntimeVersion("158.0.4370.33");

        Assert.Equal("158", result.MajorVersion);
        Assert.Equal("158.0.4370.33", result.FullVersion);
        Assert.Contains("Chrome/158.0.0.0", result.UserAgent);
        Assert.Contains("Edg/158.0.0.0", result.UserAgent);
        Assert.DoesNotContain("WebView", result.UserAgent, StringComparison.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(result.CdpOverrideJson);
        var root = doc.RootElement;
        Assert.Equal(result.UserAgent, root.GetProperty("userAgent").GetString());
        Assert.Equal("Win32", root.GetProperty("platform").GetString());

        var brands = root.GetProperty("userAgentMetadata").GetProperty("brands")
            .EnumerateArray()
            .Select(b => b.GetProperty("brand").GetString())
            .ToList();

        Assert.Contains("Microsoft Edge", brands);
        Assert.Contains("Chromium", brands);
        Assert.DoesNotContain(brands, b => b != null && b.Contains("WebView2", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    public void BuildFromRuntimeVersion_MalformedOrMissingVersion_FallsBackCleanly(string? version)
    {
        var result = UserAgentNormalizer.BuildFromRuntimeVersion(version);

        Assert.Equal("134", result.MajorVersion);
        Assert.Equal("134.0.0.0", result.FullVersion);
        Assert.Contains("Edg/134.0.0.0", result.UserAgent);
        Assert.DoesNotContain("WebView", result.UserAgent, StringComparison.OrdinalIgnoreCase);
    }
}
