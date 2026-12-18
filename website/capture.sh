#!/bin/bash
# Capture continuous 30 fps shots from the 60 Hz Metal sample.
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p public
(cd ../samples/FirstLight && bash build.sh)
ticks=()
shot() {
  for ((i=$1;i<$2;i+=2)); do ticks+=("$i${3:-}"); done
}
shot 798 978
shot 636 816 ,0,0,0,1
shot 1314 1614
shot 1690 1930
# Frame both crops from the same 3840-wide render, preserving the knight's position.
out=$(mktemp -d)
dotnet ../samples/FirstLight/bin/Release/net10.0/FirstLight.dll still --uhd "${ticks[@]}" |
  ffmpeg -loglevel error -y -f rawvideo -pixel_format bgra -video_size 3840x1612 -framerate 30 -i pipe:0 \
    -filter_complex '[0:v]split=2[a][b];[a]crop=3200:1612:218:0[wide];[b]crop=1440:1612:1032:0[tall]' \
    -map '[wide]' -pix_fmt yuv420p -c:v libx264 -crf 20 -preset fast -movflags +faststart "$out/first-light.mp4" \
    -map '[tall]' -pix_fmt yuv420p -c:v libx264 -crf 19 -preset fast -movflags +faststart "$out/portrait.mp4"
ffmpeg -loglevel error -y -ss 0.3 -i "$out/first-light.mp4" -frames:v 1 -q:v 2 "$out/first-light.jpg"
mv "$out"/{first-light.mp4,portrait.mp4,first-light.jpg} public/
rmdir "$out"
cp ../samples/FirstLight/CREDITS.md public/first-light-credits.txt
