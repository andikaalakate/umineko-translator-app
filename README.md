# Umineko Translator

Aplikasi editor chunk terjemahan JP/EN → Bahasa Indonesia khusus proyek *Umineko When They Cry* (terjemahan Indonesia). Aplikasi ini dipakai translator tim untuk mengerjakan packet per chunk dari repo kerja, memvalidasinya secara lokal dengan aturan yang sama seperti pipeline repo kerja, lalu mengekspor hasilnya — hasil yang valid dapat di-push langsung ke repo kerja lewat GitHub API.

Prioritas pengembangan: **Android** (Kotlin + Jetpack Compose, folder [`android/`](android/)) terlebih dahulu, lalu **Desktop** (VB.NET WinForms, .NET Framework 4.8, folder [`desktop/`](desktop/)).

Screenshot: belum ada.

## Fitur v1

- **Login GitHub**: OAuth Device Flow (tampil `user_code` + URL verifikasi, polling sampai token terbit). Token disimpan aman (Android: EncryptedSharedPreferences; Desktop: DPAPI). Bila OAuth App belum didaftarkan owner, **token manual (fine-grained PAT)** dapat ditempel di layar Pengaturan sebagai fallback yang selalu tersedia.
- **Daftar episode/file** dari `tasks.yaml` repo kerja (status `done|proses|belum` adalah keputusan manual leader — aplikasi hanya membacanya, tidak menyimpulkannya dari file).
- **Editor per chunk/per baris**: teks EN, JP, `existing_idn`, saran translation memory (`tm_matches`, tap untuk memakai), hit glosarium, speaker + voice profile, dan konteks baris sebelum/sesudah. Baris non-translatable tampil read-only.
- **Validator lokal** (`ChunkValidator`) yang meniru persis aturan `pipeline/check_chunk.py` di repo kerja: entry hilang, teks kosong, trailing whitespace, backtick wajib/nyasar, lead-space hilang, tag bocor (`{NOTE:` dst.), tag-signature mismatch, JP inline span berubah, bracket token mismatch, banned term HIGH/MEDIUM. Badge error tampil realtime saat mengetik.
- **Export**: hasil JSON `{"items":[{"line":…,"idn":…}]}` ke folder pilihan (SAF di Android) dan/atau proyek `.utproj` (JSON, berisi `packet_relpath`, `results` per baris, `saved_at`) untuk kerja offline; draft tersimpan otomatis di perangkat.
- **Push**: chunk yang lolos validasi dapat di-commit ke `translation/draft/chunks/<episode>/<stem>_chunk_NNN.json` di repo kerja lewat GitHub Contents API. Push **ditolak bila validasi masih ber-error**.

## Cara build

Build hanya diverifikasi lewat GitHub Actions (lihat [tab Actions](https://github.com/andikaalakate/umineko-translator-app/actions)); mesin pengembangan tanpa Android SDK/.NET tidak dapat mem-build secara lokal.

### Android

- Workflow `android.yml` di GitHub Actions menjalankan `./gradlew :app:assembleDebug` (dan `assembleRelease` unsigned pada tag `v*`) lalu mengunggah APK sebagai artifact; pada tag `v*` APK dirilis ke GitHub Release sebagai `umineko-translator-android-<version>.apk` untuk **sideload**. Tidak ada signing keystore yang di-commit di v1.
- Build sendiri: butuh JDK 17 + Android SDK, lalu `cd android && ./gradlew :app:assembleDebug` (APK debug di `android/app/build/outputs/apk/debug/`).

### Desktop

- Workflow `desktop.yml` (runner Windows) mem-build solusi VB.NET dengan MSBuild (`Configuration=Release`) lalu mengemas folder publish menjadi `umineko-translator-desktop-<version>.zip`; pada tag `v*` zip diunggah ke GitHub Release yang sama.
- Build sendiri: Visual Studio / MSBuild dengan .NET Framework 4.8 targeting pack, build `desktop/UminekoTranslator.Desktop.sln` konfigurasi Release.

Status build terkini dapat dicek di [GitHub Actions — umineko-translator-app](https://github.com/andikaalakate/umineko-translator-app/actions).

## Setup owner: GitHub OAuth App

Device Flow butuh satu OAuth App milik owner yang dipakai bersama Android dan Desktop (device flow tidak butuh callback per platform):

1. Di GitHub: **Settings → Developer settings → OAuth Apps → New OAuth App**. Isi nama dan homepage; callback URL boleh kosong.
2. Salin **Client ID** (identifier publik, bukan secret):
   - Android: isi ke Gradle property `githubClientId` — di `android/app/build.gradle.kts` (property dibaca dari `-PgithubClientId=…` atau `gradle.properties`), menjadi `BuildConfig.GITHUB_CLIENT_ID`.
   - Desktop: isi konstanta `GitHubClientId` di `desktop/UminekoTranslator.Desktop/Config.vb`.
3. Tanpa Client ID, device flow nonaktif dan aplikasi menampilkan pesan itu — login tetap bisa lewat **token manual** (fine-grained PAT dengan Contents: write ke repo kerja).

Langkah manual owner lain (di luar repo ini, tidak dikerjakan kode): secret `SYNC_TOKEN` di repo kerja untuk CI sinkronisasi, registrasi OAuth App di atas, dan push E2E pertama dari aplikasi.

## Repo terkait

- `andikaalakate/umineko-idn-translation-work` — repo kerja privat tim: sumber baris JP/EN (`source/parsed/`), packet chunk, `tasks.yaml`, glosarium/TM, dan tempat hasil terjemahan baru disimpan. Isinya tidak dirinci di sini.
- [`andikaalakate/umineko-scripting-idn`](https://github.com/andikaalakate/umineko-scripting-idn) — **canon** terjemahan Indonesia dan sumber progress sesungguhnya; perubahan masuk lewat PR telaah per-episode yang di-merge manual leader.
- [`andikaalakate/umineko-indo`](https://github.com/andikaalakate/umineko-indo) — website progres (https://umineko-indo.vercel.app), digenerate dari `tasks.yaml` repo kerja.
