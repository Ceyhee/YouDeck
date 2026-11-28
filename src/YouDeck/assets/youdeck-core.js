(function (globalScope) {
  "use strict";

  const YOUTUBE_APP_HOSTS = new Set([
    "youtube.com",
    "www.youtube.com",
    "m.youtube.com",
    "music.youtube.com"
  ]);

  const AD_RENDERER_KEYS = new Set([
    "adSlotRenderer",
    "promotedSparklesWebRenderer",
    "promotedSparklesTextSearchRenderer",
    "inFeedAdLayoutRenderer",
    "displayAdRenderer",
    "bannerPromoRenderer",
    "statementBannerRenderer",
    "compactPromotedItemRenderer",
    "promotedVideoRenderer",
    "actionCompanionAdRenderer",
    "brandVideoSingletonRenderer",
    "adBlockMessageViewModel",
    "enforcementMessageViewModel",
    "feedAdMetadataViewModel"
  ]);

  const BLOCKED_H264_ONLY_RE = /(?:^|[^a-z0-9])(av01|vp09|vp9|vp8)(?:[^a-z0-9]|$)/i;
  const BLOCKED_AV1_ONLY_RE = /(?:^|[^a-z0-9])av01(?:[^a-z0-9]|$)/i;
  const QUALITY_LADDER = ["hd2160", "hd1440", "hd1080", "hd720", "large", "medium", "small"];

  function isYouTubeAppHostname(hostname) {
    if (typeof hostname !== "string" || hostname.trim() === "") {
      return false;
    }
    return YOUTUBE_APP_HOSTS.has(hostname.trim().toLowerCase());
  }

  function isYouTubeMusicHostname(hostname) {
    if (typeof hostname !== "string" || hostname.trim() === "") {
      return false;
    }
    return hostname.trim().toLowerCase() === "music.youtube.com";
  }

  function needsAudioProcessing(volumeBoostPercent, audioEq) {
    if (Number(volumeBoostPercent) > 100) {
      return true;
    }
    if (!audioEq || typeof audioEq !== "object") {
      return false;
    }
    if (audioEq.compressorEnabled) {
      return true;
    }
    if (audioEq.enabled && Array.isArray(audioEq.bandsDb)) {
      for (let i = 0; i < audioEq.bandsDb.length; i++) {
        if (Math.abs(Number(audioEq.bandsDb[i]) || 0) > 0.05) {
          return true;
        }
      }
    }
    return false;
  }

  function sanitizeCssHex(value) {
    if (typeof value !== "string") {
      return null;
    }
    const trimmed = value.trim();
    return /^#[0-9a-fA-F]{6}$/.test(trimmed) ? trimmed.toUpperCase() : null;
  }

  function sanitizeCssFontFamily(value) {
    if (typeof value !== "string") {
      return "";
    }
    const beforeDelim = value.split(/[;{}<>]/)[0];
    const cleaned = beforeDelim.replace(/[^a-zA-Z0-9 _,-]/g, "").trim().slice(0, 64);
    return cleaned;
  }

  function buildAppearanceCss(appearance, isMusicHost) {
    if (!appearance || typeof appearance !== "object") {
      return "";
    }

    const parts = [];
    const presetId = typeof appearance.presetId === "string" ? appearance.presetId : "obsidian";
    const useCustom = Boolean(appearance.useCustomColors);
    const syncColors = appearance.syncPageColors !== false;
    const accent = sanitizeCssHex(appearance.accentHex);
    const chrome = sanitizeCssHex(appearance.chromeHex);
    const canvas = sanitizeCssHex(appearance.canvasHex);
    const surface = sanitizeCssHex(appearance.surfaceHex);
    const text = sanitizeCssHex(appearance.textHex);

    const hasCustomTheme = useCustom || presetId !== "obsidian";
    if (accent && (hasCustomTheme || accent !== "#E62E2D")) {
      parts.push(`
        .ytp-play-progress,
        .ytp-swatch-background-color,
        .ytp-scrubber-pull-indicator,
        #progress.yt-page-navigation-progress,
        #progressBar #primaryProgress.tp-yt-paper-progress,
        tp-yt-paper-slider #sliderBar #primaryProgress {
          background-color: ${accent} !important;
        }
        ytd-thumbnail-overlay-resume-playback-renderer #progress {
          background-color: ${accent} !important;
        }
      `);
    }

    if (syncColors && hasCustomTheme && chrome && canvas && text) {
      const surf = surface || chrome;
      parts.push(`
        html,
        html[dark],
        body,
        ytd-app,
        ytmusic-app,
        ytd-browse,
        ytd-watch-flexy,
        ytmusic-browse-response,
        ytmusic-player-page {
          --yt-spec-base-background: ${canvas} !important;
          --yt-spec-raised-background: ${chrome} !important;
          --yt-spec-menu-background: ${surf} !important;
          --yt-spec-text-primary: ${text} !important;
          background-color: ${canvas} !important;
          color: ${text} !important;
        }
        #masthead-container.ytd-app,
        ytd-masthead,
        #guide-content.ytd-app,
        ytd-mini-guide-renderer,
        ytmusic-nav-bar,
        ytmusic-guide-renderer,
        ytmusic-player-bar {
          background-color: ${chrome} !important;
          color: ${text} !important;
        }
      `);
      if (isMusicHost) {
        parts.push(`
          ytmusic-app-layout > #content,
          ytmusic-player-bar #progress-bar {
            --paper-slider-active-color: ${accent || "#E62E2D"} !important;
          }
        `);
      }
    }

    const fontName = sanitizeCssFontFamily(appearance.pageFontFamily);
    const rawScale = Number(appearance.pageFontScalePercent);
    const scalePct = Number.isFinite(rawScale) ? Math.min(130, Math.max(85, Math.round(rawScale))) : 100;
    if (fontName || scalePct !== 100) {
      const rules = [];
      if (fontName) {
        rules.push(`font-family: "${fontName}", "Roboto", "Segoe UI", sans-serif !important;`);
      }
      if (scalePct !== 100) {
        rules.push(`font-size: ${scalePct}% !important;`);
      }
      parts.push(`html, body, ytd-app, ytmusic-app { ${rules.join(" ")} }`);
    }

    const cols = Number(appearance.homeGridColumns);
    if (Number.isFinite(cols) && cols >= 3 && cols <= 6) {
      parts.push(`
        ytd-rich-grid-renderer {
          --ytd-rich-grid-items-per-row: ${Math.round(cols)} !important;
        }
      `);
    }

    const thumbR = Number(appearance.thumbnailRadiusPx);
    if (Number.isFinite(thumbR) && thumbR >= 0 && thumbR <= 20) {
      const r = Math.round(thumbR);
      parts.push(`
        ytd-thumbnail a.ytd-thumbnail,
        ytd-thumbnail #thumbnail,
        yt-thumbnail-view-model,
        ytmusic-responsive-list-item-renderer img,
        ytmusic-two-row-item-renderer #img {
          border-radius: ${r}px !important;
          overflow: hidden !important;
        }
      `);
    }

    const playerR = Number(appearance.playerRadiusPx);
    if (Number.isFinite(playerR) && playerR >= 0 && playerR <= 20) {
      const r = Math.round(playerR);
      parts.push(`
        #movie_player,
        ytd-player,
        #ytd-player {
          border-radius: ${r}px !important;
          overflow: hidden !important;
        }
      `);
    }

    if (appearance.compactWatchLayout) {
      parts.push(`
        ytd-watch-flexy #columns {
          max-width: 100% !important;
          padding-left: 8px !important;
          padding-right: 8px !important;
        }
        ytd-watch-metadata {
          margin-top: 6px !important;
        }
      `);
    }

    return parts.join("\n");
  }

  function parseLrcLines(lrcText) {
    if (typeof lrcText !== "string" || lrcText.trim() === "") {
      return [];
    }

    const result = [];
    const rawLines = lrcText.split(/\r?\n/);
    const timeTagRe = /\[(\d{1,3}):(\d{2})(?:\.(\d{1,3}))?\]/g;

    for (let i = 0; i < rawLines.length; i++) {
      const line = rawLines[i].trim();
      if (!line) continue;
      timeTagRe.lastIndex = 0;
      const matches = [];
      let m;
      while ((m = timeTagRe.exec(line)) !== null) {
        const min = Number(m[1]);
        const sec = Number(m[2]);
        const fracRaw = m[3] || "0";
        const frac = Number(fracRaw) / Math.pow(10, fracRaw.length);
        matches.push(min * 60 + sec + frac);
      }
      if (matches.length === 0) continue;
      const text = line.replace(timeTagRe, "").trim();
      if (!text) continue;
      for (let j = 0; j < matches.length; j++) {
        result.push({ timeSec: matches[j], text });
      }
    }

    result.sort((a, b) => a.timeSec - b.timeSec);
    return result;
  }

  function findActiveLrcLineIndex(lines, currentTimeSec) {
    if (!Array.isArray(lines) || lines.length === 0 || !Number.isFinite(currentTimeSec)) {
      return -1;
    }
    let active = -1;
    for (let i = 0; i < lines.length; i++) {
      if (currentTimeSec + 0.15 >= lines[i].timeSec) {
        active = i;
      } else {
        break;
      }
    }
    return active;
  }

  function shouldAllowMediaType(mimeType, codecModeOrForceH264) {
    if (codecModeOrForceH264 === false || codecModeOrForceH264 === "best") {
      return true;
    }
    if (typeof mimeType !== "string" || mimeType.trim() === "") {
      return true;
    }

    const lower = mimeType.trim().toLowerCase();
    if (lower.startsWith("audio/")) {
      return true;
    }

    if (codecModeOrForceH264 === "vp9" || codecModeOrForceH264 === "balanced") {
      return !BLOCKED_AV1_ONLY_RE.test(lower);
    }

    if (codecModeOrForceH264 === true || codecModeOrForceH264 === "h264") {
      return !BLOCKED_H264_ONLY_RE.test(lower);
    }

    return true;
  }

  function buildSharpenKernelMatrix(sharpenPercent) {
    if (!Number.isFinite(sharpenPercent) || sharpenPercent <= 0) {
      return null;
    }
    const clamped = Math.min(100, Math.max(0, sharpenPercent));
    const k = (clamped / 100) * 0.85;
    const neg = (-k).toFixed(3);
    const center = (1 + 4 * k).toFixed(3);
    return `0 ${neg} 0 ${neg} ${center} ${neg} 0 ${neg} 0`;
  }

  function buildVideoFilterCss(vf, bypassPreview) {
    if (!vf || !vf.enabled || bypassPreview) {
      return "";
    }

    const sharpen = Number(vf.sharpen) || 0;
    const brightness = Number.isFinite(vf.brightness) ? vf.brightness : 100;
    const contrast = Number.isFinite(vf.contrast) ? vf.contrast : 100;
    const saturation = Number.isFinite(vf.saturation) ? vf.saturation : 100;
    const gamma = Number.isFinite(vf.gamma) ? vf.gamma : 100;
    const warmth = Number(vf.warmth) || 0;
    const hue = Number(vf.hue) || 0;
    const grayscale = Number(vf.grayscale) || 0;

    if (
      sharpen <= 0 &&
      brightness === 100 &&
      contrast === 100 &&
      saturation === 100 &&
      gamma === 100 &&
      warmth <= 0 &&
      hue === 0 &&
      grayscale <= 0
    ) {
      return "";
    }

    const parts = [];
    if (sharpen > 0) parts.push("url(#youdeck-sharpen)");
    if (gamma !== 100) parts.push("url(#youdeck-gamma)");
    if (brightness !== 100) parts.push(`brightness(${(brightness / 100).toFixed(2)})`);
    if (contrast !== 100) parts.push(`contrast(${(contrast / 100).toFixed(2)})`);
    if (saturation !== 100) parts.push(`saturate(${(saturation / 100).toFixed(2)})`);
    if (warmth > 0) parts.push(`sepia(${(warmth / 100).toFixed(2)})`);
    if (hue !== 0) parts.push(`hue-rotate(${Math.round(hue)}deg)`);
    if (grayscale > 0) parts.push(`grayscale(${(grayscale / 100).toFixed(2)})`);

    return parts.join(" ");
  }

  function normalizeTerms(blockedTerms) {
    if (!Array.isArray(blockedTerms)) {
      return [];
    }
    const clean = [];
    for (let i = 0; i < blockedTerms.length; i++) {
      const t = blockedTerms[i];
      if (typeof t === "string" && t.trim() !== "") {
        clean.push(t.trim().toLowerCase());
      }
    }
    return clean;
  }

  function matchesBlockedFilter(text, blockedTerms) {
    if (typeof text !== "string" || text === "") {
      return false;
    }
    const terms = normalizeTerms(blockedTerms);
    if (terms.length === 0) {
      return false;
    }
    const lower = text.toLowerCase();
    for (let i = 0; i < terms.length; i++) {
      if (lower.includes(terms[i])) {
        return true;
      }
    }
    return false;
  }

  function readTextObject(obj) {
    if (!obj || typeof obj !== "object") {
      return "";
    }
    if (typeof obj.simpleText === "string") {
      return obj.simpleText;
    }
    if (Array.isArray(obj.runs)) {
      let out = "";
      for (let i = 0; i < obj.runs.length; i++) {
        if (obj.runs[i] && typeof obj.runs[i].text === "string") {
          out += obj.runs[i].text;
        }
      }
      return out;
    }
    return "";
  }

  function extractFeedCardSearchText(item) {
    if (!item || typeof item !== "object" || Array.isArray(item)) {
      return "";
    }
    const renderer =
      item.videoRenderer ||
      item.compactVideoRenderer ||
      item.gridVideoRenderer ||
      (item.richItemRenderer &&
        item.richItemRenderer.content &&
        item.richItemRenderer.content.videoRenderer);

    if (!renderer || typeof renderer !== "object") {
      return "";
    }

    return [
      readTextObject(renderer.title),
      readTextObject(renderer.longBylineText),
      readTextObject(renderer.shortBylineText),
      readTextObject(renderer.ownerText)
    ]
      .filter(Boolean)
      .join(" ");
  }

  function hasAdRendererKey(obj) {
    if (!obj || typeof obj !== "object" || Array.isArray(obj)) {
      return false;
    }

    for (const key of Object.keys(obj)) {
      if (AD_RENDERER_KEYS.has(key)) {
        return true;
      }
    }

    const richContent = obj.richItemRenderer && obj.richItemRenderer.content;
    if (richContent && typeof richContent === "object") {
      for (const key of Object.keys(richContent)) {
        if (AD_RENDERER_KEYS.has(key)) {
          return true;
        }
      }
    }

    return false;
  }

  function pruneRecursive(node, depth, visited, normalizedTerms, stats) {
    if (depth > 30 || node === null || typeof node !== "object") {
      return node;
    }

    if (visited.has(node)) {
      return node;
    }
    visited.add(node);

    if (Array.isArray(node)) {
      const kept = [];
      for (let i = 0; i < node.length; i++) {
        const item = node[i];
        if (hasAdRendererKey(item)) {
          if (stats) stats.prunedCount++;
          continue;
        }
        if (normalizedTerms.length > 0) {
          const cardText = extractFeedCardSearchText(item);
          if (cardText && matchesBlockedFilter(cardText, normalizedTerms)) {
            if (stats) stats.prunedCount++;
            continue;
          }
        }
        kept.push(pruneRecursive(item, depth + 1, visited, normalizedTerms, stats));
      }
      node.length = 0;
      for (let i = 0; i < kept.length; i++) {
        node.push(kept[i]);
      }
      return node;
    }

    if (Array.isArray(node.adPlacements)) {
      if (stats) stats.prunedCount += node.adPlacements.length;
      node.adPlacements = [];
    }
    if (Array.isArray(node.playerAds)) {
      if (stats) stats.prunedCount += node.playerAds.length;
      node.playerAds = [];
    }
    if (Array.isArray(node.adSlots)) {
      if (stats) stats.prunedCount += node.adSlots.length;
      node.adSlots = [];
    }

    delete node.adBreakHeartbeatParams;
    delete node.adBreakParams;
    delete node.adBlockMessageViewModel;
    delete node.enforcementMessageViewModel;

    if (node.playbackTracking && typeof node.playbackTracking === "object") {
      delete node.playbackTracking.ptrackingUrl;
    }

    const keys = Object.keys(node);
    for (let i = 0; i < keys.length; i++) {
      const key = keys[i];
      if (
        key === "streamingData" ||
        key === "videoDetails" ||
        key === "adPlacements" ||
        key === "playerAds" ||
        key === "adSlots"
      ) {
        continue;
      }

      const child = node[key];
      if (child && typeof child === "object") {
        pruneRecursive(child, depth + 1, visited, normalizedTerms, stats);
      }
    }

    return node;
  }

  function pruneYouTubePayload(payload, options) {
    if (payload === null || typeof payload !== "object") {
      return payload;
    }
    const normalizedTerms = options ? normalizeTerms(options.blockedTerms) : [];
    const stats = options && options.stats ? options.stats : null;
    return pruneRecursive(payload, 0, new WeakSet(), normalizedTerms, stats);
  }

  function findActiveSponsorSegment(segments, currentTimeSeconds) {
    if (!Array.isArray(segments) || !Number.isFinite(currentTimeSeconds)) {
      return null;
    }

    for (let i = 0; i < segments.length; i++) {
      const entry = segments[i];
      if (!entry || !Array.isArray(entry.segment) || entry.segment.length < 2) {
        continue;
      }

      const start = entry.segment[0];
      const end = entry.segment[1];
      if (
        Number.isFinite(start) &&
        Number.isFinite(end) &&
        currentTimeSeconds >= start &&
        currentTimeSeconds < end - 0.25
      ) {
        return {
          segment: [start, end],
          category: typeof entry.category === "string" ? entry.category : "sponsor"
        };
      }
    }

    return null;
  }

  function extractVideoIdFromUrl(urlString) {
    if (typeof urlString !== "string" || urlString.trim() === "") {
      return null;
    }

    try {
      const parsed = new URL(urlString);
      const vParam = parsed.searchParams.get("v");
      if (vParam && /^[A-Za-z0-9_-]{11}$/.test(vParam)) {
        return vParam;
      }

      const pathMatch = parsed.pathname.match(/^\/(?:shorts|live|embed)\/([A-Za-z0-9_-]{11})(?:[/?#]|$)/);
      if (pathMatch) {
        return pathMatch[1];
      }

      return null;
    } catch {
      return null;
    }
  }

  function pickPreferredQuality(availableLevels, preferredQuality) {
    if (
      !Array.isArray(availableLevels) ||
      availableLevels.length === 0 ||
      typeof preferredQuality !== "string" ||
      preferredQuality === "auto"
    ) {
      return null;
    }

    const targetIndex = QUALITY_LADDER.indexOf(preferredQuality);
    if (targetIndex < 0) {
      return null;
    }

    for (let i = targetIndex; i < QUALITY_LADDER.length; i++) {
      if (availableLevels.includes(QUALITY_LADDER[i])) {
        return QUALITY_LADDER[i];
      }
    }
    return availableLevels[0] || null;
  }

  function clampPlaybackSpeed(speed) {
    if (!Number.isFinite(speed)) {
      return 1.0;
    }
    return Math.min(4.0, Math.max(0.25, speed));
  }

  function isValidAbLoop(start, end) {
    return Number.isFinite(start) && Number.isFinite(end) && start >= 0 && end > start + 0.25;
  }

  function shouldTriggerVideoEnded(hasMainVideo, isTargetMainVideo, activeVideoId, isAdShowing) {
    return Boolean(activeVideoId) && Boolean(hasMainVideo) && Boolean(isTargetMainVideo) && !isAdShowing;
  }

  function shouldApplyDefaultPlaybackSpeed(isMusicHost) {
    return !isMusicHost;
  }

  function resolveEndedMediaId(activeVideoId, isMusicHost, musicTitle) {
    if (typeof activeVideoId === "string" && activeVideoId.trim() !== "") {
      return activeVideoId;
    }
    if (isMusicHost && typeof musicTitle === "string" && musicTitle.trim() !== "") {
      return "ytmusic-track";
    }
    return null;
  }

  function classifyHostHotkey(key, code, ctrlKey, shiftKey, altKey) {
    if (key === "F11" && !ctrlKey && !altKey) {
      return "F11";
    }
    if (key === "Escape" && !ctrlKey && !shiftKey && !altKey) {
      return "Escape";
    }
    if (ctrlKey && shiftKey && !altKey && (code === "KeyT" || key === "T" || key === "t")) {
      return "CtrlShiftT";
    }
    if (ctrlKey && !shiftKey && !altKey && (code === "Digit1" || key === "1")) {
      return "SwitchYouTube";
    }
    if (ctrlKey && !shiftKey && !altKey && (code === "Digit2" || key === "2")) {
      return "SwitchMusic";
    }
    if (!ctrlKey && shiftKey && altKey && (code === "KeyP" || key === "P" || key === "p")) {
      return "MusicPlayPause";
    }
    if (!ctrlKey && shiftKey && altKey && (code === "ArrowRight" || key === "ArrowRight")) {
      return "MusicNext";
    }
    if (!ctrlKey && shiftKey && altKey && (code === "ArrowLeft" || key === "ArrowLeft")) {
      return "MusicPrev";
    }
    return null;
  }

  const api = {
    isYouTubeAppHostname,
    isYouTubeMusicHostname,
    needsAudioProcessing,
    sanitizeCssHex,
    sanitizeCssFontFamily,
    buildAppearanceCss,
    parseLrcLines,
    findActiveLrcLineIndex,
    shouldAllowMediaType,
    buildSharpenKernelMatrix,
    buildVideoFilterCss,
    matchesBlockedFilter,
    pruneYouTubePayload,
    findActiveSponsorSegment,
    extractVideoIdFromUrl,
    pickPreferredQuality,
    clampPlaybackSpeed,
    isValidAbLoop,
    shouldTriggerVideoEnded,
    shouldApplyDefaultPlaybackSpeed,
    resolveEndedMediaId,
    classifyHostHotkey
  };

  globalScope.__YOUDECK_CORE__ = api;

  if (typeof module !== "undefined" && module.exports) {
    module.exports = api;
  }
})(typeof globalThis !== "undefined" ? globalThis : window);
