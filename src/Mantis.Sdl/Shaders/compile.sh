#!/bin/sh
# Requires glslang-tools, spirv-tools and spirv-cross. Both backends use the same lit shaders.
set -eu
cd "$(dirname "$0")"
web=../../Mantis.Web/wwwroot/lighting.js
echo '// Generated from Mantis.Sdl/Shaders by compile.sh. Edit the GLSL sources.' >"$web"
for shader in scene.vert scene.frag lit.vert lit.frag shadow.vert shadow.frag post.vert post.frag; do
    source=$shader
    define=
    if [ "$shader" = shadow.vert ]; then
        source=lit.vert
        define=-DSHADOW
    fi
    glslangValidator -V $define "$source" -o "$shader.spv"
    spirv-val "$shader.spv"
    spirv-cross "$shader.spv" --msl --msl-decoration-binding --output "$shader.metal"
    sed -i '${/^[[:space:]]*$/d;}' "$shader.metal"
    case "$shader" in
        scene.*|post.*|shadow.vert) continue ;;
        lit.vert) name=litVertex ;;
        lit.frag) name=litFragment ;;
        shadow.frag) name=shadowFragment ;;
    esac
    printf 'export const %s = `#version 300 es\n#define WEB\n' "$name" >>"$web"
    tail -n +2 "$source" >>"$web"
    echo '`;' >>"$web"
done
printf '%s\n' 'export const shadowVertex = litVertex.replace("#define WEB", "#define WEB\n#define SHADOW");' >>"$web"
