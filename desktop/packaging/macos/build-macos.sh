#!/usr/bin/env bash
# Compila K-Loud per macOS e produce dist/K-Loud-<versione>-<rid>.dmg.
#   desktop/packaging/macos/build-macos.sh <osx-arm64|osx-x64> <versione>
# Requisiti: macOS con Xcode (o Command Line Tools) e .NET SDK 10.
# L'app è firmata ad-hoc (nessun account Apple Developer): al primo avvio
# Gatekeeper chiede conferma (tasto destro → Apri).
set -euo pipefail

RID="${1:?rid: osx-arm64 oppure osx-x64}"
VERSION="${2:?versione, es. 1.2.0}"

case "$RID" in
  osx-arm64) ARCH=arm64; ESPTOOL_PLATFORM=macos-arm64 ;;
  osx-x64) ARCH=x86_64; ESPTOOL_PLATFORM=macos-amd64 ;;
  *) echo "RID non supportato: $RID" >&2; exit 1 ;;
esac

HERE="$(cd "$(dirname "$0")" && pwd)"
DESKTOP="$(cd "$HERE/../.." && pwd)"
REPO="$(cd "$DESKTOP/.." && pwd)"
WORK="$DESKTOP/artifacts/macos-$RID"
APP="$WORK/K-Loud.app"
DIST="$REPO/dist"

rm -rf "$WORK"
mkdir -p "$WORK" "$DIST"

echo "==> Libreria nativa Swift ($ARCH)"
swift build --package-path "$DESKTOP/native/KLoudMacNative" -c release --arch "$ARCH" \
  --scratch-path "$WORK/swift"
DYLIB="$(find "$WORK/swift" -name libKLoudMacNative.dylib -ipath '*release*' -print -quit)"
test -f "$DYLIB"

# Scheda Firmware: i firmware compilati (firmware/build-firmware.sh) sono incorporati nell'app,
# esptool (per l'ESP32-C3) va in Contents/MacOS. Senza firmware la scheda lo segnala.
FLASHER="$DESKTOP/src/KLoud.Flasher"
test -f "$FLASHER/Firmware/firmware.json" || echo "Attenzione: firmware mancanti (firmware/build-firmware.sh), la scheda Firmware sarà vuota" >&2
echo "==> esptool ($ESPTOOL_PLATFORM)"
"$DESKTOP/packaging/fetch-esptool.sh" "$ESPTOOL_PLATFORM"

echo "==> App .NET ($RID)"
# Single-file: in Contents/MacOS restano solo file Mach-O (eseguibile e .dylib),
# come richiede la firma del bundle.
dotnet publish "$DESKTOP/src/KLoud.Mac" -c Release -r "$RID" --self-contained \
  -p:Version="$VERSION" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=false \
  -p:DebugType=none -o "$WORK/publish"

echo "==> Bundle K-Loud.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$WORK/publish/." "$APP/Contents/MacOS/"
cp "$DYLIB" "$APP/Contents/MacOS/libKLoudMacNative.dylib"
cp "$FLASHER/Tools/$ESPTOOL_PLATFORM/esptool" "$APP/Contents/MacOS/esptool"
chmod +x "$APP/Contents/MacOS/esptool"
cp "$FLASHER/Tools/$ESPTOOL_PLATFORM/LICENSE-esptool.txt" "$APP/Contents/Resources/" 2>/dev/null || true
rm -f "$APP/Contents/MacOS/"*.pdb
sed "s/@VERSION@/$VERSION/g" "$HERE/Info.plist" > "$APP/Contents/Info.plist"
printf 'APPL????' > "$APP/Contents/PkgInfo"

swift "$HERE/make-icon.swift" "$WORK/K-Loud.iconset"
iconutil -c icns "$WORK/K-Loud.iconset" -o "$APP/Contents/Resources/K-Loud.icns"

echo "==> Firma ad-hoc"
# Prima le librerie, poi il bundle (che firma l'eseguibile principale).
find "$APP/Contents/MacOS" -type f ! -name K-Loud -print0 \
  | xargs -0 -I{} codesign --force --sign - --timestamp=none "{}" 2>&1 | grep -v "replacing existing signature" || true
codesign --force --sign - --timestamp=none --options runtime \
  --entitlements "$HERE/entitlements.plist" "$APP"
codesign --verify --deep --strict "$APP"

echo "==> Immagine disco"
STAGE="$WORK/dmg"
mkdir -p "$STAGE"
cp -R "$APP" "$STAGE/"
ln -s /Applications "$STAGE/Applications"
DMG="$DIST/K-Loud-$VERSION-$RID.dmg"
rm -f "$DMG"
hdiutil create -volname "K-Loud $VERSION" -srcfolder "$STAGE" -fs HFS+ -format UDZO -ov "$DMG"

echo "Creato $DMG"
