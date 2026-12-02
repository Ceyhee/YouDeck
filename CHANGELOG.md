# Changelog

Seluruh perubahan penting pada **YouDeck** didokumentasikan di file ini.

Format mengacu pada [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) dan [Semantic Versioning](https://semver.org/).

---

## [4.0.0] — 2026-12-02

### Ditambahkan
- **Arsitektur Baru Rust Win32 + Dual-WebView2 (`rust/youdeck-rust`)**: Klien desktop Windows x64 native yang lebih ringan (`~10,86 MB`) dengan dua host WebView2 terpisah (Chrome UI & Konten YouTube/YT Music) dan ekstensi MV3 bawaan (YouDeck Adblock + uBlock Origin Lite).
- **Pemisahan Pengaturan YouTube & YouTube Music**:
  - Panel **YouTube** memiliki 3 sub-tab terpisah: *Pemutar* (Resolusi Video YouTube `Auto`–`4K 2160p`–`144p`, kecepatan putar, Auto Theater, A-B Loop, PiP, screenshot, salin URL+timestamp), *Filter Video*, dan *Konten & Adblock*.
  - Panel **YT Music** memiliki 2 sub-tab khusus: *Pengaturan* (termasuk pengatur **Resolusi Video YT Music** `Auto`–`1080p`–`144p` yang independen dari YouTube, Mode Audio-Only, Bar Musik Bawah, Auto-Confirm *"Still Listening"*, Skip Disliked, Ambient Glow, Gaya Lirik, mode awal aplikasi) dan *Lirik Sinkron* (LrcLib klik-untuk-lompat).
  - Panel **Audio & EQ Global** menyatukan Studio 10-Band EQ vertikal, Dynamics Compressor, Volume Boost Global (100%–300%), dan Sleep Timer Global untuk YouTube maupun YouTube Music.
- **Toolbar Ringkas & Dock 7 Hub**: Menyederhanakan bilah atas dan merampingkan dock dari 14 ikon menjadi 7 hub utama (`YouTube`, `YT Music`, `Audio & EQ`, `Performa`, `Bookmark`, `Tampilan`, `Sistem`) beserta migrasi otomatis dari `settings.json` lama.
- **Pengujian Otomatis**: 14 unit test Rust, `--self-check --isolated`, dan `--stability-test --isolated` (audit minimize/restore, maximize/restore, shrink, Mini Player, 10 rute drawer/sub-tab, 4 preset layout, Mode Zen, dan Fullscreen).

### Diperbaiki
- **Pembatalan Switch YouTube ↔ YT Music**: Memperbaiki bug di mana tab aktif dan Music Bar tetap berpindah meskipun pengguna menekan *Cancel* pada dialog *"Leave site?"*; klik tab mode yang sudah aktif juga tidak lagi memuat ulang halaman.
- **Resolusi Video YouTube & YT Music**: Menambahkan dukungan `144p` (`tiny`), reset kembali ke `Auto`, serta deteksi ID video dari `player.getVideoData()` agar pengaturan resolusi bekerja di halaman YouTube Music tanpa parameter `?v=`.
- **Filter Video "Bandingkan Original"**: Memperbaiki ketidaksesuaian nama perintah (`setFilterPreviewBypass`) dan auto-reset bypass saat pengguna mengubah filter atau menutup panel.
- **Stabilitas Win32 & WebView2**: Memperbaiki penyimpanan posisi jendela *maximized*, transisi Fullscreen dari *maximized*, *race condition* registrasi skrip doc-start, *auto-hide taskbar*, fokus `Ctrl+K`, serta kontras masthead YouTube.

---

## [3.2.0] — 2026-11-28

### Ditambahkan
- **Panel About & Cek Pembaruan (`AboutPanel`)**: Menampilkan informasi versi (`v3.2.0`), nama pembuat (**Ceyhee**), target runtime, engine, lokasi penyimpanan portabel (`Data\`), tautan cepat ke repository GitHub, rilis terbaru, penyalinan info diagnostik versi, serta pemeriksa update langsung ke GitHub Releases API (`UpdateCheckerService`).
- **Akses Cepat About**: Tombol info pada bilah navigasi kiri, menu klik kanan System Tray (`Tentang YouDeck v3.2.0`), Command Palette (`Ctrl+K` → Tentang YouDeck), serta tombol footer pada Pengaturan Sistem.
- **Metadata PE & Identitas Aplikasi (`AppMetadata`)**: Menambahkan `FileVersion` / `ProductVersion` `3.2.0` (`Authors` / `Company` = `Ceyhee`) ke executable `YouDeck.exe` beserta cakupan unit test `AppMetadataTests`.
- **Opsi CLI Baru**: Dukungan argumen `--url`, `--open-panel`, `--isolated-showcase`, `--capture-shot`, serta diagnostik otomatis `--self-check`.
- **Rilis Portabel Bersih (`YouDeck-v3.2.0-win-x64.zip`)**: Paket siap ekstrak berisi folder `YouDeck\` dengan executable tunggal `YouDeck.exe` dan `VERSION.txt` (tanpa data login atau profil pribadi).

### Diperbaiki & Ditingkatkan
- **Perbaikan Mnemonic Label (`PanelLayoutHelper`, `AboutPanel`)**: Memastikan karakter `&` pada judul/deskripsi panel tampil apa adanya (`UseMnemonic = false`).
- **Sinkronisasi Perpindahan Mode YouTube ↔ YouTube Music (`WorkspaceModeCoordinator`)**: Memperbaiki bug pembatalan navigasi yang sebelumnya membuat status tab/navigasi keluar jalur, serta menyembunyikan navigation rail/panel khusus YouTube ketika berada di YouTube Music agar antarmuka kontekstual tetap bersih.
- **Penghapusan Sisa Legacy & Single-File Standalone**: Migrasi penuh nama proyek/namespace dari `YTLite` menjadi `YouDeck`, penanaman aset dan seluruh ekstensi langsung di dalam binary via `EmbeddedResource`, serta kompilasi **ReadyToRun** agar aplikasi dapat dijalankan langsung dari folder mana pun dengan folder `Data\` mandiri di sebelah `YouDeck.exe`.

---

## [3.1.0] — 2026-11-27

### Ditambahkan
- **Mode Desktop YouTube & YouTube Music Kontekstual**: Transisi mulus antara tampilan YouTube Video dan YouTube Music beserta Mini-Dock pemutar musik di bagian bawah jendela.
- **Penyimpanan Portabel di Sebelah EXE**: Seluruh profil WebView2, sesi login Google/YouTube, cookie, ekstensi, log, bookmark, dan `settings.json` disimpan di folder `Data\` pada direktori yang sama dengan `YouDeck.exe`.

---

## [3.0.0] — Rilis Awal YouDeck Architecture

### Ditambahkan
- **Dual Adblock Engine**: Blokir iklan jaringan & pemangkasan payload JSON YouTube dipadukan dengan **uBlock Origin Lite (Manifest V3)**.
- **Studio Filter Video GPU**: Penyesuaian Sharpness (kernel konvolusi SVG), Brightness, Contrast, Saturation, Gamma, Night/Warmth, Hue, Grayscale, serta tombol compare original.
- **Studio Audio & 10-Band EQ (YouTube Music)**: Equalizer 10-band WebAudio API dengan preset + loudness normalizer + panel lirik sinkron.
- **Player Tools & Utilitas Produktivitas**: A-B Loop, pengaturan kecepatan default, pilihan codec (VP9 / AV1 / H.264), RAM Trimmer otomatis, Sleep Timer, Command Palette (`Ctrl+K`), tangkapan layar video ke clipboard, dan minimize ke System Tray.
