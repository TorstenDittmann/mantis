#!/bin/sh
# Requires glslang-tools, Python 3 and naga (cargo install naga-cli). The desktop and the browser run the same
# WGSL: split.py separates combined samplers, glslang emits SPIR-V and naga writes WGSL.
set -eu
cd "$(dirname "$0")"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
# Project surface and screen functions compile against these split templates. See ShaderTools.
python3 split.py lit.frag lit.wgpu.frag
python3 split.py post.frag post.wgpu.frag
python3 split.py resolve.frag resolve.wgpu.frag
for shader in scene.vert scene.frag lit.vert lit.frag shadow.vert shadow.frag post.vert post.frag \
              mapped.vert mapped.frag cutout.vert cutout.frag custom.vert fog.vert fog.frag \
              bloom.vert bloom.frag motion.vert motion.frag motionmapped.vert motionmapped.frag \
              taa.vert taa.frag effects.vert effects.frag ssao.vert ssao.frag accum.vert accum.frag; do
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
done
# Check the templates with an empty surface or screen function.
check=$work
native() { # template, defines, empty function, name
    { sed -n 1p "$1"; echo '#define WGPU'; printf '%b' "$2"; echo '#define CUSTOM'; tail -n +2 "$1"; echo "$3"; } >"$check/$4.frag"
    glslangValidator -V "$check/$4.frag" -o "$check/$4.spv" >/dev/null
    naga --keep-coordinate-space "$check/$4.spv" "$check/$4.wgsl" >/dev/null
}
surface='void surface(inout Surface s, SurfaceInput i) {}'
screen='void screen(inout vec3 color, ScreenInput i) {}'
resolve='void resolve(inout vec4 color, ResolveInput i) {}'
native lit.wgpu.frag '' "$surface" custom
native lit.wgpu.frag '#define MAPPED\n' "$surface" mapped
native post.wgpu.frag '' "$screen" screen
native resolve.wgpu.frag '' "$resolve" resolve
# Check the vertex templates with an empty vertex function in each program that draws a shaded mesh.
vertex='void vertex(inout Vertex v, VertexInput i) {}'
for program in custom:lit.vert:-DCUSTOM mapped:lit.vert:-DMAPPED shadow:lit.vert:-DSHADOW \
               cutout:lit.vert:"-DMAPPED -DSHADOW" motion:motion.vert: motionmapped:motion.vert:-DMAPPED \
               accumulate:accum.vert:; do
    name=${program%%:*}; rest=${program#*:}; source=${rest%%:*}; define=${rest#*:}
    { sed -n 1p "$source"; echo '#define WGPU'; echo '#define VERTEX'; for d in $define; do echo "#define ${d#-D}"; done
      tail -n +2 "$source"; echo "$vertex"; } >"$check/$name.vert"
    glslangValidator -V "$check/$name.vert" -o "$check/$name.vert.spv" >/dev/null
    naga --keep-coordinate-space "$check/$name.vert.spv" "$check/$name.vert.wgsl" >/dev/null
done
