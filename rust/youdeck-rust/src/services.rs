use crate::settings::APP_VERSION;
use serde::Serialize;
use serde_json::{json, Value};
use std::collections::{HashMap, HashSet};
use std::mem::size_of;
use std::time::{Duration, Instant};
use windows::Win32::Foundation::{CloseHandle, FILETIME, HANDLE};
use windows::Win32::System::Diagnostics::ToolHelp::{
    CreateToolhelp32Snapshot, Process32FirstW, Process32NextW, PROCESSENTRY32W, TH32CS_SNAPPROCESS,
};
use windows::Win32::System::ProcessStatus::{
    EmptyWorkingSet, GetProcessMemoryInfo, PROCESS_MEMORY_COUNTERS,
};
use windows::Win32::System::Threading::{
    GetProcessTimes, OpenProcess, PROCESS_QUERY_LIMITED_INFORMATION, PROCESS_SET_QUOTA,
    PROCESS_VM_READ,
};

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum PopupAction {
    OpenAuthPopup,
    NavigateMainWindow,
    OpenExternalBrowser,
    Ignore,
}

const GOOGLE_AUTH_HOSTS: &[&str] = &[
    "accounts.google.com",
    "accounts.youtube.com",
    "myaccount.google.com",
    "consent.google.com",
    "consent.youtube.com",
    "ogs.google.com",
    "gds.google.com",
];

const YOUTUBE_APP_HOSTS: &[&str] = &[
    "youtube.com",
    "www.youtube.com",
    "m.youtube.com",
    "music.youtube.com",
    "studio.youtube.com",
    "youtu.be",
];

pub fn extract_url_host(url: &str) -> Option<String> {
    let trimmed = url.trim();
    let rest = trimmed
        .strip_prefix("https://")
        .or_else(|| trimmed.strip_prefix("http://"))?;
    let host_port = rest.split(['/', '?', '#']).next()?;
    let host = host_port.split(':').next()?.trim();
    if host.is_empty() {
        None
    } else {
        Some(host.to_ascii_lowercase())
    }
}

pub fn is_google_auth_host(host: &str) -> bool {
    let h = host.trim().to_ascii_lowercase();
    GOOGLE_AUTH_HOSTS.iter().any(|&a| a == h)
}

pub fn is_youtube_app_host(host: &str) -> bool {
    let h = host.trim().to_ascii_lowercase();
    YOUTUBE_APP_HOSTS.iter().any(|&a| a == h)
}

pub fn classify_new_window(target_url: &str, source_url: &str, in_auth_chain: bool) -> PopupAction {
    let source_host = extract_url_host(source_url).unwrap_or_default();
    let trimmed = target_url.trim();
    if trimmed.is_empty() {
        return PopupAction::Ignore;
    }
    if trimmed.eq_ignore_ascii_case("about:blank") {
        return if in_auth_chain || is_google_auth_host(&source_host) {
            PopupAction::OpenAuthPopup
        } else {
            PopupAction::Ignore
        };
    }

    let Some(target_host) = extract_url_host(trimmed) else {
        return PopupAction::Ignore;
    };

    if is_google_auth_host(&target_host) {
        return PopupAction::OpenAuthPopup;
    }
    if is_youtube_app_host(&target_host) {
        return PopupAction::NavigateMainWindow;
    }
    if in_auth_chain || is_google_auth_host(&source_host) {
        return PopupAction::OpenAuthPopup;
    }
    PopupAction::OpenExternalBrowser
}

#[derive(Debug, Clone, Copy, Default, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ProcessTelemetry {
    pub ram_mb: f64,
    pub cpu_percent: f32,
    pub process_count: usize,
}

pub struct TelemetryMonitor {
    self_pid: u32,
    logical_cpus: usize,
    last_sample_time: Instant,
    last_cpu_100ns: u64,
    has_prev_cpu: bool,
    pub latest: ProcessTelemetry,
}

impl Default for TelemetryMonitor {
    fn default() -> Self {
        Self::new()
    }
}

impl TelemetryMonitor {
    pub fn new() -> Self {
        let cpus = std::thread::available_parallelism()
            .map(|n| n.get())
            .unwrap_or(1)
            .max(1);
        Self {
            self_pid: std::process::id(),
            logical_cpus: cpus,
            last_sample_time: Instant::now(),
            last_cpu_100ns: 0,
            has_prev_cpu: false,
            latest: ProcessTelemetry {
                ram_mb: 0.0,
                cpu_percent: 0.0,
                process_count: 1,
            },
        }
    }

    pub fn sample(&mut self, extra_root_pid: u32) -> ProcessTelemetry {
        let now = Instant::now();
        let mut roots = vec![self.self_pid];
        if extra_root_pid > 0 {
            roots.push(extra_root_pid);
        }
        let pids = collect_process_trees(&roots);
        let mut total_ws: u64 = 0;
        let mut total_cpu_100ns: u64 = 0;

        for &pid in &pids {
            unsafe {
                let handle = OpenProcess(
                    PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_VM_READ,
                    false,
                    pid,
                )
                .or_else(|_| OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid));
                let Ok(h) = handle else {
                    continue;
                };

                let mut pmc = PROCESS_MEMORY_COUNTERS {
                    cb: size_of::<PROCESS_MEMORY_COUNTERS>() as u32,
                    ..Default::default()
                };
                if GetProcessMemoryInfo(h, &mut pmc, pmc.cb).is_ok() {
                    total_ws = total_ws.saturating_add(pmc.WorkingSetSize as u64);
                }

                let mut c = FILETIME::default();
                let mut e = FILETIME::default();
                let mut k = FILETIME::default();
                let mut u = FILETIME::default();
                if GetProcessTimes(h, &mut c, &mut e, &mut k, &mut u).is_ok() {
                    let ks = ((k.dwHighDateTime as u64) << 32) | (k.dwLowDateTime as u64);
                    let us = ((u.dwHighDateTime as u64) << 32) | (u.dwLowDateTime as u64);
                    total_cpu_100ns = total_cpu_100ns.saturating_add(ks).saturating_add(us);
                }

                let _ = CloseHandle(h);
            }
        }

        let elapsed = now.duration_since(self.last_sample_time).as_secs_f64();
        let cpu_pct = if self.has_prev_cpu && elapsed > 0.05 && total_cpu_100ns >= self.last_cpu_100ns
        {
            let delta = (total_cpu_100ns - self.last_cpu_100ns) as f64 / 10_000_000.0;
            ((delta / (elapsed * self.logical_cpus as f64)) * 100.0).clamp(0.0, 100.0) as f32
        } else {
            self.latest.cpu_percent
        };

        self.last_sample_time = now;
        self.last_cpu_100ns = total_cpu_100ns;
        self.has_prev_cpu = true;
        self.latest = ProcessTelemetry {
            ram_mb: total_ws as f64 / (1024.0 * 1024.0),
            cpu_percent: cpu_pct,
            process_count: pids.len().max(1),
        };
        self.latest
    }
}

pub fn trim_process_tree_memory(extra_root_pid: u32) {
    let mut roots = vec![std::process::id()];
    if extra_root_pid > 0 {
        roots.push(extra_root_pid);
    }
    for pid in collect_process_trees(&roots) {
        unsafe {
            if let Ok(h) = OpenProcess(
                PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_SET_QUOTA,
                false,
                pid,
            ) {
                let _ = EmptyWorkingSet(h);
                let _ = CloseHandle(h);
            }
        }
    }
}

fn collect_process_trees(roots: &[u32]) -> Vec<u32> {
    let mut children: HashMap<u32, Vec<u32>> = HashMap::new();
    unsafe {
        let Ok(snap) = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0) else {
            return roots.to_vec();
        };
        let mut entry = PROCESSENTRY32W {
            dwSize: size_of::<PROCESSENTRY32W>() as u32,
            ..Default::default()
        };
        if Process32FirstW(snap, &mut entry).is_ok() {
            loop {
                children
                    .entry(entry.th32ParentProcessID)
                    .or_default()
                    .push(entry.th32ProcessID);
                if Process32NextW(snap, &mut entry).is_err() {
                    break;
                }
            }
        }
        let _ = CloseHandle(HANDLE(snap.0));
    }

    let mut out = Vec::new();
    let mut seen = HashSet::new();
    let mut stack = roots.to_vec();
    while let Some(pid) = stack.pop() {
        if !seen.insert(pid) {
            continue;
        }
        out.push(pid);
        if let Some(kids) = children.get(&pid) {
            for &k in kids {
                stack.push(k);
            }
        }
    }
    out
}

pub fn parse_semver_tuple(raw: &str) -> Option<(u32, u32, u32)> {
    let cleaned = raw.trim().trim_start_matches(['v', 'V']);
    let main = cleaned.split(['-', '+']).next().unwrap_or(cleaned);
    let mut parts = main.split('.');
    let maj = parts.next()?.parse::<u32>().ok()?;
    let min = parts.next().unwrap_or("0").parse::<u32>().ok()?;
    let pat = parts.next().unwrap_or("0").parse::<u32>().ok()?;
    Some((maj, min, pat))
}

pub fn is_newer_version(latest: &str, current: &str) -> bool {
    match (parse_semver_tuple(latest), parse_semver_tuple(current)) {
        (Some(l), Some(c)) => l > c,
        _ => false,
    }
}

pub fn fetch_synced_lyrics(title: &str, artist: &str) -> Value {
    let clean_title = title.trim();
    let clean_artist = artist.trim();
    if clean_title.is_empty()
        || clean_title.eq_ignore_ascii_case("YouDeck")
        || clean_title.eq_ignore_ascii_case("YouTube")
        || clean_title.eq_ignore_ascii_case("YouTube Music")
    {
        return json!({
            "ok": false,
            "found": false,
            "error": "Putar lagu atau video terlebih dahulu untuk mencari lirik."
        });
    }

    let client = reqwest::blocking::Client::builder()
        .user_agent("YouDeck/4.0.0")
        .timeout(Duration::from_secs(6))
        .build()
        .unwrap_or_else(|_| reqwest::blocking::Client::new());

    let query = if clean_artist.is_empty() {
        clean_title.to_string()
    } else {
        format!("{clean_title} {clean_artist}")
    };
    let encoded_q = url_encode(&query);
    let url = format!("https://lrclib.net/api/search?q={encoded_q}");
    let Ok(resp) = client.get(&url).send() else {
        return json!({ "ok": false, "found": false, "error": "Gagal menghubungi LrcLib" });
    };
    if !resp.status().is_success() {
        let code = resp.status().as_u16();
        return json!({
            "ok": false,
            "found": false,
            "error": format!("LrcLib mengembalikan HTTP {code}")
        });
    }
    let Ok(arr) = resp.json::<Value>() else {
        return json!({ "ok": false, "found": false, "error": "Respon lirik tidak valid" });
    };
    let Some(items) = arr.as_array() else {
        return json!({ "ok": false, "found": false, "error": "Lirik tidak ditemukan di LrcLib" });
    };
    // Prefer first result with synced LRC lyrics, then fallback to first plain lyrics.
    let best = items
        .iter()
        .find(|it| {
            it.get("syncedLyrics")
                .and_then(Value::as_str)
                .map(|s| !s.trim().is_empty())
                .unwrap_or(false)
        })
        .or_else(|| {
            items.iter().find(|it| {
                it.get("plainLyrics")
                    .and_then(Value::as_str)
                    .map(|s| !s.trim().is_empty())
                    .unwrap_or(false)
            })
        });
    let Some(chosen) = best else {
        return json!({ "ok": false, "found": false, "error": "Lirik tidak ditemukan di LrcLib" });
    };
    let synced = chosen.get("syncedLyrics").and_then(Value::as_str).unwrap_or("");
    let plain = chosen.get("plainLyrics").and_then(Value::as_str).unwrap_or("");
    let found = !synced.trim().is_empty() || !plain.trim().is_empty();
    json!({
        "ok": found,
        "found": found,
        "trackName": chosen.get("trackName").and_then(Value::as_str).unwrap_or(clean_title),
        "artistName": chosen.get("artistName").and_then(Value::as_str).unwrap_or(clean_artist),
        "syncedLyrics": synced,
        "plainLyrics": plain,
    })
}

pub fn check_latest_release() -> Value {
    let client = reqwest::blocking::Client::builder()
        .user_agent("YouDeck/4.0.0")
        .timeout(Duration::from_secs(6))
        .build()
        .unwrap_or_else(|_| reqwest::blocking::Client::new());
    let Ok(resp) = client
        .get("https://api.github.com/repos/Ceyhee/YouDeck/releases/latest")
        .send()
    else {
        let msg = "Tidak dapat menghubungi GitHub Releases";
        return json!({ "ok": false, "message": msg, "error": msg });
    };
    let status = resp.status();
    if !status.is_success() {
        let msg = if status.as_u16() == 403 {
            "Batas permintaan GitHub API tercapai (HTTP 403). Coba lagi nanti.".to_string()
        } else {
            format!("GitHub Releases mengembalikan HTTP {}", status.as_u16())
        };
        return json!({ "ok": false, "message": msg, "error": msg });
    }
    let Ok(val) = resp.json::<Value>() else {
        let msg = "Data rilis tidak valid";
        return json!({ "ok": false, "message": msg, "error": msg });
    };
    let tag = val.get("tag_name").and_then(Value::as_str).unwrap_or("");
    if tag.trim().is_empty() {
        let msg = "Tag rilis terbaru tidak ditemukan pada respons GitHub";
        return json!({ "ok": false, "message": msg, "error": msg });
    }
    let html_url = val
        .get("html_url")
        .and_then(Value::as_str)
        .unwrap_or("https://github.com/Ceyhee/YouDeck/releases");
    let has_update = is_newer_version(tag, APP_VERSION);
    json!({
        "ok": true,
        "latestTag": tag,
        "currentVersion": APP_VERSION,
        "hasUpdate": has_update,
        "url": html_url,
    })
}

fn url_encode(s: &str) -> String {
    let mut out = String::with_capacity(s.len() * 2);
    for b in s.as_bytes() {
        match b {
            b'A'..=b'Z' | b'a'..=b'z' | b'0'..=b'9' | b'-' | b'_' | b'.' | b'~' => {
                out.push(*b as char);
            }
            b' ' => out.push_str("%20"),
            _ => out.push_str(&format!("%{b:02X}")),
        }
    }
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn url_policy_keeps_google_auth_in_popup_and_youtube_inside() {
        assert_eq!(
            classify_new_window("https://accounts.google.com/v3/signin", "https://www.youtube.com", false),
            PopupAction::OpenAuthPopup
        );
        assert_eq!(
            classify_new_window("https://www.youtube.com/watch?v=dQw4w9WgXcQ", "https://www.youtube.com", false),
            PopupAction::NavigateMainWindow
        );
        assert_eq!(
            classify_new_window("https://example.com/article", "https://www.youtube.com", false),
            PopupAction::OpenExternalBrowser
        );
    }

    #[test]
    fn semver_update_comparison_handles_older_equal_and_newer() {
        assert!(is_newer_version("v4.0.1", "4.0.0"));
        assert!(is_newer_version("v4.1.0", "4.0.0"));
        assert!(is_newer_version("5.0.0", "4.0.0"));
        assert!(!is_newer_version("v4.0.0", "4.0.0"));
        assert!(!is_newer_version("v3.9.9", "4.0.0"));
        assert!(!is_newer_version("", "4.0.0"));
    }
}
