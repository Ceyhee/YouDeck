using YouDeck.Core.Navigation;

namespace YouDeck.Core.Tests;

public sealed class UrlPolicyTests
{
    [Theory]
    [InlineData("accounts.google.com", true)]
    [InlineData("ACCOUNTS.GOOGLE.COM", true)]
    [InlineData("accounts.youtube.com", true)]
    [InlineData("myaccount.google.com", true)]
    [InlineData("consent.google.com", true)]
    [InlineData("consent.youtube.com", true)]
    [InlineData("ogs.google.com", true)]
    [InlineData("gds.google.com", true)]
    [InlineData("www.youtube.com", false)]
    [InlineData("doubleclick.net", false)]
    [InlineData(null, false)]
    public void IsGoogleAuthHost_IdentifiesAuthHostsOnly(string? host, bool expected)
    {
        Assert.Equal(expected, UrlPolicy.IsGoogleAuthHost(host));
    }

    [Theory]
    [InlineData("accounts.google.com", true)]
    [InlineData("rr1---sn.googlevideo.com", true)]
    [InlineData("ssl.gstatic.com", true)]
    [InlineData("lh3.googleusercontent.com", true)]
    [InlineData("apis.google.com", true)]
    [InlineData("www.youtube.com", false)]
    [InlineData("doubleclick.net", false)]
    public void IsProtectedGoogleHost_ProtectsAuthAndMediaHosts(string host, bool expected)
    {
        Assert.Equal(expected, UrlPolicy.IsProtectedGoogleHost(host));
    }

    [Theory]
    [InlineData("youtube.com", true)]
    [InlineData("www.youtube.com", true)]
    [InlineData("music.youtube.com", true)]
    [InlineData("studio.youtube.com", true)]
    [InlineData("youtu.be", true)]
    [InlineData("accounts.youtube.com", false)]
    [InlineData("accounts.google.com", false)]
    public void IsYouTubeAppHost_ExcludesAccountsYouTube(string host, bool expected)
    {
        Assert.Equal(expected, UrlPolicy.IsYouTubeAppHost(host));
    }

    [Fact]
    public void ClassifyNewWindow_GoogleAuthTarget_OpensAuthPopup()
    {
        var action = UrlPolicy.ClassifyNewWindow(
            "https://accounts.google.com/v3/signin/identifier",
            "https://www.youtube.com/");

        Assert.Equal(PopupAction.OpenAuthPopup, action);
    }

    [Fact]
    public void ClassifyNewWindow_ThirdPartySsoOpenedFromGoogleAuth_OpensAuthPopup()
    {
        var action = UrlPolicy.ClassifyNewWindow(
            "https://sso.company.example/saml/login",
            "https://accounts.google.com/ServiceLogin");

        Assert.Equal(PopupAction.OpenAuthPopup, action);
    }

    [Fact]
    public void ClassifyNewWindow_AboutBlankOpenedFromGoogleAuth_OpensAuthPopup()
    {
        var action = UrlPolicy.ClassifyNewWindow(
            "about:blank",
            "https://accounts.google.com/o/oauth2/v2/auth");

        Assert.Equal(PopupAction.OpenAuthPopup, action);
    }

    [Fact]
    public void ClassifyNewWindow_YouTubeVideoLink_NavigatesMainWindow()
    {
        var action = UrlPolicy.ClassifyNewWindow(
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            "https://www.youtube.com/");

        Assert.Equal(PopupAction.NavigateMainWindow, action);
    }

    [Fact]
    public void ClassifyNewWindow_ExternalHttpsLinkFromYouTube_OpensExternalBrowser()
    {
        var action = UrlPolicy.ClassifyNewWindow(
            "https://github.com/example/repo",
            "https://www.youtube.com/watch?v=abc");

        Assert.Equal(PopupAction.OpenExternalBrowser, action);
    }

    [Fact]
    public void ClassifyNewWindow_NestedSsoPopupInAuthChain_StaysInAuthPopup()
    {
        var action = UrlPolicy.ClassifyNewWindow(
            "https://mfa.company.example/verify",
            "https://sso.company.example/saml",
            inAuthChain: true);

        Assert.Equal(PopupAction.OpenAuthPopup, action);
    }

    [Fact]
    public void ClassifyNewWindow_AboutBlankInAuthChain_StaysInAuthPopup()
    {
        var action = UrlPolicy.ClassifyNewWindow(
            "about:blank",
            "https://sso.company.example/saml",
            inAuthChain: true);

        Assert.Equal(PopupAction.OpenAuthPopup, action);
    }

    [Fact]
    public void ClassifyNewWindow_YouTubeTargetFromAuthChain_NavigatesMainWindow()
    {
        var action = UrlPolicy.ClassifyNewWindow(
            "https://www.youtube.com/watch?v=abc",
            "https://accounts.google.com/",
            inAuthChain: true);

        Assert.Equal(PopupAction.NavigateMainWindow, action);
    }

    [Theory]
    [InlineData("javascript:void(0)")]
    [InlineData("data:text/html,hi")]
    [InlineData("")]
    [InlineData(null)]
    public void ClassifyNewWindow_UnsafeOrEmptyTargetFromYouTube_IsIgnored(string? target)
    {
        var action = UrlPolicy.ClassifyNewWindow(target, "https://www.youtube.com/");

        Assert.Equal(PopupAction.Ignore, action);
    }
}
