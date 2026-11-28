using System.Text.Json;
using System.Text.RegularExpressions;

namespace YouDeck.Core.Tests;

public sealed class AdblockRulesTests
{
    private static string ExtensionDir =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "YouDeck", "extensions", "yt-adblock"));

    [Fact]
    public void Manifest_IsMinimalMv3DeclarativeNetRequestExtension()
    {
        var manifestPath = Path.Combine(ExtensionDir, "manifest.json");
        Assert.True(File.Exists(manifestPath), $"Missing manifest.json at {manifestPath}");

        using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = doc.RootElement;

        Assert.Equal(3, root.GetProperty("manifest_version").GetInt32());
        Assert.Equal("YouDeck Adblock", root.GetProperty("name").GetString());
        Assert.False(root.TryGetProperty("background", out _));
        Assert.False(root.TryGetProperty("host_permissions", out _));
        Assert.False(root.TryGetProperty("content_scripts", out _));

        var permissions = root.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ToList();
        Assert.Contains("declarativeNetRequest", permissions);

        var resources = root.GetProperty("declarative_net_request").GetProperty("rule_resources").EnumerateArray().ToList();
        Assert.Single(resources);
        Assert.Equal("rules.json", resources[0].GetProperty("path").GetString());
        Assert.True(resources[0].GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public void Rules_HaveValidSchemaAndUniquePositiveIds()
    {
        var rulesPath = Path.Combine(ExtensionDir, "rules.json");
        Assert.True(File.Exists(rulesPath), $"Missing rules.json at {rulesPath}");

        using var doc = JsonDocument.Parse(File.ReadAllText(rulesPath));
        Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);

        var seenIds = new HashSet<int>();
        foreach (var rule in doc.RootElement.EnumerateArray())
        {
            var id = rule.GetProperty("id").GetInt32();
            Assert.True(id > 0);
            Assert.True(seenIds.Add(id), $"Duplicate rule id {id}");

            var priority = rule.GetProperty("priority").GetInt32();
            Assert.True(priority >= 1);

            var actionType = rule.GetProperty("action").GetProperty("type").GetString();
            Assert.True(actionType is "allow" or "block");

            var condition = rule.GetProperty("condition");
            var urlFilter = condition.GetProperty("urlFilter").GetString();
            Assert.False(string.IsNullOrWhiteSpace(urlFilter));

            var resourceTypes = condition.GetProperty("resourceTypes").EnumerateArray().ToList();
            Assert.NotEmpty(resourceTypes);
        }
    }

    [Theory]
    [InlineData("https://googleads.g.doubleclick.net/pagead/id")]
    [InlineData("https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js")]
    [InlineData("https://www.googleadservices.com/pagead/conversion.js")]
    [InlineData("https://www.google-analytics.com/analytics.js")]
    [InlineData("https://adservice.google.com/adsid/integrator.js")]
    [InlineData("https://www.youtube.com/pagead/interaction/")]
    [InlineData("https://www.youtube.com/api/stats/ads?foo=1")]
    [InlineData("https://www.youtube.com/api/stats/atr?foo=1")]
    [InlineData("https://www.youtube.com/ptracking?pltype=adhost")]
    [InlineData("https://www.youtube.com/get_midroll_info?v=123")]
    [InlineData("https://www.youtube.com/youtubei/v1/log_event")]
    [InlineData("https://play.google.com/log?format=json")]
    public void Rules_BlockKnownAdAndAdTelemetryUrls(string url)
    {
        Assert.Equal("block", EvaluateUrl(url));
    }

    [Theory]
    [InlineData("https://accounts.google.com/ServiceLogin")]
    [InlineData("https://accounts.youtube.com/RotateCookies")]
    [InlineData("https://myaccount.google.com/")]
    [InlineData("https://apis.google.com/js/api.js")]
    [InlineData("https://ssl.gstatic.com/accounts/ui/logo.png")]
    [InlineData("https://lh3.googleusercontent.com/a/default-user")]
    [InlineData("https://rr3---sn-4g5edndy.googlevideo.com/videoplayback?id=123")]
    [InlineData("https://www.youtube.com/api/stats/watchtime?docid=abc")]
    [InlineData("https://www.youtube.com/api/stats/playback?docid=abc")]
    [InlineData("https://www.youtube.com/youtubei/v1/player")]
    [InlineData("https://jnn-pa.googleapis.com/$rpc/google.internal.waa.v1.Waa/Create")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    public void Rules_AllowGoogleAuthVideoStreamsAndWatchHistory(string url)
    {
        Assert.Equal("allow", EvaluateUrl(url));
    }

    private static string EvaluateUrl(string url)
    {
        var rulesPath = Path.Combine(ExtensionDir, "rules.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(rulesPath));

        string winningAction = "allow";
        int winningPriority = 0;

        foreach (var rule in doc.RootElement.EnumerateArray())
        {
            var priority = rule.GetProperty("priority").GetInt32();
            var action = rule.GetProperty("action").GetProperty("type").GetString()!;
            var filter = rule.GetProperty("condition").GetProperty("urlFilter").GetString()!;

            if (MatchesUrlFilter(url, filter) && priority > winningPriority)
            {
                winningPriority = priority;
                winningAction = action;
            }
        }

        return winningAction;
    }

    private static bool MatchesUrlFilter(string url, string urlFilter)
    {
        // Translates Chromium DNR urlFilter subset (|| domain anchor, ^ separator, * wildcard) into Regex.
        var pattern = urlFilter;
        var hasDomainAnchor = pattern.StartsWith("||", StringComparison.Ordinal);
        if (hasDomainAnchor)
        {
            pattern = pattern[2..];
        }

        var escaped = Regex.Escape(pattern)
            .Replace(@"\*", ".*")
            .Replace(@"\^", @"(?:[^a-zA-Z0-9_\-\.\%]|$)");

        if (hasDomainAnchor)
        {
            escaped = @"^https?://(?:[^/]+\.)?" + escaped;
        }

        return Regex.IsMatch(url, escaped, RegexOptions.IgnoreCase);
    }
}
