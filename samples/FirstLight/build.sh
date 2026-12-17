#!/bin/bash
set -eu
python3 fetch_maps.py
dotnet build FirstLight.csproj -m:1 -c Release -p:NuGetAudit=false -p:UseSharedCompilation=false
sdk=${SDKROOT:-$(xcrun --sdk macosx26.5 --show-sdk-path 2>/dev/null || xcrun --show-sdk-path)}
clang++ -std=c++17 -O3 -fobjc-arc -isysroot "$sdk" -dynamiclib -framework AppKit -framework QuartzCore -framework ImageIO -framework Foundation -framework Metal frame.mm -o bin/Release/net10.0/libframe.dylib
