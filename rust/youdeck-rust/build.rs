use std::path::PathBuf;
use std::process::Command;

fn main() {
    let manifest = std::env::var("CARGO_MANIFEST_DIR").unwrap_or_else(|_| ".".to_string());
    let out_dir = PathBuf::from(std::env::var("OUT_DIR").expect("OUT_DIR"));
    let ico_path = PathBuf::from(&manifest)
        .join("..")
        .join("..")
        .join("src")
        .join("YouDeck")
        .join("assets")
        .join("youdeck.ico");

    println!("cargo:rerun-if-changed={}", ico_path.display());

    if !ico_path.is_file() {
        return;
    }

    let ico_escaped = ico_path.to_string_lossy().replace('\\', "/");
    let rc_content = format!(
        r#"1 ICON "{ico_escaped}"
1 VERSIONINFO
FILEVERSION 4,0,0,0
PRODUCTVERSION 4,0,0,0
BEGIN
    BLOCK "StringFileInfo"
    BEGIN
        BLOCK "040904b0"
        BEGIN
            VALUE "CompanyName", "Ceyhee"
            VALUE "FileDescription", "YouDeck — Rust + WebView2 Liquid Glass"
            VALUE "FileVersion", "4.0.0.0"
            VALUE "InternalName", "YouDeck.exe"
            VALUE "OriginalFilename", "YouDeck.exe"
            VALUE "ProductName", "YouDeck"
            VALUE "ProductVersion", "4.0.0"
        END
    END
    BLOCK "VarFileInfo"
    BEGIN
        VALUE "Translation", 0x0409, 1200
    END
END
"#
    );

    let rc_path = out_dir.join("youdeck.rc");
    let res_path = out_dir.join("youdeck.res");
    if std::fs::write(&rc_path, rc_content).is_err() {
        return;
    }

    let windres_candidates = [
        PathBuf::from("windres.exe"),
        std::env::var_os("LOCALAPPDATA")
            .map(|l| PathBuf::from(l).join("Programs\\mingw64\\bin\\windres.exe"))
            .unwrap_or_else(|| PathBuf::from("windres.exe")),
    ];

    for wr in windres_candidates {
        if let Ok(status) = Command::new(&wr)
            .arg(&rc_path)
            .arg("-O")
            .arg("coff")
            .arg("-o")
            .arg(&res_path)
            .status()
        {
            if status.success() && res_path.is_file() {
                println!("cargo:rustc-link-arg={}", res_path.display());
                break;
            }
        }
    }
}
