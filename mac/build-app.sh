#!/bin/bash
# Builds dist/shutupandtype.app (Apple silicon + Intel) and dist/shutupandtype-mac.zip. Needs macOS with Xcode.
# The app is ad-hoc signed, not notarized: macOS asks once before the first launch.
set -euo pipefail
cd "$(dirname "$0")"

version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' ../src/ShutUpAndType/ShutUpAndType.csproj)
dist=../dist
app=$dist/shutupandtype.app

swift build -c release --arch arm64 --arch x86_64
bin=$(swift build -c release --arch arm64 --arch x86_64 --show-bin-path)

rm -rf "$app" "$dist/shutupandtype-mac.zip"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp "$bin/shutupandtype" "$app/Contents/MacOS/shutupandtype"
sed "s/__VERSION__/$version/g" Info.plist > "$app/Contents/Info.plist"
cp AppIcon.icns "$app/Contents/Resources/AppIcon.icns"
# The window is the same page as on Windows.
cp ../src/ShutUpAndType/ui/index.html "$app/Contents/Resources/index.html"

codesign --force --sign - --identifier dev.madeat3am.shutupandtype "$app"
codesign --verify --verbose "$app"
lipo -info "$app/Contents/MacOS/shutupandtype"

ditto -c -k --sequesterRsrc --keepParent "$app" "$dist/shutupandtype-mac.zip"
echo "Built shutupandtype $version: $dist/shutupandtype-mac.zip"
