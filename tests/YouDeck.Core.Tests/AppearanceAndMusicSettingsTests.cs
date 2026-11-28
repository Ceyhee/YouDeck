using System.Text.Json;
using YouDeck.Core.Scripts;
using YouDeck.Core.Settings;

namespace YouDeck.Core.Tests;

public sealed class AppearanceAndMusicSettingsTests : IDisposable
{
    private readonly string _tempDir;

    public AppearanceAndMusicSettingsTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "YouDeckV3Tests_" + Guid.NewGuid().ToString("N"));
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
    public void ThemePresets_HasAllEightCuratedPresetsAndNormalizesHexColors()
    {
        Assert.Equal(8, ThemePresets.All.Count);
        Assert.Contains(ThemePresets.All, p => p.Id == "obsidian" && !p.IsLight);
        Assert.Contains(ThemePresets.All, p => p.Id == "oled" && !p.IsLight);
        Assert.Contains(ThemePresets.All, p => p.Id == "nord" && !p.IsLight);
        Assert.Contains(ThemePresets.All, p => p.Id == "midnight" && !p.IsLight);
        Assert.Contains(ThemePresets.All, p => p.Id == "tokyo" && !p.IsLight);
        Assert.Contains(ThemePresets.All, p => p.Id == "emerald" && !p.IsLight);
        Assert.Contains(ThemePresets.All, p => p.Id == "espresso" && !p.IsLight);
        Assert.Contains(ThemePresets.All, p => p.Id == "daylight" && p.IsLight);

        Assert.Equal("obsidian", ThemePresets.GetById("unknown").Id);
        Assert.Equal("#ABCDEF", ThemePresets.NormalizeHex("  #abcdef ", "#111111"));
        Assert.Equal("#111111", ThemePresets.NormalizeHex("not-a-color", "#111111"));
        Assert.Equal("#111111", ThemePresets.NormalizeHex("#123", "#111111"));
    }

    [Fact]
    public void AudioEqPresets_HasTenBandsAndTracksNeutralFastPath()
    {
        Assert.Equal(10, AudioEqPresets.FrequenciesHz.Length);
        Assert.Equal(10, AudioEqPresets.FrequencyLabels.Length);
        Assert.Equal(8, AudioEqPresets.All.Count);

        var eq = new AudioEqSettings();
        Assert.True(eq.IsNeutral);

        eq.Enabled = true;
        Assert.True(eq.IsNeutral);

        eq.BandsDb = AudioEqPresets.ApplyPreset("bass");
        Assert.False(eq.IsNeutral);

        eq.BandsDb = AudioEqPresets.ApplyPreset("flat");
        Assert.True(eq.IsNeutral);

        eq.CompressorEnabled = true;
        Assert.False(eq.IsNeutral);
    }

    [Fact]
    public void SettingsStore_SaveAndLoad_RoundTripsAndClampsV3AppearanceEqAndMusic()
    {
        var path = Path.Combine(_tempDir, "settings.json");
        var settings = new AppSettings();
        settings.Appearance.ThemePresetId = "nord";
        settings.Appearance.UseCustomColors = true;
        settings.Appearance.AccentColorHex = " #38bdf8 ";
        settings.Appearance.UiFontFamily = "Consolas";
        settings.Appearance.UiFontScalePercent = 145; // clamps to 130
        settings.Appearance.PageFontFamily = "Inter";
        settings.Appearance.PageFontScalePercent = 70; // clamps to 85
        settings.Appearance.RailPosition = RailPosition.Right;
        settings.Appearance.RailExpanded = true;
        settings.Appearance.DrawerSide = DrawerDockSide.Left;
        settings.Appearance.DrawerWidth = 500; // clamps to 440
        settings.Appearance.TitleBarDensity = TitleBarDensity.Slim;
        settings.Appearance.ShowStatusPills = false;
        settings.Appearance.HomeGridColumns = 5;
        settings.Appearance.ThumbnailRadiusPx = 28; // clamps to 20
        settings.Appearance.PlayerRadiusPx = 12;
        settings.Appearance.CompactWatchLayout = true;

        settings.AudioEq.Enabled = true;
        settings.AudioEq.ActivePreset = "rock";
        settings.AudioEq.CompressorEnabled = true;
        settings.AudioEq.BandsDb = [-20, 6, 3, 0, -2, 1, 3, 5, 25, 4];

        settings.Music.StartupMode = AppWorkspaceMode.YouTubeMusic;
        settings.Music.ShowMusicDockBar = false;
        settings.Music.AutoConfirmStillListening = true;
        settings.Music.AudioOnlyMode = true;
        settings.Music.AmbientCoverGlow = false;
        settings.Music.SkipDislikedTracks = true;
        settings.Music.EnhancedLyricsStyle = true;
        settings.Music.SyncedLyricsEnabled = true;

        SettingsStore.Save(path, settings);
        var loaded = SettingsStore.Load(path);

        Assert.Equal("nord", loaded.Appearance.ThemePresetId);
        Assert.True(loaded.Appearance.UseCustomColors);
        Assert.Equal("#38BDF8", loaded.Appearance.AccentColorHex);
        Assert.Equal("Consolas", loaded.Appearance.UiFontFamily);
        Assert.Equal(130, loaded.Appearance.UiFontScalePercent);
        Assert.Equal("Inter", loaded.Appearance.PageFontFamily);
        Assert.Equal(85, loaded.Appearance.PageFontScalePercent);
        Assert.Equal(RailPosition.Right, loaded.Appearance.RailPosition);
        Assert.True(loaded.Appearance.RailExpanded);
        Assert.Equal(DrawerDockSide.Left, loaded.Appearance.DrawerSide);
        Assert.Equal(440, loaded.Appearance.DrawerWidth);
        Assert.Equal(TitleBarDensity.Slim, loaded.Appearance.TitleBarDensity);
        Assert.False(loaded.Appearance.ShowStatusPills);
        Assert.Equal(5, loaded.Appearance.HomeGridColumns);
        Assert.Equal(20, loaded.Appearance.ThumbnailRadiusPx);
        Assert.Equal(12, loaded.Appearance.PlayerRadiusPx);
        Assert.True(loaded.Appearance.CompactWatchLayout);

        Assert.True(loaded.AudioEq.Enabled);
        Assert.Equal("rock", loaded.AudioEq.ActivePreset);
        Assert.True(loaded.AudioEq.CompressorEnabled);
        Assert.Equal(10, loaded.AudioEq.BandsDb.Length);
        Assert.Equal(-12, loaded.AudioEq.BandsDb[0]);
        Assert.Equal(12, loaded.AudioEq.BandsDb[8]);

        Assert.Equal(AppWorkspaceMode.YouTubeMusic, loaded.Music.StartupMode);
        Assert.False(loaded.Music.ShowMusicDockBar);
        Assert.True(loaded.Music.AudioOnlyMode);
        Assert.False(loaded.Music.AmbientCoverGlow);
        Assert.True(loaded.Music.SkipDislikedTracks);
        Assert.True(loaded.Music.SyncedLyricsEnabled);
    }

    [Fact]
    public void SettingsStore_MigratesV2JsonWithoutAppearanceOrMusicPropertiesCleanly()
    {
        var path = Path.Combine(_tempDir, "legacy-v2.json");
        File.WriteAllText(path, """
        {
          "AdblockEnabled": true,
          "CodecMode": "BalancedVp9",
          "PreferredQuality": "hd1080"
        }
        """);

        var loaded = SettingsStore.Load(path);

        Assert.Equal("obsidian", loaded.Appearance.ThemePresetId);
        Assert.Equal(368, loaded.Appearance.DrawerWidth);
        Assert.Equal(10, loaded.AudioEq.BandsDb.Length);
        Assert.True(loaded.AudioEq.IsNeutral);
        Assert.Equal(AppWorkspaceMode.YouTube, loaded.Music.StartupMode);
        Assert.True(loaded.Music.ShowMusicDockBar);
    }

    [Fact]
    public void ScriptConfigBuilder_SerializesV3AppearanceEqAndMusicConfig()
    {
        var settings = new AppSettings();
        settings.Appearance.ThemePresetId = "tokyo";
        settings.Appearance.UseCustomColors = true;
        settings.Appearance.AccentColorHex = "#F7768E";
        settings.Appearance.HomeGridColumns = 4;
        settings.AudioEq.Enabled = true;
        settings.AudioEq.CompressorEnabled = true;
        settings.AudioEq.BandsDb[0] = 6;
        settings.Music.AudioOnlyMode = true;
        settings.Music.SyncedLyricsEnabled = true;

        var json = ScriptConfigBuilder.BuildConfigJson(settings);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var app = root.GetProperty("appearance");
        Assert.Equal("tokyo", app.GetProperty("presetId").GetString());
        Assert.Equal("#F7768E", app.GetProperty("accentHex").GetString());
        Assert.Equal(4, app.GetProperty("homeGridColumns").GetInt32());

        var eq = root.GetProperty("audioEq");
        Assert.True(eq.GetProperty("enabled").GetBoolean());
        Assert.True(eq.GetProperty("compressorEnabled").GetBoolean());
        Assert.Equal(6, eq.GetProperty("bandsDb")[0].GetInt32());

        var music = root.GetProperty("music");
        Assert.True(music.GetProperty("audioOnlyMode").GetBoolean());
        Assert.True(music.GetProperty("syncedLyricsEnabled").GetBoolean());
    }
}
