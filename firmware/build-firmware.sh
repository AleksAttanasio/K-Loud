#!/usr/bin/env bash
# Compila i firmware per l'installer: Nano ed ESP32-C3, testi in inglese e italiano.
#   firmware/build-firmware.sh [--setup] [cartella di uscita]
# Uscita (default desktop/src/KLoud.Flasher/Firmware): nano-en.hex, nano-it.hex,
# c3-en.bin, c3-it.bin (immagine unica da scrivere a 0x0) e firmware.json con le versioni.
# --setup installa prima core e librerie alle versioni usate per le release.
# Equivalente per Windows: firmware/build-firmware.ps1.
set -euo pipefail

AVR_CORE="arduino:avr@1.8.8"
ESP32_CORE="esp32:esp32@3.3.12"
ESP32_URL="https://espressif.github.io/arduino-esp32/package_esp32_index.json"
LIBS=("U8g2@2.36.19" "AltSoftSerial@1.4")

HERE="$(cd "$(dirname "$0")" && pwd)"
REPO="$(cd "$HERE/.." && pwd)"

SETUP=0
if [ "${1:-}" = "--setup" ]; then SETUP=1; shift; fi
OUT="${1:-$REPO/desktop/src/KLoud.Flasher/Firmware}"

if [ "$SETUP" = 1 ]; then
  arduino-cli core update-index --additional-urls "$ESP32_URL"
  arduino-cli core install "$AVR_CORE"
  arduino-cli core install "$ESP32_CORE" --additional-urls "$ESP32_URL"
  arduino-cli lib install "${LIBS[@]}"
fi

BUILD="$(mktemp -d)"
trap 'rm -rf "$BUILD"' EXIT
mkdir -p "$OUT"

version() { sed -n 's/^#define FW_VERSION "\(.*\)"/\1/p' "$1"; }
NANO_VERSION="$(version "$HERE/K-Loud/config.h")"
C3_VERSION="$(version "$HERE/K-Loud-ESP32C3/config.h")"

for LANG_ID in en it; do
  [ "$LANG_ID" = it ] && LANG_NUM=2 || LANG_NUM=1
  FLAGS="compiler.cpp.extra_flags=-DKLOUD_LANG=$LANG_NUM"

  echo "==> Nano ($LANG_ID)"
  arduino-cli compile --fqbn arduino:avr:nano --build-property "$FLAGS" \
    --output-dir "$BUILD/nano-$LANG_ID" "$HERE/K-Loud"
  cp "$BUILD/nano-$LANG_ID/K-Loud.ino.hex" "$OUT/nano-$LANG_ID.hex"

  echo "==> ESP32-C3 ($LANG_ID)"
  arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc --build-property "$FLAGS" \
    --output-dir "$BUILD/c3-$LANG_ID" "$HERE/K-Loud-ESP32C3"
  # merged.bin arriva a 4 MB riempiti di 0xFF dopo l'app: si toglie il riempimento finale (scrittura più
  # rapida, installer più piccolo; le impostazioni salvate nell'NVS restano).
  python3 - "$BUILD/c3-$LANG_ID/K-Loud-ESP32C3.ino.merged.bin" "$OUT/c3-$LANG_ID.bin" <<'PY'
import sys
data = open(sys.argv[1], "rb").read().rstrip(b"\xff")
data += b"\xff" * (-len(data) % 4)
open(sys.argv[2], "wb").write(data)
PY
done

cat > "$OUT/firmware.json" <<JSON
{
  "versions": { "nano": "$NANO_VERSION", "c3": "$C3_VERSION" },
  "files": {
    "nano-en": "nano-en.hex",
    "nano-it": "nano-it.hex",
    "c3-en": "c3-en.bin",
    "c3-it": "c3-it.bin"
  }
}
JSON

echo "Firmware in $OUT:"
ls -l "$OUT"
