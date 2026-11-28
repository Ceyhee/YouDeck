using YouDeck.Core.Settings;

namespace YouDeck.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _tempDir;

    public SettingsStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "YouDeckTests_" + Guid.NewGuid().ToString("N"));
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
    public void Defaults_MatchApprovedV2Specification()
    {
        var settings = new AppSettings();

        Assert.True(settings.AdblockEnabled);
        Assert.True(settings.UBlockOriginEnabled);
        Assert.True(settings.AntiLagEnabled);
        Assert.Equal(VideoCodecMode.BalancedVp9, settings.CodecMode);
        Assert.Equal("vp9", settings.EffectiveCodecModeString);
        Assert.True(settings.DisableVisualBloat);
        Assert.False(settings.HideShorts);
        Assert.False(settings.FocusMode);
        Assert.False(settings.SponsorBlockEnabled);
        Assert.Equal("auto", settings.PreferredQuality);
        Assert.Equal(100, settings.VolumeBoostPercent);
        Assert.Equal(1.0, settings.DefaultPlaybackSpeed);
        Assert.False(settings.AutoTheaterMode);
        Assert.False(settings.HideYouTubeMiniGuide);
        Assert.Equal(AppSettings.CurrentSettingsVersion, settings.SettingsVersion);
        Assert.True(settings.VideoFilters.IsNeutral);
        Assert.True(settings.MinimizeToTray);
        Assert.False(settings.CloseToTray);
        Assert.Null(settings.Window);
    }

    [Fact]
    public void EffectiveFlags_RespectMasterAntiLagToggleAndCodecModes()
    {
        var settings = new AppSettings
        {
            AntiLagEnabled = false,
            CodecMode = VideoCodecMode.LiteH264,
            DisableVisualBloat = true
        };

        Assert.False(settings.EffectiveForceH264);
        Assert.True(settings.EffectiveDisableVisualBloat);
        Assert.Equal("h264", settings.EffectiveCodecModeString);

        settings.DisableVisualBloat = false;
        Assert.False(settings.EffectiveDisableVisualBloat);

        settings.DisableVisualBloat = true;
        settings.AntiLagEnabled = true;
        Assert.True(settings.EffectiveForceH264);
        Assert.True(settings.EffectiveDisableVisualBloat);

        settings.CodecMode = VideoCodecMode.BalancedVp9;
        Assert.Equal("vp9", settings.EffectiveCodecModeString);

        settings.CodecMode = VideoCodecMode.BestAuto;
        Assert.Equal("best", settings.EffectiveCodecModeString);
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaults()
    {
        var path = Path.Combine(_tempDir, "missing", "settings.json");

        var settings = SettingsStore.Load(path);

        Assert.True(settings.AdblockEnabled);
        Assert.True(settings.UBlockOriginEnabled);
        Assert.True(settings.AntiLagEnabled);
        Assert.Equal(VideoCodecMode.BalancedVp9, settings.CodecMode);
        Assert.False(settings.HideShorts);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllV2Properties()
    {
        var path = Path.Combine(_tempDir, "Data", "settings.json");
        var original = new AppSettings
        {
            AdblockEnabled = false,
            UBlockOriginEnabled = false,
            AntiLagEnabled = true,
            CodecMode = VideoCodecMode.BestAuto,
            DisableVisualBloat = true,
            PreferredQuality = "hd1440",
            VolumeBoostPercent = 180,
            DefaultPlaybackSpeed = 1.5,
            AutoTheaterMode = true,
            HideYouTubeMiniGuide = false,
            MinimizeToTray = false,
            CloseToTray = true,
            Window = new WindowBounds(120, 80, 1280, 760, IsMaximized: true)
        };
        original.VideoFilters.Sharpen = 40;
        original.VideoFilters.Contrast = 112;
        original.VideoFilters.ActivePreset = "sharp_hd";
        original.ContentFilters.HideShorts = true;
        original.ContentFilters.HideEndscreenCards = true;
        original.ContentFilters.FocusMode = true;
        original.ContentFilters.ReturnYouTubeDislike = true;
        original.ContentFilters.BlockedTerms.Add("clickbait");
        original.ContentFilters.CustomCss = "#masthead { opacity: 0.9; }";
        original.SponsorBlock.Enabled = true;
        original.SponsorBlock.Intro = true;

        SettingsStore.Save(path, original);
        var loaded = SettingsStore.Load(path);

        Assert.False(loaded.AdblockEnabled);
        Assert.False(loaded.UBlockOriginEnabled);
        Assert.True(loaded.AntiLagEnabled);
        Assert.Equal(VideoCodecMode.BestAuto, loaded.CodecMode);
        Assert.True(loaded.DisableVisualBloat);
        Assert.Equal("hd1440", loaded.PreferredQuality);
        Assert.Equal(180, loaded.VolumeBoostPercent);
        Assert.Equal(1.5, loaded.DefaultPlaybackSpeed);
        Assert.True(loaded.AutoTheaterMode);
        Assert.False(loaded.HideYouTubeMiniGuide);
        Assert.Equal(40, loaded.VideoFilters.Sharpen);
        Assert.Equal(112, loaded.VideoFilters.Contrast);
        Assert.Equal("sharp_hd", loaded.VideoFilters.ActivePreset);
        Assert.True(loaded.HideShorts);
        Assert.True(loaded.ContentFilters.HideEndscreenCards);
        Assert.True(loaded.FocusMode);
        Assert.True(loaded.ContentFilters.ReturnYouTubeDislike);
        Assert.Contains("clickbait", loaded.ContentFilters.BlockedTerms);
        Assert.Equal("#masthead { opacity: 0.9; }", loaded.ContentFilters.CustomCss);
        Assert.True(loaded.SponsorBlockEnabled);
        Assert.True(loaded.SponsorBlock.Intro);
        Assert.False(loaded.MinimizeToTray);
        Assert.True(loaded.CloseToTray);
        Assert.Equal(original.Window, loaded.Window);
    }

    [Fact]
    public void Load_MigratesV1SettingsJsonToBalancedVp9AndPreservesLegacyFlags()
    {
        var path = Path.Combine(_tempDir, "settings.json");
        File.WriteAllText(path, """
        {
          "AdblockEnabled": true,
          "AntiLagEnabled": true,
          "ForceH264": true,
          "DisableVisualBloat": true,
          "HideShorts": true,
          "FocusMode": true,
          "SponsorBlockEnabled": true,
          "MinimizeToTray": false,
          "CloseToTray": true,
          "Window": { "X": 100, "Y": 100, "Width": 1200, "Height": 720, "IsMaximized": false }
        }
        """);

        var loaded = SettingsStore.Load(path);

        Assert.Equal(VideoCodecMode.BalancedVp9, loaded.CodecMode);
        Assert.True(loaded.UBlockOriginEnabled);
        Assert.True(loaded.ContentFilters.HideShorts);
        Assert.True(loaded.ContentFilters.FocusMode);
        Assert.True(loaded.SponsorBlock.Enabled);
        Assert.False(loaded.MinimizeToTray);
        Assert.True(loaded.CloseToTray);
        Assert.Equal(1200, loaded.Window?.Width);
    }

    [Fact]
    public void Load_MigratesHideYouTubeMiniGuideToFalseOnceBeforeV31_AndPreservesUserChoiceAfterwards()
    {
        var legacyPath = Path.Combine(_tempDir, "legacy-v30.json");
        File.WriteAllText(legacyPath, """
        {
          "AdblockEnabled": true,
          "HideYouTubeMiniGuide": true
        }
        """);

        var migrated = SettingsStore.Load(legacyPath);
        Assert.False(migrated.HideYouTubeMiniGuide);
        Assert.Equal(AppSettings.CurrentSettingsVersion, migrated.SettingsVersion);

        var v31Path = Path.Combine(_tempDir, "current-v31.json");
        File.WriteAllText(v31Path, """
        {
          "SettingsVersion": 31,
          "HideYouTubeMiniGuide": true
        }
        """);

        var preserved = SettingsStore.Load(v31Path);
        Assert.True(preserved.HideYouTubeMiniGuide);
        Assert.Equal(31, preserved.SettingsVersion);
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
