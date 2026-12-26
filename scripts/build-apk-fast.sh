#!/usr/bin/env bash
# Fast local APK build for the Umineko Translator Expo RN app.
#   scripts/build-apk-fast.sh [--abi arm64-v8a|x86_64] [--release|--debug]
# Defaults: --abi arm64-v8a (real phones), --release (phone-installable).
# Port dari keluarga monorepo scripts/build-apk-fast.sh (satu app, tanpa variant).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
APP_DIR="${ROOT}/apps/translator"

ABI="arm64-v8a"; TYPE="release"
while [ $# -gt 0 ]; do
  case "$1" in
    --abi) ABI="${2:?'--abi needs a value'}"; shift 2 ;;
    --abi=*) ABI="${1#--abi=}"; shift ;;
    --release) TYPE="release"; shift ;;
    --debug) TYPE="debug"; shift ;;
    *) echo "unknown arg: $1" >&2; exit 2 ;;
  esac
done
case "${ABI}" in arm64-v8a|x86_64) ;; *) echo "abi must be arm64-v8a|x86_64 (got: ${ABI})" >&2; exit 2 ;; esac

export JAVA_HOME="${JAVA_HOME:-${HOME}/.local/jdks/jdk-21}"
export ANDROID_HOME="${ANDROID_HOME:-${HOME}/Android/Sdk}"
export ANDROID_SDK_ROOT="${ANDROID_SDK_ROOT:-${ANDROID_HOME}}"
[ -x "${JAVA_HOME}/bin/java" ] || { echo "JAVA_HOME java not found: ${JAVA_HOME}/bin/java" >&2; exit 1; }
[ -d "${ANDROID_HOME}" ] || { echo "ANDROID_HOME not found: ${ANDROID_HOME}" >&2; exit 1; }
export EXPO_PUBLIC_GITHUB_CLIENT_ID="${EXPO_PUBLIC_GITHUB_CLIENT_ID:-}"

# Phone defaults in android/gradle.properties. Idempotent; -PreactNativeArchitectures
# below still wins at build time, so this file default stays arm64-v8a even for x86_64 builds.
ensure_gradle_props() {
  local f="$1" key val
  [ -f "${f}" ] || return 0
  set_prop() { # key value: replace in place, else append
    if grep -q "^$1=" "${f}"; then sed -i "s|^$1=.*|$1=$2|" "${f}";
    else printf '%s=%s\n' "$1" "$2" >> "${f}"; fi
  }
  set_prop org.gradle.jvmargs "-Xmx4096m -XX:MaxMetaspaceSize=1g"
  set_prop reactNativeArchitectures "arm64-v8a"
  # Appended properties must always start on their own line: prebuild may
  # leave gradle.properties without a trailing newline (Expo SDK 58 does),
  # and concatenating onto the last value corrupts properties such as
  # expo.inlineModules.watchedDirectories=[].
  ensure_trailing_newline() { [ -z "$(tail -c 1 "${f}")" ] || printf '\n' >> "${f}"; }
  ensure_prop() { grep -q "^$1=" "${f}" || { ensure_trailing_newline; printf '%s=%s\n' "$1" "$2" >> "${f}"; }; }
  ensure_prop org.gradle.caching true
  ensure_prop org.gradle.configuration-cache false
  ensure_prop org.gradle.parallel true
}

# Prebuild only when android/ is missing or app.config is newer than the
# generated build.gradle. --no-clean preserves caches; clean only if missing.
NEED_PREBUILD=0
if [ ! -d "${APP_DIR}/android/app" ]; then
  NEED_PREBUILD=1
elif [ ! -f "${APP_DIR}/android/app/build.gradle" ]; then
  NEED_PREBUILD=1
else
  for cfg in "${APP_DIR}"/app.config.*; do
    if [ -e "${cfg}" ] && [ "${cfg}" -nt "${APP_DIR}/android/app/build.gradle" ]; then NEED_PREBUILD=1; fi
  done
fi
if [ "${NEED_PREBUILD}" = 1 ]; then
  echo "==> expo prebuild (apps/translator)"
  (cd "${APP_DIR}" && pnpm exec expo prebuild --platform android --no-clean)
fi
ensure_gradle_props "${APP_DIR}/android/gradle.properties"

grep -qx 'dist-apk/' "${ROOT}/.gitignore" 2>/dev/null || printf '\ndist-apk/\n' >> "${ROOT}/.gitignore"

CAP="$(tr '[:lower:]' '[:upper:]' <<< "${TYPE:0:1}")${TYPE:1}"
GRADLE_FLAGS=()
[ "${FAST_NO_DAEMON:-0}" = 1 ] && GRADLE_FLAGS+=(--no-daemon)

START="$(date +%s)"
echo "==> gradlew assemble${CAP} abi=${ABI} type=${TYPE}"
"${APP_DIR}/android/gradlew" -p "${APP_DIR}/android" "assemble${CAP}" \
  "-PreactNativeArchitectures=${ABI}" "${GRADLE_FLAGS[@]+"${GRADLE_FLAGS[@]}"}"

APK_OUT="${APP_DIR}/android/app/build/outputs/apk/${TYPE}/app-${TYPE}.apk"
mkdir -p "${ROOT}/dist-apk"
install -m 0644 "${APK_OUT}" "${ROOT}/dist-apk/umineko-translator-${TYPE}.apk"
echo "APK: ${ROOT}/dist-apk/umineko-translator-${TYPE}.apk ($(date -d "@$(( $(date +%s) - START ))" +%M:%S 2>/dev/null || echo elapsed) elapsed)"
ls -lh "${ROOT}/dist-apk/umineko-translator-${TYPE}.apk"
