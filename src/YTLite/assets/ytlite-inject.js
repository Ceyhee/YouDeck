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
      codecMode: "vp9",
      forceH264: false,
      disableVisualBloat: true,
      preferredQuality: "auto",
      volumeBoostPercent: 100,
      defaultPlaybackSpeed: 1.0,
      autoTheaterMode: false,
      hideYouTubeMiniGuide: true,
      hideShorts: false,
      focusMode: false,
      sponsorBlockEnabled: false,
      sponsorBlockCategories: ["sponsor", "selfpromo"],
      videoFilters: {
        enabled: true,
        sharpen: 0,
        brightness: 100,
        contrast: 100,
        saturation: 100,
        gamma: 100,
        warmth: 0,
        hue: 0,
        grayscale: 0
      },
      contentFilters: {
        hideShorts: false,
        hideEndscreenCards: false,
        hideMixes: false,
        hideMerchAndJoin: false,
        hideComments: false,
        hideLiveChat: false,
        focusMode: false,
        returnYouTubeDislike: false,
        blockedTerms: [],
        customCss: ""
      }
    },
    window.__YTLITE_CONFIG__ || {}
  );

  let previewBypass = false;
  let pendingBlockedDelta = 0;
  let statsTimer = null;

  function postToHost(payload) {
    try {
      if (window.chrome && window.chrome.webview) {
        window.chrome.webview.postMessage(payload);
      }
    } catch {
      // Ignore host postMessage failures.
    }
  }

  function recordPrunedAds(count) {
    if (!count || count <= 0) {
      return;
    }
    pendingBlockedDelta += count;
    if (!statsTimer) {
      statsTimer = setTimeout(() => {
        statsTimer = null;
        if (pendingBlockedDelta > 0) {
          const delta = pendingBlockedDelta;
          pendingBlockedDelta = 0;
          postToHost({ type: "stats", blockedDelta: delta });
        }
      }, 600);
    }
  }

  function getActiveCodecMode() {
    if (typeof cfg.codecMode === "string" && cfg.codecMode) {
      return cfg.codecMode;
    }
    return cfg.forceH264 ? "h264" : "vp9";
  }

  function getContentFilters() {
    return cfg.contentFilters || {};
  }

  function getBlockedTerms() {
    const cf = getContentFilters();
    return Array.isArray(cf.blockedTerms) ? cf.blockedTerms : [];
  }

  function runPayloadPrune(obj) {
    if (!obj || typeof obj !== "object") {
      return obj;
    }
    const stats = { prunedCount: 0 };
    const terms = getBlockedTerms();
    if (cfg.adblockEnabled || terms.length > 0) {
      core.pruneYouTubePayload(obj, {
        blockedTerms: terms,
        stats
      });
      if (stats.prunedCount > 0) {
        recordPrunedAds(stats.prunedCount);
      }
    }
    return obj;
  }

  // 1. 3-Tier Video Codec Selector (Balanced VP9 default, Best Auto, Lite H.264)
  if (typeof MediaSource !== "undefined" && typeof MediaSource.isTypeSupported === "function") {
    const origIsTypeSupported = MediaSource.isTypeSupported.bind(MediaSource);
    MediaSource.isTypeSupported = function (mimeType) {
      if (!core.shouldAllowMediaType(mimeType, getActiveCodecMode())) {
        return false;
      }
      return origIsTypeSupported(mimeType);
    };
  }

  if (typeof HTMLMediaElement !== "undefined" && HTMLMediaElement.prototype.canPlayType) {
    const origCanPlayType = HTMLMediaElement.prototype.canPlayType;
    HTMLMediaElement.prototype.canPlayType = function (mimeType) {
      if (!core.shouldAllowMediaType(mimeType, getActiveCodecMode())) {
        return "";
      }
      return origCanPlayType.call(this, mimeType);
    };
  }

  // 2. Hook ytInitialPlayerResponse & ytInitialData before player initialization
  function definePrunedGlobal(propName) {
    try {
      let stored = propName in window ? window[propName] : undefined;
      if (stored) {
        runPayloadPrune(stored);
      }

      Object.defineProperty(window, propName, {
        configurable: true,
        enumerable: true,
        get() {
          return stored;
        },
        set(nextValue) {
          stored = runPayloadPrune(nextValue);
        }
      });
    } catch {
      // Ignore if host sealed property.
    }
  }

  definePrunedGlobal("ytInitialPlayerResponse");
  definePrunedGlobal("ytInitialData");

  // 3. Wrap fetch & XHR ONLY for YouTube player/next/browse/search APIs
  const YT_API_RE = /\/youtubei\/v1\/(player|next|browse|search)(?:[/?]|$)/i;

  if (typeof window.fetch === "function") {
    const origFetch = window.fetch;
    window.fetch = async function (input, init) {
      const response = await origFetch.apply(this, arguments);
      const url = typeof input === "string" ? input : input && input.url ? input.url : "";
      if (!YT_API_RE.test(url)) {
        return response;
      }

      if (!cfg.adblockEnabled && getBlockedTerms().length === 0) {
        return response;
      }

      try {
        const text = await response.clone().text();
        const parsed = JSON.parse(text);
        runPayloadPrune(parsed);
        const headers = new Headers(response.headers);
        headers.delete("content-length");
        headers.delete("content-encoding");
        return new Response(JSON.stringify(parsed), {
          status: response.status,
          statusText: response.statusText,
          headers
        });
      } catch {
        return response;
      }
    };
  }

  if (typeof XMLHttpRequest !== "undefined") {
    const origOpen = XMLHttpRequest.prototype.open;

    XMLHttpRequest.prototype.open = function (method, url) {
      this.__ytliteUrl = typeof url === "string" ? url : String(url || "");
      if (!this.__ytliteHooked) {
        this.__ytliteHooked = true;
        this.addEventListener("readystatechange", function onReadyState() {
          if (this.readyState !== 4) {
            return;
          }
          if (!this.__ytliteUrl || !YT_API_RE.test(this.__ytliteUrl)) {
            return;
          }
          if (!cfg.adblockEnabled && getBlockedTerms().length === 0) {
            return;
          }
          try {
            const respType = this.responseType;
            if (respType === "json" && this.response && typeof this.response === "object") {
              runPayloadPrune(this.response);
            } else if ((respType === "" || respType === "text") && typeof this.responseText === "string") {
              const parsed = JSON.parse(this.responseText);
              runPayloadPrune(parsed);
              const serialized = JSON.stringify(parsed);
              Object.defineProperty(this, "responseText", { configurable: true, get: () => serialized });
              Object.defineProperty(this, "response", { configurable: true, get: () => serialized });
            }
          } catch {
            // Fall back silently.
          }
        });
      }
      return origOpen.apply(this, arguments);
    };
  }

  // 4. SVG Filter Graph (Trusted-Types Safe via createElementNS) & Dynamic CSS
  const SVG_NS = "http://www.w3.org/2000/svg";

  function ensureSvgFilters() {
    const vf = cfg.videoFilters || {};
    const kernel = core.buildSharpenKernelMatrix(Number(vf.sharpen) || 0);
    const gammaVal = Number.isFinite(vf.gamma) ? vf.gamma : 100;
    const exponent = (100 / Math.max(40, gammaVal)).toFixed(3);

    let svg = document.getElementById("ytlite-svg-filters");
    if (!svg) {
      const parent = document.head || document.documentElement;
      if (!parent) {
        return null;
      }
      svg = document.createElementNS(SVG_NS, "svg");
      svg.setAttribute("id", "ytlite-svg-filters");
      svg.setAttribute("width", "0");
      svg.setAttribute("height", "0");
      svg.setAttribute("aria-hidden", "true");
      svg.style.cssText = "position:fixed;left:-9999px;top:-9999px;pointer-events:none;";

      const sharpenFilter = document.createElementNS(SVG_NS, "filter");
      sharpenFilter.setAttribute("id", "ytlite-sharpen");
      const convolve = document.createElementNS(SVG_NS, "feConvolveMatrix");
      convolve.setAttribute("id", "ytlite-sharpen-matrix");
      convolve.setAttribute("order", "3");
      convolve.setAttribute("preserveAlpha", "true");
      convolve.setAttribute("kernelMatrix", "0 0 0 0 1 0 0 0 0");
      sharpenFilter.appendChild(convolve);

      const gammaFilter = document.createElementNS(SVG_NS, "filter");
      gammaFilter.setAttribute("id", "ytlite-gamma");
      const transfer = document.createElementNS(SVG_NS, "feComponentTransfer");
      ["r", "g", "b"].forEach((ch) => {
        const fn = document.createElementNS(SVG_NS, `feFunc${ch.toUpperCase()}`);
        fn.setAttribute("id", `ytlite-gamma-${ch}`);
        fn.setAttribute("type", "gamma");
        fn.setAttribute("exponent", "1.000");
        transfer.appendChild(fn);
      });
      gammaFilter.appendChild(transfer);

      svg.appendChild(sharpenFilter);
      svg.appendChild(gammaFilter);
      parent.appendChild(svg);
    }

    const matrixEl = document.getElementById("ytlite-sharpen-matrix");
    if (matrixEl) {
      matrixEl.setAttribute("kernelMatrix", kernel || "0 0 0 0 1 0 0 0 0");
    }

    ["r", "g", "b"].forEach((ch) => {
      const fnEl = document.getElementById(`ytlite-gamma-${ch}`);
      if (fnEl) {
        fnEl.setAttribute("exponent", exponent);
      }
    });

    return svg;
  }

  function buildCssText() {
    const cf = getContentFilters();
    const parts = [];

    if (cfg.adblockEnabled) {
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

    if (cfg.disableVisualBloat) {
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

    if (cfg.hideYouTubeMiniGuide) {
      parts.push(`
        ytd-mini-guide-renderer {
          display: none !important;
        }
        ytd-app[mini-guide-visible] ytd-page-manager.ytd-app {
          margin-left: 0 !important;
        }
      `);
    }

    if (cf.hideShorts || cfg.hideShorts) {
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

    if (cf.hideEndscreenCards) {
      parts.push(`
        .ytp-ce-element,
        .ytp-endscreen-content,
        .ytp-autonav-endscreen-countdown-overlay {
          display: none !important;
        }
      `);
    }

    if (cf.hideMixes) {
      parts.push(`
        ytd-radio-renderer,
        ytd-rich-item-renderer:has(a[href*="start_radio=1"]),
        ytd-compact-radio-renderer {
          display: none !important;
        }
      `);
    }

    if (cf.hideMerchAndJoin) {
      parts.push(`
        #sponsor-button,
        ytd-merch-shelf-renderer,
        ytd-donation-shelf-renderer,
        ytd-ticket-shelf-renderer {
          display: none !important;
        }
      `);
    }

    if (cf.hideComments) {
      parts.push(`ytd-watch-flexy #comments { display: none !important; }`);
    }

    if (cf.hideLiveChat) {
      parts.push(`#chat-container, ytd-live-chat-frame { display: none !important; }`);
    }

    if (cf.focusMode || cfg.focusMode) {
      parts.push(`
        ytd-watch-flexy #secondary,
        ytd-watch-flexy #related,
        ytd-watch-flexy #comments,
        ytd-watch-flexy #chat-container {
          display: none !important;
        }
      `);
    }

    const filterCss = core.buildVideoFilterCss(cfg.videoFilters, previewBypass);
    if (filterCss) {
      ensureSvgFilters();
      parts.push(`
        #movie_player video.html5-main-video {
          filter: ${filterCss} !important;
        }
      `);
    }

    parts.push(`
      body.ytlite-mini-player #masthead-container,
      body.ytlite-mini-player ytd-mini-guide-renderer,
      body.ytlite-mini-player tp-yt-app-drawer,
      body.ytlite-mini-player ytd-watch-flexy #secondary,
      body.ytlite-mini-player ytd-watch-flexy #below {
        display: none !important;
      }
      body.ytlite-mini-player #movie_player {
        position: fixed !important;
        inset: 0 !important;
        width: 100vw !important;
        height: 100vh !important;
        z-index: 99999 !important;
        background: #000 !important;
      }
      body.ytlite-mini-player {
        overflow: hidden !important;
      }
    `);

    return parts.join("\n");
  }

  function ensureStyleElements() {
    const target = document.head || document.documentElement;
    if (!target) {
      return;
    }

    let styleEl = document.getElementById("ytlite-style");
    if (!styleEl) {
      styleEl = document.createElement("style");
      styleEl.id = "ytlite-style";
      target.appendChild(styleEl);
    }
    styleEl.textContent = buildCssText();

    const customCss = (getContentFilters().customCss || "").trim();
    let customEl = document.getElementById("ytlite-custom-style");
    if (customCss) {
      if (!customEl) {
        customEl = document.createElement("style");
        customEl.id = "ytlite-custom-style";
        target.appendChild(customEl);
      }
      customEl.textContent = customCss;
    } else if (customEl) {
      customEl.textContent = "";
    }
  }

  // 5. Keyword / Channel DOM Filter Sweep
  function sweepBlockedDomCards() {
    const terms = getBlockedTerms();
    const cards = document.querySelectorAll(
      "ytd-rich-item-renderer, ytd-video-renderer, ytd-compact-video-renderer, ytd-grid-video-renderer"
    );
    for (let i = 0; i < cards.length; i++) {
      const card = cards[i];
      if (terms.length === 0) {
        if (card.dataset.ytliteBlocked === "1") {
          card.style.display = "";
          delete card.dataset.ytliteBlocked;
        }
        continue;
      }

      const titleEl = card.querySelector("#video-title, #video-title-link");
      const channelEl = card.querySelector("#channel-name, ytd-channel-name");
      const text = `${titleEl ? titleEl.textContent : ""} ${channelEl ? channelEl.textContent : ""}`;
      if (core.matchesBlockedFilter(text, terms)) {
        card.style.display = "none";
        card.dataset.ytliteBlocked = "1";
      } else if (card.dataset.ytliteBlocked === "1") {
        card.style.display = "";
        delete card.dataset.ytliteBlocked;
      }
    }
  }

  // 6. Lightweight MutationObserver Fallback Ad-Skipper (#movie_player class only)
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
        recordPrunedAds(1);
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

  // 7. Volume Booster (Lazy WebAudio GainNode > 100%)
  const audioBoostMap = new WeakMap();

  function applyVolumeBoostToVideo(video, boostPercent) {
    if (!video) {
      return;
    }
    const clamped = Math.min(300, Math.max(100, Number(boostPercent) || 100));
    const entry = audioBoostMap.get(video);
    if (!entry && clamped <= 100) {
      return;
    }

    try {
      if (!entry) {
        const AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (!AudioCtx) {
          return;
        }
        const ctx = new AudioCtx();
        const source = ctx.createMediaElementSource(video);
        const gain = ctx.createGain();
        source.connect(gain);
        gain.connect(ctx.destination);
        audioBoostMap.set(video, { ctx, gain });
        gain.gain.value = clamped / 100;
      } else {
        if (entry.ctx.state === "suspended") {
          entry.ctx.resume().catch(() => {});
        }
        entry.gain.gain.value = clamped / 100;
      }
    } catch {
      // Ignore WebAudio attach failures (e.g. already bound media element).
    }
  }

  function applyVolumeAndSpeedToActiveVideo() {
    const video = getMainVideoElement();
    if (!video) {
      return;
    }
    applyVolumeBoostToVideo(video, cfg.volumeBoostPercent);
    const speed = core.clampPlaybackSpeed(Number(cfg.defaultPlaybackSpeed) || 1.0);
    if (Math.abs(video.playbackRate - speed) > 0.01) {
      video.playbackRate = speed;
    }
  }

  // 8. Preferred Quality & Auto Theater
  let lastQualityAppliedVideoId = null;
  let lastTheaterAppliedVideoId = null;

  function applyPreferredQualityAndTheater(videoId) {
    if (!videoId) {
      return;
    }

    const player = document.getElementById("movie_player");
    if (player && cfg.preferredQuality && cfg.preferredQuality !== "auto" && lastQualityAppliedVideoId !== videoId) {
      try {
        if (typeof player.getAvailableQualityLevels === "function" && typeof player.setPlaybackQualityRange === "function") {
          const levels = player.getAvailableQualityLevels();
          const chosen = core.pickPreferredQuality(levels, cfg.preferredQuality);
          if (chosen) {
            player.setPlaybackQualityRange(chosen, chosen);
            lastQualityAppliedVideoId = videoId;
          }
        }
      } catch {
        // Ignore player API errors.
      }
    }

    if (cfg.autoTheaterMode && lastTheaterAppliedVideoId !== videoId) {
      const flexy = document.querySelector("ytd-watch-flexy");
      const sizeBtn = document.querySelector(".ytp-size-button");
      if (flexy && sizeBtn && !flexy.hasAttribute("theater")) {
        lastTheaterAppliedVideoId = videoId;
        sizeBtn.click();
      }
    }
  }

  // 9. Opt-in SponsorBlock + Return YouTube Dislike + Toast
  const sponsorCache = new Map();
  const sponsorInFlight = new Set();
  const dislikeCache = new Map();
  let activeVideoId = null;
  let lastSkippedSegmentKey = null;
  let abLoopStart = null;
  let abLoopEnd = null;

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
        "position:fixed;right:20px;bottom:24px;z-index:2147483647;background:rgba(18,18,18,0.92);color:#ededed;border:1px solid #2c2c2c;border-radius:6px;padding:6px 12px;font:12px/1.4 'Segoe UI',sans-serif;pointer-events:none;";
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

  function categoryToastText(cat) {
    switch (cat) {
      case "intro": return "Intro dilewati";
      case "outro": return "Outro dilewati";
      case "selfpromo": return "Promosi diri dilewati";
      case "interaction": return "Pengingat like/sub dilewati";
      case "music_offtopic": return "Segmen non-musik dilewati";
      default: return "Sponsor dilewati";
    }
  }

  async function loadSponsorSegments(videoId, forceReload) {
    const cats = Array.isArray(cfg.sponsorBlockCategories) && cfg.sponsorBlockCategories.length > 0
      ? cfg.sponsorBlockCategories
      : ["sponsor", "selfpromo"];
    const cacheKey = `${videoId}:${cats.join(",")}`;

    if (!cfg.sponsorBlockEnabled || !videoId || sponsorInFlight.has(cacheKey)) {
      return;
    }
    if (!forceReload && sponsorCache.has(cacheKey)) {
      return;
    }

    sponsorInFlight.add(cacheKey);
    try {
      const prefix = await sha256Prefix4(videoId);
      const catsJson = encodeURIComponent(JSON.stringify(cats));
      const resp = await fetch(`https://sponsor.ajay.app/api/skipSegments/${prefix}?categories=${catsJson}`);
      if (!resp.ok) {
        sponsorCache.set(cacheKey, []);
        return;
      }
      const list = await resp.json();
      const matched = Array.isArray(list) ? list.find((item) => item && item.videoID === videoId) : null;
      if (sponsorCache.size >= 50) {
        const oldestKey = sponsorCache.keys().next().value;
        sponsorCache.delete(oldestKey);
      }
      sponsorCache.set(cacheKey, matched && Array.isArray(matched.segments) ? matched.segments : []);
    } catch {
      sponsorCache.set(cacheKey, []);
    } finally {
      sponsorInFlight.delete(cacheKey);
    }
  }

  function formatCompactNumber(num) {
    if (!Number.isFinite(num)) return "";
    if (num >= 1_000_000) return `${(num / 1_000_000).toFixed(1).replace(/\.0$/, "")}M`;
    if (num >= 1_000) return `${(num / 1_000).toFixed(1).replace(/\.0$/, "")}K`;
    return String(Math.round(num));
  }

  function loadAndRenderDislikes(videoId) {
    if (!getContentFilters().returnYouTubeDislike || !videoId) {
      const oldBadge = document.getElementById("ytlite-ryd-count");
      if (oldBadge) oldBadge.remove();
      return Promise.resolve();
    }
    return fetchAndRenderDislikes(videoId);
  }

  async function fetchAndRenderDislikes(videoId) {
    const oldBadge = document.getElementById("ytlite-ryd-count");
    if (oldBadge) oldBadge.textContent = "";

    try {
      let count = dislikeCache.get(videoId);
      if (count === undefined) {
        const resp = await fetch(`https://returnyoutubedislikeapi.com/votes?videoId=${encodeURIComponent(videoId)}`);
        if (!resp.ok) return;
        const data = await resp.json();
        count = Number(data && data.dislikes);
        if (!Number.isFinite(count)) return;
        if (dislikeCache.size >= 50) {
          dislikeCache.delete(dislikeCache.keys().next().value);
        }
        dislikeCache.set(videoId, count);
      }

      if (activeVideoId !== videoId) return;

      const dislikeBtn = document.querySelector("dislike-button-view-model button, ytd-segmented-like-dislike-button-renderer #segmented-dislike-button button");
      if (!dislikeBtn) return;

      let badge = document.getElementById("ytlite-ryd-count");
      if (!badge) {
        badge = document.createElement("span");
        badge.id = "ytlite-ryd-count";
        badge.style.cssText = "margin-left:6px;font-size:12px;font-weight:500;opacity:0.9;";
        dislikeBtn.appendChild(badge);
      }
      badge.textContent = formatCompactNumber(count);
    } catch {
      // Non-critical opt-in API.
    }
  }

  function scheduleVideoContextUpdates(forceSponsor) {
    const vid = core.extractVideoIdFromUrl(location.href);
    if (vid !== activeVideoId) {
      activeVideoId = vid;
      lastSkippedSegmentKey = null;
      abLoopStart = null;
      abLoopEnd = null;
      const oldBadge = document.getElementById("ytlite-ryd-count");
      if (oldBadge) oldBadge.remove();
    }
    if (cfg.sponsorBlockEnabled && vid) {
      loadSponsorSegments(vid, forceSponsor);
    }
    if (vid) {
      applyPreferredQualityAndTheater(vid);
      loadAndRenderDislikes(vid);
    }
  }

  function getMainVideoElement() {
    return document.querySelector("#movie_player video.html5-main-video") || document.querySelector("video");
  }

  document.addEventListener(
    "timeupdate",
    function (ev) {
      const target = ev.target;
      if (!(target instanceof HTMLVideoElement)) {
        return;
      }

      if (core.isValidAbLoop(abLoopStart, abLoopEnd) && target.currentTime >= abLoopEnd) {
        target.currentTime = abLoopStart;
        return;
      }

      if (!cfg.sponsorBlockEnabled || !activeVideoId) {
        return;
      }

      const cats = Array.isArray(cfg.sponsorBlockCategories) && cfg.sponsorBlockCategories.length > 0
        ? cfg.sponsorBlockCategories
        : ["sponsor", "selfpromo"];
      const segments = sponsorCache.get(`${activeVideoId}:${cats.join(",")}`);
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
      showToast(categoryToastText(active.category));
    },
    true
  );

  // 10. Playback & VideoEnded State Bridge
  let lastPostedPlaying = null;

  function isAnyVideoPlaying() {
    const videos = document.querySelectorAll("video");
    for (let i = 0; i < videos.length; i++) {
      const v = videos[i];
      if (!v.paused && !v.ended && v.readyState >= 2) {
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
    postToHost({ type: "playback", playing });
  }

  ["play", "playing", "pause", "ended", "emptied"].forEach((evtName) => {
    document.addEventListener(
      evtName,
      function (ev) {
        if (ev.target instanceof HTMLMediaElement) {
          postPlaybackState();
          if (evtName === "playing") {
            applyVolumeAndSpeedToActiveVideo();
            applyPreferredQualityAndTheater(activeVideoId);
          } else if (evtName === "ended") {
            const mainVideo = getMainVideoElement();
            const isAdShowing = Boolean(observedPlayer && observedPlayer.classList.contains("ad-showing"));
            if (core.shouldTriggerVideoEnded(Boolean(mainVideo), ev.target === mainVideo, activeVideoId, isAdShowing)) {
              postToHost({ type: "videoEnded" });
            }
          }
        }
      },
      true
    );
  });

  // 11. Command Bridge for C# Desktop Workspace
  window.__YTLITE_CMD__ = {
    getVideoInfo() {
      const video = getMainVideoElement();
      const titleEl =
        document.querySelector("ytd-watch-metadata h1 yt-formatted-string") ||
        document.querySelector("h1.ytd-watch-metadata");
      const channelEl =
        document.querySelector("ytd-watch-metadata ytd-channel-name a") ||
        document.querySelector("#owner #channel-name a");
      return {
        videoId: activeVideoId || core.extractVideoIdFromUrl(location.href) || "",
        title: titleEl ? (titleEl.textContent || "").trim() : document.title.replace(/ - YouTube$/, ""),
        channel: channelEl ? (channelEl.textContent || "").trim() : "",
        currentTime: video && Number.isFinite(video.currentTime) ? Math.floor(video.currentTime) : 0,
        duration: video && Number.isFinite(video.duration) ? Math.floor(video.duration) : 0,
        playbackRate: video ? video.playbackRate : 1.0,
        paused: video ? video.paused : true
      };
    },
    setSpeed(rate) {
      const speed = core.clampPlaybackSpeed(Number(rate));
      cfg.defaultPlaybackSpeed = speed;
      const video = getMainVideoElement();
      if (video) {
        video.playbackRate = speed;
      }
      return speed;
    },
    setVolumeBoost(percent) {
      const val = Math.min(300, Math.max(100, Number(percent) || 100));
      cfg.volumeBoostPercent = val;
      const video = getMainVideoElement();
      applyVolumeBoostToVideo(video, val);
      return val;
    },
    setAbLoop(startSec, endSec) {
      abLoopStart = Number.isFinite(startSec) ? startSec : null;
      abLoopEnd = Number.isFinite(endSec) ? endSec : null;
      return core.isValidAbLoop(abLoopStart, abLoopEnd);
    },
    clearAbLoop() {
      abLoopStart = null;
      abLoopEnd = null;
    },
    setFilterPreviewBypass(bypass) {
      previewBypass = Boolean(bypass);
      ensureStyleElements();
    },
    setMiniPlayerMode(enabled) {
      if (document.body) {
        document.body.classList.toggle("ytlite-mini-player", Boolean(enabled));
      }
    },
    togglePiP() {
      const video = getMainVideoElement();
      if (!video) return false;
      if (document.pictureInPictureElement) {
        document.exitPictureInPicture().catch(() => {});
        return false;
      }
      if (typeof video.requestPictureInPicture === "function") {
        video.requestPictureInPicture().catch(() => {});
        return true;
      }
      return false;
    },
    toggleTheater() {
      const btn = document.querySelector(".ytp-size-button");
      if (btn) {
        btn.click();
        return true;
      }
      return false;
    },
    pauseVideo() {
      const video = getMainVideoElement();
      if (video && !video.paused) {
        video.pause();
        return true;
      }
      return false;
    },
    exitFullscreen() {
      if (document.fullscreenElement && typeof document.exitFullscreen === "function") {
        document.exitFullscreen().catch(() => {});
        return true;
      }
      return false;
    },
    captureFramePng() {
      const video = getMainVideoElement();
      if (!video || !video.videoWidth || !video.videoHeight) {
        return { ok: false, reason: "no_video" };
      }
      try {
        const canvas = document.createElement("canvas");
        canvas.width = video.videoWidth;
        canvas.height = video.videoHeight;
        const ctx = canvas.getContext("2d");
        if (!ctx) {
          return { ok: false, reason: "no_ctx" };
        }
        ctx.drawImage(video, 0, 0, canvas.width, canvas.height);
        return { ok: true, dataUrl: canvas.toDataURL("image/png") };
      } catch {
        return { ok: false, reason: "tainted" };
      }
    }
  };

  window.addEventListener(
    "keydown",
    function (ev) {
      const hk = core.classifyHostHotkey(ev.key, ev.code, ev.ctrlKey, ev.shiftKey, ev.altKey);
      if (!hk) {
        return;
      }

      if (hk === "F11" || hk === "CtrlShiftT") {
        ev.preventDefault();
      }

      postToHost({
        type: "hotkey",
        key: hk,
        hadDomFullscreen: Boolean(document.fullscreenElement)
      });
    },
    true
  );

  window.__YTLITE_APPLY_VIDEO_FILTERS__ = function (vf) {
    if (vf && typeof vf === "object") {
      cfg.videoFilters = Object.assign({}, cfg.videoFilters, vf);
    }
    ensureStyleElements();
  };

  window.__YTLITE_APPLY_CONFIG__ = function (nextCfg) {
    const prevSponsorSig = `${Boolean(cfg.sponsorBlockEnabled)}:${(cfg.sponsorBlockCategories || []).join(",")}`;
    const prevTermsSig = JSON.stringify(getBlockedTerms());
    const prevQuality = cfg.preferredQuality;

    if (nextCfg && typeof nextCfg === "object") {
      cfg = Object.assign({}, cfg, nextCfg);
    }

    ensureStyleElements();
    applyVolumeAndSpeedToActiveVideo();

    const nextTermsSig = JSON.stringify(getBlockedTerms());
    if (nextTermsSig !== prevTermsSig) {
      ensureFeedObserver();
      sweepBlockedDomCards();
    }

    if (cfg.preferredQuality !== prevQuality) {
      lastQualityAppliedVideoId = null;
    }

    const nextSponsorSig = `${Boolean(cfg.sponsorBlockEnabled)}:${(cfg.sponsorBlockCategories || []).join(",")}`;
    scheduleVideoContextUpdates(nextSponsorSig !== prevSponsorSig);
  };

  if (document.documentElement) {
    ensureStyleElements();
  }

  let sweepDebounce = null;
  let feedObserver = null;

  function ensureFeedObserver() {
    if (feedObserver || getBlockedTerms().length === 0) {
      return;
    }
    const target = document.querySelector("ytd-page-manager") || document.body;
    if (!target) {
      return;
    }
    feedObserver = new MutationObserver(() => {
      if (getBlockedTerms().length === 0) {
        return;
      }
      clearTimeout(sweepDebounce);
      sweepDebounce = setTimeout(sweepBlockedDomCards, 250);
    });
    feedObserver.observe(target, { childList: true, subtree: true });
  }

  function onPageOrNavReady() {
    ensureStyleElements();
    attachPlayerObserver();
    ensureFeedObserver();
    sweepBlockedDomCards();
    applyVolumeAndSpeedToActiveVideo();
    scheduleVideoContextUpdates(false);
    postPlaybackState();
  }

  document.addEventListener("DOMContentLoaded", onPageOrNavReady);
  window.addEventListener("yt-navigate-finish", onPageOrNavReady);
})();
