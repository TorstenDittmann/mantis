#!/bin/sh
# Rebuild the embedded desktop shaders after editing GLSL.
# Requires glslang-tools, spirv-tools and spirv-cross.
set -eu
cd "$(dirname "$0")"
for shader in scene.vert scene.frag; do
    glslangValidator -V "$shader" -o "$shader.spv"
    spirv-val "$shader.spv"
    spirv-cross "$shader.spv" --msl --output "$shader.metal"
    sed -i '${/^[[:space:]]*$/d;}' "$shader.metal"
done
