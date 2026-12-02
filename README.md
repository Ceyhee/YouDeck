<div align="center">

<img src="docs/screenshots/youdeck-logo.png" alt="YouDeck Logo" width="112" height="112" />

# YouDeck

**Klien Desktop Windows Ringan & Portabel untuk YouTube dan YouTube Music**

[![Version](https://img.shields.io/badge/Version-v4.0.0-e11d48?style=flat-square)](https://github.com/Ceyhee/YouDeck/releases/tag/v4.0.0)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078d4?style=flat-square)](#unduh--instalasi-portabel)
[![Stack](https://img.shields.io/badge/Stack-Rust%20Win32%20%2B%20WebView2-ce422b?style=flat-square)](#build-dari-source)
[![Engine](https://img.shields.io/badge/Engine-WebView2%20%2B%20uBOL%20MV3-1f2937?style=flat-square)](#fitur-utama)
[![License](https://img.shields.io/badge/License-MIT-16a34a?style=flat-square)](LICENSE)

Dikembangkan oleh **[Ceyhee](https://github.com/Ceyhee)**

[Unduh v4.0.0 (ZIP)](https://github.com/Ceyhee/YouDeck/releases/latest) · [Catatan Perubahan](CHANGELOG.md) · [Laporkan Masalah](https://github.com/Ceyhee/YouDeck/issues)

</div>

---

## Ringkasan

**YouDeck** adalah aplikasi desktop Windows 10/11 berbasis **Rust Win32 + Dual-WebView2** untuk menjalankan **YouTube** dan **YouTube Music** dalam satu jendela yang ringkas dan portabel. Seluruh antarmuka Chrome, skrip halaman, dan ekstensi adblock Manifest V3 tertanam langsung di dalam `YouDeck.exe` (`~10,86 MB`). Profil login, pengaturan, bookmark, dan cache tersimpan otomatis di folder `Data\` tepat di sebelah `YouDeck.exe`.

---

## Tangkapan Layar

### 1. Pengaturan YouTube — Pemutar & Resolusi Video
Titlebar ringkas, dock 7 hub di sisi kiri, serta pengaturan khusus YouTube untuk resolusi video default (`Otomatis` sampai `4K 2160p` / `144p`), kecepatan putar, Auto Theater, dan A-B Loop.

![Pengaturan YouTube Pemutar dan Resolusi](docs/screenshots/youtube-player-resolution.png)

### 2. Pengaturan YouTube — Filter Video & Bandingkan Original
Penyesuaian ketajaman (*sharpen*), kecerahan, kontras, saturasi, gamma, kehangatan, *hue*, *grayscale*, 7 preset warna, dan tombol **Bandingkan Original (Bypass Sementara)**.

![Filter Video YouTube](docs/screenshots/youtube-filter-studio.png)

### 3. Pengaturan YouTube Music — Resolusi Video MV & Lirik Sinkron
Pengaturan terpisah khusus YouTube Music lengkap dengan pemilih **Resolusi Video YT Music**, Mode Audio-Only, Bar Musik Bawah, Auto-Confirm *"Still Listening"*, Skip Lagu Disliked, Ambient Cover Glow, serta tab Lirik Sinkron (LrcLib).

![Pengaturan YouTube Music](docs/screenshots/ytmusic-settings.png)

### 4. Audio & EQ Global (YouTube & YouTube Music)
Equalizer grafis 10-band (32 Hz – 16 kHz), Dynamics Compressor, 8 preset audio, Volume Boost Global (100%–300%), dan Sleep Timer Global yang berlaku di YouTube maupun YouTube Music.

![Audio dan EQ Global](docs/screenshots/ytmusic-eq-studio.png)

### 5. Mode Mini Player (Always-on-Top)
Jendela ringkas mengambang di atas aplikasi lain untuk menonton atau memutar musik sambil bekerja.

![Mini Player](docs/screenshots/mini-player.png)

---

## Fitur Utama

- **Pemisahan Pengaturan YouTube vs YouTube Music**:
  - **YouTube**: Resolusi video default (`Auto`, `2160p`, `1440p`, `1080p`, `720p`, `480p`, `360p`, `240p`, `144p`), kecepatan putar, Auto Theater, A-B Loop, Picture-in-Picture, screenshot frame, salin URL+timestamp, Filter Video + Bandingkan Original, Adblock/SponsorBlock, filter konten (Shorts, Endscreen, Mixes, Merch, Komentar, Live Chat, Mode Fokus, Return YouTube Dislike), blokir kata kunci, dan Custom CSS.
  - **YouTube Music**: Resolusi video khusus YT Music (`Auto` – `1080p` – `144p`), Mode Audio-Only, Bar Musik Bawah, Auto-Confirm *"Still Listening"*, Skip Lagu Disliked, Ambient Cover Glow, gaya lirik, mode awal aplikasi, dan Lirik Sinkron LrcLib (klik baris untuk lompat durasi).
  - **Audio & EQ Global**: Studio 10-Band EQ, Dynamics Compressor, Volume Boost Global (100%–300%), dan Sleep Timer Global yang aktif untuk keduanya.
- **Toolbar & Dock 7 Hub Ringkas**: Bilah atas bersih tanpa clutter dan rail samping terkelompok rapi (`YouTube`, `YT Music`, `Audio & EQ`, `Performa`, `Bookmark`, `Tampilan`, `Sistem`). Elemen tambahan tetap bisa dikustomisasi di menu Tampilan.
- **Switch YouTube ↔ YT Music Aman**: Berpindah cepat lewat tombol bar atas atau `Ctrl+1` / `Ctrl+2`. Jika dialog *"Leave site?"* dibatalkan, halaman, tab aktif, dan Music Bar tetap berada di posisi semula.
- **Adblock Dual-Layer (MV3)**: Menggabungkan **YouDeck Adblock** dan **uBlock Origin Lite (Manifest V3)** yang tertanam langsung di aplikasi, ditambah SponsorBlock opsional.
- **Performa & Livestream**: Telemetri RAM/CPU/Codec real-time, Trim RAM manual & berkala, Ultra Eco Mode, pilihan codec (`H.264`, `VP9`, `Best Auto AV1`), batas 30 FPS, dan Live Chat Reducer.
- **Tema & Tata Letak**: 12 tema gelap/terang (termasuk OLED Black & Cinema Dark) + warna kustom, 4 preset layout (Windows Rail Kiri, macOS Dock Bawah, Studio Kanan, Sinema Minimal), pilihan posisi titlebar/dock/drawer, tipografi, dan grid beranda YouTube.
- **Portabel & Cek Update**: Tanpa installer, seluruh data tersimpan di folder `Data\` sebelah `YouDeck.exe`, dukungan System Tray, Command Palette (`Ctrl+K`), dan pemeriksa rilis GitHub bawaan.

---

## Unduh & Instalasi Portabel

> **Prasyarat Sistem:** Windows 10/11 (x64) dengan **Microsoft Edge WebView2 Runtime** (sudah tersedia bawaan di Windows 11 dan sebagian besar Windows 10).

1. Unduh **`YouDeck-Rust-v4.0.0-win-x64.zip`** dari halaman [GitHub Releases v4.0.0](https://github.com/Ceyhee/YouDeck/releases/tag/v4.0.0).
2. Ekstrak arsip ZIP ke folder pilihan Anda:
   ```text
   YouDeck/
   ├── YouDeck.exe           (Binary Rust Win32 x64, 11.385.344 bytes)
   ├── WebView2Loader.dll    (Loader WebView2 x64, 195.424 bytes)
   └── VERSION.txt           (Informasi versi rilis)
   ```
3. Jalankan **`YouDeck.exe`**.
4. Saat pertama kali dijalankan, YouDeck otomatis membuat folder **`Data\`** di sebelah `YouDeck.exe`:
   ```text
   YouDeck/
   ├── YouDeck.exe
   ├── WebView2Loader.dll
   ├── VERSION.txt
   └── Data/
       ├── settings.json     (Tema, resolusi, EQ, filter video, tata letak)
       ├── bookmarks.json    (Daftar bookmark video & timestamp)
       ├── Extensions/       (Ekstensi adblock MV3 bawaan)
       └── WebView2/         (Sesi login Google/YouTube, cookie, cache)
   ```
   Semua data pengguna tersimpan rapi di folder `Data\` tersebut tanpa menyebar ke `%AppData%`.

### Cara Update Tanpa Kehilangan Data Login

1. Tutup aplikasi **YouDeck** sepenuhnya (pastikan tidak aktif di System Tray).
2. Unduh `YouDeck-Rust-v4.0.0-win-x64.zip` terbaru dari [GitHub Releases](https://github.com/Ceyhee/YouDeck/releases/latest).
3. Timpa `YouDeck.exe`, `WebView2Loader.dll`, dan `VERSION.txt` di folder aplikasi Anda.
4. **Jangan hapus folder `Data\`** — akun login, tema, EQ, dan bookmark akan langsung terbaca kembali.

---

## Informasi File Rilis (`v4.0.0`)

| File | Keterangan | Ukuran | SHA-256 |
| :--- | :--- | :---: | :--- |
| `YouDeck-Rust-v4.0.0-win-x64.zip` | Arsip portabel Windows x64 (berisi folder `YouDeck/`, tanpa `Data/`) | `10.066.981` bytes (~9,60 MB) | `60638FFF3A3881DF0EBA18AD13E9647C5107E3BE3FC6457519367D3B1DF5DC28` |
| `YouDeck.exe` | Executable Rust Win32 + Dual-WebView2 x64 | `11.385.344` bytes (~10,86 MB) | `D144BEB2D7E7FE8600CD7530A5117B5F868A302BFF89DF21F25FFB0C6D2E52F2` |
| `WebView2Loader.dll` | Microsoft Edge WebView2 Loader x64 | `195.424` bytes | `37996D81F0F3A13E93549F74F722FCE25D70B00E93E4A470C34B75D7231BFD1D` |
| `SHA256SUMS-Rust-v4.0.0.txt` | Daftar hash SHA-256 resmi | `403` bytes | Tersedia pada aset Release |

Verifikasi integritas di PowerShell:
```powershell
Get-FileHash .\YouDeck-Rust-v4.0.0-win-x64.zip -Algorithm SHA256
```

---

## Pintasan Keyboard

| Pintasan | Aksi |
| :--- | :--- |
| `Ctrl + K` | Buka / tutup Command Palette |
| `Ctrl + 1` | Beralih ke YouTube |
| `Ctrl + 2` | Beralih ke YouTube Music |
| `Ctrl + Shift + M` | Toggle Mini Player |
| `Ctrl + Shift + T` | Toggle Mode Zen |
| `F11` / `Esc` | Masuk / keluar Layar Penuh |
| `Shift + Alt + P` | Putar / Jeda musik |
| `Shift + Alt + Left` / `Right` | Lagu sebelumnya / berikutnya |
| `Alt + Left` / `Right` | Navigasi Kembali / Maju |
| `Ctrl + R` / `F5` | Muat ulang halaman aktif |

---

## Build dari Source

### Versi Rust (Rilis Utama v4.0.0)

Prasyarat: [Rust toolchain](https://rustup.rs/) (`stable-x86_64-pc-windows-msvc`) dan Visual Studio C++ Build Tools.

```powershell
cd rust\youdeck-rust

# Jalankan seluruh unit test Rust (14 test)
cargo test

# Build binary rilis Windows x64
cargo build --release

# Uji runtime, ekstensi MV3, codec, dan injeksi secara terisolasi
.\target\release\YouDeck.exe --self-check --isolated

# Uji stabilitas jendela, layout, Mini Player, Zen, Fullscreen, dan semua panel
.\target\release\YouDeck.exe --stability-test --isolated
```

### Versi C# Legacy (`v3.x`)

Kode sumber versi C# (.NET 10 WinForms) tetap tersedia di folder `src/` dan dapat dibuild dengan:

```powershell
dotnet build YouDeck.sln -c Release
dotnet test YouDeck.sln -c Release --no-build
```

---

## Struktur Proyek

```text
YouDeck/
├── .github/workflows/ci.yml        # GitHub Actions CI
├── docs/screenshots/               # Logo & tangkapan layar README
├── rust/youdeck-rust/              # Aplikasi utama v4.0.0 (Rust Win32 + Dual-WebView2)
│   ├── chrome/                     # Antarmuka Chrome (index.html, styles.css, app.js)
│   ├── design-system/              # Token warna & panduan tema internal
│   ├── src/                        # main, win32_window, webview_host, scripts, settings, services, extensions, self_check
│   ├── build.rs
│   └── Cargo.toml
├── src/                            # Aset skrip/ekstensi bersama & sumber legacy C# (.NET 10)
├── tests/                          # Unit test legacy C# & JS core
├── CHANGELOG.md
└── LICENSE
```

---

## Pembuat & Lisensi

- **Pembuat:** [Ceyhee](https://github.com/Ceyhee)
- **Lisensi:** [MIT License](LICENSE)
- **Penafian:** YouDeck adalah klien desktop independen berbasis WebView2 dan tidak berafiliasi dengan Google LLC maupun YouTube.
