import test from "node:test";
import assert from "node:assert/strict";
import { createRequire } from "node:module";

const require = createRequire(import.meta.url);
const core = require("../../src/YTLite/assets/ytlite-core.js");

test("isYouTubeAppHostname allows YouTube app hosts and excludes Google auth/other domains", () => {
  assert.equal(core.isYouTubeAppHostname("www.youtube.com"), true);
  assert.equal(core.isYouTubeAppHostname("youtube.com"), true);
  assert.equal(core.isYouTubeAppHostname("music.youtube.com"), true);
  assert.equal(core.isYouTubeAppHostname("accounts.youtube.com"), false);
  assert.equal(core.isYouTubeAppHostname("accounts.google.com"), false);
  assert.equal(core.isYouTubeAppHostname("studio.youtube.com"), false);
  assert.equal(core.isYouTubeAppHostname("example.com"), false);
  assert.equal(core.isYouTubeAppHostname(""), false);
});

test("shouldAllowMediaType blocks AV1/VP9/VP8 when forceH264=true while keeping H.264 and audio", () => {
  assert.equal(core.shouldAllowMediaType('video/webm; codecs="vp9"', true), false);
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="vp09.00.41.08"', true), false);
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="av01.0.04M.08"', true), false);
  assert.equal(core.shouldAllowMediaType('video/webm; codecs="vp8"', true), false);

  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="avc1.42E01E"', true), true);
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="h264"', true), true);
  assert.equal(core.shouldAllowMediaType('audio/webm; codecs="opus"', true), true);
  assert.equal(core.shouldAllowMediaType('audio/mp4; codecs="mp4a.40.2"', true), true);
  assert.equal(core.shouldAllowMediaType("", true), true);

  assert.equal(core.shouldAllowMediaType('video/webm; codecs="vp9"', false), true);
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="av01.0.04M.08"', false), true);
});

test("pruneYouTubePayload strips ad slots and ad tracking while preserving streams and watchtime", () => {
  const payload = {
    adPlacements: [{ adPlacementRenderer: {} }],
    playerAds: [{ playerLegacyDesktopWatchAdsRenderer: {} }],
    adSlots: [{ adSlotRenderer: {} }],
    adBreakHeartbeatParams: "abc",
    adBreakParams: "xyz",
    playbackTracking: {
      ptrackingUrl: { baseUrl: "https://www.youtube.com/ptracking" },
      videostatsWatchtimeUrl: { baseUrl: "https://www.youtube.com/api/stats/watchtime" },
      videostatsPlaybackUrl: { baseUrl: "https://www.youtube.com/api/stats/playback" }
    },
    streamingData: { formats: [{ itag: 18 }] },
    videoDetails: { videoId: "dQw4w9WgXcQ" },
    auxiliaryUi: {
      messageRenderers: {
        adBlockMessageViewModel: { text: "Adblock warning" }
      }
    },
    contents: {
      twoColumnBrowseResultsRenderer: {
        items: [
          { richItemRenderer: { content: { videoRenderer: { videoId: "keep1" } } } },
          { richItemRenderer: { content: { adSlotRenderer: { ad: true } } } },
          { promotedSparklesWebRenderer: { id: "ad2" } },
          { compactPromotedItemRenderer: { id: "ad3" } },
          { enforcementMessageViewModel: { id: "wall" } }
        ]
      }
    }
  };

  const pruned = core.pruneYouTubePayload(payload);

  assert.deepEqual(pruned.adPlacements, []);
  assert.deepEqual(pruned.playerAds, []);
  assert.deepEqual(pruned.adSlots, []);
  assert.equal(pruned.adBreakHeartbeatParams, undefined);
  assert.equal(pruned.adBreakParams, undefined);
  assert.equal(pruned.playbackTracking.ptrackingUrl, undefined);
  assert.equal(
    pruned.playbackTracking.videostatsWatchtimeUrl.baseUrl,
    "https://www.youtube.com/api/stats/watchtime"
  );
  assert.equal(
    pruned.playbackTracking.videostatsPlaybackUrl.baseUrl,
    "https://www.youtube.com/api/stats/playback"
  );
  assert.equal(pruned.streamingData.formats[0].itag, 18);
  assert.equal(pruned.videoDetails.videoId, "dQw4w9WgXcQ");
  assert.equal(pruned.auxiliaryUi.messageRenderers.adBlockMessageViewModel, undefined);

  const items = pruned.contents.twoColumnBrowseResultsRenderer.items;
  assert.equal(items.length, 1);
  assert.equal(items[0].richItemRenderer.content.videoRenderer.videoId, "keep1");
});

test("pruneYouTubePayload handles null, primitives, and circular references safely", () => {
  assert.equal(core.pruneYouTubePayload(null), null);
  assert.equal(core.pruneYouTubePayload("raw"), "raw");

  const circular = { adPlacements: [{ id: 1 }], videoDetails: { videoId: "abc" } };
  circular.self = circular;
  const result = core.pruneYouTubePayload(circular);
  assert.deepEqual(result.adPlacements, []);
  assert.equal(result.videoDetails.videoId, "abc");
});

test("findActiveSponsorSegment returns matching segment inside active range with 0.25s guard", () => {
  const segments = [
    { segment: [10.0, 25.0], category: "sponsor" },
    { segment: [60.0, 70.0], category: "selfpromo" }
  ];

  assert.equal(core.findActiveSponsorSegment(segments, 9.5), null);
  assert.deepEqual(core.findActiveSponsorSegment(segments, 10.0), {
    segment: [10.0, 25.0],
    category: "sponsor"
  });
  assert.equal(core.findActiveSponsorSegment(segments, 24.8), null);
  assert.deepEqual(core.findActiveSponsorSegment(segments, 65.0), {
    segment: [60.0, 70.0],
    category: "selfpromo"
  });
});

test("extractVideoIdFromUrl extracts 11-char video ids from watch and shorts URLs", () => {
  assert.equal(
    core.extractVideoIdFromUrl("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=42s"),
    "dQw4w9WgXcQ"
  );
  assert.equal(
    core.extractVideoIdFromUrl("https://www.youtube.com/shorts/abcdefghijk"),
    "abcdefghijk"
  );
  assert.equal(core.extractVideoIdFromUrl("https://www.youtube.com/"), null);
  assert.equal(core.extractVideoIdFromUrl("not-a-url"), null);
});

test("shouldAllowMediaType supports 3-tier codec modes (vp9 balanced, best, h264)", () => {
  // Balanced VP9: allows VP9/H264/audio, blocks only AV1
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="av01.0.04M.08"', "vp9"), false);
  assert.equal(core.shouldAllowMediaType('video/webm; codecs="vp9"', "vp9"), true);
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="vp09.00.41.08"', "vp9"), true);
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="avc1.42E01E"', "vp9"), true);
  assert.equal(core.shouldAllowMediaType('audio/webm; codecs="opus"', "vp9"), true);

  // Best Auto: allows everything including AV1
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="av01.0.04M.08"', "best"), true);
  assert.equal(core.shouldAllowMediaType('video/webm; codecs="vp9"', "best"), true);

  // Lite H.264: blocks AV1, VP9, VP8
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="av01.0.04M.08"', "h264"), false);
  assert.equal(core.shouldAllowMediaType('video/webm; codecs="vp9"', "h264"), false);
  assert.equal(core.shouldAllowMediaType('video/mp4; codecs="avc1.42E01E"', "h264"), true);
});

test("buildSharpenKernelMatrix and buildVideoFilterCss enforce neutral fast-path and bypass", () => {
  assert.equal(core.buildSharpenKernelMatrix(0), null);
  assert.equal(
    core.buildSharpenKernelMatrix(50),
    "0 -0.425 0 -0.425 2.700 -0.425 0 -0.425 0"
  );

  const neutral = {
    enabled: true,
    sharpen: 0,
    brightness: 100,
    contrast: 100,
    saturation: 100,
    gamma: 100,
    warmth: 0,
    hue: 0,
    grayscale: 0
  };
  assert.equal(core.buildVideoFilterCss(neutral, false), "");
  assert.equal(core.buildVideoFilterCss({ ...neutral, sharpen: 40, enabled: false }, false), "");
  assert.equal(core.buildVideoFilterCss({ ...neutral, sharpen: 40 }, true), "");

  const tuned = core.buildVideoFilterCss(
    {
      enabled: true,
      sharpen: 35,
      brightness: 105,
      contrast: 110,
      saturation: 120,
      gamma: 95,
      warmth: 25,
      hue: 15,
      grayscale: 10
    },
    false
  );
  assert.match(tuned, /url\(#ytlite-sharpen\)/);
  assert.match(tuned, /url\(#ytlite-gamma\)/);
  assert.match(tuned, /brightness\(1\.05\)/);
  assert.match(tuned, /contrast\(1\.10\)/);
  assert.match(tuned, /saturate\(1\.20\)/);
  assert.match(tuned, /sepia\(0\.25\)/);
  assert.match(tuned, /hue-rotate\(15deg\)/);
  assert.match(tuned, /grayscale\(0\.10\)/);
});

test("pruneYouTubePayload tracks pruned stats and filters blocked keyword/channel feed items safely", () => {
  assert.equal(core.matchesBlockedFilter("React Tutorial", ["  ", "react"]), true);
  assert.equal(core.matchesBlockedFilter("C# Deep Dive", ["  ", "react"]), false);

  const stats = { prunedCount: 0 };
  const payload = {
    adPlacements: [{ id: 1 }],
    videoDetails: { videoId: "v1", title: "Sponsor video title should not break watch" },
    streamingData: { formats: [{ itag: 22 }] },
    playbackTracking: {
      videostatsWatchtimeUrl: { baseUrl: "https://www.youtube.com/api/stats/watchtime" }
    },
    contents: {
      items: [
        {
          richItemRenderer: {
            content: {
              videoRenderer: {
                videoId: "bad1",
                title: { runs: [{ text: "Gacha Clickbait News" }] },
                longBylineText: { runs: [{ text: "NormalChan" }] }
              }
            }
          }
        },
        {
          compactVideoRenderer: {
            videoId: "bad2",
            title: { simpleText: "Normal Title" },
            shortBylineText: { runs: [{ text: "SpamChannel" }] }
          }
        },
        {
          richItemRenderer: {
            content: {
              videoRenderer: {
                videoId: "good1",
                title: { runs: [{ text: "Windows 11 Graphics Pipeline" }] },
                longBylineText: { runs: [{ text: "EngineeringChan" }] }
              }
            }
          }
        }
      ]
    }
  };

  core.pruneYouTubePayload(payload, { blockedTerms: ["clickbait", "spamchannel", "  "], stats });

  assert.equal(stats.prunedCount, 3);
  assert.equal(payload.contents.items.length, 1);
  assert.equal(payload.contents.items[0].richItemRenderer.content.videoRenderer.videoId, "good1");
  assert.equal(payload.streamingData.formats[0].itag, 22);
  assert.equal(payload.videoDetails.videoId, "v1");
});

test("pickPreferredQuality, clampPlaybackSpeed, and isValidAbLoop behave accurately", () => {
  assert.equal(core.pickPreferredQuality(["hd1080", "hd720"], "auto"), null);
  assert.equal(core.pickPreferredQuality(["hd2160", "hd1440", "hd1080", "hd720"], "hd1080"), "hd1080");
  assert.equal(core.pickPreferredQuality(["hd720", "large"], "hd1080"), "hd720");
  assert.equal(core.pickPreferredQuality([], "hd1080"), null);

  assert.equal(core.clampPlaybackSpeed(0.1), 0.25);
  assert.equal(core.clampPlaybackSpeed(5.0), 4.0);
  assert.equal(core.clampPlaybackSpeed(1.5), 1.5);

  assert.equal(core.isValidAbLoop(10, 20), true);
  assert.equal(core.isValidAbLoop(10, 10.1), false);
  assert.equal(core.isValidAbLoop(-1, 10), false);
});

test("shouldTriggerVideoEnded requires main watch video and ignores ad-showing or non-watch videos", () => {
  assert.equal(core.shouldTriggerVideoEnded(true, true, "dQw4w9WgXcQ", false), true);
  assert.equal(core.shouldTriggerVideoEnded(true, true, "dQw4w9WgXcQ", true), false);
  assert.equal(core.shouldTriggerVideoEnded(true, true, null, false), false);
  assert.equal(core.shouldTriggerVideoEnded(true, false, "dQw4w9WgXcQ", false), false);
  assert.equal(core.shouldTriggerVideoEnded(false, false, "dQw4w9WgXcQ", false), false);
});

test("classifyHostHotkey identifies F11, Escape, and Ctrl+Shift+T without hijacking player keys", () => {
  assert.equal(core.classifyHostHotkey("F11", "F11", false, false, false), "F11");
  assert.equal(core.classifyHostHotkey("F11", "F11", false, true, false), "F11");
  assert.equal(core.classifyHostHotkey("F11", "F11", true, false, false), null);
  assert.equal(core.classifyHostHotkey("F11", "F11", false, false, true), null);

  assert.equal(core.classifyHostHotkey("Escape", "Escape", false, false, false), "Escape");
  assert.equal(core.classifyHostHotkey("Escape", "Escape", true, false, false), null);
  assert.equal(core.classifyHostHotkey("Escape", "Escape", false, true, false), null);

  assert.equal(core.classifyHostHotkey("T", "KeyT", true, true, false), "CtrlShiftT");
  assert.equal(core.classifyHostHotkey("t", "KeyT", true, true, false), "CtrlShiftT");
  assert.equal(core.classifyHostHotkey("T", "KeyT", true, true, true), null);
  assert.equal(core.classifyHostHotkey("t", "KeyT", true, false, false), null);

  assert.equal(core.classifyHostHotkey("f", "KeyF", false, false, false), null);
  assert.equal(core.classifyHostHotkey(" ", "Space", false, false, false), null);
  assert.equal(core.classifyHostHotkey("k", "KeyK", false, false, false), null);
});
