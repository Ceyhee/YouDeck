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
