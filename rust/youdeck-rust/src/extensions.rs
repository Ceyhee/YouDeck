use serde_json::Value;
use std::collections::HashMap;
use std::fs;
use std::io::Cursor;
use std::path::{Path, PathBuf};
use zip::ZipArchive;

const YT_ADBLOCK_MANIFEST: &[u8] =
    include_bytes!("../../../src/YouDeck/extensions/yt-adblock/manifest.json");
const YT_ADBLOCK_RULES: &[u8] =
    include_bytes!("../../../src/YouDeck/extensions/yt-adblock/rules.json");
const UBOL_ARCHIVE_BYTES: &[u8] =
    include_bytes!("../../../src/YouDeck/extensions/ublock-origin-lite.zip");

const UBOL_VERSION_MARKER: &str = "ubol-archive-len-v4";

#[derive(Debug, Clone)]
pub struct DiscoveredExtension {
    pub name: String,
    pub directory_path: PathBuf,
    #[allow(dead_code)]
    pub is_built_in: bool,
    #[allow(dead_code)]
    pub is_ubol: bool,
}

pub fn prepare_and_discover_extensions(
    data_dir: &Path,
    user_data_folder: &Path,
) -> Vec<DiscoveredExtension> {
    let mut results = Vec::new();
    let unpacked_root = user_data_folder.join("unpacked-extensions");
    let adblock_dir = unpacked_root.join("yt-adblock");
    let ubol_dir = unpacked_root.join("ublock-origin-lite");
    let custom_dir = data_dir.join("Extensions");
    let _ = fs::create_dir_all(&custom_dir);

    if ensure_built_in_adblock(&adblock_dir).is_ok() {
        if let Some(name) = read_mv3_manifest_name(&adblock_dir) {
            results.push(DiscoveredExtension {
                name,
                directory_path: adblock_dir,
                is_built_in: true,
                is_ubol: false,
            });
        }
    }

    if ensure_unpacked_ubol(&ubol_dir).is_ok() {
        if let Some(name) = read_mv3_manifest_name(&ubol_dir) {
            results.push(DiscoveredExtension {
                name,
                directory_path: ubol_dir,
                is_built_in: true,
                is_ubol: true,
            });
        }
    }

    if let Ok(entries) = fs::read_dir(&custom_dir) {
        let mut custom_paths: Vec<PathBuf> = entries
            .flatten()
            .filter(|e| e.path().is_dir())
            .map(|e| e.path())
            .collect();
        custom_paths.sort();
        for dir in custom_paths {
            if let Some(name) = read_mv3_manifest_name(&dir) {
                results.push(DiscoveredExtension {
                    name,
                    directory_path: dir,
                    is_built_in: false,
                    is_ubol: false,
                });
            }
        }
    }

    results
}

fn ensure_built_in_adblock(target_dir: &Path) -> Result<(), String> {
    fs::create_dir_all(target_dir).map_err(|e| format!("Gagal mkdir yt-adblock: {e}"))?;
    fs::write(target_dir.join("manifest.json"), YT_ADBLOCK_MANIFEST)
        .map_err(|e| format!("Gagal write manifest yt-adblock: {e}"))?;
    fs::write(target_dir.join("rules.json"), YT_ADBLOCK_RULES)
        .map_err(|e| format!("Gagal write rules yt-adblock: {e}"))?;
    Ok(())
}

fn ensure_unpacked_ubol(target_dir: &Path) -> Result<(), String> {
    let marker_path = target_dir.join(".youdeck-marker");
    let manifest_path = target_dir.join("manifest.json");
    let expected_marker = format!("{UBOL_VERSION_MARKER}:{}", UBOL_ARCHIVE_BYTES.len());
    if manifest_path.is_file() {
        if let Ok(existing) = fs::read_to_string(&marker_path) {
            if existing.trim() == expected_marker {
                return Ok(());
            }
        }
    }

    if target_dir.exists() {
        let _ = fs::remove_dir_all(target_dir);
    }
    fs::create_dir_all(target_dir).map_err(|e| format!("Gagal mkdir uBOL: {e}"))?;

    let cursor = Cursor::new(UBOL_ARCHIVE_BYTES);
    let mut archive = ZipArchive::new(cursor).map_err(|e| format!("Zip uBOL rusak: {e}"))?;

    // Check if archive has a single wrapping root directory
    let prefix_to_strip = detect_common_root_prefix(&mut archive);

    for i in 0..archive.len() {
        let mut file = archive
            .by_index(i)
            .map_err(|e| format!("Zip entry error: {e}"))?;
        let raw_name = file.name().replace('\\', "/");
        let rel = if let Some(prefix) = &prefix_to_strip {
            raw_name.strip_prefix(prefix).unwrap_or(&raw_name)
        } else {
            &raw_name
        };
        let rel = rel.trim_start_matches('/');
        if rel.is_empty() || rel.contains("..") {
            continue;
        }
        let out_path = target_dir.join(rel);
        if file.is_dir() {
            let _ = fs::create_dir_all(&out_path);
        } else {
            if let Some(parent) = out_path.parent() {
                let _ = fs::create_dir_all(parent);
            }
            let mut out_file =
                fs::File::create(&out_path).map_err(|e| format!("Create file uBOL: {e}"))?;
            std::io::copy(&mut file, &mut out_file)
                .map_err(|e| format!("Extract file uBOL: {e}"))?;
        }
    }

    let _ = fs::write(&marker_path, expected_marker);
    Ok(())
}

fn detect_common_root_prefix(archive: &mut ZipArchive<Cursor<&[u8]>>) -> Option<String> {
    let mut top_components = Vec::new();
    for i in 0..archive.len() {
        if let Ok(f) = archive.by_index(i) {
            let clean = f.name().replace('\\', "/");
            if clean == "manifest.json" {
                return None;
            }
            if let Some((first, _)) = clean.split_once('/') {
                top_components.push(first.to_string());
            }
        }
    }
    let first = top_components.first()?.clone();
    if top_components.iter().all(|c| c == &first) {
        Some(format!("{first}/"))
    } else {
        None
    }
}

pub fn read_mv3_manifest_name(ext_dir: &Path) -> Option<String> {
    let manifest_raw = fs::read_to_string(ext_dir.join("manifest.json")).ok()?;
    let val: Value = serde_json::from_str(&manifest_raw).ok()?;
    if val.get("manifest_version").and_then(Value::as_i64) != Some(3) {
        return None;
    }
    let default_locale = val.get("default_locale").and_then(Value::as_str);
    let raw_name = val.get("name").and_then(Value::as_str).unwrap_or("");
    if raw_name.starts_with("__MSG_") && raw_name.ends_with("__") && raw_name.len() > 8 {
        let key = &raw_name[6..raw_name.len() - 2];
        if let Some(resolved) = resolve_localized_message(ext_dir, default_locale, key) {
            return Some(resolved);
        }
    }
    if !raw_name.trim().is_empty() {
        Some(raw_name.trim().to_string())
    } else {
        ext_dir
            .file_name()
            .map(|n| n.to_string_lossy().to_string())
    }
}

fn resolve_localized_message(
    ext_dir: &Path,
    default_locale: Option<&str>,
    key: &str,
) -> Option<String> {
    let mut locales = Vec::new();
    if let Some(loc) = default_locale.filter(|s| !s.trim().is_empty()) {
        locales.push(loc.trim().to_string());
    }
    if !locales.iter().any(|l| l.eq_ignore_ascii_case("en")) {
        locales.push("en".to_string());
    }

    for loc in locales {
        let msg_path = ext_dir.join("_locales").join(&loc).join("messages.json");
        let Ok(raw) = fs::read_to_string(&msg_path) else {
            continue;
        };
        let Ok(map) = serde_json::from_str::<HashMap<String, Value>>(&raw) else {
            continue;
        };
        for (k, v) in map {
            if k.eq_ignore_ascii_case(key) {
                if let Some(msg) = v.get("message").and_then(Value::as_str) {
                    if !msg.trim().is_empty() {
                        return Some(msg.trim().to_string());
                    }
                }
            }
        }
    }
    None
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn unpacks_both_built_in_mv3_extensions() {
        let tmp = std::env::temp_dir().join(format!("yd_ext_test_{}", std::process::id()));
        let _ = fs::remove_dir_all(&tmp);
        let data_dir = tmp.join("Data");
        let udf = data_dir.join("WebView2");

        let exts = prepare_and_discover_extensions(&data_dir, &udf);
        assert!(exts.iter().any(|e| !e.is_ubol && e.is_built_in && e.name.contains("YouDeck")));
        assert!(exts.iter().any(|e| e.is_ubol && e.is_built_in && e.name.to_lowercase().contains("ublock")));

        let _ = fs::remove_dir_all(&tmp);
    }
}
