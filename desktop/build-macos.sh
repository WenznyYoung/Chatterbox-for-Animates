#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
rid=${1:?Expected osx-arm64 or osx-x64}
bundle=${2:?Expected a new output path ending in .app}
case "$rid" in osx-arm64|osx-x64) ;; *) exit 2 ;; esac
if [[ "$(uname -s)" != Darwin || "$bundle" != *.app || -e "$bundle" || -L "$bundle" ]]; then
  echo "Run on macOS with a new .app path." >&2
  exit 2
fi
dotnet restore desktop --locked-mode -p:NuGetAuditMode=all -warnaserror
mkdir -p "$bundle/Contents/MacOS" "$bundle/Contents/Resources"
cp desktop/Info.plist "$bundle/Contents/"
plutil -lint "$bundle/Contents/Info.plist"
dotnet publish desktop -c Release -r "$rid" --self-contained true --no-restore -warnaserror -o "$bundle/Contents/MacOS"
chmod +x "$bundle/Contents/MacOS/Chatterbox"
# Keep managed assemblies inside the host and sign nested Mach-O binaries first.
for lib in "$bundle"/Contents/MacOS/*.dylib; do
  codesign --force --sign - --timestamp=none "$lib"
done
codesign --force --sign - --timestamp=none "$bundle"
codesign --verify --deep --strict --verbose=2 "$bundle"
