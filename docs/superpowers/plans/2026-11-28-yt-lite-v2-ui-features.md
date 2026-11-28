# YTLite v2 — Pro Desktop UI/UX Overhaul (Style B, Anti-AI-Slop), Video/Content Filter Studio, & Power-User Suite Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans or superpowers:subagent-driven-development to implement this plan task-by-task.

**Goal:** Upgrade YTLite (`C:\laragon\www\YT\publish\YTLite.exe`) to a monochrome-obsidian Windows 11 desktop workspace (Style B: unified borderless top titlebar + slim permanent left vector-icon rail + right-docked feature/filter drawer + `Ctrl+K` Command Palette + Mini-Player Always-on-Top), fix 1080p video compression via a 3-tier Codec Selector defaulting to `BalancedVp9` (VP9 + H.264, blocking only AV1), and deliver GPU Video Filter Studio, Content/Adblock Filter Manager, Player/Audio Tools, Local Timestamp Bookmarks, and Sleep Timer — keeping **1 single WebView2 instance** and preserving `publish\Data\`.

**Spec:** `C:\laragon\www\YT\docs\superpowers\specs\2026-11-28-yt-lite-v2-ui-features-design.md`

## Review Focus
1. **1080p quality fix (`BalancedVp9` default):** Default `VideoCodecMode.BalancedVp9` blocks `av01` while allowing `vp09`/`vp9`/`avc1` + audio, and old v1 `settings.json` migrates smoothly to `BalancedVp9` (unless explicitly customized) without losing saved settings.
2. **SVG Sharpen / Video Filter neutral fast-path:** When video filters are neutral or bypassed, `buildVideoFilterCss` returns `""`.
3. **Keyword/Channel blocker safety:** `pruneYouTubePayload` removes matching organic feed videos without ever touching `streamingData`, `videoDetails`, or `videostats*` URLs.
4. **Local Bookmarks corruption & timestamp URLs:** `BookmarkStore.Load` backs up corrupt JSON and recovers cleanly; `BuildWatchUrl` formats `&t=<sec>s` cleanly.
5. **Sleep timer accuracy & End-of-Video mode:** `SleepTimerController` fires once on expiry or `TryTriggerOnVideoEnded()`, and `Cancel()` prevents firing.

## Tasks
- Task 1: Save v2 Spec & Plan Docs + Extend `AppSettings`, `VideoFilterPresets`, `BookmarkStore`, `SleepTimerController`, & `CommandPaletteMatcher` (`YTLite.Core`)
- Task 2: Upgrade YouTube JS/SVG/WebAudio Engine (`ytlite-core.js` & `ytlite-inject.js`) with TDD
- Task 3: Native Windows 11 Borderless Chrome, Theme System, Vector Icon Renderer, & Custom Precision Controls
- Task 4: Feature & Filter Studio Right-Docked Panels + `Ctrl+K` Command Palette
- Task 5: Wire `WebView2HostService`, `MainForm` (Style-B Workspace, Mini-Player, Zen Mode, Telemetry), & Updated `--self-check`
- Task 6: Full Test Suite, Portable Publish (Preserving `publish\Data\`), Live `--self-check`, Fresh Pro Code Review, & Delivery
