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
resources="$bundle/Contents/Resources"
# Convert the project's own chat bubble logo to a Finder icon.
icons=$(mktemp -d)/Chatterbox.iconset
mkdir "$icons"
for size in 16 32 128 256 512; do
  sips -z "$size" "$size" docs/guide/chatterbox.png --out "$icons/icon_${size}x${size}.png" >/dev/null
  sips -z "$((2*size))" "$((2*size))" docs/guide/chatterbox.png --out "$icons/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$icons" -o "$resources/Chatterbox.icns"
# Include the licenses of the runtime and libraries with each self-contained app.
licenses="$resources/licenses"
mkdir "$licenses"
cp LICENSE "$licenses/Chatterbox.txt"
cp desktop/Apache-2.0.txt "$licenses/"
packages=${NUGET_PACKAGES:-"$HOME/.nuget/packages"}
runtime="$packages/microsoft.netcore.app.runtime.$rid/10.0.16"
cp "$runtime/LICENSE.TXT" "$licenses/dotnet.txt"
cp "$runtime/THIRD-PARTY-NOTICES.TXT" "$licenses/dotnet-notices.txt"
for spec in skiasharp.nativeassets.macos/3.119.4 harfbuzzsharp.nativeassets.macos/8.3.1.3; do
  cp "$packages/$spec/LICENSE.txt" "$licenses/${spec%/*}.txt"
  cp "$packages/$spec/THIRD-PARTY-NOTICES.txt" "$licenses/${spec%/*}-notices.txt"
done
for spec in microsoft.extensions.dependencyinjection.abstractions/11.0.1 microsoft.extensions.logging.abstractions/11.0.1 system.diagnostics.diagnosticsource/11.0.1; do
  cp "$packages/$spec/THIRD-PARTY-NOTICES.TXT" "$licenses/${spec%/*}-notices.txt"
done
{
  echo 'ModelContextProtocol.Core 2.5.0 © Model Context Protocol a Series of LF Projects, LLC. (Apache-2.0.txt)'
  echo
  echo 'MIT License'
  echo 'Avalonia 12.2.2 and its modules · Copyright 2013-2026 © The AvaloniaUI Project'
  echo 'MicroCom.Runtime 0.11.7 · Copyright 2021 © Nikita Tsukanov'
  echo 'Tmds.DBus.Protocol 0.94.1 · Copyright Tom Deseyn'
  echo 'Microsoft.Extensions, System.Diagnostics.DiagnosticSource, SkiaSharp and HarfBuzzSharp · © Microsoft Corporation. All rights reserved.'
  tail -n +4 LICENSE
} > "$licenses/Dependencies.txt"
# Keep managed assemblies inside the host and sign nested Mach-O binaries first.
for lib in "$bundle"/Contents/MacOS/*.dylib; do
  codesign --force --sign - --timestamp=none "$lib"
done
codesign --force --sign - --timestamp=none "$bundle"
codesign --verify --deep --strict --verbose=2 "$bundle"
