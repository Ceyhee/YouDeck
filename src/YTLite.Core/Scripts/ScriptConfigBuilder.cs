using System.Text;
using System.Text.Json;
using YTLite.Core.Settings;

namespace YTLite.Core.Scripts;

/// <summary>
/// Builds runtime JS configuration JSON and combined document-start injection script for WebView2.
/// </summary>
public static class ScriptConfigBuilder
{
    public static string BuildConfigJson(AppSettings settings)
    {
        var payload = new
        {
            adblockEnabled = settings.AdblockEnabled,
            forceH264 = settings.EffectiveForceH264,
            disableVisualBloat = settings.EffectiveDisableVisualBloat,
            hideShorts = settings.HideShorts,
            focusMode = settings.FocusMode,
            sponsorBlockEnabled = settings.SponsorBlockEnabled
        };

        return JsonSerializer.Serialize(payload);
    }

    public static string BuildDocumentStartScript(AppSettings settings, string coreJs, string injectJs)
    {
        var sb = new StringBuilder(coreJs.Length + injectJs.Length + 256);
        sb.Append("window.__YTLITE_CONFIG__ = ");
        sb.Append(BuildConfigJson(settings));
        sb.AppendLine(";");
        sb.AppendLine(coreJs);
        sb.AppendLine(injectJs);
        return sb.ToString();
    }
}
