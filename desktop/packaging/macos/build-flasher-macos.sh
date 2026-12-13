#!/usr/bin/env bash
# Compila l'installer del firmware per macOS: "K-Loud Firmware.app" e
# dist/K-Loud-Firmware-<versione>-<rid>.dmg (si apre e si lancia direttamente dal dmg).
#   desktop/packaging/macos/build-flasher-macos.sh <osx-arm64|osx-x64> <versione>
# Requisiti: macOS con Xcode (o Command Line Tools), .NET SDK 10, i firmware in
# desktop/src/KLoud.Flasher/Firmware (firmware/build-firmware.sh). esptool viene scaricato
# da desktop/packaging/fetch-esptool.sh e messo in Contents/MacOS accanto all'eseguibile.
# Firma ad-hoc come l'app: al primo avvio Gatekeeper chiede conferma.
set -euo pipefail

RID="${1:?rid: osx-arm64 oppure osx-x64}"
VERSION="${2:?versione, es. 1.2.0}"

case "$RID" in
  osx-arm64) ESPTOOL_PLATFORM=macos-arm64 ;;
  osx-x64) ESPTOOL_PLATFORM=macos-amd64 ;;
  *) echo "RID non supportato: $RID" >&2; exit 1 ;;
esac

HERE="$(cd "$(dirname "$0")" && pwd)"
DESKTOP="$(cd "$HERE/../.." && pwd)"
REPO="$(cd "$DESKTOP/.." && pwd)"
FLASHER="$DESKTOP/src/KLoud.Flasher"
WORK="$DESKTOP/artifacts/macos-flasher-$RID"
APP="$WORK/K-Loud Firmware.app"
DIST="$REPO/dist"

test -f "$FLASHER/Firmware/firmware.json" || { echo "Firmware mancanti: esegui firmware/build-firmware.sh" >&2; exit 1; }

rm -rf "$WORK"
mkdir -p "$WORK" "$DIST"

echo "==> esptool ($ESPTOOL_PLATFORM)"
"$DESKTOP/packaging/fetch-esptool.sh" "$ESPTOOL_PLATFORM"

echo "==> Installer del firmware .NET ($RID)"
dotnet publish "$FLASHER" -c Release -r "$RID" --self-contained \
  -p:Version="$VERSION" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=false \
  -p:DebugType=none -o "$WORK/publish"

echo "==> Bundle"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$WORK/publish/." "$APP/Contents/MacOS/"
rm -f "$APP/Contents/MacOS/"*.pdb
# Il codice eseguibile va in Contents/MacOS (non in Resources), come richiede la firma del bundle.
cp "$FLASHER/Tools/$ESPTOOL_PLATFORM/esptool" "$APP/Contents/MacOS/esptool"
chmod +x "$APP/Contents/MacOS/esptool"
cp "$FLASHER/Tools/$ESPTOOL_PLATFORM/LICENSE-esptool.txt" "$APP/Contents/Resources/" 2>/dev/null || true
sed "s/@VERSION@/$VERSION/g" "$HERE/Info-Flasher.plist" > "$APP/Contents/Info.plist"
printf 'APPL????' > "$APP/Contents/PkgInfo"

swift "$HERE/make-icon.swift" "$WORK/K-Loud.iconset"
iconutil -c icns "$WORK/K-Loud.iconset" -o "$APP/Contents/Resources/K-Loud.icns"

echo "==> Firma ad-hoc"
# Librerie ed esptool (eseguibile PyInstaller a sé, che estrae le sue librerie in una cartella
# temporanea) senza hardened runtime; poi il bundle, che firma l'eseguibile principale.
find "$APP/Contents/MacOS" -type f ! -name K-Loud-Firmware -print0 \
  | xargs -0 -I{} codesign --force --sign - --timestamp=none "{}" 2>&1 | grep -v "replacing existing signature" || true
codesign --force --sign - --timestamp=none --options runtime \
  --entitlements "$HERE/entitlements-flasher.plist" "$APP"
codesign --verify --deep --strict "$APP"

echo "==> Immagine disco"
STAGE="$WORK/dmg"
mkdir -p "$STAGE"
cp -R "$APP" "$STAGE/"
DMG="$DIST/K-Loud-Firmware-$VERSION-$RID.dmg"
rm -f "$DMG"
hdiutil create -volname "K-Loud Firmware $VERSION" -srcfolder "$STAGE" -fs HFS+ -format UDZO -ov "$DMG"

echo "Creato $DMG"
