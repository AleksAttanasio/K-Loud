#!/usr/bin/env bash
# Scarica esptool (binario standalone di Espressif) per l'installer del firmware e ne
# verifica lo SHA-256. Serve solo l'eseguibile esptool: gli altri tool del pacchetto no.
#   desktop/packaging/fetch-esptool.sh <win|macos-arm64|macos-amd64> [cartella]
# Default: desktop/src/KLoud.Flasher/Tools/<piattaforma>/ (non versionata).
# esptool è GPLv2: accanto all'eseguibile viene copiata la licenza.
set -euo pipefail

VERSION="5.7.0"
PLATFORM="${1:?piattaforma: win, macos-arm64 o macos-amd64}"
HERE="$(cd "$(dirname "$0")" && pwd)"
OUT="${2:-$HERE/../src/KLoud.Flasher/Tools/$PLATFORM}"

case "$PLATFORM" in
  win)         ASSET="esptool-v$VERSION-windows-amd64.zip"; SHA="c97911246149141eab535b3a6dd5367cd3c16ba17098bce27ac6af780708c9e9"; EXE="esptool.exe" ;;
  macos-arm64) ASSET="esptool-v$VERSION-macos-arm64.tar.gz"; SHA="91ed98320f1f591ba9c2895bf3b85bdda1a64542447fc314547dbd67cd43623c"; EXE="esptool" ;;
  macos-amd64) ASSET="esptool-v$VERSION-macos-amd64.tar.gz"; SHA="a4774eb68d458e8159e3035fd0c4a18542b7fca5bd06482cf258b33f587a77a9"; EXE="esptool" ;;
  *) echo "Piattaforma non supportata: $PLATFORM" >&2; exit 1 ;;
esac

if [ -f "$OUT/$EXE" ]; then
  echo "esptool già presente in $OUT"
  exit 0
fi

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT
curl -fsSL -o "$TMP/$ASSET" "https://github.com/espressif/esptool/releases/download/v$VERSION/$ASSET"

if command -v sha256sum > /dev/null; then ACTUAL="$(sha256sum "$TMP/$ASSET" | cut -d' ' -f1)"
else ACTUAL="$(shasum -a 256 "$TMP/$ASSET" | cut -d' ' -f1)"; fi
if [ "$ACTUAL" != "$SHA" ]; then
  echo "SHA-256 di $ASSET non valido: $ACTUAL" >&2
  exit 1
fi

mkdir -p "$TMP/x" "$OUT"
case "$ASSET" in
  *.zip)
    if command -v unzip > /dev/null; then unzip -q "$TMP/$ASSET" -d "$TMP/x"
    else python -m zipfile -e "$TMP/$ASSET" "$TMP/x"; fi ;;
  *) tar -xzf "$TMP/$ASSET" -C "$TMP/x" ;;
esac
FOUND="$(find "$TMP/x" -type f -name "$EXE" -print -quit)"
LICENSE="$(find "$TMP/x" -type f -name LICENSE -print -quit)"
test -f "$FOUND"
cp "$FOUND" "$OUT/$EXE"
chmod +x "$OUT/$EXE"
[ -n "$LICENSE" ] && cp "$LICENSE" "$OUT/LICENSE-esptool.txt"
echo "esptool $VERSION in $OUT"
