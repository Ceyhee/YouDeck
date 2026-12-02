(function () {
  "use strict";

  const ICONS = {
    playBadge: `<svg viewBox="0 0 24 24" aria-hidden="true"><polygon points="8,5 19,12 8,19" fill="currentColor" stroke="none"/></svg>`,
    youtube: `<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="2.5" y="5" width="19" height="14" rx="3.5"/><polygon points="10,9 15.8,12 10,15" fill="currentColor" stroke="none"/></svg>`,
    back: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="15 18 9 12 15 6"/></svg>`,
    forward: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="9 18 15 12 9 6"/></svg>`,
    reload: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M21 12a9 9 0 1 1-2.64-6.36"/><polyline points="21 3 21 9 15 9"/></svg>`,
    home: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.5V20h14V9.5"/></svg>`,
    search: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="11" cy="11" r="7"/><line x1="20" y1="20" x2="16.65" y2="16.65"/></svg>`,
    pin: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 17v5"/><path d="M9 10.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16h14v-.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V6a1 1 0 0 1 1-1h1V3H7v2h1a1 1 0 0 1 1 1z"/></svg>`,
    mini: `<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="3" y="4" width="18" height="15" rx="2"/><rect x="12" y="11" width="7" height="6" rx="1" fill="currentColor" stroke="none"/></svg>`,
    zen: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="15 3 21 3 21 9"/><polyline points="9 21 3 21 3 15"/><line x1="21" y1="3" x2="14" y2="10"/><line x1="3" y1="21" x2="10" y2="14"/></svg>`,
    winMin: `<svg viewBox="0 0 12 12" aria-hidden="true"><line x1="2" y1="6" x2="10" y2="6"/></svg>`,
    winMax: `<svg viewBox="0 0 12 12" aria-hidden="true"><rect x="2.2" y="2.2" width="7.6" height="7.6" rx="0.8"/></svg>`,
    winRestore: `<svg viewBox="0 0 12 12" aria-hidden="true"><rect x="1.8" y="3.4" width="6.4" height="6.4" rx="0.7"/><path d="M3.8 3.4V2h6.2v6.2H8.2"/></svg>`,
    winClose: `<svg viewBox="0 0 12 12" aria-hidden="true"><line x1="2.5" y1="2.5" x2="9.5" y2="9.5"/><line x1="9.5" y1="2.5" x2="2.5" y2="9.5"/></svg>`,
    close: `<svg viewBox="0 0 24 24" aria-hidden="true"><line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/></svg>`,
    grip: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="9" cy="6" r="1.4" fill="currentColor" stroke="none"/><circle cx="15" cy="6" r="1.4" fill="currentColor" stroke="none"/><circle cx="9" cy="12" r="1.4" fill="currentColor" stroke="none"/><circle cx="15" cy="12" r="1.4" fill="currentColor" stroke="none"/><circle cx="9" cy="18" r="1.4" fill="currentColor" stroke="none"/><circle cx="15" cy="18" r="1.4" fill="currentColor" stroke="none"/></svg>`,
    chevLeft: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="15 18 9 12 15 6"/></svg>`,
    chevRight: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="9 18 15 12 9 6"/></svg>`,
    chevUp: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="18 15 12 9 6 15"/></svg>`,
    chevDown: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="6 9 12 15 18 9"/></svg>`,
    bolt: `<svg viewBox="0 0 24 24" aria-hidden="true"><polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"/></svg>`,
    sun: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="4"/><line x1="12" y1="2" x2="12" y2="5"/><line x1="12" y1="19" x2="12" y2="22"/><line x1="4.93" y1="4.93" x2="7.05" y2="7.05"/><line x1="16.95" y1="16.95" x2="19.07" y2="19.07"/><line x1="2" y1="12" x2="5" y2="12"/><line x1="19" y1="12" x2="22" y2="12"/><line x1="4.93" y1="19.07" x2="7.05" y2="16.95"/><line x1="16.95" y1="7.05" x2="19.07" y2="4.93"/></svg>`,
    shield: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/><polyline points="9 12 11 14 15 10"/></svg>`,
    sliders: `<svg viewBox="0 0 24 24" aria-hidden="true"><line x1="4" y1="6" x2="20" y2="6"/><circle cx="9" cy="6" r="2"/><line x1="4" y1="12" x2="20" y2="12"/><circle cx="15" cy="12" r="2"/><line x1="4" y1="18" x2="20" y2="18"/><circle cx="11" cy="18" r="2"/></svg>`,
    eq: `<svg viewBox="0 0 24 24" aria-hidden="true"><line x1="6" y1="4" x2="6" y2="20"/><rect x="4" y="12" width="4" height="3" rx="0.8" fill="currentColor" stroke="none"/><line x1="12" y1="4" x2="12" y2="20"/><rect x="10" y="7" width="4" height="3" rx="0.8" fill="currentColor" stroke="none"/><line x1="18" y1="4" x2="18" y2="20"/><rect x="16" y="14" width="4" height="3" rx="0.8" fill="currentColor" stroke="none"/></svg>`,
    music: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 18V5l12-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="18" cy="16" r="3"/></svg>`,
    bookmark: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M19 21l-7-5-7 5V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2z"/></svg>`,
    moon: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"/></svg>`,
    camera: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M23 19a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h4l2-3h6l2 3h4a2 2 0 0 1 2 2z"/><circle cx="12" cy="13" r="4"/></svg>`,
    palette: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 2a10 10 0 0 0 0 20h1.5a2.5 2.5 0 0 0 0-5H12a2 2 0 0 1 0-4h4a6 6 0 0 0 6-6c0-2.76-4.48-5-10-5z"/><circle cx="7.5" cy="10.5" r="1.2" fill="currentColor" stroke="none"/><circle cx="10.5" cy="7" r="1.2" fill="currentColor" stroke="none"/><circle cx="15" cy="7.5" r="1.2" fill="currentColor" stroke="none"/></svg>`,
    leaf: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M11 20A7 7 0 0 1 9.8 6.1C15.5 5 17 4.48 19 2c1 2 2 4.18 2 8 0 5.5-4.78 10-10 10z"/><path d="M2 21c0-3 1.85-5.36 5.08-6C9.5 14.52 12 13 13 12"/></svg>`,
    ram: `<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="5" y="5" width="14" height="14" rx="2"/><rect x="9" y="9" width="6" height="6"/><line x1="9" y1="2" x2="9" y2="5"/><line x1="15" y1="2" x2="15" y2="5"/><line x1="9" y1="19" x2="9" y2="22"/><line x1="15" y1="19" x2="15" y2="22"/><line x1="2" y1="9" x2="5" y2="9"/><line x1="2" y1="15" x2="5" y2="15"/><line x1="19" y1="9" x2="22" y2="9"/><line x1="19" y1="15" x2="22" y2="15"/></svg>`,
    settings: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09a1.65 1.65 0 0 0-1-1.51 1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09a1.65 1.65 0 0 0 1.51-1 1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33h.08a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82v.08a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>`,
    info: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="9"/><line x1="12" y1="16" x2="12" y2="12"/><circle cx="12" cy="8" r="0.9" fill="currentColor" stroke="none"/></svg>`,
    prev: `<svg viewBox="0 0 24 24" aria-hidden="true"><polygon points="19 20 9 12 19 4 19 20" fill="currentColor" stroke="none"/><line x1="5" y1="19" x2="5" y2="5"/></svg>`,
    next: `<svg viewBox="0 0 24 24" aria-hidden="true"><polygon points="5 4 15 12 5 20 5 4" fill="currentColor" stroke="none"/><line x1="19" y1="5" x2="19" y2="19"/></svg>`,
    play: `<svg viewBox="0 0 24 24" aria-hidden="true"><polygon points="6 4 20 12 6 20 6 4" fill="currentColor" stroke="none"/></svg>`,
    pause: `<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="6" y="4" width="4" height="16" rx="1" fill="currentColor" stroke="none"/><rect x="14" y="4" width="4" height="16" rx="1" fill="currentColor" stroke="none"/></svg>`,
    heart: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M20.84 4.61a5.5 5.5 0 0 0-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 0 0-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 0 0 0-7.78z"/></svg>`,
    shuffle: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="16 3 21 3 21 8"/><line x1="4" y1="20" x2="21" y2="3"/><polyline points="21 16 21 21 16 21"/><line x1="15" y1="15" x2="21" y2="21"/><line x1="4" y1="4" x2="9" y2="9"/></svg>`,
    repeat: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="17 1 21 5 17 9"/><path d="M3 11V9a4 4 0 0 1 4-4h14"/><polyline points="7 23 3 19 7 15"/><path d="M21 13v2a4 4 0 0 1-4 4H3"/></svg>`,
    trash: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/><path d="M10 11v6"/><path d="M14 11v6"/></svg>`,
    link: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/></svg>`,
    folder: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z"/></svg>`,
    ext: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/></svg>`,
    broom: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14 4l6 6"/><path d="M5 19l8-8"/><path d="M4 20l4-1 1-4-4 1-1 4z"/></svg>`,
    eye: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M1 12s4-7 11-7 11 7 11 7-4 7-11 7-11-7-11-7z"/><circle cx="12" cy="12" r="3"/></svg>`,
    eyeOff: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M17.94 17.94A10.94 10.94 0 0 1 12 19c-7 0-11-7-11-7a21.77 21.77 0 0 1 5.06-5.94"/><path d="M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 7 11 7a21.8 21.8 0 0 1-3.17 4.28"/><line x1="1" y1="1" x2="23" y2="23"/></svg>`,
    logout: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><polyline points="16 17 21 12 16 7"/><line x1="21" y1="12" x2="9" y2="12"/></svg>`,
    reset: `<svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="1 4 1 10 7 10"/><path d="M3.51 15a9 9 0 1 0 2.13-9.36L1 10"/></svg>`,
    download: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg>`
  };

  const state = {
    settings: null,
    presets: [],
    palette: null,
    bookmarks: [],
    extensionsLoaded: 0,
    uBlockLoaded: false,
    versions: { app: "4.0.0", webview2: "" },
    activeDrawer: null,
    activeSubTab: {
      youtube: "player",
      music: "settings"
    },
    paletteOpen: false,
    paletteIndex: 0,
    quickMenuOpen: false,
    lyrics: null,
    lyricsLoading: false,
    lastActiveLyricIdx: -1,
    updateResult: null,
    updateLoading: false,
    bookmarkFilter: "",
    filterBypassPreview: false,
    confirmLogout: false,
    confirmReset: false,
    lastTitlebarSig: "",
    lastThemeSig: "",
    lastRectSig: "",
    live: {
      adblockCount: 0,
      codecMode: "vp9",
      canGoBack: false,
      canGoForward: false,
      url: "",
      title: "YouDeck",
      mode: "youTube",
      isPlaying: false,
      isPaused: true,
      videoTime: 0,
      videoDuration: 0,
      abLoop: { a: null, b: null },
      eqActive: false,
      isMini: false,
      isZen: false,
      isFullscreen: false,
      isTopmost: false,
      isMaximized: false,
      sleepRemainingSec: 0,
      sleepOnVideoEnd: false,
      telemetry: { ramMb: 0, cpuPercent: 0, processCount: 0 },
      musicState: { isMusicHost: false }
    }
  };

  const DOCK_META = {
    youtube: { icon: "youtube", label: "YouTube", drawer: "youtube" },
    music: { icon: "music", label: "YT Music", drawer: "music" },
    eq: { icon: "eq", label: "Audio & EQ", drawer: "eq" },
    perf: { icon: "bolt", label: "Performa", drawer: "perf" },
    bookmarks: { icon: "bookmark", label: "Bookmark", drawer: "bookmarks" },
    appearance: { icon: "palette", label: "Tampilan", drawer: "appearance" },
    settings: { icon: "settings", label: "Sistem", drawer: "settings" }
  };

  const DRAWER_META = {
    youtube: { title: "Pengaturan YouTube", sub: "Resolusi video, pemutar, filter warna, adblock & konten khusus YouTube" },
    music: { title: "Pengaturan YouTube Music", sub: "Resolusi video MV, otomasi pemutaran & lirik sinkron khusus YT Music" },
    eq: { title: "Audio & EQ Global", sub: "Equalizer 10-band, Volume Boost & Sleep Timer untuk YouTube & YT Music" },
    perf: { title: "Performa & Livestream", sub: "Telemetri RAM/CPU, Ultra Eco, codec video & Live Chat Reducer" },
    bookmarks: { title: "Bookmark Timestamp", sub: "Simpan dan buka ulang video tepat di detik tertentu" },
    appearance: { title: "Tema & Tata Letak", sub: "12 tema, warna kustom, tipografi, grid YT & kustomisasi toolbar/dock" },
    settings: { title: "Sistem & Tentang", sub: "Tray, pemeliharaan akun, pembaruan, informasi aplikasi & pintasan" }
  };

  function resolveDrawerRoute(rawId) {
    const key = String(rawId || "").trim().toLowerCase();
    if (!key) return null;
    if (key.includes(":")) {
      const [hub, sub] = key.split(":");
      if (DRAWER_META[hub]) return { drawer: hub, subTab: sub || null };
    }
    switch (key) {
      case "youtube":
      case "player":
      case "player-tools":
        return { drawer: "youtube", subTab: "player" };
      case "filters":
      case "video-filters":
        return { drawer: "youtube", subTab: "filters" };
      case "adblock":
      case "content-adblock":
        return { drawer: "youtube", subTab: "adblock" };
      case "music":
        return { drawer: "music", subTab: "settings" };
      case "lyrics":
      case "music-lyrics":
        return { drawer: "music", subTab: "lyrics" };
      case "eq":
      case "music-studio":
      case "sleep":
      case "sleep-timer":
        return { drawer: "eq", subTab: null };
      case "perf":
      case "live-perf":
        return { drawer: "perf", subTab: null };
      case "bookmarks":
        return { drawer: "bookmarks", subTab: null };
      case "appearance":
      case "appearance-studio":
        return { drawer: "appearance", subTab: null };
      case "settings":
      case "about":
        return { drawer: "settings", subTab: null };
      default:
        return DRAWER_META[key] ? { drawer: key, subTab: null } : null;
    }
  }

  function resetFilterBypassPreview() {
    if (state.filterBypassPreview) {
      state.filterBypassPreview = false;
      post({ type: "player_cmd", fnName: "setFilterPreviewBypass", args: [false] });
    }
  }

  const EQ_FREQS = ["32", "64", "125", "250", "500", "1k", "2k", "4k", "8k", "16k"];
  const FONT_CHOICES = ["Inter", "Segoe UI", "Segoe UI Variable Text", "Roboto", "Arial", "Consolas"];

  const TOOLBAR_TOGGLES = [
    ["showNavButtons", "Tombol Navigasi (Kembali/Maju/Muat Ulang)"],
    ["showModeSwitcher", "Pengalih YouTube / YT Music"],
    ["showSearchPill", "Kolom Pencarian & URL"],
    ["showWindowTitle", "Nama Aplikasi YouDeck"],
    ["showAdblockPill", "Pill Status Adblock"],
    ["showCodecPill", "Pill Status Codec"],
    ["showPerfPill", "Pill Status RAM / CPU"],
    ["showEqPill", "Pill Status Studio EQ"],
    ["showMiniPlayerButton", "Tombol Mini Player"],
    ["showZenButton", "Tombol Mode Zen"]
  ];

  function post(obj) {
    try {
      if (window.chrome && window.chrome.webview) {
        window.chrome.webview.postMessage(obj);
      }
    } catch (_) {}
  }

  function escapeHtml(s) {
    return String(s == null ? "" : s)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function hexToRgba(hex, alpha) {
    const h = String(hex || "#0C0C0D").replace("#", "").trim();
    if (h.length !== 6) return `rgba(12, 12, 13, ${alpha})`;
    const r = parseInt(h.slice(0, 2), 16);
    const g = parseInt(h.slice(2, 4), 16);
    const b = parseInt(h.slice(4, 6), 16);
    return `rgba(${Number.isNaN(r) ? 12 : r}, ${Number.isNaN(g) ? 12 : g}, ${Number.isNaN(b) ? 13 : b}, ${alpha})`;
  }

  function formatSec(sec) {
    const s = Math.max(0, Math.floor(Number(sec) || 0));
    const h = Math.floor(s / 3600);
    const m = Math.floor((s % 3600) / 60);
    const r = s % 60;
    if (h > 0) return `${h}:${String(m).padStart(2, "0")}:${String(r).padStart(2, "0")}`;
    return `${String(m).padStart(2, "0")}:${String(r).padStart(2, "0")}`;
  }

  function buildNestedPatch(path, val) {
    const parts = path.split(".").filter(Boolean);
    if (!parts.length) return {};
    const root = {};
    let cur = root;
    for (let i = 0; i < parts.length - 1; i++) {
      cur[parts[i]] = {};
      cur = cur[parts[i]];
    }
    cur[parts[parts.length - 1]] = val;
    return root;
  }

  const debouncers = new Map();
  function debounceCall(key, ms, fn) {
    if (debouncers.has(key)) clearTimeout(debouncers.get(key));
    debouncers.set(
      key,
      setTimeout(() => {
        debouncers.delete(key);
        fn();
      }, ms)
    );
  }

  function applyThemeCssVars(force) {
    if (!state.palette || !state.settings) return;
    const pal = state.palette;
    const ap = state.settings.appearance;
    const sig = JSON.stringify({
      pal,
      glass: ap.glassStyle,
      tbPos: ap.titleBarPosition,
      tbDen: ap.titleBarDensity,
      rail: ap.railPosition,
      railExp: ap.railExpanded,
      dockStyle: ap.dockStyle,
      dockCompact: ap.dockCompact,
      drawerSide: ap.drawerSide,
      drawerW: ap.drawerWidth,
      font: ap.uiFontFamily,
      scale: ap.uiFontScalePercent,
      zen: state.live.isZen,
      mini: state.live.isMini
    });
    if (!force && sig === state.lastThemeSig) return;
    state.lastThemeSig = sig;

    const r = document.documentElement.style;
    r.setProperty("--accent", pal.accentHex);
    r.setProperty("--accent-soft", hexToRgba(pal.accentHex, pal.isLight ? 0.14 : 0.17));
    r.setProperty("--accent-ring", hexToRgba(pal.accentHex, 0.42));
    r.setProperty("--chrome", pal.chromeHex);
    r.setProperty("--canvas", pal.canvasHex);
    r.setProperty("--drawer", pal.drawerHex);
    r.setProperty("--surface", pal.surfaceHex);
    r.setProperty("--text", pal.textHex);
    r.setProperty("--text-muted", pal.isLight ? "#475569" : "#94A3B8");
    r.setProperty("--border-subtle", pal.isLight ? "rgba(15, 23, 42, 0.10)" : "rgba(255, 255, 255, 0.08)");
    r.setProperty("--border-highlight", pal.isLight ? "rgba(15, 23, 42, 0.20)" : "rgba(255, 255, 255, 0.16)");
    const alpha = ap.glassStyle === "liquidLight" ? 0.92 : 0.84;
    r.setProperty("--glass-bg", hexToRgba(pal.chromeHex, alpha));
    r.setProperty("--glass-elevated", hexToRgba(pal.drawerHex, 0.96));
    r.setProperty("--ui-scale", String((ap.uiFontScalePercent || 100) / 100));
    const fontFam = (ap.uiFontFamily || "Inter").replace(/["\\]/g, "");
    r.setProperty(
      "--ui-font",
      `"${fontFam}", "Inter", "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif`
    );
    r.setProperty("--drawer-width", `${ap.drawerWidth || 376}px`);

    const shell = document.getElementById("app-shell");
    shell.classList.toggle("is-light", Boolean(pal.isLight));
    shell.classList.toggle("glass-off", ap.glassStyle === "off");
    shell.classList.toggle("glass-light", ap.glassStyle === "liquidLight");
    shell.classList.toggle("titlebar-bottom", ap.titleBarPosition === "bottom");
    shell.classList.toggle("titlebar-slim", ap.titleBarDensity === "slim");
    shell.classList.toggle("titlebar-spacious", ap.titleBarDensity === "spacious");
    shell.classList.toggle("is-zen", Boolean(state.live.isZen));
    shell.classList.toggle("is-mini", Boolean(state.live.isMini));

    const ws = document.getElementById("workspace");
    ws.className = "";
    ws.classList.add(`rail-${ap.railPosition || "left"}`);
    if (ap.railExpanded) ws.classList.add("rail-expanded");

    const dockShell = document.getElementById("dock-shell");
    dockShell.className = "";
    dockShell.classList.add(ap.dockStyle === "classicEdgeRail" ? "classic" : "floating");
    if (ap.dockCompact) dockShell.classList.add("compact");

    const stageRow = document.getElementById("stage-row");
    stageRow.classList.toggle("drawer-left", ap.drawerSide === "left");
  }

  function renderTitlebarStructure(force) {
    if (!state.settings) return;
    const ap = state.settings.appearance;
    const tb = ap.toolbar || {};
    const sig = JSON.stringify({
      wc: ap.windowControls,
      sp: ap.showStatusPills,
      nav: tb.showNavButtons,
      mode: tb.showModeSwitcher,
      srch: tb.showSearchPill,
      wt: tb.showWindowTitle,
      ad: tb.showAdblockPill,
      cd: tb.showCodecPill,
      pf: tb.showPerfPill,
      eq: tb.showEqPill,
      mini: tb.showMiniPlayerButton,
      zen: tb.showZenButton
    });
    if (!force && sig === state.lastTitlebarSig) {
      updateTitlebarLiveState();
      return;
    }
    state.lastTitlebarSig = sig;

    const isMac = ap.windowControls === "macOs";
    const left = document.getElementById("tb-left");
    const nav = document.getElementById("tb-nav");
    const mode = document.getElementById("tb-mode");
    const status = document.getElementById("tb-status");
    const right = document.getElementById("tb-right");

    const winControlsHtml = isMac
      ? `<div class="window-controls mac">
          <button class="mac-dot close" type="button" data-win="close" title="Tutup" aria-label="Tutup jendela"></button>
          <button class="mac-dot min" type="button" data-win="min" title="Perkecil" aria-label="Perkecil jendela"></button>
          <button class="mac-dot max" type="button" data-win="max" title="Perbesar / Pulihkan" aria-label="Perbesar atau pulihkan jendela"></button>
         </div>`
      : `<div class="window-controls windows">
          <button class="win-cap-btn" type="button" data-win="min" title="Perkecil" aria-label="Perkecil jendela">${ICONS.winMin}</button>
          <button class="win-cap-btn" type="button" data-win="max" id="win-max-btn" title="Perbesar / Pulihkan" aria-label="Perbesar atau pulihkan jendela">${ICONS.winMax}</button>
          <button class="win-cap-btn close" type="button" data-win="close" title="Tutup" aria-label="Tutup jendela">${ICONS.winClose}</button>
         </div>`;

    const brandHtml = `<div class="brand-mark">
      <span class="brand-badge">${ICONS.playBadge}</span>
      ${tb.showWindowTitle === true ? `<span class="brand-text">YouDeck</span>` : ""}
    </div>`;

    left.innerHTML = isMac ? `${winControlsHtml}${brandHtml}` : brandHtml;

    nav.innerHTML = tb.showNavButtons !== false
      ? `<button class="icon-btn nav-back" type="button" id="btn-back" title="Kembali (Alt+Kiri)" aria-label="Kembali">${ICONS.back}</button>
         <button class="icon-btn nav-fwd" type="button" id="btn-fwd" title="Maju (Alt+Kanan)" aria-label="Maju">${ICONS.forward}</button>
         <button class="icon-btn nav-reload" type="button" id="btn-reload" title="Muat Ulang (Ctrl+R)" aria-label="Muat ulang halaman">${ICONS.reload}</button>
         <button class="icon-btn nav-home" type="button" id="btn-home" title="Beranda" aria-label="Ke beranda">${ICONS.home}</button>`
      : "";

    mode.innerHTML = tb.showModeSwitcher !== false
      ? `<div class="mode-pill" role="tablist" aria-label="Mode Aplikasi">
          <button class="mode-tab" type="button" role="tab" id="tab-yt" data-mode="youTube">YouTube</button>
          <button class="mode-tab" type="button" role="tab" id="tab-ytm" data-mode="youTubeMusic">YT Music</button>
         </div>`
      : "";

    const searchBox = document.getElementById("tb-search");
    const compactBtn = document.getElementById("btn-search-compact");
    const showSearch = tb.showSearchPill !== false;
    searchBox.classList.toggle("is-hidden", !showSearch);
    compactBtn.classList.toggle("is-hidden", !showSearch);

    const pills = [];
    if (ap.showStatusPills === true) {
      if (tb.showAdblockPill === true) {
        pills.push(`<button class="stat-pill stat-badge-adblock" type="button" id="stat-adblock-pill" data-open-drawer="youtube:adblock" title="Status Adblock">
          <span class="stat-dot"></span><span id="stat-adblock-txt">Adblock</span>
        </button>`);
      }
      if (tb.showCodecPill === true) {
        pills.push(`<button class="stat-pill stat-badge-codec" type="button" id="stat-codec-pill" data-open-drawer="perf" title="Codec Video Aktif">
          <span id="stat-codec-txt">VP9</span>
        </button>`);
      }
      if (tb.showPerfPill === true) {
        pills.push(`<button class="stat-pill stat-badge-perf" type="button" id="stat-perf-pill" data-open-drawer="perf" title="Telemetri RAM & CPU">
          <span id="stat-perf-txt">0 MB</span>
        </button>`);
      }
      if (tb.showEqPill === true) {
        pills.push(`<button class="stat-pill stat-badge-eq" type="button" id="stat-eq-pill" data-open-drawer="eq" title="Audio & EQ Global">
          ${ICONS.eq}<span>EQ</span>
        </button>`);
      }
    }
    pills.push(`<button class="stat-pill active is-hidden" type="button" id="stat-sleep-pill" data-open-drawer="eq" title="Sleep Timer Aktif">
      ${ICONS.moon}<span id="stat-sleep-txt"></span>
    </button>`);
    status.innerHTML = pills.join("");

    const actionBtns = [];
    actionBtns.push(`<button class="icon-btn" type="button" id="btn-topmost" title="Selalu di Atas" aria-label="Selalu di atas">${ICONS.pin}</button>`);
    if (tb.showMiniPlayerButton !== false) {
      actionBtns.push(`<button class="icon-btn" type="button" id="btn-mini" title="Mini Player (Ctrl+Shift+M)" aria-label="Toggle Mini Player">${ICONS.mini}</button>`);
    }
    if (tb.showZenButton !== false) {
      actionBtns.push(`<button class="icon-btn" type="button" id="btn-zen" title="Mode Zen (Ctrl+Shift+T)" aria-label="Toggle Mode Zen">${ICONS.zen}</button>`);
    }

    right.innerHTML = isMac ? actionBtns.join("") : `${actionBtns.join("")}${winControlsHtml}`;

    document.querySelectorAll("[data-win]").forEach((btn) => {
      btn.addEventListener("click", (e) => {
        e.stopPropagation();
        const a = btn.dataset.win;
        if (a === "min") post({ type: "win_minimize" });
        else if (a === "max") post({ type: "win_maximize_toggle" });
        else if (a === "close") post({ type: "win_close" });
      });
    });

    const bBack = document.getElementById("btn-back");
    const bFwd = document.getElementById("btn-fwd");
    const bReload = document.getElementById("btn-reload");
    const bHome = document.getElementById("btn-home");
    if (bBack) bBack.addEventListener("click", () => post({ type: "nav_back" }));
    if (bFwd) bFwd.addEventListener("click", () => post({ type: "nav_forward" }));
    if (bReload) bReload.addEventListener("click", () => post({ type: "nav_reload" }));
    if (bHome) bHome.addEventListener("click", () => post({ type: "nav_home" }));

    document.querySelectorAll("[data-mode]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const target = btn.dataset.mode;
        if (!target || target === state.live.mode) return;
        post({ type: "switch_mode", mode: target });
      });
    });
    document.querySelectorAll("[data-open-drawer]").forEach((btn) => {
      btn.addEventListener("click", () => toggleDrawer(btn.dataset.openDrawer));
    });

    const topBtn = document.getElementById("btn-topmost");
    const miniBtn = document.getElementById("btn-mini");
    const zenBtn = document.getElementById("btn-zen");
    if (topBtn) topBtn.addEventListener("click", () => post({ type: "toggle_always_on_top" }));
    if (miniBtn) miniBtn.addEventListener("click", () => post({ type: "toggle_mini_player" }));
    if (zenBtn) zenBtn.addEventListener("click", () => post({ type: "toggle_zen" }));

    updateTitlebarLiveState();
  }

  function updateTitlebarLiveState() {
    if (!state.settings) return;
    const lv = state.live;
    const bBack = document.getElementById("btn-back");
    const bFwd = document.getElementById("btn-fwd");
    if (bBack) bBack.disabled = !lv.canGoBack;
    if (bFwd) bFwd.disabled = !lv.canGoForward;

    const tabYt = document.getElementById("tab-yt");
    const tabYtm = document.getElementById("tab-ytm");
    if (tabYt) {
      tabYt.classList.toggle("active", lv.mode === "youTube");
      tabYt.setAttribute("aria-selected", String(lv.mode === "youTube"));
    }
    if (tabYtm) {
      tabYtm.classList.toggle("active", lv.mode === "youTubeMusic");
      tabYtm.setAttribute("aria-selected", String(lv.mode === "youTubeMusic"));
    }
    const searchInp = document.getElementById("search-input");
    if (searchInp) {
      searchInp.placeholder = lv.mode === "youTubeMusic"
        ? "Cari lagu, artis, atau album YT Music..."
        : "Cari YouTube atau masukkan URL...";
    }

    const adPill = document.getElementById("stat-adblock-pill");
    const adTxt = document.getElementById("stat-adblock-txt");
    if (adPill) adPill.classList.toggle("active", Boolean(state.settings.adblockEnabled));
    if (adTxt) adTxt.textContent = lv.adblockCount > 0 ? `Adblock ${lv.adblockCount}` : "Adblock";

    const codecTxt = document.getElementById("stat-codec-txt");
    if (codecTxt) codecTxt.textContent = String(lv.codecMode || "vp9").toUpperCase();

    const perfTxt = document.getElementById("stat-perf-txt");
    if (perfTxt) {
      const ram = Math.round(lv.telemetry?.ramMb || 0);
      const cpu = Math.round(lv.telemetry?.cpuPercent || 0);
      perfTxt.textContent = `${ram} MB · ${cpu}%`;
    }

    const eqPill = document.getElementById("stat-eq-pill");
    if (eqPill) eqPill.classList.toggle("active", Boolean(lv.eqActive));

    const sleepPill = document.getElementById("stat-sleep-pill");
    const sleepTxt = document.getElementById("stat-sleep-txt");
    const sleepOn = lv.sleepRemainingSec > 0 || lv.sleepOnVideoEnd;
    if (sleepPill) sleepPill.classList.toggle("is-hidden", !sleepOn);
    if (sleepTxt && sleepOn) {
      sleepTxt.textContent = lv.sleepOnVideoEnd ? "Akhir video" : formatSec(lv.sleepRemainingSec);
    }

    const topBtn = document.getElementById("btn-topmost");
    const miniBtn = document.getElementById("btn-mini");
    const zenBtn = document.getElementById("btn-zen");
    if (topBtn) topBtn.classList.toggle("active", Boolean(lv.isTopmost));
    if (miniBtn) miniBtn.classList.toggle("active", Boolean(lv.isMini));
    if (zenBtn) zenBtn.classList.toggle("active", Boolean(lv.isZen));

    const maxBtn = document.getElementById("win-max-btn");
    if (maxBtn) maxBtn.innerHTML = lv.isMaximized ? ICONS.winRestore : ICONS.winMax;

    const miniTitle = document.getElementById("mini-title-text");
    if (miniTitle) miniTitle.textContent = lv.title || "YouDeck";
  }

  function renderDock() {
    if (!state.settings) return;
    const ap = state.settings.appearance;
    const tb = ap.toolbar || {};
    const pill = document.getElementById("dock-pill");
    const order = tb.dockOrder || Object.keys(DOCK_META);
    const hidden = new Set(tb.hiddenDockItems || []);
    const isVert = ap.railPosition === "left" || ap.railPosition === "right";
    const isRight = ap.railPosition === "right";

    const parts = [];
    parts.push(`<button class="dock-grip" type="button" id="dock-grip-btn" title="Atur posisi & gaya Dock" aria-label="Menu cepat posisi Dock">${ICONS.grip}</button>`);
    if (isVert) {
      const chev = isRight
        ? (ap.railExpanded ? ICONS.chevRight : ICONS.chevLeft)
        : (ap.railExpanded ? ICONS.chevLeft : ICONS.chevRight);
      parts.push(`<button class="dock-grip" type="button" id="dock-expand-btn" title="${ap.railExpanded ? "Ringkas Rail" : "Perluas Label Rail"}" aria-label="${ap.railExpanded ? "Ringkas rail" : "Perluas label rail"}">${chev}</button>`);
    }
    parts.push(`<span class="dock-sep"></span>`);

    for (const id of order) {
      if (hidden.has(id)) continue;
      const meta = DOCK_META[id];
      if (!meta) continue;
      const active = Boolean(meta.drawer && state.activeDrawer === meta.drawer);
      const hasDot =
        (id === "eq" && (Boolean(state.live.eqActive) || state.live.sleepRemainingSec > 0 || state.live.sleepOnVideoEnd)) ||
        (id === "perf" && Boolean(state.settings.performance?.ultraEcoMode));
      parts.push(`<button class="dock-btn ${active ? "active" : ""}" type="button" data-dock-id="${id}" title="${escapeHtml(meta.label)}" aria-label="${escapeHtml(meta.label)}">
        ${ICONS[meta.icon] || ICONS.info}
        <span class="dock-label">${escapeHtml(meta.label)}</span>
        ${hasDot ? `<span class="dock-dot" aria-hidden="true"></span>` : ""}
      </button>`);
    }
    pill.innerHTML = parts.join("");

    const grip = document.getElementById("dock-grip-btn");
    if (grip) {
      grip.addEventListener("click", (e) => {
        e.stopPropagation();
        state.quickMenuOpen = !state.quickMenuOpen;
        syncQuickMenu();
      });
    }
    const exp = document.getElementById("dock-expand-btn");
    if (exp) {
      exp.addEventListener("click", () => {
        post({ type: "update_settings", patch: { appearance: { railExpanded: !ap.railExpanded } } });
      });
    }
    pill.querySelectorAll("[data-dock-id]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const id = btn.dataset.dockId;
        const meta = DOCK_META[id];
        if (!meta) return;
        if (meta.drawer) {
          toggleDrawer(meta.drawer);
        } else if (meta.action === "toggle_eco") {
          const cur = Boolean(state.settings.performance?.ultraEcoMode);
          post({ type: "update_settings", patch: { performance: { ultraEcoMode: !cur } } });
        } else if (meta.action) {
          post({ type: meta.action });
        }
      });
    });
    syncQuickMenu();
  }

  function syncQuickMenu() {
    const qm = document.getElementById("dock-quick-menu");
    if (!qm || !state.settings) return;
    qm.classList.toggle("open", state.quickMenuOpen);
    const ap = state.settings.appearance;
    qm.querySelectorAll("[data-dock-pos]").forEach((btn) => {
      btn.classList.toggle("active", btn.dataset.dockPos === ap.railPosition);
    });
    const cmp = document.getElementById("dock-compact-toggle");
    if (cmp) cmp.classList.toggle("active", Boolean(ap.dockCompact));
    scheduleRectNotify();
  }

  function initStaticIcons() {
    const map = [
      ["drawer-close", ICONS.close],
      ["music-art-fallback", ICONS.music],
      ["music-prev-btn", ICONS.prev],
      ["music-play-btn", ICONS.play],
      ["music-next-btn", ICONS.next],
      ["music-like-btn", ICONS.heart],
      ["music-shuffle-btn", ICONS.shuffle],
      ["music-repeat-btn", ICONS.repeat]
    ];
    for (const [id, svg] of map) {
      const el = document.getElementById(id);
      if (el) el.innerHTML = svg;
    }
    const lrcBtn = document.getElementById("music-lyrics-btn");
    if (lrcBtn) lrcBtn.innerHTML = `${ICONS.music}<span>Lirik</span>`;
  }

  function renderMusicBar() {
    const bar = document.getElementById("music-bar");
    const ms = state.live.musicState || {};
    const showSetting = state.settings?.music?.showMusicDockBar !== false;
    const visible = showSetting && state.live.mode === "youTubeMusic" && !state.live.isMini && !state.live.isZen;
    bar.classList.toggle("visible", visible);

    if (!visible) {
      scheduleRectNotify();
      return;
    }

    document.getElementById("music-title").textContent = ms.title || state.live.title || "YouTube Music";
    document.getElementById("music-artist").textContent = ms.artist || "Siap diputar";
    const art = document.getElementById("music-art");
    const fallback = document.getElementById("music-art-fallback");
    const coverSrc = ms.coverUrl || ms.thumbnail || "";
    if (coverSrc) {
      if (art.getAttribute("src") !== coverSrc) art.src = coverSrc;
      art.classList.add("loaded");
      if (fallback) fallback.style.display = "none";
    } else {
      art.removeAttribute("src");
      art.classList.remove("loaded");
      if (fallback) fallback.style.display = "inline-flex";
    }

    const isPlaying = typeof ms.paused === "boolean" ? !ms.paused : Boolean(state.live.isPlaying);
    const playBtn = document.getElementById("music-play-btn");
    if (playBtn) playBtn.innerHTML = isPlaying ? ICONS.pause : ICONS.play;
    const likeBtn = document.getElementById("music-like-btn");
    if (likeBtn) likeBtn.classList.toggle("active", Boolean(ms.liked));
    const shufBtn = document.getElementById("music-shuffle-btn");
    if (shufBtn) shufBtn.classList.toggle("active", Boolean(ms.shuffled));
    const repBtn = document.getElementById("music-repeat-btn");
    if (repBtn) repBtn.classList.toggle("active", Boolean(ms.repeatMode && ms.repeatMode !== "none"));
    scheduleRectNotify();
  }

  function openDrawerRoute(rawId, forceOpen) {
    state.confirmLogout = false;
    state.confirmReset = false;
    const route = resolveDrawerRoute(rawId);
    if (!route) {
      resetFilterBypassPreview();
      state.activeDrawer = null;
      renderDrawer();
      renderDock();
      scheduleRectNotify();
      return;
    }
    const sameDrawer = state.activeDrawer === route.drawer;
    const sameSub = !route.subTab || state.activeSubTab[route.drawer] === route.subTab;
    if (!forceOpen && sameDrawer && sameSub) {
      resetFilterBypassPreview();
      state.activeDrawer = null;
    } else {
      if (state.activeDrawer === "youtube" && (route.drawer !== "youtube" || (route.subTab && route.subTab !== "filters"))) {
        resetFilterBypassPreview();
      }
      state.activeDrawer = route.drawer;
      if (route.subTab) {
        state.activeSubTab[route.drawer] = route.subTab;
      }
    }
    renderDrawer();
    renderDock();
    scheduleRectNotify();
  }

  function toggleDrawer(id) {
    openDrawerRoute(id, false);
  }

  function switchRow(title, desc, bindPath, checked) {
    return `<div class="row-between">
      <div class="row-label">
        <div class="row-title">${escapeHtml(title)}</div>
        ${desc ? `<div class="row-desc">${escapeHtml(desc)}</div>` : ""}
      </div>
      <label class="switch">
        <input type="checkbox" data-bind="${bindPath}" aria-label="${escapeHtml(title)}" ${checked ? "checked" : ""} />
        <span class="switch-track"></span>
      </label>
    </div>`;
  }

  function sliderRow(label, bindPath, val, min, max, step, suffix, liveMode) {
    const disp = step < 1 ? Number(val).toFixed(2) : Math.round(Number(val));
    return `<div class="slider-row">
      <div class="slider-top">
        <span>${escapeHtml(label)}</span>
        <span class="val" data-val-for="${bindPath}">${disp}${suffix || ""}</span>
      </div>
      <input type="range" data-slider="${bindPath}" data-suffix="${suffix || ""}" data-live="${liveMode ? "1" : "0"}" aria-label="${escapeHtml(label)}" min="${min}" max="${max}" step="${step}" value="${val}" />
    </div>`;
  }

  function parseLrcText(raw) {
    if (!raw || typeof raw !== "string") return [];
    const out = [];
    const tagRe = /\[(\d{1,2}):(\d{2})(?:\.(\d{1,3}))?\]/g;
    for (const line of raw.split(/\r?\n/)) {
      const trimmed = line.trim();
      if (!trimmed) continue;
      tagRe.lastIndex = 0;
      const times = [];
      let m;
      while ((m = tagRe.exec(trimmed)) !== null) {
        const min = parseInt(m[1], 10);
        const sec = parseInt(m[2], 10);
        const fracRaw = m[3] || "0";
        const frac = parseInt(fracRaw.padEnd(3, "0").slice(0, 3), 10) / 1000;
        times.push(min * 60 + sec + frac);
      }
      const text = trimmed.replace(tagRe, "").trim();
      if (!text) continue;
      if (times.length > 0) {
        for (const t of times) out.push({ time: t, text });
      } else {
        out.push({ time: null, text });
      }
    }
    if (out.some((x) => x.time !== null)) {
      out.sort((a, b) => (a.time ?? 1e9) - (b.time ?? 1e9));
    }
    return out;
  }

  function renderBookmarksListOnly() {
    const host = document.getElementById("bm-list-host");
    if (!host) return;
    const q = state.bookmarkFilter.trim().toLowerCase();
    const list = (state.bookmarks || []).filter((b) => {
      if (!q) return true;
      const hay = `${b.title || ""} ${b.channel || ""} ${b.videoId || ""}`.toLowerCase();
      return hay.includes(q);
    });
    if (!list.length) {
      host.innerHTML = `<div class="row-desc">${q ? "Tidak ada bookmark yang cocok." : "Belum ada bookmark tersimpan."}</div>`;
    } else {
      host.innerHTML = list
        .map((b) => {
          const isMusic = String(b.note || "").includes("music.youtube.com");
          return `<div class="list-item">
            <div class="list-item-main" data-bm-open="${escapeHtml(b.id)}" role="button" tabindex="0">
              <div class="list-item-title">${escapeHtml(b.title || "Video YouTube")}</div>
              <div class="list-item-sub">${escapeHtml(b.channel || (isMusic ? "YT Music" : "YouTube"))} · ${formatSec(b.timestampSeconds)}${isMusic ? " · YT Music" : ""}</div>
            </div>
            <button class="icon-btn" type="button" data-bm-del="${escapeHtml(b.id)}" title="Hapus" aria-label="Hapus bookmark">${ICONS.trash}</button>
          </div>`;
        })
        .join("");
    }
    host.querySelectorAll("[data-bm-open]").forEach((el) => {
      const openFn = () => post({ type: "bookmark_open", id: el.dataset.bmOpen });
      el.addEventListener("click", openFn);
      el.addEventListener("keydown", (ev) => {
        if (ev.key === "Enter" || ev.key === " ") {
          ev.preventDefault();
          openFn();
        }
      });
    });
    host.querySelectorAll("[data-bm-del]").forEach((btn) => {
      btn.addEventListener("click", (e) => {
        e.stopPropagation();
        post({ type: "bookmark_delete", id: btn.dataset.bmDel });
      });
    });
  }

  function renderDrawer() {
    const panel = document.getElementById("drawer-panel");
    if (!state.activeDrawer || !state.settings) {
      panel.classList.remove("open");
      return;
    }
    panel.classList.add("open");
    const meta = DRAWER_META[state.activeDrawer] || { title: "Panel", sub: "" };
    document.getElementById("drawer-title").textContent = meta.title;
    document.getElementById("drawer-sub").textContent = meta.sub;

    const body = document.getElementById("drawer-body");
    const prevScroll = body.scrollTop;
    const s = state.settings;
    const lv = state.live;

    if (state.activeDrawer === "youtube") {
      const sub = state.activeSubTab.youtube || "player";
      const tabsHtml = `
        <span class="scope-badge">Khusus YouTube</span>
        <div class="drawer-tabs" role="tablist" aria-label="Sub-panel YouTube">
          <button class="drawer-tab ${sub === "player" ? "active" : ""}" type="button" role="tab" aria-selected="${sub === "player"}" data-subtab="youtube:player">Pemutar</button>
          <button class="drawer-tab ${sub === "filters" ? "active" : ""}" type="button" role="tab" aria-selected="${sub === "filters"}" data-subtab="youtube:filters">Filter Video</button>
          <button class="drawer-tab ${sub === "adblock" ? "active" : ""}" type="button" role="tab" aria-selected="${sub === "adblock"}" data-subtab="youtube:adblock">Konten & Adblock</button>
        </div>
      `;
      if (sub === "player") {
        const ytQualities = [
          ["auto", "Otomatis (Default YouTube)"],
          ["hd2160", "2160p (4K UHD)"],
          ["hd1440", "1440p (2K QHD)"],
          ["hd1080", "1080p (Full HD)"],
          ["hd720", "720p (HD)"],
          ["large", "480p (SD)"],
          ["medium", "360p"],
          ["small", "240p"],
          ["tiny", "144p (Hemat Kuota)"]
        ];
        const abText = lv.abLoop && (lv.abLoop.a != null || lv.abLoop.b != null)
          ? `A: ${lv.abLoop.a != null ? formatSec(lv.abLoop.a) : "--:--"} · B: ${lv.abLoop.b != null ? formatSec(lv.abLoop.b) : "--:--"}`
          : "Belum disetel";
        body.innerHTML = `
          ${tabsHtml}
          <div class="drawer-section">
            <div class="section-title">Resolusi & Kecepatan Video YouTube</div>
            <div class="row-label">
              <div class="row-title">Resolusi Default YouTube</div>
              <div class="row-desc">Langsung diterapkan pada pemutar video YouTube${s.performance?.youtubeAudioOnlyMode ? " (Audio-Only sedang aktif)" : ""}</div>
            </div>
            <select id="sel-quality" class="select-input" aria-label="Resolusi video YouTube">
              ${ytQualities.map(([v, l]) => `<option value="${v}" ${s.preferredQuality === v ? "selected" : ""}>${l}</option>`).join("")}
            </select>
            <div class="card-divider"></div>
            <div class="row-title">Kecepatan Putar Default</div>
            <div class="chip-row" data-chip-group="speed">
              ${[0.75, 1.0, 1.25, 1.5, 1.75, 2.0].map((sp) => `<button class="chip ${Math.abs(s.defaultPlaybackSpeed - sp) < 0.01 ? "active" : ""}" type="button" data-speed="${sp}">${sp}x</button>`).join("")}
            </div>
            ${sliderRow("Kecepatan Putar Presisi", "defaultPlaybackSpeed", s.defaultPlaybackSpeed, 0.25, 4.0, 0.05, "x", true)}
            ${switchRow("Auto Theater Mode", "Otomatis buka mode teater saat menonton di YouTube", "autoTheaterMode", s.autoTheaterMode)}
          </div>

          <div class="drawer-section">
            <div class="section-header">
              <span class="section-title">A-B Loop Presisi</span>
              <span class="section-meta" id="ab-loop-status">${abText}</span>
            </div>
            <div class="btn-row-3">
              <button class="btn sm" type="button" id="btn-ab-a">Set Titik A</button>
              <button class="btn sm" type="button" id="btn-ab-b">Set Titik B</button>
              <button class="btn sm danger" type="button" id="btn-ab-clear">Reset</button>
            </div>
          </div>

          <div class="drawer-section">
            <div class="section-title">Utilitas Video Cepat</div>
            <div class="btn-row">
              <button class="btn" type="button" id="btn-pip">${ICONS.mini}<span>Picture-in-Picture</span></button>
              <button class="btn" type="button" id="btn-shot">${ICONS.camera}<span>Screenshot</span></button>
            </div>
            <button class="btn" type="button" id="btn-copy-ts">${ICONS.link}<span>Salin URL + Timestamp Aktif</span></button>
          </div>
        `;
      } else if (sub === "filters") {
        const vf = s.videoFilters;
        const presets = [
          ["normal", "Normal"], ["sharp-hd", "Tajam HD"], ["cinema", "Sinematik"],
          ["vivid", "Vivid"], ["warm-night", "Hangat Malam"], ["soft-eyes", "Ramah Mata"], ["grayscale", "Monokrom"]
        ];
        body.innerHTML = `
          ${tabsHtml}
          <div class="drawer-section">
            ${switchRow("Aktifkan Filter Video Real-Time", "Berlaku langsung pada pemutar video YouTube", "videoFilters.enabled", vf.enabled)}
            <div class="chip-row" data-chip-group="vfPreset">
              ${presets.map(([id, lbl]) => `<button class="chip ${vf.activePreset === id ? "active" : ""}" type="button" data-vfpreset="${id}">${lbl}</button>`).join("")}
            </div>
            <button class="btn ${state.filterBypassPreview ? "primary" : ""}" type="button" id="btn-vf-bypass">${state.filterBypassPreview ? ICONS.eyeOff : ICONS.eye}<span>${state.filterBypassPreview ? "Mode Original Aktif — Klik untuk Kembali ke Filter" : "Bandingkan Original (Bypass Sementara)"}</span></button>
          </div>

          <div class="drawer-section">
            <div class="section-title">Penyesuaian Manual</div>
            ${sliderRow("Ketajaman (Sharpen)", "videoFilters.sharpen", vf.sharpen, 0, 100, 1, "%", true)}
            ${sliderRow("Kecerahan (Brightness)", "videoFilters.brightness", vf.brightness, 50, 150, 1, "%", true)}
            ${sliderRow("Kontras (Contrast)", "videoFilters.contrast", vf.contrast, 50, 160, 1, "%", true)}
            ${sliderRow("Saturasi (Saturation)", "videoFilters.saturation", vf.saturation, 0, 200, 1, "%", true)}
            ${sliderRow("Gamma", "videoFilters.gamma", vf.gamma, 60, 160, 1, "%", true)}
            ${sliderRow("Kehangatan (Warmth)", "videoFilters.warmth", vf.warmth, 0, 60, 1, "%", true)}
            ${sliderRow("Rona (Hue)", "videoFilters.hue", vf.hue, -180, 180, 1, "°", true)}
            ${sliderRow("Grayscale", "videoFilters.grayscale", vf.grayscale, 0, 100, 1, "%", true)}
          </div>
        `;
      } else {
        const cf = s.contentFilters;
        const sb = s.sponsorBlock;
        body.innerHTML = `
          ${tabsHtml}
          <div class="drawer-section">
            <div class="section-header">
              <span class="section-title">Pemblokir Iklan Dual-Layer</span>
              <span class="section-meta" id="adblock-drawer-count">${lv.adblockCount || 0} diblokir</span>
            </div>
            ${switchRow("YouDeck Adblock (MV3 + Script)", "Blokir iklan video, banner & overlay YouTube", "adblockEnabled", s.adblockEnabled)}
            ${switchRow("uBlock Origin Lite (MV3)", "Ekstensi filter jaringan ringan bawaan", "ublockOriginEnabled", s.ublockOriginEnabled)}
            <button class="btn" type="button" id="btn-ubol-dash" ${s.ublockOriginEnabled ? "" : "disabled"}>${ICONS.ext}<span>Buka Dashboard uBlock Origin Lite</span></button>
          </div>

          <div class="drawer-section">
            <div class="section-title">SponsorBlock Otomatis</div>
            ${switchRow("Aktifkan SponsorBlock", "Lewati segmen sponsor otomatis via API komunitas", "sponsorBlock.enabled", sb.enabled)}
            <div class="chip-row">
              <button class="chip ${sb.sponsor ? "active" : ""}" type="button" data-sb="sponsor">Sponsor</button>
              <button class="chip ${sb.selfPromo ? "active" : ""}" type="button" data-sb="selfPromo">Self Promo</button>
              <button class="chip ${sb.interaction ? "active" : ""}" type="button" data-sb="interaction">Subscribe</button>
              <button class="chip ${sb.intro ? "active" : ""}" type="button" data-sb="intro">Intro</button>
              <button class="chip ${sb.outro ? "active" : ""}" type="button" data-sb="outro">Outro</button>
              <button class="chip ${sb.musicOfftopic ? "active" : ""}" type="button" data-sb="musicOfftopic">Non-Musik</button>
            </div>
          </div>

          <div class="drawer-section">
            <div class="section-title">Filter Konten & Fokus YouTube</div>
            ${switchRow("Sembunyikan Shorts", "", "contentFilters.hideShorts", cf.hideShorts)}
            ${switchRow("Sembunyikan Kartu Endscreen", "", "contentFilters.hideEndscreenCards", cf.hideEndscreenCards)}
            ${switchRow("Sembunyikan Mixes & Radio", "", "contentFilters.hideMixes", cf.hideMixes)}
            ${switchRow("Sembunyikan Merch, Join & Promo", "", "contentFilters.hideMerchAndJoin", cf.hideMerchAndJoin)}
            ${switchRow("Sembunyikan Komentar", "", "contentFilters.hideComments", cf.hideComments)}
            ${switchRow("Sembunyikan Live Chat (Global)", "", "contentFilters.hideLiveChat", cf.hideLiveChat)}
            ${switchRow("Mode Fokus (Sembunyikan Rekomendasi)", "", "contentFilters.focusMode", cf.focusMode)}
            ${switchRow("Return YouTube Dislike", "", "contentFilters.returnYoutubeDislike", Boolean(cf.returnYoutubeDislike))}
            ${switchRow("Sembunyikan Mini Sidebar Kiri", "", "hideYoutubeMiniGuide", Boolean(s.hideYoutubeMiniGuide))}
            ${switchRow("Matikan Visual Bloat Ambient", "", "disableVisualBloat", s.disableVisualBloat)}
          </div>

          <div class="drawer-section">
            <div class="section-title">Blokir Kata Kunci (1 per baris)</div>
            <textarea id="blocked-terms-input" class="text-area" aria-label="Kata kunci diblokir" placeholder="Contoh: clickbait&#10;spoiler">${escapeHtml((cf.blockedTerms || []).join("\n"))}</textarea>
            <button class="btn primary" type="button" id="btn-save-terms">Simpan Kata Kunci</button>
          </div>

          <div class="drawer-section">
            <div class="section-title">Custom CSS Halaman YouTube</div>
            <textarea id="custom-css-input" class="text-area" aria-label="Custom CSS YouTube" placeholder="/* Contoh: #comments { opacity: 0.9; } */">${escapeHtml(cf.customCss || "")}</textarea>
            <button class="btn" type="button" id="btn-save-css">Simpan & Terapkan CSS</button>
          </div>
        `;
      }
    } else if (state.activeDrawer === "music") {
      const sub = state.activeSubTab.music || "settings";
      const mu = s.music;
      const tabsHtml = `
        <span class="scope-badge">Khusus YouTube Music</span>
        <div class="drawer-tabs" role="tablist" aria-label="Sub-panel YouTube Music">
          <button class="drawer-tab ${sub === "settings" ? "active" : ""}" type="button" role="tab" aria-selected="${sub === "settings"}" data-subtab="music:settings">Pengaturan</button>
          <button class="drawer-tab ${sub === "lyrics" ? "active" : ""}" type="button" role="tab" aria-selected="${sub === "lyrics"}" data-subtab="music:lyrics">Lirik Sinkron</button>
        </div>
      `;
      if (sub === "settings") {
        const ytmQualities = [
          ["auto", "Otomatis (Default YT Music)"],
          ["hd1080", "1080p (Full HD)"],
          ["hd720", "720p (HD)"],
          ["large", "480p (SD)"],
          ["medium", "360p"],
          ["small", "240p"],
          ["tiny", "144p (Hemat Kuota)"]
        ];
        body.innerHTML = `
          ${tabsHtml}
          <div class="drawer-section">
            <div class="section-title">Resolusi Video Musik (YT Music)</div>
            <div class="row-label">
              <div class="row-title">Resolusi Video YT Music</div>
              <div class="row-desc">${mu.audioOnlyMode ? "Mode Audio-Only aktif — matikan Audio-Only untuk memutar video musik" : "Terpisah dari YouTube; diterapkan otomatis saat menonton MV di YT Music"}</div>
            </div>
            <select id="sel-music-quality" class="select-input" aria-label="Resolusi video YouTube Music">
              ${ytmQualities.map(([v, l]) => `<option value="${v}" ${(mu.preferredVideoQuality || "auto") === v ? "selected" : ""}>${l}</option>`).join("")}
            </select>
            ${switchRow("Mode Audio-Only YT Music", "Sembunyikan video musik untuk hemat CPU & bandwidth", "music.audioOnlyMode", mu.audioOnlyMode)}
          </div>

          <div class="drawer-section">
            <div class="section-title">Pemutaran & Tampilan YT Music</div>
            ${switchRow("Tampilkan Bar Musik Bawah", "Bar kontrol mini saat berada di YouTube Music", "music.showMusicDockBar", mu.showMusicDockBar !== false)}
            ${switchRow("Auto Confirm 'Still Listening'", "Otomatis lanjut saat dialog jeda muncul", "music.autoConfirmStillListening", mu.autoConfirmStillListening)}
            ${switchRow("Skip Lagu Disliked", "Otomatis lewati lagu bertanda tidak suka", "music.skipDislikedTracks", mu.skipDislikedTracks)}
            ${switchRow("Ambient Cover Glow", "Latar buram lembut dari sampul album", "music.ambientCoverGlow", mu.ambientCoverGlow)}
            ${switchRow("Gaya Lirik Diperbesar", "Tipografi lirik overlay lebih tegas di YT Music", "music.enhancedLyricsStyle", mu.enhancedLyricsStyle)}
            ${switchRow("Sinkron Lirik Otomatis (LrcLib)", "Otomatis unduh lirik saat lagu berganti", "music.syncedLyricsEnabled", mu.syncedLyricsEnabled)}
          </div>

          <div class="drawer-section">
            <div class="section-title">Mode Awal Aplikasi</div>
            <div class="row-between">
              <div class="row-label">
                <div class="row-title">Buka Pertama Kali ke</div>
                <div class="row-desc">Halaman awal ketika YouDeck dijalankan</div>
              </div>
              <div class="chip-row">
                <button class="chip ${mu.startupMode === "youTube" ? "active" : ""}" type="button" data-startup-mode="youTube">YouTube</button>
                <button class="chip ${mu.startupMode === "youTubeMusic" ? "active" : ""}" type="button" data-startup-mode="youTubeMusic">YT Music</button>
              </div>
            </div>
          </div>
        `;
      } else {
        const ms = lv.musicState || {};
        const title = ms.title || lv.title || "Belum ada lagu diputar";
        const artist = ms.artist || (lv.mode === "youTubeMusic" ? "YouTube Music" : "YouTube");
        const lrc = state.lyrics;
        let lrcHtml = `<div class="row-desc">Klik tombol di atas untuk mengambil lirik sinkron dari LrcLib, atau aktifkan Sinkron Lirik Otomatis di tab Pengaturan.</div>`;
        if (state.lyricsLoading) {
          lrcHtml = `<div class="status-banner">Mencari lirik di LrcLib...</div>`;
        } else if (lrc) {
          const isFound = Boolean(lrc.found || lrc.ok);
          if (isFound && lrc.syncedLyrics) {
            const lines = parseLrcText(lrc.syncedLyrics);
            const curTime = Number(ms.currentTime || lv.videoTime || 0);
            let activeIdx = -1;
            for (let i = 0; i < lines.length; i++) {
              if (lines[i].time !== null && lines[i].time <= curTime + 0.35) activeIdx = i;
            }
            state.lastActiveLyricIdx = activeIdx;
            lrcHtml = `<div class="lyrics-container" id="lyrics-scroll-box">
              ${lines
                .map((l, idx) => {
                  const seekAttr = l.time !== null ? `data-lrc-sec="${l.time}"` : "";
                  const cls = `lyrics-line ${l.time !== null ? "seekable" : ""} ${idx === activeIdx ? "active" : ""}`;
                  return `<button class="${cls}" type="button" ${seekAttr} data-lrc-idx="${idx}">
                    ${l.time !== null ? `<span class="lrc-ts">${formatSec(l.time)}</span>` : ""}
                    <span>${escapeHtml(l.text)}</span>
                  </button>`;
                })
                .join("")}
            </div>`;
          } else if (isFound && lrc.plainLyrics) {
            lrcHtml = `<div class="lyrics-container"><div class="lyrics-plain">${escapeHtml(lrc.plainLyrics)}</div></div>`;
          } else {
            lrcHtml = `<div class="status-banner error">${escapeHtml(lrc.error || "Lirik tidak ditemukan untuk lagu ini.")}</div>`;
          }
        }
        body.innerHTML = `
          ${tabsHtml}
          <div class="drawer-section">
            <div class="row-title" id="lyrics-now-title">${escapeHtml(title)}</div>
            <div class="row-desc" id="lyrics-now-artist">${escapeHtml(artist)}</div>
            <button class="btn primary" type="button" id="btn-fetch-lyrics" ${state.lyricsLoading ? "disabled" : ""}>${ICONS.music}<span>${state.lyricsLoading ? "Mengambil Lirik..." : "Ambil / Segarkan Lirik"}</span></button>
          </div>
          <div class="drawer-section">
            <div class="section-header">
              <span class="section-title">Teks Lirik</span>
              <span class="section-meta" id="lyrics-time-meta">${formatSec(ms.currentTime || lv.videoTime || 0)}</span>
            </div>
            ${lrcHtml}
          </div>
        `;
      }
    } else if (state.activeDrawer === "eq") {
      const eq = s.audioEq;
      const eqPresets = [
        ["flat", "Flat"], ["bass-boost", "Bass Boost"], ["vocal", "Vocal Clear"],
        ["pop", "Pop"], ["rock", "Rock"], ["electronic", "Electronic"],
        ["acoustic", "Acoustic"], ["late-night", "Late Night"]
      ];
      const sleepStatusText = lv.sleepOnVideoEnd
        ? "Berhenti otomatis saat video/lagu selesai"
        : lv.sleepRemainingSec > 0
          ? `Sisa waktu: ${formatSec(lv.sleepRemainingSec)}`
          : "Tidak aktif";
      body.innerHTML = `
        <span class="scope-badge accent">Global · YouTube & YT Music</span>
        <div class="drawer-section">
          ${switchRow("Aktifkan Studio 10-Band EQ (Global)", "Equalizer WebAudio real-time untuk YouTube & YT Music", "audioEq.enabled", eq.enabled)}
          ${switchRow("Dynamics Compressor", "Menyeimbangkan suara dialog vs ledakan", "audioEq.compressorEnabled", eq.compressorEnabled)}
          <div class="chip-row" data-chip-group="eqPreset">
            ${eqPresets.map(([id, lbl]) => `<button class="chip ${eq.activePreset === id ? "active" : ""}" type="button" data-eqpreset="${id}">${lbl}</button>`).join("")}
          </div>
        </div>

        <div class="drawer-section">
          <div class="section-title">10-Band Graphic Equalizer (-12dB..+12dB)</div>
          <div class="eq-grid">
            ${EQ_FREQS.map((freq, idx) => {
              const v = (eq.bandsDb && eq.bandsDb[idx]) || 0;
              return `<div class="eq-col">
                <span class="eq-val" data-eq-val="${idx}">${v >= 0 ? "+" : ""}${v}</span>
                <div class="eq-slider-box">
                  <input class="eq-slider" type="range" min="-12" max="12" step="1" value="${v}" data-eqband="${idx}" aria-label="EQ ${freq} Hz" />
                </div>
                <span class="eq-freq">${freq}</span>
              </div>`;
            }).join("")}
          </div>
          <div class="card-divider"></div>
          ${sliderRow("Volume Boost Global (WebAudio)", "volumeBoostPercent", s.volumeBoostPercent, 100, 300, 5, "%", true)}
        </div>

        <div class="drawer-section">
          <div class="section-header">
            <span class="section-title">Sleep Timer Global</span>
            <span class="section-meta" id="sleep-status-val">${sleepStatusText}</span>
          </div>
          <div class="chip-row">
            ${[15, 30, 45, 60, 90, 120].map((m) => `<button class="chip" type="button" data-sleep-min="${m}">${m} Menit</button>`).join("")}
          </div>
          <div class="btn-row">
            <button class="btn sm" type="button" id="btn-sleep-end">${ICONS.moon}<span>Akhir Video</span></button>
            <button class="btn sm danger" type="button" id="btn-sleep-cancel">Batalkan</button>
          </div>
        </div>
      `;
    } else if (state.activeDrawer === "perf") {
      const p = s.performance;
      const tel = lv.telemetry || {};
      body.innerHTML = `
        <div class="drawer-section">
          <div class="section-header">
            <span class="section-title">Telemetri Real-Time</span>
            <span class="section-meta" id="perf-proc-meta">${tel.processCount || 0} proses</span>
          </div>
          <div class="metric-grid">
            <div class="metric-card"><div class="metric-val" id="perf-ram-val">${Math.round(tel.ramMb || 0)} MB</div><div class="metric-lbl">Total RAM</div></div>
            <div class="metric-card"><div class="metric-val" id="perf-cpu-val">${(tel.cpuPercent || 0).toFixed(1)}%</div><div class="metric-lbl">CPU Tree</div></div>
            <div class="metric-card"><div class="metric-val" id="perf-codec-val">${String(lv.codecMode || "vp9").toUpperCase()}</div><div class="metric-lbl">Codec Aktif</div></div>
          </div>
          <button class="btn primary" type="button" id="btn-trim-ram">${ICONS.broom}<span>Trim RAM Sekarang</span></button>
        </div>

        <div class="drawer-section">
          <div class="section-title">Codec & Profil Anti-Lag</div>
          ${switchRow("Anti-Lag Video Engine", "Aktifkan filter codec hardware-friendly (matikan untuk AV1/otomatis penuh)", "antiLagEnabled", s.antiLagEnabled)}
          ${switchRow("Ultra Eco Mode", "Paket hemat ekstrem (Chat Ultra Lite + 30FPS + Bypass Filter Live + Matikan Animasi)", "performance.ultraEcoMode", p.ultraEcoMode)}
          ${switchRow("Kurangi Komposit GPU", "Nonaktifkan smooth-scrolling & efek berat untuk GPU rendah (berlaku penuh setelah restart)", "performance.reduceGpuCompositing", p.reduceGpuCompositing)}
          <div class="chip-row">
            <button class="chip ${s.codecMode === "liteH264" ? "active" : ""}" type="button" data-codec="liteH264">H.264 Ringan</button>
            <button class="chip ${s.codecMode === "balancedVp9" ? "active" : ""}" type="button" data-codec="balancedVp9">VP9 Seimbang</button>
            <button class="chip ${s.codecMode === "bestAuto" ? "active" : ""}" type="button" data-codec="bestAuto">Best Auto (AV1)</button>
          </div>
        </div>

        <div class="drawer-section">
          <div class="section-title">Live Chat Reducer (Anti-Lag Livestream)</div>
          <div class="chip-row">
            <button class="chip ${p.liveChatMode === "normal" ? "active" : ""}" type="button" data-chatmode="normal">Normal</button>
            <button class="chip ${p.liveChatMode === "reduced" ? "active" : ""}" type="button" data-chatmode="reduced">Reduced</button>
            <button class="chip ${p.liveChatMode === "ultraLite" ? "active" : ""}" type="button" data-chatmode="ultraLite">Ultra Lite</button>
            <button class="chip ${p.liveChatMode === "disabledUnload" ? "active" : ""}" type="button" data-chatmode="disabledUnload">Matikan Chat</button>
          </div>
          ${sliderRow("Batas Maksimal Pesan DOM", "performance.liveChatMaxMessages", p.liveChatMaxMessages, 10, 120, 5, " msg", false)}
          ${switchRow("Nonaktifkan Emote Reactions Mengambang", "", "performance.disableLiveChatReactions", p.disableLiveChatReactions)}
          ${switchRow("Sembunyikan Avatar & Badge Chat", "", "performance.hideLiveChatAvatarsAndBadges", p.hideLiveChatAvatarsAndBadges)}
          ${switchRow("Sembunyikan Ticker Donasi / SuperChat", "", "performance.hideLiveChatTicker", p.hideLiveChatTicker)}
        </div>

        <div class="drawer-section">
          <div class="section-title">Efisiensi Video & Memori</div>
          ${switchRow("Batas Video 30 FPS", "Hemat CPU/GPU signifikan pada layar 60Hz/144Hz", "performance.capVideo30fps", p.capVideo30fps)}
          ${switchRow("Auto-Bypass Filter Saat Livestream", "", "performance.autoBypassVideoFiltersOnLive", p.autoBypassVideoFiltersOnLive)}
          ${switchRow("Matikan Animasi Hover Thumbnail", "", "performance.disableThumbnailAnimations", p.disableThumbnailAnimations)}
          ${switchRow("Mode Audio-Only di YouTube", "Hemat bandwidth & CPU untuk podcast atau musik", "performance.youtubeAudioOnlyMode", p.youtubeAudioOnlyMode)}
          ${sliderRow("Auto-Trim RAM Interval (0 = mati)", "performance.autoTrimRamIntervalMinutes", p.autoTrimRamIntervalMinutes, 0, 60, 5, " mnt", false)}
        </div>
      `;
    } else if (state.activeDrawer === "bookmarks") {
      body.innerHTML = `
        <div class="drawer-section">
          <button class="btn primary" type="button" id="btn-bm-add">${ICONS.bookmark}<span>Simpan Video & Timestamp Saat Ini</span></button>
          <input id="bm-search" class="text-input" type="text" aria-label="Cari bookmark" placeholder="Cari judul, kanal, atau ID video..." value="${escapeHtml(state.bookmarkFilter)}" />
        </div>
        <div class="drawer-section" id="bm-list-host"></div>
      `;
      renderBookmarksListOnly();
    } else if (state.activeDrawer === "appearance") {
      const ap = s.appearance;
      const tb = ap.toolbar || {};
      const order = tb.dockOrder || Object.keys(DOCK_META);
      const hidden = new Set(tb.hiddenDockItems || []);
      body.innerHTML = `
        <div class="drawer-section">
          <div class="section-title">12 Tema Warna</div>
          <div class="theme-grid">
            ${(state.presets || []).map((t) => `
              <button class="theme-card ${ap.themePresetId === t.id && !ap.useCustomColors ? "active" : ""}" type="button" data-theme="${t.id}">
                <div class="swatch-strip">
                  <span style="background:${t.canvasHex}"></span>
                  <span style="background:${t.chromeHex}"></span>
                  <span style="background:${t.surfaceHex}"></span>
                  <span style="background:${t.accentHex}"></span>
                </div>
                <span class="theme-name">${escapeHtml(t.label)}</span>
              </button>`).join("")}
          </div>
          ${switchRow("Gunakan Warna Kustom", "Timpa tema dengan palet warna pilihan sendiri", "appearance.useCustomColors", ap.useCustomColors)}
          <div class="color-row">
            <label class="color-field"><span>Accent</span><input type="color" data-color="accentColorHex" value="${ap.accentColorHex}" /></label>
            <label class="color-field"><span>Chrome</span><input type="color" data-color="chromeColorHex" value="${ap.chromeColorHex}" /></label>
            <label class="color-field"><span>Canvas</span><input type="color" data-color="canvasColorHex" value="${ap.canvasColorHex}" /></label>
            <label class="color-field"><span>Teks</span><input type="color" data-color="textColorHex" value="${ap.textColorHex}" /></label>
          </div>
          ${switchRow("Sinkron Warna ke Halaman YouTube", "Terapkan palet tema & scrollbar ke YouTube dengan kontras aman", "appearance.syncPageColors", ap.syncPageColors)}
        </div>

        <div class="drawer-section">
          <div class="section-title">Preset Layout & Gaya Permukaan</div>
          <div class="chip-row">
            <button class="chip" type="button" data-layout="windows-rail">Windows Rail Kiri</button>
            <button class="chip" type="button" data-layout="macos-bottom">macOS Dock Bawah</button>
            <button class="chip" type="button" data-layout="studio-right">Studio Dock Kanan</button>
            <button class="chip" type="button" data-layout="cinema-minimal">Sinema Minimal</button>
          </div>
          <div class="row-between">
            <span class="row-title">Permukaan Glass</span>
            <div class="chip-row">
              <button class="chip ${ap.glassStyle === "off" ? "active" : ""}" type="button" data-glass="off">Solid</button>
              <button class="chip ${ap.glassStyle === "liquidLight" ? "active" : ""}" type="button" data-glass="liquidLight">Ringan</button>
              <button class="chip ${ap.glassStyle === "liquidStandard" ? "active" : ""}" type="button" data-glass="liquidStandard">Standar</button>
            </div>
          </div>
          <div class="row-between">
            <span class="row-title">Kontrol Jendela</span>
            <div class="chip-row">
              <button class="chip ${ap.windowControls === "windows" ? "active" : ""}" type="button" data-winctrl="windows">Windows</button>
              <button class="chip ${ap.windowControls === "macOs" ? "active" : ""}" type="button" data-winctrl="macOs">macOS</button>
            </div>
          </div>
          <div class="row-between">
            <span class="row-title">Posisi Titlebar</span>
            <div class="chip-row">
              <button class="chip ${ap.titleBarPosition === "top" ? "active" : ""}" type="button" data-tbpos="top">Atas</button>
              <button class="chip ${ap.titleBarPosition === "bottom" ? "active" : ""}" type="button" data-tbpos="bottom">Bawah</button>
            </div>
          </div>
          <div class="row-between">
            <span class="row-title">Kepadatan Titlebar</span>
            <div class="chip-row">
              <button class="chip ${ap.titleBarDensity === "slim" ? "active" : ""}" type="button" data-tbden="slim">Slim</button>
              <button class="chip ${ap.titleBarDensity === "normal" ? "active" : ""}" type="button" data-tbden="normal">Normal</button>
              <button class="chip ${ap.titleBarDensity === "spacious" ? "active" : ""}" type="button" data-tbden="spacious">Lega</button>
            </div>
          </div>
        </div>

        <div class="drawer-section">
          <div class="section-title">Posisi & Gaya Dock</div>
          <div class="chip-row">
            <button class="chip ${ap.railPosition === "left" ? "active" : ""}" type="button" data-railpos="left">Kiri</button>
            <button class="chip ${ap.railPosition === "right" ? "active" : ""}" type="button" data-railpos="right">Kanan</button>
            <button class="chip ${ap.railPosition === "bottom" ? "active" : ""}" type="button" data-railpos="bottom">Bawah</button>
            <button class="chip ${ap.railPosition === "top" ? "active" : ""}" type="button" data-railpos="top">Atas</button>
            <button class="chip ${ap.railPosition === "hidden" ? "active" : ""}" type="button" data-railpos="hidden">Sembunyi</button>
          </div>
          <div class="row-between">
            <span class="row-title">Sisi Panel Drawer</span>
            <div class="chip-row">
              <button class="chip ${ap.drawerSide === "left" ? "active" : ""}" type="button" data-drawerside="left">Kiri</button>
              <button class="chip ${ap.drawerSide !== "left" ? "active" : ""}" type="button" data-drawerside="right">Kanan</button>
            </div>
          </div>
          <div class="row-between">
            <span class="row-title">Gaya Dock</span>
            <div class="chip-row">
              <button class="chip ${ap.dockStyle === "classicEdgeRail" ? "active" : ""}" type="button" data-dockstyle="classicEdgeRail">Edge Rail</button>
              <button class="chip ${ap.dockStyle === "macFloatingPill" ? "active" : ""}" type="button" data-dockstyle="macFloatingPill">Floating Pill</button>
            </div>
          </div>
          ${switchRow("Dock Kompak", "", "appearance.dockCompact", ap.dockCompact)}
          ${switchRow("Tampilkan Status Pills di Titlebar", "Menampilkan pill Adblock, Codec, RAM/CPU & EQ di bar atas", "appearance.showStatusPills", ap.showStatusPills === true)}
          ${sliderRow("Lebar Drawer", "appearance.drawerWidth", ap.drawerWidth, 340, 440, 4, "px", true)}
        </div>

        <div class="drawer-section">
          <div class="section-title">Tipografi & Tata Letak YouTube</div>
          <div class="row-between">
            <span class="row-title">Font Chrome UI</span>
            <select id="sel-ui-font" class="select-input" style="width: 170px;" aria-label="Font Chrome UI">
              ${FONT_CHOICES.map((f) => `<option value="${f}" ${ap.uiFontFamily === f ? "selected" : ""}>${f}</option>`).join("")}
            </select>
          </div>
          ${sliderRow("Skala Font Chrome", "appearance.uiFontScalePercent", ap.uiFontScalePercent, 85, 130, 5, "%", true)}
          <div class="row-between">
            <span class="row-title">Font Halaman YouTube</span>
            <select id="sel-page-font" class="select-input" style="width: 170px;" aria-label="Font Halaman YouTube">
              <option value="" ${!ap.pageFontFamily ? "selected" : ""}>Default YouTube</option>
              ${FONT_CHOICES.map((f) => `<option value="${f}" ${ap.pageFontFamily === f ? "selected" : ""}>${f}</option>`).join("")}
            </select>
          </div>
          ${sliderRow("Skala Font Halaman YT", "appearance.pageFontScalePercent", ap.pageFontScalePercent, 85, 130, 5, "%", false)}
          <div class="row-between">
            <span class="row-title">Kolom Grid Beranda YT</span>
            <div class="chip-row">
              ${[0, 3, 4, 5, 6].map((c) => `<button class="chip ${(ap.homeGridColumns || 0) === c ? "active" : ""}" type="button" data-gridcols="${c}">${c === 0 ? "Auto" : c}</button>`).join("")}
            </div>
          </div>
          ${sliderRow("Radius Thumbnail YT (-1 = default)", "appearance.thumbnailRadiusPx", ap.thumbnailRadiusPx, -1, 20, 1, "px", false)}
          ${sliderRow("Radius Player YT (-1 = default)", "appearance.playerRadiusPx", ap.playerRadiusPx, -1, 20, 1, "px", false)}
          ${switchRow("Tata Letak Tonton Kompak", "Maksimalkan lebar konten di halaman tonton YouTube", "appearance.compactWatchLayout", Boolean(ap.compactWatchLayout))}
        </div>

        <div class="drawer-section">
          <div class="section-title">Kustomisasi Elemen Toolbar</div>
          ${TOOLBAR_TOGGLES.map(([key, label]) => {
            const optOff = ["showWindowTitle", "showAdblockPill", "showCodecPill", "showPerfPill", "showEqPill"].includes(key);
            const checked = optOff ? tb[key] === true : tb[key] !== false;
            return switchRow(label, "", `appearance.toolbar.${key}`, checked);
          }).join("")}
        </div>

        <div class="drawer-section">
          <div class="section-title">Urutan & Visibilitas Ikon Dock</div>
          ${order
            .map((id, idx) => {
              const dm = DOCK_META[id];
              if (!dm) return "";
              const isHidden = hidden.has(id);
              return `<div class="dock-cust-row">
                <span class="name">${escapeHtml(dm.label)}</span>
                <div class="dock-cust-actions">
                  <button class="icon-btn" type="button" data-dock-up="${idx}" ${idx === 0 ? "disabled" : ""} title="Geser naik" aria-label="Geser ${escapeHtml(dm.label)} naik">${ICONS.chevUp}</button>
                  <button class="icon-btn" type="button" data-dock-down="${idx}" ${idx === order.length - 1 ? "disabled" : ""} title="Geser turun" aria-label="Geser ${escapeHtml(dm.label)} turun">${ICONS.chevDown}</button>
                  <button class="icon-btn ${isHidden ? "" : "active"}" type="button" data-dock-vis="${id}" title="${isHidden ? "Tampilkan" : "Sembunyikan"}" aria-label="${isHidden ? "Tampilkan" : "Sembunyikan"} ${escapeHtml(dm.label)}">${isHidden ? ICONS.eyeOff : ICONS.eye}</button>
                </div>
              </div>`;
            })
            .join("")}
        </div>
      `;
    } else if (state.activeDrawer === "settings") {
      const upd = state.updateResult;
      let updHtml = "";
      if (state.updateLoading) {
        updHtml = `<div class="status-banner">Memeriksa rilis terbaru di GitHub...</div>`;
      } else if (upd) {
        if (upd.ok) {
          updHtml = `<div class="status-banner ${upd.hasUpdate ? "success" : ""}">
            <div><strong>Rilis terbaru:</strong> ${escapeHtml(upd.latestTag || "-")} (Saat ini: v${escapeHtml(upd.currentVersion || state.versions.app)})</div>
            <div style="margin-top:3px;">${upd.hasUpdate ? "Pembaruan versi baru tersedia." : "Anda sudah menggunakan versi terbaru."}</div>
            ${upd.hasUpdate && upd.url ? `<button class="btn primary sm" type="button" id="btn-open-release" style="margin-top:8px;">${ICONS.ext}<span>Buka Halaman Rilis</span></button>` : ""}
          </div>`;
        } else {
          updHtml = `<div class="status-banner error">${escapeHtml(upd.error || upd.message || "Gagal memeriksa pembaruan.")}</div>`;
        }
      }
      body.innerHTML = `
        <div class="drawer-section">
          <div class="section-title">Perilaku Jendela & Tray</div>
          ${switchRow("Minimize ke System Tray", "Jika nonaktif, minimize masuk ke Taskbar Windows", "minimizeToTray", s.minimizeToTray)}
          ${switchRow("Tutup Jendela ke System Tray", "Tetap berjalan di background saat tombol Tutup diklik", "closeToTray", s.closeToTray)}
          <div class="btn-row">
            <button class="btn" type="button" id="btn-sys-zen">${ICONS.zen}<span>Mode Zen</span></button>
            <button class="btn" type="button" id="btn-sys-mini">${ICONS.mini}<span>Mini Player</span></button>
          </div>
        </div>

        <div class="drawer-section">
          <div class="section-title">Pemeliharaan & Akun</div>
          <div class="btn-row">
            <button class="btn" type="button" id="btn-open-data">${ICONS.folder}<span>Folder Data</span></button>
            <button class="btn" type="button" id="btn-open-ext">${ICONS.folder}<span>Folder Ekstensi</span></button>
          </div>
          <button class="btn" type="button" id="btn-clear-cache">${ICONS.broom}<span>Bersihkan Cache (Tetap Login)</span></button>
          <button class="btn danger ${state.confirmLogout ? "confirming" : ""}" type="button" id="btn-logout">${ICONS.logout}<span>${state.confirmLogout ? "Klik Lagi untuk Konfirmasi Keluar Akun" : "Keluar Akun & Hapus Cookie"}</span></button>
          <button class="btn danger ${state.confirmReset ? "confirming" : ""}" type="button" id="btn-reset-settings">${ICONS.reset}<span>${state.confirmReset ? "Klik Lagi untuk Konfirmasi Reset Default" : "Reset Pengaturan ke Default"}</span></button>
        </div>

        <div class="drawer-section">
          <div class="section-title">Pembaruan Aplikasi</div>
          <button class="btn primary" type="button" id="btn-check-upd" ${state.updateLoading ? "disabled" : ""}>${ICONS.download}<span>${state.updateLoading ? "Memeriksa..." : "Cek Update GitHub"}</span></button>
          ${updHtml}
        </div>

        <div class="drawer-section">
          <div class="about-hero">
            <span class="brand-badge large">${ICONS.playBadge}</span>
            <div>
              <div class="drawer-title">YouDeck Studio v${escapeHtml(state.versions.app)}</div>
              <div class="row-desc">Rust Win32 + Dual-WebView2 Desktop Client</div>
            </div>
          </div>
          <div class="card-divider"></div>
          <div class="row-between"><span class="row-desc">WebView2 Runtime</span><span class="section-meta">${escapeHtml(state.versions.webview2 || "-")}</span></div>
          <div class="row-between"><span class="row-desc">Ekstensi MV3 Aktif</span><span class="section-meta">${state.extensionsLoaded} aktif</span></div>
          <div class="row-between"><span class="row-desc">Mesin Desain</span><span class="section-meta">Cinema Dark OLED · Swiss UI</span></div>
          <button class="btn" type="button" id="btn-about-github">${ICONS.ext}<span>Buka GitHub Releases</span></button>
        </div>

        <div class="drawer-section">
          <div class="section-title">Pintasan Keyboard</div>
          <div class="shortcut-grid">
            <div class="shortcut-row"><span>Command Palette</span><span class="kbd-chip static">Ctrl + K</span></div>
            <div class="shortcut-row"><span>Mode Layar Penuh</span><span class="kbd-chip static">F11</span></div>
            <div class="shortcut-row"><span>Mode Zen</span><span class="kbd-chip static">Ctrl + Shift + T</span></div>
            <div class="shortcut-row"><span>Mini Player</span><span class="kbd-chip static">Ctrl + Shift + M</span></div>
            <div class="shortcut-row"><span>Beralih ke YouTube</span><span class="kbd-chip static">Ctrl + 1</span></div>
            <div class="shortcut-row"><span>Beralih ke YT Music</span><span class="kbd-chip static">Ctrl + 2</span></div>
            <div class="shortcut-row"><span>Putar / Jeda Musik</span><span class="kbd-chip static">Shift + Alt + P</span></div>
            <div class="shortcut-row"><span>Lagu Sebelum / Berikut</span><span class="kbd-chip static">Shift + Alt + Panah</span></div>
            <div class="shortcut-row"><span>Muat Ulang Halaman</span><span class="kbd-chip static">Ctrl + R / F5</span></div>
          </div>
        </div>
      `;
    }

    wireDrawerHandlers(body);
    body.scrollTop = prevScroll;
    scheduleRectNotify();
  }

  function syncDrawerControlsInPlace() {
    if (!state.activeDrawer || !state.settings) return;
    const body = document.getElementById("drawer-body");
    if (!body) return;
    const s = state.settings;
    const getByPath = (obj, path) => path.split(".").reduce((acc, k) => (acc ? acc[k] : undefined), obj);

    body.querySelectorAll("[data-bind]").forEach((inp) => {
      const val = getByPath(s, inp.dataset.bind);
      if (typeof val === "boolean") inp.checked = val;
    });
    body.querySelectorAll("[data-slider]").forEach((inp) => {
      if (document.activeElement === inp) return;
      const val = getByPath(s, inp.dataset.slider);
      if (val !== undefined && val !== null) {
        inp.value = val;
        const lbl = body.querySelector(`[data-val-for="${inp.dataset.slider}"]`);
        if (lbl) {
          const step = parseFloat(inp.step || "1");
          lbl.textContent = `${step < 1 ? Number(val).toFixed(2) : Math.round(Number(val))}${inp.dataset.suffix || ""}`;
        }
      }
    });
    body.querySelectorAll("[data-vfpreset]").forEach((btn) => {
      btn.classList.toggle("active", s.videoFilters?.activePreset === btn.dataset.vfpreset);
    });
    body.querySelectorAll("[data-eqpreset]").forEach((btn) => {
      btn.classList.toggle("active", s.audioEq?.activePreset === btn.dataset.eqpreset);
    });
    body.querySelectorAll("[data-speed]").forEach((btn) => {
      btn.classList.toggle("active", Math.abs((s.defaultPlaybackSpeed || 1) - Number(btn.dataset.speed)) < 0.01);
    });
    body.querySelectorAll("[data-eqband]").forEach((inp) => {
      const idx = Number(inp.dataset.eqband);
      const v = (s.audioEq?.bandsDb && s.audioEq.bandsDb[idx]) || 0;
      if (document.activeElement !== inp) inp.value = v;
      const lbl = body.querySelector(`[data-eq-val="${idx}"]`);
      if (lbl) lbl.textContent = `${v >= 0 ? "+" : ""}${v}`;
    });
    body.querySelectorAll("[data-theme]").forEach((btn) => {
      btn.classList.toggle("active", s.appearance?.themePresetId === btn.dataset.theme && !s.appearance?.useCustomColors);
    });
    body.querySelectorAll("[data-color]").forEach((inp) => {
      if (document.activeElement === inp) return;
      const hex = s.appearance?.[inp.dataset.color];
      if (hex) inp.value = hex;
    });
  }

  function updateDrawerLiveMetrics() {
    if (!state.activeDrawer) return;
    const lv = state.live;
    if (state.activeDrawer === "perf") {
      const tel = lv.telemetry || {};
      const rEl = document.getElementById("perf-ram-val");
      const cEl = document.getElementById("perf-cpu-val");
      const cdEl = document.getElementById("perf-codec-val");
      const pEl = document.getElementById("perf-proc-meta");
      if (rEl) rEl.textContent = `${Math.round(tel.ramMb || 0)} MB`;
      if (cEl) cEl.textContent = `${(tel.cpuPercent || 0).toFixed(1)}%`;
      if (cdEl) cdEl.textContent = String(lv.codecMode || "vp9").toUpperCase();
      if (pEl) pEl.textContent = `${tel.processCount || 0} proses`;
    } else if (state.activeDrawer === "youtube") {
      const cnt = document.getElementById("adblock-drawer-count");
      if (cnt) cnt.textContent = `${lv.adblockCount || 0} diblokir`;
      const ab = document.getElementById("ab-loop-status");
      if (ab) {
        ab.textContent = lv.abLoop && (lv.abLoop.a != null || lv.abLoop.b != null)
          ? `A: ${lv.abLoop.a != null ? formatSec(lv.abLoop.a) : "--:--"} · B: ${lv.abLoop.b != null ? formatSec(lv.abLoop.b) : "--:--"}`
          : "Belum disetel";
      }
    } else if (state.activeDrawer === "eq") {
      const el = document.getElementById("sleep-status-val");
      if (el) {
        el.textContent = lv.sleepOnVideoEnd
          ? "Berhenti otomatis saat video/lagu selesai"
          : lv.sleepRemainingSec > 0
            ? `Sisa waktu: ${formatSec(lv.sleepRemainingSec)}`
            : "Tidak aktif";
      }
    } else if (state.activeDrawer === "music" && state.activeSubTab.music === "lyrics") {
      const ms = lv.musicState || {};
      const titleEl = document.getElementById("lyrics-now-title");
      const artistEl = document.getElementById("lyrics-now-artist");
      const timeEl = document.getElementById("lyrics-time-meta");
      const curTime = Number(ms.currentTime || lv.videoTime || 0);
      if (titleEl) titleEl.textContent = ms.title || lv.title || "Belum ada lagu diputar";
      if (artistEl) artistEl.textContent = ms.artist || (lv.mode === "youTubeMusic" ? "YouTube Music" : "YouTube");
      if (timeEl) timeEl.textContent = formatSec(curTime);

      const box = document.getElementById("lyrics-scroll-box");
      if (box) {
        const lineBtns = Array.from(box.querySelectorAll("[data-lrc-sec]"));
        let activeIdx = -1;
        for (let i = 0; i < lineBtns.length; i++) {
          const t = parseFloat(lineBtns[i].dataset.lrcSec);
          if (Number.isFinite(t) && t <= curTime + 0.35) activeIdx = i;
        }
        if (activeIdx !== state.lastActiveLyricIdx) {
          state.lastActiveLyricIdx = activeIdx;
          lineBtns.forEach((btn, i) => btn.classList.toggle("active", i === activeIdx));
          if (activeIdx >= 0 && lineBtns[activeIdx]) {
            const reduced = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
            lineBtns[activeIdx].scrollIntoView({
              block: "center",
              behavior: reduced ? "auto" : "smooth"
            });
          }
        }
      }
    }
  }

  function wireDrawerHandlers(root) {
    root.querySelectorAll("[data-subtab]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const [hub, sub] = String(btn.dataset.subtab || "").split(":");
        if (!hub || !sub) return;
        if (hub === "youtube" && sub !== "filters") {
          resetFilterBypassPreview();
        }
        state.activeSubTab[hub] = sub;
        const body = document.getElementById("drawer-body");
        if (body) body.scrollTop = 0;
        renderDrawer();
      });
    });

    root.querySelectorAll("[data-bind]").forEach((inp) => {
      inp.addEventListener("change", () => {
        if (inp.dataset.bind === "videoFilters.enabled") {
          resetFilterBypassPreview();
        }
        const patch = buildNestedPatch(inp.dataset.bind, inp.checked);
        post({ type: "update_settings", patch });
      });
    });

    root.querySelectorAll("[data-slider]").forEach((inp) => {
      const sendVal = () => {
        const path = inp.dataset.slider;
        const step = parseFloat(inp.step || "1");
        const val = step < 1 ? parseFloat(inp.value) : parseInt(inp.value, 10);
        const patch = buildNestedPatch(path, val);
        if (path.startsWith("videoFilters.")) {
          resetFilterBypassPreview();
          patch.videoFilters.enabled = true;
          patch.videoFilters.activePreset = "custom";
        }
        post({ type: "update_settings", patch });
      };
      inp.addEventListener("input", () => {
        const path = inp.dataset.slider;
        const step = parseFloat(inp.step || "1");
        const val = step < 1 ? parseFloat(inp.value) : parseInt(inp.value, 10);
        const lbl = root.querySelector(`[data-val-for="${path}"]`);
        if (lbl) lbl.textContent = `${step < 1 ? val.toFixed(2) : Math.round(val)}${inp.dataset.suffix || ""}`;
        if (path === "appearance.uiFontScalePercent") {
          document.documentElement.style.setProperty("--ui-scale", String(val / 100));
        } else if (path === "appearance.drawerWidth") {
          document.documentElement.style.setProperty("--drawer-width", `${val}px`);
          scheduleRectNotify();
        }
        if (inp.dataset.live === "1") {
          debounceCall(`slider:${path}`, 65, sendVal);
        }
      });
      inp.addEventListener("change", sendVal);
    });

    const onClick = (id, fn) => {
      const el = root.querySelector(`#${id}`);
      if (el) el.addEventListener("click", fn);
    };

    onClick("btn-trim-ram", () => post({ type: "trim_ram_now" }));
    onClick("btn-ubol-dash", () => post({ type: "open_ublock_dashboard" }));
    onClick("btn-vf-bypass", () => {
      state.filterBypassPreview = !state.filterBypassPreview;
      post({ type: "player_cmd", fnName: "setFilterPreviewBypass", args: [state.filterBypassPreview] });
      renderDrawer();
    });
    onClick("btn-save-terms", () => {
      const ta = root.querySelector("#blocked-terms-input");
      const list = (ta ? ta.value : "").split(/\r?\n/).map((x) => x.trim()).filter(Boolean);
      post({ type: "update_settings", patch: { contentFilters: { blockedTerms: list } } });
      showToast(`${list.length} kata kunci disimpan`);
    });
    onClick("btn-save-css", () => {
      const ta = root.querySelector("#custom-css-input");
      post({ type: "update_settings", patch: { contentFilters: { customCss: ta ? ta.value : "" } } });
      showToast("Custom CSS diterapkan");
    });
    onClick("btn-ab-a", () => post({ type: "player_cmd", fnName: "setAbLoopPoint", args: ["a"] }));
    onClick("btn-ab-b", () => post({ type: "player_cmd", fnName: "setAbLoopPoint", args: ["b"] }));
    onClick("btn-ab-clear", () => post({ type: "player_cmd", fnName: "clearAbLoop", args: [] }));
    onClick("btn-pip", () => post({ type: "player_cmd", fnName: "togglePiP", args: [] }));
    onClick("btn-shot", () => post({ type: "capture_screenshot" }));
    onClick("btn-copy-ts", () => post({ type: "copy_url_with_timestamp" }));
    onClick("btn-bm-add", () => post({ type: "bookmark_add_current" }));
    onClick("btn-sleep-end", () => post({ type: "set_sleep_timer", onVideoEnd: true }));
    onClick("btn-sleep-cancel", () => post({ type: "set_sleep_timer", minutes: 0 }));
    onClick("btn-fetch-lyrics", () => {
      const ms = state.live.musicState || {};
      state.lyricsLoading = true;
      renderDrawer();
      post({ type: "fetch_lyrics", title: ms.title || state.live.title || "", artist: ms.artist || "" });
    });
    onClick("btn-sys-zen", () => post({ type: "toggle_zen" }));
    onClick("btn-sys-mini", () => post({ type: "toggle_mini_player" }));
    onClick("btn-open-data", () => post({ type: "open_data_folder" }));
    onClick("btn-open-ext", () => post({ type: "open_extensions_folder" }));
    onClick("btn-clear-cache", () => post({ type: "clear_cache" }));
    onClick("btn-logout", () => {
      if (!state.confirmLogout) {
        state.confirmLogout = true;
        renderDrawer();
        return;
      }
      state.confirmLogout = false;
      post({ type: "logout_clear_session" });
      renderDrawer();
    });
    onClick("btn-reset-settings", () => {
      if (!state.confirmReset) {
        state.confirmReset = true;
        renderDrawer();
        return;
      }
      state.confirmReset = false;
      post({ type: "reset_settings" });
    });
    onClick("btn-check-upd", () => {
      state.updateLoading = true;
      renderDrawer();
      post({ type: "check_updates" });
    });
    onClick("btn-open-release", () => {
      if (state.updateResult?.url) post({ type: "open_external", url: state.updateResult.url });
    });
    onClick("btn-about-github", () => {
      post({ type: "open_external", url: "https://github.com/Ceyhee/YouDeck/releases" });
    });

    root.querySelectorAll("[data-lrc-sec]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const sec = parseFloat(btn.dataset.lrcSec);
        if (Number.isFinite(sec)) post({ type: "seek_video", seconds: sec });
      });
    });

    root.querySelectorAll("[data-codec]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { codecMode: b.dataset.codec } }))
    );
    root.querySelectorAll("[data-chatmode]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { performance: { liveChatMode: b.dataset.chatmode } } }))
    );
    root.querySelectorAll("[data-vfpreset]").forEach((b) =>
      b.addEventListener("click", () => {
        resetFilterBypassPreview();
        post({ type: "apply_video_filter_preset", presetId: b.dataset.vfpreset });
      })
    );
    root.querySelectorAll("[data-sb]").forEach((b) =>
      b.addEventListener("click", () => {
        const k = b.dataset.sb;
        const cur = Boolean(state.settings.sponsorBlock[k]);
        post({ type: "update_settings", patch: { sponsorBlock: { [k]: !cur } } });
      })
    );
    const selQ = root.querySelector("#sel-quality");
    if (selQ) {
      selQ.addEventListener("change", () => {
        post({ type: "update_settings", patch: { preferredQuality: selQ.value } });
        showToast("Resolusi YouTube diperbarui");
      });
    }
    const selMq = root.querySelector("#sel-music-quality");
    if (selMq) {
      selMq.addEventListener("change", () => {
        post({ type: "update_settings", patch: { music: { preferredVideoQuality: selMq.value } } });
        showToast("Resolusi Video YT Music diperbarui");
      });
    }
    const selUiFont = root.querySelector("#sel-ui-font");
    if (selUiFont) {
      selUiFont.addEventListener("change", () =>
        post({ type: "update_settings", patch: { appearance: { uiFontFamily: selUiFont.value } } })
      );
    }
    const selPageFont = root.querySelector("#sel-page-font");
    if (selPageFont) {
      selPageFont.addEventListener("change", () =>
        post({ type: "update_settings", patch: { appearance: { pageFontFamily: selPageFont.value } } })
      );
    }
    root.querySelectorAll("[data-gridcols]").forEach((b) =>
      b.addEventListener("click", () =>
        post({ type: "update_settings", patch: { appearance: { homeGridColumns: parseInt(b.dataset.gridcols, 10) } } })
      )
    );
    root.querySelectorAll("[data-startup-mode]").forEach((b) =>
      b.addEventListener("click", () =>
        post({ type: "update_settings", patch: { music: { startupMode: b.dataset.startupMode } } })
      )
    );
    root.querySelectorAll("[data-speed]").forEach((b) =>
      b.addEventListener("click", () =>
        post({ type: "update_settings", patch: { defaultPlaybackSpeed: Number(b.dataset.speed) } })
      )
    );
    root.querySelectorAll("[data-eqpreset]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "apply_eq_preset", presetId: b.dataset.eqpreset }))
    );
    root.querySelectorAll("[data-eqband]").forEach((inp) => {
      const sendBands = () => {
        const bands = Array.from(root.querySelectorAll("[data-eqband]")).map((el) => parseInt(el.value, 10));
        post({ type: "update_settings", patch: { audioEq: { enabled: true, activePreset: "custom", bandsDb: bands } } });
      };
      inp.addEventListener("input", () => {
        const idx = inp.dataset.eqband;
        const v = parseInt(inp.value, 10);
        const lbl = root.querySelector(`[data-eq-val="${idx}"]`);
        if (lbl) lbl.textContent = `${v >= 0 ? "+" : ""}${v}`;
        debounceCall("eq:bands", 65, sendBands);
      });
      inp.addEventListener("change", sendBands);
    });
    const bmSearch = root.querySelector("#bm-search");
    if (bmSearch) {
      bmSearch.addEventListener("input", () => {
        state.bookmarkFilter = bmSearch.value;
        renderBookmarksListOnly();
      });
    }
    root.querySelectorAll("[data-sleep-min]").forEach((b) =>
      b.addEventListener("click", () =>
        post({ type: "set_sleep_timer", minutes: parseInt(b.dataset.sleepMin, 10) })
      )
    );
    root.querySelectorAll("[data-theme]").forEach((b) =>
      b.addEventListener("click", () =>
        post({ type: "update_settings", patch: { appearance: { themePresetId: b.dataset.theme, useCustomColors: false } } })
      )
    );
    root.querySelectorAll("[data-color]").forEach((inp) =>
      inp.addEventListener("change", () =>
        post({ type: "update_settings", patch: { appearance: { useCustomColors: true, [inp.dataset.color]: inp.value.toUpperCase() } } })
      )
    );
    root.querySelectorAll("[data-layout]").forEach((b) =>
      b.addEventListener("click", () => {
        post({ type: "apply_layout_preset", presetId: b.dataset.layout });
        if (b.dataset.layout === "cinema-minimal") {
          showToast("Sinema Minimal aktif — tekan Ctrl+K kapan saja untuk membuka Pengaturan");
        }
      })
    );
    root.querySelectorAll("[data-glass]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { appearance: { glassStyle: b.dataset.glass } } }))
    );
    root.querySelectorAll("[data-winctrl]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { appearance: { windowControls: b.dataset.winctrl } } }))
    );
    root.querySelectorAll("[data-tbpos]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { appearance: { titleBarPosition: b.dataset.tbpos } } }))
    );
    root.querySelectorAll("[data-tbden]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { appearance: { titleBarDensity: b.dataset.tbden } } }))
    );
    root.querySelectorAll("[data-railpos]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { appearance: { railPosition: b.dataset.railpos } } }))
    );
    root.querySelectorAll("[data-drawerside]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { appearance: { drawerSide: b.dataset.drawerside } } }))
    );
    root.querySelectorAll("[data-dockstyle]").forEach((b) =>
      b.addEventListener("click", () => post({ type: "update_settings", patch: { appearance: { dockStyle: b.dataset.dockstyle } } }))
    );
    root.querySelectorAll("[data-dock-up]").forEach((b) =>
      b.addEventListener("click", () => reorderDock(parseInt(b.dataset.dockUp, 10), -1))
    );
    root.querySelectorAll("[data-dock-down]").forEach((b) =>
      b.addEventListener("click", () => reorderDock(parseInt(b.dataset.dockDown, 10), 1))
    );
    root.querySelectorAll("[data-dock-vis]").forEach((b) =>
      b.addEventListener("click", () => toggleDockVisibility(b.dataset.dockVis))
    );
  }

  function reorderDock(idx, delta) {
    const order = [...(state.settings.appearance.toolbar.dockOrder || [])];
    const target = idx + delta;
    if (target < 0 || target >= order.length) return;
    const tmp = order[idx];
    order[idx] = order[target];
    order[target] = tmp;
    post({ type: "update_settings", patch: { appearance: { toolbar: { dockOrder: order } } } });
  }

  function toggleDockVisibility(id) {
    const cur = new Set(state.settings.appearance.toolbar.hiddenDockItems || []);
    if (cur.has(id)) cur.delete(id);
    else cur.add(id);
    post({ type: "update_settings", patch: { appearance: { toolbar: { hiddenDockItems: Array.from(cur) } } } });
  }

  // === COMMAND PALETTE ===
  function buildPaletteItems(query) {
    const q = (query || "").trim().toLowerCase();
    const items = [
      { label: "Pengaturan YouTube · Pemutar & Resolusi", cat: "YouTube", run: () => openDrawerRoute("youtube:player", true) },
      { label: "Pengaturan YouTube · Filter Video & Warna", cat: "YouTube", run: () => openDrawerRoute("youtube:filters", true) },
      { label: "Pengaturan YouTube · Adblock & Filter Konten", cat: "YouTube", run: () => openDrawerRoute("youtube:adblock", true) },
      { label: "Pengaturan YT Music · Resolusi Video & Otomasi", cat: "YT Music", run: () => openDrawerRoute("music:settings", true) },
      { label: "YT Music · Lirik Sinkron (LrcLib)", cat: "YT Music", run: () => openDrawerRoute("music:lyrics", true) },
      { label: "Audio & EQ 10-Band Global + Sleep Timer", cat: "Global", run: () => openDrawerRoute("eq", true) },
      { label: "Performa, Ultra Eco & Live Chat Reducer", cat: "Sistem", run: () => openDrawerRoute("perf", true) },
      { label: "Bookmark Timestamp", cat: "Utilitas", run: () => openDrawerRoute("bookmarks", true) },
      { label: "Tema, Tata Letak & Kustomisasi Toolbar", cat: "Tampilan", run: () => openDrawerRoute("appearance", true) },
      { label: "Pengaturan Sistem, Akun & Tentang YouDeck", cat: "Sistem", run: () => openDrawerRoute("settings", true) },
      { label: "Beralih ke YouTube", cat: "Mode", run: () => { if (state.live.mode !== "youTube") post({ type: "switch_mode", mode: "youTube" }); } },
      { label: "Beralih ke YouTube Music", cat: "Mode", run: () => { if (state.live.mode !== "youTubeMusic") post({ type: "switch_mode", mode: "youTubeMusic" }); } },
      { label: "Toggle Selalu di Atas (Pin)", cat: "Jendela", run: () => post({ type: "toggle_always_on_top" }) },
      { label: "Toggle Mini Player (Ctrl+Shift+M)", cat: "Jendela", run: () => post({ type: "toggle_mini_player" }) },
      { label: "Toggle Mode Zen (Ctrl+Shift+T)", cat: "Jendela", run: () => post({ type: "toggle_zen" }) },
      { label: "Toggle Layar Penuh (F11)", cat: "Jendela", run: () => post({ type: "toggle_fullscreen" }) },
      { label: "Trim RAM Sekarang", cat: "Performa", run: () => post({ type: "trim_ram_now" }) },
      { label: "Ambil Screenshot Frame Video", cat: "Utilitas", run: () => post({ type: "capture_screenshot" }) },
      { label: "Salin URL + Timestamp", cat: "Utilitas", run: () => post({ type: "copy_url_with_timestamp" }) },
      { label: "Preset: Windows Rail Kiri", cat: "Layout", run: () => post({ type: "apply_layout_preset", presetId: "windows-rail" }) },
      { label: "Preset: macOS Dock Bawah", cat: "Layout", run: () => post({ type: "apply_layout_preset", presetId: "macos-bottom" }) },
      { label: "Preset: Studio Dock Kanan", cat: "Layout", run: () => post({ type: "apply_layout_preset", presetId: "studio-right" }) },
      { label: "Preset: Sinema Minimal", cat: "Layout", run: () => post({ type: "apply_layout_preset", presetId: "cinema-minimal" }) }
    ];
    for (const t of state.presets || []) {
      items.push({
        label: `Tema: ${t.label}`,
        cat: "Tema",
        run: () => post({ type: "update_settings", patch: { appearance: { themePresetId: t.id, useCustomColors: false } } })
      });
    }
    const filtered = q ? items.filter((it) => `${it.label} ${it.cat}`.toLowerCase().includes(q)) : items;
    if (q) {
      filtered.push({
        label: `Cari / Buka "${query.trim()}"`,
        cat: "Navigasi",
        run: () => post({ type: "navigate_url", urlOrQuery: query.trim() })
      });
    }
    return filtered.slice(0, 14);
  }

  let currentPaletteItems = [];
  function renderPaletteList() {
    const inp = document.getElementById("palette-input");
    currentPaletteItems = buildPaletteItems(inp.value);
    if (state.paletteIndex >= currentPaletteItems.length) {
      state.paletteIndex = Math.max(0, currentPaletteItems.length - 1);
    }
    const list = document.getElementById("palette-list");
    list.innerHTML = currentPaletteItems
      .map((it, idx) => `<button class="palette-item ${idx === state.paletteIndex ? "selected" : ""}" type="button" role="option" aria-selected="${idx === state.paletteIndex}" data-pidx="${idx}">
        <span>${escapeHtml(it.label)}</span>
        <span class="p-cat">${escapeHtml(it.cat)}</span>
      </button>`)
      .join("");
    list.querySelectorAll("[data-pidx]").forEach((btn) => {
      btn.addEventListener("mouseenter", () => {
        state.paletteIndex = parseInt(btn.dataset.pidx, 10);
        updatePaletteSelectionVisual();
      });
      btn.addEventListener("click", () => {
        const item = currentPaletteItems[parseInt(btn.dataset.pidx, 10)];
        togglePalette(false);
        if (item) item.run();
      });
    });
  }

  function updatePaletteSelectionVisual() {
    const list = document.getElementById("palette-list");
    if (!list) return;
    list.querySelectorAll("[data-pidx]").forEach((btn) => {
      const idx = parseInt(btn.dataset.pidx, 10);
      const isSel = idx === state.paletteIndex;
      btn.classList.toggle("selected", isSel);
      btn.setAttribute("aria-selected", String(isSel));
      if (isSel) btn.scrollIntoView({ block: "nearest" });
    });
  }

  function togglePalette(forceOpen) {
    const next = typeof forceOpen === "boolean" ? forceOpen : !state.paletteOpen;
    state.paletteOpen = next;
    state.paletteIndex = 0;
    const el = document.getElementById("command-palette");
    el.classList.toggle("open", next);
    el.setAttribute("aria-hidden", String(!next));
    if (next) {
      const inp = document.getElementById("palette-input");
      inp.value = "";
      renderPaletteList();
      setTimeout(() => inp.focus(), 10);
    } else {
      post({ type: "focus_content" });
    }
    scheduleRectNotify();
  }

  // === TOAST ===
  let toastTimer = null;
  function showToast(text) {
    const el = document.getElementById("toast-pill");
    if (!el) return;
    el.textContent = text;
    el.classList.add("show");
    if (toastTimer) clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove("show"), 2600);
  }

  // === CONTENT SLOT RECT SYNC ===
  let rectRaf = 0;
  function notifyContentRect(force) {
    const slot = document.getElementById("content-slot");
    if (!slot) return;
    const r = slot.getBoundingClientRect();
    const x = Math.round(r.left);
    const y = Math.round(r.top);
    const w = Math.round(r.width);
    const h = Math.round(r.height);
    const vis = w > 12 && h > 12;
    const sig = `${x},${y},${w},${h},${vis}`;
    if (!force && sig === state.lastRectSig) return;
    state.lastRectSig = sig;
    post({ type: "set_content_rect", x, y, width: w, height: h, visible: vis });
  }

  function scheduleRectNotify(force) {
    if (rectRaf) cancelAnimationFrame(rectRaf);
    rectRaf = requestAnimationFrame(() => {
      rectRaf = 0;
      notifyContentRect(force);
    });
  }

  // === GLOBAL WIREUP ===
  function wireGlobalControls() {
    initStaticIcons();

    const searchInp = document.getElementById("search-input");
    searchInp.addEventListener("keydown", (ev) => {
      if (ev.key === "Enter" && searchInp.value.trim()) {
        post({ type: "navigate_url", urlOrQuery: searchInp.value.trim() });
        searchInp.blur();
        post({ type: "focus_content" });
      } else if (ev.key === "Escape") {
        searchInp.blur();
        post({ type: "focus_content" });
      }
    });

    document.getElementById("btn-palette-hint").addEventListener("click", (e) => {
      e.stopPropagation();
      togglePalette();
    });
    document.getElementById("btn-search-compact").addEventListener("click", (e) => {
      e.stopPropagation();
      togglePalette(true);
    });

    // Titlebar drag with movement threshold + reliable double-click maximize
    const titlebar = document.getElementById("titlebar");
    const INTERACTIVE_SEL = "button, input, a, select, textarea, .search-pill, .mode-pill, .stat-pill, .window-controls";
    let dragPending = null;

    titlebar.addEventListener("mousedown", (ev) => {
      if (ev.button !== 0 || ev.detail !== 1) {
        dragPending = null;
        return;
      }
      if (ev.target.closest(INTERACTIVE_SEL)) return;
      dragPending = { x: ev.screenX, y: ev.screenY };
    });

    window.addEventListener("mousemove", (ev) => {
      if (!dragPending) return;
      if ((ev.buttons & 1) === 0) {
        dragPending = null;
        return;
      }
      if (Math.hypot(ev.screenX - dragPending.x, ev.screenY - dragPending.y) >= 4) {
        dragPending = null;
        post({ type: "start_drag" });
      }
    });

    window.addEventListener("mouseup", () => {
      dragPending = null;
    });

    titlebar.addEventListener("dblclick", (ev) => {
      dragPending = null;
      if (ev.target.closest(INTERACTIVE_SEL)) return;
      post({ type: "win_maximize_toggle" });
    });

    document.getElementById("drawer-close").addEventListener("click", () => {
      resetFilterBypassPreview();
      state.activeDrawer = null;
      renderDrawer();
      renderDock();
      scheduleRectNotify();
    });

    document.getElementById("palette-close").addEventListener("click", () => togglePalette(false));
    const pInp = document.getElementById("palette-input");
    pInp.addEventListener("input", () => {
      state.paletteIndex = 0;
      renderPaletteList();
    });
    pInp.addEventListener("keydown", (ev) => {
      if (ev.key === "Escape") {
        ev.preventDefault();
        togglePalette(false);
      } else if (ev.key === "ArrowDown") {
        ev.preventDefault();
        if (currentPaletteItems.length) {
          state.paletteIndex = (state.paletteIndex + 1) % currentPaletteItems.length;
          updatePaletteSelectionVisual();
        }
      } else if (ev.key === "ArrowUp") {
        ev.preventDefault();
        if (currentPaletteItems.length) {
          state.paletteIndex = (state.paletteIndex - 1 + currentPaletteItems.length) % currentPaletteItems.length;
          updatePaletteSelectionVisual();
        }
      } else if (ev.key === "Enter" && currentPaletteItems.length) {
        ev.preventDefault();
        const chosen = currentPaletteItems[state.paletteIndex] || currentPaletteItems[0];
        togglePalette(false);
        if (chosen) chosen.run();
      }
    });

    // Global Escape & click-outside dismiss for overlays
    document.addEventListener("keydown", (ev) => {
      if (ev.key !== "Escape") return;
      if (state.paletteOpen) {
        ev.preventDefault();
        togglePalette(false);
      } else if (state.quickMenuOpen) {
        state.quickMenuOpen = false;
        syncQuickMenu();
      } else if (state.activeDrawer) {
        resetFilterBypassPreview();
        state.activeDrawer = null;
        renderDrawer();
        renderDock();
        scheduleRectNotify();
      }
    });

    document.addEventListener("click", (ev) => {
      if (state.quickMenuOpen && !ev.target.closest("#dock-quick-menu") && !ev.target.closest("#dock-grip-btn")) {
        state.quickMenuOpen = false;
        syncQuickMenu();
      }
    });

    document.querySelectorAll("#music-bar [data-cmd]").forEach((btn) => {
      btn.addEventListener("click", () => post({ type: "player_cmd", fnName: btn.dataset.cmd, args: [] }));
    });
    document.getElementById("music-lyrics-btn").addEventListener("click", () => openDrawerRoute("music:lyrics", true));

    document.querySelectorAll("#dock-quick-menu [data-dock-pos]").forEach((btn) => {
      btn.addEventListener("click", () => {
        post({ type: "update_settings", patch: { appearance: { railPosition: btn.dataset.dockPos } } });
        state.quickMenuOpen = false;
        syncQuickMenu();
      });
    });
    document.getElementById("dock-compact-toggle").addEventListener("click", () => {
      const cur = Boolean(state.settings?.appearance?.dockCompact);
      post({ type: "update_settings", patch: { appearance: { dockCompact: !cur } } });
    });
    document.getElementById("dock-open-appearance").addEventListener("click", () => {
      state.quickMenuOpen = false;
      syncQuickMenu();
      toggleDrawer("appearance");
    });

    const ro = new ResizeObserver(() => scheduleRectNotify());
    ro.observe(document.getElementById("content-slot"));
    window.addEventListener("resize", () => scheduleRectNotify(true));
  }

  // === HOST MESSAGE BRIDGE ===
  window.__YOUDECK_CHROME__ = {
    receive(msg) {
      if (!msg || typeof msg !== "object") return;
      switch (msg.type) {
        case "init":
          state.settings = msg.settings;
          state.presets = msg.presets || [];
          state.palette = msg.palette;
          state.bookmarks = msg.bookmarks || [];
          state.extensionsLoaded = msg.extensionsLoaded || 0;
          state.uBlockLoaded = Boolean(msg.uBlockLoaded);
          state.versions = msg.versions || state.versions;
          applyThemeCssVars(true);
          renderTitlebarStructure(true);
          renderDock();
          renderMusicBar();
          renderDrawer();
          scheduleRectNotify(true);
          break;
        case "settingsUpdated": {
          state.settings = msg.settings;
          if (msg.palette) state.palette = msg.palette;
          applyThemeCssVars(false);
          renderTitlebarStructure(false);
          renderDock();
          renderMusicBar();
          const active = document.activeElement;
          const drawerBody = document.getElementById("drawer-body");
          const editingTextOrRange = Boolean(
            active &&
              drawerBody &&
              drawerBody.contains(active) &&
              active.matches('input[type="text"], input[type="search"], input[type="range"], textarea')
          );
          if (editingTextOrRange) {
            syncDrawerControlsInPlace();
          } else {
            renderDrawer();
          }
          scheduleRectNotify();
          break;
        }
        case "bookmarksUpdated":
          state.bookmarks = msg.bookmarks || [];
          if (state.activeDrawer === "bookmarks") renderBookmarksListOnly();
          break;
        case "state": {
          const prevMini = state.live.isMini;
          const prevZen = state.live.isZen;
          const prevUrl = state.live.url;
          Object.assign(state.live, msg);
          if (typeof msg.extensionsLoaded === "number") {
            state.extensionsLoaded = msg.extensionsLoaded;
          }
          if (prevUrl && msg.url && prevUrl !== msg.url) {
            state.filterBypassPreview = false;
          }
          if ((state.live.isMini && !prevMini) || (state.live.isZen && !prevZen)) {
            if (state.paletteOpen) togglePalette(false);
            if (state.quickMenuOpen) {
              state.quickMenuOpen = false;
              syncQuickMenu();
            }
          }
          if (prevMini !== state.live.isMini || prevZen !== state.live.isZen) {
            applyThemeCssVars(false);
            scheduleRectNotify(true);
          }
          updateTitlebarLiveState();
          renderMusicBar();
          updateDrawerLiveMetrics();
          break;
        }
        case "toast":
          showToast(msg.text || "");
          break;
        case "openDrawer":
          openDrawerRoute(msg.drawerId || null, true);
          break;
        case "openPalette":
          togglePalette(true);
          break;
        case "togglePalette":
          togglePalette();
          break;
        case "setZen":
          state.live.isZen = Boolean(msg.enabled);
          if (state.live.isZen && state.paletteOpen) togglePalette(false);
          applyThemeCssVars(false);
          scheduleRectNotify(true);
          break;
        case "syncLayout":
          scheduleRectNotify(true);
          break;
        case "lyrics":
          state.lyricsLoading = false;
          state.lyrics = msg.payload || null;
          state.lastActiveLyricIdx = -1;
          if (state.activeDrawer === "music" && state.activeSubTab.music === "lyrics") renderDrawer();
          break;
        case "updateCheck":
          state.updateLoading = false;
          state.updateResult = msg.payload || null;
          if (state.activeDrawer === "settings") renderDrawer();
          break;
      }
    }
  };

  document.addEventListener("DOMContentLoaded", () => {
    wireGlobalControls();
    post({ type: "chrome_ready" });
    scheduleRectNotify(true);
  });
})();
