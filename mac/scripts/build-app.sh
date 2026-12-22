#!/bin/bash
# Builds "Yajes Plus.app" for one Mac architecture and packs it into a .dmg.
#   mac/scripts/build-app.sh arm64   (Apple Silicon)   or   mac/scripts/build-app.sh x64   (Intel)
# Needs: macOS with the .NET 8 SDK (sips, iconutil, codesign and hdiutil come with macOS).
# Output: mac/out/<arch>/Yajes Plus.app and mac/out/YajesPlus-mac-<version>-<arch>.dmg
# The app is signed ad hoc ("-"): it runs on the Mac that built it, and on other Macs after the steps in docs/MAC.md.
# Signing with an Apple Developer ID and notarizing is described there too (needs the owner's Apple account).
set -euo pipefail

ARCH="${1:-arm64}"
case "$ARCH" in arm64|x64) ;; *) echo "usage: $0 arm64|x64" >&2; exit 2 ;; esac

MAC_DIR="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$MAC_DIR/out"
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$MAC_DIR/Directory.Build.props" | head -1)"
BUILD="${BUILD_NUMBER:-${GITHUB_RUN_NUMBER:-1}}"
APP="$OUT/$ARCH/Yajes Plus.app"
PUBLISH="$OUT/publish-$ARCH"

echo "Yajes Plus for Mac $VERSION ($ARCH), build $BUILD"
rm -rf "$OUT/$ARCH" "$PUBLISH"
mkdir -p "$OUT/$ARCH"

dotnet publish "$MAC_DIR/src/App/YajesPlus.Mac.csproj" -c Release -r "osx-$ARCH" --self-contained true \
  -p:UseAppHost=true -p:PublishSingleFile=false -p:DebugType=none -p:DebugSymbols=false -o "$PUBLISH" -v minimal

# Bundle layout: everything the app needs sits next to its executable in Contents/MacOS.
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$PUBLISH/." "$APP/Contents/MacOS/"
rm -f "$APP/Contents/MacOS/"*.pdb
# Selenium Manager for the other systems is not needed in a Mac app.
rm -rf "$APP/Contents/MacOS/selenium-manager/windows" "$APP/Contents/MacOS/selenium-manager/linux"
# The interface and page scripts are not code: they go to Contents/Resources (the app finds them there, MacPaths.Resources),
# so Contents/MacOS holds only the executable, its libraries and the .NET assemblies, as codesign expects.
for dir in WebUI wa mac-web; do mv "$APP/Contents/MacOS/$dir" "$APP/Contents/Resources/$dir"; done
chmod +x "$APP/Contents/MacOS/YajesPlus" "$APP/Contents/MacOS/selenium-manager/macos/selenium-manager"
sed -e "s/__VERSION__/$VERSION/" -e "s/__BUILD__/$BUILD/" "$MAC_DIR/packaging/Info.plist" > "$APP/Contents/Info.plist"
printf 'APPL????' > "$APP/Contents/PkgInfo"

# App icon from the Yajes logo (mac/packaging/AppIcon-1024.png).
ICONSET="$OUT/AppIcon.iconset"
rm -rf "$ICONSET" && mkdir -p "$ICONSET"
for size in 16 32 128 256 512; do
  sips -z $size $size "$MAC_DIR/packaging/AppIcon-1024.png" --out "$ICONSET/icon_${size}x${size}.png" >/dev/null
  double=$((size * 2))
  sips -z $double $double "$MAC_DIR/packaging/AppIcon-1024.png" --out "$ICONSET/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/AppIcon.icns"
rm -rf "$ICONSET"

# Ad hoc signature: every file in Contents/MacOS first (the .NET assemblies and the interface files sit next to the
# executable, and codesign treats everything there as code, so each one needs its own signature; for files that are not
# Mach-O it is kept in extended attributes), then the bundle. (A Developer ID build replaces "-" with the identity and
# adds --options runtime and the entitlements; see docs/MAC.md.)
SIGN_ID="${MAC_SIGN_IDENTITY:--}"
# The main executable is signed with the bundle (signing it alone already checks the whole bundle), so it is skipped here.
while IFS= read -r -d '' file; do
  [ "$file" = "$APP/Contents/MacOS/YajesPlus" ] && continue
  codesign --force --sign "$SIGN_ID" --timestamp=none "$file" >/dev/null 2>&1 \
    || { echo "codesign failed: $file" >&2; codesign --force --sign "$SIGN_ID" --timestamp=none "$file"; }
done < <(find "$APP/Contents/MacOS" -type f -print0)
codesign --force --sign "$SIGN_ID" --timestamp=none "$APP"
codesign --verify --verbose=2 "$APP"
lipo -archs "$APP/Contents/MacOS/YajesPlus" || true

# Disk image: the app, a link to Applications, and the first-open steps.
STAGE="$OUT/dmg-$ARCH"
rm -rf "$STAGE" && mkdir -p "$STAGE"
cp -R "$APP" "$STAGE/"
ln -s /Applications "$STAGE/Applications"
cp "$MAC_DIR/packaging/README-FIRST.txt" "$STAGE/Read me first - اقرأني أولا.txt"
DMG="$OUT/YajesPlus-mac-$VERSION-$ARCH.dmg"
rm -f "$DMG"
hdiutil create -volname "Yajes Plus $VERSION" -srcfolder "$STAGE" -ov -format UDZO -imagekey zlib-level=9 "$DMG" >/dev/null
rm -rf "$STAGE"
du -h "$DMG"
echo "$DMG"
