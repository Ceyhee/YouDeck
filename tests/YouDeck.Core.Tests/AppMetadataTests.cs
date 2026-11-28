namespace YouDeck.Core.Tests;

public sealed class AppMetadataTests
{
    [Theory]
    [InlineData("v3.2.1", "3.2.0", true)]
    [InlineData("3.3.0", "3.2.0", true)]
    [InlineData("v4.0.0", "3.2.0", true)]
    [InlineData("v3.2.1-beta.1", "3.2.0", true)]
    [InlineData("v3.2.0", "3.2.0", false)]
    [InlineData("3.2.0", "3.2.0", false)]
    [InlineData("v3.1.9", "3.2.0", false)]
    [InlineData("2.9.9", "3.2.0", false)]
    [InlineData("", "3.2.0", false)]
    [InlineData(null, "3.2.0", false)]
    [InlineData("invalid", "3.2.0", false)]
    public void IsNewerVersion_ComparesSemanticVersionsCorrectly(string? latestTag, string currentVersion, bool expected)
    {
        Assert.Equal(expected, AppMetadata.IsNewerVersion(latestTag, currentVersion));
    }

    [Theory]
    [InlineData("v3.2.0", "v3.2.0")]
    [InlineData(" 3.2.0 ", "v3.2.0")]
    [InlineData("V3.5.1", "v3.5.1")]
    [InlineData("", AppMetadata.VersionTag)]
    [InlineData(null, AppMetadata.VersionTag)]
    public void NormalizeVersionTag_ReturnsNormalizedTag(string? raw, string expected)
    {
        Assert.Equal(expected, AppMetadata.NormalizeVersionTag(raw));
    }

    [Fact]
    public void BuildDiagnosticSummary_ContainsAppNameVersionAuthorAndRepo()
    {
        var summary = AppMetadata.BuildDiagnosticSummary();

        Assert.Contains(AppMetadata.AppName, summary);
        Assert.Contains(AppMetadata.VersionTag, summary);
        Assert.Contains(AppMetadata.AuthorName, summary);
        Assert.Contains(AppMetadata.RepositoryUrl, summary);
    }
}
