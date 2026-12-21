#!/bin/bash
# Capture continuous 30 fps shots of First Light with the standard native host.
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p static/public
mantis=(dotnet ../src/Mantis.Cli/bin/Release/net11.0/mantis.dll)
dotnet build ../src/Mantis.Cli -c Release
out=$(mktemp -d)
# Every second tick of four shots: the knight, the walk, the falls and the sunrise.
n=0
for range in "798 978" "636 816" "1314 1614" "1690 1930"; do
  set -- $range
  "${mantis[@]}" sequence --project ../samples/FirstLight --tick "$1" --until "$(($2 - 2))" --stride 2 \
    --width 3840 --height 1612 --quality cinematic --out "$out/shot$n" > /dev/null
  n=$((n + 1))
done
i=0
for frame in $(ls "$out"/shot*/*.png | sort -V); do
  mv "$frame" "$(printf '%s/frame-%05d.png' "$out" "$i")"; i=$((i + 1))
done
# Frame both crops from the same 3840-wide render, preserving the knight's position.
ffmpeg -loglevel error -y -framerate 30 -i "$out/frame-%05d.png" \
    -filter_complex '[0:v]split=2[a][b];[a]crop=3200:1612:218:0[wide];[b]crop=1440:1612:1032:0[tall]' \
    -map '[wide]' -pix_fmt yuv420p -c:v libx264 -crf 20 -preset fast -movflags +faststart "$out/first-light.mp4" \
    -map '[tall]' -pix_fmt yuv420p -c:v libx264 -crf 19 -preset fast -movflags +faststart "$out/portrait.mp4"
ffmpeg -loglevel error -y -ss 0.3 -i "$out/first-light.mp4" -frames:v 1 -q:v 2 "$out/first-light.jpg"
mv "$out"/{first-light.mp4,portrait.mp4} static/public/
mv "$out/first-light.jpg" static/images/first-light.jpg
rm -rf "$out"
cp ../samples/FirstLight/CREDITS.md static/credits/first-light.txt
