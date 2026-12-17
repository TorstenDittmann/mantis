#!/bin/bash
set -eu
bash build.sh
app="${1:-bin/First Light.app}"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
dst="$app/Contents/MacOS"
dotnet publish -m:1 -c Release -r osx-arm64 --self-contained true -p:NuGetAudit=false -p:UseSharedCompilation=false -o "$dst"
cp bin/Release/net10.0/libframe.dylib film.metal "$dst/"
cp -R Textures "$dst/"
cp ../../LICENSE "$app/Contents/Resources/Mantis-LICENSE"
runtime=$(dotnet --list-runtimes | awk '$1=="Microsoft.NETCore.App" && $2 ~ /^10\./ {print $2}' | tail -1)
licenses="$HOME/.nuget/packages/microsoft.netcore.app.runtime.osx-arm64/$runtime"
cp "$licenses/LICENSE.TXT" "$licenses/THIRD-PARTY-NOTICES.TXT" "$app/Contents/Resources/"
cp CREDITS.md "$app/Contents/Resources/"
cat > "$app/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>FirstLight</string>
<key>CFBundleIdentifier</key><string>local.mantis.firstlight</string>
<key>CFBundleName</key><string>First Light</string>
<key>CFBundleDisplayName</key><string>First Light</string>
<key>CFBundleVersion</key><string>11</string>
<key>CFBundleShortVersionString</key><string>11.0</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>NSHighResolutionCapable</key><true/>
<key>NSPrincipalClass</key><string>NSApplication</string>
</dict></plist>
PLIST
codesign --force --deep --sign - "$app"
codesign --verify --deep "$app"
