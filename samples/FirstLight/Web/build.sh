#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
python3 ../fetch_maps.py
mkdir -p obj
dotnet build Export/Export.csproj -c Release -m:1
(cd obj && dotnet ../Export/bin/Release/net10.0/Export.dll)
dotnet publish Aot/FirstLight.csproj -c Release -m:1 -o "$PWD/obj/runtime"
sdk=${SDKROOT:-$(xcrun --sdk macosx26.5 --show-sdk-path 2>/dev/null || xcrun --show-sdk-path)}
clang++ -std=c++17 -O3 -isysroot "$sdk" Export/pack.cpp -o obj/pack
clang++ -std=c++17 -O3 -isysroot "$sdk" -framework Foundation -framework CoreGraphics -framework ImageIO Export/hdr.mm -o obj/hdr
(
    cd obj
    ./pack
    ./hdr > pano
    for name in packed spray basin pano; do gzip -9nc "$name" > "$name.bin"; done
)
i=0
for name in bark_willow_02 forrest_ground_01 rock_face metal_plate_02 rough_linen brown_leather mossy_rock forest_leaves_02 cliff_side; do
    for map in diff nor_gl rough ao; do
        if [[ $map == ao && $name != cliff_side ]]; then continue; fi
        cwebp -quiet -resize 1024 1024 -q 87 "../Textures/${name}_${map}_2k.jpg" -o "obj/$i.webp"
        i=$((i+1))
    done
done
python3 bundle.py
