<div align="center">

<img src="docs/screenshots/youdeck-logo.png" alt="YouDeck Logo" width="112" height="112" />

# YouDeck

**Desktop Studio Ringan & Portabel untuk YouTube dan YouTube Music di Windows**

[![Version](https://img.shields.io/badge/Version-v3.2.0-ff2b4a?style=flat-square)](https://github.com/Ceyhee/YouDeck/releases/tag/v3.2.0)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078d4?style=flat-square)](#unduh--instalasi-portabel)
[![Runtime](https://img.shields.io/badge/.NET-10%20ReadyToRun-512bd4?style=flat-square)](#build-dari-source)
[![Engine](https://img.shields.io/badge/Engine-WebView2%20%2B%20uBOL%20MV3-1f2937?style=flat-square)](#fitur-utama)
[![License](https://img.shields.io/badge/License-MIT-16a34a?style=flat-square)](LICENSE)

Dikembangkan oleh **[Ceyhee](https://github.com/Ceyhee)**

[Unduh v3.2.0 (ZIP)](https://github.com/Ceyhee/YouDeck/releases/latest) · [Catatan Perubahan](CHANGELOG.md) · [Laporkan Masalah](https://github.com/Ceyhee/YouDeck/issues)

</div>

---

## Ringkasan

**YouDeck** adalah klien desktop Windows 11/10 bergaya *borderless studio* untuk menikmati **YouTube** dan **YouTube Music** dalam satu aplikasi portabel (*single-file executable*). Seluruh aset UI, skrip injeksi, dan ekstensi tertanam langsung di dalam `YouDeck.exe`, sehingga pengguna cukup mengekstrak satu folder `YouDeck` dan langsung menjalankannya — seluruh profil login, pengaturan, bookmark, serta cache tersimpan otomatis ke folder `Data\` tepat di sebelah `YouDeck.exe`.

---

## Tangkapan Layar

### 1. YouTube Desktop & Studio Filter Video GPU
Penyesuaian ketajaman (*sharpen*), kecerahan, kontras, saturasi, gamma, mode hangat/malam, *hue*, *grayscale*, serta perbandingan instan tanpa filter saat pemutaran video.

![YouTube Video Filter Studio](docs/screenshots/youtube-filter-studio.png)

### 2. YouTube Music & Studio Audio 10-Band EQ
Bilah navigasi kontekstual khusus YouTube Music lengkap dengan Mini-Dock kontrol musik, lirik sinkron, Equalizer 10-Band WebAudio API, dan Loudness Normalizer.

![YouTube Music 10-Band EQ Studio](docs/screenshots/ytmusic-eq-studio.png)

### 3. Informasi Aplikasi, Versi & Pembuat (`Tentang YouDeck`)
Panel Tentang terintegrasi di dalam aplikasi untuk melihat versi terpasang (`v3.2.0`), detail pembuat (**Ceyhee**), lokasi penyimpanan portabel, serta pemeriksaan pembaruan langsung dari GitHub Releases.

![Tentang YouDeck v3.2.0](docs/screenshots/appearance-and-about.png)

---

## Fitur Utama

- **Workspace Kontekstual YouTube ↔ YouTube Music**: Perpindahan cepat antara mode YouTube (`Ctrl+1`) dan YouTube Music (`Ctrl+2`) dengan sinkronisasi navigasi aman, serta penyembunyian bilah/panel yang tidak relevan pada masing-masing mode.
- **Dual Adblock & Filter Konten**: Kombinasi pemblokir iklan jaringan + pemangkasan payload JSON YouTube (`YouDeck Adblock`) dan **uBlock Origin Lite (Manifest V3)** yang tertanam di dalam aplikasi, disertai filter kata kunci/kanal dan SponsorBlock.
- **Studio Filter Gambar Video (GPU)**: 6 preset instan (*Normal*, *Tajam HD*, *Sinematik*, *Vibrant*, *Malam Hangat*, *Teks / Coding*) plus slider detail berbasis CSS & filter SVG.
- **Studio Audio YouTube Music (10-Band EQ)**: Equalizer 10 frekuensi (32 Hz – 16 kHz) dengan 8 preset audio, *Loudness Normalizer (Compressor)*, panel Lirik LRC, Antrean, dan Mini-Dock bar di bagian bawah jendela.
- **Alat Pemutar Video & Produktivitas**: A-B Loop, pengaturan kecepatan default, pemilih codec video (`VP9` / `AV1` / `H.264`), *PiP / Mini-Player*, tangkapan layar frame video ke clipboard, bookmark timestamp, dan Sleep Timer.
- **Kustomisasi Tema & Tata Letak**: Pilihan tema visual, warna aksen, tipografi, ukuran elemen, radius sudut, kepadatan grid beranda YouTube, serta opsi menyembunyikan elemen pengganggu (*Shorts*, feed, atau panel samping).
- **Optimasi Memori & System Tray**: Pemangkas RAM otomatis berkala, suspend tab saat idle, minimize ke System Tray Windows, serta Command Palette (`Ctrl+K`).
- **Portabel Bersih + Cek Update Terintegrasi**: Rilis portabel tanpa installer, informasi versi (`FileVersion` PE + `VERSION.txt` + UI *About*), serta tombol cek pembaruan langsung dari GitHub Releases.

---

## Unduh & Instalasi Portabel

> **Prasyarat Sistem:** Windows 10/11 (x64) dengan **Microsoft Edge WebView2 Runtime** (sudah terpasang secara bawaan di Windows 11 dan sebagian besar Windows 10 modern).

1. Unduh **`YouDeck-v3.2.0-win-x64.zip`** dari halaman [GitHub Releases v3.2.0](https://github.com/Ceyhee/YouDeck/releases/tag/v3.2.0).
2. Ekstrak arsip ZIP tersebut — akan terbentuk satu folder **`YouDeck\`** yang bersih:
   ```text
   YouDeck/
   ├── YouDeck.exe     (Single-File Standalone ReadyToRun, 63.132.588 bytes)
   └── VERSION.txt     (Informasi rilis & target build, 249 bytes)
   ```
3. Jalankan **`YouDeck.exe`**.
4. Saat pertama kali dijalankan, YouDeck akan otomatis membuat folder **`Data\`** di sebelah `YouDeck.exe`:
   ```text
   YouDeck/
   ├── YouDeck.exe
   ├── VERSION.txt
   └── Data/
       ├── settings.json           (Tema, EQ, Filter Video, preferensi jendela)
       ├── bookmarks.json          (Bookmark video & timestamp tersimpan)
       ├── app.log                 (Log diagnostik aplikasi)
       ├── Screenshots/            (Hasil tangkapan layar frame video)
       └── WebView2/               (Sesi login Google/YouTube, cookie, ekstensi)
   ```
   Tidak ada file pengaturan pengguna yang disebar ke `%AppData%` maupun folder Download — semua data tetap rapi di dalam folder `YouDeck\Data\`.

### Cara Update ke Versi Baru Tanpa Kehilangan Data Login

1. Tutup aplikasi **YouDeck** sepenuhnya (pastikan sudah keluar dari System Tray).
2. Unduh rilis ZIP versi terbaru dari [GitHub Releases](https://github.com/Ceyhee/YouDeck/releases/latest) atau cek langsung lewat panel **Tentang YouDeck** di dalam aplikasi.
3. Ganti `YouDeck.exe` dan `VERSION.txt` di dalam folder `YouDeck\` Anda dengan versi baru.
4. **Jangan hapus folder `Data\`** — seluruh akun login Google/YouTube, pengaturan filter, EQ, tema, dan bookmark akan langsung terbaca kembali.

---

## Informasi File Rilis (`v3.2.0`)

| File | Keterangan | Ukuran | SHA-256 |
| :--- | :--- | :---: | :--- |
| `YouDeck-v3.2.0-win-x64.zip` | Arsip portabel (berisi `YouDeck/YouDeck.exe` + `YouDeck/VERSION.txt`) | `56.973.582` bytes (~54,3 MB) | `d76200706b9182421edf2ad2cbbea24a6c56afbe8b4b8f9665e8fb520b587948` |
| `YouDeck.exe` | Binary tunggal Windows x64 .NET 10 ReadyToRun (`FileVersion: 3.2.0.0`) | `63.132.588` bytes (~60,2 MB) | `ab19531a86e90076b015a9352508d31819600e477986ca7753d0db75f94dce39` |
| `SHA256SUMS.txt` | Daftar hash SHA-256 verifikasi file rilis | — | Tersedia pada aset Release |

Verifikasi integritas di PowerShell:
```powershell
Get-FileHash .\YouDeck-v3.2.0-win-x64.zip -Algorithm SHA256
```

---

## Pintasan Keyboard

| Pintasan | Aksi |
| :--- | :--- |
| `Ctrl + K` | Buka Command Palette |
| `Ctrl + 1` | Beralih ke mode YouTube |
| `Ctrl + 2` | Beralih ke mode YouTube Music |
| `Ctrl + Shift + M` | Toggle Mini-Player |
| `Alt + Shift + P` | Play / Pause musik |
| `Alt + Shift + Left` / `Right` | Trek musik sebelumnya / berikutnya |
| `F11` / `Esc` | Masuk / keluar mode True Fullscreen |
| `F5` | Muat ulang halaman aktif |

---

## Build dari Source

### Kebutuhan Build
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`net10.0` / `net10.0-windows`)
- [Node.js 22+](https://nodejs.org/) (untuk menjalankan unit test skrip JS core)

### Perintah Pengembangan

```powershell
# Restore & build seluruh solusi (Release)
dotnet build YouDeck.sln -c Release

# Jalankan seluruh unit test C# (xUnit)
dotnet test YouDeck.sln -c Release --no-build

# Jalankan unit test JavaScript core
node --test tests/js/youdeck-core.test.mjs

# Publish executable tunggal standalone ReadyToRun (Windows x64)
dotnet publish src/YouDeck/YouDeck.csproj -c Release -r win-x64 -o publish

# Jalankan pemeriksaan integritas runtime & ekstensi secara otomatis
.\publish\YouDeck.exe --self-check
```

---

## Struktur Proyek

```text
YouDeck/
├── .github/workflows/ci.yml        # GitHub Actions CI (Windows: build, test, publish, self-check)
├── docs/screenshots/               # Ikon & screenshot resmi README
├── release/                        # Output lokal paket ZIP rilis (diabaikan Git)
├── src/
│   ├── YouDeck.Core/               # Logika murni: AppMetadata, UrlPolicy, Settings, Navigation, Bookmarks
│   └── YouDeck/                    # Aplikasi WinForms + WebView2, panel UI, layanan & aset tertanam
│       ├── assets/                 # Ikon, skrip injeksi YouTube & YT Music
│       ├── extensions/             # Ekstensi MV3 (YouDeck Adblock & uBlock Origin Lite)
│       ├── Services/               # WebView2HostService, EmbeddedAssets, UpdateCheckerService, SelfCheckRunner
│       └── UI/                     # MainForm, Theme, Panels (VideoFilter, MusicStudio, AboutPanel, dll.)
├── tests/
│   ├── YouDeck.Core.Tests/         # Unit test xUnit C#
│   └── js/                         # Unit test Node.js untuk modul youdeck-core.js
├── CHANGELOG.md
├── LICENSE
└── YouDeck.sln
```

---

## Pembuat & Lisensi

- **Pembuat:** [Ceyhee](https://github.com/Ceyhee)
- **Lisensi:** Dirilis di bawah lisensi [MIT License](LICENSE).
- **Penafian:** YouDeck adalah aplikasi desktop independen berbasis WebView2 dan tidak berafiliasi dengan Google LLC maupun YouTube.
