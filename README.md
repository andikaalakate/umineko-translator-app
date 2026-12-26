# Umineko Translator

Aplikasi translasi Umineko IDN — satu codebase React Native (Expo SDK 58) untuk Android dan desktop (web export). UI memakai Root Native UI dengan Material Design 3 (`@rootnative/core` + `@rootnative/components`).

Repo ini adalah **pnpm workspace** (bukan npm/yarn):

```
apps/translator/        Expo app @umineko/translator (satu-satunya app)
scripts/build-apk-fast.sh
```

Versi lama (Android Kotlin/Compose di root `android/` dan Desktop VB.NET WinForms di `desktop/`) sudah dihapus. Riwayat git tetap menyimpan versi lama.

## Prasyarat

- Node 20+ dan `pnpm` (versi terpin di `packageManager` root: `pnpm@10.33.0`)
- Untuk Android lokal: JDK 21 (`~/.local/jdks/jdk-21`) dan Android SDK (`~/Android/Sdk`)

## Jalan

```bash
pnpm install --frozen-lockfile
pnpm --filter @umineko/translator start    # Metro dev server
pnpm --filter @umineko/translator web      # web/desktop di browser
pnpm --filter @umineko/translator android  # expo run:android (install ke emulator/HP via USB)
pnpm check:fast                            # turbo: typecheck + test + lint
```

## Android (development build lokal, bukan Expo Go)

Folder native `apps/translator/android/` **di-commit** (pola monorepo referensi): `expo prebuild` hanya dijalankan bila `android/app/build.gradle` hilang atau `app.config.ts` lebih baru.

```bash
./scripts/build-apk-fast.sh                 # release arm64-v8a -> dist-apk/umineko-translator-release.apk
./scripts/build-apk-fast.sh --debug --abi x86_64
```

Signing release saat ini memakai debug keystore template Expo — hanya untuk APK sideload internal, **bukan** signing produksi Play Store.

Opsi cloud (opsional, butuh akun Expo owner): `eas login` lalu `eas build --platform android --profile development`. Profile ada di `apps/translator/eas.json`. EAS tidak wajib; CI tidak menjalankan EAS/Gradle.

## Desktop

Desktop = web export Expo, bukan aplikasi native:

```bash
pnpm --filter @umineko/translator exec expo export --platform web   # -> apps/translator/dist/
pnpm dlx serve -s apps/translator/dist                             # lokal (-s = SPA fallback)
```

PENTING: web export adalah SPA Expo Router. Server statis WAJIB punya
fallback semua path → `index.html` (`serve -s`, Netlify `public/_redirects`
`/* /index.html 200` yang sudah ikut ter-export, atau rewrite Caddy/nginx
setara). Tanpa itu reload/deep-link ke `/login`, `/editor` dll menampilkan
"Unmatched Route — Page could not be found".

Web memakai `tokenStore.web.ts` (localStorage), picker file web, dan unduhan Blob. Tidak ada wrapper Electron/Tauri.

## OAuth GitHub (setup owner)

Device Flow memakai `client_id` publik di `apps/translator/app.config.ts` (`extra.githubClientId`). Nilai kosong = device flow nonaktif; token manual tetap selalu terlihat dan berfungsi.

1. Daftarkan OAuth App GitHub (scope `repo`).
2. Isi `githubClientId` di `app.config.ts` (boleh di-commit).

Token disimpan terenkripsi: `expo-secure-store` di Android, `localStorage` di web. Push hanya terjadi bila validasi `check_chunk.py` lokal lolos (0 error), ke `translation/draft/chunks/<episode>/<stem>_chunk_NNN.json` di work repo.

## Kontrak data

- Packet: `translation/packets/<episode>/<stem>_chunk_NNN.json` (`meta` + `items`, schema snake_case dari `context_builder.py`).
- Hasil: `{"items":[{"line":<int>,"idn":<str>}]}`.
- Draft lokal: `.utproj` (`{version, packet_relpath, results, saved_at}`), autosave dari editor.
- Validator TypeScript adalah port `pipeline/check_chunk.py` (aturan backtick, tag signature, JP span, bracket token, banned terms HIGH/MEDIUM); 17 test paritas ada di `apps/translator/src/domain/__tests__/validator.test.ts`.

## Blocker manual owner (belum dikerjakan)

- Registrasi GitHub OAuth App + isi `extra.githubClientId` (sampai itu device flow nonaktif; token manual tetap jalan).
- E2E login + push satu chunk nyata ke work repo belum pernah dijalankan.
- Verifikasi APK hasil `build-apk-fast.sh` di HP/emulator belum pernah dijalankan.
- Hosting `apps/translator/dist/` untuk desktop (keputusan owner).

## CI

`.github/workflows/ci.yml`: `pnpm install --frozen-lockfile` → `pnpm check:fast` → web export → artifact `web-dist`. Tidak ada Gradle/EAS build di CI.
