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

  const BLOCKED_VIDEO_CODECS_RE = /(?:^|[^a-z0-9])(av01|vp09|vp9|vp8)(?:[^a-z0-9]|$)/i;

  function isYouTubeAppHostname(hostname) {
    if (typeof hostname !== "string" || hostname.trim() === "") {
      return false;
    }
    return YOUTUBE_APP_HOSTS.has(hostname.trim().toLowerCase());
  }

  function shouldAllowMediaType(mimeType, forceH264) {
    if (!forceH264) {
      return true;
    }
    if (typeof mimeType !== "string" || mimeType.trim() === "") {
      return true;
    }

    const lower = mimeType.trim().toLowerCase();
    if (lower.startsWith("audio/")) {
      return true;
    }

    return !BLOCKED_VIDEO_CODECS_RE.test(lower);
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

  function pruneRecursive(node, depth, visited) {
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
          continue;
        }
        kept.push(pruneRecursive(item, depth + 1, visited));
      }
      node.length = 0;
      for (let i = 0; i < kept.length; i++) {
        node.push(kept[i]);
      }
      return node;
    }

    if (Array.isArray(node.adPlacements)) {
      node.adPlacements = [];
    }
    if (Array.isArray(node.playerAds)) {
      node.playerAds = [];
    }
    if (Array.isArray(node.adSlots)) {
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
        pruneRecursive(child, depth + 1, visited);
      }
    }

    return node;
  }

  function pruneYouTubePayload(payload) {
    if (payload === null || typeof payload !== "object") {
      return payload;
    }
    return pruneRecursive(payload, 0, new WeakSet());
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

  const api = {
    isYouTubeAppHostname,
    shouldAllowMediaType,
    pruneYouTubePayload,
    findActiveSponsorSegment,
    extractVideoIdFromUrl
  };

  globalScope.__YTLITE_CORE__ = api;

  if (typeof module !== "undefined" && module.exports) {
    module.exports = api;
  }
})(typeof globalThis !== "undefined" ? globalThis : window);
