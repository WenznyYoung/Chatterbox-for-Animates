#!/bin/bash
# Run this on macOS. The host can verify a bundle for either architecture.
set -euo pipefail
rid=${1:?Expected osx-arm64 or osx-x64}
work=${2:?Expected an absolute, empty staging directory}
case "$rid" in
  osx-arm64) arch=arm64 ;;
  osx-x64) arch=x86_64 ;;
  *) exit 2 ;;
esac
[[ "$work" == /* ]]
mkdir -p "$work"
bash "$(dirname "$0")/build-macos.sh" "$rid" "$work/Chatterbox.app"
cd "$work"
zip="Chatterbox-v1.1.0-macos-beta.3-$rid.zip"
ditto -c -k --norsrc --keepParent Chatterbox.app "$zip"
shasum -a 256 "$zip" | tee "$zip.sha256"
ditto -x -k "$zip" "Test Install"
app="Test Install/Chatterbox.app"
codesign --verify --deep --strict --verbose=2 "$app"
test -x "$app/Contents/MacOS/Chatterbox"
lipo "$app/Contents/MacOS/Chatterbox" -verify_arch "$arch"
test -s "$app/Contents/Resources/Chatterbox.icns"
test -s "$app/Contents/Resources/licenses/Apache-2.0.txt"
for lib in "$app"/Contents/MacOS/*.dylib; do
  lipo "$lib" -verify_arch "$arch"
done
unzip -tq "$zip"
