# Desain Aplikasi: YTLite (YouTube Desktop Ringan + Adblock)

## 1. Tujuan & Alasan
Membangun aplikasi Windows mandiri (`YTLite.exe`) untuk **pemakaian pribadi** agar bisa menonton YouTube dengan **akun Google sendiri (bisa login)**, **bebas iklan**, dan **jauh lebih ringan / anti-lag** dibandingkan browser penuh maupun aplikasi YouTube resmi (PWA).

## 2. Target, Di Luar Cakupan, & Hal yang Dilarang
- **Target:**
  - `.exe` portabel berukuran kecil menggunakan **WebView2 Runtime** bawaan Windows (tanpa membundel Chromium ratusan MB).
  - Login akun Google/YouTube tersimpan permanen secara lokal di samping `.exe` (`Data\WebView2\`).
  - Adblock multi-lapis khusus YouTube yang ringan dan tidak memicu peringatan anti-adblock maupun mengganggu halaman login Google.
  - Pengurangan lag nyata lewat paksa codec **H.264** (mematikan AV1/VP9 yang bikin CPU tinggi), mematikan Ambient Mode, preview video saat hover thumbnail, animasi berat, serta fitur **Hemat RAM** dan **System Tray**.
- **Di luar cakupan (v1):**
  - Installer multi-user, auto-updater, multi-tab browser, download video, atau dukungan macOS/Linux.
  - Mode tampilan mobile `m.youtube.com` (ditunda ke v2 agar tidak menimbulkan konflik User-Agent dengan login Google dan menjaga skrip tetap bersih).
- **Anti-goal (dianggap gagal bila terjadi):**
  - Membundel browser besar seperti Electron.
  - Login Google gagal / popup 2FA rusak (`This browser or app may not be secure`).
  - Tombol **Hemat RAM** tidak sengaja menghapus cookie login.
  - Loop JavaScript agresif (`setInterval`) yang justru menaikkan pemakaian CPU.
  - Membajak shortcut bawaan YouTube (`Space`, `K`, `J`, `L`, `F`, `M`, `0-9`, panah).

## 3. Pendekatan yang Dipilih
- **Dipilih — Pendekatan 1:** Aplikasi native **C# (.NET 10 WinForms)** + **WebView2 bawaan Windows** + **ekstensi MV3 internal khusus YouTube** + **mesin skrip Anti-Lag & Adblock**. Paling ringan di luar mode mobile, mandiri, nyaman di layar komputer, dan punya kontrol native (toolbar, tray, pemantau & pembersih RAM).
- **Ditolak:** Mode mobile-only (`m.youtube.com` kurang nyaman di monitor lebar), launcher Brave `--app` (bergantung Brave & minim kontrol native), Electron (>150 MB & berat), klien tanpa login (tidak memenuhi syarat login).

## 4. Tampilan & Perilaku Jendela

```text
+------------------------------------------------------------------------+
| YTLite  [<-] [->] [R] [Home]    [Adblock: ON] [Anti-Lag: ON] [182 MB]  |
|                                               [Hemat RAM] [Pengaturan] |
+------------------------------------------------------------------------+
|                                                                        |
|                     YouTube (www.youtube.com)                          |
|                                                                        |
+------------------------------------------------------------------------+
```

- **Tema gelap native:** Title bar gelap Windows (`DWMWA_USE_IMMERSIVE_DARK_MODE`) + toolbar atas tipis (~36px, warna `#121212`).
- **Kontrol toolbar:**
  - Kiri: Kembali (`Alt+Left`), Maju (`Alt+Right`), Muat ulang (`F5`), Beranda YouTube.
  - Kanan: Tombol cepat `Adblock`, tombol cepat `Anti-Lag`, indikator pemakaian `RAM` total (host + proses WebView2, diperbarui tiap 5 detik), tombol `Hemat RAM`, dan menu `Pengaturan`.
- **Fullscreen video:** Saat video masuk fullscreen, toolbar atas otomatis disembunyikan dan jendela menjadi layar penuh murni; kembali normal saat keluar fullscreen.
- **Single-instance & posisi jendela:** Membuka `YTLite.exe` kedua kalinya akan memunculkan jendela yang sudah berjalan (tidak menggandakan RAM). Ukuran & posisi jendela terakhir disimpan di `Data\settings.json` dan di-clamp ke area layar yang aktif.
- **System Tray:**
  - Minimize otomatis masuk ke system tray (`MinimizeToTray = true`, audio tetap berjalan di background); klik `X` menutup aplikasi (`CloseToTray = false` default, bisa diubah di Pengaturan).
  - Klik ganda ikon tray membuka jendela lagi; klik kanan tray menampilkan `Buka YTLite`, `Hemat RAM`, dan `Keluar`.
  - **Suspend otomatis saat idle:** Jika aplikasi di-minimize ke tray dan video dalam keadaan **pause / tidak ada yang diputar** selama 30 detik berturut-turut, WebView2 disuspend (`TrySuspendAsync`) agar CPU/RAM turun drastis. Jika video/musik sedang diputar, **tidak pernah disuspend**.

## 5. Cara Kerja Fitur Inti

### 5.1 Login Google & Navigasi
- Profil tersimpan portabel di `Data\WebView2\` relatif terhadap direktori `.exe`.
- Menggunakan identitas Edge desktop asli sesuai versi WebView2 terpasang, menghapus tanda `"Microsoft Edge WebView2"` dari Client Hints / `Sec-CH-UA` lewat CDP `Emulation.setUserAgentOverride` agar tidak ditolak Google sebagai embedded webview, tanpa flag otomasi.
- **Zona bebas campur tangan:** Tidak ada aturan adblock maupun skrip yang dijalankan di domain autentikasi & stream Google (`accounts.google.com`, `accounts.youtube.com`, `myaccount.google.com`, `apis.google.com`, `gstatic.com`, `googleusercontent.com`, `googlevideo.com`, `consent.google.com`, `consent.youtube.com`, `ogs.google.com`, `gds.google.com`). Endpoint history/playback (`youtube.com/api/stats/watchtime`, `youtube.com/api/stats/playback`) dan BotGuard (`jnn-pa.googleapis.com`) juga tidak diblokir.
- **Penanganan popup:** Popup dari halaman login/2FA Google (termasuk rantai redirect SSO pihak ketiga yang dibuka dari halaman auth Google) dibuka di jendela anak WebView2 yang berbagi `CoreWebView2Environment` yang sama; tautan video/channel YouTube dibuka di jendela utama; tautan eksternal dibuka di browser bawaan sistem.
- **Kebijakan cadangan login:** Tidak mengambil cookie dari browser lain. Login Google diverifikasi langsung pada runtime WebView2; jika Google memblokir login, eskalasi ke pengguna untuk mempertimbangkan profil Brave terisolasi.

### 5.2 Adblock Multi-Lapis Khusus YouTube (Default: Aktif)
1. **Lapisan Jaringan (`extensions\yt-adblock\`):** Ekstensi Manifest V3 `declarativeNetRequest` (tanpa background worker / content script) memblokir endpoint iklan & pelacakan iklan (`doubleclick.net`, `googlesyndication.com`, `googleadservices.com`, `google-analytics.com`, `adservice.google.com`, `youtube.com/pagead/`, `youtube.com/ptracking`, `youtube.com/api/stats/ads`, `youtube.com/api/stats/atr`, `youtube.com/get_midroll_info`, `youtube.com/youtubei/v1/log_event`, `play.google.com/log`) dengan aturan `allow` prioritas tinggi untuk domain auth & stream & watchtime/playback. Dikontrol lewat `EnableAsync`.
2. **Lapisan Skrip & CSS (`*.youtube.com` aplikasi saja):**
   - Menghapus properti iklan (`adPlacements`, `playerAds`, `adSlots`, `adBreakHeartbeatParams`, `adBreakParams`, `ptrackingUrl`, renderer iklan feed, dan dialog peringatan adblock) dari `ytInitialPlayerResponse`, `fetch`, dan `XMLHttpRequest` (`/youtubei/v1/(player|next|browse)`) sebelum player memprosesnya.
   - CSS ringan menyembunyikan slot iklan di beranda/feed/overlay/enforcement modal.
   - **Auto-skip cadangan:** `MutationObserver` ringan khusus atribut `class` pada `#movie_player` (tanpa polling cepat); jika `.ad-showing` muncul, simpan status mute awal, mute video, lompat ke akhir durasi iklan, klik tombol Skip, lalu kembalikan status mute semula.
3. **Slot Ekstensi Kustom (`extensions\custom\`):** Memuat ekstensi MV3 unpacked tambahan yang diletakkan pengguna di folder ini.

### 5.3 Mesin Anti-Lag & Pengaturan
- **Saklar utama `[Anti-Lag]` di toolbar** (`AntiLagEnabled`, default `true`): menghidupkan/mematikan paket anti-lag tanpa menghapus pilihan sub-opsi (`EffectiveForceH264 = AntiLagEnabled && ForceH264`, `EffectiveDisableVisualBloat = AntiLagEnabled && DisableVisualBloat`).
- **Rincian di menu `Pengaturan`:**
  - `Paksa Codec H.264 (maks 1080p, paling ringan)` — default `true`. Memblokir video codec AV1/VP9/VP09/VP8 agar diputar via H.264 hardware decode; memuat ulang halaman saat status efektif H.264 berubah.
  - `Matikan Efek Berat (Ambient Mode, Preview Hover, Animasi)` — default `true`. Berlaku live tanpa reload dan tanpa batas resolusi.
  - `Sembunyikan Shorts` — default `false`.
  - `Mode Fokus` (sembunyikan rekomendasi samping, komentar, live chat) — default `false`.
  - `SponsorBlock` (`https://sponsor.ajay.app/api/skipSegments/{4charSha256Prefix}?categories=["sponsor","selfpromo"]`) — default `false` (opt-in).
  - `Minimize ke System Tray` — default `true`; `Tombol X ke System Tray` — default `false`.
- **Tombol `Hemat RAM`:** Menurunkan `MemoryUsageTargetLevel = Low`, membersihkan `DiskCache | CacheStorage` (TIDAK menyentuh cookie/DOM storage/password), dan menjalankan `GC.Collect()`.
- **Aksi tambahan di Pengaturan:** `Reset Cache (Tetap Login)`, `Reset Sesi / Logout Total` (dengan konfirmasi), dan `Buka Folder Ekstensi Kustom`.

## 6. Lokasi Output & Verifikasi
- Kode proyek & git repo: `C:\laragon\www\YT`, output portabel: `C:\laragon\www\YT\publish\YTLite.exe` (`dotnet publish -c Release -r win-x64 --no-self-contained -o publish`).
- Verifikasi: unit test `.NET` xUnit (`dotnet test`), unit test JavaScript (`node --test`), build/publish Release, dan uji langsung `publish\YTLite.exe --self-check`.
