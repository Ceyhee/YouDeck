use serde::{Deserialize, Serialize};
use std::collections::HashSet;
use std::fs;
use std::path::{Path, PathBuf};
use std::time::{SystemTime, UNIX_EPOCH};

pub const APP_VERSION: &str = "4.0.0";

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum AppWorkspaceMode {
    #[default]
    YouTube,
    YouTubeMusic,
}

impl AppWorkspaceMode {
    pub fn home_url(&self) -> &'static str {
        match self {
            Self::YouTube => "https://www.youtube.com/",
            Self::YouTubeMusic => "https://music.youtube.com/",
        }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum VideoCodecMode {
    #[default]
    BalancedVp9,
    BestAuto,
    LiteH264,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum GlassSurfaceStyle {
    Off,
    #[default]
    LiquidLight,
    LiquidStandard,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum WindowControlStyle {
    #[default]
    MacOs,
    Windows,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum TitleBarPosition {
    #[default]
    Top,
    Bottom,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum DockVisualStyle {
    #[default]
    MacFloatingPill,
    ClassicEdgeRail,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum RailPosition {
    Left,
    Right,
    Hidden,
    #[default]
    Bottom,
    Top,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum DrawerDockSide {
    #[default]
    Right,
    Left,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum TitleBarDensity {
    Slim,
    #[default]
    Normal,
    Spacious,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum LiveChatMode {
    Normal,
    #[default]
    Reduced,
    UltraLite,
    DisabledUnload,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct VideoFilterSettings {
    pub enabled: bool,
    pub active_preset: String,
    pub sharpen: i32,
    pub brightness: i32,
    pub contrast: i32,
    pub saturation: i32,
    pub gamma: i32,
    pub warmth: i32,
    pub hue: i32,
    pub grayscale: i32,
}

impl Default for VideoFilterSettings {
    fn default() -> Self {
        Self {
            enabled: true,
            active_preset: "normal".to_string(),
            sharpen: 0,
            brightness: 100,
            contrast: 100,
            saturation: 100,
            gamma: 100,
            warmth: 0,
            hue: 0,
            grayscale: 0,
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase", default)]
pub struct ContentFilterSettings {
    pub hide_shorts: bool,
    pub hide_endscreen_cards: bool,
    pub hide_mixes: bool,
    pub hide_merch_and_join: bool,
    pub hide_comments: bool,
    pub hide_live_chat: bool,
    pub focus_mode: bool,
    pub return_youtube_dislike: bool,
    pub blocked_terms: Vec<String>,
    pub custom_css: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct SponsorBlockSettings {
    pub enabled: bool,
    pub sponsor: bool,
    pub self_promo: bool,
    pub intro: bool,
    pub outro: bool,
    pub interaction: bool,
    pub music_offtopic: bool,
}

impl Default for SponsorBlockSettings {
    fn default() -> Self {
        Self {
            enabled: false,
            sponsor: true,
            self_promo: true,
            intro: false,
            outro: false,
            interaction: false,
            music_offtopic: false,
        }
    }
}

impl SponsorBlockSettings {
    pub fn active_categories(&self) -> Vec<&'static str> {
        let mut out = Vec::new();
        if self.sponsor {
            out.push("sponsor");
        }
        if self.self_promo {
            out.push("selfpromo");
        }
        if self.intro {
            out.push("intro");
        }
        if self.outro {
            out.push("outro");
        }
        if self.interaction {
            out.push("interaction");
        }
        if self.music_offtopic {
            out.push("music_offtopic");
        }
        out
    }
}

fn default_legacy_ui_layout_version() -> u32 {
    0
}

pub const CURRENT_UI_LAYOUT_VERSION: u32 = 2;

pub const DEFAULT_DOCK_ORDER: [&str; 7] = [
    "youtube",
    "music",
    "eq",
    "perf",
    "bookmarks",
    "appearance",
    "settings",
];

fn map_legacy_dock_id(raw: &str) -> Option<&'static str> {
    match raw.trim().to_ascii_lowercase().as_str() {
        "youtube" | "player-tools" | "video-filters" | "content-adblock" => Some("youtube"),
        "music" | "music-lyrics" => Some("music"),
        "eq" | "music-studio" | "sleep-timer" => Some("eq"),
        "perf" | "live-perf" | "eco-toggle" | "ram-trim" => Some("perf"),
        "bookmarks" => Some("bookmarks"),
        "appearance" | "appearance-studio" => Some("appearance"),
        "settings" | "about" => Some("settings"),
        _ => None,
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct ToolbarCustomizationSettings {
    pub show_nav_buttons: bool,
    pub show_mode_switcher: bool,
    pub show_search_pill: bool,
    pub show_window_title: bool,
    pub show_adblock_pill: bool,
    pub show_codec_pill: bool,
    pub show_perf_pill: bool,
    pub show_eq_pill: bool,
    pub show_mini_player_button: bool,
    pub show_zen_button: bool,
    pub dock_order: Vec<String>,
    pub hidden_dock_items: Vec<String>,
}

impl Default for ToolbarCustomizationSettings {
    fn default() -> Self {
        Self {
            show_nav_buttons: true,
            show_mode_switcher: true,
            show_search_pill: true,
            show_window_title: false,
            show_adblock_pill: false,
            show_codec_pill: false,
            show_perf_pill: false,
            show_eq_pill: false,
            show_mini_player_button: true,
            show_zen_button: true,
            dock_order: DEFAULT_DOCK_ORDER.iter().map(|s| (*s).to_string()).collect(),
            hidden_dock_items: Vec::new(),
        }
    }
}

impl ToolbarCustomizationSettings {
    pub fn normalize(&mut self) {
        let mut normalized = Vec::with_capacity(DEFAULT_DOCK_ORDER.len());
        let mut seen = HashSet::new();
        for item in &self.dock_order {
            if let Some(canon) = map_legacy_dock_id(item) {
                if seen.insert(canon) {
                    normalized.push(canon.to_string());
                }
            }
        }
        for canon in DEFAULT_DOCK_ORDER {
            if seen.insert(canon) {
                normalized.push(canon.to_string());
            }
        }
        self.dock_order = normalized;

        let mut hidden = Vec::new();
        let mut seen_h = HashSet::new();
        for item in &self.hidden_dock_items {
            let trimmed = item.trim();
            if let Some(canon) = DEFAULT_DOCK_ORDER
                .iter()
                .find(|k| k.eq_ignore_ascii_case(trimmed))
            {
                if seen_h.insert(*canon) {
                    hidden.push((*canon).to_string());
                }
            }
        }
        self.hidden_dock_items = hidden;
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct AppearanceSettings {
    pub theme_preset_id: String,
    pub use_custom_colors: bool,
    pub accent_color_hex: String,
    pub chrome_color_hex: String,
    pub canvas_color_hex: String,
    pub text_color_hex: String,
    pub sync_page_colors: bool,
    pub glass_style: GlassSurfaceStyle,
    pub window_controls: WindowControlStyle,
    pub title_bar_position: TitleBarPosition,
    pub dock_style: DockVisualStyle,
    pub dock_compact: bool,
    pub ui_font_family: String,
    pub ui_font_scale_percent: i32,
    pub page_font_family: String,
    pub page_font_scale_percent: i32,
    pub rail_position: RailPosition,
    pub rail_expanded: bool,
    pub drawer_side: DrawerDockSide,
    pub drawer_width: i32,
    pub title_bar_density: TitleBarDensity,
    pub show_status_pills: bool,
    #[serde(default = "default_legacy_ui_layout_version")]
    pub ui_layout_version: u32,
    pub toolbar: ToolbarCustomizationSettings,
    pub home_grid_columns: i32,
    pub thumbnail_radius_px: i32,
    pub player_radius_px: i32,
    pub compact_watch_layout: bool,
}

impl Default for AppearanceSettings {
    fn default() -> Self {
        Self {
            theme_preset_id: "liquid-obsidian".to_string(),
            use_custom_colors: false,
            accent_color_hex: "#E11D48".to_string(),
            chrome_color_hex: "#0C0C0D".to_string(),
            canvas_color_hex: "#070709".to_string(),
            text_color_hex: "#F8FAFC".to_string(),
            sync_page_colors: true,
            glass_style: GlassSurfaceStyle::LiquidLight,
            window_controls: WindowControlStyle::Windows,
            title_bar_position: TitleBarPosition::Top,
            dock_style: DockVisualStyle::ClassicEdgeRail,
            dock_compact: false,
            ui_font_family: "Inter".to_string(),
            ui_font_scale_percent: 100,
            page_font_family: String::new(),
            page_font_scale_percent: 100,
            rail_position: RailPosition::Left,
            rail_expanded: false,
            drawer_side: DrawerDockSide::Right,
            drawer_width: 376,
            title_bar_density: TitleBarDensity::Normal,
            show_status_pills: false,
            ui_layout_version: CURRENT_UI_LAYOUT_VERSION,
            toolbar: ToolbarCustomizationSettings::default(),
            home_grid_columns: 0,
            thumbnail_radius_px: -1,
            player_radius_px: -1,
            compact_watch_layout: false,
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct PerformanceSettings {
    pub live_chat_mode: LiveChatMode,
    pub live_chat_max_messages: i32,
    pub disable_live_chat_reactions: bool,
    pub hide_live_chat_avatars_and_badges: bool,
    pub hide_live_chat_ticker: bool,
    pub cap_video_30fps: bool,
    pub auto_bypass_video_filters_on_live: bool,
    pub reduce_gpu_compositing: bool,
    pub disable_thumbnail_animations: bool,
    pub youtube_audio_only_mode: bool,
    pub auto_trim_ram_interval_minutes: i32,
    pub ultra_eco_mode: bool,
}

impl Default for PerformanceSettings {
    fn default() -> Self {
        Self {
            live_chat_mode: LiveChatMode::Reduced,
            live_chat_max_messages: 35,
            disable_live_chat_reactions: true,
            hide_live_chat_avatars_and_badges: false,
            hide_live_chat_ticker: true,
            cap_video_30fps: false,
            auto_bypass_video_filters_on_live: true,
            reduce_gpu_compositing: true,
            disable_thumbnail_animations: true,
            youtube_audio_only_mode: false,
            auto_trim_ram_interval_minutes: 10,
            ultra_eco_mode: false,
        }
    }
}

impl PerformanceSettings {
    pub fn effective_live_chat_mode_str(&self, legacy_hide: bool) -> &'static str {
        if legacy_hide && self.live_chat_mode == LiveChatMode::Normal {
            return "disabled";
        }
        let eff = if self.ultra_eco_mode
            && matches!(self.live_chat_mode, LiveChatMode::Normal | LiveChatMode::Reduced)
        {
            LiveChatMode::UltraLite
        } else {
            self.live_chat_mode
        };
        match eff {
            LiveChatMode::Normal => "normal",
            LiveChatMode::Reduced => "reduced",
            LiveChatMode::UltraLite => "ultralite",
            LiveChatMode::DisabledUnload => "disabled",
        }
    }

    pub fn effective_cap_30fps(&self) -> bool {
        self.ultra_eco_mode || self.cap_video_30fps
    }

    pub fn effective_reduce_gpu(&self) -> bool {
        self.ultra_eco_mode || self.reduce_gpu_compositing
    }

    pub fn effective_hide_avatars(&self) -> bool {
        self.ultra_eco_mode
            || self.hide_live_chat_avatars_and_badges
            || (self.effective_live_chat_mode_str(false) == "ultralite")
    }

    pub fn effective_bypass_filters_on_live(&self) -> bool {
        self.ultra_eco_mode || self.auto_bypass_video_filters_on_live
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct AudioEqSettings {
    pub enabled: bool,
    pub active_preset: String,
    pub compressor_enabled: bool,
    pub bands_db: [i32; 10],
}

impl Default for AudioEqSettings {
    fn default() -> Self {
        Self {
            enabled: false,
            active_preset: "flat".to_string(),
            compressor_enabled: false,
            bands_db: [0; 10],
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct MusicSettings {
    pub startup_mode: AppWorkspaceMode,
    pub preferred_video_quality: String,
    pub show_music_dock_bar: bool,
    pub auto_confirm_still_listening: bool,
    pub audio_only_mode: bool,
    pub ambient_cover_glow: bool,
    pub skip_disliked_tracks: bool,
    pub enhanced_lyrics_style: bool,
    pub synced_lyrics_enabled: bool,
}

impl Default for MusicSettings {
    fn default() -> Self {
        Self {
            startup_mode: AppWorkspaceMode::YouTube,
            preferred_video_quality: "auto".to_string(),
            show_music_dock_bar: true,
            auto_confirm_still_listening: true,
            audio_only_mode: false,
            ambient_cover_glow: true,
            skip_disliked_tracks: false,
            enhanced_lyrics_style: true,
            synced_lyrics_enabled: false,
        }
    }
}

#[derive(Debug, Clone, Default, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct WindowBounds {
    pub x: i32,
    pub y: i32,
    pub width: i32,
    pub height: i32,
    pub is_maximized: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct AppSettings {
    pub settings_version: i32,
    pub adblock_enabled: bool,
    pub ublock_origin_enabled: bool,
    pub anti_lag_enabled: bool,
    pub codec_mode: VideoCodecMode,
    pub disable_visual_bloat: bool,
    pub preferred_quality: String,
    pub volume_boost_percent: i32,
    pub default_playback_speed: f64,
    pub auto_theater_mode: bool,
    pub hide_youtube_mini_guide: bool,
    pub video_filters: VideoFilterSettings,
    pub content_filters: ContentFilterSettings,
    pub sponsor_block: SponsorBlockSettings,
    pub appearance: AppearanceSettings,
    pub performance: PerformanceSettings,
    pub audio_eq: AudioEqSettings,
    pub music: MusicSettings,
    pub minimize_to_tray: bool,
    pub close_to_tray: bool,
    pub window: Option<WindowBounds>,
}

impl Default for AppSettings {
    fn default() -> Self {
        Self {
            settings_version: 40,
            adblock_enabled: true,
            ublock_origin_enabled: true,
            anti_lag_enabled: true,
            codec_mode: VideoCodecMode::BalancedVp9,
            disable_visual_bloat: true,
            preferred_quality: "auto".to_string(),
            volume_boost_percent: 100,
            default_playback_speed: 1.0,
            auto_theater_mode: false,
            hide_youtube_mini_guide: false,
            video_filters: VideoFilterSettings::default(),
            content_filters: ContentFilterSettings::default(),
            sponsor_block: SponsorBlockSettings::default(),
            appearance: AppearanceSettings::default(),
            performance: PerformanceSettings::default(),
            audio_eq: AudioEqSettings::default(),
            music: MusicSettings::default(),
            minimize_to_tray: false,
            close_to_tray: false,
            window: None,
        }
    }
}

pub fn normalize_preferred_quality(raw: &str) -> String {
    match raw.trim().to_ascii_lowercase().as_str() {
        "2160" | "hd2160" => "hd2160".to_string(),
        "1440" | "hd1440" => "hd1440".to_string(),
        "1080" | "hd1080" => "hd1080".to_string(),
        "720" | "hd720" => "hd720".to_string(),
        "480" | "large" => "large".to_string(),
        "360" | "medium" => "medium".to_string(),
        "240" | "small" => "small".to_string(),
        "144" | "tiny" => "tiny".to_string(),
        _ => "auto".to_string(),
    }
}

impl AppSettings {
    pub fn effective_force_h264(&self) -> bool {
        self.anti_lag_enabled && self.codec_mode == VideoCodecMode::LiteH264
    }

    pub fn effective_codec_mode_string(&self) -> &'static str {
        if !self.anti_lag_enabled {
            return "best";
        }
        match self.codec_mode {
            VideoCodecMode::BestAuto => "best",
            VideoCodecMode::LiteH264 => "h264",
            VideoCodecMode::BalancedVp9 => "vp9",
        }
    }

    pub fn clamp(&mut self) {
        self.settings_version = 40;
        self.preferred_quality = normalize_preferred_quality(&self.preferred_quality);
        self.music.preferred_video_quality =
            normalize_preferred_quality(&self.music.preferred_video_quality);
        self.volume_boost_percent = self.volume_boost_percent.clamp(100, 300);
        if !self.default_playback_speed.is_finite() {
            self.default_playback_speed = 1.0;
        }
        self.default_playback_speed = self.default_playback_speed.clamp(0.25, 4.0);

        self.video_filters.sharpen = self.video_filters.sharpen.clamp(0, 100);
        self.video_filters.brightness = self.video_filters.brightness.clamp(50, 150);
        self.video_filters.contrast = self.video_filters.contrast.clamp(50, 160);
        self.video_filters.saturation = self.video_filters.saturation.clamp(0, 200);
        self.video_filters.gamma = self.video_filters.gamma.clamp(60, 160);
        self.video_filters.warmth = self.video_filters.warmth.clamp(0, 60);
        self.video_filters.hue = self.video_filters.hue.clamp(-180, 180);
        self.video_filters.grayscale = self.video_filters.grayscale.clamp(0, 100);

        self.performance.live_chat_max_messages =
            self.performance.live_chat_max_messages.clamp(10, 120);
        self.performance.auto_trim_ram_interval_minutes =
            self.performance.auto_trim_ram_interval_minutes.clamp(0, 60);

        for b in &mut self.audio_eq.bands_db {
            *b = (*b).clamp(-12, 12);
        }

        let preset = get_theme_preset(&self.appearance.theme_preset_id);
        self.appearance.theme_preset_id = preset.id.to_string();
        self.appearance.accent_color_hex =
            normalize_hex(&self.appearance.accent_color_hex, preset.accent_hex);
        self.appearance.chrome_color_hex =
            normalize_hex(&self.appearance.chrome_color_hex, preset.chrome_hex);
        self.appearance.canvas_color_hex =
            normalize_hex(&self.appearance.canvas_color_hex, preset.canvas_hex);
        self.appearance.text_color_hex =
            normalize_hex(&self.appearance.text_color_hex, preset.text_hex);
        if self.appearance.ui_font_family.trim().is_empty() {
            self.appearance.ui_font_family = "Inter".to_string();
        }
        self.appearance.ui_font_scale_percent =
            self.appearance.ui_font_scale_percent.clamp(85, 130);
        self.appearance.page_font_scale_percent =
            self.appearance.page_font_scale_percent.clamp(85, 130);
        self.appearance.drawer_width = self.appearance.drawer_width.clamp(340, 440);
        if !(3..=6).contains(&self.appearance.home_grid_columns) {
            self.appearance.home_grid_columns = 0;
        }
        self.appearance.thumbnail_radius_px = self.appearance.thumbnail_radius_px.clamp(-1, 20);
        self.appearance.player_radius_px = self.appearance.player_radius_px.clamp(-1, 20);
        if self.appearance.ui_layout_version < CURRENT_UI_LAYOUT_VERSION {
            self.appearance.show_status_pills = false;
            self.appearance.toolbar.show_window_title = false;
            self.appearance.toolbar.show_adblock_pill = false;
            self.appearance.toolbar.show_codec_pill = false;
            self.appearance.toolbar.show_perf_pill = false;
            self.appearance.toolbar.show_eq_pill = false;
            self.appearance.toolbar.dock_order =
                DEFAULT_DOCK_ORDER.iter().map(|s| (*s).to_string()).collect();
            self.appearance.toolbar.hidden_dock_items.clear();
            self.appearance.ui_layout_version = CURRENT_UI_LAYOUT_VERSION;
        }
        self.appearance.toolbar.normalize();
    }

    pub fn load(data_dir: &Path) -> Self {
        let path = data_dir.join("settings.json");
        let mut s = match fs::read_to_string(path) {
            Ok(raw) => serde_json::from_str::<AppSettings>(&raw).unwrap_or_default(),
            Err(_) => AppSettings::default(),
        };
        s.clamp();
        s
    }

    pub fn save(&self, data_dir: &Path) -> Result<(), String> {
        fs::create_dir_all(data_dir).map_err(|e| format!("Gagal membuat folder Data: {e}"))?;
        let mut cloned = self.clone();
        cloned.clamp();
        let json = serde_json::to_string_pretty(&cloned)
            .map_err(|e| format!("Gagal serialisasi settings: {e}"))?;
        let final_path = data_dir.join("settings.json");
        let tmp_path = data_dir.join("settings.json.tmp");
        fs::write(&tmp_path, &json).map_err(|e| format!("Gagal menulis settings.json.tmp: {e}"))?;
        if fs::rename(&tmp_path, &final_path).is_err() {
            fs::write(&final_path, &json).map_err(|e| format!("Gagal menulis settings.json: {e}"))?;
            let _ = fs::remove_file(&tmp_path);
        }
        Ok(())
    }
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ThemePresetDef {
    pub id: &'static str,
    pub label: &'static str,
    pub is_light: bool,
    pub accent_hex: &'static str,
    pub chrome_hex: &'static str,
    pub canvas_hex: &'static str,
    pub drawer_hex: &'static str,
    pub surface_hex: &'static str,
    pub text_hex: &'static str,
}

pub const THEME_PRESETS: [ThemePresetDef; 12] = [
    ThemePresetDef { id: "liquid-obsidian", label: "Cinema Dark", is_light: false, accent_hex: "#E11D48", chrome_hex: "#0C0C0D", canvas_hex: "#070709", drawer_hex: "#101014", surface_hex: "#18181D", text_hex: "#F8FAFC" },
    ThemePresetDef { id: "liquid-sapphire", label: "Liquid Sapphire", is_light: false, accent_hex: "#38BDF8", chrome_hex: "#0D1524", canvas_hex: "#070C16", drawer_hex: "#101B2E", surface_hex: "#182640", text_hex: "#F1F6FF" },
    ThemePresetDef { id: "liquid-aurora", label: "Liquid Aurora", is_light: false, accent_hex: "#10B981", chrome_hex: "#0C1716", canvas_hex: "#070E0E", drawer_hex: "#101E1D", surface_hex: "#172B2A", text_hex: "#ECFDF7" },
    ThemePresetDef { id: "liquid-frost", label: "Liquid Frost", is_light: true, accent_hex: "#E11D48", chrome_hex: "#F4F6FA", canvas_hex: "#E9EEF5", drawer_hex: "#FFFFFF", surface_hex: "#E4E9F2", text_hex: "#0F172A" },
    ThemePresetDef { id: "obsidian", label: "Obsidian", is_light: false, accent_hex: "#E62E2D", chrome_hex: "#121214", canvas_hex: "#0D0D0F", drawer_hex: "#161619", surface_hex: "#1E1E22", text_hex: "#F1F5F9" },
    ThemePresetDef { id: "oled", label: "OLED Black", is_light: false, accent_hex: "#E11D48", chrome_hex: "#08080A", canvas_hex: "#000000", drawer_hex: "#0C0C0D", surface_hex: "#181818", text_hex: "#F8FAFC" },
    ThemePresetDef { id: "nord", label: "Nord Frost", is_light: false, accent_hex: "#88C0D0", chrome_hex: "#232936", canvas_hex: "#1D222D", drawer_hex: "#282F3E", surface_hex: "#313A4D", text_hex: "#ECEFF4" },
    ThemePresetDef { id: "midnight", label: "Midnight", is_light: false, accent_hex: "#6366F1", chrome_hex: "#111624", canvas_hex: "#0B0F1A", drawer_hex: "#151B2C", surface_hex: "#1E263D", text_hex: "#EEF2FF" },
    ThemePresetDef { id: "tokyo", label: "Tokyo", is_light: false, accent_hex: "#F43F5E", chrome_hex: "#141621", canvas_hex: "#0E1018", drawer_hex: "#181B28", surface_hex: "#212638", text_hex: "#EFF3FB" },
    ThemePresetDef { id: "emerald", label: "Emerald", is_light: false, accent_hex: "#10B981", chrome_hex: "#0D1612", canvas_hex: "#08100C", drawer_hex: "#111D18", surface_hex: "#192A22", text_hex: "#ECFDF5" },
    ThemePresetDef { id: "espresso", label: "Espresso", is_light: false, accent_hex: "#F59E0B", chrome_hex: "#181310", canvas_hex: "#110D0B", drawer_hex: "#1E1814", surface_hex: "#28201B", text_hex: "#F6EFE9" },
    ThemePresetDef { id: "daylight", label: "Daylight", is_light: true, accent_hex: "#E11D48", chrome_hex: "#FFFFFF", canvas_hex: "#F3F4F6", drawer_hex: "#FAFAFB", surface_hex: "#E5E7EB", text_hex: "#111827" },
];

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ResolvedPalette {
    pub id: String,
    pub is_light: bool,
    pub accent_hex: String,
    pub chrome_hex: String,
    pub canvas_hex: String,
    pub drawer_hex: String,
    pub surface_hex: String,
    pub text_hex: String,
}

pub fn get_theme_preset(id: &str) -> &'static ThemePresetDef {
    let trimmed = id.trim();
    THEME_PRESETS
        .iter()
        .find(|p| p.id.eq_ignore_ascii_case(trimmed))
        .unwrap_or(&THEME_PRESETS[0])
}

pub fn normalize_hex(raw: &str, fallback: &str) -> String {
    let t = raw.trim();
    if t.len() == 7 && t.starts_with('#') && t[1..].bytes().all(|b| b.is_ascii_hexdigit()) {
        t.to_ascii_uppercase()
    } else {
        fallback.to_ascii_uppercase()
    }
}

pub fn parse_hex_rgb(hex: &str) -> (u8, u8, u8) {
    let h = hex.trim_start_matches('#');
    if h.len() >= 6 {
        let r = u8::from_str_radix(&h[0..2], 16).unwrap_or(18);
        let g = u8::from_str_radix(&h[2..4], 16).unwrap_or(18);
        let b = u8::from_str_radix(&h[4..6], 16).unwrap_or(22);
        return (r, g, b);
    }
    (18, 18, 22)
}

pub fn blend_hex(hex_a: &str, hex_b: &str, t: f64) -> String {
    let c = t.clamp(0.0, 1.0);
    let (ar, ag, ab) = parse_hex_rgb(hex_a);
    let (br, bg, bb) = parse_hex_rgb(hex_b);
    let r = (ar as f64 + (br as f64 - ar as f64) * c).round() as u8;
    let g = (ag as f64 + (bg as f64 - ag as f64) * c).round() as u8;
    let b = (ab as f64 + (bb as f64 - ab as f64) * c).round() as u8;
    format!("#{r:02X}{g:02X}{b:02X}")
}

pub fn resolve_palette(ap: &AppearanceSettings) -> ResolvedPalette {
    let base = get_theme_preset(&ap.theme_preset_id);
    if !ap.use_custom_colors {
        return ResolvedPalette {
            id: base.id.to_string(),
            is_light: base.is_light,
            accent_hex: base.accent_hex.to_string(),
            chrome_hex: base.chrome_hex.to_string(),
            canvas_hex: base.canvas_hex.to_string(),
            drawer_hex: base.drawer_hex.to_string(),
            surface_hex: base.surface_hex.to_string(),
            text_hex: base.text_hex.to_string(),
        };
    }

    let accent = normalize_hex(&ap.accent_color_hex, base.accent_hex);
    let chrome = normalize_hex(&ap.chrome_color_hex, base.chrome_hex);
    let canvas = normalize_hex(&ap.canvas_color_hex, base.canvas_hex);
    let text = normalize_hex(&ap.text_color_hex, base.text_hex);
    let (r, g, b) = parse_hex_rgb(&canvas);
    let lum = (0.2126 * r as f64 + 0.7152 * g as f64 + 0.0722 * b as f64) / 255.0;
    let is_light = lum >= 0.45;
    ResolvedPalette {
        id: base.id.to_string(),
        is_light,
        accent_hex: accent,
        drawer_hex: blend_hex(&chrome, &text, if is_light { 0.03 } else { 0.04 }),
        surface_hex: blend_hex(&chrome, &text, if is_light { 0.07 } else { 0.08 }),
        chrome_hex: chrome,
        canvas_hex: canvas,
        text_hex: text,
    }
}

pub fn apply_layout_preset(ap: &mut AppearanceSettings, preset_id: &str) -> bool {
    match preset_id {
        "windows-rail" | "classic-left-rail" => {
            ap.window_controls = WindowControlStyle::Windows;
            ap.title_bar_position = TitleBarPosition::Top;
            ap.rail_position = RailPosition::Left;
            ap.dock_style = DockVisualStyle::ClassicEdgeRail;
            ap.dock_compact = false;
            ap.rail_expanded = false;
            ap.glass_style = GlassSurfaceStyle::LiquidLight;
            ap.drawer_side = DrawerDockSide::Right;
            ap.title_bar_density = TitleBarDensity::Normal;
            ap.show_status_pills = true;
            true
        }
        "macos-bottom" => {
            ap.window_controls = WindowControlStyle::MacOs;
            ap.title_bar_position = TitleBarPosition::Top;
            ap.rail_position = RailPosition::Bottom;
            ap.dock_style = DockVisualStyle::MacFloatingPill;
            ap.dock_compact = false;
            ap.rail_expanded = false;
            ap.glass_style = GlassSurfaceStyle::LiquidLight;
            ap.drawer_side = DrawerDockSide::Right;
            ap.title_bar_density = TitleBarDensity::Normal;
            ap.show_status_pills = true;
            true
        }
        "macos-left" => {
            ap.window_controls = WindowControlStyle::MacOs;
            ap.title_bar_position = TitleBarPosition::Top;
            ap.rail_position = RailPosition::Left;
            ap.dock_style = DockVisualStyle::MacFloatingPill;
            ap.dock_compact = false;
            ap.rail_expanded = false;
            ap.glass_style = GlassSurfaceStyle::LiquidLight;
            ap.drawer_side = DrawerDockSide::Right;
            ap.title_bar_density = TitleBarDensity::Normal;
            ap.show_status_pills = true;
            true
        }
        "studio-right" | "right-studio" => {
            ap.window_controls = WindowControlStyle::Windows;
            ap.title_bar_position = TitleBarPosition::Top;
            ap.rail_position = RailPosition::Right;
            ap.dock_style = DockVisualStyle::ClassicEdgeRail;
            ap.dock_compact = false;
            ap.rail_expanded = false;
            ap.glass_style = GlassSurfaceStyle::LiquidStandard;
            ap.drawer_side = DrawerDockSide::Left;
            ap.title_bar_density = TitleBarDensity::Normal;
            ap.show_status_pills = true;
            true
        }
        "cinema-minimal" | "minimal-floating" => {
            ap.window_controls = WindowControlStyle::Windows;
            ap.title_bar_position = TitleBarPosition::Top;
            ap.rail_position = RailPosition::Hidden;
            ap.dock_compact = false;
            ap.rail_expanded = false;
            ap.title_bar_density = TitleBarDensity::Slim;
            ap.show_status_pills = false;
            ap.glass_style = GlassSurfaceStyle::LiquidLight;
            true
        }
        _ => false,
    }
}

pub fn apply_video_filter_preset(preset_id: &str) -> VideoFilterSettings {
    match preset_id {
        "sharp_hd" => VideoFilterSettings { enabled: true, active_preset: "sharp_hd".into(), sharpen: 35, contrast: 106, saturation: 104, ..Default::default() },
        "cinematic" => VideoFilterSettings { enabled: true, active_preset: "cinematic".into(), sharpen: 15, brightness: 97, contrast: 114, saturation: 108, gamma: 96, ..Default::default() },
        "vibrant" => VideoFilterSettings { enabled: true, active_preset: "vibrant".into(), sharpen: 20, contrast: 108, saturation: 124, ..Default::default() },
        "night_warm" => VideoFilterSettings { enabled: true, active_preset: "night_warm".into(), brightness: 92, contrast: 98, saturation: 95, warmth: 28, ..Default::default() },
        "crisp_text" => VideoFilterSettings { enabled: true, active_preset: "crisp_text".into(), sharpen: 55, brightness: 102, contrast: 112, ..Default::default() },
        _ => VideoFilterSettings::default(),
    }
}

pub fn apply_eq_preset(preset_id: &str) -> [i32; 10] {
    match preset_id {
        "bass" => [7, 6, 5, 3, 1, 0, 0, 1, 2, 2],
        "vocal" => [-2, -2, -1, 1, 4, 5, 4, 3, 1, 0],
        "pop" => [-1, 2, 4, 4, 2, 0, -1, 1, 3, 3],
        "rock" => [5, 4, 2, -1, -2, 0, 2, 4, 5, 5],
        "electronic" => [6, 5, 2, 0, -2, 2, 1, 3, 5, 6],
        "acoustic" => [3, 3, 2, 1, 2, 2, 3, 3, 2, 1],
        "late_night" => [4, 3, 2, 0, 1, 1, 0, -1, -2, -3],
        _ => [0; 10],
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", default)]
pub struct VideoBookmark {
    pub id: String,
    pub video_id: String,
    pub title: String,
    pub channel: String,
    pub timestamp_seconds: i32,
    pub note: String,
    pub created_at_epoch: u64,
}

impl Default for VideoBookmark {
    fn default() -> Self {
        Self {
            id: String::new(),
            video_id: String::new(),
            title: String::new(),
            channel: String::new(),
            timestamp_seconds: 0,
            note: String::new(),
            created_at_epoch: 0,
        }
    }
}

pub fn load_bookmarks(data_dir: &Path) -> Vec<VideoBookmark> {
    let path = data_dir.join("bookmarks.json");
    fs::read_to_string(path)
        .ok()
        .and_then(|raw| serde_json::from_str::<Vec<VideoBookmark>>(&raw).ok())
        .unwrap_or_default()
}

pub fn save_bookmarks(data_dir: &Path, items: &[VideoBookmark]) -> Result<(), String> {
    fs::create_dir_all(data_dir).map_err(|e| format!("Gagal membuat folder Data: {e}"))?;
    let json = serde_json::to_string_pretty(items)
        .map_err(|e| format!("Gagal serialisasi bookmarks: {e}"))?;
    fs::write(data_dir.join("bookmarks.json"), json)
        .map_err(|e| format!("Gagal menulis bookmarks.json: {e}"))
}

pub fn now_epoch() -> u64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map(|d| d.as_secs())
        .unwrap_or(0)
}

pub fn resolve_data_dir(isolated: bool) -> PathBuf {
    if isolated {
        return std::env::temp_dir()
            .join(format!("youdeck-rust-isolated-{}", std::process::id()));
    }
    let exe_dir = std::env::current_exe()
        .ok()
        .and_then(|p| p.parent().map(Path::to_path_buf))
        .unwrap_or_else(|| PathBuf::from("."));
    exe_dir.join("Data")
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn settings_clamp_enforces_v4_bounds() {
        let mut s = AppSettings::default();
        assert!(!s.minimize_to_tray);
        assert_eq!(s.appearance.window_controls, WindowControlStyle::Windows);
        assert_eq!(s.appearance.rail_position, RailPosition::Left);
        assert_eq!(s.appearance.dock_style, DockVisualStyle::ClassicEdgeRail);

        s.preferred_quality = "1080".into();
        s.volume_boost_percent = 500;
        s.performance.live_chat_max_messages = 999;
        s.performance.auto_trim_ram_interval_minutes = -5;
        s.appearance.ui_font_scale_percent = 20;
        s.appearance.theme_preset_id = "nonexistent".into();
        s.clamp();

        assert_eq!(s.preferred_quality, "hd1080");
        assert_eq!(s.volume_boost_percent, 300);
        assert_eq!(s.performance.live_chat_max_messages, 120);
        assert_eq!(s.performance.auto_trim_ram_interval_minutes, 0);
        assert_eq!(s.appearance.ui_font_scale_percent, 85);
        assert_eq!(s.appearance.theme_preset_id, "liquid-obsidian");
        assert_eq!(s.appearance.toolbar.dock_order.len(), DEFAULT_DOCK_ORDER.len());
    }

    #[test]
    fn normalize_quality_handles_numeric_and_youtube_ids() {
        assert_eq!(normalize_preferred_quality("2160"), "hd2160");
        assert_eq!(normalize_preferred_quality("hd1440"), "hd1440");
        assert_eq!(normalize_preferred_quality("1080"), "hd1080");
        assert_eq!(normalize_preferred_quality("720"), "hd720");
        assert_eq!(normalize_preferred_quality("480"), "large");
        assert_eq!(normalize_preferred_quality("360"), "medium");
        assert_eq!(normalize_preferred_quality("240"), "small");
        assert_eq!(normalize_preferred_quality("144"), "tiny");
        assert_eq!(normalize_preferred_quality("tiny"), "tiny");
        assert_eq!(normalize_preferred_quality("auto"), "auto");
        assert_eq!(normalize_preferred_quality("unknown"), "auto");
    }

    #[test]
    fn layout_and_theme_presets_complete() {
        assert_eq!(THEME_PRESETS.len(), 12);
        let mut ap = AppearanceSettings::default();
        for id in [
            "windows-rail",
            "classic-left-rail",
            "macos-bottom",
            "macos-left",
            "studio-right",
            "right-studio",
            "cinema-minimal",
            "minimal-floating",
        ] {
            assert!(apply_layout_preset(&mut ap, id), "failed preset: {id}");
        }
        assert_eq!(ap.rail_position, RailPosition::Hidden);
        assert!(!apply_layout_preset(&mut ap, "invalid"));
    }

    #[test]
    fn anti_lag_off_returns_best_codec_mode() {
        let mut s = AppSettings::default();
        assert_eq!(s.effective_codec_mode_string(), "vp9");
        s.anti_lag_enabled = false;
        assert_eq!(s.effective_codec_mode_string(), "best");
        assert!(!s.effective_force_h264());
        s.anti_lag_enabled = true;
        s.codec_mode = VideoCodecMode::LiteH264;
        assert_eq!(s.effective_codec_mode_string(), "h264");
        assert!(s.effective_force_h264());
    }

    #[test]
    fn partial_window_bounds_and_real_camel_case_roundtrip() {
        let raw = r#"{
            "hideYoutubeMiniGuide": true,
            "contentFilters": { "returnYoutubeDislike": true },
            "appearance": { "themePresetId": "oled", "glassStyle": "off" },
            "window": { "width": 1200, "height": 760 }
        }"#;
        let mut s: AppSettings = serde_json::from_str(raw).expect("parse partial json");
        s.clamp();
        assert!(s.hide_youtube_mini_guide);
        assert!(s.content_filters.return_youtube_dislike);
        assert_eq!(s.appearance.theme_preset_id, "oled");
        assert_eq!(s.appearance.glass_style, GlassSurfaceStyle::Off);
        let w = s.window.as_ref().expect("window bounds");
        assert_eq!(w.width, 1200);
        assert_eq!(w.height, 760);
        assert!(!w.is_maximized);
        // Legacy JSON without uiLayoutVersion migrates cleanly to uncluttered toolbar + 7-hub dock
        assert_eq!(s.appearance.ui_layout_version, CURRENT_UI_LAYOUT_VERSION);
        assert!(!s.appearance.show_status_pills);
        assert_eq!(s.appearance.toolbar.dock_order.len(), 7);
        assert_eq!(s.appearance.toolbar.dock_order[0], "youtube");
        assert_eq!(s.appearance.toolbar.dock_order[1], "music");
        assert_eq!(s.appearance.toolbar.dock_order[2], "eq");
    }

    #[test]
    fn music_and_youtube_video_quality_remain_independent() {
        let mut s = AppSettings::default();
        s.preferred_quality = "2160".into();
        s.music.preferred_video_quality = "720".into();
        s.clamp();
        assert_eq!(s.preferred_quality, "hd2160");
        assert_eq!(s.music.preferred_video_quality, "hd720");
    }
}
