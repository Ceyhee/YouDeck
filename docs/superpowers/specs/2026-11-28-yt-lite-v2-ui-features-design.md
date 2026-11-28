# Desain Aplikasi: YTLite v2 — Pro Desktop UI/UX (Gaya B), Filter Studio Lengkap, & Fitur Power-User

## 1. Tujuan & Perubahan Utama dari v1
- **Perombakan UI/UX Profesional (*Anti-AI-Slop*):** Mengganti titlebar + toolbar kotak v1 menjadi workspace **Gaya B**:
  - **Unified Borderless Windows 11 Chrome (`38px`):** Titlebar menyatu dengan kontrol jendela kustom vektor, drag/double-click/snap resize Windows 11 (`WM_NCCALCSIZE` + `WM_NCHITTEST` + `DWMWCP_ROUND`), pill status cepat (`Adblock + counter`, `Codec`, `RAM`), serta tombol `Mini-Player`, `Zen`, dan `Ctrl+K` Command Palette.
  - **Sidebar Ikon Permanen di Kiri (`52px`):** Navigasi cepat YouTube (*Beranda*, *Subscription*, *Histori*, *Tonton Nanti*) dan akses 1-klik ke panel *Filter Gambar Video*, *Filter Konten & Adblock*, *Pemutar/Audio/Codec*, *Bookmark Lokal*, *Sleep Timer*, *Hemat RAM*, serta *Pengaturan Sistem*.
  - **Drawer Samping Kanan (`344px`):** Panel ter-dock di kanan sehingga tidak pernah tertimpa WebView2, bergaya *Monochrome Obsidian* (`#0F0F0F` / `#121212` / `#161616` / `#252525` hairline, tanpa gradien/glow norak dan tanpa ikon emoji).
- **Perbaikan Kualitas 1080p:** Mengganti saklar biner `ForceH264` menjadi **3 Pilihan Codec** dengan default **`BalancedVp9`** (mengizinkan VP9 + H.264 sehingga 1080p/1440p/4K jauh lebih tajam, sambil tetap memblokir AV1 yang berat di CPU), plus opsi `BestAuto` (AV1+VP9+H.264) dan `LiteH264` (paling ringan untuk CPU lawas).
- **Filter Lengkap:**
  - **Studio Filter Gambar Video (GPU Real-Time):** Ketajaman/Sharpen (SVG `feConvolveMatrix`), Brightness, Contrast, Saturation, Gamma, Hangat/Night, Hue, Grayscale, 6 preset 1-klik, dan tombol tahan *Bandingkan Asli*. Saat netral, CSS filter dikosongkan (`""`) agar decode video zero-copy tetap maksimal.
  - **Filter Konten & Adblock Lengkap:** Sembunyikan Shorts, Kartu Akhir Video, Mixes, Tombol Join/Merch, Komentar, Live Chat, Mode Fokus, Return YouTube Dislike (opt-in), SponsorBlock multi-kategori (`sponsor`, `selfpromo`, `intro`, `outro`, `interaction`, `music_offtopic`), Blokir Kata Kunci / Channel, dan Custom CSS.
- **Fitur Power-User Melimpah:** Mini-Player melayang Always-on-Top (`Ctrl+Shift+M`), Volume Booster (`100%–300%` via Web Audio `GainNode`), Kecepatan Putar (`0.5x–3.0x`), Kualitas Video Default, Auto Theater Mode, A-B Loop, Screenshot Frame PNG (`Ctrl+Shift+S`), Bookmark & Catatan Timestamp Lokal (`Data\bookmarks.json`), Sleep Timer (hitung mundur atau *Akhir Video*), Zen Mode (`Ctrl+Shift+T`), dan Command Palette (`Ctrl+K`).

## 2. Kendala & Jaminan Keamanan
- **Tetap 1 instance WebView2:** Tidak menambah proses browser kedua.
- **Sesi Login Aman:** `Data\WebView2\` dan cookie login tidak tersentuh saat upgrade, `Hemat RAM`, maupun `--self-check`.
- **Trusted Types Safe & Zero Focus Theft:** Tidak memakai `innerHTML`/`eval` di YouTube, dan kontrol UI memakai `ControlStyles.Selectable = false` agar shortcut YouTube (`Space`, `K`, `J`, `L`, `F`, `M`, panah) tetap berjalan normal.
