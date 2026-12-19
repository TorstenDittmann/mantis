#!/bin/sh
# Requires glslang-tools, spirv-tools and spirv-cross. Both backends use the same lit shaders.
set -eu
cd "$(dirname "$0")"
web=../../Mantis.Web/wwwroot/lighting.js
echo '// Generated from Mantis.Sdl/Shaders by compile.sh. Edit the GLSL sources.' >"$web"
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
    glslangValidator -V $define "$source" -o "$shader.spv"
    spirv-val "$shader.spv"
    spirv-cross "$shader.spv" --msl --msl-decoration-binding --output "$shader.metal"
    sed -i -e 's/[[:space:]]*$//' -e '${/^$/d;}' "$shader.metal"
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
check=$(mktemp -d)
trap 'rm -rf "$check"' EXIT
{ sed -n 1p lit.frag; echo '#define CUSTOM'; tail -n +2 lit.frag; echo 'void surface(inout Surface s, SurfaceInput i) {}'; } >"$check/custom.frag"
glslangValidator -V "$check/custom.frag" -o "$check/custom.spv" >/dev/null
{ echo '#version 300 es'; echo '#define WEB'; echo '#define CUSTOM'; tail -n +2 lit.frag; echo 'void surface(inout Surface s, SurfaceInput i) {}'; } >"$check/web.frag"
glslangValidator "$check/web.frag" >/dev/null
{ sed -n 1p lit.frag; echo '#define MAPPED'; echo '#define CUSTOM'; tail -n +2 lit.frag; echo 'void surface(inout Surface s, SurfaceInput i) {}'; } >"$check/mapped.frag"
glslangValidator -V "$check/mapped.frag" -o "$check/mapped.spv" >/dev/null
{ echo '#version 300 es'; echo '#define WEB'; echo '#define MAPPED'; echo '#define CUSTOM'; tail -n +2 lit.frag; echo 'void surface(inout Surface s, SurfaceInput i) {}'; } >"$check/web-mapped.frag"
glslangValidator "$check/web-mapped.frag" >/dev/null
{ sed -n 1p post.frag; echo '#define CUSTOM'; tail -n +2 post.frag; echo 'void screen(inout vec3 color, ScreenInput i) {}'; } >"$check/screen.frag"
glslangValidator -V "$check/screen.frag" -o "$check/screen.spv" >/dev/null
{ echo '#version 300 es'; echo '#define WEB'; echo '#define CUSTOM'; tail -n +2 post.frag; echo 'void screen(inout vec3 color, ScreenInput i) {}'; } >"$check/screen-web.frag"
glslangValidator "$check/screen-web.frag" >/dev/null
