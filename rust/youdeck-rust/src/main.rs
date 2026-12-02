#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

mod extensions;
mod scripts;
mod self_check;
mod services;
mod settings;
mod webview_host;
mod win32_window;

use std::path::PathBuf;
use windows::Win32::System::Com::{CoInitializeEx, CoUninitialize, COINIT_APARTMENTTHREADED};
use windows::Win32::System::Console::{AttachConsole, ATTACH_PARENT_PROCESS};

use crate::settings::{resolve_data_dir, resolve_palette, AppSettings};
use crate::webview_host::AppController;
use crate::win32_window::{
    clamp_bounds_on_screen, clear_window_event_handlers, create_main_window_pair,
    enable_per_monitor_dpi_v2, register_window_classes, run_message_loop, SingleInstanceGuard,
};

struct CliArgs {
    isolated: bool,
    self_check: bool,
    self_check_log: Option<PathBuf>,
    stability_test: bool,
    stability_log: Option<PathBuf>,
    open_panel: Option<String>,
    capture_shot: Option<PathBuf>,
    capture_mini: bool,
    window_size: Option<(i32, i32)>,
}

fn parse_window_size(raw: &str) -> Option<(i32, i32)> {
    let (w_s, h_s) = raw.split_once(['x', 'X'])?;
    let w: i32 = w_s.trim().parse().ok()?;
    let h: i32 = h_s.trim().parse().ok()?;
    Some((w.clamp(380, 3840), h.clamp(240, 2160)))
}

fn parse_cli() -> CliArgs {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let mut cli = CliArgs {
        isolated: false,
        self_check: false,
        self_check_log: None,
        stability_test: false,
        stability_log: None,
        open_panel: None,
        capture_shot: None,
        capture_mini: false,
        window_size: None,
    };
    let mut i = 0;
    while i < args.len() {
        match args[i].as_str() {
            "--isolated" => cli.isolated = true,
            "--self-check" => cli.self_check = true,
            "--self-check-log" => {
                if let Some(next) = args.get(i + 1) {
                    cli.self_check_log = Some(PathBuf::from(next));
                    i += 1;
                }
            }
            "--stability-test" => cli.stability_test = true,
            "--stability-log" => {
                if let Some(next) = args.get(i + 1) {
                    cli.stability_log = Some(PathBuf::from(next));
                    i += 1;
                }
            }
            "--open-panel" => {
                if let Some(next) = args.get(i + 1) {
                    cli.open_panel = Some(next.clone());
                    i += 1;
                }
            }
            "--capture-shot" => {
                if let Some(next) = args.get(i + 1) {
                    cli.capture_shot = Some(PathBuf::from(next));
                    i += 1;
                }
            }
            "--capture-mini" => cli.capture_mini = true,
            "--window-size" => {
                if let Some(next) = args.get(i + 1) {
                    cli.window_size = parse_window_size(next);
                    i += 1;
                }
            }
            _ => {}
        }
        i += 1;
    }
    cli
}

fn install_panic_hook() {
    std::panic::set_hook(Box::new(|info| {
        let msg = if let Some(s) = info.payload().downcast_ref::<&str>() {
            (*s).to_string()
        } else if let Some(s) = info.payload().downcast_ref::<String>() {
            s.clone()
        } else {
            "unknown panic payload".to_string()
        };
        let loc = info
            .location()
            .map(|l| format!("{}:{}:{}", l.file(), l.line(), l.column()))
            .unwrap_or_else(|| "unknown".to_string());
        let line = format!("YouDeck panic at {loc}: {msg}\n");
        let temp_log = std::env::temp_dir().join("youdeck-rust-crash.log");
        let _ = std::fs::write(&temp_log, &line);
        if let Ok(exe) = std::env::current_exe() {
            if let Some(dir) = exe.parent() {
                let data_dir = dir.join("Data");
                if data_dir.is_dir() {
                    let _ = std::fs::write(data_dir.join("crash.log"), &line);
                }
            }
        }
    }));
}

fn main() {
    install_panic_hook();
    let cli = parse_cli();
    if cli.self_check || cli.stability_test {
        unsafe {
            let _ = AttachConsole(ATTACH_PARENT_PROCESS);
        }
    }

    unsafe {
        let _ = CoInitializeEx(None, COINIT_APARTMENTTHREADED);
    }
    enable_per_monitor_dpi_v2();

    if let Err(err) = register_window_classes() {
        eprintln!("YouDeck init error: {err}");
        unsafe { CoUninitialize() };
        std::process::exit(1);
    }

    if cli.self_check {
        let code = self_check::run_self_check(cli.self_check_log);
        unsafe { CoUninitialize() };
        std::process::exit(code);
    }

    if cli.stability_test {
        let code = self_check::run_stability_test(cli.stability_log);
        unsafe { CoUninitialize() };
        std::process::exit(code);
    }

    let Some(_instance_guard) = SingleInstanceGuard::try_acquire(cli.isolated) else {
        unsafe { CoUninitialize() };
        return;
    };

    let data_dir = resolve_data_dir(cli.isolated);
    let settings = AppSettings::load(&data_dir);
    let mut bounds = clamp_bounds_on_screen(settings.window.as_ref());
    if let Some((w, h)) = cli.window_size {
        bounds.width = w;
        bounds.height = h;
        bounds.is_maximized = false;
    }
    let pal = resolve_palette(&settings.appearance);

    let win_pair = match create_main_window_pair("YouDeck v4.0.0", &bounds, &pal.canvas_hex, pal.is_light) {
        Ok(w) => w,
        Err(e) => {
            eprintln!("Window error: {e}");
            unsafe { CoUninitialize() };
            std::process::exit(1);
        }
    };

    let controller = match AppController::start(
        data_dir,
        win_pair,
        settings,
        cli.open_panel,
        cli.capture_shot,
        cli.capture_mini,
        bounds.is_maximized,
    ) {
        Ok(c) => c,
        Err(e) => {
            eprintln!("WebView2 host startup error: {e}");
            clear_window_event_handlers();
            unsafe { CoUninitialize() };
            std::process::exit(1);
        }
    };

    run_message_loop();
    clear_window_event_handlers();
    drop(controller);
    unsafe { CoUninitialize() };
}
