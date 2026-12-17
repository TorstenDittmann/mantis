#!/bin/sh
# Requires glslang-tools, spirv-tools and spirv-cross. Both backends use the same lit shaders.
set -eu
cd "$(dirname "$0")"
web=../../Mantis.Web/wwwroot/lighting.js
echo '// Generated from Mantis.Sdl/Shaders by compile.sh. Edit the GLSL sources.' >"$web"
for shader in scene.vert scene.frag lit.vert lit.frag shadow.vert shadow.frag post.vert post.frag \
              mapped.vert mapped.frag cutout.vert cutout.frag; do
    source=$shader
    define=
    case "$shader" in
        shadow.vert) source=lit.vert; define=-DSHADOW ;;
        mapped.*) source=lit.${shader#*.}; define=-DMAPPED ;;
        cutout.*) source=lit.${shader#*.}; define="-DMAPPED -DSHADOW" ;;
    esac
    glslangValidator -V $define "$source" -o "$shader.spv"
    spirv-val "$shader.spv"
    spirv-cross "$shader.spv" --msl --msl-decoration-binding --output "$shader.metal"
    sed -i '${/^[[:space:]]*$/d;}' "$shader.metal"
    case "$shader" in
        scene.*|post.*|shadow.vert|mapped.*|cutout.*) continue ;;
        lit.vert) name=litVertex ;;
        lit.frag) name=litFragment ;;
        shadow.frag) name=shadowFragment ;;
    esac
    printf 'export const %s = `#version 300 es\n#define WEB\n' "$name" >>"$web"
    tail -n +2 "$source" >>"$web"
    echo '`;' >>"$web"
done
cat >>"$web" <<'JS'
export const shadowVertex = litVertex.replace("#define WEB", "#define WEB\n#define SHADOW");
export const mappedVertex = litVertex.replace("#define WEB", "#define WEB\n#define MAPPED");
export const mappedFragment = litFragment.replace("#define WEB", "#define WEB\n#define MAPPED");
export const cutoutVertex = mappedVertex.replace("#define MAPPED", "#define MAPPED\n#define SHADOW");
export const cutoutFragment = mappedFragment.replace("#define MAPPED", "#define MAPPED\n#define SHADOW");
JS
