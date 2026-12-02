use serde_json::{json, Value};
use std::cell::RefCell;
use std::collections::{HashMap, VecDeque};
use std::path::{Path, PathBuf};
use std::rc::Rc;
use std::sync::{Mutex, OnceLock};
use std::time::{Duration, Instant};
use webview2_com::Microsoft::Web::WebView2::Win32::{
    CreateCoreWebView2EnvironmentWithOptions, ICoreWebView2, ICoreWebView2BrowserExtension,
    ICoreWebView2BrowserExtensionList, ICoreWebView2Controller, ICoreWebView2Controller2,
    ICoreWebView2Environment, ICoreWebView2EnvironmentOptions, ICoreWebView2Profile,
    ICoreWebView2Profile2, ICoreWebView2Profile7, ICoreWebView2Settings2, ICoreWebView2Settings3,
    ICoreWebView2_13, ICoreWebView2_19, COREWEBVIEW2_BROWSING_DATA_KINDS_ALL_DOM_STORAGE,
    COREWEBVIEW2_BROWSING_DATA_KINDS_CACHE_STORAGE, COREWEBVIEW2_BROWSING_DATA_KINDS_COOKIES,
    COREWEBVIEW2_BROWSING_DATA_KINDS_DISK_CACHE, COREWEBVIEW2_COLOR,
    COREWEBVIEW2_KEY_EVENT_KIND_KEY_DOWN, COREWEBVIEW2_KEY_EVENT_KIND_SYSTEM_KEY_DOWN,
    COREWEBVIEW2_MEMORY_USAGE_TARGET_LEVEL_LOW, COREWEBVIEW2_MEMORY_USAGE_TARGET_LEVEL_NORMAL,
    COREWEBVIEW2_MOVE_FOCUS_REASON_PROGRAMMATIC, COREWEBVIEW2_PHYSICAL_KEY_STATUS,
};
use webview2_com::{
    wait_with_pump, AcceleratorKeyPressedEventHandler,
    AddScriptToExecuteOnDocumentCreatedCompletedHandler, BrowserExtensionEnableCompletedHandler,
    ClearBrowsingDataCompletedHandler, ContainsFullScreenElementChangedEventHandler,
    CreateCoreWebView2ControllerCompletedHandler, CreateCoreWebView2EnvironmentCompletedHandler,
    DocumentTitleChangedEventHandler, ExecuteScriptCompletedHandler,
    NavigationCompletedEventHandler, NewWindowRequestedEventHandler,
    ProfileAddBrowserExtensionCompletedHandler, ProfileGetBrowserExtensionsCompletedHandler,
    SourceChangedEventHandler, WebMessageReceivedEventHandler, WindowCloseRequestedEventHandler,
    CoreWebView2EnvironmentOptions,
};
use windows::core::{w, Interface, BOOL, PCWSTR, PWSTR};
use windows::Win32::Foundation::{HWND, RECT};
use windows::Win32::System::Com::CoTaskMemFree;
use windows::Win32::UI::WindowsAndMessaging::{
    DestroyWindow, GetClientRect, IsZoomed, ShowWindow, SW_MAXIMIZE, SW_SHOW,
};

use crate::extensions::{prepare_and_discover_extensions, DiscoveredExtension};
use crate::scripts::{
    build_audio_eq_payload, build_document_start_script, build_video_filters_payload,
    NormalizedUserAgent,
};
use crate::services::{
    check_latest_release, classify_new_window, fetch_synced_lyrics, trim_process_tree_memory,
    PopupAction, TelemetryMonitor,
};
use crate::settings::{
    apply_eq_preset, apply_layout_preset, apply_video_filter_preset, load_bookmarks, now_epoch,
    parse_hex_rgb, resolve_palette, save_bookmarks, AppSettings, AppWorkspaceMode,
    DockVisualStyle, DrawerDockSide, GlassSurfaceStyle, LiveChatMode, RailPosition,
    TitleBarDensity, TitleBarPosition, VideoBookmark, VideoCodecMode, WindowBounds,
    WindowControlStyle, APP_VERSION, THEME_PRESETS,
};
use crate::win32_window::{
    apply_window_bounds, attach_popup_controller, capture_window_png, clear_debounce_save,
    compute_mini_player_bounds, copy_text_to_clipboard, create_popup_window,
    enter_borderless_fullscreen, exit_borderless_fullscreen, from_pwstr, install_tray_icon,
    is_window_minimized_or_hidden, minimize_window, modifier_state, open_shell_target,
    position_content_host, post_bg_wake, read_window_bounds, remove_tray_icon, restore_from_tray,
    restore_window_bounds, save_data_url_png, schedule_debounce_save, set_always_on_top,
    set_frame_theme_meta, set_post_drain_hook, set_title_text, set_window_event_handler,
    start_window_drag, to_wide, toggle_maximize, trigger_app_drain, update_chrome_host_bounds,
    WindowEvent, WindowPair, IDT_DEBOUNCE_SAVE, IDT_TELEMETRY,
};

const CHROME_HTML_TEMPLATE: &str = include_str!("../chrome/index.html");
const CHROME_CSS: &str = include_str!("../chrome/styles.css");
const CHROME_JS: &str = include_str!("../chrome/app.js");

pub enum BgResult {
    Lyrics(Value),
    UpdateCheck(Value),
    CopyTimestampUrl(Option<String>),
    SaveFrameScreenshot(Option<String>),
    DocScriptRegistered { id: String, gen: u64, reload: bool },
    LogoutDone,
    CaptureShowcase(PathBuf),
    AbLoopPoint(String, Option<f64>),
    AddBookmarkInfo(Value),
}

static BG_QUEUE: OnceLock<Mutex<VecDeque<BgResult>>> = OnceLock::new();

fn push_bg_result(main_hwnd: HWND, item: BgResult) {
    let q = BG_QUEUE.get_or_init(|| Mutex::new(VecDeque::new()));
    if let Ok(mut guard) = q.lock() {
        guard.push_back(item);
    }
    post_bg_wake(main_hwnd);
}

pub enum PostBorrowAction {
    StartDrag(HWND),
    Minimize { hwnd: HWND, to_tray: bool },
    ToggleMaximize(HWND),
    EnterMini { hwnd: HWND, x: i32, y: i32, w: i32, h: i32 },
    ExitMini { hwnd: HWND, bounds: Option<WindowBounds> },
    EnterFullscreen(HWND),
    ExitFullscreen { hwnd: HWND, bounds: Option<WindowBounds> },
    RestoreFromTray(HWND),
    Shutdown {
        hwnd: HWND,
        content_ctrl: ICoreWebView2Controller,
        chrome_ctrl: ICoreWebView2Controller,
    },
}

type AppJob = Box<dyn FnOnce(&mut AppController) -> Vec<PostBorrowAction>>;

thread_local! {
    static PENDING_APP_JOBS: RefCell<VecDeque<AppJob>> = RefCell::new(VecDeque::new());
}

fn execute_post_actions(actions: Vec<PostBorrowAction>) {
    for act in actions {
        match act {
            PostBorrowAction::StartDrag(hwnd) => start_window_drag(hwnd),
            PostBorrowAction::Minimize { hwnd, to_tray } => minimize_window(hwnd, to_tray),
            PostBorrowAction::ToggleMaximize(hwnd) => {
                toggle_maximize(hwnd);
            }
            PostBorrowAction::EnterMini { hwnd, x, y, w, h } => {
                apply_window_bounds(hwnd, x, y, w, h);
                set_always_on_top(hwnd, true);
            }
            PostBorrowAction::ExitMini { hwnd, bounds } => {
                set_always_on_top(hwnd, false);
                if let Some(b) = bounds {
                    restore_window_bounds(hwnd, &b);
                }
            }
            PostBorrowAction::EnterFullscreen(hwnd) => {
                let mut preserved = Some(WindowBounds::default());
                enter_borderless_fullscreen(hwnd, &mut preserved);
            }
            PostBorrowAction::ExitFullscreen { hwnd, bounds } => {
                let mut b = bounds;
                exit_borderless_fullscreen(hwnd, &mut b);
            }
            PostBorrowAction::RestoreFromTray(hwnd) => restore_from_tray(hwnd),
            PostBorrowAction::Shutdown {
                hwnd,
                content_ctrl,
                chrome_ctrl,
            } => unsafe {
                let _ = content_ctrl.Close();
                let _ = chrome_ctrl.Close();
                let _ = DestroyWindow(hwnd);
            },
        }
    }
}

pub fn run_app_action<F>(app: &Rc<RefCell<AppController>>, hwnd: HWND, job: F)
where
    F: FnOnce(&mut AppController) -> Vec<PostBorrowAction> + 'static,
{
    let res = match app.try_borrow_mut() {
        Ok(mut guard) => {
            let actions = job(&mut guard);
            drop(guard);
            Ok(actions)
        }
        Err(_) => Err(job),
    };
    match res {
        Ok(actions) => {
            execute_post_actions(actions);
            let has_more = PENDING_APP_JOBS.with(|q| !q.borrow().is_empty());
            if has_more {
                trigger_app_drain(hwnd);
            }
        }
        Err(job) => {
            PENDING_APP_JOBS.with(|q| q.borrow_mut().push_back(Box::new(job)));
            trigger_app_drain(hwnd);
        }
    }
}

fn drain_app_jobs(app: &Rc<RefCell<AppController>>, hwnd: HWND) {
    loop {
        let next = PENDING_APP_JOBS.with(|q| q.borrow_mut().pop_front());
        let Some(job) = next else {
            break;
        };
        let res = match app.try_borrow_mut() {
            Ok(mut guard) => {
                let actions = job(&mut guard);
                drop(guard);
                Ok(actions)
            }
            Err(_) => Err(job),
        };
        match res {
            Ok(actions) => execute_post_actions(actions),
            Err(job) => {
                PENDING_APP_JOBS.with(|q| q.borrow_mut().push_front(job));
                trigger_app_drain(hwnd);
                break;
            }
        }
    }
}

#[derive(Debug, Clone)]
pub struct ExtensionRecord {
    pub id: String,
    pub name: String,
    pub is_ubol: bool,
    pub is_adblock: bool,
    pub interface: ICoreWebView2BrowserExtension,
}

#[derive(Debug, Clone, Default)]
pub struct ContentRectCss {
    pub x: f64,
    pub y: f64,
    pub width: f64,
    pub height: f64,
    pub visible: bool,
}

pub struct AppController {
    pub data_dir: PathBuf,
    pub windows: WindowPair,
    pub env: ICoreWebView2Environment,
    pub chrome_controller: ICoreWebView2Controller,
    pub chrome_webview: ICoreWebView2,
    pub content_controller: ICoreWebView2Controller,
    pub content_webview: ICoreWebView2,
    pub runtime_version: String,
    pub settings: AppSettings,
    pub bookmarks: Vec<VideoBookmark>,
    pub active_mode: AppWorkspaceMode,
    pub pending_mode_switch: Option<(AppWorkspaceMode, Instant)>,
    pub extensions: Vec<ExtensionRecord>,
    pub extensions_loaded: usize,
    pub ubol_ext_id: Option<String>,
    pub doc_script_ids: Vec<String>,
    pub doc_script_gen: u64,
    pub telemetry: TelemetryMonitor,
    pub content_rect: ContentRectCss,
    pub last_content_size: Option<(i32, i32)>,
    pub current_url: String,
    pub page_title: String,
    pub adblock_count: u64,
    pub is_playing: bool,
    pub video_time: f64,
    pub video_duration: f64,
    pub is_mini: bool,
    pub is_zen: bool,
    pub is_fullscreen: bool,
    pub is_topmost: bool,
    pub is_minimized: bool,
    pub last_is_maximized: bool,
    pub telemetry_tick_counter: u32,
    pub ab_loop_a: Option<f64>,
    pub ab_loop_b: Option<f64>,
    pub sleep_end_at: Option<Instant>,
    pub sleep_on_video_end: bool,
    pub sleep_end_guard_until: Option<Instant>,
    pub ram_trim_reset_at: Option<Instant>,
    pub last_auto_trim: Instant,
    pub pre_mini_bounds: Option<WindowBounds>,
    pub pre_fs_bounds: Option<WindowBounds>,
    pub current_music_state: Value,
    pub last_lyrics_key: String,
    pub last_hotkey_times: HashMap<String, Instant>,
    pub tray_installed: bool,
    pub chrome_ready: bool,
    pub initial_nav_done: bool,
    pub cli_open_panel: Option<String>,
    pub cli_capture_shot: Option<PathBuf>,
    pub cli_capture_mini: bool,
    pub shot_scheduled: bool,
}

pub fn create_shared_environment(
    user_data_folder: &Path,
    reduce_gpu_flag: bool,
) -> Result<(ICoreWebView2Environment, String), String> {
    let udf_w = to_wide(&user_data_folder.to_string_lossy());
    let mut args = String::from(
        "--autoplay-policy=no-user-gesture-required \
         --disable-features=msEdgeSidebarV2,msEdgeShopping,Translate,MediaRouter \
         --disable-component-update --disable-breakpad --no-pings \
         --disable-domain-reliability --disable-background-networking \
         --disable-sync --disable-default-apps --metrics-recording-only",
    );
    if reduce_gpu_flag {
        args.push_str(" --disable-smooth-scrolling");
    }
    let args_w = to_wide(&args);

    let env_opts_raw = CoreWebView2EnvironmentOptions::default();
    unsafe {
        env_opts_raw.set_are_browser_extensions_enabled(true);
        env_opts_raw.set_additional_browser_arguments(args);
    }
    let _ = args_w;
    let env_opts: ICoreWebView2EnvironmentOptions = env_opts_raw.into();

    let (tx, rx) = std::sync::mpsc::channel();
    let handler = CreateCoreWebView2EnvironmentCompletedHandler::create(Box::new(
        move |res, env_opt| {
            let out = res.map_err(|e| format!("WebView2 Env error: {e}")).and_then(|_| {
                env_opt.ok_or_else(|| "WebView2 returned null Environment".to_string())
            });
            let _ = tx.send(out);
            Ok(())
        },
    ));

    unsafe {
        CreateCoreWebView2EnvironmentWithOptions(
            PCWSTR::null(),
            PCWSTR(udf_w.as_ptr()),
            &env_opts,
            &handler,
        )
        .map_err(|e| format!("CreateCoreWebView2EnvironmentWithOptions failed: {e}"))?;
    }

    let env = wait_with_pump(rx).map_err(|e| format!("Env wait failed: {e}"))??;
    let mut ver_pwstr = PWSTR::null();
    let runtime_version = unsafe {
        if env.BrowserVersionString(&mut ver_pwstr).is_ok() && !ver_pwstr.is_null() {
            let s = from_pwstr(ver_pwstr);
            CoTaskMemFree(Some(ver_pwstr.0 as *const _));
            s
        } else {
            "134.0.0.0".to_string()
        }
    };
    Ok((env, runtime_version))
}

pub fn create_controller_sync(
    env: &ICoreWebView2Environment,
    parent_hwnd: HWND,
) -> Result<(ICoreWebView2Controller, ICoreWebView2), String> {
    let (tx, rx) = std::sync::mpsc::channel();
    let handler = CreateCoreWebView2ControllerCompletedHandler::create(Box::new(
        move |res, ctrl_opt| {
            let out = res.map_err(|e| format!("Controller error: {e}")).and_then(|_| {
                let ctrl = ctrl_opt.ok_or_else(|| "Null Controller".to_string())?;
                let wv = unsafe { ctrl.CoreWebView2() }.map_err(|e| format!("CoreWebView2: {e}"))?;
                Ok((ctrl, wv))
            });
            let _ = tx.send(out);
            Ok(())
        },
    ));
    unsafe {
        env.CreateCoreWebView2Controller(parent_hwnd, &handler)
            .map_err(|e| format!("CreateCoreWebView2Controller failed: {e}"))?;
    }
    wait_with_pump(rx).map_err(|e| format!("Controller wait failed: {e}"))?
}

fn color_from_hex(hex: &str) -> COREWEBVIEW2_COLOR {
    let (r, g, b) = parse_hex_rgb(hex);
    COREWEBVIEW2_COLOR {
        A: 255,
        R: r,
        G: g,
        B: b,
    }
}

pub fn apply_controller_bg_color(ctrl: &ICoreWebView2Controller, hex: &str) {
    if let Ok(ctrl2) = ctrl.cast::<ICoreWebView2Controller2>() {
        unsafe {
            let _ = ctrl2.SetDefaultBackgroundColor(color_from_hex(hex));
        }
    }
}

pub fn apply_normalized_ua(webview: &ICoreWebView2, runtime_version: &str) {
    let ua = NormalizedUserAgent::from_runtime_version(runtime_version);
    unsafe {
        if let Ok(settings) = webview.Settings() {
            if let Ok(settings2) = settings.cast::<ICoreWebView2Settings2>() {
                let ua_w = to_wide(&ua.user_agent);
                let _ = settings2.SetUserAgent(PCWSTR(ua_w.as_ptr()));
            }
            let _ = settings.SetIsStatusBarEnabled(false);
            let _ = settings.SetAreDefaultContextMenusEnabled(true);
        }
        let m_w = to_wide("Emulation.setUserAgentOverride");
        let p_w = to_wide(&ua.cdp_override_json);
        let _ = webview.CallDevToolsProtocolMethod(
            PCWSTR(m_w.as_ptr()),
            PCWSTR(p_w.as_ptr()),
            None,
        );
    }
}

pub fn register_doc_start_script(
    webview: &ICoreWebView2,
    settings: &AppSettings,
    prev_id: Option<&str>,
) -> Option<String> {
    unsafe {
        if let Some(old_id) = prev_id {
            let old_w = to_wide(old_id);
            let _ = webview.RemoveScriptToExecuteOnDocumentCreated(PCWSTR(old_w.as_ptr()));
        }
        let script = build_document_start_script(settings);
        let script_w = to_wide(&script);
        let (tx, rx) = std::sync::mpsc::channel();
        let handler = AddScriptToExecuteOnDocumentCreatedCompletedHandler::create(Box::new(
            move |res, id_str_arg| {
                let id_str = if res.is_ok() && !id_str_arg.is_empty() {
                    Some(id_str_arg)
                } else {
                    None
                };
                let _ = tx.send(id_str);
                Ok(())
            },
        ));
        if webview
            .AddScriptToExecuteOnDocumentCreated(PCWSTR(script_w.as_ptr()), &handler)
            .is_ok()
        {
            return wait_with_pump(rx).ok().flatten();
        }
        None
    }
}

pub fn register_doc_start_script_async(
    webview: &ICoreWebView2,
    settings: &AppSettings,
    prev_ids: Vec<String>,
    gen: u64,
    reload: bool,
    main_hwnd: HWND,
) {
    unsafe {
        for old_id in prev_ids {
            let old_w = to_wide(&old_id);
            let _ = webview.RemoveScriptToExecuteOnDocumentCreated(PCWSTR(old_w.as_ptr()));
        }
        let script = build_document_start_script(settings);
        let script_w = to_wide(&script);
        let hwnd_val = main_hwnd.0 as usize;
        let handler = AddScriptToExecuteOnDocumentCreatedCompletedHandler::create(Box::new(
            move |res, id_str| {
                if res.is_ok() && !id_str.is_empty() {
                    push_bg_result(
                        HWND(hwnd_val as *mut _),
                        BgResult::DocScriptRegistered {
                            id: id_str,
                            gen,
                            reload,
                        },
                    );
                }
                Ok(())
            },
        ));
        let _ = webview.AddScriptToExecuteOnDocumentCreated(PCWSTR(script_w.as_ptr()), &handler);
    }
}

pub fn sync_profile_extensions(
    webview: &ICoreWebView2,
    discovered: &[DiscoveredExtension],
    adblock_enabled: bool,
    ubol_enabled: bool,
) -> Vec<ExtensionRecord> {
    let mut records = Vec::new();
    let Ok(wv13) = webview.cast::<ICoreWebView2_13>() else {
        return records;
    };
    let Ok(profile): windows::core::Result<ICoreWebView2Profile> = (unsafe { wv13.Profile() }) else {
        return records;
    };
    let Ok(prof7) = profile.cast::<ICoreWebView2Profile7>() else {
        return records;
    };

    let existing_names = read_profile_extensions(&prof7);
    for ext_meta in discovered {
        if existing_names.iter().any(|r| r.name.eq_ignore_ascii_case(&ext_meta.name)) {
            continue;
        }
        let path_w = to_wide(&ext_meta.directory_path.to_string_lossy());
        let (tx, rx) = std::sync::mpsc::channel();
        let handler = ProfileAddBrowserExtensionCompletedHandler::create(Box::new(
            move |res, ext_opt| {
                let _ = tx.send((res.is_ok(), ext_opt));
                Ok(())
            },
        ));
        unsafe {
            if prof7.AddBrowserExtension(PCWSTR(path_w.as_ptr()), &handler).is_ok() {
                let _ = wait_with_pump(rx);
            }
        }
    }

    for rec in read_profile_extensions(&prof7) {
        let is_adblock = rec.name.contains("YouDeck Adblock");
        let is_ubol = rec.name.contains("uBlock Origin Lite");
        let desired_opt = if is_adblock {
            Some(adblock_enabled)
        } else if is_ubol {
            Some(ubol_enabled)
        } else {
            None
        };
        if let Some(desired) = desired_opt {
            let (tx, rx) = std::sync::mpsc::channel();
            let en_handler = BrowserExtensionEnableCompletedHandler::create(Box::new(move |_| {
                let _ = tx.send(());
                Ok(())
            }));
            unsafe {
                if rec.interface.Enable(desired, &en_handler).is_ok() {
                    let _ = wait_with_pump(rx);
                }
            }
        }
        records.push(ExtensionRecord {
            id: rec.id,
            name: rec.name,
            is_ubol,
            is_adblock,
            interface: rec.interface,
        });
    }
    records
}

fn read_profile_extensions(prof7: &ICoreWebView2Profile7) -> Vec<ExtensionRecord> {
    let (tx, rx) = std::sync::mpsc::channel();
    let handler = ProfileGetBrowserExtensionsCompletedHandler::create(Box::new(
        move |_res, list_opt: Option<ICoreWebView2BrowserExtensionList>| {
            let mut out = Vec::new();
            if let Some(list) = list_opt {
                unsafe {
                    let mut count = 0u32;
                    if list.Count(&mut count).is_ok() {
                        for i in 0..count {
                            if let Ok(ext) = list.GetValueAtIndex(i) {
                                let mut id_p = PWSTR::null();
                                let mut name_p = PWSTR::null();
                                let id = if ext.Id(&mut id_p).is_ok() && !id_p.is_null() {
                                    let s = from_pwstr(id_p);
                                    CoTaskMemFree(Some(id_p.0 as *const _));
                                    s
                                } else {
                                    String::new()
                                };
                                let name = if ext.Name(&mut name_p).is_ok() && !name_p.is_null() {
                                    let s = from_pwstr(name_p);
                                    CoTaskMemFree(Some(name_p.0 as *const _));
                                    s
                                } else {
                                    String::new()
                                };
                                let is_ubol = name.contains("uBlock Origin Lite");
                                let is_adblock = name.contains("YouDeck Adblock");
                                out.push(ExtensionRecord {
                                    id,
                                    name,
                                    is_ubol,
                                    is_adblock,
                                    interface: ext,
                                });
                            }
                        }
                    }
                }
            }
            let _ = tx.send(out);
            Ok(())
        },
    ));
    unsafe {
        if prof7.GetBrowserExtensions(&handler).is_ok() {
            return wait_with_pump(rx).unwrap_or_default();
        }
    }
    Vec::new()
}

fn build_chrome_html_bundle() -> String {
    CHROME_HTML_TEMPLATE
        .replace("/*__YOUDECK_CHROME_CSS__*/", CHROME_CSS)
        .replace("/*__YOUDECK_CHROME_JS__*/", CHROME_JS)
}

fn count_active_extensions(extensions: &[ExtensionRecord], adblock: bool, ubol: bool) -> usize {
    extensions
        .iter()
        .filter(|e| {
            if e.is_adblock {
                adblock
            } else if e.is_ubol {
                ubol
            } else {
                true
            }
        })
        .count()
}

fn wire_auth_popup_webview(
    pwv: &ICoreWebView2,
    popup_hwnd: HWND,
    env: ICoreWebView2Environment,
    runtime_ver: String,
    pal_light: bool,
) {
    apply_normalized_ua(pwv, &runtime_ver);
    let hwnd_val = popup_hwnd.0 as usize;
    let close_h = WindowCloseRequestedEventHandler::create(Box::new(move |_, _| {
        unsafe {
            let _ = DestroyWindow(HWND(hwnd_val as *mut _));
        }
        Ok(())
    }));
    unsafe {
        let _ = pwv.add_WindowCloseRequested(&close_h, &mut 0);
    }

    let nw_h = NewWindowRequestedEventHandler::create(Box::new(move |wv_opt, args_opt| {
        let (Some(wv), Some(args)) = (wv_opt, args_opt) else {
            return Ok(());
        };
        unsafe {
            let mut uri_p = PWSTR::null();
            let target_url = if args.Uri(&mut uri_p).is_ok() && !uri_p.is_null() {
                let s = from_pwstr(uri_p);
                CoTaskMemFree(Some(uri_p.0 as *const _));
                s
            } else {
                String::new()
            };
            let mut src_p = PWSTR::null();
            let source_url = if wv.Source(&mut src_p).is_ok() && !src_p.is_null() {
                let s = from_pwstr(src_p);
                CoTaskMemFree(Some(src_p.0 as *const _));
                s
            } else {
                String::new()
            };
            match classify_new_window(&target_url, &source_url, true) {
                PopupAction::Ignore => {
                    let _ = args.SetHandled(true);
                }
                PopupAction::OpenExternalBrowser => {
                    let _ = args.SetHandled(true);
                    open_shell_target(&target_url);
                }
                PopupAction::NavigateMainWindow => {
                    let _ = args.SetHandled(true);
                    let url_w = to_wide(&target_url);
                    let _ = wv.Navigate(PCWSTR(url_w.as_ptr()));
                }
                PopupAction::OpenAuthPopup => {
                    let Ok(deferral) = args.GetDeferral() else {
                        let _ = args.SetHandled(true);
                        return Ok(());
                    };
                    let owner = HWND(hwnd_val as *mut _);
                    let Ok(child_hwnd) = create_popup_window(
                        owner,
                        "Verifikasi Akun Google — YouDeck",
                        520,
                        680,
                        pal_light,
                    ) else {
                        let _ = args.SetHandled(true);
                        let _ = deferral.Complete();
                        return Ok(());
                    };
                    let args_clone = args.clone();
                    let env_nested = env.clone();
                    let rt_nested = runtime_ver.clone();
                    let ctrl_h = CreateCoreWebView2ControllerCompletedHandler::create(Box::new(
                        move |res, ctrl_opt| {
                            let mut ok = false;
                            if res.is_ok() {
                                if let Some(pctrl) = ctrl_opt {
                                    if let Ok(nested_wv) = pctrl.CoreWebView2() {
                                        wire_auth_popup_webview(
                                            &nested_wv,
                                            child_hwnd,
                                            env_nested.clone(),
                                            rt_nested.clone(),
                                            pal_light,
                                        );
                                        attach_popup_controller(child_hwnd, pctrl);
                                        let _ = args_clone.SetNewWindow(&nested_wv);
                                        ok = true;
                                    }
                                }
                            }
                            if !ok {
                                let _ = DestroyWindow(child_hwnd);
                            }
                            let _ = args_clone.SetHandled(true);
                            let _ = deferral.Complete();
                            Ok(())
                        },
                    ));
                    let _ = env.CreateCoreWebView2Controller(child_hwnd, &ctrl_h);
                }
            }
        }
        Ok(())
    }));
    unsafe {
        let _ = pwv.add_NewWindowRequested(&nw_h, &mut 0);
    }
}

impl AppController {
    pub fn start(
        data_dir: PathBuf,
        windows: WindowPair,
        settings: AppSettings,
        open_panel: Option<String>,
        capture_shot: Option<PathBuf>,
        capture_mini: bool,
        start_maximized: bool,
    ) -> Result<Rc<RefCell<Self>>, String> {
        let udf = data_dir.join("WebView2");
        let _ = std::fs::create_dir_all(&udf);

        let discovered = prepare_and_discover_extensions(&data_dir, &udf);
        let (env, runtime_version) =
            create_shared_environment(&udf, settings.performance.effective_reduce_gpu())?;

        let pal = resolve_palette(&settings.appearance);

        let (chrome_controller, chrome_webview) =
            create_controller_sync(&env, windows.chrome_host_hwnd)?;
        apply_controller_bg_color(&chrome_controller, &pal.canvas_hex);
        unsafe {
            let mut rc = RECT::default();
            let _ = GetClientRect(windows.chrome_host_hwnd, &mut rc);
            let _ = chrome_controller.SetBounds(rc);
            let _ = chrome_controller.SetIsVisible(true);
            let _ = chrome_controller.SetZoomFactor(1.0);
            if let Ok(s) = chrome_webview.Settings() {
                let _ = s.SetIsStatusBarEnabled(false);
                let _ = s.SetAreDefaultContextMenusEnabled(false);
                let _ = s.SetAreDefaultScriptDialogsEnabled(false);
                let _ = s.SetIsZoomControlEnabled(false);
                let _ = s.SetIsBuiltInErrorPageEnabled(false);
                if let Ok(s3) = s.cast::<ICoreWebView2Settings3>() {
                    let _ = s3.SetAreBrowserAcceleratorKeysEnabled(false);
                }
            }
        }

        let (content_controller, content_webview) =
            create_controller_sync(&env, windows.content_host_hwnd)?;
        apply_controller_bg_color(&content_controller, &pal.canvas_hex);
        apply_normalized_ua(&content_webview, &runtime_version);
        unsafe {
            let mut rc = RECT::default();
            let _ = GetClientRect(windows.content_host_hwnd, &mut rc);
            let _ = content_controller.SetBounds(rc);
            let _ = content_controller.SetIsVisible(true);
        }

        let extensions = sync_profile_extensions(
            &content_webview,
            &discovered,
            settings.adblock_enabled,
            settings.ublock_origin_enabled,
        );
        let ubol_ext_id = extensions.iter().find(|e| e.is_ubol).map(|e| e.id.clone());
        let extensions_loaded = count_active_extensions(
            &extensions,
            settings.adblock_enabled,
            settings.ublock_origin_enabled,
        );

        let initial_doc_id = register_doc_start_script(&content_webview, &settings, None);
        let doc_script_ids = initial_doc_id.into_iter().collect();
        let bookmarks = load_bookmarks(&data_dir);
        let startup_mode = settings.music.startup_mode;
        let initial_url = startup_mode.home_url().to_string();

        let tray_installed = if settings.minimize_to_tray || settings.close_to_tray {
            install_tray_icon(windows.main_hwnd)
        } else {
            false
        };

        let glass_off = settings.appearance.glass_style == GlassSurfaceStyle::Off;
        let _ = set_frame_theme_meta(
            windows.main_hwnd,
            &pal.canvas_hex,
            false,
            false,
            pal.is_light,
            glass_off,
        );

        let last_is_maximized = start_maximized || unsafe { IsZoomed(windows.main_hwnd).as_bool() };
        let app = Rc::new(RefCell::new(Self {
            data_dir,
            windows,
            env,
            chrome_controller,
            chrome_webview,
            content_controller,
            content_webview,
            runtime_version,
            settings,
            bookmarks,
            active_mode: startup_mode,
            pending_mode_switch: None,
            extensions,
            extensions_loaded,
            ubol_ext_id,
            doc_script_ids,
            doc_script_gen: 1,
            telemetry: TelemetryMonitor::new(),
            content_rect: ContentRectCss::default(),
            last_content_size: None,
            current_url: initial_url.clone(),
            page_title: "YouDeck".to_string(),
            adblock_count: 0,
            is_playing: false,
            video_time: 0.0,
            video_duration: 0.0,
            is_mini: false,
            is_zen: false,
            is_fullscreen: false,
            is_topmost: false,
            is_minimized: false,
            last_is_maximized,
            telemetry_tick_counter: 0,
            ab_loop_a: None,
            ab_loop_b: None,
            sleep_end_at: None,
            sleep_on_video_end: false,
            sleep_end_guard_until: None,
            ram_trim_reset_at: None,
            last_auto_trim: Instant::now(),
            pre_mini_bounds: None,
            pre_fs_bounds: None,
            current_music_state: json!({ "isMusicHost": startup_mode == AppWorkspaceMode::YouTubeMusic, "paused": true }),
            last_lyrics_key: String::new(),
            last_hotkey_times: HashMap::new(),
            tray_installed,
            chrome_ready: false,
            initial_nav_done: false,
            cli_open_panel: open_panel,
            cli_capture_shot: capture_shot,
            cli_capture_mini: capture_mini,
            shot_scheduled: false,
        }));

        Self::wire_events(&app)?;

        let main_hwnd = app.borrow().windows.main_hwnd;
        let app_for_win = Rc::clone(&app);
        set_window_event_handler(move |ev| {
            let Ok(mut guard) = app_for_win.try_borrow_mut() else {
                return false;
            };
            let actions = guard.handle_window_event(ev);
            drop(guard);
            execute_post_actions(actions);
            true
        });

        let app_for_drain = Rc::clone(&app);
        set_post_drain_hook(move || {
            drain_app_jobs(&app_for_drain, main_hwnd);
        });

        {
            let b = app.borrow();
            let chrome_html = build_chrome_html_bundle();
            let html_w = to_wide(&chrome_html);
            let url_w = to_wide(&initial_url);
            unsafe {
                let _ = b.chrome_webview.NavigateToString(PCWSTR(html_w.as_ptr()));
                let _ = b.content_webview.Navigate(PCWSTR(url_w.as_ptr()));
            }
        }

        unsafe {
            let _ = ShowWindow(main_hwnd, if start_maximized { SW_MAXIMIZE } else { SW_SHOW });
        }
        trigger_app_drain(main_hwnd);

        Ok(app)
    }

    fn wire_events(app: &Rc<RefCell<Self>>) -> Result<(), String> {
        let (main_hwnd, chrome_wv, chrome_ctrl, content_wv, content_ctrl, env_for_nw, rt_for_nw) = {
            let b = app.borrow();
            (
                b.windows.main_hwnd,
                b.chrome_webview.clone(),
                b.chrome_controller.clone(),
                b.content_webview.clone(),
                b.content_controller.clone(),
                b.env.clone(),
                b.runtime_version.clone(),
            )
        };

        unsafe {
            let app_c = Rc::clone(app);
            let msg_handler = WebMessageReceivedEventHandler::create(Box::new(move |_, args_opt| {
                if let Some(args) = args_opt {
                    let mut pw = PWSTR::null();
                    if args.WebMessageAsJson(&mut pw).is_ok() && !pw.is_null() {
                        let raw = from_pwstr(pw);
                        CoTaskMemFree(Some(pw.0 as *const _));
                        run_app_action(&app_c, main_hwnd, move |a| a.handle_chrome_message(&raw));
                    }
                }
                Ok(())
            }));
            let _ = chrome_wv.add_WebMessageReceived(&msg_handler, &mut 0);

            let app_nav = Rc::clone(app);
            let nav_handler = NavigationCompletedEventHandler::create(Box::new(move |_, _| {
                run_app_action(&app_nav, main_hwnd, |a| a.on_chrome_loaded());
                Ok(())
            }));
            let _ = chrome_wv.add_NavigationCompleted(&nav_handler, &mut 0);

            let app_acc1 = Rc::clone(app);
            let acc_chrome = AcceleratorKeyPressedEventHandler::create(Box::new(move |_, args_opt| {
                if let Some(args) = args_opt {
                    let mut kind = Default::default();
                    let mut vkey = 0u32;
                    let mut pks = COREWEBVIEW2_PHYSICAL_KEY_STATUS::default();
                    let _ = args.KeyEventKind(&mut kind);
                    let _ = args.VirtualKey(&mut vkey);
                    let _ = args.PhysicalKeyStatus(&mut pks);
                    if kind == COREWEBVIEW2_KEY_EVENT_KIND_KEY_DOWN
                        || kind == COREWEBVIEW2_KEY_EVENT_KIND_SYSTEM_KEY_DOWN
                    {
                        let (ctrl, shift, alt) = modifier_state();
                        let is_repeat = pks.WasKeyDown.as_bool();
                        if let Ok(mut guard) = app_acc1.try_borrow_mut() {
                            let (handled, actions) = guard.handle_accelerator_with_mods(
                                vkey, false, ctrl, shift, alt, is_repeat,
                            );
                            drop(guard);
                            execute_post_actions(actions);
                            if handled {
                                let _ = args.SetHandled(true);
                            }
                        } else if is_known_accelerator(vkey, false, ctrl, shift, alt) {
                            let _ = args.SetHandled(true);
                            if !is_repeat {
                                let app_q = Rc::clone(&app_acc1);
                                run_app_action(&app_q, main_hwnd, move |a| {
                                    a.handle_accelerator_with_mods(
                                        vkey, false, ctrl, shift, alt, false,
                                    )
                                    .1
                                });
                            }
                        }
                    }
                }
                Ok(())
            }));
            let _ = chrome_ctrl.add_AcceleratorKeyPressed(&acc_chrome, &mut 0);

            let app_acc2 = Rc::clone(app);
            let acc_content = AcceleratorKeyPressedEventHandler::create(Box::new(move |_, args_opt| {
                if let Some(args) = args_opt {
                    let mut kind = Default::default();
                    let mut vkey = 0u32;
                    let mut pks = COREWEBVIEW2_PHYSICAL_KEY_STATUS::default();
                    let _ = args.KeyEventKind(&mut kind);
                    let _ = args.VirtualKey(&mut vkey);
                    let _ = args.PhysicalKeyStatus(&mut pks);
                    if kind == COREWEBVIEW2_KEY_EVENT_KIND_KEY_DOWN
                        || kind == COREWEBVIEW2_KEY_EVENT_KIND_SYSTEM_KEY_DOWN
                    {
                        let (ctrl, shift, alt) = modifier_state();
                        let is_repeat = pks.WasKeyDown.as_bool();
                        if let Ok(mut guard) = app_acc2.try_borrow_mut() {
                            let (handled, actions) = guard.handle_accelerator_with_mods(
                                vkey, true, ctrl, shift, alt, is_repeat,
                            );
                            drop(guard);
                            execute_post_actions(actions);
                            if handled {
                                let _ = args.SetHandled(true);
                            }
                        } else if is_known_accelerator(vkey, true, ctrl, shift, alt) {
                            let _ = args.SetHandled(true);
                            if !is_repeat {
                                let app_q = Rc::clone(&app_acc2);
                                run_app_action(&app_q, main_hwnd, move |a| {
                                    a.handle_accelerator_with_mods(
                                        vkey, true, ctrl, shift, alt, false,
                                    )
                                    .1
                                });
                            }
                        }
                    }
                }
                Ok(())
            }));
            let _ = content_ctrl.add_AcceleratorKeyPressed(&acc_content, &mut 0);

            let app_msg2 = Rc::clone(app);
            let content_msg = WebMessageReceivedEventHandler::create(Box::new(move |_, args_opt| {
                if let Some(args) = args_opt {
                    let mut pw = PWSTR::null();
                    if args.WebMessageAsJson(&mut pw).is_ok() && !pw.is_null() {
                        let raw = from_pwstr(pw);
                        CoTaskMemFree(Some(pw.0 as *const _));
                        run_app_action(&app_msg2, main_hwnd, move |a| a.handle_content_message(&raw));
                    }
                }
                Ok(())
            }));
            let _ = content_wv.add_WebMessageReceived(&content_msg, &mut 0);

            let app_src = Rc::clone(app);
            let src_handler = SourceChangedEventHandler::create(Box::new(move |wv_opt, _| {
                if let Some(wv) = wv_opt {
                    let mut pw = PWSTR::null();
                    if wv.Source(&mut pw).is_ok() && !pw.is_null() {
                        let url = from_pwstr(pw);
                        CoTaskMemFree(Some(pw.0 as *const _));
                        run_app_action(&app_src, main_hwnd, move |a| {
                            a.on_content_source_changed(&url);
                            Vec::new()
                        });
                    }
                }
                Ok(())
            }));
            let _ = content_wv.add_SourceChanged(&src_handler, &mut 0);

            let app_cnav = Rc::clone(app);
            let cnav_handler = NavigationCompletedEventHandler::create(Box::new(move |wv_opt, args_opt| {
                if let Some(wv) = wv_opt {
                    let mut is_ok = BOOL(1);
                    if let Some(args) = args_opt {
                        let _ = args.IsSuccess(&mut is_ok);
                    }
                    let mut pw = PWSTR::null();
                    let url = if wv.Source(&mut pw).is_ok() && !pw.is_null() {
                        let s = from_pwstr(pw);
                        CoTaskMemFree(Some(pw.0 as *const _));
                        s
                    } else {
                        String::new()
                    };
                    let success = is_ok.as_bool();
                    run_app_action(&app_cnav, main_hwnd, move |a| {
                        a.on_content_nav_completed(&url, success);
                        Vec::new()
                    });
                }
                Ok(())
            }));
            let _ = content_wv.add_NavigationCompleted(&cnav_handler, &mut 0);

            let app_title = Rc::clone(app);
            let title_handler = DocumentTitleChangedEventHandler::create(Box::new(move |wv_opt, _| {
                if let Some(wv) = wv_opt {
                    let mut pw = PWSTR::null();
                    if wv.DocumentTitle(&mut pw).is_ok() && !pw.is_null() {
                        let t = from_pwstr(pw);
                        CoTaskMemFree(Some(pw.0 as *const _));
                        run_app_action(&app_title, main_hwnd, move |a| {
                            a.on_document_title_changed(&t);
                            Vec::new()
                        });
                    }
                }
                Ok(())
            }));
            let _ = content_wv.add_DocumentTitleChanged(&title_handler, &mut 0);

            let app_fs = Rc::clone(app);
            let fs_handler = ContainsFullScreenElementChangedEventHandler::create(Box::new(move |wv_opt, _| {
                if let Some(wv) = wv_opt {
                    let mut has_fs = BOOL(0);
                    if wv.ContainsFullScreenElement(&mut has_fs).is_ok() {
                        let fs = has_fs.as_bool();
                        run_app_action(&app_fs, main_hwnd, move |a| a.on_dom_fullscreen_changed(fs));
                    }
                }
                Ok(())
            }));
            let _ = content_wv.add_ContainsFullScreenElementChanged(&fs_handler, &mut 0);

            let app_nw = Rc::clone(app);
            let nw_handler = NewWindowRequestedEventHandler::create(Box::new(move |wv_opt, args_opt| {
                let (Some(wv), Some(args)) = (wv_opt, args_opt) else {
                    return Ok(());
                };
                let mut uri_p = PWSTR::null();
                let target_url = if args.Uri(&mut uri_p).is_ok() && !uri_p.is_null() {
                    let s = from_pwstr(uri_p);
                    CoTaskMemFree(Some(uri_p.0 as *const _));
                    s
                } else {
                    String::new()
                };
                let mut src_p = PWSTR::null();
                let source_url = if wv.Source(&mut src_p).is_ok() && !src_p.is_null() {
                    let s = from_pwstr(src_p);
                    CoTaskMemFree(Some(src_p.0 as *const _));
                    s
                } else {
                    String::new()
                };

                match classify_new_window(&target_url, &source_url, false) {
                    PopupAction::Ignore => {
                        let _ = args.SetHandled(true);
                    }
                    PopupAction::OpenExternalBrowser => {
                        let _ = args.SetHandled(true);
                        open_shell_target(&target_url);
                    }
                    PopupAction::NavigateMainWindow => {
                        let _ = args.SetHandled(true);
                        let url_w = to_wide(&target_url);
                        let _ = wv.Navigate(PCWSTR(url_w.as_ptr()));
                    }
                    PopupAction::OpenAuthPopup => {
                        let Ok(deferral) = args.GetDeferral() else {
                            let _ = args.SetHandled(true);
                            return Ok(());
                        };
                        let pal_light = app_nw
                            .try_borrow()
                            .map(|a| resolve_palette(&a.settings.appearance).is_light)
                            .unwrap_or(false);
                        let env_clone = env_for_nw.clone();
                        let runtime_ver = rt_for_nw.clone();
                        let Ok(popup_hwnd) = create_popup_window(
                            main_hwnd,
                            "Login Akun Google — YouDeck",
                            540,
                            700,
                            pal_light,
                        ) else {
                            let _ = args.SetHandled(true);
                            let _ = deferral.Complete();
                            return Ok(());
                        };

                        let args_clone = args.clone();
                        let env_for_popup = env_clone.clone();
                        let ctrl_handler = CreateCoreWebView2ControllerCompletedHandler::create(Box::new(
                            move |res, ctrl_opt| {
                                let mut ok = false;
                                if res.is_ok() {
                                    if let Some(pctrl) = ctrl_opt {
                                        if let Ok(pwv) = pctrl.CoreWebView2() {
                                            wire_auth_popup_webview(
                                                &pwv,
                                                popup_hwnd,
                                                env_for_popup.clone(),
                                                runtime_ver.clone(),
                                                pal_light,
                                            );
                                            attach_popup_controller(popup_hwnd, pctrl);
                                            let _ = args_clone.SetNewWindow(&pwv);
                                            ok = true;
                                        }
                                    }
                                }
                                if !ok {
                                    let _ = DestroyWindow(popup_hwnd);
                                }
                                let _ = args_clone.SetHandled(true);
                                let _ = deferral.Complete();
                                Ok(())
                            },
                        ));
                        let _ = env_clone.CreateCoreWebView2Controller(popup_hwnd, &ctrl_handler);
                    }
                }
                Ok(())
            }));
            let _ = content_wv.add_NewWindowRequested(&nw_handler, &mut 0);
        }

        Ok(())
    }

    fn on_chrome_loaded(&mut self) -> Vec<PostBorrowAction> {
        self.chrome_ready = true;
        self.push_init_to_chrome();
        self.push_state_to_chrome();
        if let Some(panel) = self.cli_open_panel.take() {
            let msg = json!({ "type": "openDrawer", "drawerId": panel });
            self.send_to_chrome(&msg);
        }
        let mut actions = Vec::new();
        if self.cli_capture_mini {
            self.cli_capture_mini = false;
            actions = self.toggle_mini_player();
        }
        self.maybe_trigger_cli_capture();
        actions
    }

    fn on_content_source_changed(&mut self, url: &str) {
        self.current_url = url.to_string();
        if let Some(real_mode) = mode_from_url(url) {
            self.active_mode = real_mode;
            self.pending_mode_switch = None;
            if real_mode == AppWorkspaceMode::YouTube {
                self.current_music_state = json!({ "isMusicHost": false, "paused": true });
            }
        }
        self.ab_loop_a = None;
        self.ab_loop_b = None;
        if self
            .sleep_end_guard_until
            .map(|t| Instant::now() < t)
            .unwrap_or(false)
        {
            self.execute_player_cmd("pauseVideo", &[]);
        }
        self.push_state_to_chrome();
    }

    fn on_content_nav_completed(&mut self, url: &str, is_success: bool) {
        if !url.is_empty() {
            self.current_url = url.to_string();
        }
        let committed_mode = mode_from_url(&self.current_url);
        if let Some(real_mode) = committed_mode {
            self.active_mode = real_mode;
            if real_mode == AppWorkspaceMode::YouTube {
                self.current_music_state = json!({ "isMusicHost": false, "paused": true });
            }
        }
        if let Some((pending, _)) = self.pending_mode_switch.take() {
            if !is_success && committed_mode != Some(pending) {
                self.send_toast("Perpindahan dibatalkan — tetap di halaman saat ini");
            }
        }
        self.initial_nav_done = true;
        if self.is_mini {
            self.execute_player_cmd("setMiniPlayerMode", &[json!(true)]);
        }
        if self
            .sleep_end_guard_until
            .map(|t| Instant::now() < t)
            .unwrap_or(false)
        {
            self.execute_player_cmd("pauseVideo", &[]);
        }
        self.push_state_to_chrome();
        self.maybe_trigger_cli_capture();
    }

    fn on_document_title_changed(&mut self, doc_title: &str) {
        let cleaned = doc_title
            .trim()
            .trim_end_matches(" - YouTube")
            .trim_end_matches(" - YouTube Music")
            .trim();
        self.page_title = if cleaned.is_empty() {
            "YouDeck".to_string()
        } else {
            cleaned.to_string()
        };
        let win_title = if self.page_title == "YouDeck" {
            "YouDeck v4.0.0".to_string()
        } else {
            format!("{} — YouDeck", self.page_title)
        };
        set_title_text(self.windows.main_hwnd, &win_title);
        self.push_state_to_chrome();
    }

    fn on_dom_fullscreen_changed(&mut self, has_fs: bool) -> Vec<PostBorrowAction> {
        self.set_fullscreen_mode(has_fs)
    }

    fn maybe_trigger_cli_capture(&mut self) {
        if self.chrome_ready && self.initial_nav_done && !self.shot_scheduled {
            if let Some(path) = self.cli_capture_shot.clone() {
                self.shot_scheduled = true;
                let hwnd_val = self.windows.main_hwnd.0 as usize;
                std::thread::spawn(move || {
                    std::thread::sleep(Duration::from_millis(3500));
                    let hwnd = HWND(hwnd_val as *mut _);
                    push_bg_result(hwnd, BgResult::CaptureShowcase(path));
                });
            }
        }
    }

    fn handle_window_event(&mut self, ev: WindowEvent) -> Vec<PostBorrowAction> {
        match ev {
            WindowEvent::Minimized => {
                self.is_minimized = true;
                Vec::new()
            }
            WindowEvent::Resized(cw, ch) => {
                let was_minimized = self.is_minimized;
                self.is_minimized = false;
                let prev_max = self.last_is_maximized;
                let now_max = unsafe { IsZoomed(self.windows.main_hwnd).as_bool() };
                self.last_is_maximized = now_max;

                unsafe {
                    let rc = RECT {
                        left: 0,
                        top: 0,
                        right: cw,
                        bottom: ch,
                    };
                    let _ = self.chrome_controller.SetBounds(rc);
                    let _ = self.chrome_controller.NotifyParentWindowPositionChanged();
                    let _ = self.content_controller.NotifyParentWindowPositionChanged();
                }
                self.reposition_content_view();
                if was_minimized {
                    self.send_to_chrome(&json!({ "type": "syncLayout" }));
                }
                if was_minimized || prev_max != now_max {
                    self.push_state_to_chrome();
                }
                if !self.is_mini && !self.is_fullscreen && !self.is_zen && !self.is_minimized {
                    if let Some(b) = read_window_bounds(self.windows.main_hwnd) {
                        self.settings.window = Some(b);
                        schedule_debounce_save(self.windows.main_hwnd);
                    }
                }
                Vec::new()
            }
            WindowEvent::Moved => {
                unsafe {
                    let _ = self.chrome_controller.NotifyParentWindowPositionChanged();
                    let _ = self.content_controller.NotifyParentWindowPositionChanged();
                }
                if !self.is_mini && !self.is_fullscreen && !self.is_zen && !self.is_minimized {
                    if let Some(b) = read_window_bounds(self.windows.main_hwnd) {
                        self.settings.window = Some(b);
                        schedule_debounce_save(self.windows.main_hwnd);
                    }
                }
                Vec::new()
            }
            WindowEvent::DpiChanged => {
                self.last_content_size = None;
                let (cw, ch) = update_chrome_host_bounds(
                    self.windows.main_hwnd,
                    self.windows.chrome_host_hwnd,
                    self.is_fullscreen,
                    self.is_zen,
                );
                unsafe {
                    let rc = RECT {
                        left: 0,
                        top: 0,
                        right: cw,
                        bottom: ch,
                    };
                    let _ = self.chrome_controller.SetBounds(rc);
                }
                self.reposition_content_view();
                self.send_to_chrome(&json!({ "type": "syncLayout" }));
                Vec::new()
            }
            WindowEvent::Timer(id) => {
                if id == IDT_DEBOUNCE_SAVE {
                    clear_debounce_save(self.windows.main_hwnd);
                    let _ = self.settings.save(&self.data_dir);
                } else if id == IDT_TELEMETRY {
                    self.on_telemetry_tick();
                }
                Vec::new()
            }
            WindowEvent::BgWake => self.drain_bg_results(),
            WindowEvent::TrayRestore => {
                self.is_minimized = false;
                self.send_to_chrome(&json!({ "type": "syncLayout" }));
                self.push_state_to_chrome();
                vec![PostBorrowAction::RestoreFromTray(self.windows.main_hwnd)]
            }
            WindowEvent::TaskbarCreated => {
                if self.tray_installed {
                    self.tray_installed = install_tray_icon(self.windows.main_hwnd);
                }
                Vec::new()
            }
            WindowEvent::TrayExit => self.prepare_shutdown(),
            WindowEvent::CloseRequested => {
                if self.settings.close_to_tray && !self.shot_scheduled {
                    if !self.tray_installed {
                        self.tray_installed = install_tray_icon(self.windows.main_hwnd);
                    }
                    if self.tray_installed {
                        return vec![PostBorrowAction::Minimize {
                            hwnd: self.windows.main_hwnd,
                            to_tray: true,
                        }];
                    }
                }
                self.prepare_shutdown()
            }
        }
    }

    pub(crate) fn prepare_shutdown(&mut self) -> Vec<PostBorrowAction> {
        if !self.is_mini && !self.is_fullscreen && !self.is_zen && !self.is_minimized {
            if let Some(b) = read_window_bounds(self.windows.main_hwnd) {
                self.settings.window = Some(b);
            }
        }
        let _ = self.settings.save(&self.data_dir);
        remove_tray_icon(self.windows.main_hwnd);
        vec![PostBorrowAction::Shutdown {
            hwnd: self.windows.main_hwnd,
            content_ctrl: self.content_controller.clone(),
            chrome_ctrl: self.chrome_controller.clone(),
        }]
    }

    pub(crate) fn on_telemetry_tick(&mut self) {
        self.telemetry_tick_counter = self.telemetry_tick_counter.wrapping_add(1);

        if let Some(until) = self.sleep_end_guard_until {
            if Instant::now() < until {
                self.execute_player_cmd("pauseVideo", &[]);
            } else {
                self.sleep_end_guard_until = None;
            }
        }

        if let Some(reset_at) = self.ram_trim_reset_at {
            if Instant::now() >= reset_at {
                self.ram_trim_reset_at = None;
                unsafe {
                    if let Ok(wv19) = self.content_webview.cast::<ICoreWebView2_19>() {
                        let _ = wv19
                            .SetMemoryUsageTargetLevel(COREWEBVIEW2_MEMORY_USAGE_TARGET_LEVEL_NORMAL);
                    }
                }
            }
        }

        let mut sleep_expired = false;
        if let Some(end_at) = self.sleep_end_at {
            if Instant::now() >= end_at {
                self.sleep_end_at = None;
                self.sleep_end_guard_until = Some(Instant::now() + Duration::from_secs(6));
                self.execute_player_cmd("pauseVideo", &[]);
                self.send_toast("Sleep Timer berakhir — pemutaran dijeda");
                sleep_expired = true;
            }
        }

        let trim_mins = self.settings.performance.auto_trim_ram_interval_minutes;
        if trim_mins > 0
            && self.last_auto_trim.elapsed() >= Duration::from_secs((trim_mins as u64) * 60)
        {
            self.perform_ram_trim(false);
        }

        if self.is_minimized || is_window_minimized_or_hidden(self.windows.main_hwnd) {
            return;
        }

        let need_sleep_tick = self.sleep_end_at.is_some();
        if sleep_expired
            || need_sleep_tick
            || self.telemetry_tick_counter % 2 == 0
            || self.telemetry_tick_counter <= 2
        {
            let mut child_pid = 0u32;
            unsafe {
                let _ = self.content_webview.BrowserProcessId(&mut child_pid);
            }
            self.telemetry.sample(child_pid);
            self.push_state_to_chrome();
        }
    }

    fn drain_bg_results(&mut self) -> Vec<PostBorrowAction> {
        let items: Vec<BgResult> = {
            let q = BG_QUEUE.get_or_init(|| Mutex::new(VecDeque::new()));
            let Ok(mut guard) = q.lock() else {
                return Vec::new();
            };
            guard.drain(..).collect()
        };

        for item in items {
            match item {
                BgResult::Lyrics(payload) => {
                    self.send_to_chrome(&json!({ "type": "lyrics", "payload": payload }));
                }
                BgResult::UpdateCheck(payload) => {
                    self.send_to_chrome(&json!({ "type": "updateCheck", "payload": payload }));
                }
                BgResult::CopyTimestampUrl(url_opt) => {
                    let target = url_opt.unwrap_or_else(|| self.current_url.clone());
                    if copy_text_to_clipboard(self.windows.main_hwnd, &target) {
                        self.send_toast("Tautan URL + Timestamp disalin");
                    }
                }
                BgResult::SaveFrameScreenshot(data_opt) => {
                    if let Some(data_url) = data_opt {
                        match save_data_url_png(&data_url, None) {
                            Ok(p) => {
                                self.send_toast(&format!(
                                    "Screenshot disimpan: {}",
                                    p.file_name().unwrap_or_default().to_string_lossy()
                                ));
                            }
                            Err(e) => self.send_toast(&e),
                        }
                    } else {
                        let base = std::env::var_os("USERPROFILE")
                            .map(|p| PathBuf::from(p).join("Pictures").join("YouDeck"))
                            .unwrap_or_else(|| std::env::temp_dir().join("YouDeckShots"));
                        let ms = std::time::SystemTime::now()
                            .duration_since(std::time::UNIX_EPOCH)
                            .map(|d| d.as_millis())
                            .unwrap_or(0);
                        let out = base.join(format!("YouDeck-Window-{ms}.png"));
                        match capture_window_png(self.windows.main_hwnd, &out) {
                            Ok(_) => self.send_toast(&format!(
                                "Screenshot disimpan: {}",
                                out.file_name().unwrap_or_default().to_string_lossy()
                            )),
                            Err(e) => self.send_toast(&e),
                        }
                    }
                }
                BgResult::DocScriptRegistered { id, gen, reload } => {
                    if gen < self.doc_script_gen {
                        let old_w = to_wide(&id);
                        unsafe {
                            let _ = self
                                .content_webview
                                .RemoveScriptToExecuteOnDocumentCreated(PCWSTR(old_w.as_ptr()));
                        }
                    } else {
                        self.doc_script_ids.push(id);
                        if reload {
                            unsafe {
                                let _ = self.content_webview.Reload();
                            }
                        }
                    }
                }
                BgResult::LogoutDone => {
                    let url_w = to_wide("https://www.youtube.com/");
                    unsafe {
                        let _ = self.content_webview.Navigate(PCWSTR(url_w.as_ptr()));
                    }
                    self.send_toast("Sesi akun & cookie dibersihkan");
                }
                BgResult::CaptureShowcase(path) => {
                    let _ = capture_window_png(self.windows.main_hwnd, &path);
                    return self.prepare_shutdown();
                }
                BgResult::AbLoopPoint(which, val) => {
                    let Some(t) = val else {
                        self.send_toast("Tidak ada video aktif untuk A-B Loop");
                        continue;
                    };
                    if which == "b" {
                        if let Some(a) = self.ab_loop_a {
                            if t <= a + 0.25 {
                                self.send_toast("Titik B harus setelah Titik A");
                                continue;
                            }
                        }
                        self.ab_loop_b = Some(t);
                    } else {
                        self.ab_loop_a = Some(t);
                        if let Some(b) = self.ab_loop_b {
                            if b <= t + 0.25 {
                                self.ab_loop_b = None;
                            }
                        }
                    }
                    self.execute_player_cmd(
                        "setAbLoop",
                        &[json!(self.ab_loop_a), json!(self.ab_loop_b)],
                    );
                    self.push_state_to_chrome();
                    self.send_toast(&format!(
                        "Titik {} disetel di {:.1}d",
                        which.to_uppercase(),
                        t
                    ));
                }
                BgResult::AddBookmarkInfo(info) => {
                    let vid = info
                        .get("videoId")
                        .and_then(|x| x.as_str())
                        .unwrap_or("")
                        .trim()
                        .to_string();
                    let raw_title = info
                        .get("title")
                        .and_then(|x| x.as_str())
                        .filter(|s| !s.trim().is_empty())
                        .unwrap_or(&self.page_title);
                    let title = raw_title
                        .trim()
                        .trim_end_matches(" - YouTube Music")
                        .trim_end_matches(" - YouTube")
                        .trim()
                        .to_string();
                    let fallback_ch = if self.active_mode == AppWorkspaceMode::YouTubeMusic {
                        "YouTube Music"
                    } else {
                        "YouTube"
                    };
                    let channel = info
                        .get("channel")
                        .and_then(|x| x.as_str())
                        .map(|s| s.trim())
                        .filter(|s| !s.is_empty())
                        .unwrap_or(fallback_ch)
                        .to_string();
                    let ts = info
                        .get("currentTime")
                        .and_then(|x| x.as_f64())
                        .map(|f| f.round() as i32)
                        .unwrap_or(0)
                        .max(0);
                    let note = self.current_url.clone();
                    let ms = std::time::SystemTime::now()
                        .duration_since(std::time::UNIX_EPOCH)
                        .map(|d| d.as_millis())
                        .unwrap_or(0);
                    let item = VideoBookmark {
                        id: format!("bm_{ms}"),
                        video_id: vid,
                        title: if title.is_empty() { "Video YouTube".to_string() } else { title },
                        channel,
                        timestamp_seconds: ts,
                        note,
                        created_at_epoch: now_epoch(),
                    };
                    self.bookmarks.retain(|b| {
                        if !item.video_id.is_empty() {
                            !(b.video_id == item.video_id && b.timestamp_seconds == item.timestamp_seconds)
                        } else {
                            b.note != item.note
                        }
                    });
                    self.bookmarks.insert(0, item);
                    let _ = save_bookmarks(&self.data_dir, &self.bookmarks);
                    self.push_bookmarks_updated_to_chrome();
                    self.send_toast("Video disimpan ke Bookmark");
                }
            }
        }
        Vec::new()
    }

    fn reposition_content_view(&mut self) {
        if self.is_minimized {
            return;
        }
        let (pw, ph) = position_content_host(
            self.windows.main_hwnd,
            self.windows.content_host_hwnd,
            self.is_fullscreen,
            self.is_zen,
            self.content_rect.x,
            self.content_rect.y,
            self.content_rect.width,
            self.content_rect.height,
            self.content_rect.visible,
        );
        if pw > 0 && ph > 0 {
            if self.last_content_size != Some((pw, ph)) {
                self.last_content_size = Some((pw, ph));
                unsafe {
                    let rc = RECT {
                        left: 0,
                        top: 0,
                        right: pw,
                        bottom: ph,
                    };
                    let _ = self.content_controller.SetBounds(rc);
                }
            }
        } else {
            self.last_content_size = None;
        }
    }

    pub(crate) fn send_to_chrome(&self, payload: &Value) {
        if !self.chrome_ready {
            return;
        }
        let js = format!(
            "window.__YOUDECK_CHROME__ && window.__YOUDECK_CHROME__.receive({});",
            payload
        );
        let w = to_wide(&js);
        unsafe {
            let _ = self.chrome_webview.ExecuteScript(PCWSTR(w.as_ptr()), None);
        }
    }

    fn send_toast(&self, text: &str) {
        self.send_to_chrome(&json!({ "type": "toast", "text": text }));
    }

    fn push_settings_updated_to_chrome(&self) {
        let pal = resolve_palette(&self.settings.appearance);
        self.send_to_chrome(&json!({
            "type": "settingsUpdated",
            "settings": self.settings,
            "palette": pal,
        }));
    }

    fn push_bookmarks_updated_to_chrome(&self) {
        self.send_to_chrome(&json!({
            "type": "bookmarksUpdated",
            "bookmarks": self.bookmarks,
        }));
    }

    fn push_init_to_chrome(&self) {
        let pal = resolve_palette(&self.settings.appearance);
        let presets: Vec<Value> = THEME_PRESETS
            .iter()
            .map(|p| {
                json!({
                    "id": p.id,
                    "label": p.label,
                    "isLight": p.is_light,
                    "accentHex": p.accent_hex,
                    "chromeHex": p.chrome_hex,
                    "canvasHex": p.canvas_hex,
                    "drawerHex": p.drawer_hex,
                    "surfaceHex": p.surface_hex,
                    "textHex": p.text_hex,
                })
            })
            .collect();
        self.send_to_chrome(&json!({
            "type": "init",
            "settings": self.settings,
            "presets": presets,
            "palette": pal,
            "bookmarks": self.bookmarks,
            "extensionsLoaded": self.extensions_loaded,
            "uBlockLoaded": self.ubol_ext_id.is_some(),
            "versions": {
                "app": APP_VERSION,
                "webview2": self.runtime_version,
            }
        }));
    }

    fn push_state_to_chrome(&self) {
        let (mut can_back, mut can_fwd) = (BOOL(0), BOOL(0));
        unsafe {
            let _ = self.content_webview.CanGoBack(&mut can_back);
            let _ = self.content_webview.CanGoForward(&mut can_fwd);
        }
        let sleep_rem = self
            .sleep_end_at
            .map(|t| t.saturating_duration_since(Instant::now()).as_secs())
            .unwrap_or(0);
        let is_maximized = unsafe { IsZoomed(self.windows.main_hwnd).as_bool() };
        let mode_str = match self.active_mode {
            AppWorkspaceMode::YouTube => "youTube",
            AppWorkspaceMode::YouTubeMusic => "youTubeMusic",
        };
        self.send_to_chrome(&json!({
            "type": "state",
            "adblockCount": self.adblock_count,
            "codecMode": self.settings.effective_codec_mode_string(),
            "canGoBack": can_back.as_bool(),
            "canGoForward": can_fwd.as_bool(),
            "url": self.current_url,
            "title": self.page_title,
            "mode": mode_str,
            "isPlaying": self.is_playing,
            "isPaused": !self.is_playing,
            "videoTime": self.video_time,
            "videoDuration": self.video_duration,
            "extensionsLoaded": self.extensions_loaded,
            "abLoop": { "a": self.ab_loop_a, "b": self.ab_loop_b },
            "eqActive": self.settings.audio_eq.enabled,
            "isMini": self.is_mini,
            "isZen": self.is_zen,
            "isFullscreen": self.is_fullscreen,
            "isTopmost": self.is_topmost,
            "isMaximized": is_maximized,
            "sleepRemainingSec": sleep_rem,
            "sleepOnVideoEnd": self.sleep_on_video_end,
            "telemetry": self.telemetry.latest,
            "musicState": self.current_music_state,
        }));
    }

    fn execute_content_updater(&self, fn_name: &str, payload: &Value) {
        let js = format!("window.{fn_name} && window.{fn_name}({payload});");
        let w = to_wide(&js);
        unsafe {
            let _ = self.content_webview.ExecuteScript(PCWSTR(w.as_ptr()), None);
        }
    }

    fn execute_player_cmd(&self, fn_name: &str, args: &[Value]) {
        let arg_str: Vec<String> = args.iter().map(|v| v.to_string()).collect();
        let js = format!(
            "window.__YOUDECK_CMD__ && window.__YOUDECK_CMD__.{fn_name} && window.__YOUDECK_CMD__.{fn_name}({});",
            arg_str.join(", ")
        );
        let w = to_wide(&js);
        unsafe {
            let _ = self.content_webview.ExecuteScript(PCWSTR(w.as_ptr()), None);
        }
    }

    fn refresh_doc_start_script(&mut self, reload_after: bool) {
        self.doc_script_gen = self.doc_script_gen.wrapping_add(1);
        let prev_ids: Vec<String> = self.doc_script_ids.drain(..).collect();
        register_doc_start_script_async(
            &self.content_webview,
            &self.settings,
            prev_ids,
            self.doc_script_gen,
            reload_after,
            self.windows.main_hwnd,
        );
    }

    fn apply_frame_meta_and_sync(&mut self) {
        let pal = resolve_palette(&self.settings.appearance);
        let glass_off = self.settings.appearance.glass_style == GlassSurfaceStyle::Off;
        if let Some((cw, ch)) = set_frame_theme_meta(
            self.windows.main_hwnd,
            &pal.canvas_hex,
            self.is_fullscreen,
            self.is_zen,
            pal.is_light,
            glass_off,
        ) {
            unsafe {
                let rc = RECT {
                    left: 0,
                    top: 0,
                    right: cw,
                    bottom: ch,
                };
                let _ = self.chrome_controller.SetBounds(rc);
                let _ = self.chrome_controller.NotifyParentWindowPositionChanged();
            }
        }
        self.reposition_content_view();
    }

    fn apply_all_live_to_content(&mut self, previous_effective_codec: &str) {
        self.settings.clamp();
        let next_effective_codec = self.settings.effective_codec_mode_string();
        let codec_changed = previous_effective_codec != next_effective_codec;
        self.refresh_doc_start_script(codec_changed);

        let pal = resolve_palette(&self.settings.appearance);
        let full_cfg = crate::scripts::build_config_json(&self.settings);
        let js = format!(
            "window.__YOUDECK_APPLY_CONFIG__ && window.__YOUDECK_APPLY_CONFIG__({full_cfg}); window.__YOUDECK_APPLY_QUALITY__ && window.__YOUDECK_APPLY_QUALITY__(true); window.__YOUDECK_SYNC_SCROLLBAR__ && window.__YOUDECK_SYNC_SCROLLBAR__({}, {});",
            pal.is_light,
            self.settings.appearance.sync_page_colors
        );
        let w = to_wide(&js);
        unsafe {
            let _ = self.content_webview.ExecuteScript(PCWSTR(w.as_ptr()), None);
        }

        apply_controller_bg_color(&self.chrome_controller, &pal.canvas_hex);
        apply_controller_bg_color(&self.content_controller, &pal.canvas_hex);
        self.apply_frame_meta_and_sync();

        let need_tray = self.settings.minimize_to_tray || self.settings.close_to_tray;
        if need_tray && !self.tray_installed {
            self.tray_installed = install_tray_icon(self.windows.main_hwnd);
        } else if !need_tray && self.tray_installed {
            remove_tray_icon(self.windows.main_hwnd);
            self.tray_installed = false;
        }

        if codec_changed {
            self.send_toast(&format!(
                "Codec diubah ke {} — memuat ulang halaman",
                next_effective_codec.to_uppercase()
            ));
        }

        schedule_debounce_save(self.windows.main_hwnd);
        self.push_settings_updated_to_chrome();
        self.push_state_to_chrome();
    }

    fn toggle_extension_flag(&mut self, is_ubol: bool, enabled: bool) {
        for ext in &self.extensions {
            if (is_ubol && ext.is_ubol) || (!is_ubol && ext.is_adblock) {
                unsafe {
                    let _ = ext.interface.Enable(enabled, None);
                }
            }
        }
        self.extensions_loaded = count_active_extensions(
            &self.extensions,
            self.settings.adblock_enabled,
            self.settings.ublock_origin_enabled,
        );
    }

    fn perform_ram_trim(&mut self, manual: bool) {
        let mut child_pid = 0u32;
        unsafe {
            let _ = self.content_webview.BrowserProcessId(&mut child_pid);
            if let Ok(wv19) = self.content_webview.cast::<ICoreWebView2_19>() {
                let _ = wv19.SetMemoryUsageTargetLevel(COREWEBVIEW2_MEMORY_USAGE_TARGET_LEVEL_LOW);
            }
        }
        self.ram_trim_reset_at = Some(Instant::now() + Duration::from_secs(5));
        trim_process_tree_memory(child_pid);
        self.last_auto_trim = Instant::now();
        self.telemetry.sample(child_pid);
        self.push_state_to_chrome();
        if manual {
            self.send_toast(&format!(
                "RAM di-trim — pemakaian saat ini {:.0} MB",
                self.telemetry.latest.ram_mb
            ));
        }
    }

    fn handle_content_message(&mut self, raw_json: &str) -> Vec<PostBorrowAction> {
        let Ok(v) = serde_json::from_str::<Value>(raw_json) else {
            return Vec::new();
        };
        let msg_type = v.get("type").and_then(|x| x.as_str()).unwrap_or("");
        match msg_type {
            "stats" => {
                let delta = v.get("blockedDelta").and_then(|x| x.as_u64()).unwrap_or(0);
                self.adblock_count = self.adblock_count.saturating_add(delta);
                self.push_state_to_chrome();
            }
            "playback" => {
                self.is_playing = v.get("playing").and_then(|x| x.as_bool()).unwrap_or(false);
                if self.is_playing
                    && self
                        .sleep_end_guard_until
                        .map(|t| Instant::now() < t)
                        .unwrap_or(false)
                {
                    self.execute_player_cmd("pauseVideo", &[]);
                }
                self.push_state_to_chrome();
            }
            "videoTime" => {
                if let Some(t) = v.get("currentTime").and_then(|x| x.as_f64()) {
                    self.video_time = t;
                }
                if let Some(d) = v.get("duration").and_then(|x| x.as_f64()) {
                    self.video_duration = d;
                }
                if let Some(p) = v.get("paused").and_then(|x| x.as_bool()) {
                    self.is_playing = !p;
                }
                self.push_state_to_chrome();
            }
            "musicState" => {
                self.current_music_state = v.clone();
                if let Some(t) = v.get("currentTime").and_then(|x| x.as_f64()) {
                    self.video_time = t;
                }
                if let Some(d) = v.get("duration").and_then(|x| x.as_f64()) {
                    self.video_duration = d;
                }
                if self.settings.music.synced_lyrics_enabled {
                    let title = v.get("title").and_then(|x| x.as_str()).unwrap_or("").trim();
                    let artist = v.get("artist").and_then(|x| x.as_str()).unwrap_or("").trim();
                    let key = format!("{title}|{artist}");
                    if !title.is_empty() && key != self.last_lyrics_key {
                        self.last_lyrics_key = key;
                        self.spawn_lyrics_fetch(title.to_string(), artist.to_string());
                    }
                }
                self.push_state_to_chrome();
            }
            "videoEnded" => {
                if self.sleep_on_video_end {
                    self.sleep_on_video_end = false;
                    self.sleep_end_at = None;
                    self.sleep_end_guard_until = Some(Instant::now() + Duration::from_secs(6));
                    self.execute_player_cmd("pauseVideo", &[]);
                    self.send_toast("Video berakhir — Sleep Timer menghentikan pemutaran");
                    self.push_state_to_chrome();
                }
            }
            "hotkey" => {
                let key = v.get("key").and_then(|x| x.as_str()).unwrap_or("");
                let had_fs = v
                    .get("hadDomFullscreen")
                    .and_then(|x| x.as_bool())
                    .unwrap_or(false);
                return self.handle_named_hotkey(key, had_fs).1;
            }
            _ => {}
        }
        Vec::new()
    }

    fn spawn_lyrics_fetch(&self, title: String, artist: String) {
        let hwnd_val = self.windows.main_hwnd.0 as usize;
        std::thread::spawn(move || {
            let res = fetch_synced_lyrics(&title, &artist);
            push_bg_result(HWND(hwnd_val as *mut _), BgResult::Lyrics(res));
        });
    }

    fn handle_named_hotkey(&mut self, key: &str, had_dom_fs: bool) -> (bool, Vec<PostBorrowAction>) {
        if let Some(prev) = self.last_hotkey_times.get(key) {
            if prev.elapsed() < Duration::from_millis(240) {
                return (key != "Escape", Vec::new());
            }
        }
        self.last_hotkey_times.insert(key.to_string(), Instant::now());

        match key {
            "F11" => {
                let next = !self.is_fullscreen;
                let acts = self.set_fullscreen_mode(next);
                (true, acts)
            }
            "CtrlShiftT" => {
                self.toggle_zen_mode();
                (true, Vec::new())
            }
            "CtrlShiftM" => (true, self.toggle_mini_player()),
            "SwitchYouTube" => {
                self.switch_workspace_mode(AppWorkspaceMode::YouTube);
                (true, Vec::new())
            }
            "SwitchMusic" => {
                self.switch_workspace_mode(AppWorkspaceMode::YouTubeMusic);
                (true, Vec::new())
            }
            "MusicPlayPause" => {
                self.execute_player_cmd("musicTogglePlay", &[]);
                (true, Vec::new())
            }
            "MusicNext" => {
                self.execute_player_cmd("musicNext", &[]);
                (true, Vec::new())
            }
            "MusicPrev" => {
                self.execute_player_cmd("musicPrev", &[]);
                (true, Vec::new())
            }
            "Escape" => {
                if had_dom_fs && !self.is_fullscreen {
                    return (true, Vec::new());
                }
                if self.is_fullscreen {
                    let acts = self.set_fullscreen_mode(false);
                    return (true, acts);
                }
                if self.is_zen {
                    self.toggle_zen_mode();
                    return (true, Vec::new());
                }
                (false, Vec::new())
            }
            _ => (false, Vec::new()),
        }
    }

    fn handle_accelerator_with_mods(
        &mut self,
        vkey: u32,
        from_content: bool,
        ctrl: bool,
        shift: bool,
        alt: bool,
        is_repeat: bool,
    ) -> (bool, Vec<PostBorrowAction>) {
        if ctrl && !alt && !shift && vkey == b'K' as u32 {
            if is_repeat {
                return (true, Vec::new());
            }
            if self.is_fullscreen || self.is_zen || self.is_mini {
                return (true, Vec::new());
            }
            unsafe {
                let _ = self
                    .chrome_controller
                    .MoveFocus(COREWEBVIEW2_MOVE_FOCUS_REASON_PROGRAMMATIC);
            }
            self.send_to_chrome(&json!({ "type": "togglePalette" }));
            return (true, Vec::new());
        }
        if !ctrl && !shift && !alt && vkey == 0x7A {
            if is_repeat {
                return (true, Vec::new());
            }
            return (true, self.handle_named_hotkey("F11", false).1);
        }
        if ctrl && shift && !alt && vkey == b'T' as u32 {
            if is_repeat {
                return (true, Vec::new());
            }
            return self.handle_named_hotkey("CtrlShiftT", false);
        }
        if ctrl && shift && !alt && vkey == b'M' as u32 {
            if is_repeat {
                return (true, Vec::new());
            }
            return self.handle_named_hotkey("CtrlShiftM", false);
        }
        if (ctrl && !alt && vkey == b'R' as u32) || (!ctrl && !shift && !alt && vkey == 0x74) {
            if is_repeat {
                return (true, Vec::new());
            }
            unsafe {
                let _ = self.content_webview.Reload();
            }
            return (true, Vec::new());
        }
        if ctrl && !shift && !alt && vkey == b'1' as u32 {
            if is_repeat {
                return (true, Vec::new());
            }
            return self.handle_named_hotkey("SwitchYouTube", false);
        }
        if ctrl && !shift && !alt && vkey == b'2' as u32 {
            if is_repeat {
                return (true, Vec::new());
            }
            return self.handle_named_hotkey("SwitchMusic", false);
        }
        if shift && alt && !ctrl && vkey == b'P' as u32 {
            if is_repeat {
                return (true, Vec::new());
            }
            return self.handle_named_hotkey("MusicPlayPause", false);
        }
        if shift && alt && !ctrl && vkey == 0x27 {
            if is_repeat {
                return (true, Vec::new());
            }
            return self.handle_named_hotkey("MusicNext", false);
        }
        if shift && alt && !ctrl && vkey == 0x25 {
            if is_repeat {
                return (true, Vec::new());
            }
            return self.handle_named_hotkey("MusicPrev", false);
        }
        if alt && !ctrl && !shift && vkey == 0x25 {
            unsafe {
                let _ = self.content_webview.GoBack();
            }
            return (true, Vec::new());
        }
        if alt && !ctrl && !shift && vkey == 0x27 {
            unsafe {
                let _ = self.content_webview.GoForward();
            }
            return (true, Vec::new());
        }
        if vkey == 0x1B && (self.is_fullscreen || self.is_zen) {
            if is_repeat {
                return (true, Vec::new());
            }
            let _ = from_content;
            return self.handle_named_hotkey("Escape", false);
        }
        (false, Vec::new())
    }

    fn set_fullscreen_mode(&mut self, enable: bool) -> Vec<PostBorrowAction> {
        if self.is_fullscreen == enable {
            return Vec::new();
        }
        let mut actions = Vec::new();
        if enable && self.is_mini {
            self.is_mini = false;
            self.is_topmost = false;
            set_always_on_top(self.windows.main_hwnd, false);
            self.execute_player_cmd("setMiniPlayerMode", &[json!(false)]);
            if self.pre_fs_bounds.is_none() {
                self.pre_fs_bounds = self.pre_mini_bounds.take();
            }
        }
        self.is_fullscreen = enable;
        if enable {
            if self.pre_fs_bounds.is_none() {
                self.pre_fs_bounds = read_window_bounds(self.windows.main_hwnd);
            }
            actions.push(PostBorrowAction::EnterFullscreen(self.windows.main_hwnd));
        } else {
            unsafe {
                let js = w!("if (document.fullscreenElement && document.exitFullscreen) { document.exitFullscreen().catch(() => {}); }");
                let _ = self.content_webview.ExecuteScript(PCWSTR(js.as_ptr()), None);
            }
            let bounds = self.pre_fs_bounds.take();
            actions.push(PostBorrowAction::ExitFullscreen {
                hwnd: self.windows.main_hwnd,
                bounds,
            });
        }
        self.apply_frame_meta_and_sync();
        self.push_state_to_chrome();
        actions
    }

    fn toggle_zen_mode(&mut self) {
        self.is_zen = !self.is_zen;
        self.apply_frame_meta_and_sync();
        self.send_to_chrome(&json!({ "type": "setZen", "enabled": self.is_zen }));
        self.send_to_chrome(&json!({ "type": "syncLayout" }));
        self.push_state_to_chrome();
    }

    fn toggle_mini_player(&mut self) -> Vec<PostBorrowAction> {
        let entering = !self.is_mini;
        let mut actions = Vec::new();
        if entering && self.is_fullscreen {
            self.is_fullscreen = false;
            unsafe {
                let js = w!("if (document.fullscreenElement && document.exitFullscreen) { document.exitFullscreen().catch(() => {}); }");
                let _ = self.content_webview.ExecuteScript(PCWSTR(js.as_ptr()), None);
            }
            if self.pre_mini_bounds.is_none() {
                self.pre_mini_bounds = self.pre_fs_bounds.take();
            }
            self.apply_frame_meta_and_sync();
        }
        self.is_mini = entering;
        if self.is_mini {
            if self.pre_mini_bounds.is_none() {
                self.pre_mini_bounds = read_window_bounds(self.windows.main_hwnd);
            }
            let (x, y, w, h) = compute_mini_player_bounds(self.windows.main_hwnd);
            self.is_topmost = true;
            self.execute_player_cmd("setMiniPlayerMode", &[json!(true)]);
            self.send_toast("Mini Player Aktif (Ctrl+Shift+M untuk kembali)");
            actions.push(PostBorrowAction::EnterMini {
                hwnd: self.windows.main_hwnd,
                x,
                y,
                w,
                h,
            });
        } else {
            self.is_topmost = false;
            self.execute_player_cmd("setMiniPlayerMode", &[json!(false)]);
            let bounds = self.pre_mini_bounds.take();
            actions.push(PostBorrowAction::ExitMini {
                hwnd: self.windows.main_hwnd,
                bounds,
            });
        }
        self.push_state_to_chrome();
        actions
    }

    fn switch_workspace_mode(&mut self, mode: AppWorkspaceMode) {
        let mut live_url = self.current_url.clone();
        unsafe {
            let mut pw = PWSTR::null();
            if self.content_webview.Source(&mut pw).is_ok() && !pw.is_null() {
                let s = from_pwstr(pw);
                CoTaskMemFree(Some(pw.0 as *const _));
                if !s.is_empty() {
                    live_url = s;
                }
            }
        }
        if mode_from_url(&live_url) == Some(mode) {
            self.active_mode = mode;
            self.pending_mode_switch = None;
            self.push_state_to_chrome();
            return;
        }
        if let Some((pending, started)) = self.pending_mode_switch {
            if pending == mode && started.elapsed() < Duration::from_millis(1500) {
                return;
            }
        }
        // Do NOT mutate active_mode or wipe music state before navigation commits.
        // If the page's beforeunload prompt is cancelled, active_mode remains on the current host.
        self.pending_mode_switch = Some((mode, Instant::now()));
        let url_w = to_wide(mode.home_url());
        unsafe {
            let _ = self.content_webview.Navigate(PCWSTR(url_w.as_ptr()));
        }
    }

    pub(crate) fn handle_chrome_message(&mut self, raw_json: &str) -> Vec<PostBorrowAction> {
        let Ok(v) = serde_json::from_str::<Value>(raw_json) else {
            return Vec::new();
        };
        let msg_type = v.get("type").and_then(|x| x.as_str()).unwrap_or("");
        match msg_type {
            "start_drag" => return vec![PostBorrowAction::StartDrag(self.windows.main_hwnd)],
            "win_minimize" => {
                let mut to_tray = false;
                if self.settings.minimize_to_tray {
                    if !self.tray_installed {
                        self.tray_installed = install_tray_icon(self.windows.main_hwnd);
                    }
                    to_tray = self.tray_installed;
                }
                return vec![PostBorrowAction::Minimize {
                    hwnd: self.windows.main_hwnd,
                    to_tray,
                }];
            }
            "win_maximize_toggle" => {
                return vec![PostBorrowAction::ToggleMaximize(self.windows.main_hwnd)];
            }
            "win_close" => {
                if self.settings.close_to_tray {
                    if !self.tray_installed {
                        self.tray_installed = install_tray_icon(self.windows.main_hwnd);
                    }
                    if self.tray_installed {
                        return vec![PostBorrowAction::Minimize {
                            hwnd: self.windows.main_hwnd,
                            to_tray: true,
                        }];
                    }
                }
                return self.prepare_shutdown();
            }
            "set_content_rect" | "content_rect" => {
                self.content_rect = ContentRectCss {
                    x: v.get("x").and_then(|x| x.as_f64()).unwrap_or(0.0),
                    y: v.get("y").and_then(|x| x.as_f64()).unwrap_or(0.0),
                    width: v.get("width").and_then(|x| x.as_f64()).unwrap_or(0.0),
                    height: v.get("height").and_then(|x| x.as_f64()).unwrap_or(0.0),
                    visible: v.get("visible").and_then(|x| x.as_bool()).unwrap_or(true),
                };
                self.reposition_content_view();
            }
            "chrome_ready" => {
                self.reposition_content_view();
            }
            "nav_back" => unsafe {
                let _ = self.content_webview.GoBack();
            },
            "nav_forward" => unsafe {
                let _ = self.content_webview.GoForward();
            },
            "nav_reload" => unsafe {
                let _ = self.content_webview.Reload();
            },
            "nav_home" => {
                let home = self.active_mode.home_url().to_string();
                let w = to_wide(&home);
                unsafe {
                    let _ = self.content_webview.Navigate(PCWSTR(w.as_ptr()));
                }
            }
            "switch_mode" => {
                let m = match v.get("mode").and_then(|x| x.as_str()).unwrap_or("youTube") {
                    "youTubeMusic" => AppWorkspaceMode::YouTubeMusic,
                    _ => AppWorkspaceMode::YouTube,
                };
                self.switch_workspace_mode(m);
            }
            "navigate_url" | "navigate" => {
                let q = v
                    .get("urlOrQuery")
                    .or_else(|| v.get("query"))
                    .and_then(|x| x.as_str())
                    .unwrap_or("")
                    .trim();
                if !q.is_empty() {
                    let target = build_navigation_target(q, self.active_mode);
                    let w = to_wide(&target);
                    unsafe {
                        let _ = self.content_webview.Navigate(PCWSTR(w.as_ptr()));
                    }
                }
            }
            "update_settings" => {
                if let Some(patch) = v.get("patch") {
                    let prev_codec = self.settings.effective_codec_mode_string().to_string();
                    let prev_adblock = self.settings.adblock_enabled;
                    let prev_ubol = self.settings.ublock_origin_enabled;
                    apply_settings_patch(&mut self.settings, patch);
                    if self.settings.adblock_enabled != prev_adblock {
                        self.toggle_extension_flag(false, self.settings.adblock_enabled);
                    }
                    if self.settings.ublock_origin_enabled != prev_ubol {
                        self.toggle_extension_flag(true, self.settings.ublock_origin_enabled);
                    }
                    self.apply_all_live_to_content(&prev_codec);
                }
            }
            "reset_settings" => {
                let prev_codec = self.settings.effective_codec_mode_string().to_string();
                let prev_adblock = self.settings.adblock_enabled;
                let prev_ubol = self.settings.ublock_origin_enabled;
                let saved_window = self.settings.window.clone();
                self.settings = AppSettings::default();
                self.settings.window = saved_window;
                if self.settings.adblock_enabled != prev_adblock {
                    self.toggle_extension_flag(false, self.settings.adblock_enabled);
                }
                if self.settings.ublock_origin_enabled != prev_ubol {
                    self.toggle_extension_flag(true, self.settings.ublock_origin_enabled);
                }
                self.apply_all_live_to_content(&prev_codec);
                let _ = self.settings.save(&self.data_dir);
                self.send_toast("Pengaturan dikembalikan ke bawaan");
            }
            "apply_video_filter_preset" => {
                let id = v.get("presetId").and_then(|x| x.as_str()).unwrap_or("normal");
                self.settings.video_filters = apply_video_filter_preset(id);
                let payload = build_video_filters_payload(&self.settings);
                self.execute_content_updater("__YOUDECK_APPLY_VIDEO_FILTERS__", &payload);
                self.refresh_doc_start_script(false);
                schedule_debounce_save(self.windows.main_hwnd);
                self.push_settings_updated_to_chrome();
            }
            "apply_eq_preset" => {
                let id = v.get("presetId").and_then(|x| x.as_str()).unwrap_or("flat");
                self.settings.audio_eq.active_preset = id.to_string();
                self.settings.audio_eq.bands_db = apply_eq_preset(id);
                self.settings.audio_eq.enabled = true;
                let payload = build_audio_eq_payload(&self.settings);
                self.execute_content_updater("__YOUDECK_APPLY_AUDIO_EQ__", &payload);
                self.refresh_doc_start_script(false);
                schedule_debounce_save(self.windows.main_hwnd);
                self.push_settings_updated_to_chrome();
                self.push_state_to_chrome();
            }
            "apply_layout_preset" => {
                let id = v.get("presetId").and_then(|x| x.as_str()).unwrap_or("windows-rail");
                apply_layout_preset(&mut self.settings.appearance, id);
                let prev_codec = self.settings.effective_codec_mode_string().to_string();
                self.apply_all_live_to_content(&prev_codec);
            }
            "toggle_adblock" => {
                let en = v
                    .get("enabled")
                    .and_then(|x| x.as_bool())
                    .unwrap_or(!self.settings.adblock_enabled);
                let prev = self.settings.effective_codec_mode_string().to_string();
                self.settings.adblock_enabled = en;
                self.toggle_extension_flag(false, en);
                self.apply_all_live_to_content(&prev);
            }
            "toggle_ublock_extension" => {
                let en = v
                    .get("enabled")
                    .and_then(|x| x.as_bool())
                    .unwrap_or(!self.settings.ublock_origin_enabled);
                let prev = self.settings.effective_codec_mode_string().to_string();
                self.settings.ublock_origin_enabled = en;
                self.toggle_extension_flag(true, en);
                self.apply_all_live_to_content(&prev);
            }
            "open_ublock_dashboard" => {
                if !self.settings.ublock_origin_enabled {
                    self.send_toast("Aktifkan uBlock Origin Lite terlebih dahulu");
                } else if let Some(ext_id) = &self.ubol_ext_id {
                    let url = format!("chrome-extension://{ext_id}/dashboard.html");
                    let pal_light = resolve_palette(&self.settings.appearance).is_light;
                    if let Ok(pop) = create_popup_window(
                        self.windows.main_hwnd,
                        "uBlock Origin Lite — Dashboard",
                        960,
                        700,
                        pal_light,
                    ) {
                        let pop_val = pop.0 as usize;
                        let url_clone = url.clone();
                        let h = CreateCoreWebView2ControllerCompletedHandler::create(Box::new(
                            move |res, ctrl_opt| {
                                let mut ok = false;
                                if res.is_ok() {
                                    if let Some(pctrl) = ctrl_opt {
                                        if let Ok(pwv) = unsafe { pctrl.CoreWebView2() } {
                                            let close_h = WindowCloseRequestedEventHandler::create(
                                                Box::new(move |_, _| {
                                                    unsafe {
                                                        let _ =
                                                            DestroyWindow(HWND(pop_val as *mut _));
                                                    }
                                                    Ok(())
                                                }),
                                            );
                                            let url_w = to_wide(&url_clone);
                                            unsafe {
                                                let _ = pwv.add_WindowCloseRequested(&close_h, &mut 0);
                                                let _ = pwv.Navigate(PCWSTR(url_w.as_ptr()));
                                            }
                                            attach_popup_controller(HWND(pop_val as *mut _), pctrl);
                                            ok = true;
                                        }
                                    }
                                }
                                if !ok {
                                    unsafe {
                                        let _ = DestroyWindow(HWND(pop_val as *mut _));
                                    }
                                }
                                Ok(())
                            },
                        ));
                        unsafe {
                            let _ = self.env.CreateCoreWebView2Controller(pop, &h);
                        }
                    }
                } else {
                    self.send_toast("uBlock Origin Lite belum siap");
                }
            }
            "focus_content" => unsafe {
                let _ = self
                    .content_controller
                    .MoveFocus(COREWEBVIEW2_MOVE_FOCUS_REASON_PROGRAMMATIC);
            },
            "seek_video" => {
                if let Some(sec) = v.get("seconds").and_then(|x| x.as_f64()) {
                    if sec.is_finite() && sec >= 0.0 {
                        let js = format!(
                            "(() => {{ const v = document.querySelector('video'); if (v && isFinite(v.duration)) {{ v.currentTime = Math.min(Math.max(0, {sec}), v.duration); }} }})()"
                        );
                        let w = to_wide(&js);
                        unsafe {
                            let _ = self.content_webview.ExecuteScript(PCWSTR(w.as_ptr()), None);
                        }
                    }
                }
            }
            "player_cmd" => {
                let fn_name = v.get("fnName").and_then(|x| x.as_str()).unwrap_or("");
                let args: Vec<Value> = v
                    .get("args")
                    .and_then(|x| x.as_array())
                    .cloned()
                    .unwrap_or_default();
                if fn_name == "setAbLoopPoint" {
                    let which = args
                        .first()
                        .and_then(|x| x.as_str())
                        .unwrap_or("a")
                        .to_string();
                    let explicit = args.get(1).and_then(|x| x.as_f64());
                    if let Some(val) = explicit {
                        push_bg_result(
                            self.windows.main_hwnd,
                            BgResult::AbLoopPoint(which, Some(val)),
                        );
                    } else {
                        let hwnd_val = self.windows.main_hwnd.0 as usize;
                        let h = ExecuteScriptCompletedHandler::create(Box::new(move |_, raw| {
                            let ct = serde_json::from_str::<Value>(&raw)
                                .ok()
                                .and_then(|val| {
                                    let has_vid = val
                                        .get("hasVideo")
                                        .and_then(|b| b.as_bool())
                                        .unwrap_or(false);
                                    if !has_vid {
                                        return None;
                                    }
                                    val.get("currentTime").and_then(|t| t.as_f64())
                                });
                            push_bg_result(
                                HWND(hwnd_val as *mut _),
                                BgResult::AbLoopPoint(which.clone(), ct),
                            );
                            Ok(())
                        }));
                        let js = w!("(() => { const v = document.querySelector('video'); const hasVideo = Boolean(v && v.readyState >= 1 && isFinite(v.duration) && v.duration > 0); return { hasVideo, currentTime: hasVideo ? v.currentTime : null }; })()");
                        unsafe {
                            let _ = self.content_webview.ExecuteScript(PCWSTR(js.as_ptr()), &h);
                        }
                    }
                } else if fn_name == "clearAbLoop" {
                    self.ab_loop_a = None;
                    self.ab_loop_b = None;
                    self.execute_player_cmd("clearAbLoop", &[]);
                    self.push_state_to_chrome();
                } else if !fn_name.is_empty() {
                    self.execute_player_cmd(fn_name, &args);
                }
            }
            "copy_url_with_timestamp" => {
                let hwnd_val = self.windows.main_hwnd.0 as usize;
                let h = ExecuteScriptCompletedHandler::create(Box::new(move |_, s| {
                    let parsed = serde_json::from_str::<Value>(&s)
                        .ok()
                        .and_then(|val| val.as_str().map(|x| x.to_string()));
                    push_bg_result(HWND(hwnd_val as *mut _), BgResult::CopyTimestampUrl(parsed));
                    Ok(())
                }));
                let js = w!("window.__YOUDECK_CMD__?.getCurrentUrlWithTimestamp?.() ?? location.href");
                unsafe {
                    let _ = self.content_webview.ExecuteScript(PCWSTR(js.as_ptr()), &h);
                }
            }
            "capture_screenshot" => {
                let hwnd_val = self.windows.main_hwnd.0 as usize;
                let h = ExecuteScriptCompletedHandler::create(Box::new(move |_, s| {
                    let data_url = serde_json::from_str::<Value>(&s)
                        .ok()
                        .and_then(|val| val.get("dataUrl").and_then(|d| d.as_str()).map(|x| x.to_string()));
                    push_bg_result(HWND(hwnd_val as *mut _), BgResult::SaveFrameScreenshot(data_url));
                    Ok(())
                }));
                let js = w!("window.__YOUDECK_CMD__?.captureFramePng?.() ?? null");
                unsafe {
                    let _ = self.content_webview.ExecuteScript(PCWSTR(js.as_ptr()), &h);
                }
            }
            "trim_ram_now" => self.perform_ram_trim(true),
            "clear_cache" => {
                if let Ok(wv13) = self.content_webview.cast::<ICoreWebView2_13>() {
                    if let Ok(prof) = unsafe { wv13.Profile() } {
                        if let Ok(prof2) = prof.cast::<ICoreWebView2Profile2>() {
                            unsafe {
                                let _ = prof2.ClearBrowsingData(
                                    COREWEBVIEW2_BROWSING_DATA_KINDS_DISK_CACHE
                                        | COREWEBVIEW2_BROWSING_DATA_KINDS_CACHE_STORAGE,
                                    None,
                                );
                            }
                        }
                    }
                }
                self.send_toast("Cache browser dibersihkan (akun tetap login)");
            }
            "logout_clear_session" => {
                let hwnd_val = self.windows.main_hwnd.0 as usize;
                let mut scheduled = false;
                if let Ok(wv13) = self.content_webview.cast::<ICoreWebView2_13>() {
                    if let Ok(prof) = unsafe { wv13.Profile() } {
                        if let Ok(prof2) = prof.cast::<ICoreWebView2Profile2>() {
                            let done_h = ClearBrowsingDataCompletedHandler::create(Box::new(
                                move |_| {
                                    push_bg_result(HWND(hwnd_val as *mut _), BgResult::LogoutDone);
                                    Ok(())
                                },
                            ));
                            unsafe {
                                if prof2
                                    .ClearBrowsingData(
                                        COREWEBVIEW2_BROWSING_DATA_KINDS_COOKIES
                                            | COREWEBVIEW2_BROWSING_DATA_KINDS_ALL_DOM_STORAGE
                                            | COREWEBVIEW2_BROWSING_DATA_KINDS_DISK_CACHE
                                            | COREWEBVIEW2_BROWSING_DATA_KINDS_CACHE_STORAGE,
                                        &done_h,
                                    )
                                    .is_ok()
                                {
                                    scheduled = true;
                                }
                            }
                        }
                    }
                }
                if !scheduled {
                    let url_w = to_wide("https://www.youtube.com/");
                    unsafe {
                        let _ = self.content_webview.Navigate(PCWSTR(url_w.as_ptr()));
                    }
                    self.send_toast("Sesi akun & cookie dibersihkan");
                }
            }
            "toggle_mini_player" => return self.toggle_mini_player(),
            "toggle_zen" => self.toggle_zen_mode(),
            "toggle_fullscreen" => {
                let next = !self.is_fullscreen;
                return self.set_fullscreen_mode(next);
            }
            "toggle_always_on_top" => {
                self.is_topmost = !self.is_topmost;
                set_always_on_top(self.windows.main_hwnd, self.is_topmost);
                self.push_state_to_chrome();
            }
            "set_sleep_timer" => {
                let mins = v.get("minutes").and_then(|x| x.as_u64()).unwrap_or(0);
                let end_video = v.get("onVideoEnd").and_then(|x| x.as_bool()).unwrap_or(false);
                if end_video {
                    self.sleep_on_video_end = true;
                    self.sleep_end_at = None;
                    self.send_toast("Sleep Timer: berhenti saat video selesai");
                } else if mins == 0 {
                    self.sleep_on_video_end = false;
                    self.sleep_end_at = None;
                    self.send_toast("Sleep Timer dibatalkan");
                } else {
                    self.sleep_on_video_end = false;
                    self.sleep_end_at = Some(Instant::now() + Duration::from_secs(mins * 60));
                    self.send_toast(&format!("Sleep Timer disetel: {mins} menit"));
                }
                self.push_state_to_chrome();
            }
            "bookmark_add_current" => {
                let hwnd_val = self.windows.main_hwnd.0 as usize;
                let h = ExecuteScriptCompletedHandler::create(Box::new(move |_, raw| {
                    let info = serde_json::from_str::<Value>(&raw).unwrap_or(Value::Null);
                    push_bg_result(HWND(hwnd_val as *mut _), BgResult::AddBookmarkInfo(info));
                    Ok(())
                }));
                let js = w!("window.__YOUDECK_CMD__?.getVideoInfo?.() ?? null");
                unsafe {
                    let _ = self.content_webview.ExecuteScript(PCWSTR(js.as_ptr()), &h);
                }
            }
            "bookmark_open" => {
                let id = v.get("id").and_then(|x| x.as_str()).unwrap_or("");
                if let Some(bm) = self.bookmarks.iter().find(|b| b.id == id) {
                    let url = if !bm.video_id.is_empty() {
                        let host = if bm.note.contains("music.youtube.com") {
                            "music.youtube.com"
                        } else {
                            "www.youtube.com"
                        };
                        format!(
                            "https://{host}/watch?v={}&t={}s",
                            bm.video_id, bm.timestamp_seconds
                        )
                    } else {
                        bm.note.clone()
                    };
                    if !url.is_empty() {
                        let w = to_wide(&url);
                        unsafe {
                            let _ = self.content_webview.Navigate(PCWSTR(w.as_ptr()));
                        }
                    }
                }
            }
            "bookmark_delete" => {
                let id = v.get("id").and_then(|x| x.as_str()).unwrap_or("");
                self.bookmarks.retain(|b| b.id != id);
                let _ = save_bookmarks(&self.data_dir, &self.bookmarks);
                self.push_bookmarks_updated_to_chrome();
            }
            "fetch_lyrics" => {
                let ms_title = self
                    .current_music_state
                    .get("title")
                    .and_then(|x| x.as_str())
                    .unwrap_or("")
                    .trim();
                let ms_artist = self
                    .current_music_state
                    .get("artist")
                    .and_then(|x| x.as_str())
                    .unwrap_or("")
                    .trim();
                let title = v
                    .get("title")
                    .and_then(|x| x.as_str())
                    .map(|s| s.trim())
                    .filter(|s| !s.is_empty())
                    .or_else(|| (!ms_title.is_empty()).then_some(ms_title))
                    .unwrap_or(&self.page_title)
                    .to_string();
                let artist = v
                    .get("artist")
                    .and_then(|x| x.as_str())
                    .map(|s| s.trim())
                    .filter(|s| !s.is_empty())
                    .unwrap_or(ms_artist)
                    .to_string();
                self.spawn_lyrics_fetch(title, artist);
            }
            "open_data_folder" => open_shell_target(&self.data_dir.to_string_lossy()),
            "open_extensions_folder" => {
                let ext_dir = self.data_dir.join("Extensions");
                let _ = std::fs::create_dir_all(&ext_dir);
                open_shell_target(&ext_dir.to_string_lossy());
            }
            "check_updates" => {
                let hwnd_val = self.windows.main_hwnd.0 as usize;
                std::thread::spawn(move || {
                    let res = check_latest_release();
                    push_bg_result(HWND(hwnd_val as *mut _), BgResult::UpdateCheck(res));
                });
            }
            "open_external" => {
                if let Some(url) = v.get("url").and_then(|x| x.as_str()) {
                    open_shell_target(url);
                }
            }
            _ => {}
        }
        Vec::new()
    }
}

pub(crate) fn mode_from_url(url: &str) -> Option<AppWorkspaceMode> {
    let trimmed = url.trim();
    let rest = trimmed
        .strip_prefix("https://")
        .or_else(|| trimmed.strip_prefix("http://"))?;
    let authority = rest.split(['/', '?', '#']).next().unwrap_or("");
    let host = authority
        .split('@')
        .next_back()
        .unwrap_or(authority)
        .split(':')
        .next()
        .unwrap_or("")
        .to_ascii_lowercase();
    if host == "music.youtube.com" {
        Some(AppWorkspaceMode::YouTubeMusic)
    } else if host == "youtube.com"
        || host == "www.youtube.com"
        || host == "m.youtube.com"
        || host == "youtu.be"
    {
        Some(AppWorkspaceMode::YouTube)
    } else {
        None
    }
}

fn is_known_accelerator(vkey: u32, _from_content: bool, ctrl: bool, shift: bool, alt: bool) -> bool {
    (ctrl && !alt && !shift && matches!(vkey, 0x4B | 0x31 | 0x32))
        || (ctrl && !alt && vkey == 0x52)
        || (!ctrl && !shift && !alt && matches!(vkey, 0x7A | 0x74))
        || (ctrl && shift && !alt && matches!(vkey, 0x54 | 0x4D))
        || (shift && alt && !ctrl && matches!(vkey, 0x50 | 0x25 | 0x27))
        || (alt && !ctrl && !shift && matches!(vkey, 0x25 | 0x27))
        || vkey == 0x1B
}

fn looks_like_url_host(token: &str) -> bool {
    if token.contains(' ') {
        return false;
    }
    let host_part = token.split('/').next().unwrap_or(token);
    let host_no_port = host_part.split(':').next().unwrap_or(host_part);
    if host_no_port.eq_ignore_ascii_case("localhost") {
        return true;
    }
    if !host_no_port.contains('.') || host_no_port.starts_with('.') || host_no_port.ends_with('.') {
        return false;
    }
    let tld = host_no_port.rsplit('.').next().unwrap_or("");
    const KNOWN_TLDS: &[&str] = &[
        "com", "net", "org", "io", "tv", "be", "co", "id", "gg", "me", "app", "dev", "edu", "gov",
        "uk", "jp", "kr", "de", "fr", "au", "ca", "in", "info", "xyz", "live", "fm", "music",
    ];
    let has_path = token.contains('/');
    let valid_chars = host_no_port
        .bytes()
        .all(|b| b.is_ascii_alphanumeric() || b == b'-' || b == b'.');
    valid_chars && (has_path || KNOWN_TLDS.iter().any(|k| k.eq_ignore_ascii_case(tld)))
}

pub(crate) fn build_navigation_target(raw: &str, mode: AppWorkspaceMode) -> String {
    let t = raw.trim();
    if t.starts_with("http://") || t.starts_with("https://") {
        return t.to_string();
    }
    if looks_like_url_host(t) {
        return format!("https://{t}");
    }
    let encoded: String = t
        .bytes()
        .flat_map(|b| match b {
            b'A'..=b'Z' | b'a'..=b'z' | b'0'..=b'9' | b'-' | b'_' | b'.' | b'~' => {
                vec![b as char]
            }
            b' ' => vec!['+'],
            _ => format!("%{b:02X}").chars().collect(),
        })
        .collect();
    match mode {
        AppWorkspaceMode::YouTube => format!("https://www.youtube.com/results?search_query={encoded}"),
        AppWorkspaceMode::YouTubeMusic => format!("https://music.youtube.com/search?q={encoded}"),
    }
}

fn apply_settings_patch(s: &mut AppSettings, patch: &Value) {
    let Some(obj) = patch.as_object() else {
        return;
    };
    if let Some(v) = obj.get("adblockEnabled").and_then(|x| x.as_bool()) {
        s.adblock_enabled = v;
    }
    if let Some(v) = obj.get("ublockOriginEnabled").and_then(|x| x.as_bool()) {
        s.ublock_origin_enabled = v;
    }
    if let Some(v) = obj.get("antiLagEnabled").and_then(|x| x.as_bool()) {
        s.anti_lag_enabled = v;
    }
    if let Some(v) = obj.get("codecMode").and_then(|x| x.as_str()) {
        s.codec_mode = match v {
            "best" | "bestAuto" => VideoCodecMode::BestAuto,
            "h264" | "liteH264" => VideoCodecMode::LiteH264,
            _ => VideoCodecMode::BalancedVp9,
        };
    }
    if let Some(v) = obj.get("disableVisualBloat").and_then(|x| x.as_bool()) {
        s.disable_visual_bloat = v;
    }
    if let Some(v) = obj.get("preferredQuality").and_then(|x| x.as_str()) {
        s.preferred_quality = crate::settings::normalize_preferred_quality(v);
    }
    if let Some(v) = obj.get("volumeBoostPercent").and_then(|x| x.as_i64()) {
        s.volume_boost_percent = v as i32;
    }
    if let Some(v) = obj.get("defaultPlaybackSpeed").and_then(|x| x.as_f64()) {
        s.default_playback_speed = v;
    }
    if let Some(v) = obj.get("autoTheaterMode").and_then(|x| x.as_bool()) {
        s.auto_theater_mode = v;
    }
    if let Some(v) = obj
        .get("hideYoutubeMiniGuide")
        .or_else(|| obj.get("hideYouTubeMiniGuide"))
        .and_then(|x| x.as_bool())
    {
        s.hide_youtube_mini_guide = v;
    }
    if let Some(v) = obj.get("minimizeToTray").and_then(|x| x.as_bool()) {
        s.minimize_to_tray = v;
    }
    if let Some(v) = obj.get("closeToTray").and_then(|x| x.as_bool()) {
        s.close_to_tray = v;
    }

    if let Some(vf) = obj.get("videoFilters").and_then(|x| x.as_object()) {
        let mut slider_changed = false;
        if let Some(v) = vf.get("enabled").and_then(|x| x.as_bool()) {
            s.video_filters.enabled = v;
        }
        if let Some(v) = vf.get("activePreset").and_then(|x| x.as_str()) {
            s.video_filters.active_preset = v.to_string();
        }
        if let Some(v) = vf.get("sharpen").and_then(|x| x.as_i64()) {
            s.video_filters.sharpen = v as i32;
            slider_changed = true;
        }
        if let Some(v) = vf.get("brightness").and_then(|x| x.as_i64()) {
            s.video_filters.brightness = v as i32;
            slider_changed = true;
        }
        if let Some(v) = vf.get("contrast").and_then(|x| x.as_i64()) {
            s.video_filters.contrast = v as i32;
            slider_changed = true;
        }
        if let Some(v) = vf.get("saturation").and_then(|x| x.as_i64()) {
            s.video_filters.saturation = v as i32;
            slider_changed = true;
        }
        if let Some(v) = vf.get("gamma").and_then(|x| x.as_i64()) {
            s.video_filters.gamma = v as i32;
            slider_changed = true;
        }
        if let Some(v) = vf.get("warmth").and_then(|x| x.as_i64()) {
            s.video_filters.warmth = v as i32;
            slider_changed = true;
        }
        if let Some(v) = vf.get("hue").and_then(|x| x.as_i64()) {
            s.video_filters.hue = v as i32;
            slider_changed = true;
        }
        if let Some(v) = vf.get("grayscale").and_then(|x| x.as_i64()) {
            s.video_filters.grayscale = v as i32;
            slider_changed = true;
        }
        if slider_changed && !vf.contains_key("activePreset") {
            s.video_filters.active_preset = "custom".to_string();
        }
    }

    if let Some(cf) = obj.get("contentFilters").and_then(|x| x.as_object()) {
        if let Some(v) = cf.get("hideShorts").and_then(|x| x.as_bool()) {
            s.content_filters.hide_shorts = v;
        }
        if let Some(v) = cf.get("hideEndscreenCards").and_then(|x| x.as_bool()) {
            s.content_filters.hide_endscreen_cards = v;
        }
        if let Some(v) = cf.get("hideMixes").and_then(|x| x.as_bool()) {
            s.content_filters.hide_mixes = v;
        }
        if let Some(v) = cf.get("hideMerchAndJoin").and_then(|x| x.as_bool()) {
            s.content_filters.hide_merch_and_join = v;
        }
        if let Some(v) = cf.get("hideComments").and_then(|x| x.as_bool()) {
            s.content_filters.hide_comments = v;
        }
        if let Some(v) = cf.get("hideLiveChat").and_then(|x| x.as_bool()) {
            s.content_filters.hide_live_chat = v;
        }
        if let Some(v) = cf.get("focusMode").and_then(|x| x.as_bool()) {
            s.content_filters.focus_mode = v;
        }
        if let Some(v) = cf
            .get("returnYoutubeDislike")
            .or_else(|| cf.get("returnYouTubeDislike"))
            .and_then(|x| x.as_bool())
        {
            s.content_filters.return_youtube_dislike = v;
        }
        if let Some(arr) = cf.get("blockedTerms").and_then(|x| x.as_array()) {
            s.content_filters.blocked_terms = arr
                .iter()
                .filter_map(|t| t.as_str().map(|x| x.trim().to_string()))
                .filter(|t| !t.is_empty())
                .collect();
        }
        if let Some(v) = cf.get("customCss").and_then(|x| x.as_str()) {
            s.content_filters.custom_css = v.to_string();
        }
    }

    if let Some(sb) = obj.get("sponsorBlock").and_then(|x| x.as_object()) {
        if let Some(v) = sb.get("enabled").and_then(|x| x.as_bool()) {
            s.sponsor_block.enabled = v;
        }
        if let Some(v) = sb.get("sponsor").and_then(|x| x.as_bool()) {
            s.sponsor_block.sponsor = v;
        }
        if let Some(v) = sb.get("selfPromo").and_then(|x| x.as_bool()) {
            s.sponsor_block.self_promo = v;
        }
        if let Some(v) = sb.get("interaction").and_then(|x| x.as_bool()) {
            s.sponsor_block.interaction = v;
        }
        if let Some(v) = sb.get("intro").and_then(|x| x.as_bool()) {
            s.sponsor_block.intro = v;
        }
        if let Some(v) = sb.get("outro").and_then(|x| x.as_bool()) {
            s.sponsor_block.outro = v;
        }
        if let Some(v) = sb.get("musicOfftopic").and_then(|x| x.as_bool()) {
            s.sponsor_block.music_offtopic = v;
        }
    }

    if let Some(perf) = obj.get("performance").and_then(|x| x.as_object()) {
        if let Some(v) = perf.get("liveChatMode").and_then(|x| x.as_str()) {
            s.performance.live_chat_mode = match v {
                "normal" => LiveChatMode::Normal,
                "ultraLite" => LiveChatMode::UltraLite,
                "disabledUnload" | "hide" => LiveChatMode::DisabledUnload,
                _ => LiveChatMode::Reduced,
            };
        }
        if let Some(v) = perf.get("liveChatMaxMessages").and_then(|x| x.as_i64()) {
            s.performance.live_chat_max_messages = v as i32;
        }
        if let Some(v) = perf.get("disableLiveChatReactions").and_then(|x| x.as_bool()) {
            s.performance.disable_live_chat_reactions = v;
        }
        if let Some(v) = perf.get("hideLiveChatAvatarsAndBadges").and_then(|x| x.as_bool()) {
            s.performance.hide_live_chat_avatars_and_badges = v;
        }
        if let Some(v) = perf.get("hideLiveChatTicker").and_then(|x| x.as_bool()) {
            s.performance.hide_live_chat_ticker = v;
        }
        if let Some(v) = perf.get("capVideo30fps").and_then(|x| x.as_bool()) {
            s.performance.cap_video_30fps = v;
        }
        if let Some(v) = perf.get("autoBypassVideoFiltersOnLive").and_then(|x| x.as_bool()) {
            s.performance.auto_bypass_video_filters_on_live = v;
        }
        if let Some(v) = perf.get("reduceGpuCompositing").and_then(|x| x.as_bool()) {
            s.performance.reduce_gpu_compositing = v;
        }
        if let Some(v) = perf.get("disableThumbnailAnimations").and_then(|x| x.as_bool()) {
            s.performance.disable_thumbnail_animations = v;
        }
        if let Some(v) = perf.get("autoTrimRamIntervalMinutes").and_then(|x| x.as_i64()) {
            s.performance.auto_trim_ram_interval_minutes = v as i32;
        }
        if let Some(v) = perf.get("youtubeAudioOnlyMode").and_then(|x| x.as_bool()) {
            s.performance.youtube_audio_only_mode = v;
        }
        if let Some(v) = perf.get("ultraEcoMode").and_then(|x| x.as_bool()) {
            s.performance.ultra_eco_mode = v;
        }
    }

    if let Some(eq) = obj.get("audioEq").and_then(|x| x.as_object()) {
        if let Some(v) = eq.get("enabled").and_then(|x| x.as_bool()) {
            s.audio_eq.enabled = v;
        }
        if let Some(v) = eq.get("activePreset").and_then(|x| x.as_str()) {
            s.audio_eq.active_preset = v.to_string();
        }
        if let Some(v) = eq.get("compressorEnabled").and_then(|x| x.as_bool()) {
            s.audio_eq.compressor_enabled = v;
        }
        if let Some(arr) = eq.get("bandsDb").and_then(|x| x.as_array()) {
            for (i, val) in arr.iter().take(10).enumerate() {
                if let Some(db) = val.as_i64() {
                    s.audio_eq.bands_db[i] = db as i32;
                }
            }
        }
    }

    if let Some(mu) = obj.get("music").and_then(|x| x.as_object()) {
        if let Some(v) = mu.get("startupMode").and_then(|x| x.as_str()) {
            s.music.startup_mode = match v {
                "youTubeMusic" | "music" => AppWorkspaceMode::YouTubeMusic,
                _ => AppWorkspaceMode::YouTube,
            };
        }
        if let Some(v) = mu.get("preferredVideoQuality").and_then(|x| x.as_str()) {
            s.music.preferred_video_quality = crate::settings::normalize_preferred_quality(v);
        }
        if let Some(v) = mu.get("showMusicDockBar").and_then(|x| x.as_bool()) {
            s.music.show_music_dock_bar = v;
        }
        if let Some(v) = mu.get("autoConfirmStillListening").and_then(|x| x.as_bool()) {
            s.music.auto_confirm_still_listening = v;
        }
        if let Some(v) = mu.get("audioOnlyMode").and_then(|x| x.as_bool()) {
            s.music.audio_only_mode = v;
        }
        if let Some(v) = mu.get("ambientCoverGlow").and_then(|x| x.as_bool()) {
            s.music.ambient_cover_glow = v;
        }
        if let Some(v) = mu.get("skipDislikedTracks").and_then(|x| x.as_bool()) {
            s.music.skip_disliked_tracks = v;
        }
        if let Some(v) = mu.get("enhancedLyricsStyle").and_then(|x| x.as_bool()) {
            s.music.enhanced_lyrics_style = v;
        }
        if let Some(v) = mu.get("syncedLyricsEnabled").and_then(|x| x.as_bool()) {
            s.music.synced_lyrics_enabled = v;
        }
    }

    if let Some(ap) = obj.get("appearance").and_then(|x| x.as_object()) {
        if let Some(v) = ap.get("themePresetId").and_then(|x| x.as_str()) {
            let preset = crate::settings::get_theme_preset(v);
            s.appearance.theme_preset_id = preset.id.to_string();
            if !ap.contains_key("accentColorHex") {
                s.appearance.accent_color_hex = preset.accent_hex.to_string();
            }
            if !ap.contains_key("chromeColorHex") {
                s.appearance.chrome_color_hex = preset.chrome_hex.to_string();
            }
            if !ap.contains_key("canvasColorHex") {
                s.appearance.canvas_color_hex = preset.canvas_hex.to_string();
            }
            if !ap.contains_key("textColorHex") {
                s.appearance.text_color_hex = preset.text_hex.to_string();
            }
        }
        if let Some(v) = ap.get("useCustomColors").and_then(|x| x.as_bool()) {
            s.appearance.use_custom_colors = v;
        }
        if let Some(v) = ap.get("accentColorHex").and_then(|x| x.as_str()) {
            s.appearance.accent_color_hex = v.to_string();
        }
        if let Some(v) = ap.get("chromeColorHex").and_then(|x| x.as_str()) {
            s.appearance.chrome_color_hex = v.to_string();
        }
        if let Some(v) = ap.get("canvasColorHex").and_then(|x| x.as_str()) {
            s.appearance.canvas_color_hex = v.to_string();
        }
        if let Some(v) = ap.get("textColorHex").and_then(|x| x.as_str()) {
            s.appearance.text_color_hex = v.to_string();
        }
        if let Some(v) = ap.get("syncPageColors").and_then(|x| x.as_bool()) {
            s.appearance.sync_page_colors = v;
        }
        if let Some(v) = ap.get("glassStyle").and_then(|x| x.as_str()) {
            s.appearance.glass_style = match v {
                "liquidLight" | "light" => GlassSurfaceStyle::LiquidLight,
                "off" => GlassSurfaceStyle::Off,
                _ => GlassSurfaceStyle::LiquidStandard,
            };
        }
        if let Some(v) = ap.get("windowControls").and_then(|x| x.as_str()) {
            s.appearance.window_controls = match v {
                "windows" => WindowControlStyle::Windows,
                _ => WindowControlStyle::MacOs,
            };
        }
        if let Some(v) = ap.get("titleBarPosition").and_then(|x| x.as_str()) {
            s.appearance.title_bar_position = match v {
                "bottom" => TitleBarPosition::Bottom,
                _ => TitleBarPosition::Top,
            };
        }
        if let Some(v) = ap.get("dockStyle").and_then(|x| x.as_str()) {
            s.appearance.dock_style = match v {
                "classicEdgeRail" => DockVisualStyle::ClassicEdgeRail,
                _ => DockVisualStyle::MacFloatingPill,
            };
        }
        if let Some(v) = ap.get("dockCompact").and_then(|x| x.as_bool()) {
            s.appearance.dock_compact = v;
        }
        if let Some(v) = ap.get("uiFontFamily").and_then(|x| x.as_str()) {
            s.appearance.ui_font_family = v.to_string();
        }
        if let Some(v) = ap.get("uiFontScalePercent").and_then(|x| x.as_i64()) {
            s.appearance.ui_font_scale_percent = v as i32;
        }
        if let Some(v) = ap.get("pageFontFamily").and_then(|x| x.as_str()) {
            s.appearance.page_font_family = v.to_string();
        }
        if let Some(v) = ap.get("pageFontScalePercent").and_then(|x| x.as_i64()) {
            s.appearance.page_font_scale_percent = v as i32;
        }
        if let Some(v) = ap.get("railPosition").and_then(|x| x.as_str()) {
            s.appearance.rail_position = match v {
                "left" => RailPosition::Left,
                "right" => RailPosition::Right,
                "top" => RailPosition::Top,
                "hidden" => RailPosition::Hidden,
                _ => RailPosition::Bottom,
            };
        }
        if let Some(v) = ap.get("railExpanded").and_then(|x| x.as_bool()) {
            s.appearance.rail_expanded = v;
        }
        if let Some(v) = ap.get("drawerSide").and_then(|x| x.as_str()) {
            s.appearance.drawer_side = match v {
                "left" => DrawerDockSide::Left,
                _ => DrawerDockSide::Right,
            };
        }
        if let Some(v) = ap.get("drawerWidth").and_then(|x| x.as_i64()) {
            s.appearance.drawer_width = v as i32;
        }
        if let Some(v) = ap.get("titleBarDensity").and_then(|x| x.as_str()) {
            s.appearance.title_bar_density = match v {
                "slim" => TitleBarDensity::Slim,
                "spacious" => TitleBarDensity::Spacious,
                _ => TitleBarDensity::Normal,
            };
        }
        if let Some(v) = ap.get("homeGridColumns").and_then(|x| x.as_i64()) {
            s.appearance.home_grid_columns = v as i32;
        }
        if let Some(v) = ap.get("thumbnailRadiusPx").and_then(|x| x.as_i64()) {
            s.appearance.thumbnail_radius_px = v as i32;
        }
        if let Some(v) = ap.get("playerRadiusPx").and_then(|x| x.as_i64()) {
            s.appearance.player_radius_px = v as i32;
        }
        if let Some(v) = ap.get("showStatusPills").and_then(|x| x.as_bool()) {
            s.appearance.show_status_pills = v;
        }
        if let Some(v) = ap.get("compactWatchLayout").and_then(|x| x.as_bool()) {
            s.appearance.compact_watch_layout = v;
        }
        if let Some(tb) = ap.get("toolbar").and_then(|x| x.as_object()) {
            if let Some(v) = tb.get("showNavButtons").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_nav_buttons = v;
            }
            if let Some(v) = tb.get("showModeSwitcher").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_mode_switcher = v;
            }
            if let Some(v) = tb.get("showSearchPill").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_search_pill = v;
            }
            if let Some(v) = tb.get("showWindowTitle").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_window_title = v;
            }
            if let Some(v) = tb.get("showAdblockPill").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_adblock_pill = v;
            }
            if let Some(v) = tb.get("showCodecPill").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_codec_pill = v;
            }
            if let Some(v) = tb.get("showPerfPill").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_perf_pill = v;
            }
            if let Some(v) = tb.get("showEqPill").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_eq_pill = v;
            }
            if let Some(v) = tb.get("showMiniPlayerButton").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_mini_player_button = v;
            }
            if let Some(v) = tb.get("showZenButton").and_then(|x| x.as_bool()) {
                s.appearance.toolbar.show_zen_button = v;
            }
            if let Some(arr) = tb.get("dockOrder").and_then(|x| x.as_array()) {
                s.appearance.toolbar.dock_order = arr
                    .iter()
                    .filter_map(|x| x.as_str().map(|s| s.to_string()))
                    .collect();
            }
            if let Some(arr) = tb.get("hiddenDockItems").and_then(|x| x.as_array()) {
                s.appearance.toolbar.hidden_dock_items = arr
                    .iter()
                    .filter_map(|x| x.as_str().map(|s| s.to_string()))
                    .collect();
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn build_navigation_target_handles_dotted_queries_and_real_urls() {
        let mr = build_navigation_target("Mr.Beast", AppWorkspaceMode::YouTube);
        assert!(mr.starts_with("https://www.youtube.com/results?search_query="));
        let node = build_navigation_target("Node.js", AppWorkspaceMode::YouTube);
        assert!(node.starts_with("https://www.youtube.com/results?search_query="));
        let ver = build_navigation_target("v4.0", AppWorkspaceMode::YouTubeMusic);
        assert!(ver.starts_with("https://music.youtube.com/search?q="));
        assert_eq!(
            build_navigation_target("youtube.com/watch?v=abc", AppWorkspaceMode::YouTube),
            "https://youtube.com/watch?v=abc"
        );
        assert_eq!(
            build_navigation_target("youtu.be/abc", AppWorkspaceMode::YouTube),
            "https://youtu.be/abc"
        );
        assert_eq!(
            build_navigation_target("https://music.youtube.com/", AppWorkspaceMode::YouTube),
            "https://music.youtube.com/"
        );
    }

    #[test]
    fn apply_settings_patch_handles_casing_music_and_theme_color_sync() {
        let mut s = AppSettings::default();
        apply_settings_patch(
            &mut s,
            &json!({
                "preferredQuality": "1440",
                "hideYoutubeMiniGuide": true,
                "contentFilters": { "returnYoutubeDislike": true },
                "music": {
                    "startupMode": "youTubeMusic",
                    "preferredVideoQuality": "720",
                    "showMusicDockBar": false
                },
                "appearance": { "themePresetId": "oled" }
            }),
        );
        assert_eq!(s.preferred_quality, "hd1440");
        assert!(s.hide_youtube_mini_guide);
        assert!(s.content_filters.return_youtube_dislike);
        assert_eq!(s.music.startup_mode, AppWorkspaceMode::YouTubeMusic);
        assert_eq!(s.music.preferred_video_quality, "hd720");
        assert!(!s.music.show_music_dock_bar);
        assert_eq!(s.appearance.theme_preset_id, "oled");
        assert_eq!(s.appearance.canvas_color_hex, "#000000");
    }

    #[test]
    fn mode_from_url_uses_real_host_not_query_params() {
        assert_eq!(
            mode_from_url("https://music.youtube.com/watch?v=abc"),
            Some(AppWorkspaceMode::YouTubeMusic)
        );
        assert_eq!(
            mode_from_url("https://www.youtube.com/watch?v=abc"),
            Some(AppWorkspaceMode::YouTube)
        );
        assert_eq!(
            mode_from_url("https://accounts.google.com/ServiceLogin?continue=https://music.youtube.com/"),
            None
        );
    }
}
