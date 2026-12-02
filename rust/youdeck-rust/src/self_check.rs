use serde_json::{json, Value};
use std::fs;
use std::path::PathBuf;
use std::sync::mpsc;
use std::time::{Duration, Instant};
use webview2_com::Microsoft::Web::WebView2::Win32::{
    ICoreWebView2, COREWEBVIEW2_WEB_ERROR_STATUS_CONNECTION_ABORTED,
    COREWEBVIEW2_WEB_ERROR_STATUS_OPERATION_CANCELED,
};
use webview2_com::{
    wait_with_pump, ExecuteScriptCompletedHandler, NavigationCompletedEventHandler,
};
use windows::core::{BOOL, PCWSTR};
use windows::Win32::Foundation::{HWND, RECT};
use windows::Win32::System::Com::CoTaskMemFree;
use windows::Win32::UI::WindowsAndMessaging::{
    CreateWindowExW, DestroyWindow, DispatchMessageW, GetClientRect, GetWindowRect, IsIconic,
    IsWindowVisible, IsZoomed, PeekMessageW, ShowWindow, TranslateMessage, CW_USEDEFAULT, MSG,
    PM_REMOVE, SW_RESTORE, WS_CLIPCHILDREN, WS_OVERLAPPEDWINDOW,
};

use crate::extensions::prepare_and_discover_extensions;
use crate::scripts::NormalizedUserAgent;
use crate::settings::{resolve_palette, AppSettings, WindowBounds};
use crate::webview_host::{
    apply_normalized_ua, create_controller_sync, create_shared_environment,
    register_doc_start_script, run_app_action, sync_profile_extensions, AppController,
};
use crate::win32_window::{
    apply_window_bounds, create_main_window_pair, from_pwstr, get_dpi_scale, to_wide,
    MAIN_CLASS_NAME,
};

pub fn run_self_check(log_path: Option<PathBuf>) -> i32 {
    let report = match execute_self_check_inner() {
        Ok(val) => val,
        Err(err) => json!({
            "ok": false,
            "error": err,
        }),
    };

    let pretty = serde_json::to_string_pretty(&report).unwrap_or_else(|_| report.to_string());
    if let Some(p) = &log_path {
        if let Some(parent) = p.parent() {
            let _ = fs::create_dir_all(parent);
        }
        let _ = fs::write(p, &pretty);
    }
    println!("{pretty}");

    if report.get("ok").and_then(|v| v.as_bool()) == Some(true) {
        0
    } else {
        1
    }
}

fn execute_self_check_inner() -> Result<Value, String> {
    let stamp = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map(|d| d.as_millis())
        .unwrap_or(0);
    let data_dir = std::env::temp_dir().join(format!("youdeck-rust-selfcheck-{stamp}"));
    let udf = data_dir.join("WebView2");
    fs::create_dir_all(&udf).map_err(|e| format!("mkdir failed: {e}"))?;

    let settings = AppSettings::default();
    let discovered = prepare_and_discover_extensions(&data_dir, &udf);
    let (env, runtime_version) = create_shared_environment(&udf, false)?;

    let title_w = to_wide("YouDeck SelfCheck Host");
    let bounds = WindowBounds {
        x: CW_USEDEFAULT,
        y: CW_USEDEFAULT,
        width: 1280,
        height: 760,
        is_maximized: false,
    };
    let host_hwnd: HWND = unsafe {
        CreateWindowExW(
            Default::default(),
            MAIN_CLASS_NAME,
            PCWSTR(title_w.as_ptr()),
            WS_OVERLAPPEDWINDOW | WS_CLIPCHILDREN,
            bounds.x,
            bounds.y,
            bounds.width,
            bounds.height,
            None,
            None,
            None,
            None,
        )
        .map_err(|e| format!("CreateWindowExW selfcheck failed: {e}"))?
    };

    let (ctrl, wv) = create_controller_sync(&env, host_hwnd)?;
    unsafe {
        let rc = RECT {
            left: 0,
            top: 0,
            right: 1280,
            bottom: 760,
        };
        let _ = ctrl.SetBounds(rc);
        let _ = ctrl.SetIsVisible(false);
    }

    apply_normalized_ua(&wv, &runtime_version);
    let extensions = sync_profile_extensions(&wv, &discovered, true, true);
    let extensions_loaded = extensions.len();
    let ubol_loaded = extensions.iter().any(|e| e.is_ubol);
    let adblock_loaded = extensions.iter().any(|e| e.is_adblock);
    let _doc_script = register_doc_start_script(&wv, &settings, None);

    #[derive(Debug)]
    struct NavEvt {
        success: bool,
        canceled: bool,
        source: String,
    }
    let (nav_tx, nav_rx) = mpsc::channel::<NavEvt>();
    let nav_handler = NavigationCompletedEventHandler::create(Box::new(move |wv_opt, args_opt| {
        let mut success = true;
        let mut canceled = false;
        let mut source = String::new();
        unsafe {
            if let Some(args) = args_opt {
                let mut is_ok = BOOL(0);
                let _ = args.IsSuccess(&mut is_ok);
                success = is_ok.as_bool();
                let mut err = Default::default();
                if args.WebErrorStatus(&mut err).is_ok() {
                    canceled = err == COREWEBVIEW2_WEB_ERROR_STATUS_OPERATION_CANCELED
                        || err == COREWEBVIEW2_WEB_ERROR_STATUS_CONNECTION_ABORTED;
                }
            }
            if let Some(w) = wv_opt {
                let mut pw = windows::core::PWSTR::null();
                if w.Source(&mut pw).is_ok() && !pw.is_null() {
                    source = from_pwstr(pw);
                    CoTaskMemFree(Some(pw.0 as *const _));
                }
            }
        }
        let _ = nav_tx.send(NavEvt {
            success,
            canceled,
            source,
        });
        Ok(())
    }));
    unsafe {
        let _ = wv.add_NavigationCompleted(&nav_handler, &mut 0);
    }

    let yt_ok = navigate_and_wait(&wv, "https://www.youtube.com/", "youtube.com", &nav_rx, 25);
    let mut yt_probe = Value::Null;
    for _ in 0..12 {
        pump_for(Duration::from_millis(250));
        yt_probe = eval_json(
            &wv,
            r#"(() => {
                const v = document.createElement('video');
                return {
                    injected: Boolean(window.__YOUDECK_LOADED__),
                    cmdReady: Boolean(window.__YOUDECK_CMD__ && typeof window.__YOUDECK_CMD__.setVolumeBoost === 'function'),
                    vp9: v.canPlayType('video/webm; codecs="vp09.00.10.08"'),
                    av1: v.canPlayType('video/mp4; codecs="av01.0.04M.08"'),
                    h264: v.canPlayType('video/mp4; codecs="avc1.640028"')
                };
            })()"#,
        );
        if yt_probe.get("injected").and_then(|v| v.as_bool()) == Some(true) {
            break;
        }
    }

    let music_ok = navigate_and_wait(
        &wv,
        "https://music.youtube.com/",
        "music.youtube.com",
        &nav_rx,
        25,
    );
    let mut music_probe = Value::Null;
    for _ in 0..12 {
        pump_for(Duration::from_millis(250));
        music_probe = eval_json(
            &wv,
            r#"(() => ({
                injected: Boolean(window.__YOUDECK_LOADED__),
                musicReady: Boolean(window.__YOUDECK_CMD__ && typeof window.__YOUDECK_CMD__.musicTogglePlay === 'function')
            }))()"#,
        );
        if music_probe.get("injected").and_then(|v| v.as_bool()) == Some(true) {
            break;
        }
    }

    let google_ok = navigate_and_wait(
        &wv,
        "https://accounts.google.com/ServiceLogin?service=youtube",
        "accounts.google.com",
        &nav_rx,
        25,
    );
    pump_for(Duration::from_millis(600));
    let google_probe = eval_json(
        &wv,
        r#"(() => {
            const txt = (document.body && document.body.innerText ? document.body.innerText : '').toLowerCase();
            const href = location.href.toLowerCase();
            const blocked = txt.includes('browser or app may not be secure') || href.includes('disallowed_useragent');
            return {
                injected: Boolean(window.__YOUDECK_LOADED__),
                blocked,
                ua: navigator.userAgent
            };
        })()"#,
    );

    unsafe {
        let _ = ctrl.Close();
        let _ = DestroyWindow(host_hwnd);
    }
    let _ = fs::remove_dir_all(&data_dir);

    let yt_injected = yt_probe.get("injected").and_then(|v| v.as_bool()).unwrap_or(false);
    let vp9_allowed = yt_probe
        .get("vp9")
        .and_then(|v| v.as_str())
        .map(|s| !s.is_empty())
        .unwrap_or(false);
    let av1_blocked = yt_probe
        .get("av1")
        .and_then(|v| v.as_str())
        .map(|s| s.is_empty())
        .unwrap_or(false);
    let h264_allowed = yt_probe
        .get("h264")
        .and_then(|v| v.as_str())
        .map(|s| !s.is_empty())
        .unwrap_or(false);
    let music_injected = music_probe
        .get("injected")
        .and_then(|v| v.as_bool())
        .unwrap_or(false);
    let google_uninjected = !google_probe
        .get("injected")
        .and_then(|v| v.as_bool())
        .unwrap_or(true);
    let google_not_blocked = !google_probe
        .get("blocked")
        .and_then(|v| v.as_bool())
        .unwrap_or(true);
    let runtime_ua = google_probe
        .get("ua")
        .and_then(|v| v.as_str())
        .unwrap_or("")
        .to_string();
    let expected_ua = NormalizedUserAgent::from_runtime_version(&runtime_version).user_agent;
    let ua_clean = !runtime_ua.is_empty() && !runtime_ua.contains("WebView2");

    let all_ok = extensions_loaded >= 2
        && adblock_loaded
        && ubol_loaded
        && yt_ok
        && yt_injected
        && vp9_allowed
        && av1_blocked
        && h264_allowed
        && music_ok
        && music_injected
        && google_ok
        && google_uninjected
        && google_not_blocked
        && ua_clean;

    return Ok(json!({
        "ok": all_ok,
        "appVersion": crate::settings::APP_VERSION,
        "runtimeVersion": runtime_version,
        "extensionsLoaded": extensions_loaded,
        "adblockLoaded": adblock_loaded,
        "ubolLoaded": ubol_loaded,
        "youtubeNavOk": yt_ok,
        "youtubeInjected": yt_injected,
        "vp9Allowed": vp9_allowed,
        "av1Blocked": av1_blocked,
        "h264Allowed": h264_allowed,
        "musicNavOk": music_ok,
        "musicInjected": music_injected,
        "googleNavOk": google_ok,
        "googleUninjected": google_uninjected,
        "googleNotBlocked": google_not_blocked,
        "uaClean": ua_clean,
        "normalizedUa": expected_ua,
        "observedUa": runtime_ua,
    }));

    fn navigate_and_wait(
        wv: &ICoreWebView2,
        url: &str,
        expected_host: &str,
        rx: &mpsc::Receiver<NavEvt>,
        timeout_secs: u64,
    ) -> bool {
        while rx.try_recv().is_ok() {}
        let url_w = to_wide(url);
        unsafe {
            if wv.Navigate(PCWSTR(url_w.as_ptr())).is_err() {
                return false;
            }
        }
        let deadline = Instant::now() + Duration::from_secs(timeout_secs);
        while Instant::now() < deadline {
            pump_once();
            while let Ok(ev) = rx.try_recv() {
                if !ev.success && ev.canceled {
                    continue;
                }
                if ev.success && !ev.source.to_ascii_lowercase().contains(expected_host) {
                    continue;
                }
                return ev.success;
            }
            std::thread::sleep(Duration::from_millis(12));
        }
        false
    }
}

fn eval_json(wv: &ICoreWebView2, expr: &str) -> Value {
    let (tx, rx) = mpsc::channel();
    let handler = ExecuteScriptCompletedHandler::create(Box::new(move |res, pw| {
        let raw = if res.is_ok() && !pw.is_empty() {
            pw
        } else {
            "null".to_string()
        };
        let _ = tx.send(raw);
        Ok(())
    }));
    let w = to_wide(expr);
    unsafe {
        if wv.ExecuteScript(PCWSTR(w.as_ptr()), &handler).is_err() {
            return Value::Null;
        }
    }
    let raw = wait_with_pump(rx).unwrap_or_else(|_| "null".to_string());
    serde_json::from_str(&raw).unwrap_or(Value::Null)
}

pub fn run_stability_test(log_path: Option<PathBuf>) -> i32 {
    let report = match execute_stability_inner() {
        Ok(val) => val,
        Err(err) => json!({
            "ok": false,
            "error": err,
        }),
    };

    let pretty = serde_json::to_string_pretty(&report).unwrap_or_else(|_| report.to_string());
    if let Some(p) = &log_path {
        if let Some(parent) = p.parent() {
            let _ = fs::create_dir_all(parent);
        }
        let _ = fs::write(p, &pretty);
    }
    println!("{pretty}");

    if report.get("ok").and_then(|v| v.as_bool()) == Some(true) {
        0
    } else {
        1
    }
}

fn audit_chrome_dom(chrome_wv: &ICoreWebView2) -> Value {
    eval_json(
        chrome_wv,
        r#"(() => {
            const txt = document.body ? document.body.innerText : '';
            const bad = txt.match(/[\u{1F300}-\u{1FAFF}\u{2600}-\u{27BF}\u{2318}]/gu) || [];
            const ids = ['#titlebar', '#drawer-panel', '#dock-shell', '#content-slot'];
            const rects = [];
            for (const sel of ids) {
                const el = document.querySelector(sel);
                if (!el) continue;
                const cs = getComputedStyle(el);
                if (cs.display === 'none' || cs.visibility === 'hidden') continue;
                const r = el.getBoundingClientRect();
                if (r.width <= 0.5 || r.height <= 0.5) continue;
                rects.push({ sel, r });
            }
            const overlaps = [];
            for (let i = 0; i < rects.length; i++) {
                for (let j = i + 1; j < rects.length; j++) {
                    const a = rects[i].r;
                    const b = rects[j].r;
                    const ix = Math.max(0, Math.min(a.right, b.right) - Math.max(a.left, b.left));
                    const iy = Math.max(0, Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top));
                    if (ix > 1.5 && iy > 1.5) {
                        overlaps.push(`${rects[i].sel}<->${rects[j].sel}:${ix.toFixed(1)}x${iy.toFixed(1)}`);
                    }
                }
            }
            const winBtns = Array.from(document.querySelectorAll('[data-win]'));
            const controlsVisible = winBtns.length >= 3 && winBtns.every(btn => {
                const r = btn.getBoundingClientRect();
                return r.width > 0 && r.height > 0 && r.left >= -0.5 && r.right <= window.innerWidth + 1.0 && r.top >= -0.5 && r.bottom <= window.innerHeight + 1.0;
            });
            const drawer = document.getElementById('drawer-panel');
            const drawerOpen = Boolean(drawer && drawer.classList.contains('open') && getComputedStyle(drawer).display !== 'none');
            const tbSearch = document.getElementById('tb-search');
            const compactSearch = document.getElementById('btn-search-compact');
            const isVis = (el) => Boolean(el && getComputedStyle(el).display !== 'none' && el.getBoundingClientRect().width > 1);
            const duplicateSearchVisible = isVis(tbSearch) && isVis(compactSearch);
            const slot = document.getElementById('content-slot');
            const sr = slot ? slot.getBoundingClientRect() : { width: 0, height: 0 };
            const shell = document.getElementById('app-shell');
            return {
                emojiCount: bad.length,
                overlapCount: overlaps.length,
                overlaps,
                controlsVisible,
                drawerOpen,
                duplicateSearchVisible,
                isMini: Boolean(shell && shell.classList.contains('is-mini')),
                isZen: Boolean(shell && shell.classList.contains('is-zen')),
                contentWidth: Math.round(sr.width),
                contentHeight: Math.round(sr.height),
                innerWidth: window.innerWidth,
                innerHeight: window.innerHeight
            };
        })()"#,
    )
}

fn execute_stability_inner() -> Result<Value, String> {
    let stamp = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map(|d| d.as_millis())
        .unwrap_or(0);
    let data_dir = std::env::temp_dir().join(format!("youdeck-rust-stability-{stamp}"));
    let settings = AppSettings::default();
    let pal = resolve_palette(&settings.appearance);
    let initial_bounds = WindowBounds {
        x: 60,
        y: 40,
        width: 1360,
        height: 840,
        is_maximized: false,
    };

    let win_pair =
        create_main_window_pair("YouDeck Stability Test", &initial_bounds, &pal.canvas_hex, pal.is_light)?;
    let main_hwnd = win_pair.main_hwnd;
    let content_hwnd = win_pair.content_host_hwnd;

    let app = AppController::start(data_dir.clone(), win_pair, settings, None, None, false, false)?;

    let chrome_deadline = Instant::now() + Duration::from_secs(12);
    while Instant::now() < chrome_deadline {
        pump_for(Duration::from_millis(60));
        if app.try_borrow().map(|a| a.chrome_ready).unwrap_or(false) {
            break;
        }
    }
    let chrome_ready = app.try_borrow().map(|a| a.chrome_ready).unwrap_or(false);
    if !chrome_ready {
        return Err("Chrome WebView did not become ready within 12s".to_string());
    }

    let nav_deadline = Instant::now() + Duration::from_secs(6);
    while Instant::now() < nav_deadline {
        pump_for(Duration::from_millis(80));
        if app.try_borrow().map(|a| a.initial_nav_done).unwrap_or(false) {
            break;
        }
    }
    pump_for(Duration::from_millis(350));

    let chrome_wv = app.borrow().chrome_webview.clone();
    let scale = get_dpi_scale(main_hwnd);

    // 1. Minimize & Restore
    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"win_minimize"}"#)
    });
    pump_for(Duration::from_millis(500));
    let min_iconic = unsafe { IsIconic(main_hwnd).as_bool() };
    let min_flag = app.try_borrow().map(|a| a.is_minimized).unwrap_or(false);

    unsafe {
        let _ = ShowWindow(main_hwnd, SW_RESTORE);
    }
    pump_for(Duration::from_millis(550));
    let restored_not_iconic = unsafe { !IsIconic(main_hwnd).as_bool() };
    let restored_flag_clear = app.try_borrow().map(|a| !a.is_minimized).unwrap_or(false);
    let mut crc = RECT::default();
    let content_vis_flag = unsafe { IsWindowVisible(content_hwnd).as_bool() };
    let content_rect_ok = unsafe { GetClientRect(content_hwnd, &mut crc).is_ok() };
    let content_visible_after_restore = content_vis_flag
        && content_rect_ok
        && (crc.right - crc.left) > 100
        && (crc.bottom - crc.top) > 100;
    let min_diag = json!({
        "minIconic": min_iconic,
        "minFlag": min_flag,
        "restoredNotIconic": restored_not_iconic,
        "restoredFlagClear": restored_flag_clear,
        "contentVisibleAfterRestore": content_visible_after_restore,
        "contentVisFlag": content_vis_flag,
        "contentClientRect": [crc.right - crc.left, crc.bottom - crc.top],
        "savedContentRectCss": app.try_borrow().map(|a| json!({
            "x": a.content_rect.x, "y": a.content_rect.y,
            "w": a.content_rect.width, "h": a.content_rect.height,
            "vis": a.content_rect.visible
        })).unwrap_or(Value::Null),
    });
    let minimize_restore_ok = min_iconic
        && min_flag
        && restored_not_iconic
        && restored_flag_clear
        && content_visible_after_restore;

    // 2. Maximize & Restore
    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"win_maximize_toggle"}"#)
    });
    pump_for(Duration::from_millis(400));
    let was_zoomed = unsafe { IsZoomed(main_hwnd).as_bool() };
    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"win_maximize_toggle"}"#)
    });
    pump_for(Duration::from_millis(400));
    let restored_unzoomed = unsafe { !IsZoomed(main_hwnd).as_bool() };
    let maximize_restore_ok = was_zoomed && restored_unzoomed;

    // 3. Floating Resize Shrink Stress
    let sizes = [(1280, 760), (820, 560), (580, 400), (420, 270), (1160, 660)];
    let mut shrink_420_audit = Value::Null;
    for (idx, (w, h)) in sizes.iter().enumerate() {
        let pw = (*w as f64 * scale).round() as i32;
        let ph = (*h as f64 * scale).round() as i32;
        apply_window_bounds(main_hwnd, 80, 60, pw, ph);
        pump_for(Duration::from_millis(260));
        run_app_action(&app, main_hwnd, |a| {
            a.on_telemetry_tick();
            Vec::new()
        });
        pump_for(Duration::from_millis(140));
        if idx == 3 {
            shrink_420_audit = audit_chrome_dom(&chrome_wv);
        }
    }
    let shrink_ok = shrink_420_audit.get("controlsVisible").and_then(Value::as_bool) == Some(true)
        && shrink_420_audit.get("overlapCount").and_then(Value::as_u64) == Some(0)
        && shrink_420_audit.get("emojiCount").and_then(Value::as_u64) == Some(0);

    // 4. Mini Player Enter, Shrink (390x250) & Exit
    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"toggle_mini_player"}"#)
    });
    pump_for(Duration::from_millis(500));
    let mini_entered = app.try_borrow().map(|a| a.is_mini && a.is_topmost).unwrap_or(false);
    let mut mini_enter_rc = RECT::default();
    let (mini_enter_rect_w, mini_enter_rect_h) = unsafe {
        if GetWindowRect(main_hwnd, &mut mini_enter_rc).is_ok() {
            (
                mini_enter_rc.right - mini_enter_rc.left,
                mini_enter_rc.bottom - mini_enter_rc.top,
            )
        } else {
            (0, 0)
        }
    };
    let mini_enter_audit = audit_chrome_dom(&chrome_wv);

    let mini_w = (390.0 * scale).round() as i32;
    let mini_h = (250.0 * scale).round() as i32;
    apply_window_bounds(main_hwnd, 120, 120, mini_w, mini_h);
    pump_for(Duration::from_millis(300));
    let mut mini_shrink_rc = RECT::default();
    let (mini_shrink_rect_w, mini_shrink_rect_h) = unsafe {
        if GetWindowRect(main_hwnd, &mut mini_shrink_rc).is_ok() {
            (
                mini_shrink_rc.right - mini_shrink_rc.left,
                mini_shrink_rc.bottom - mini_shrink_rc.top,
            )
        } else {
            (0, 0)
        }
    };
    let mini_shrink_diag = {
        let mut hrc = RECT::default();
        let mut crc2 = RECT::default();
        let mut ctrl_rc = RECT::default();
        if let Ok(a) = app.try_borrow() {
            unsafe {
                let _ = GetClientRect(a.windows.main_hwnd, &mut hrc);
                let _ = GetClientRect(a.windows.chrome_host_hwnd, &mut crc2);
                let _ = a.chrome_controller.Bounds(&mut ctrl_rc);
            }
        }
        json!({
            "mainClient": [hrc.right - hrc.left, hrc.bottom - hrc.top],
            "chromeHostClient": [crc2.right - crc2.left, crc2.bottom - crc2.top],
            "chromeCtrlBounds": [ctrl_rc.right - ctrl_rc.left, ctrl_rc.bottom - ctrl_rc.top],
        })
    };
    let mini_shrink_audit = audit_chrome_dom(&chrome_wv);

    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"toggle_mini_player"}"#)
    });
    pump_for(Duration::from_millis(500));
    let mini_exited = app
        .try_borrow()
        .map(|a| !a.is_mini && !a.is_topmost)
        .unwrap_or(false);
    let mut restored_rc = RECT::default();
    let restored_width_ok = unsafe {
        GetWindowRect(main_hwnd, &mut restored_rc).is_ok()
            && (restored_rc.right - restored_rc.left) >= (900.0 * scale).round() as i32
    };
    let mini_ok = mini_entered
        && mini_enter_audit.get("isMini").and_then(Value::as_bool) == Some(true)
        && mini_enter_audit.get("controlsVisible").and_then(Value::as_bool) == Some(true)
        && mini_enter_audit.get("overlapCount").and_then(Value::as_u64) == Some(0)
        && mini_enter_audit.get("innerWidth").and_then(Value::as_i64).unwrap_or(9999) <= 500
        && mini_enter_audit.get("innerHeight").and_then(Value::as_i64).unwrap_or(9999) <= 340
        && mini_enter_rect_w > 0
        && mini_enter_rect_w <= (500.0 * scale).round() as i32
        && mini_shrink_audit.get("controlsVisible").and_then(Value::as_bool) == Some(true)
        && mini_shrink_audit.get("contentWidth").and_then(Value::as_i64).unwrap_or(0) > 100
        && mini_shrink_audit.get("contentHeight").and_then(Value::as_i64).unwrap_or(0) > 100
        && mini_shrink_audit.get("innerWidth").and_then(Value::as_i64).unwrap_or(9999) <= 420
        && mini_shrink_audit.get("innerHeight").and_then(Value::as_i64).unwrap_or(9999) <= 280
        && mini_shrink_rect_w > 0
        && mini_shrink_rect_w <= (420.0 * scale).round() as i32
        && mini_exited
        && restored_width_ok;

    // 5. All 10 Drawers Zero-Emoji & Zero-Overlap Audit
    apply_window_bounds(
        main_hwnd,
        60,
        40,
        (1160.0 * scale).round() as i32,
        (660.0 * scale).round() as i32,
    );
    pump_for(Duration::from_millis(220));
    let drawers = [
        "youtube:player",
        "youtube:filters",
        "youtube:adblock",
        "music:settings",
        "music:lyrics",
        "eq",
        "perf",
        "bookmarks",
        "appearance",
        "settings",
    ];
    let mut drawer_audits = Vec::new();
    let mut all_drawers_ok = true;
    for d in drawers {
        let d_owned = d.to_string();
        run_app_action(&app, main_hwnd, move |a| {
            a.send_to_chrome(&json!({ "type": "openDrawer", "drawerId": d_owned }));
            Vec::new()
        });
        pump_for(Duration::from_millis(160));
        let aud = audit_chrome_dom(&chrome_wv);
        let ok = aud.get("emojiCount").and_then(Value::as_u64) == Some(0)
            && aud.get("overlapCount").and_then(Value::as_u64) == Some(0)
            && aud.get("controlsVisible").and_then(Value::as_bool) == Some(true)
            && aud.get("drawerOpen").and_then(Value::as_bool) == Some(true)
            && aud.get("duplicateSearchVisible").and_then(Value::as_bool) == Some(false);
        if !ok {
            all_drawers_ok = false;
        }
        drawer_audits.push(json!({ "drawer": d, "ok": ok, "audit": aud }));
    }

    // 6. Layout Presets Audit (with appearance drawer open)
    run_app_action(&app, main_hwnd, |a| {
        a.send_to_chrome(&json!({ "type": "openDrawer", "drawerId": "appearance" }));
        Vec::new()
    });
    pump_for(Duration::from_millis(140));
    let presets = ["macos-bottom", "studio-right", "cinema-minimal", "windows-rail"];
    let mut preset_audits = Vec::new();
    let mut all_presets_ok = true;
    for p in presets {
        let msg = json!({ "type": "apply_layout_preset", "presetId": p }).to_string();
        run_app_action(&app, main_hwnd, move |a| a.handle_chrome_message(&msg));
        pump_for(Duration::from_millis(240));
        let aud = audit_chrome_dom(&chrome_wv);
        let ok = aud.get("emojiCount").and_then(Value::as_u64) == Some(0)
            && aud.get("overlapCount").and_then(Value::as_u64) == Some(0)
            && aud.get("controlsVisible").and_then(Value::as_bool) == Some(true)
            && aud.get("duplicateSearchVisible").and_then(Value::as_bool) == Some(false);
        if !ok {
            all_presets_ok = false;
        }
        preset_audits.push(json!({ "preset": p, "ok": ok, "audit": aud }));
    }

    // 7. Zen Mode (hides open drawer) & Fullscreen from Maximized restore
    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"toggle_zen"}"#)
    });
    pump_for(Duration::from_millis(260));
    let zen_audit = audit_chrome_dom(&chrome_wv);
    let zen_hides_drawer = zen_audit.get("isZen").and_then(Value::as_bool) == Some(true)
        && zen_audit.get("drawerOpen").and_then(Value::as_bool) == Some(false);
    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"toggle_zen"}"#)
    });
    pump_for(Duration::from_millis(260));

    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"win_maximize_toggle"}"#)
    });
    pump_for(Duration::from_millis(320));
    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"toggle_fullscreen"}"#)
    });
    pump_for(Duration::from_millis(360));
    let fs_entered = app.try_borrow().map(|a| a.is_fullscreen).unwrap_or(false);
    run_app_action(&app, main_hwnd, |a| {
        a.handle_chrome_message(r#"{"type":"toggle_fullscreen"}"#)
    });
    pump_for(Duration::from_millis(360));
    let fs_exited_maximized = app.try_borrow().map(|a| !a.is_fullscreen).unwrap_or(false)
        && unsafe { IsZoomed(main_hwnd).as_bool() };
    let zen_and_fs_ok = zen_hides_drawer && fs_entered && fs_exited_maximized;

    run_app_action(&app, main_hwnd, |a| a.prepare_shutdown());
    pump_for(Duration::from_millis(250));
    crate::win32_window::clear_window_event_handlers();
    let _ = fs::remove_dir_all(&data_dir);

    let all_ok = minimize_restore_ok
        && maximize_restore_ok
        && shrink_ok
        && mini_ok
        && all_drawers_ok
        && all_presets_ok
        && zen_and_fs_ok;

    Ok(json!({
        "ok": all_ok,
        "minimizeRestoreOk": minimize_restore_ok,
        "minDiag": min_diag,
        "maximizeRestoreOk": maximize_restore_ok,
        "shrinkOk": shrink_ok,
        "shrink420Audit": shrink_420_audit,
        "miniOk": mini_ok,
        "miniEnterRect": [mini_enter_rect_w, mini_enter_rect_h],
        "miniEnterAudit": mini_enter_audit,
        "miniShrinkRect": [mini_shrink_rect_w, mini_shrink_rect_h],
        "miniShrinkDiag": mini_shrink_diag,
        "miniShrinkAudit": mini_shrink_audit,
        "allDrawersOk": all_drawers_ok,
        "drawerAudits": drawer_audits,
        "allPresetsOk": all_presets_ok,
        "presetAudits": preset_audits,
        "zenAndFullscreenOk": zen_and_fs_ok,
        "zenHidesDrawer": zen_hides_drawer,
        "fsEntered": fs_entered,
        "fsExitedMaximized": fs_exited_maximized
    }))
}

fn pump_once() {
    unsafe {
        let mut msg = MSG::default();
        while PeekMessageW(&mut msg, None, 0, 0, PM_REMOVE).as_bool() {
            let _ = TranslateMessage(&msg);
            DispatchMessageW(&msg);
        }
    }
}

fn pump_for(dur: Duration) {
    let end = Instant::now() + dur;
    while Instant::now() < end {
        pump_once();
        std::thread::sleep(Duration::from_millis(12));
    }
}
