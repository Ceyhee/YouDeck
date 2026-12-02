use png::{BitDepth, ColorType, Encoder};
use std::cell::RefCell;
use std::collections::VecDeque;
use std::ffi::c_void;
use std::fs::File;
use std::io::BufWriter;
use std::mem::size_of;
use std::path::{Path, PathBuf};
use std::sync::atomic::{AtomicU32, Ordering};
use windows::core::{w, PCWSTR, PWSTR};
use windows::Win32::Foundation::{
    GetLastError, GlobalFree, ERROR_ALREADY_EXISTS, HANDLE, HINSTANCE, HWND, LPARAM, LRESULT,
    POINT, RECT, WPARAM,
};
use windows::Win32::Graphics::Dwm::DwmSetWindowAttribute;
use windows::Win32::Graphics::Gdi::{
    BeginPaint, BitBlt, CreateCompatibleDC, CreateDIBSection, CreateSolidBrush, DeleteDC,
    DeleteObject, EndPaint, FillRect, GetDC, GetMonitorInfoW, MonitorFromWindow, ReleaseDC,
    SelectObject, BITMAPINFO, BITMAPINFOHEADER, BI_RGB, DIB_RGB_COLORS, HBRUSH, HDC, MONITORINFO,
    MONITOR_DEFAULTTONEAREST, PAINTSTRUCT, SRCCOPY,
};
use windows::Win32::Storage::Xps::{PrintWindow, PRINT_WINDOW_FLAGS};
use windows::Win32::System::DataExchange::{
    CloseClipboard, EmptyClipboard, OpenClipboard, SetClipboardData,
};
use windows::Win32::System::LibraryLoader::GetModuleHandleW;
use windows::Win32::System::Memory::{
    GlobalAlloc, GlobalLock, GlobalUnlock, GMEM_MOVEABLE,
};
use windows::Win32::System::Ole::CF_UNICODETEXT;
use windows::Win32::System::Threading::CreateMutexW;
use windows::Win32::UI::HiDpi::{
    GetDpiForWindow, SetProcessDpiAwarenessContext, DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2,
};
use windows::Win32::UI::Input::KeyboardAndMouse::{GetKeyState, ReleaseCapture, VK_CONTROL, VK_MENU, VK_SHIFT};
use windows::Win32::UI::Shell::{
    ShellExecuteW, Shell_NotifyIconW, NIF_ICON, NIF_MESSAGE, NIF_TIP, NIM_ADD, NIM_DELETE,
    NOTIFYICONDATAW,
};
use windows::Win32::UI::WindowsAndMessaging::{
    AppendMenuW, CreatePopupMenu, CreateWindowExW, DefWindowProcW, DestroyMenu,
    DestroyWindow, DispatchMessageW, FindWindowW, GetClientRect, GetCursorPos, GetMessageW,
    GetSystemMetrics, GetWindowLongPtrW, GetWindowPlacement, GetWindowRect, IsIconic, IsWindow,
    IsWindowVisible, IsZoomed, KillTimer, LoadCursorW, LoadImageW, PostMessageW, PostQuitMessage,
    RegisterClassExW, RegisterWindowMessageW, SendMessageW, SetForegroundWindow, SetTimer,
    SetWindowLongPtrW, SetWindowPlacement, SetWindowPos, SetWindowTextW, ShowWindow,
    TrackPopupMenu, TranslateMessage, CW_USEDEFAULT, GWLP_USERDATA, GWL_STYLE, HICON, HTBOTTOM,
    HTBOTTOMLEFT, HTBOTTOMRIGHT, HTCLIENT, HTLEFT, HTRIGHT, HTTOP, HTTOPLEFT, HTTOPRIGHT,
    HWND_NOTOPMOST, HWND_TOP, HWND_TOPMOST, IDC_ARROW, IMAGE_ICON, LR_DEFAULTSIZE, LR_SHARED,
    MF_STRING, MINMAXINFO, MSG, NCCALCSIZE_PARAMS, SC_MOVE, SM_CXVIRTUALSCREEN, SM_CYVIRTUALSCREEN,
    SM_XVIRTUALSCREEN, SM_YVIRTUALSCREEN, SWP_FRAMECHANGED, SWP_NOACTIVATE, SWP_NOMOVE,
    SWP_NOOWNERZORDER, SWP_NOSIZE, SWP_NOZORDER, SW_HIDE, SW_MAXIMIZE, SW_MINIMIZE, SW_RESTORE,
    SW_SHOW, SW_SHOWMAXIMIZED, SW_SHOWNORMAL, SW_SHOWNOACTIVATE, TPM_BOTTOMALIGN, TPM_LEFTALIGN,
    WINDOWPLACEMENT, WM_APP, WM_CLOSE, WM_COMMAND, WM_DESTROY, WM_DPICHANGED, WM_ERASEBKGND,
    WM_GETMINMAXINFO, WM_LBUTTONDBLCLK, WM_MOVE, WM_NCCALCSIZE, WM_NCDESTROY, WM_NCHITTEST,
    WM_NULL, WM_PAINT, WM_RBUTTONUP, WM_SETICON, WM_SIZE, WM_SYSCOMMAND, WM_TIMER, WNDCLASSEXW,
    WS_CAPTION, WS_CHILD, WS_CLIPCHILDREN, WS_EX_APPWINDOW, WS_MAXIMIZE, WS_MAXIMIZEBOX,
    WS_MINIMIZEBOX, WS_OVERLAPPEDWINDOW, WS_SYSMENU, WS_THICKFRAME, WS_VISIBLE,
};

use crate::settings::{parse_hex_rgb, WindowBounds};

pub const MAIN_CLASS_NAME: PCWSTR = w!("YouDeckRustMainFrame");
pub const CHILD_CLASS_NAME: PCWSTR = w!("YouDeckRustChildHost");
pub const POPUP_CLASS_NAME: PCWSTR = w!("YouDeckRustPopupFrame");

pub const IDT_TELEMETRY: usize = 1001;
pub const IDT_DEBOUNCE_SAVE: usize = 1002;

pub const WM_APP_DRAIN: u32 = WM_APP + 1;
pub const WM_APP_TRAY: u32 = WM_APP + 2;
pub const WM_APP_BG_WAKE: u32 = WM_APP + 3;
pub const WM_APP_ACTIVATE: u32 = WM_APP + 4;

static TASKBAR_CREATED_MSG: AtomicU32 = AtomicU32::new(0);

const IDM_TRAY_SHOW: usize = 4001;
const IDM_TRAY_EXIT: usize = 4002;

#[derive(Debug, Clone)]
pub enum WindowEvent {
    Resized(i32, i32),
    Minimized,
    Moved,
    DpiChanged,
    Timer(usize),
    CloseRequested,
    TrayRestore,
    TrayExit,
    TaskbarCreated,
    BgWake,
}

#[derive(Default)]
pub struct FrameMeta {
    pub is_fullscreen: bool,
    pub is_zen: bool,
    pub canvas_colorref: u32,
    pub chrome_host: HWND,
}

thread_local! {
    static PENDING_EVENTS: RefCell<VecDeque<WindowEvent>> = RefCell::new(VecDeque::new());
    static EVENT_DISPATCHER: RefCell<Option<Box<dyn FnMut(WindowEvent) -> bool>>> = RefCell::new(None);
    static POST_DRAIN_HOOK: RefCell<Option<Box<dyn FnMut()>>> = RefCell::new(None);
}

pub fn to_wide(s: &str) -> Vec<u16> {
    s.encode_utf16().chain(std::iter::once(0)).collect()
}

pub fn from_pwstr(p: PWSTR) -> String {
    if p.is_null() {
        return String::new();
    }
    unsafe { p.to_string().unwrap_or_default() }
}

pub fn enable_per_monitor_dpi_v2() {
    unsafe {
        let _ = SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    }
}

pub struct SingleInstanceGuard {
    handle: HANDLE,
}

impl SingleInstanceGuard {
    pub fn try_acquire(isolated: bool) -> Option<Self> {
        if isolated {
            return Some(Self {
                handle: HANDLE::default(),
            });
        }
        unsafe {
            let name = to_wide("Local\\YouDeckRustSingleInstanceMutex_v4");
            let handle = CreateMutexW(None, true, PCWSTR(name.as_ptr())).ok()?;
            if GetLastError() == ERROR_ALREADY_EXISTS {
                if let Ok(existing) = FindWindowW(MAIN_CLASS_NAME, PCWSTR::null()) {
                    if !existing.0.is_null() {
                        let _ = PostMessageW(Some(existing), WM_APP_ACTIVATE, WPARAM(0), LPARAM(0));
                        if IsIconic(existing).as_bool() {
                            let _ = ShowWindow(existing, SW_RESTORE);
                        } else {
                            let _ = ShowWindow(existing, SW_SHOW);
                        }
                        let _ = SetForegroundWindow(existing);
                    }
                }
                let _ = windows::Win32::Foundation::CloseHandle(handle);
                return None;
            }
            Some(Self { handle })
        }
    }
}

impl Drop for SingleInstanceGuard {
    fn drop(&mut self) {
        if !self.handle.0.is_null() {
            unsafe {
                let _ = windows::Win32::Foundation::CloseHandle(self.handle);
            }
        }
    }
}

pub fn load_app_icon(small: bool) -> Option<HICON> {
    unsafe {
        let hmod = GetModuleHandleW(None).ok()?;
        let size = if small { 16 } else { 32 };
        let h = LoadImageW(
            Some(HINSTANCE(hmod.0)),
            PCWSTR(1usize as *const u16),
            IMAGE_ICON,
            size,
            size,
            LR_SHARED | LR_DEFAULTSIZE,
        )
        .ok()?;
        Some(HICON(h.0))
    }
}

pub fn register_window_classes() -> Result<(), String> {
    unsafe {
        let hmod = GetModuleHandleW(None).map_err(|e| e.to_string())?;
        let hinst = HINSTANCE(hmod.0);
        let arrow = LoadCursorW(None, IDC_ARROW).unwrap_or_default();
        let big_icon = load_app_icon(false).unwrap_or_default();
        let small_icon = load_app_icon(true).unwrap_or_default();

        let main_cls = WNDCLASSEXW {
            cbSize: size_of::<WNDCLASSEXW>() as u32,
            lpfnWndProc: Some(main_wnd_proc),
            hInstance: hinst,
            hIcon: big_icon,
            hIconSm: small_icon,
            hCursor: arrow,
            lpszClassName: MAIN_CLASS_NAME,
            ..Default::default()
        };
        if RegisterClassExW(&main_cls) == 0 {
            return Err("RegisterClassExW main failed".to_string());
        }

        let child_cls = WNDCLASSEXW {
            cbSize: size_of::<WNDCLASSEXW>() as u32,
            lpfnWndProc: Some(child_wnd_proc),
            hInstance: hinst,
            hCursor: arrow,
            lpszClassName: CHILD_CLASS_NAME,
            ..Default::default()
        };
        if RegisterClassExW(&child_cls) == 0 {
            return Err("RegisterClassExW child failed".to_string());
        }

        let popup_cls = WNDCLASSEXW {
            cbSize: size_of::<WNDCLASSEXW>() as u32,
            lpfnWndProc: Some(popup_wnd_proc),
            hInstance: hinst,
            hIcon: big_icon,
            hIconSm: small_icon,
            hCursor: arrow,
            lpszClassName: POPUP_CLASS_NAME,
            ..Default::default()
        };
        if RegisterClassExW(&popup_cls) == 0 {
            return Err("RegisterClassExW popup failed".to_string());
        }
        let tb_msg = RegisterWindowMessageW(w!("TaskbarCreated"));
        if tb_msg != 0 {
            TASKBAR_CREATED_MSG.store(tb_msg, Ordering::Relaxed);
        }
        Ok(())
    }
}

pub fn clamp_bounds_on_screen(bounds: Option<&WindowBounds>) -> WindowBounds {
    let had_saved = bounds.is_some();
    let mut b = bounds.cloned().unwrap_or_default();
    if b.width < 380 {
        b.width = 1360;
    }
    if b.height < 240 {
        b.height = 840;
    }
    unsafe {
        let vx = GetSystemMetrics(SM_XVIRTUALSCREEN);
        let vy = GetSystemMetrics(SM_YVIRTUALSCREEN);
        let vw = GetSystemMetrics(SM_CXVIRTUALSCREEN).max(1280);
        let vh = GetSystemMetrics(SM_CYVIRTUALSCREEN).max(720);

        // Heal legacy corrupted maximized rects (e.g. -11,-11,1942,1030) so unmaximize restores cleanly.
        let looks_like_maximized_rect = b.is_maximized
            && ((b.x < vx - 2 || b.y < vy - 2) || (b.width >= vw - 10 && b.height >= vh - 10));
        if looks_like_maximized_rect || !had_saved {
            b.width = 1360.min((vw - 80).max(380));
            b.height = 840.min((vh - 80).max(240));
            b.x = vx + ((vw - b.width) / 2).max(0);
            b.y = vy + ((vh - b.height) / 2).max(0);
            return b;
        }

        if b.width > vw {
            b.width = vw.max(380);
        }
        if b.height > vh {
            b.height = vh.max(240);
        }
        if b.x < vx - 40 || b.x > vx + vw - 180 {
            b.x = vx + ((vw - b.width) / 2).max(0);
        }
        if b.y < vy - 20 || b.y > vy + vh - 140 {
            b.y = vy + ((vh - b.height) / 2).max(0);
        }
    }
    b
}

pub struct WindowPair {
    pub main_hwnd: HWND,
    pub chrome_host_hwnd: HWND,
    pub content_host_hwnd: HWND,
}

pub fn create_main_window_pair(
    title: &str,
    bounds: &WindowBounds,
    canvas_hex: &str,
    is_light: bool,
) -> Result<WindowPair, String> {
    unsafe {
        let hmod = GetModuleHandleW(None).map_err(|e| e.to_string())?;
        let hinst = HINSTANCE(hmod.0);
        let title_w = to_wide(title);
        let style = WS_OVERLAPPEDWINDOW | WS_CLIPCHILDREN | WS_THICKFRAME | WS_CAPTION
            | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU;

        let main_hwnd = CreateWindowExW(
            WS_EX_APPWINDOW,
            MAIN_CLASS_NAME,
            PCWSTR(title_w.as_ptr()),
            style,
            bounds.x,
            bounds.y,
            bounds.width,
            bounds.height,
            None,
            None,
            Some(hinst),
            None,
        )
        .map_err(|e| format!("CreateWindowExW main failed: {e}"))?;

        let (r, g, b) = parse_hex_rgb(canvas_hex);
        let colorref = (r as u32) | ((g as u32) << 8) | ((b as u32) << 16);

        let chrome_host_hwnd = CreateWindowExW(
            Default::default(),
            CHILD_CLASS_NAME,
            w!("YouDeckChromeHost"),
            WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN,
            0,
            0,
            100,
            100,
            Some(main_hwnd),
            None,
            Some(hinst),
            None,
        )
        .map_err(|e| format!("CreateWindowExW chrome host failed: {e}"))?;

        let content_host_hwnd = CreateWindowExW(
            Default::default(),
            CHILD_CLASS_NAME,
            w!("YouDeckContentHost"),
            WS_CHILD | WS_CLIPCHILDREN,
            0,
            0,
            100,
            100,
            Some(main_hwnd),
            None,
            Some(hinst),
            None,
        )
        .map_err(|e| format!("CreateWindowExW content host failed: {e}"))?;

        let meta = Box::new(FrameMeta {
            is_fullscreen: false,
            is_zen: false,
            canvas_colorref: colorref,
            chrome_host: chrome_host_hwnd,
        });
        SetWindowLongPtrW(main_hwnd, GWLP_USERDATA, Box::into_raw(meta) as isize);

        apply_dwm_frame_style(main_hwnd, is_light, true, 2);
        let _ = SetWindowPos(
            main_hwnd,
            None,
            0,
            0,
            0,
            0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED,
        );
        update_chrome_host_bounds(main_hwnd, chrome_host_hwnd, false, false);

        if let Some(ico) = load_app_icon(false) {
            let _ = SendMessageW(main_hwnd, WM_SETICON, Some(WPARAM(1)), Some(LPARAM(ico.0 as isize)));
        }
        if let Some(ico_sm) = load_app_icon(true) {
            let _ = SendMessageW(main_hwnd, WM_SETICON, Some(WPARAM(0)), Some(LPARAM(ico_sm.0 as isize)));
        }

        let _ = SetTimer(Some(main_hwnd), IDT_TELEMETRY, 1000, None);

        Ok(WindowPair {
            main_hwnd,
            chrome_host_hwnd,
            content_host_hwnd,
        })
    }
}

pub fn create_popup_window(owner: HWND, title: &str, width: i32, height: i32, is_light: bool) -> Result<HWND, String> {
    unsafe {
        let hmod = GetModuleHandleW(None).map_err(|e| e.to_string())?;
        let hinst = HINSTANCE(hmod.0);
        let title_w = to_wide(title);
        let scale = get_dpi_scale(owner);
        let mut pw = (width as f64 * scale).round() as i32;
        let mut ph = (height as f64 * scale).round() as i32;
        let mut x = CW_USEDEFAULT;
        let mut y = CW_USEDEFAULT;

        let mon = MonitorFromWindow(owner, MONITOR_DEFAULTTONEAREST);
        let mut mi = MONITORINFO {
            cbSize: size_of::<MONITORINFO>() as u32,
            ..Default::default()
        };
        let has_work = GetMonitorInfoW(mon, &mut mi).as_bool();
        if has_work {
            let work = mi.rcWork;
            let ww = (work.right - work.left).max(420);
            let wh = (work.bottom - work.top).max(360);
            pw = pw.clamp(420, ww - 32);
            ph = ph.clamp(360, wh - 32);
            let mut rc = RECT::default();
            if GetWindowRect(owner, &mut rc).is_ok() {
                x = rc.left + ((rc.right - rc.left) - pw) / 2;
                y = rc.top + ((rc.bottom - rc.top) - ph) / 2;
            } else {
                x = work.left + (ww - pw) / 2;
                y = work.top + (wh - ph) / 2;
            }
            x = x.clamp(work.left + 8, (work.right - pw - 8).max(work.left));
            y = y.clamp(work.top + 8, (work.bottom - ph - 8).max(work.top));
        } else {
            let mut rc = RECT::default();
            if GetWindowRect(owner, &mut rc).is_ok() {
                x = rc.left + ((rc.right - rc.left) - pw) / 2;
                y = rc.top + ((rc.bottom - rc.top) - ph) / 2;
            }
        }
        let hwnd = CreateWindowExW(
            Default::default(),
            POPUP_CLASS_NAME,
            PCWSTR(title_w.as_ptr()),
            WS_OVERLAPPEDWINDOW | WS_VISIBLE | WS_CLIPCHILDREN,
            x,
            y,
            pw,
            ph,
            Some(owner),
            None,
            Some(hinst),
            None,
        )
        .map_err(|e| format!("CreateWindowExW popup failed: {e}"))?;
        apply_dwm_frame_style(hwnd, is_light, true, 2);
        let _ = ShowWindow(hwnd, SW_SHOW);
        Ok(hwnd)
    }
}

pub fn set_window_event_handler<F>(handler: F)
where
    F: FnMut(WindowEvent) -> bool + 'static,
{
    EVENT_DISPATCHER.with(|slot| {
        *slot.borrow_mut() = Some(Box::new(handler));
    });
}

pub fn set_post_drain_hook<F>(hook: F)
where
    F: FnMut() + 'static,
{
    POST_DRAIN_HOOK.with(|slot| {
        *slot.borrow_mut() = Some(Box::new(hook));
    });
}

pub fn clear_window_event_handlers() {
    EVENT_DISPATCHER.with(|slot| {
        *slot.borrow_mut() = None;
    });
    POST_DRAIN_HOOK.with(|slot| {
        *slot.borrow_mut() = None;
    });
    PENDING_EVENTS.with(|q| {
        q.borrow_mut().clear();
    });
}

pub fn trigger_app_drain(hwnd: HWND) {
    unsafe {
        let _ = PostMessageW(Some(hwnd), WM_APP_DRAIN, WPARAM(0), LPARAM(0));
    }
}

pub fn is_window_minimized_or_hidden(hwnd: HWND) -> bool {
    unsafe { IsIconic(hwnd).as_bool() || !IsWindowVisible(hwnd).as_bool() }
}

fn should_coalesce_with_back(back: &WindowEvent, ev: &WindowEvent) -> bool {
    matches!(
        (back, ev),
        (WindowEvent::Resized(_, _), WindowEvent::Resized(_, _))
            | (WindowEvent::Moved, WindowEvent::Moved)
            | (WindowEvent::Minimized, WindowEvent::Minimized)
            | (WindowEvent::BgWake, WindowEvent::BgWake)
            | (
                WindowEvent::Timer(IDT_TELEMETRY),
                WindowEvent::Timer(IDT_TELEMETRY)
            )
    )
}

fn push_window_event(hwnd: HWND, ev: WindowEvent) {
    PENDING_EVENTS.with(|q| {
        let mut queue = q.borrow_mut();
        if let Some(back) = queue.back_mut() {
            if should_coalesce_with_back(back, &ev) {
                *back = ev;
                return;
            }
        }
        queue.push_back(ev);
    });
    let has_dispatcher = EVENT_DISPATCHER.with(|slot| slot.try_borrow().map(|g| g.is_some()).unwrap_or(true));
    if has_dispatcher {
        trigger_app_drain(hwnd);
    }
}

fn drain_pending_events(hwnd: HWND) {
    let has_dispatcher = EVENT_DISPATCHER.with(|slot| slot.try_borrow().map(|g| g.is_some()).unwrap_or(true));
    if !has_dispatcher {
        return;
    }
    let mut hit_busy = false;
    loop {
        let next = PENDING_EVENTS.with(|q| q.borrow_mut().pop_front());
        let Some(ev) = next else {
            break;
        };
        let handled = EVENT_DISPATCHER.with(|slot| {
            if let Ok(mut guard) = slot.try_borrow_mut() {
                if let Some(cb) = guard.as_mut() {
                    return cb(ev.clone());
                }
            }
            false
        });
        if !handled {
            PENDING_EVENTS.with(|q| q.borrow_mut().push_front(ev));
            trigger_app_drain(hwnd);
            hit_busy = true;
            break;
        }
    }
    if !hit_busy {
        let mut hook = POST_DRAIN_HOOK.with(|slot| {
            slot.try_borrow_mut().ok().and_then(|mut g| g.take())
        });
        if let Some(ref mut cb) = hook {
            cb();
        }
        if let Some(cb) = hook {
            POST_DRAIN_HOOK.with(|slot| {
                if let Ok(mut guard) = slot.try_borrow_mut() {
                    if guard.is_none() {
                        *guard = Some(cb);
                    }
                }
            });
        }
    }
}

pub fn apply_dwm_frame_style(hwnd: HWND, is_light: bool, rounded: bool, backdrop_mode: i32) {
    unsafe {
        let dark_val: i32 = if is_light { 0 } else { 1 };
        let _ = DwmSetWindowAttribute(
            hwnd,
            windows::Win32::Graphics::Dwm::DWMWINDOWATTRIBUTE(20),
            &dark_val as *const _ as *const c_void,
            size_of::<i32>() as u32,
        );
        let corner_val: i32 = if rounded { 2 } else { 1 };
        let _ = DwmSetWindowAttribute(
            hwnd,
            windows::Win32::Graphics::Dwm::DWMWINDOWATTRIBUTE(33),
            &corner_val as *const _ as *const c_void,
            size_of::<i32>() as u32,
        );
        let _ = DwmSetWindowAttribute(
            hwnd,
            windows::Win32::Graphics::Dwm::DWMWINDOWATTRIBUTE(38),
            &backdrop_mode as *const _ as *const c_void,
            size_of::<i32>() as u32,
        );
    }
}

pub fn set_frame_theme_meta(
    hwnd: HWND,
    canvas_hex: &str,
    is_fullscreen: bool,
    is_zen: bool,
    is_light: bool,
    glass_off: bool,
) -> Option<(i32, i32)> {
    let (r, g, b) = parse_hex_rgb(canvas_hex);
    let colorref = (r as u32) | ((g as u32) << 8) | ((b as u32) << 16);
    unsafe {
        let mut resized = None;
        let ptr = GetWindowLongPtrW(hwnd, GWLP_USERDATA) as *mut FrameMeta;
        if !ptr.is_null() {
            let meta = &mut *ptr;
            meta.canvas_colorref = colorref;
            meta.is_fullscreen = is_fullscreen;
            meta.is_zen = is_zen;
            let chrome = meta.chrome_host;
            if !IsIconic(hwnd).as_bool() {
                resized = Some(update_chrome_host_bounds(hwnd, chrome, is_fullscreen, is_zen));
            }
        }
        let backdrop = if glass_off { 1 } else { 4 };
        apply_dwm_frame_style(hwnd, is_light, !(is_fullscreen || is_zen), backdrop);
        resized
    }
}

pub fn resize_margin_px(hwnd: HWND, is_fullscreen: bool, is_zen: bool) -> i32 {
    unsafe {
        if is_fullscreen || is_zen || IsZoomed(hwnd).as_bool() {
            0
        } else {
            (5.0 * get_dpi_scale(hwnd)).round().clamp(4.0, 9.0) as i32
        }
    }
}

pub fn update_chrome_host_bounds(hwnd: HWND, chrome_host: HWND, is_fullscreen: bool, is_zen: bool) -> (i32, i32) {
    unsafe {
        let mut rc = RECT::default();
        let _ = GetClientRect(hwnd, &mut rc);
        let w = (rc.right - rc.left).max(1);
        let h = (rc.bottom - rc.top).max(1);
        let margin = resize_margin_px(hwnd, is_fullscreen, is_zen);
        let cw = (w - margin * 2).max(1);
        let ch = (h - margin * 2).max(1);
        let _ = SetWindowPos(
            chrome_host,
            None,
            margin,
            margin,
            cw,
            ch,
            SWP_NOZORDER | SWP_NOACTIVATE,
        );
        (cw, ch)
    }
}

pub fn get_dpi_scale(hwnd: HWND) -> f64 {
    unsafe {
        let dpi = GetDpiForWindow(hwnd);
        if dpi == 0 {
            1.0
        } else {
            dpi as f64 / 96.0
        }
    }
}

pub fn position_content_host(
    main_hwnd: HWND,
    content_host: HWND,
    is_fullscreen: bool,
    is_zen: bool,
    css_x: f64,
    css_y: f64,
    css_w: f64,
    css_h: f64,
    visible: bool,
) -> (i32, i32) {
    unsafe {
        if IsIconic(main_hwnd).as_bool() {
            return (0, 0);
        }
        let mut rc = RECT::default();
        let _ = GetClientRect(main_hwnd, &mut rc);
        let client_w = (rc.right - rc.left).max(1);
        let client_h = (rc.bottom - rc.top).max(1);

        let (px, py, pw, ph) = if is_fullscreen {
            (0, 0, client_w, client_h)
        } else {
            if !visible || css_w < 8.0 || css_h < 8.0 {
                let _ = ShowWindow(content_host, SW_HIDE);
                return (0, 0);
            }
            let scale = get_dpi_scale(main_hwnd);
            let margin = resize_margin_px(main_hwnd, is_fullscreen, is_zen);
            let px = margin + (css_x * scale).round() as i32;
            let py = margin + (css_y * scale).round() as i32;
            let avail_w = (client_w - margin) - px;
            let avail_h = (client_h - margin) - py;
            if avail_w < 8 || avail_h < 8 {
                let _ = ShowWindow(content_host, SW_HIDE);
                return (0, 0);
            }
            let pw = ((css_w * scale).round() as i32).clamp(1, avail_w);
            let ph = ((css_h * scale).round() as i32).clamp(1, avail_h);
            (px, py, pw, ph)
        };

        let _ = SetWindowPos(
            content_host,
            Some(HWND_TOP),
            px,
            py,
            pw,
            ph,
            SWP_NOACTIVATE,
        );
        if !IsWindowVisible(content_host).as_bool() {
            let _ = ShowWindow(content_host, SW_SHOWNOACTIVATE);
        }
        (pw, ph)
    }
}

pub fn start_window_drag(hwnd: HWND) {
    unsafe {
        let _ = ReleaseCapture();
        let _ = SendMessageW(hwnd, WM_SYSCOMMAND, Some(WPARAM((SC_MOVE + 2) as usize)), Some(LPARAM(0)));
    }
}

pub fn toggle_maximize(hwnd: HWND) -> bool {
    unsafe {
        if IsZoomed(hwnd).as_bool() {
            let _ = ShowWindow(hwnd, SW_RESTORE);
            false
        } else {
            let _ = ShowWindow(hwnd, SW_MAXIMIZE);
            true
        }
    }
}

pub fn minimize_window(hwnd: HWND, to_tray: bool) {
    unsafe {
        if to_tray {
            let _ = ShowWindow(hwnd, SW_HIDE);
        } else {
            let _ = ShowWindow(hwnd, SW_MINIMIZE);
        }
    }
}

pub fn restore_from_tray(hwnd: HWND) {
    unsafe {
        let _ = ShowWindow(hwnd, SW_SHOW);
        if IsIconic(hwnd).as_bool() {
            let _ = ShowWindow(hwnd, SW_RESTORE);
        }
        let _ = SetForegroundWindow(hwnd);
    }
}

pub fn set_always_on_top(hwnd: HWND, topmost: bool) {
    unsafe {
        let insert_after = if topmost { HWND_TOPMOST } else { HWND_NOTOPMOST };
        let _ = SetWindowPos(
            hwnd,
            Some(insert_after),
            0,
            0,
            0,
            0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE,
        );
    }
}

pub fn apply_window_bounds(hwnd: HWND, x: i32, y: i32, w: i32, h: i32) {
    unsafe {
        if IsIconic(hwnd).as_bool() || IsZoomed(hwnd).as_bool() {
            let _ = ShowWindow(hwnd, SW_RESTORE);
        }
        let _ = SetWindowPos(
            hwnd,
            None,
            x,
            y,
            w,
            h,
            SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED,
        );
    }
}

fn workspace_offset(hwnd: HWND) -> (i32, i32) {
    unsafe {
        let mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        let mut mi = MONITORINFO {
            cbSize: size_of::<MONITORINFO>() as u32,
            ..Default::default()
        };
        if GetMonitorInfoW(mon, &mut mi).as_bool() {
            (
                mi.rcWork.left - mi.rcMonitor.left,
                mi.rcWork.top - mi.rcMonitor.top,
            )
        } else {
            (0, 0)
        }
    }
}

pub fn restore_window_bounds(hwnd: HWND, b: &WindowBounds) {
    unsafe {
        if b.is_maximized {
            let (ox, oy) = workspace_offset(hwnd);
            let mut wp = WINDOWPLACEMENT {
                length: size_of::<WINDOWPLACEMENT>() as u32,
                ..Default::default()
            };
            let _ = GetWindowPlacement(hwnd, &mut wp);
            wp.rcNormalPosition = RECT {
                left: b.x - ox,
                top: b.y - oy,
                right: (b.x - ox) + b.width.max(380),
                bottom: (b.y - oy) + b.height.max(240),
            };
            wp.showCmd = SW_SHOWMAXIMIZED.0 as u32;
            let _ = SetWindowPlacement(hwnd, &wp);
            let _ = ShowWindow(hwnd, SW_MAXIMIZE);
            let _ = SetWindowPos(
                hwnd,
                None,
                0,
                0,
                0,
                0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED,
            );
        } else {
            apply_window_bounds(hwnd, b.x, b.y, b.width.max(380), b.height.max(240));
        }
    }
}

pub fn compute_mini_player_bounds(hwnd: HWND) -> (i32, i32, i32, i32) {
    let scale = get_dpi_scale(hwnd);
    let w = (460.0 * scale).round() as i32;
    let h = (288.0 * scale).round() as i32;
    let inset = (24.0 * scale).round() as i32;
    unsafe {
        let mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        let mut mi = MONITORINFO {
            cbSize: size_of::<MONITORINFO>() as u32,
            ..Default::default()
        };
        if GetMonitorInfoW(mon, &mut mi).as_bool() {
            let work = mi.rcWork;
            let ww = (work.right - work.left).max(380);
            let wh = (work.bottom - work.top).max(240);
            let cw = w.min(ww);
            let ch = h.min(wh);
            let x = (work.right - cw - inset).clamp(work.left, work.right - cw);
            let y = (work.bottom - ch - inset).clamp(work.top, work.bottom - ch);
            return (x, y, cw, ch);
        }
    }
    (120, 120, w, h)
}

pub fn read_window_bounds(hwnd: HWND) -> Option<WindowBounds> {
    unsafe {
        if IsIconic(hwnd).as_bool() {
            return None;
        }
        let is_maximized = IsZoomed(hwnd).as_bool();
        if is_maximized {
            let mut wp = WINDOWPLACEMENT {
                length: size_of::<WINDOWPLACEMENT>() as u32,
                ..Default::default()
            };
            if GetWindowPlacement(hwnd, &mut wp).is_ok() {
                let nr = wp.rcNormalPosition;
                let (ox, oy) = workspace_offset(hwnd);
                return Some(WindowBounds {
                    x: nr.left + ox,
                    y: nr.top + oy,
                    width: (nr.right - nr.left).max(380),
                    height: (nr.bottom - nr.top).max(240),
                    is_maximized: true,
                });
            }
        }
        let mut rc = RECT::default();
        GetWindowRect(hwnd, &mut rc).ok()?;
        Some(WindowBounds {
            x: rc.left,
            y: rc.top,
            width: (rc.right - rc.left).max(380),
            height: (rc.bottom - rc.top).max(240),
            is_maximized,
        })
    }
}

pub fn enter_borderless_fullscreen(hwnd: HWND, saved_rect: &mut Option<WindowBounds>) {
    unsafe {
        if saved_rect.is_none() {
            *saved_rect = read_window_bounds(hwnd);
        }
        if IsZoomed(hwnd).as_bool() {
            let style = GetWindowLongPtrW(hwnd, GWL_STYLE);
            let cleared = style & !(WS_MAXIMIZE.0 as isize);
            SetWindowLongPtrW(hwnd, GWL_STYLE, cleared);
        }
        let mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        let mut mi = MONITORINFO {
            cbSize: size_of::<MONITORINFO>() as u32,
            ..Default::default()
        };
        if GetMonitorInfoW(mon, &mut mi).as_bool() {
            let r = mi.rcMonitor;
            let _ = SetWindowPos(
                hwnd,
                Some(HWND_TOP),
                r.left,
                r.top,
                r.right - r.left,
                r.bottom - r.top,
                SWP_NOOWNERZORDER | SWP_FRAMECHANGED,
            );
        }
    }
}

pub fn exit_borderless_fullscreen(hwnd: HWND, saved_rect: &mut Option<WindowBounds>) {
    if let Some(b) = saved_rect.take() {
        restore_window_bounds(hwnd, &b);
    } else {
        unsafe {
            let _ = ShowWindow(hwnd, SW_SHOWNORMAL);
        }
    }
}

pub fn set_title_text(hwnd: HWND, title: &str) {
    let w = to_wide(title);
    unsafe {
        let _ = SetWindowTextW(hwnd, PCWSTR(w.as_ptr()));
    }
}

pub fn schedule_debounce_save(hwnd: HWND) {
    unsafe {
        let _ = KillTimer(Some(hwnd), IDT_DEBOUNCE_SAVE);
        let _ = SetTimer(Some(hwnd), IDT_DEBOUNCE_SAVE, 450, None);
    }
}

pub fn clear_debounce_save(hwnd: HWND) {
    unsafe {
        let _ = KillTimer(Some(hwnd), IDT_DEBOUNCE_SAVE);
    }
}

pub fn install_tray_icon(hwnd: HWND) -> bool {
    unsafe {
        let mut nid = NOTIFYICONDATAW {
            cbSize: size_of::<NOTIFYICONDATAW>() as u32,
            hWnd: hwnd,
            uID: 1,
            uFlags: NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage: WM_APP_TRAY,
            hIcon: load_app_icon(true).unwrap_or_default(),
            ..Default::default()
        };
        let tip = to_wide("YouDeck v4.0.0 — Modern Liquid Glass Player");
        let n = tip.len().min(nid.szTip.len());
        nid.szTip[..n].copy_from_slice(&tip[..n]);
        Shell_NotifyIconW(NIM_ADD, &nid).as_bool()
    }
}

pub fn remove_tray_icon(hwnd: HWND) {
    unsafe {
        let nid = NOTIFYICONDATAW {
            cbSize: size_of::<NOTIFYICONDATAW>() as u32,
            hWnd: hwnd,
            uID: 1,
            ..Default::default()
        };
        let _ = Shell_NotifyIconW(NIM_DELETE, &nid);
    }
}

pub fn open_shell_target(target: &str) {
    let w_verb = w!("open");
    let w_target = to_wide(target);
    unsafe {
        let _ = ShellExecuteW(
            None,
            w_verb,
            PCWSTR(w_target.as_ptr()),
            PCWSTR::null(),
            PCWSTR::null(),
            windows::Win32::UI::WindowsAndMessaging::SHOW_WINDOW_CMD(1),
        );
    }
}

pub fn copy_text_to_clipboard(hwnd: HWND, text: &str) -> bool {
    let wide = to_wide(text);
    let byte_len = wide.len() * 2;
    unsafe {
        if OpenClipboard(Some(hwnd)).is_err() {
            return false;
        }
        let _ = EmptyClipboard();
        let Ok(hmem) = GlobalAlloc(GMEM_MOVEABLE, byte_len) else {
            let _ = CloseClipboard();
            return false;
        };
        let ptr = GlobalLock(hmem) as *mut u16;
        if ptr.is_null() {
            let _ = GlobalFree(Some(hmem));
            let _ = CloseClipboard();
            return false;
        }
        std::ptr::copy_nonoverlapping(wide.as_ptr(), ptr, wide.len());
        let _ = GlobalUnlock(hmem);
        let ok = SetClipboardData(CF_UNICODETEXT.0 as u32, Some(HANDLE(hmem.0))).is_ok();
        if !ok {
            let _ = GlobalFree(Some(hmem));
        }
        let _ = CloseClipboard();
        ok
    }
}

pub fn capture_window_png(hwnd: HWND, output_path: &Path) -> Result<(u32, u32), String> {
    if let Some(parent) = output_path.parent() {
        let _ = std::fs::create_dir_all(parent);
    }
    unsafe {
        let mut rc = RECT::default();
        GetClientRect(hwnd, &mut rc).map_err(|e| format!("GetClientRect failed: {e}"))?;
        let w = (rc.right - rc.left).max(1);
        let h = (rc.bottom - rc.top).max(1);

        let screen_dc = GetDC(Some(hwnd));
        if screen_dc.0.is_null() {
            return Err("GetDC failed".to_string());
        }
        let mem_dc = CreateCompatibleDC(Some(screen_dc));
        if mem_dc.0.is_null() {
            ReleaseDC(Some(hwnd), screen_dc);
            return Err("CreateCompatibleDC failed".to_string());
        }

        let mut bmi = BITMAPINFO::default();
        bmi.bmiHeader = BITMAPINFOHEADER {
            biSize: size_of::<BITMAPINFOHEADER>() as u32,
            biWidth: w,
            biHeight: -h,
            biPlanes: 1,
            biBitCount: 32,
            biCompression: BI_RGB.0,
            ..Default::default()
        };

        let mut bits_ptr: *mut c_void = std::ptr::null_mut();
        let hbm = CreateDIBSection(Some(mem_dc), &bmi, DIB_RGB_COLORS, &mut bits_ptr, None, 0)
            .map_err(|e| {
                let _ = DeleteDC(mem_dc);
                ReleaseDC(Some(hwnd), screen_dc);
                format!("CreateDIBSection failed: {e}")
            })?;

        let prev = SelectObject(mem_dc, hbm.into());
        let mut printed = PrintWindow(hwnd, mem_dc, PRINT_WINDOW_FLAGS(3)).as_bool();
        if !printed {
            printed = PrintWindow(hwnd, mem_dc, PRINT_WINDOW_FLAGS(2)).as_bool();
        }
        if !printed {
            printed = BitBlt(mem_dc, 0, 0, w, h, Some(screen_dc), 0, 0, SRCCOPY).is_ok();
        }

        let byte_count = (w as usize) * (h as usize) * 4;
        let raw_bgra = if printed && !bits_ptr.is_null() {
            std::slice::from_raw_parts(bits_ptr as *const u8, byte_count).to_vec()
        } else {
            vec![0u8; byte_count]
        };

        let _ = SelectObject(mem_dc, prev);
        let _ = DeleteObject(hbm.into());
        let _ = DeleteDC(mem_dc);
        ReleaseDC(Some(hwnd), screen_dc);

        let mut rgba = Vec::with_capacity(byte_count);
        for chunk in raw_bgra.chunks_exact(4) {
            rgba.push(chunk[2]);
            rgba.push(chunk[1]);
            rgba.push(chunk[0]);
            rgba.push(255);
        }

        let file = File::create(output_path).map_err(|e| format!("Create PNG failed: {e}"))?;
        let buf = BufWriter::new(file);
        let mut encoder = Encoder::new(buf, w as u32, h as u32);
        encoder.set_color(ColorType::Rgba);
        encoder.set_depth(BitDepth::Eight);
        let mut writer = encoder.write_header().map_err(|e| format!("PNG header failed: {e}"))?;
        writer
            .write_image_data(&rgba)
            .map_err(|e| format!("PNG write failed: {e}"))?;
        Ok((w as u32, h as u32))
    }
}

pub fn save_data_url_png(data_url: &str, pictures_hint: Option<&Path>) -> Result<PathBuf, String> {
    let prefix = "data:image/png;base64,";
    let b64 = data_url
        .strip_prefix(prefix)
        .ok_or_else(|| "Format dataUrl bukan PNG base64".to_string())?;
    let bytes = decode_base64(b64)?;
    let base_dir = pictures_hint
        .map(PathBuf::from)
        .or_else(|| {
            std::env::var_os("USERPROFILE").map(|p| PathBuf::from(p).join("Pictures").join("YouDeck"))
        })
        .unwrap_or_else(|| std::env::temp_dir().join("YouDeckShots"));
    let _ = std::fs::create_dir_all(&base_dir);
    let ts = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map(|d| d.as_millis())
        .unwrap_or(0);
    let out = base_dir.join(format!("YouDeck-Frame-{ts}.png"));
    std::fs::write(&out, &bytes).map_err(|e| format!("Gagal simpan PNG: {e}"))?;
    Ok(out)
}

fn decode_base64(input: &str) -> Result<Vec<u8>, String> {
    let mut out = Vec::with_capacity(input.len() * 3 / 4);
    let mut buf: u32 = 0;
    let mut bits: u8 = 0;
    for b in input.bytes() {
        if b == b'=' || b.is_ascii_whitespace() {
            continue;
        }
        let val = match b {
            b'A'..=b'Z' => b - b'A',
            b'a'..=b'z' => b - b'a' + 26,
            b'0'..=b'9' => b - b'0' + 52,
            b'+' => 62,
            b'/' => 63,
            _ => return Err("Invalid base64 byte".to_string()),
        };
        buf = (buf << 6) | (val as u32);
        bits += 6;
        if bits >= 8 {
            bits -= 8;
            out.push(((buf >> bits) & 0xFF) as u8);
        }
    }
    Ok(out)
}

pub fn modifier_state() -> (bool, bool, bool) {
    unsafe {
        let ctrl = (GetKeyState(VK_CONTROL.0 as i32) as u16 & 0x8000) != 0;
        let shift = (GetKeyState(VK_SHIFT.0 as i32) as u16 & 0x8000) != 0;
        let alt = (GetKeyState(VK_MENU.0 as i32) as u16 & 0x8000) != 0;
        (ctrl, shift, alt)
    }
}

pub fn run_message_loop() {
    unsafe {
        let mut msg = MSG::default();
        while GetMessageW(&mut msg, None, 0, 0).as_bool() {
            let _ = TranslateMessage(&msg);
            DispatchMessageW(&msg);
        }
    }
}

pub fn post_bg_wake(hwnd: HWND) {
    unsafe {
        let _ = PostMessageW(Some(hwnd), WM_APP_BG_WAKE, WPARAM(0), LPARAM(0));
    }
}

unsafe extern "system" fn child_wnd_proc(
    hwnd: HWND,
    msg: u32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    DefWindowProcW(hwnd, msg, wparam, lparam)
}

unsafe extern "system" fn main_wnd_proc(
    hwnd: HWND,
    msg: u32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    match msg {
        0x0086 => {
            if !IsIconic(hwnd).as_bool() {
                return LRESULT(1);
            }
            DefWindowProcW(hwnd, msg, wparam, lparam)
        }
        WM_NCCALCSIZE => {
            if wparam.0 != 0 {
                let ptr = GetWindowLongPtrW(hwnd, GWLP_USERDATA) as *mut FrameMeta;
                let (fs, zen) = if ptr.is_null() {
                    (false, false)
                } else {
                    ((*ptr).is_fullscreen, (*ptr).is_zen)
                };
                if IsZoomed(hwnd).as_bool() && !fs {
                    let params = &mut *(lparam.0 as *mut NCCALCSIZE_PARAMS);
                    let mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                    let mut mi = MONITORINFO {
                        cbSize: size_of::<MONITORINFO>() as u32,
                        ..Default::default()
                    };
                    if GetMonitorInfoW(mon, &mut mi).as_bool() {
                        let mut work = mi.rcWork;
                        if work == mi.rcMonitor && work.bottom > work.top + 100 {
                            work.bottom -= 1;
                        }
                        params.rgrc[0] = work;
                    }
                }
                let _ = zen;
                return LRESULT(0);
            }
            DefWindowProcW(hwnd, msg, wparam, lparam)
        }
        WM_GETMINMAXINFO => {
            let mmi = &mut *(lparam.0 as *mut MINMAXINFO);
            let scale = get_dpi_scale(hwnd);
            mmi.ptMinTrackSize = POINT {
                x: (380.0 * scale).round() as i32,
                y: (240.0 * scale).round() as i32,
            };
            let mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            let mut mi = MONITORINFO {
                cbSize: size_of::<MONITORINFO>() as u32,
                ..Default::default()
            };
            if GetMonitorInfoW(mon, &mut mi).as_bool() {
                mmi.ptMaxPosition.x = mi.rcWork.left - mi.rcMonitor.left;
                mmi.ptMaxPosition.y = mi.rcWork.top - mi.rcMonitor.top;
                mmi.ptMaxSize.x = mi.rcWork.right - mi.rcWork.left;
                mmi.ptMaxSize.y = mi.rcWork.bottom - mi.rcWork.top;
                let mon_w = (mi.rcMonitor.right - mi.rcMonitor.left).max(1920);
                let mon_h = (mi.rcMonitor.bottom - mi.rcMonitor.top).max(1080);
                mmi.ptMaxTrackSize.x = mmi.ptMaxTrackSize.x.max(mon_w + 128);
                mmi.ptMaxTrackSize.y = mmi.ptMaxTrackSize.y.max(mon_h + 128);
            }
            LRESULT(0)
        }
        WM_NCHITTEST => {
            let ptr = GetWindowLongPtrW(hwnd, GWLP_USERDATA) as *mut FrameMeta;
            let (fs, zen) = if ptr.is_null() {
                (false, false)
            } else {
                ((*ptr).is_fullscreen, (*ptr).is_zen)
            };
            if fs || zen || IsZoomed(hwnd).as_bool() {
                return LRESULT(HTCLIENT as isize);
            }
            let x = (lparam.0 & 0xFFFF) as i16 as i32;
            let y = ((lparam.0 >> 16) & 0xFFFF) as i16 as i32;
            let mut rc = RECT::default();
            let _ = GetWindowRect(hwnd, &mut rc);
            let border = (5.0 * get_dpi_scale(hwnd)).round().clamp(4.0, 9.0) as i32;
            let on_left = x >= rc.left && x < rc.left + border;
            let on_right = x <= rc.right && x > rc.right - border;
            let on_top = y >= rc.top && y < rc.top + border;
            let on_bottom = y <= rc.bottom && y > rc.bottom - border;

            let hit = match (on_left, on_right, on_top, on_bottom) {
                (true, _, true, _) => HTTOPLEFT,
                (_, true, true, _) => HTTOPRIGHT,
                (true, _, _, true) => HTBOTTOMLEFT,
                (_, true, _, true) => HTBOTTOMRIGHT,
                (true, _, _, _) => HTLEFT,
                (_, true, _, _) => HTRIGHT,
                (_, _, true, _) => HTTOP,
                (_, _, _, true) => HTBOTTOM,
                _ => HTCLIENT,
            };
            LRESULT(hit as isize)
        }
        WM_ERASEBKGND => {
            let ptr = GetWindowLongPtrW(hwnd, GWLP_USERDATA) as *mut FrameMeta;
            let colorref = if ptr.is_null() { 0x0012_0D0B } else { (*ptr).canvas_colorref };
            let hdc = HDC(wparam.0 as *mut c_void);
            let mut rc = RECT::default();
            let _ = GetClientRect(hwnd, &mut rc);
            let brush: HBRUSH = CreateSolidBrush(windows::Win32::Foundation::COLORREF(colorref));
            let _ = FillRect(hdc, &rc, brush);
            let _ = DeleteObject(brush.into());
            LRESULT(1)
        }
        WM_PAINT => {
            let mut ps = PAINTSTRUCT::default();
            let _ = BeginPaint(hwnd, &mut ps);
            let _ = EndPaint(hwnd, &ps);
            LRESULT(0)
        }
        WM_SIZE => {
            const SIZE_MINIMIZED_VAL: usize = 1;
            if wparam.0 == SIZE_MINIMIZED_VAL || IsIconic(hwnd).as_bool() {
                push_window_event(hwnd, WindowEvent::Minimized);
                return LRESULT(0);
            }
            let ptr = GetWindowLongPtrW(hwnd, GWLP_USERDATA) as *mut FrameMeta;
            if !ptr.is_null() {
                let meta = &*ptr;
                let (cw, ch) = update_chrome_host_bounds(
                    hwnd,
                    meta.chrome_host,
                    meta.is_fullscreen,
                    meta.is_zen,
                );
                if cw >= 16 && ch >= 16 {
                    push_window_event(hwnd, WindowEvent::Resized(cw, ch));
                }
            }
            LRESULT(0)
        }
        WM_MOVE => {
            if !IsIconic(hwnd).as_bool() {
                push_window_event(hwnd, WindowEvent::Moved);
            }
            LRESULT(0)
        }
        WM_DPICHANGED => {
            let suggested = &*(lparam.0 as *const RECT);
            let _ = SetWindowPos(
                hwnd,
                None,
                suggested.left,
                suggested.top,
                suggested.right - suggested.left,
                suggested.bottom - suggested.top,
                SWP_NOZORDER | SWP_NOACTIVATE,
            );
            push_window_event(hwnd, WindowEvent::DpiChanged);
            LRESULT(0)
        }
        WM_TIMER => {
            push_window_event(hwnd, WindowEvent::Timer(wparam.0));
            LRESULT(0)
        }
        WM_APP_DRAIN => {
            drain_pending_events(hwnd);
            LRESULT(0)
        }
        WM_APP_BG_WAKE => {
            push_window_event(hwnd, WindowEvent::BgWake);
            LRESULT(0)
        }
        WM_APP_ACTIVATE => {
            push_window_event(hwnd, WindowEvent::TrayRestore);
            LRESULT(0)
        }
        WM_APP_TRAY => {
            let sub = (lparam.0 & 0xFFFF) as u32;
            if sub == WM_LBUTTONDBLCLK {
                push_window_event(hwnd, WindowEvent::TrayRestore);
            } else if sub == WM_RBUTTONUP {
                let mut pt = POINT::default();
                if GetCursorPos(&mut pt).is_ok() {
                    if let Ok(menu) = CreatePopupMenu() {
                        let show_w = to_wide("Tampilkan YouDeck");
                        let exit_w = to_wide("Keluar YouDeck");
                        let _ = AppendMenuW(menu, MF_STRING, IDM_TRAY_SHOW, PCWSTR(show_w.as_ptr()));
                        let _ = AppendMenuW(menu, MF_STRING, IDM_TRAY_EXIT, PCWSTR(exit_w.as_ptr()));
                        let _ = SetForegroundWindow(hwnd);
                        let _ = TrackPopupMenu(
                            menu,
                            TPM_LEFTALIGN | TPM_BOTTOMALIGN,
                            pt.x,
                            pt.y,
                            Some(0),
                            hwnd,
                            None,
                        );
                        let _ = PostMessageW(Some(hwnd), WM_NULL, WPARAM(0), LPARAM(0));
                        let _ = DestroyMenu(menu);
                    }
                }
            }
            LRESULT(0)
        }
        WM_COMMAND => {
            let id = wparam.0 & 0xFFFF;
            if id == IDM_TRAY_SHOW {
                push_window_event(hwnd, WindowEvent::TrayRestore);
                return LRESULT(0);
            } else if id == IDM_TRAY_EXIT {
                push_window_event(hwnd, WindowEvent::TrayExit);
                return LRESULT(0);
            }
            DefWindowProcW(hwnd, msg, wparam, lparam)
        }
        WM_CLOSE => {
            push_window_event(hwnd, WindowEvent::CloseRequested);
            LRESULT(0)
        }
        WM_DESTROY => {
            remove_tray_icon(hwnd);
            PostQuitMessage(0);
            LRESULT(0)
        }
        WM_NCDESTROY => {
            let ptr = SetWindowLongPtrW(hwnd, GWLP_USERDATA, 0) as *mut FrameMeta;
            if !ptr.is_null() {
                drop(Box::from_raw(ptr));
            }
            DefWindowProcW(hwnd, msg, wparam, lparam)
        }
        _ => {
            let tb_msg = TASKBAR_CREATED_MSG.load(Ordering::Relaxed);
            if tb_msg != 0 && msg == tb_msg {
                push_window_event(hwnd, WindowEvent::TaskbarCreated);
                return LRESULT(0);
            }
            DefWindowProcW(hwnd, msg, wparam, lparam)
        }
    }
}

unsafe extern "system" fn popup_wnd_proc(
    hwnd: HWND,
    msg: u32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    match msg {
        WM_SIZE => {
            let ptr = GetWindowLongPtrW(hwnd, GWLP_USERDATA) as *const ICoreWebView2ControllerBox;
            if !ptr.is_null() {
                let mut rc = RECT::default();
                let _ = GetClientRect(hwnd, &mut rc);
                let _ = (*ptr).controller.SetBounds(rc);
            }
            LRESULT(0)
        }
        WM_MOVE => {
            let ptr = GetWindowLongPtrW(hwnd, GWLP_USERDATA) as *const ICoreWebView2ControllerBox;
            if !ptr.is_null() {
                let _ = (*ptr).controller.NotifyParentWindowPositionChanged();
            }
            LRESULT(0)
        }
        WM_CLOSE => {
            let _ = DestroyWindow(hwnd);
            LRESULT(0)
        }
        WM_NCDESTROY => {
            let ptr = SetWindowLongPtrW(hwnd, GWLP_USERDATA, 0) as *mut ICoreWebView2ControllerBox;
            if !ptr.is_null() {
                let _ = (*ptr).controller.Close();
                drop(Box::from_raw(ptr));
            }
            DefWindowProcW(hwnd, msg, wparam, lparam)
        }
        _ => DefWindowProcW(hwnd, msg, wparam, lparam),
    }
}

#[repr(C)]
pub struct ICoreWebView2ControllerBox {
    pub controller: webview2_com::Microsoft::Web::WebView2::Win32::ICoreWebView2Controller,
}

pub fn attach_popup_controller(
    popup_hwnd: HWND,
    controller: webview2_com::Microsoft::Web::WebView2::Win32::ICoreWebView2Controller,
) {
    unsafe {
        if !IsWindow(Some(popup_hwnd)).as_bool() {
            let _ = controller.Close();
            return;
        }
        let mut rc = RECT::default();
        let _ = GetClientRect(popup_hwnd, &mut rc);
        let _ = controller.SetBounds(rc);
        let _ = controller.SetIsVisible(true);
        let boxed = Box::new(ICoreWebView2ControllerBox { controller });
        SetWindowLongPtrW(popup_hwnd, GWLP_USERDATA, Box::into_raw(boxed) as isize);
    }
}
