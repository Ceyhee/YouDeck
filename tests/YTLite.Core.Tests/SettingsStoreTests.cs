using YTLite.Core.Settings;

namespace YTLite.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _tempDir;

    public SettingsStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "YTLiteTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Defaults_MatchApprovedSpecification()
    {
        var settings = new AppSettings();

        Assert.True(settings.AdblockEnabled);
        Assert.True(settings.AntiLagEnabled);
        Assert.True(settings.ForceH264);
        Assert.True(settings.DisableVisualBloat);
        Assert.False(settings.HideShorts);
        Assert.False(settings.FocusMode);
        Assert.False(settings.SponsorBlockEnabled);
        Assert.True(settings.MinimizeToTray);
        Assert.False(settings.CloseToTray);
        Assert.Null(settings.Window);
    }

    [Fact]
    public void EffectiveFlags_RespectMasterAntiLagToggleWithoutLosingSubFlags()
    {
        var settings = new AppSettings
        {
            AntiLagEnabled = false,
            ForceH264 = true,
            DisableVisualBloat = true
        };

        Assert.False(settings.EffectiveForceH264);
        Assert.False(settings.EffectiveDisableVisualBloat);

        settings.AntiLagEnabled = true;

        Assert.True(settings.EffectiveForceH264);
        Assert.True(settings.EffectiveDisableVisualBloat);
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaults()
    {
        var path = Path.Combine(_tempDir, "missing", "settings.json");

        var settings = SettingsStore.Load(path);

        Assert.True(settings.AdblockEnabled);
        Assert.True(settings.AntiLagEnabled);
        Assert.False(settings.HideShorts);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllProperties()
    {
        var path = Path.Combine(_tempDir, "Data", "settings.json");
        var original = new AppSettings
        {
            AdblockEnabled = false,
            AntiLagEnabled = true,
            ForceH264 = false,
            DisableVisualBloat = true,
            HideShorts = true,
            FocusMode = true,
            SponsorBlockEnabled = true,
            MinimizeToTray = false,
            CloseToTray = true,
            Window = new WindowBounds(120, 80, 1280, 760, IsMaximized: true)
        };

        SettingsStore.Save(path, original);
        var loaded = SettingsStore.Load(path);

        Assert.False(loaded.AdblockEnabled);
        Assert.True(loaded.AntiLagEnabled);
        Assert.False(loaded.ForceH264);
        Assert.True(loaded.DisableVisualBloat);
        Assert.True(loaded.HideShorts);
        Assert.True(loaded.FocusMode);
        Assert.True(loaded.SponsorBlockEnabled);
        Assert.False(loaded.MinimizeToTray);
        Assert.True(loaded.CloseToTray);
        Assert.Equal(original.Window, loaded.Window);
    }

    [Fact]
    public void Load_WhenJsonCorrupt_FallsBackToDefaultsAndCreatesBackup()
    {
        var path = Path.Combine(_tempDir, "settings.json");
        File.WriteAllText(path, "{ \"AdblockEnabled\": true, truncated...");

        var loaded = SettingsStore.Load(path);

        Assert.True(loaded.AdblockEnabled);
        Assert.True(loaded.AntiLagEnabled);
        Assert.True(File.Exists(path + ".corrupt"));
    }

    [Fact]
    public void ClampWindowBounds_KeepsValidVisibleBounds()
    {
        var screens = new[] { new RectBounds(0, 0, 1920, 1040) };
        var saved = new WindowBounds(100, 100, 1280, 720, IsMaximized: false);

        var clamped = SettingsStore.ClampWindowBounds(saved, screens);

        Assert.Equal(saved, clamped);
    }

    [Fact]
    public void ClampWindowBounds_EnforcesMinimumDimensions()
    {
        var screens = new[] { new RectBounds(0, 0, 1920, 1040) };
        var saved = new WindowBounds(50, 50, 320, 200, IsMaximized: false);

        var clamped = SettingsStore.ClampWindowBounds(saved, screens);

        Assert.Equal(800, clamped.Width);
        Assert.Equal(500, clamped.Height);
    }

    [Fact]
    public void ClampWindowBounds_RelocatesOffScreenWindowToPrimaryScreen()
    {
        var screens = new[] { new RectBounds(0, 0, 1920, 1040) };
        var saved = new WindowBounds(-3000, 200, 1200, 700, IsMaximized: false);

        var clamped = SettingsStore.ClampWindowBounds(saved, screens);

        Assert.Equal(360, clamped.X);
        Assert.Equal(170, clamped.Y);
        Assert.Equal(1200, clamped.Width);
        Assert.Equal(700, clamped.Height);
    }

    [Fact]
    public void ClampWindowBounds_RelocatesWindowWhenTitleBarIsOffScreenAboveTop()
    {
        var screens = new[] { new RectBounds(0, 0, 1920, 1040) };
        var saved = new WindowBounds(200, -500, 1200, 700, IsMaximized: false);

        var clamped = SettingsStore.ClampWindowBounds(saved, screens);

        Assert.True(clamped.Y >= 0);
        Assert.Equal(360, clamped.X);
        Assert.Equal(170, clamped.Y);
        Assert.Equal(1200, clamped.Width);
        Assert.Equal(700, clamped.Height);
    }

    [Fact]
    public void ClampWindowBounds_ClampsOversizedWindowToMatchedScreenWorkingArea()
    {
        var screens = new[] { new RectBounds(0, 0, 1366, 728) };
        var saved = new WindowBounds(50, 50, 3840, 2160, IsMaximized: false);

        var clamped = SettingsStore.ClampWindowBounds(saved, screens);

        Assert.Equal(1366, clamped.Width);
        Assert.Equal(728, clamped.Height);
        Assert.True(clamped.X >= 0);
        Assert.True(clamped.Y >= 0);
    }

    [Fact]
    public void ClampWindowBounds_WhenScreensEmpty_ReturnsNormalizedDimensions()
    {
        var saved = new WindowBounds(10, 20, 400, 300, IsMaximized: true);

        var clamped = SettingsStore.ClampWindowBounds(saved, Array.Empty<RectBounds>());

        Assert.Equal(new WindowBounds(10, 20, 800, 500, IsMaximized: true), clamped);
    }
}
