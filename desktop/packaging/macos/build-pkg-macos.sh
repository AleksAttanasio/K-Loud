#!/usr/bin/env bash
# Installer combinato macOS: dist/K-Loud-<versione>-<rid>.pkg con l'app K-Loud e l'installer
# del firmware, entrambi in /Applications; a fine installazione si apre l'installer del firmware.
#   desktop/packaging/macos/build-pkg-macos.sh <osx-arm64|osx-x64> <versione>
# Usa le .app già prodotte da build-macos.sh e build-flasher-macos.sh (desktop/artifacts/).
# Il pacchetto non è firmato con un Developer ID: al primo avvio Gatekeeper chiede conferma.
set -euo pipefail

RID="${1:?rid: osx-arm64 oppure osx-x64}"
VERSION="${2:?versione, es. 1.2.0}"

case "$RID" in
  osx-arm64) HOSTARCH=arm64 ;;
  osx-x64) HOSTARCH=x86_64 ;;
  *) echo "RID non supportato: $RID" >&2; exit 1 ;;
esac

HERE="$(cd "$(dirname "$0")" && pwd)"
DESKTOP="$(cd "$HERE/../.." && pwd)"
REPO="$(cd "$DESKTOP/.." && pwd)"
APP="$DESKTOP/artifacts/macos-$RID/K-Loud.app"
FLASHER="$DESKTOP/artifacts/macos-flasher-$RID/K-Loud Firmware.app"
WORK="$DESKTOP/artifacts/macos-pkg-$RID"
DIST="$REPO/dist"

test -d "$APP" || { echo "Manca $APP: esegui build-macos.sh $RID $VERSION" >&2; exit 1; }
test -d "$FLASHER" || { echo "Manca $FLASHER: esegui build-flasher-macos.sh $RID $VERSION" >&2; exit 1; }

rm -rf "$WORK"
mkdir -p "$WORK/root-app/Applications" "$WORK/root-firmware/Applications" "$WORK/resources" "$DIST"
# ditto conserva firme e attributi estesi delle .app.
ditto "$APP" "$WORK/root-app/Applications/K-Loud.app"
ditto "$FLASHER" "$WORK/root-firmware/Applications/K-Loud Firmware.app"

# Componenti non rilocabili: vanno sempre in /Applications anche se esiste una copia altrove.
component_plist() {
  pkgbuild --analyze --root "$1" "$2"
  plutil -replace 0.BundleIsRelocatable -bool NO "$2"
}
component_plist "$WORK/root-app" "$WORK/app-component.plist"
component_plist "$WORK/root-firmware" "$WORK/firmware-component.plist"

echo "==> Pacchetti dei componenti"
pkgbuild --root "$WORK/root-app" --component-plist "$WORK/app-component.plist" \
  --identifier com.kloud.app --version "$VERSION" --install-location / "$WORK/app.pkg"
pkgbuild --root "$WORK/root-firmware" --component-plist "$WORK/firmware-component.plist" \
  --scripts "$HERE/pkg/scripts-firmware" \
  --identifier com.kloud.firmware --version "$VERSION" --install-location / "$WORK/firmware.pkg"

echo "==> Pacchetto combinato"
cp -R "$HERE/pkg/resources/." "$WORK/resources/"
sed -e "s/@VERSION@/$VERSION/g" -e "s/@HOSTARCH@/$HOSTARCH/g" "$HERE/pkg/distribution.xml" > "$WORK/distribution.xml"
PKG="$DIST/K-Loud-$VERSION-$RID.pkg"
rm -f "$PKG"
productbuild --distribution "$WORK/distribution.xml" --resources "$WORK/resources" \
  --package-path "$WORK" "$PKG"

echo "Creato $PKG"
