(function () {
  "use strict";

  const core = globalThis.__YOUDECK_CORE__;
  if (!core || !core.isYouTubeAppHostname(location.hostname)) {
    return;
  }

  if (window.__YOUDECK_LOADED__) {
    return;
  }
  window.__YOUDECK_LOADED__ = true;

  const isMusicHost = core.isYouTubeMusicHostname(location.hostname);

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
      },
      appearance: {
        presetId: "obsidian",
        isLight: false,
        useCustomColors: false,
        syncPageColors: true,
        accentHex: "#E62E2D",
        chromeHex: "#121212",
        canvasHex: "#0F0F0F",
        surfaceHex: "#1C1C1C",
        textHex: "#EDEDED",
        pageFontFamily: "",
        pageFontScalePercent: 100,
        homeGridColumns: 0,
        thumbnailRadiusPx: -1,
        playerRadiusPx: -1,
        compactWatchLayout: false
      },
      audioEq: {
        enabled: false,
        compressorEnabled: false,
        bandsDb: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]
      },
      music: {
        autoConfirmStillListening: true,
        audioOnlyMode: false,
        ambientCoverGlow: true,
        skipDislikedTracks: false,
        enhancedLyricsStyle: true,
        syncedLyricsEnabled: false
      }
    },
    window.__YOUDECK_CONFIG__ || {}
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
      this.__youdeckUrl = typeof url === "string" ? url : String(url || "");
      if (!this.__youdeckHooked) {
        this.__youdeckHooked = true;
        this.addEventListener("readystatechange", function onReadyState() {
          if (this.readyState !== 4) {
            return;
          }
          if (!this.__youdeckUrl || !YT_API_RE.test(this.__youdeckUrl)) {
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

    let svg = document.getElementById("youdeck-svg-filters");
    if (!svg) {
      const parent = document.head || document.documentElement;
      if (!parent) {
        return null;
      }
      svg = document.createElementNS(SVG_NS, "svg");
      svg.setAttribute("id", "youdeck-svg-filters");
      svg.setAttribute("width", "0");
      svg.setAttribute("height", "0");
      svg.setAttribute("aria-hidden", "true");
      svg.style.cssText = "position:fixed;left:-9999px;top:-9999px;pointer-events:none;";

      const sharpenFilter = document.createElementNS(SVG_NS, "filter");
      sharpenFilter.setAttribute("id", "youdeck-sharpen");
      const convolve = document.createElementNS(SVG_NS, "feConvolveMatrix");
      convolve.setAttribute("id", "youdeck-sharpen-matrix");
      convolve.setAttribute("order", "3");
      convolve.setAttribute("preserveAlpha", "true");
      convolve.setAttribute("kernelMatrix", "0 0 0 0 1 0 0 0 0");
      sharpenFilter.appendChild(convolve);

      const gammaFilter = document.createElementNS(SVG_NS, "filter");
      gammaFilter.setAttribute("id", "youdeck-gamma");
      const transfer = document.createElementNS(SVG_NS, "feComponentTransfer");
      ["r", "g", "b"].forEach((ch) => {
        const fn = document.createElementNS(SVG_NS, `feFunc${ch.toUpperCase()}`);
        fn.setAttribute("id", `youdeck-gamma-${ch}`);
        fn.setAttribute("type", "gamma");
        fn.setAttribute("exponent", "1.000");
        transfer.appendChild(fn);
      });
      gammaFilter.appendChild(transfer);

      svg.appendChild(sharpenFilter);
      svg.appendChild(gammaFilter);
      parent.appendChild(svg);
    }

    const matrixEl = document.getElementById("youdeck-sharpen-matrix");
    if (matrixEl) {
      matrixEl.setAttribute("kernelMatrix", kernel || "0 0 0 0 1 0 0 0 0");
    }

    ["r", "g", "b"].forEach((ch) => {
      const fnEl = document.getElementById(`youdeck-gamma-${ch}`);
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

    if (!isMusicHost && cfg.hideYouTubeMiniGuide) {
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

    if (!isMusicHost) {
      const filterCss = core.buildVideoFilterCss(cfg.videoFilters, previewBypass);
      if (filterCss) {
        ensureSvgFilters();
        parts.push(`
          #movie_player video.html5-main-video {
            filter: ${filterCss} !important;
          }
        `);
      }
    }

    const apCss = core.buildAppearanceCss(cfg.appearance, isMusicHost);
    if (apCss) {
      parts.push(apCss);
    }

    if (isMusicHost) {
      const musicCfg = cfg.music || {};
      if (musicCfg.audioOnlyMode) {
        parts.push(`
          ytmusic-player[player-ui-state] #song-video,
          #song-video {
            display: none !important;
            visibility: hidden !important;
          }
          ytmusic-player[player-ui-state] #song-image {
            display: block !important;
            opacity: 1 !important;
          }
        `);
      }
      if (musicCfg.ambientCoverGlow) {
        const glowAccent = core.sanitizeCssHex(cfg.appearance && cfg.appearance.accentHex) || "#E62E2D";
        parts.push(`
          ytmusic-player-page::before {
            content: "";
            position: fixed;
            inset: -15%;
            background: radial-gradient(circle at 28% 42%, color-mix(in srgb, ${glowAccent} 22%, transparent), transparent 60%);
            pointer-events: none;
            z-index: 0;
          }
        `);
      }
      if (musicCfg.enhancedLyricsStyle) {
        parts.push(`
          ytmusic-description-shelf-renderer .non-expandable.description {
            font-size: 1.25rem !important;
            line-height: 1.75 !important;
            letter-spacing: 0.01em !important;
          }
        `);
      }
      parts.push(`
        #youdeck-synced-lyrics {
          position: fixed;
          right: 18px;
          bottom: 84px;
          width: 310px;
          max-height: 240px;
          overflow-y: auto;
          z-index: 9000;
          background: rgba(18, 18, 22, 0.90);
          border: 1px solid rgba(255, 255, 255, 0.14);
          border-radius: 10px;
          padding: 10px 12px;
          font-family: "Segoe UI", sans-serif;
          color: #a6a6b0;
          box-shadow: 0 8px 24px rgba(0, 0, 0, 0.45);
        }
        #youdeck-synced-lyrics .yd-lrc-header {
          font-size: 11px;
          font-weight: 700;
          text-transform: uppercase;
          letter-spacing: 0.06em;
          color: #ededed;
          margin-bottom: 6px;
        }
        #youdeck-synced-lyrics .yd-lrc-line {
          padding: 3px 4px;
          border-radius: 4px;
          font-size: 13px;
          line-height: 1.4;
          cursor: pointer;
        }
        #youdeck-synced-lyrics .yd-lrc-line.active {
          color: #ffffff;
          font-weight: 700;
          background: rgba(230, 46, 45, 0.22);
        }
      `);
    }

    parts.push(`
      body.youdeck-mini-player #masthead-container,
      body.youdeck-mini-player ytd-mini-guide-renderer,
      body.youdeck-mini-player tp-yt-app-drawer,
      body.youdeck-mini-player ytd-watch-flexy #secondary,
      body.youdeck-mini-player ytd-watch-flexy #below {
        display: none !important;
      }
      body.youdeck-mini-player #movie_player {
        position: fixed !important;
        inset: 0 !important;
        width: 100vw !important;
        height: 100vh !important;
        z-index: 99999 !important;
        background: #000 !important;
      }
      body.youdeck-mini-player {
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

    let styleEl = document.getElementById("youdeck-style");
    if (!styleEl) {
      styleEl = document.createElement("style");
      styleEl.id = "youdeck-style";
      target.appendChild(styleEl);
    }
    styleEl.textContent = buildCssText();

    const customCss = (getContentFilters().customCss || "").trim();
    let customEl = document.getElementById("youdeck-custom-style");
    if (customCss) {
      if (!customEl) {
        customEl = document.createElement("style");
        customEl.id = "youdeck-custom-style";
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
        if (card.dataset.youdeckBlocked === "1") {
          card.style.display = "";
          delete card.dataset.youdeckBlocked;
        }
        continue;
      }

      const titleEl = card.querySelector("#video-title, #video-title-link");
      const channelEl = card.querySelector("#channel-name, ytd-channel-name");
      const text = `${titleEl ? titleEl.textContent : ""} ${channelEl ? channelEl.textContent : ""}`;
      if (core.matchesBlockedFilter(text, terms)) {
        card.style.display = "none";
        card.dataset.youdeckBlocked = "1";
      } else if (card.dataset.youdeckBlocked === "1") {
        card.style.display = "";
        delete card.dataset.youdeckBlocked;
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

  // 7. Audio Processing Chain (Lazy 10-Band EQ + Compressor + GainNode Booster)
  const audioChainMap = new WeakMap();
  const EQ_FREQS_HZ = [32, 64, 125, 250, 500, 1000, 2000, 4000, 8000, 16000];

  function applyAudioChainToMedia(video) {
    if (!video) {
      return;
    }

    const eq = cfg.audioEq || { enabled: false, compressorEnabled: false, bandsDb: [] };
    const clampedBoost = Math.min(300, Math.max(100, Number(cfg.volumeBoostPercent) || 100));
    const entry = audioChainMap.get(video);
    if (!entry && !core.needsAudioProcessing(clampedBoost, eq)) {
      return;
    }

    try {
      let state = entry;
      if (!state) {
        const AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (!AudioCtx) {
          return;
        }
        const ctx = new AudioCtx();
        const source = ctx.createMediaElementSource(video);
        const filters = EQ_FREQS_HZ.map((freq, idx) => {
          const bq = ctx.createBiquadFilter();
          bq.frequency.value = freq;
          if (idx === 0) {
            bq.type = "lowshelf";
          } else if (idx === EQ_FREQS_HZ.length - 1) {
            bq.type = "highshelf";
          } else {
            bq.type = "peaking";
            bq.Q.value = 1.4;
          }
          bq.gain.value = 0;
          return bq;
        });

        const compressor = ctx.createDynamicsCompressor();
        const gain = ctx.createGain();

        let prev = source;
        for (let i = 0; i < filters.length; i++) {
          prev.connect(filters[i]);
          prev = filters[i];
        }
        prev.connect(compressor);
        compressor.connect(gain);
        gain.connect(ctx.destination);

        state = { ctx, filters, compressor, gain };
        audioChainMap.set(video, state);
      }

      if (state.ctx.state === "suspended") {
        state.ctx.resume().catch(() => {});
      }

      const bands = Array.isArray(eq.bandsDb) ? eq.bandsDb : [];
      for (let i = 0; i < state.filters.length; i++) {
        const rawDb = Number(bands[i]) || 0;
        state.filters[i].gain.value = eq.enabled ? Math.min(12, Math.max(-12, rawDb)) : 0;
      }

      if (eq.compressorEnabled) {
        state.compressor.threshold.value = -18;
        state.compressor.knee.value = 24;
        state.compressor.ratio.value = 4;
        state.compressor.attack.value = 0.005;
        state.compressor.release.value = 0.2;
      } else {
        state.compressor.threshold.value = 0;
        state.compressor.knee.value = 0;
        state.compressor.ratio.value = 1;
      }

      state.gain.gain.value = clampedBoost / 100;
    } catch {
      // Ignore WebAudio attach failures (e.g. already bound media element).
    }
  }

  function applyVolumeAndSpeedToActiveVideo() {
    const video = getMainVideoElement();
    if (!video) {
      return;
    }
    applyAudioChainToMedia(video);
    if (core.shouldApplyDefaultPlaybackSpeed(isMusicHost)) {
      const speed = core.clampPlaybackSpeed(Number(cfg.defaultPlaybackSpeed) || 1.0);
      if (Math.abs(video.playbackRate - speed) > 0.01) {
        video.playbackRate = speed;
      }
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
    let toast = document.getElementById("youdeck-toast");
    if (!toast) {
      toast = document.createElement("div");
      toast.id = "youdeck-toast";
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
      const oldBadge = document.getElementById("youdeck-ryd-count");
      if (oldBadge) oldBadge.remove();
      return Promise.resolve();
    }
    return fetchAndRenderDislikes(videoId);
  }

  async function fetchAndRenderDislikes(videoId) {
    const oldBadge = document.getElementById("youdeck-ryd-count");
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

      let badge = document.getElementById("youdeck-ryd-count");
      if (!badge) {
        badge = document.createElement("span");
        badge.id = "youdeck-ryd-count";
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
      const oldBadge = document.getElementById("youdeck-ryd-count");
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

      if (isMusicHost) {
        updateSyncedLyricsTime(target.currentTime);
        maybePostMusicState(false);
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

  // 10. Playback, VideoEnded & YT Music Studio Engine
  const lyricsCache = new Map();
  let activeLyricsLines = [];
  let activeLyricsKey = "";
  let lastMusicStateSentAt = 0;
  let lastTrackSkipKey = "";
  let lastPostedPlaying = null;

  function isElementVisible(el) {
    return Boolean(el && (el.offsetWidth > 0 || el.offsetHeight > 0));
  }

  function getMusicSnapshot() {
    const video = getMainVideoElement();
    if (!isMusicHost) {
      return {
        isMusicHost: false,
        title: "",
        artist: "",
        coverUrl: "",
        currentTime: video && Number.isFinite(video.currentTime) ? Math.floor(video.currentTime) : 0,
        duration: video && Number.isFinite(video.duration) ? Math.floor(video.duration) : 0,
        paused: video ? video.paused : true,
        liked: false,
        disliked: false,
        repeatMode: "OFF",
        shuffled: false
      };
    }

    const bar = document.querySelector("ytmusic-player-bar");
    const titleEl = bar && bar.querySelector(".title.ytmusic-player-bar, .content-info-wrapper yt-formatted-string.title");
    const artistEl = bar && bar.querySelector(".byline.ytmusic-player-bar, .subtitle yt-formatted-string");
    const coverEl = bar && bar.querySelector("img.image.ytmusic-player-bar, img#img");
    const likeBtn = bar && bar.querySelector("#button-shape-like button, tp-yt-paper-icon-button.like");
    const dislikeBtn = bar && bar.querySelector("#button-shape-dislike button, tp-yt-paper-icon-button.dislike");
    const repeatBtn = bar && bar.querySelector(".repeat");
    const shuffleBtn = bar && bar.querySelector(".shuffle");

    const title = titleEl ? (titleEl.textContent || "").trim() : document.title.replace(/ - YouTube Music$/, "");
    const rawArtist = artistEl ? (artistEl.textContent || "").trim() : "";
    const artist = rawArtist.split("•")[0].trim();
    const coverUrl = coverEl && typeof coverEl.src === "string" ? coverEl.src : "";

    let repeatMode = "OFF";
    if (repeatBtn) {
      const rState = (repeatBtn.getAttribute("aria-label") || "") + " " + (bar.getAttribute("repeat-mode_") || "");
      if (/one|satu/i.test(rState)) repeatMode = "ONE";
      else if (/all|semua/i.test(rState) && !/off|nonaktif/i.test(rState)) repeatMode = "ALL";
    }

    return {
      isMusicHost: true,
      title,
      artist,
      coverUrl,
      currentTime: video && Number.isFinite(video.currentTime) ? Math.floor(video.currentTime) : 0,
      duration: video && Number.isFinite(video.duration) ? Math.floor(video.duration) : 0,
      paused: video ? video.paused : true,
      liked: Boolean(likeBtn && likeBtn.getAttribute("aria-pressed") === "true"),
      disliked: Boolean(dislikeBtn && dislikeBtn.getAttribute("aria-pressed") === "true"),
      repeatMode,
      shuffled: Boolean(shuffleBtn && shuffleBtn.getAttribute("aria-pressed") === "true")
    };
  }

  function maybePostMusicState(force) {
    if (!isMusicHost) {
      return;
    }
    const now = Date.now();
    if (!force && now - lastMusicStateSentAt < 850) {
      return;
    }
    lastMusicStateSentAt = now;
    const snap = getMusicSnapshot();
    postToHost(Object.assign({ type: "musicState" }, snap));

    if (snap.disliked && cfg.music && cfg.music.skipDislikedTracks && snap.title) {
      const trackKey = `${snap.title}|${snap.artist}`;
      if (trackKey !== lastTrackSkipKey) {
        lastTrackSkipKey = trackKey;
        setTimeout(() => {
          const check = getMusicSnapshot();
          if (check.disliked && `${check.title}|${check.artist}` === trackKey) {
            const nextBtn = document.querySelector("ytmusic-player-bar .next-button");
            if (nextBtn) {
              nextBtn.click();
              showToast("Lagu yang di-dislike dilewati");
            }
          }
        }, 650);
      }
    }

    if (cfg.music && cfg.music.syncedLyricsEnabled && snap.title) {
      ensureSyncedLyricsForTrack(snap);
    }
  }

  function removeSyncedLyricsOverlay() {
    const existing = document.getElementById("youdeck-synced-lyrics");
    if (existing) {
      existing.remove();
    }
    activeLyricsLines = [];
    activeLyricsKey = "";
  }

  function renderSyncedLyricsBox(titleText, lines) {
    if (!document.body) return;
    let box = document.getElementById("youdeck-synced-lyrics");
    if (!box) {
      box = document.createElement("div");
      box.id = "youdeck-synced-lyrics";
      document.body.appendChild(box);
    }
    while (box.firstChild) {
      box.removeChild(box.firstChild);
    }

    const header = document.createElement("div");
    header.className = "yd-lrc-header";
    header.textContent = titleText;
    box.appendChild(header);

    if (!lines || lines.length === 0) {
      const empty = document.createElement("div");
      empty.className = "yd-lrc-line";
      empty.textContent = "Lirik sinkron tidak tersedia.";
      box.appendChild(empty);
      return;
    }

    for (let i = 0; i < lines.length; i++) {
      const item = lines[i];
      const row = document.createElement("div");
      row.className = "yd-lrc-line";
      row.dataset.idx = String(i);
      row.textContent = item.text;
      row.addEventListener("click", () => {
        const video = getMainVideoElement();
        if (video) {
          video.currentTime = item.timeSec;
        }
      });
      box.appendChild(row);
    }
  }

  function updateSyncedLyricsTime(currentTimeSec) {
    const box = document.getElementById("youdeck-synced-lyrics");
    if (!box || activeLyricsLines.length === 0) {
      return;
    }
    const idx = core.findActiveLrcLineIndex(activeLyricsLines, currentTimeSec);
    const rows = box.querySelectorAll(".yd-lrc-line[data-idx]");
    for (let i = 0; i < rows.length; i++) {
      const isMatch = i === idx;
      if (isMatch && !rows[i].classList.contains("active")) {
        rows[i].classList.add("active");
        rows[i].scrollIntoView({ block: "center", behavior: "smooth" });
      } else if (!isMatch && rows[i].classList.contains("active")) {
        rows[i].classList.remove("active");
      }
    }
  }

  async function ensureSyncedLyricsForTrack(snap) {
    if (!isMusicHost || !cfg.music || !cfg.music.syncedLyricsEnabled || !snap.title) {
      return;
    }
    const key = `${snap.title}|${snap.artist}`;
    if (key === activeLyricsKey) {
      return;
    }
    activeLyricsKey = key;

    if (lyricsCache.has(key)) {
      activeLyricsLines = lyricsCache.get(key) || [];
      renderSyncedLyricsBox(`Lirik: ${snap.title}`, activeLyricsLines);
      return;
    }

    try {
      const qs = new URLSearchParams({
        track_name: snap.title,
        artist_name: snap.artist || "",
        duration: String(snap.duration || 0)
      });
      const resp = await fetch(`https://lrclib.net/api/get?${qs.toString()}`);
      if (!resp.ok) {
        activeLyricsLines = [];
        renderSyncedLyricsBox(`Lirik: ${snap.title}`, []);
        return;
      }
      const data = await resp.json();
      const parsed = core.parseLrcLines(data && data.syncedLyrics ? data.syncedLyrics : "");
      if (lyricsCache.size >= 30) {
        lyricsCache.delete(lyricsCache.keys().next().value);
      }
      lyricsCache.set(key, parsed);
      if (activeLyricsKey === key) {
        activeLyricsLines = parsed;
        renderSyncedLyricsBox(`Lirik: ${snap.title}`, activeLyricsLines);
      }
    } catch {
      if (activeLyricsKey === key) {
        activeLyricsLines = [];
        renderSyncedLyricsBox(`Lirik: ${snap.title}`, []);
      }
    }
  }

  setInterval(() => {
    if (cfg.music && cfg.music.autoConfirmStillListening) {
      const ytMusicConfirm = document.querySelector("ytmusic-you-there-renderer #confirm-button button, ytmusic-you-there-renderer tp-yt-paper-button");
      if (isElementVisible(ytMusicConfirm)) {
        ytMusicConfirm.click();
        showToast("Melanjutkan pemutaran otomatis");
      } else {
        const dialog = document.querySelector("tp-yt-paper-dialog:not([aria-hidden='true']) yt-confirm-dialog-renderer");
        if (dialog && isElementVisible(dialog) && /still watching|masih menonton|video paused|dijeda|are you still/i.test(dialog.textContent || "")) {
          const btn = dialog.querySelector("#confirm-button button, #confirm-button tp-yt-paper-button");
          if (isElementVisible(btn)) {
            btn.click();
            showToast("Melanjutkan pemutaran otomatis");
          }
        }
      }
    }
    if (isMusicHost) {
      maybePostMusicState(false);
    }
  }, 2500);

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

  window.__YOUDECK_IS_PLAYING__ = isAnyVideoPlaying;

  function postPlaybackState() {
    const playing = isAnyVideoPlaying();
    if (playing === lastPostedPlaying) {
      return;
    }
    lastPostedPlaying = playing;
    postToHost({ type: "playback", playing });
    if (isMusicHost) {
      maybePostMusicState(true);
    }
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
            const mediaId = core.resolveEndedMediaId(
              activeVideoId,
              isMusicHost,
              isMusicHost ? getMusicSnapshot().title : ""
            );
            if (core.shouldTriggerVideoEnded(Boolean(mainVideo), ev.target === mainVideo, mediaId, isAdShowing)) {
              postToHost({ type: "videoEnded" });
            }
          }
        }
      },
      true
    );
  });

  // 11. Command Bridge for C# Desktop Workspace
  window.__YOUDECK_CMD__ = {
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
      applyAudioChainToMedia(video);
      return val;
    },
    musicTogglePlay() {
      const btn = document.querySelector("ytmusic-player-bar #play-pause-button");
      if (btn) { btn.click(); setTimeout(() => maybePostMusicState(true), 120); return true; }
      const video = getMainVideoElement();
      if (video) { if (video.paused) video.play().catch(() => {}); else video.pause(); return true; }
      return false;
    },
    musicNext() {
      const btn = document.querySelector("ytmusic-player-bar .next-button, .ytp-next-button");
      if (btn) { btn.click(); setTimeout(() => maybePostMusicState(true), 250); return true; }
      return false;
    },
    musicPrev() {
      const btn = document.querySelector("ytmusic-player-bar .previous-button, .ytp-prev-button");
      if (btn) { btn.click(); setTimeout(() => maybePostMusicState(true), 250); return true; }
      return false;
    },
    musicToggleLike() {
      const btn = document.querySelector("ytmusic-player-bar #button-shape-like button, ytmusic-player-bar tp-yt-paper-icon-button.like");
      if (btn) { btn.click(); setTimeout(() => maybePostMusicState(true), 150); return true; }
      return false;
    },
    musicToggleDislike() {
      const btn = document.querySelector("ytmusic-player-bar #button-shape-dislike button, ytmusic-player-bar tp-yt-paper-icon-button.dislike");
      if (btn) { btn.click(); setTimeout(() => maybePostMusicState(true), 150); return true; }
      return false;
    },
    musicToggleShuffle() {
      const btn = document.querySelector("ytmusic-player-bar .shuffle");
      if (btn) { btn.click(); setTimeout(() => maybePostMusicState(true), 150); return true; }
      return false;
    },
    musicToggleRepeat() {
      const btn = document.querySelector("ytmusic-player-bar .repeat");
      if (btn) { btn.click(); setTimeout(() => maybePostMusicState(true), 150); return true; }
      return false;
    },
    musicOpenLyricsTab() {
      const tabs = document.querySelectorAll("ytmusic-player-page tp-yt-paper-tab");
      for (let i = 0; i < tabs.length; i++) {
        if (/lyrics|lirik/i.test(tabs[i].textContent || "")) { tabs[i].click(); return true; }
      }
      if (tabs.length >= 2) { tabs[1].click(); return true; }
      return false;
    },
    musicOpenQueueTab() {
      const tabs = document.querySelectorAll("ytmusic-player-page tp-yt-paper-tab");
      for (let i = 0; i < tabs.length; i++) {
        if (/up next|berikutnya|antrean|queue/i.test(tabs[i].textContent || "")) { tabs[i].click(); return true; }
      }
      if (tabs.length >= 1) { tabs[0].click(); return true; }
      return false;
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
        document.body.classList.toggle("youdeck-mini-player", Boolean(enabled));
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

      if (hk !== "Escape") {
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

  window.__YOUDECK_APPLY_VIDEO_FILTERS__ = function (vf) {
    if (vf && typeof vf === "object") {
      cfg.videoFilters = Object.assign({}, cfg.videoFilters, vf);
    }
    ensureStyleElements();
  };

  window.__YOUDECK_APPLY_APPEARANCE__ = function (ap) {
    if (ap && typeof ap === "object") {
      cfg.appearance = Object.assign({}, cfg.appearance, ap);
    }
    ensureStyleElements();
  };

  window.__YOUDECK_APPLY_AUDIO_EQ__ = function (eq) {
    if (eq && typeof eq === "object") {
      cfg.audioEq = Object.assign({}, cfg.audioEq, eq);
    }
    applyAudioChainToMedia(getMainVideoElement());
  };

  window.__YOUDECK_APPLY_MUSIC__ = function (music) {
    if (music && typeof music === "object") {
      cfg.music = Object.assign({}, cfg.music, music);
    }
    ensureStyleElements();
    if (!cfg.music || !cfg.music.syncedLyricsEnabled) {
      removeSyncedLyricsOverlay();
    } else if (isMusicHost) {
      activeLyricsKey = "";
      ensureSyncedLyricsForTrack(getMusicSnapshot());
    }
  };

  window.__YOUDECK_APPLY_CONFIG__ = function (nextCfg) {
    const prevSponsorSig = `${Boolean(cfg.sponsorBlockEnabled)}:${(cfg.sponsorBlockCategories || []).join(",")}`;
    const prevTermsSig = JSON.stringify(getBlockedTerms());
    const prevQuality = cfg.preferredQuality;

    if (nextCfg && typeof nextCfg === "object") {
      cfg = Object.assign({}, cfg, nextCfg);
    }

    ensureStyleElements();
    applyVolumeAndSpeedToActiveVideo();

    if (!cfg.music || !cfg.music.syncedLyricsEnabled) {
      removeSyncedLyricsOverlay();
    } else if (isMusicHost) {
      activeLyricsKey = "";
      ensureSyncedLyricsForTrack(getMusicSnapshot());
    }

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
    if (isMusicHost) {
      maybePostMusicState(true);
    }
  }

  document.addEventListener("DOMContentLoaded", onPageOrNavReady);
  window.addEventListener("yt-navigate-finish", onPageOrNavReady);
})();
