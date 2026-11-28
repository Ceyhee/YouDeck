(function () {
  "use strict";

  const core = globalThis.__YTLITE_CORE__;
  if (!core || !core.isYouTubeAppHostname(location.hostname)) {
    return;
  }

  if (window.__YTLITE_LOADED__) {
    return;
  }
  window.__YTLITE_LOADED__ = true;

  let cfg = Object.assign(
    {
      adblockEnabled: true,
      forceH264: true,
      disableVisualBloat: true,
      hideShorts: false,
      focusMode: false,
      sponsorBlockEnabled: false
    },
    window.__YTLITE_CONFIG__ || {}
  );

  // 1. Force H.264 / disable heavy VP9 & AV1 software decode on YouTube
  if (typeof MediaSource !== "undefined" && typeof MediaSource.isTypeSupported === "function") {
    const origIsTypeSupported = MediaSource.isTypeSupported.bind(MediaSource);
    MediaSource.isTypeSupported = function (mimeType) {
      if (!core.shouldAllowMediaType(mimeType, cfg.forceH264)) {
        return false;
      }
      return origIsTypeSupported(mimeType);
    };
  }

  if (typeof HTMLMediaElement !== "undefined" && HTMLMediaElement.prototype.canPlayType) {
    const origCanPlayType = HTMLMediaElement.prototype.canPlayType;
    HTMLMediaElement.prototype.canPlayType = function (mimeType) {
      if (!core.shouldAllowMediaType(mimeType, cfg.forceH264)) {
        return "";
      }
      return origCanPlayType.call(this, mimeType);
    };
  }

  // 2. Hook ytInitialPlayerResponse & ytInitialData before player initialization
  function definePrunedGlobal(propName) {
    try {
      let stored = propName in window ? window[propName] : undefined;
      if (stored && cfg.adblockEnabled) {
        core.pruneYouTubePayload(stored);
      }

      Object.defineProperty(window, propName, {
        configurable: true,
        enumerable: true,
        get() {
          return stored;
        },
        set(nextValue) {
          stored = cfg.adblockEnabled ? core.pruneYouTubePayload(nextValue) : nextValue;
        }
      });
    } catch {
      // Ignore if host already sealed property.
    }
  }

  definePrunedGlobal("ytInitialPlayerResponse");
  definePrunedGlobal("ytInitialData");

  // 3. Wrap fetch & XHR ONLY for YouTube player/next/browse APIs
  const YT_API_RE = /\/youtubei\/v1\/(player|next|browse|search)(?:[/?]|$)/i;

  if (typeof window.fetch === "function") {
    const origFetch = window.fetch;
    window.fetch = async function (input, init) {
      const response = await origFetch.apply(this, arguments);
      if (!cfg.adblockEnabled) {
        return response;
      }

      const url = typeof input === "string" ? input : input && input.url ? input.url : "";
      if (!YT_API_RE.test(url)) {
        return response;
      }

      try {
        const text = await response.clone().text();
        const parsed = JSON.parse(text);
        core.pruneYouTubePayload(parsed);
        return new Response(JSON.stringify(parsed), {
          status: response.status,
          statusText: response.statusText,
          headers: new Headers(response.headers)
        });
      } catch {
        return response;
      }
    };
  }

  if (typeof XMLHttpRequest !== "undefined") {
    const origOpen = XMLHttpRequest.prototype.open;
    const origSend = XMLHttpRequest.prototype.send;

    XMLHttpRequest.prototype.open = function (method, url) {
      this.__ytliteUrl = typeof url === "string" ? url : String(url || "");
      return origOpen.apply(this, arguments);
    };

    XMLHttpRequest.prototype.send = function () {
      if (cfg.adblockEnabled && this.__ytliteUrl && YT_API_RE.test(this.__ytliteUrl)) {
        this.addEventListener("readystatechange", function onReadyState() {
          if (this.readyState !== 4) {
            return;
          }
          try {
            const respType = this.responseType;
            if (respType === "json" && this.response && typeof this.response === "object") {
              core.pruneYouTubePayload(this.response);
            } else if ((respType === "" || respType === "text") && typeof this.responseText === "string") {
              const parsed = JSON.parse(this.responseText);
              core.pruneYouTubePayload(parsed);
              const serialized = JSON.stringify(parsed);
              Object.defineProperty(this, "responseText", { configurable: true, get: () => serialized });
              Object.defineProperty(this, "response", { configurable: true, get: () => serialized });
            }
          } catch {
            // Fall back silently to untouched response.
          }
        });
      }
      return origSend.apply(this, arguments);
    };
  }

  // 4. Dynamic CSS rules for Adblock, Anti-Lag, Hide Shorts, and Focus Mode
  function buildCssText(currentCfg) {
    const parts = [];

    if (currentCfg.adblockEnabled) {
      parts.push(`
        ytd-ad-slot-renderer,
        ytd-in-feed-ad-layout-renderer,
        ytd-promoted-sparkles-web-renderer,
        ytd-promoted-sparkles-text-search-renderer,
        ytd-banner-promo-renderer,
        ytd-statement-banner-renderer,
        ytd-display-ad-renderer,
        ytd-action-companion-ad-renderer,
        ytd-compact-promoted-item-renderer,
        ytd-promoted-video-renderer,
        ytd-merch-shelf-renderer,
        #masthead-ad,
        #player-ads,
        .ytp-ad-overlay-container,
        .ytp-ad-module,
        .ytp-ad-image-overlay,
        ytd-enforcement-message-view-model,
        tp-yt-paper-dialog:has(ytd-enforcement-message-view-model),
        ytd-rich-item-renderer:has(ytd-ad-slot-renderer),
        ytd-rich-section-renderer:has(ytd-statement-banner-renderer) {
          display: none !important;
        }
      `);
    }

    if (currentCfg.disableVisualBloat) {
      parts.push(`
        #cinematics,
        #cinematics canvas,
        .ytp-cinematics-canvas,
        ytd-video-preview,
        #video-preview,
        ytd-moving-thumbnail-renderer {
          display: none !important;
          pointer-events: none !important;
        }
        ytd-app,
        ytd-browse,
        ytd-rich-grid-renderer,
        ytd-rich-item-renderer,
        ytd-compact-video-renderer,
        tp-yt-app-drawer,
        #masthead-container {
          transition: none !important;
          animation: none !important;
          backdrop-filter: none !important;
          -webkit-backdrop-filter: none !important;
          box-shadow: none !important;
        }
      `);
    }

    if (currentCfg.hideShorts) {
      parts.push(`
        ytd-reel-shelf-renderer,
        ytd-rich-shelf-renderer[is-shorts],
        ytd-guide-entry-renderer:has(a[title="Shorts"]),
        ytd-mini-guide-entry-renderer[aria-label="Shorts"],
        ytd-video-renderer:has(a[href^="/shorts/"]),
        ytd-rich-item-renderer:has(a[href^="/shorts/"]) {
          display: none !important;
        }
      `);
    }

    if (currentCfg.focusMode) {
      parts.push(`
        ytd-watch-flexy #secondary,
        ytd-watch-flexy #related,
        ytd-watch-flexy #comments,
        ytd-watch-flexy #chat-container {
          display: none !important;
        }
      `);
    }

    return parts.join("\n");
  }

  function ensureStyleElement() {
    let styleEl = document.getElementById("ytlite-style");
    if (!styleEl) {
      const target = document.head || document.documentElement;
      if (!target) {
        return null;
      }
      styleEl = document.createElement("style");
      styleEl.id = "ytlite-style";
      target.appendChild(styleEl);
    }
    styleEl.textContent = buildCssText(cfg);
    return styleEl;
  }

  window.__YTLITE_APPLY_CONFIG__ = function (nextCfg) {
    if (nextCfg && typeof nextCfg === "object") {
      cfg = Object.assign({}, cfg, nextCfg);
    }
    ensureStyleElement();
    if (cfg.sponsorBlockEnabled) {
      scheduleSponsorLookup();
    }
  };

  if (document.documentElement) {
    ensureStyleElement();
  }
  document.addEventListener("DOMContentLoaded", ensureStyleElement, { once: true });

  // 5. Lightweight MutationObserver fallback ad-skipper (#movie_player class only)
  let playerObserver = null;
  let observedPlayer = null;
  let savedMuteState = null;

  function checkPlayerAdState() {
    if (!observedPlayer) {
      return;
    }

    const video = observedPlayer.querySelector("video");
    const isAdShowing = observedPlayer.classList.contains("ad-showing");

    if (isAdShowing && cfg.adblockEnabled) {
      if (video) {
        if (savedMuteState === null) {
          savedMuteState = video.muted;
        }
        video.muted = true;
        if (Number.isFinite(video.duration) && video.duration > 0 && video.currentTime < video.duration - 0.1) {
          video.currentTime = video.duration - 0.1;
        }
      }
      const skipBtn = observedPlayer.querySelector(
        ".ytp-skip-ad-button, .ytp-ad-skip-button-modern, .ytp-ad-skip-button"
      );
      if (skipBtn && typeof skipBtn.click === "function") {
        skipBtn.click();
      }
    } else if (!isAdShowing && savedMuteState !== null) {
      if (video) {
        video.muted = savedMuteState;
      }
      savedMuteState = null;
    }
  }

  function attachPlayerObserver() {
    const player = document.getElementById("movie_player");
    if (!player || player === observedPlayer) {
      return;
    }

    if (playerObserver) {
      playerObserver.disconnect();
    }

    observedPlayer = player;
    playerObserver = new MutationObserver(checkPlayerAdState);
    playerObserver.observe(player, {
      attributes: true,
      attributeFilter: ["class"]
    });
    checkPlayerAdState();
  }

  // 6. Opt-in SponsorBlock with SHA-256 4-char prefix lookup & subtle corner toast
  const sponsorCache = new Map();
  let activeVideoId = null;
  let lastSkippedSegmentKey = null;

  async function sha256Prefix4(text) {
    const data = new TextEncoder().encode(text);
    const hashBuffer = await crypto.subtle.digest("SHA-256", data);
    const bytes = new Uint8Array(hashBuffer);
    let hex = "";
    for (let i = 0; i < 2; i++) {
      hex += bytes[i].toString(16).padStart(2, "0");
    }
    return hex;
  }

  function showToast(text) {
    const parent = document.fullscreenElement || document.getElementById("movie_player") || document.body;
    if (!parent) {
      return;
    }
    let toast = document.getElementById("ytlite-toast");
    if (!toast) {
      toast = document.createElement("div");
      toast.id = "ytlite-toast";
      toast.style.cssText =
        "position:fixed;right:20px;bottom:24px;z-index:2147483647;background:rgba(18,18,18,0.92);color:#f1f1f1;border:1px solid #333;border-radius:6px;padding:6px 12px;font:12px/1.4 'Segoe UI',sans-serif;pointer-events:none;";
    }
    if (toast.parentElement !== parent) {
      parent.appendChild(toast);
    }
    toast.textContent = text;
    toast.style.display = "block";
    clearTimeout(toast.__hideTimer);
    toast.__hideTimer = setTimeout(() => {
      toast.style.display = "none";
    }, 2000);
  }

  async function loadSponsorSegments(videoId) {
    if (!cfg.sponsorBlockEnabled || !videoId || sponsorCache.has(videoId)) {
      return;
    }
    try {
      const prefix = await sha256Prefix4(videoId);
      const cats = encodeURIComponent(JSON.stringify(["sponsor", "selfpromo"]));
      const resp = await fetch(`https://sponsor.ajay.app/api/skipSegments/${prefix}?categories=${cats}`);
      if (!resp.ok) {
        sponsorCache.set(videoId, []);
        return;
      }
      const list = await resp.json();
      const matched = Array.isArray(list) ? list.find((item) => item && item.videoID === videoId) : null;
      if (sponsorCache.size >= 50) {
        const oldestKey = sponsorCache.keys().next().value;
        sponsorCache.delete(oldestKey);
      }
      sponsorCache.set(videoId, matched && Array.isArray(matched.segments) ? matched.segments : []);
    } catch {
      sponsorCache.set(videoId, []);
    }
  }

  function scheduleSponsorLookup() {
    const vid = core.extractVideoIdFromUrl(location.href);
    if (vid !== activeVideoId) {
      activeVideoId = vid;
      lastSkippedSegmentKey = null;
    }
    if (cfg.sponsorBlockEnabled && vid) {
      loadSponsorSegments(vid);
    }
  }

  document.addEventListener(
    "timeupdate",
    function (ev) {
      if (!cfg.sponsorBlockEnabled || !activeVideoId) {
        return;
      }
      const target = ev.target;
      if (!(target instanceof HTMLVideoElement)) {
        return;
      }
      const segments = sponsorCache.get(activeVideoId);
      if (!segments || segments.length === 0) {
        return;
      }
      const active = core.findActiveSponsorSegment(segments, target.currentTime);
      if (!active) {
        return;
      }
      const segKey = `${activeVideoId}:${active.segment[0]}-${active.segment[1]}`;
      if (lastSkippedSegmentKey === segKey) {
        return;
      }
      lastSkippedSegmentKey = segKey;
      target.currentTime = active.segment[1];
      showToast("Sponsor dilewati");
    },
    true
  );

  // 7. Playback state bridge for Tray Idle Suspend
  let lastPostedPlaying = null;

  function isAnyVideoPlaying() {
    const videos = document.querySelectorAll("video");
    for (let i = 0; i < videos.length; i++) {
      const v = videos[i];
      if (!v.paused && !v.ended && v.readyState > 2) {
        return true;
      }
    }
    return false;
  }

  window.__YTLITE_IS_PLAYING__ = isAnyVideoPlaying;

  function postPlaybackState() {
    const playing = isAnyVideoPlaying();
    if (playing === lastPostedPlaying) {
      return;
    }
    lastPostedPlaying = playing;
    try {
      if (window.chrome && window.chrome.webview) {
        window.chrome.webview.postMessage({ type: "playback", playing });
      }
    } catch {
      // Ignore host postMessage failures.
    }
  }

  ["play", "playing", "pause", "ended", "emptied"].forEach((evtName) => {
    document.addEventListener(
      evtName,
      function (ev) {
        if (ev.target instanceof HTMLMediaElement) {
          postPlaybackState();
        }
      },
      true
    );
  });

  function onPageOrNavReady() {
    ensureStyleElement();
    attachPlayerObserver();
    scheduleSponsorLookup();
    postPlaybackState();
  }

  document.addEventListener("DOMContentLoaded", onPageOrNavReady);
  window.addEventListener("yt-navigate-finish", onPageOrNavReady);
})();
