#!/bin/sh
# Requires glslang-tools, Python 3 and naga (cargo install naga-cli). Both backends use the same lit shaders.
# Native shaders are WGSL: split.py separates combined samplers, glslang emits SPIR-V and naga writes WGSL.
set -eu
cd "$(dirname "$0")"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
# Project surface and screen functions compile against these split templates. See ShaderTools.
python3 split.py lit.frag lit.wgpu.frag
python3 split.py post.frag post.wgpu.frag
web=../../Mantis.Web/wwwroot/lighting.js
echo '// Generated from Mantis.Graphics/Shaders by compile.sh. Edit the GLSL sources.' >"$web"
for shader in scene.vert scene.frag lit.vert lit.frag shadow.vert shadow.frag post.vert post.frag \
              mapped.vert mapped.frag cutout.vert cutout.frag custom.vert fog.vert fog.frag \
              bloom.vert bloom.frag motion.vert motion.frag motionmapped.vert motionmapped.frag \
              taa.vert taa.frag effects.vert effects.frag ssao.vert ssao.frag; do
    source=$shader
    define=
    case "$shader" in
        shadow.vert) source=lit.vert; define=-DSHADOW ;;
        mapped.*) source=lit.${shader#*.}; define=-DMAPPED ;;
        cutout.*) source=lit.${shader#*.}; define="-DMAPPED -DSHADOW" ;;
        custom.vert) source=lit.vert; define=-DCUSTOM ;;
        bloom.vert|taa.vert|effects.vert|ssao.vert) source=post.vert ;;
        motionmapped.*) source=motion.${shader#*.}; define=-DMAPPED ;;
    esac
    python3 split.py "$source" "$work/$shader"
    glslangValidator -V -DWGPU $define "$work/$shader" -o "$work/$shader.spv" >/dev/null
    # SDL's and WebGPU's clip spaces already agree, so keep naga from flipping Y.
    naga --keep-coordinate-space "$work/$shader.spv" "$shader.wgsl"
    case "$shader" in
        scene.*|post.vert|shadow.vert|mapped.*|cutout.*|custom.*|bloom.*|motionmapped.*|taa.vert|effects.vert|ssao.vert) continue ;;
        lit.vert) name=litVertex ;;
        lit.frag) name=litFragment ;;
        shadow.frag) name=shadowFragment ;;
        fog.vert) name=fogVertex ;;
        fog.frag) name=fogFragment ;;
        post.frag) name=postFragment ;;
        motion.vert) name=motionVertex ;;
        motion.frag) name=motionFragment ;;
        taa.frag) name=temporalFragment ;;
        ssao.frag) name=occlusionFragment ;;
        effects.frag) name=effectsFragment ;;
    esac
    printf 'export const %s = `#version 300 es\n#define WEB\n' "$name" >>"$web"
    tail -n +2 "$source" >>"$web"
    echo '`;' >>"$web"
done
cat >>"$web" <<'JS'
export const shadowVertex = litVertex.replace("#define WEB", "#define WEB\n#define SHADOW");
export const mappedVertex = litVertex.replace("#define WEB", "#define WEB\n#define MAPPED");
export const mappedFragment = litFragment.replace("#define WEB", "#define WEB\n#define MAPPED");
export const mappedMotionVertex = motionVertex.replace("#define WEB", "#define WEB\n#define MAPPED");
export const mappedMotionFragment = motionFragment.replace("#define WEB", "#define WEB\n#define MAPPED");
export const cutoutVertex = mappedVertex.replace("#define MAPPED", "#define MAPPED\n#define SHADOW");
export const cutoutFragment = mappedFragment.replace("#define MAPPED", "#define MAPPED\n#define SHADOW");
// Prepared surface functions follow this template. See docs/surface-shaders.md.
export const customVertex = litVertex.replace("#define WEB", "#define WEB\n#define CUSTOM");
export const customFragment = litFragment.replace("#define WEB", "#define WEB\n#define CUSTOM");
// A surface function on a mesh with SurfaceMaps starts from the sampled maps.
export const mappedCustomFragment = mappedFragment.replace("#define MAPPED", "#define MAPPED\n#define CUSTOM");
// Prepared screen functions follow this template. See docs/screen-shaders.md.
export const screenFragment = postFragment.replace("#define WEB", "#define WEB\n#define CUSTOM");
JS
# Check the template with an empty surface function on both targets.
check=$work
native() { # template, defines, empty function, name
    { sed -n 1p "$1"; echo '#define WGPU'; printf '%b' "$2"; echo '#define CUSTOM'; tail -n +2 "$1"; echo "$3"; } >"$check/$4.frag"
    glslangValidator -V "$check/$4.frag" -o "$check/$4.spv" >/dev/null
    naga --keep-coordinate-space "$check/$4.spv" "$check/$4.wgsl" >/dev/null
}
web() { # template, defines, empty function, name
    { echo '#version 300 es'; echo '#define WEB'; printf '%b' "$2"; echo '#define CUSTOM'; tail -n +2 "$1"; echo "$3"; } >"$check/$4.frag"
    glslangValidator "$check/$4.frag" >/dev/null
}
surface='void surface(inout Surface s, SurfaceInput i) {}'
screen='void screen(inout vec3 color, ScreenInput i) {}'
native lit.wgpu.frag '' "$surface" custom
web lit.frag '' "$surface" web
native lit.wgpu.frag '#define MAPPED\n' "$surface" mapped
web lit.frag '#define MAPPED\n' "$surface" web-mapped
native post.wgpu.frag '' "$screen" screen
web post.frag '' "$screen" screen-web
