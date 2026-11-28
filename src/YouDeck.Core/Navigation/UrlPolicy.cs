namespace YouDeck.Core.Navigation;

public enum PopupAction
{
    OpenAuthPopup,
    NavigateMainWindow,
    OpenExternalBrowser,
    Ignore
}

/// <summary>
/// Classifies hostnames and new-window popup requests to keep Google Sign-In working inside YouDeck.
/// </summary>
public static class UrlPolicy
{
    private static readonly HashSet<string> GoogleAuthHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "accounts.google.com",
        "accounts.youtube.com",
        "myaccount.google.com",
        "consent.google.com",
        "consent.youtube.com",
        "ogs.google.com",
        "gds.google.com"
    };

    private static readonly HashSet<string> YouTubeAppHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "youtube.com",
        "www.youtube.com",
        "m.youtube.com",
        "music.youtube.com",
        "studio.youtube.com",
        "youtu.be"
    };

    public static bool IsGoogleAuthHost(string? host)
    {
        return !string.IsNullOrWhiteSpace(host) && GoogleAuthHosts.Contains(host.Trim());
    }

    public static bool IsProtectedGoogleHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var normalized = host.Trim();
        if (IsGoogleAuthHost(normalized))
        {
            return true;
        }

        return normalized.Equals("apis.google.com", StringComparison.OrdinalIgnoreCase)
            || MatchesDomainOrSubdomain(normalized, "gstatic.com")
            || MatchesDomainOrSubdomain(normalized, "googleusercontent.com")
            || MatchesDomainOrSubdomain(normalized, "googlevideo.com");
    }

    public static bool IsYouTubeAppHost(string? host)
    {
        return !string.IsNullOrWhiteSpace(host) && YouTubeAppHosts.Contains(host.Trim());
    }

    public static PopupAction ClassifyNewWindow(string? targetUrl, string? sourceUrl, bool inAuthChain = false)
    {
        string? sourceHost = null;
        if (!string.IsNullOrWhiteSpace(sourceUrl) &&
            Uri.TryCreate(sourceUrl, UriKind.Absolute, out var sourceUri))
        {
            sourceHost = sourceUri.Host;
        }

        if (string.IsNullOrWhiteSpace(targetUrl))
        {
            return PopupAction.Ignore;
        }

        var trimmedTarget = targetUrl.Trim();
        if (trimmedTarget.Equals("about:blank", StringComparison.OrdinalIgnoreCase))
        {
            return inAuthChain || IsGoogleAuthHost(sourceHost)
                ? PopupAction.OpenAuthPopup
                : PopupAction.Ignore;
        }

        if (!Uri.TryCreate(trimmedTarget, UriKind.Absolute, out var targetUri))
        {
            return PopupAction.Ignore;
        }

        if (!string.Equals(targetUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(targetUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return PopupAction.Ignore;
        }

        if (IsGoogleAuthHost(targetUri.Host))
        {
            return PopupAction.OpenAuthPopup;
        }

        if (IsYouTubeAppHost(targetUri.Host))
        {
            return PopupAction.NavigateMainWindow;
        }

        if (inAuthChain || IsGoogleAuthHost(sourceHost))
        {
            return PopupAction.OpenAuthPopup;
        }

        return PopupAction.OpenExternalBrowser;
    }

    private static bool MatchesDomainOrSubdomain(string host, string rootDomain)
    {
        return host.Equals(rootDomain, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("." + rootDomain, StringComparison.OrdinalIgnoreCase);
    }
}
