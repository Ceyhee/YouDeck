use crate::settings::{resolve_palette, AppSettings, GlassSurfaceStyle};
use serde_json::{json, Value};

pub const YOUDECK_CORE_JS: &str = include_str!("../../../src/YouDeck/assets/youdeck-core.js");
pub const YOUDECK_INJECT_JS: &str = include_str!("../../../src/YouDeck/assets/youdeck-inject.js");

pub fn build_appearance_payload(s: &AppSettings) -> Value {
    let ap = &s.appearance;
    let pal = resolve_palette(ap);
    let glass_str = match ap.glass_style {
        GlassSurfaceStyle::LiquidStandard => "standard",
        GlassSurfaceStyle::LiquidLight => "light",
        GlassSurfaceStyle::Off => "off",
    };
    json!({
        "presetId": pal.id,
        "isLight": pal.is_light,
        "useCustomColors": ap.use_custom_colors,
        "syncPageColors": ap.sync_page_colors,
        "glassStyle": glass_str,
        "accentHex": pal.accent_hex,
        "chromeHex": pal.chrome_hex,
        "canvasHex": pal.canvas_hex,
        "surfaceHex": pal.surface_hex,
        "textHex": pal.text_hex,
        "pageFontFamily": ap.page_font_family,
        "pageFontScalePercent": ap.page_font_scale_percent.clamp(85, 130),
        "homeGridColumns": if (3..=6).contains(&ap.home_grid_columns) { ap.home_grid_columns } else { 0 },
        "thumbnailRadiusPx": ap.thumbnail_radius_px.clamp(-1, 20),
        "playerRadiusPx": ap.player_radius_px.clamp(-1, 20),
        "compactWatchLayout": ap.compact_watch_layout,
    })
}

pub fn build_performance_payload(s: &AppSettings) -> Value {
    let p = &s.performance;
    json!({
        "liveChatMode": p.effective_live_chat_mode_str(s.content_filters.hide_live_chat),
        "liveChatMaxMessages": p.live_chat_max_messages.clamp(10, 120),
        "disableLiveChatReactions": p.disable_live_chat_reactions,
        "hideLiveChatAvatarsAndBadges": p.effective_hide_avatars(),
        "hideLiveChatTicker": p.hide_live_chat_ticker,
        "capVideo30Fps": p.effective_cap_30fps(),
        "autoBypassVideoFiltersOnLive": p.effective_bypass_filters_on_live(),
        "reduceGpuCompositing": p.effective_reduce_gpu(),
        "disableThumbnailAnimations": p.ultra_eco_mode || p.disable_thumbnail_animations,
        "youtubeAudioOnlyMode": p.youtube_audio_only_mode,
        "ultraEcoMode": p.ultra_eco_mode,
    })
}

pub fn build_video_filters_payload(s: &AppSettings) -> Value {
    let vf = &s.video_filters;
    json!({
        "enabled": vf.enabled,
        "sharpen": vf.sharpen,
        "brightness": vf.brightness,
        "contrast": vf.contrast,
        "saturation": vf.saturation,
        "gamma": vf.gamma,
        "warmth": vf.warmth,
        "hue": vf.hue,
        "grayscale": vf.grayscale,
    })
}

pub fn build_audio_eq_payload(s: &AppSettings) -> Value {
    json!({
        "enabled": s.audio_eq.enabled,
        "compressorEnabled": s.audio_eq.compressor_enabled,
        "bandsDb": s.audio_eq.bands_db,
    })
}

pub fn build_music_payload(s: &AppSettings) -> Value {
    let m = &s.music;
    json!({
        "preferredVideoQuality": m.preferred_video_quality,
        "autoConfirmStillListening": m.auto_confirm_still_listening,
        "audioOnlyMode": m.audio_only_mode,
        "ambientCoverGlow": m.ambient_cover_glow,
        "skipDislikedTracks": m.skip_disliked_tracks,
        "enhancedLyricsStyle": m.enhanced_lyrics_style,
        "syncedLyricsEnabled": m.synced_lyrics_enabled,
    })
}

pub fn build_config_json(s: &AppSettings) -> String {
    let cf = &s.content_filters;
    let blocked_terms: Vec<String> = cf
        .blocked_terms
        .iter()
        .map(|t| t.trim().to_string())
        .filter(|t| !t.is_empty())
        .collect();

    let payload = json!({
        "adblockEnabled": s.adblock_enabled,
        "codecMode": s.effective_codec_mode_string(),
        "forceH264": s.effective_force_h264(),
        "disableVisualBloat": s.disable_visual_bloat,
        "preferredQuality": s.preferred_quality,
        "volumeBoostPercent": s.volume_boost_percent,
        "defaultPlaybackSpeed": s.default_playback_speed,
        "autoTheaterMode": s.auto_theater_mode,
        "hideYouTubeMiniGuide": s.hide_youtube_mini_guide,
        "hideShorts": cf.hide_shorts,
        "focusMode": cf.focus_mode,
        "sponsorBlockEnabled": s.sponsor_block.enabled,
        "sponsorBlockCategories": s.sponsor_block.active_categories(),
        "videoFilters": build_video_filters_payload(s),
        "contentFilters": {
            "hideShorts": cf.hide_shorts,
            "hideEndscreenCards": cf.hide_endscreen_cards,
            "hideMixes": cf.hide_mixes,
            "hideMerchAndJoin": cf.hide_merch_and_join,
            "hideComments": cf.hide_comments,
            "hideLiveChat": cf.hide_live_chat,
            "focusMode": cf.focus_mode,
            "returnYouTubeDislike": cf.return_youtube_dislike,
            "blockedTerms": blocked_terms,
            "customCss": cf.custom_css,
        },
        "appearance": build_appearance_payload(s),
        "performance": build_performance_payload(s),
        "audioEq": build_audio_eq_payload(s),
        "music": build_music_payload(s),
    });

    payload.to_string()
}

const RUST_PAGE_PATCH_JS: &str = r##"(function(){
  try {
    var core = window.__YOUDECK_CORE__;
    if (!core || !core.isYouTubeAppHostname(location.hostname)) return;

    function safeHex(v) {
      return typeof v === "string" && /^#[0-9a-fA-F]{6}$/.test(v.trim()) ? v.trim().toUpperCase() : "";
    }
    function safeFont(v) {
      if (typeof v !== "string") return "";
      var t = v.trim();
      return t && /^[a-zA-Z0-9\s\-_]+$/.test(t) ? t : "";
    }
    function hexToRgba(hex, a) {
      var h = safeHex(hex);
      if (!h) return "";
      var r = parseInt(h.slice(1, 3), 16);
      var g = parseInt(h.slice(3, 5), 16);
      var b = parseInt(h.slice(5, 7), 16);
      return "rgba(" + r + "," + g + "," + b + "," + a + ")";
    }

    var FULL_QUALITY_LADDER = ["hd2160", "hd1440", "hd1080", "hd720", "large", "medium", "small", "tiny"];
    core.pickPreferredQuality = function(availableLevels, preferredQuality) {
      if (!Array.isArray(availableLevels) || !availableLevels.length) return null;
      if (typeof preferredQuality !== "string" || !preferredQuality || preferredQuality === "auto") return null;
      var norm = preferredQuality.trim().toLowerCase();
      if (norm === "2160") norm = "hd2160";
      else if (norm === "1440") norm = "hd1440";
      else if (norm === "1080") norm = "hd1080";
      else if (norm === "720") norm = "hd720";
      else if (norm === "480") norm = "large";
      else if (norm === "360") norm = "medium";
      else if (norm === "240") norm = "small";
      else if (norm === "144") norm = "tiny";
      var idx = FULL_QUALITY_LADDER.indexOf(norm);
      if (idx < 0) return null;
      for (var i = idx; i < FULL_QUALITY_LADDER.length; i++) {
        if (availableLevels.indexOf(FULL_QUALITY_LADDER[i]) !== -1) {
          return FULL_QUALITY_LADDER[i];
        }
      }
      for (var j = idx - 1; j >= 0; j--) {
        if (availableLevels.indexOf(FULL_QUALITY_LADDER[j]) !== -1) {
          return FULL_QUALITY_LADDER[j];
        }
      }
      return null;
    };

    core.buildLiquidGlassPageCss = function(appearance, isMusicHost) {
      if (!appearance || typeof appearance !== "object") return "";
      if (appearance.syncPageColors === false) return "";
      var style = typeof appearance.glassStyle === "string" ? appearance.glassStyle.toLowerCase() : "off";
      if (style !== "light" && style !== "standard") return "";
      var isLight = Boolean(appearance.isLight);
      var chrome = safeHex(appearance.chromeHex) || (isLight ? "#F4F6FA" : "#0C0C0D");
      var surface = safeHex(appearance.surfaceHex) || (isLight ? "#E4E9F2" : "#18181D");
      var hairline = isLight ? "rgba(15,23,42,0.11)" : "rgba(255,255,255,0.09)";
      var chromeTint = hexToRgba(chrome, style === "standard" ? 0.92 : 0.96);
      var chipBg = hexToRgba(surface, isLight ? 0.78 : 0.82);
      var parts = [
        "#masthead-container.ytd-app, ytd-masthead, #background.ytd-masthead {",
        "  background-color: " + chromeTint + " !important;",
        "  border-bottom: 1px solid " + hairline + " !important;",
        "}",
        "yt-chip-cloud-chip-renderer[chip-style]:not([selected]) #chip-container {",
        "  background-color: " + chipBg + " !important;",
        "  border: 1px solid " + hairline + " !important;",
        "}"
      ];
      if (isMusicHost) {
        parts.push("ytmusic-nav-bar, ytmusic-player-bar { background-color: " + chromeTint + " !important; border-color: " + hairline + " !important; }");
      }
      return parts.join("\n");
    };

    core.buildAppearanceCss = function(appearance, isMusicHost) {
      if (!appearance || typeof appearance !== "object") return "";
      var parts = [];
      var presetId = typeof appearance.presetId === "string" ? appearance.presetId : "liquid-obsidian";
      var useCustom = Boolean(appearance.useCustomColors);
      var syncColors = appearance.syncPageColors !== false;
      var isLight = Boolean(appearance.isLight);
      var accent = safeHex(appearance.accentHex);
      var chrome = safeHex(appearance.chromeHex);
      var canvas = safeHex(appearance.canvasHex);
      var surface = safeHex(appearance.surfaceHex);
      var text = safeHex(appearance.textHex);

      if (accent) {
        parts.push(
          ".ytp-play-progress, .ytp-swatch-background-color, .ytp-scrubber-pull-indicator, #progress.yt-page-navigation-progress, #progressBar #primaryProgress.tp-yt-paper-progress, tp-yt-paper-slider #sliderBar #primaryProgress, ytd-thumbnail-overlay-resume-playback-renderer #progress { background-color: " + accent + " !important; }"
        );
      }

      if (syncColors && chrome && canvas && text) {
        var surf = surface || chrome;
        var textMuted = isLight ? "rgba(15,23,42,0.68)" : "rgba(248,250,252,0.68)";
        var borderCol = isLight ? "rgba(15,23,42,0.14)" : "rgba(255,255,255,0.13)";
        var layerBg = isLight ? "rgba(15,23,42,0.06)" : "rgba(255,255,255,0.08)";
        var searchBg = isLight ? "#FFFFFF" : surf;
        var invBg = isLight ? "#0F172A" : "#F8FAFC";
        var invText = isLight ? "#F8FAFC" : "#0C0C0D";
        var scheme = isLight ? "light" : "dark";
        parts.push([
          "html, html[dark], body, ytd-app, ytmusic-app, ytd-browse, ytd-watch-flexy, ytmusic-browse-response, ytmusic-player-page {",
          "  color-scheme: " + scheme + " !important;",
          "  --yt-spec-base-background: " + canvas + " !important;",
          "  --yt-spec-raised-background: " + chrome + " !important;",
          "  --yt-spec-menu-background: " + surf + " !important;",
          "  --yt-spec-text-primary: " + text + " !important;",
          "  --yt-spec-text-secondary: " + textMuted + " !important;",
          "  --yt-spec-wordmark-text: " + text + " !important;",
          "  --yt-spec-icon-active-other: " + text + " !important;",
          "  --yt-spec-icon-inactive: " + textMuted + " !important;",
          "  --yt-spec-brand-icon-active: " + text + " !important;",
          "  --yt-spec-brand-icon-inactive: " + textMuted + " !important;",
          "  --yt-spec-additive-background: " + layerBg + " !important;",
          "  --yt-spec-10-percent-layer: " + borderCol + " !important;",
          "  --yt-spec-outline: " + borderCol + " !important;",
          "  --yt-spec-badge-chip-background: " + layerBg + " !important;",
          "  --yt-spec-inverted-background: " + invBg + " !important;",
          "  --yt-spec-text-primary-inverse: " + invText + " !important;",
          "  --ytd-searchbox-background: " + searchBg + " !important;",
          "  --ytd-searchbox-text-color: " + text + " !important;",
          "  --ytd-searchbox-legacy-border-color: " + borderCol + " !important;",
          "  --ytd-searchbox-legacy-button-color: " + surf + " !important;",
          "  --ytd-searchbox-legacy-button-icon-color: " + text + " !important;",
          "  background-color: " + canvas + " !important;",
          "  color: " + text + " !important;",
          "}",
          "#masthead-container.ytd-app, ytd-masthead, #background.ytd-masthead, #guide-content.ytd-app, ytd-mini-guide-renderer, ytd-mini-guide-entry-renderer, ytmusic-nav-bar, ytmusic-guide-renderer, ytmusic-player-bar {",
          "  background-color: " + chrome + " !important;",
          "  color: " + text + " !important;",
          "}",
          "ytd-masthead #logo-icon, ytd-masthead #logo-icon svg, ytd-masthead yt-icon, ytd-masthead #country-code, ytd-topbar-logo-renderer #logo-icon {",
          "  color: " + text + " !important;",
          "}",
          "yt-searchbox .ytSearchboxComponentInputBox, ytd-searchbox #container.ytd-searchbox {",
          "  background-color: " + searchBg + " !important;",
          "  border-color: " + borderCol + " !important;",
          "  color: " + text + " !important;",
          "}",
          "yt-searchbox input.ytSearchboxComponentInput, ytd-searchbox input#search {",
          "  color: " + text + " !important;",
          "}",
          "yt-searchbox .ytSearchboxComponentSearchButton, ytd-searchbox #search-icon-legacy {",
          "  background-color: " + surf + " !important;",
          "  border-color: " + borderCol + " !important;",
          "  color: " + text + " !important;",
          "}"
        ].join("\n"));
        if (isMusicHost) {
          parts.push("ytmusic-app-layout > #content, ytmusic-player-bar #progress-bar { --paper-slider-active-color: " + (accent || "#E11D48") + " !important; }");
        }
      }

      var fontName = safeFont(appearance.pageFontFamily);
      var rawScale = Number(appearance.pageFontScalePercent);
      var scalePct = Number.isFinite(rawScale) ? Math.min(130, Math.max(85, Math.round(rawScale))) : 100;
      if (fontName) {
        parts.push("html, body, ytd-app, ytmusic-app { font-family: \"" + fontName + "\", \"Inter\", \"Roboto\", \"Segoe UI\", sans-serif !important; }");
      }
      if (scalePct !== 100) {
        var rootPx = (10 * scalePct / 100).toFixed(2);
        parts.push("html { font-size: " + rootPx + "px !important; }");
      }

      var cols = Number(appearance.homeGridColumns);
      if (Number.isFinite(cols) && cols >= 3 && cols <= 6) {
        parts.push("ytd-rich-grid-renderer { --ytd-rich-grid-items-per-row: " + Math.round(cols) + " !important; }");
      }
      var thumbR = Number(appearance.thumbnailRadiusPx);
      if (Number.isFinite(thumbR) && thumbR >= 0 && thumbR <= 20) {
        var tr = Math.round(thumbR);
        parts.push("ytd-thumbnail a.ytd-thumbnail, ytd-thumbnail #thumbnail, yt-thumbnail-view-model, ytmusic-responsive-list-item-renderer img, ytmusic-two-row-item-renderer #img { border-radius: " + tr + "px !important; overflow: hidden !important; }");
      }
      var playerR = Number(appearance.playerRadiusPx);
      if (Number.isFinite(playerR) && playerR >= 0 && playerR <= 20) {
        var pr = Math.round(playerR);
        parts.push("#movie_player, ytd-player, #ytd-player { border-radius: " + pr + "px !important; overflow: hidden !important; }");
      }
      if (appearance.compactWatchLayout) {
        parts.push("ytd-watch-flexy #columns { max-width: 100% !important; padding-left: 8px !important; padding-right: 8px !important; } ytd-watch-metadata { margin-top: 6px !important; }");
      }

      var glassCss = core.buildLiquidGlassPageCss(appearance, isMusicHost);
      if (glassCss) parts.push(glassCss);
      void useCustom;
      void presetId;
      return parts.join("\n");
    };
  } catch (e) {}
})();"##;

const RUST_SCROLLBAR_AND_TIME_JS: &str = r##"(function(){
  try {
    if (!window.__YOUDECK_CORE__ || !window.__YOUDECK_CORE__.isYouTubeAppHostname(location.hostname)) return;
    var applySb = function(isLight, syncColors) {
      var root = document.head || document.documentElement;
      if (!root) return;
      var el = document.getElementById("youdeck-scrollbar-style");
      if (!el) {
        el = document.createElement("style");
        el.id = "youdeck-scrollbar-style";
        root.appendChild(el);
      }
      var effectiveLight = syncColors === false
        ? !(document.documentElement && document.documentElement.hasAttribute("dark"))
        : Boolean(isLight);
      var track = effectiveLight ? "rgba(15,23,42,0.03)" : "rgba(255,255,255,0.02)";
      var thumb = effectiveLight ? "rgba(15,23,42,0.26)" : "rgba(255,255,255,0.20)";
      var hover = effectiveLight ? "rgba(15,23,42,0.46)" : "rgba(255,255,255,0.38)";
      el.textContent = [
        "html, body, ytd-app, ytmusic-app, #guide-inner-content, #contentContainer {",
        "  scrollbar-width: auto !important;",
        "}",
        "::-webkit-scrollbar { width: 7px !important; height: 7px !important; }",
        "::-webkit-scrollbar-button { display: none !important; width: 0 !important; height: 0 !important; }",
        "::-webkit-scrollbar-track { background: " + track + " !important; }",
        "::-webkit-scrollbar-thumb { background: " + thumb + " !important; border-radius: 99px !important; }",
        "::-webkit-scrollbar-thumb:hover { background: " + hover + " !important; }",
        "::-webkit-scrollbar-corner { background: transparent !important; }"
      ].join("\n");
    };
    window.__YOUDECK_SYNC_SCROLLBAR__ = applySb;
    var readAndApply = function() {
      var ap = window.__YOUDECK_CONFIG__ && window.__YOUDECK_CONFIG__.appearance;
      applySb(Boolean(ap && ap.isLight), ap ? ap.syncPageColors !== false : true);
    };
    if (document.documentElement) readAndApply();
    document.addEventListener("DOMContentLoaded", readAndApply);

    // Alias filter bypass preview command name & ensure immediate style sync
    if (window.__YOUDECK_CMD__ && typeof window.__YOUDECK_CMD__.setFilterPreviewBypass === "function") {
      window.__YOUDECK_CMD__.setVideoFilterBypassPreview = function(bypass) {
        return window.__YOUDECK_CMD__.setFilterPreviewBypass(Boolean(bypass));
      };
    }

    // Dual-host video resolution enforcer (separate for YouTube vs YouTube Music)
    var isMusicHost = location.hostname === "music.youtube.com";
    var lastEnforcedSig = "";
    var lastLockedQuality = "";
    var retryTimer = null;
    var retryCount = 0;

    function getTargetQualityForHost() {
      var cfg = window.__YOUDECK_CONFIG__ || {};
      if (isMusicHost) {
        if (cfg.music && cfg.music.audioOnlyMode) return "__audio_only__";
        return (cfg.music && cfg.music.preferredVideoQuality) || "auto";
      }
      if (cfg.performance && cfg.performance.youtubeAudioOnlyMode) return "__audio_only__";
      return cfg.preferredQuality || "auto";
    }

    function getCurrentPlayerVideoKey(player) {
      try {
        if (player && typeof player.getVideoData === "function") {
          var vd = player.getVideoData();
          if (vd && vd.video_id) return String(vd.video_id);
        }
      } catch (e) {}
      try {
        var fromUrl = window.__YOUDECK_CORE__ && window.__YOUDECK_CORE__.extractVideoIdFromUrl(location.href);
        if (fromUrl) return String(fromUrl);
      } catch (e) {}
      var v = document.querySelector("#movie_player video.html5-main-video") || document.querySelector("video");
      return (v && v.currentSrc) ? String(v.currentSrc) : "";
    }

    function applyHostQualityNow(force) {
      try {
        var target = getTargetQualityForHost();
        if (target === "__audio_only__") return true;
        var player = document.getElementById("movie_player");
        if (!player) return false;
        var vidKey = getCurrentPlayerVideoKey(player);
        var sig = vidKey + "::" + target;
        if (!force && sig === lastEnforcedSig) return true;

        if (target === "auto") {
          if (force || (lastLockedQuality && lastLockedQuality !== "auto")) {
            try {
              if (typeof player.setPlaybackQualityRange === "function") {
                player.setPlaybackQualityRange("auto", "auto");
              }
              if (typeof player.setPlaybackQuality === "function") {
                player.setPlaybackQuality("auto");
              }
            } catch (e) {}
            lastLockedQuality = "auto";
          }
          lastEnforcedSig = sig;
          return true;
        }

        var levels = (typeof player.getAvailableQualityLevels === "function")
          ? player.getAvailableQualityLevels()
          : [];
        if (!Array.isArray(levels) || levels.length === 0) {
          return false;
        }
        var chosen = window.__YOUDECK_CORE__.pickPreferredQuality(levels, target);
        if (!chosen) return false;

        if (typeof player.setPlaybackQualityRange === "function") {
          player.setPlaybackQualityRange(chosen, chosen);
        }
        if (typeof player.setPlaybackQuality === "function") {
          player.setPlaybackQuality(chosen);
        }
        lastEnforcedSig = sig;
        lastLockedQuality = chosen;
        return true;
      } catch (e) {
        return false;
      }
    }

    function scheduleQualityEnforce(force) {
      if (retryTimer) {
        clearTimeout(retryTimer);
        retryTimer = null;
      }
      retryCount = 0;
      if (applyHostQualityNow(force)) return;
      var tick = function() {
        retryCount += 1;
        if (applyHostQualityNow(force) || retryCount >= 8) {
          retryTimer = null;
          return;
        }
        retryTimer = setTimeout(tick, 650);
      };
      retryTimer = setTimeout(tick, 450);
    }

    window.__YOUDECK_APPLY_QUALITY__ = function(force) {
      if (force) lastEnforcedSig = "";
      scheduleQualityEnforce(Boolean(force));
    };

    if (typeof window.__YOUDECK_APPLY_CONFIG__ === "function") {
      var origApplyCfg = window.__YOUDECK_APPLY_CONFIG__;
      window.__YOUDECK_APPLY_CONFIG__ = function(nextCfg) {
        if (nextCfg && typeof nextCfg === "object") {
          window.__YOUDECK_CONFIG__ = Object.assign({}, window.__YOUDECK_CONFIG__, nextCfg);
        }
        var res = origApplyCfg.apply(this, arguments);
        scheduleQualityEnforce(true);
        return res;
      };
    }

    ["loadedmetadata", "playing", "canplay"].forEach(function(evName) {
      document.addEventListener(evName, function(ev) {
        if (ev && ev.target && ev.target.tagName === "VIDEO") {
          scheduleQualityEnforce(false);
        }
      }, true);
    });
    window.addEventListener("yt-navigate-finish", function() {
      lastEnforcedSig = "";
      scheduleQualityEnforce(false);
    });

    var lastSentSec = -1;
    setInterval(function() {
      try {
        var player = document.getElementById("movie_player");
        if (player) {
          var target = getTargetQualityForHost();
          if (target !== "auto" && target !== "__audio_only__") {
            var vidKey = getCurrentPlayerVideoKey(player);
            if (vidKey && (vidKey + "::" + target) !== lastEnforcedSig) {
              applyHostQualityNow(false);
            }
          }
        }
        if (isMusicHost) return;
        var v = document.querySelector("video");
        if (!v || !isFinite(v.currentTime) || !isFinite(v.duration) || v.duration <= 0) return;
        var sec = Math.floor(v.currentTime);
        if (sec !== lastSentSec && (!v.paused || lastSentSec < 0)) {
          lastSentSec = sec;
          if (window.chrome && window.chrome.webview) {
            window.chrome.webview.postMessage({
              type: "videoTime",
              currentTime: v.currentTime,
              duration: v.duration,
              paused: v.paused
            });
          }
        }
      } catch (e) {}
    }, 500);
  } catch (e) {}
})();"##;

pub fn build_document_start_script(s: &AppSettings) -> String {
    let cfg_json = build_config_json(s);
    let mut out = String::with_capacity(
        YOUDECK_CORE_JS.len()
            + RUST_PAGE_PATCH_JS.len()
            + YOUDECK_INJECT_JS.len()
            + RUST_SCROLLBAR_AND_TIME_JS.len()
            + cfg_json.len()
            + 64,
    );
    out.push_str("window.__YOUDECK_CONFIG__ = ");
    out.push_str(&cfg_json);
    out.push_str(";\n");
    out.push_str(YOUDECK_CORE_JS);
    out.push('\n');
    out.push_str(RUST_PAGE_PATCH_JS);
    out.push('\n');
    out.push_str(YOUDECK_INJECT_JS);
    out.push('\n');
    out.push_str(RUST_SCROLLBAR_AND_TIME_JS);
    out.push('\n');
    out
}

#[derive(Debug, Clone)]
pub struct NormalizedUserAgent {
    pub user_agent: String,
    pub cdp_override_json: String,
}

impl NormalizedUserAgent {
    pub fn from_runtime_version(raw: &str) -> Self {
        let (major, full) = parse_version_tuple(raw);
        let user_agent = format!(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{major}.0.0.0 Safari/537.36 Edg/{major}.0.0.0"
        );
        let payload = json!({
            "userAgent": user_agent,
            "acceptLanguage": "id-ID,id;q=0.9,en-US;q=0.8,en;q=0.7",
            "platform": "Win32",
            "userAgentMetadata": {
                "brands": [
                    { "brand": "Chromium", "version": major },
                    { "brand": "Microsoft Edge", "version": major },
                    { "brand": "Not-A.Brand", "version": "99" }
                ],
                "fullVersionList": [
                    { "brand": "Chromium", "version": full },
                    { "brand": "Microsoft Edge", "version": full },
                    { "brand": "Not-A.Brand", "version": "99.0.0.0" }
                ],
                "fullVersion": full,
                "platform": "Windows",
                "platformVersion": "15.0.0",
                "architecture": "x86",
                "model": "",
                "mobile": false,
                "bitness": "64",
                "wow64": false
            }
        });
        Self {
            user_agent,
            cdp_override_json: payload.to_string(),
        }
    }
}

fn parse_version_tuple(raw: &str) -> (String, String) {
    let token = raw.split_whitespace().next().unwrap_or("");
    let parts: Vec<&str> = token.split('.').collect();
    if parts.len() == 4 && parts.iter().all(|p| !p.is_empty() && p.chars().all(|c| c.is_ascii_digit())) {
        return (
            parts[0].to_string(),
            format!("{}.{}.{}.{}", parts[0], parts[1], parts[2], parts[3]),
        );
    }
    ("134".to_string(), "134.0.0.0".to_string())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn build_config_json_contains_all_expected_v4_keys() {
        let s = AppSettings::default();
        let val: Value = serde_json::from_str(&build_config_json(&s)).expect("valid json");
        assert_eq!(val["codecMode"], "vp9");
        assert_eq!(val["appearance"]["presetId"], "liquid-obsidian");
        assert_eq!(val["appearance"]["glassStyle"], "light");
        assert_eq!(val["performance"]["liveChatMode"], "reduced");
        assert_eq!(val["audioEq"]["bandsDb"].as_array().unwrap().len(), 10);
        assert_eq!(val["preferredQuality"], "auto");
        assert_eq!(val["music"]["preferredVideoQuality"], "auto");
    }

    #[test]
    fn normalized_ua_strips_webview2_marker() {
        let ua = NormalizedUserAgent::from_runtime_version("135.0.3179.54");
        assert!(!ua.user_agent.contains("WebView"));
        assert!(ua.user_agent.contains("Chrome/135.0.0.0"));
        assert!(ua.user_agent.contains("Edg/135.0.0.0"));
        assert!(ua.cdp_override_json.contains("135.0.3179.54"));
    }
}
