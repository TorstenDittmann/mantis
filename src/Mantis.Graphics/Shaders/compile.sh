#!/bin/sh
# Requires glslang-tools, the .NET SDK and naga (cargo install naga-cli). The desktop and the browser run the same
# WGSL: tools/split_samplers.cs separates combined samplers, glslang emits SPIR-V and naga writes WGSL.
set -eu
cd "$(dirname "$0")"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
shaders="scene.vert scene.frag lit.vert lit.frag shadow.vert shadow.frag post.vert post.frag \
         mapped.vert mapped.frag cutout.vert cutout.frag custom.vert custommapped.vert legacy.vert legacymapped.vert \
         litbaked.vert mappedbaked.vert custombaked.vert custommappedbaked.vert fog.vert fog.frag clouds.frag \
         bloom.vert bloom.frag motion.vert motion.frag motionmapped.vert motionmapped.frag \
         impostor.vert impostor.frag impostordepth.vert impostordepth.frag impostormotion.vert impostormotion.frag \
         taa.vert taa.frag effects.vert effects.frag ssao.vert ssao.frag accum.vert accum.frag"
variant() { # shader: sets source, define and the functions that follow it
    source=$1
    define=
    append=
    case "$1" in
        shadow.vert) source=lit.vert; define=-DSHADOW ;;
        mapped.*) source=lit.${1#*.}; define=-DMAPPED ;;
        cutout.*) source=lit.${1#*.}; define="-DMAPPED -DSHADOW" ;;
        custom.vert) source=lit.vert; define=-DCUSTOM ;;
        custommapped.vert) source=lit.vert; define="-DMAPPED -DCUSTOM" ;;
        legacy.vert) source=lit.vert; define="-DCUSTOM -DLEGACY_DRAW" ;;
        legacymapped.vert) source=lit.vert; define="-DMAPPED -DCUSTOM -DLEGACY_DRAW" ;;
        litbaked.vert) source=lit.vert; define=-DLIGHTMAP ;;
        mappedbaked.vert) source=lit.vert; define="-DMAPPED -DLIGHTMAP" ;;
        custombaked.vert) source=lit.vert; define="-DCUSTOM -DLIGHTMAP" ;;
        custommappedbaked.vert) source=lit.vert; define="-DMAPPED -DCUSTOM -DLIGHTMAP" ;;
        bloom.vert|taa.vert|effects.vert|ssao.vert) source=post.vert ;;
        impostor.vert) append="wind.glsl season.glsl" ;;
        impostordepth.vert) source=impostor.vert; define=-DSHADOW; append="wind.glsl season.glsl" ;;
        impostormotion.vert) source=impostor.vert; define=-DMOTION; append="wind.glsl season.glsl" ;;
        impostor.frag) source=lit.frag; define=-DIMPOSTOR; append=impostor.glsl ;;
        impostordepth.frag) source=cover.frag; append=impostor.glsl ;;
        impostormotion.frag) source=cover.frag; define=-DMOTION; append=impostor.glsl ;;
        fog.frag|clouds.frag) append=clouds.glsl ;;
        motionmapped.*) source=motion.${1#*.}; define=-DMAPPED ;;
    esac
}
# Project surface and screen functions compile against the split templates. See ShaderTools.
# Split every shader in one run, since each start of the tool costs a moment.
set -- lit.frag lit.wgpu.frag post.frag post.wgpu.frag resolve.frag resolve.wgpu.frag
for shader in $shaders; do
    variant "$shader"
    [ -z "$append" ] || { cat "$source" $append > "$work/joined.$shader"; source="$work/joined.$shader"; }
    # What only cards need changes here, because every surface that a game prepared holds a hash of lit.frag.
    case "$shader" in impostor*.frag)
        { sed -n 1p "$source"; echo 'float cardDepth();'
          sed -n '2,/^layout(location=6) in vec4 cardPlace/p' "$source" | sed 's/gl_FragCoord\.z/cardDepth()/g; s/^const float kept\(Snow\|Specular\)/float kept\1/'
          sed '1,/^layout(location=6) in vec4 cardPlace/d' "$source"; } > "$work/card.$shader"
        source="$work/card.$shader" ;;
    esac
    set -- "$@" "$source" "$work/$shader"
done
dotnet run ../../../tools/split_samplers.cs -- "$@"
for shader in $shaders; do
    variant "$shader"
    glslangValidator -V $define "$work/$shader" -o "$work/$shader.spv" >/dev/null
    # The sources already use WebGPU's clip space, so keep naga from flipping Y.
    naga --keep-coordinate-space "$work/$shader.spv" "$work/$shader.wgsl"
    # Naga mixes tabs and spaces in the generated matrix inverse helper.
    expand -t 4 "$work/$shader.wgsl" > "$shader.wgsl"
done
# Check the templates with an empty surface or screen function.
check=$work
native() { # template, defines, empty function, name
    { sed -n 1p "$1"; printf '%b' "$2"; echo '#define CUSTOM'; tail -n +2 "$1"; echo "$3"; } >"$check/$4.frag"
    glslangValidator -V "$check/$4.frag" -o "$check/$4.spv" >/dev/null
    naga --keep-coordinate-space "$check/$4.spv" "$check/$4.wgsl" >/dev/null
}
surface='void surface(inout Surface s, SurfaceInput i) {}'
screen='void screen(inout vec3 color, ScreenInput i) {}'
resolve='void resolve(inout vec4 color, ResolveInput i) {}'
native lit.wgpu.frag '' "$surface" custom
native lit.wgpu.frag '#define MAPPED\n' "$surface" mapped
unlit='void unlit(inout Unlit u, SurfaceInput i) {}'
native lit.wgpu.frag '#define UNLIT\n' "$unlit" unlit
native lit.wgpu.frag '#define MAPPED\n#define UNLIT\n' "$unlit" unlitmapped
native post.wgpu.frag '' "$screen" screen
native resolve.wgpu.frag '' "$resolve" resolve
# Check the vertex templates with an empty vertex function in each program that draws a shaded mesh.
vertex='void vertex(inout Vertex v, VertexInput i) {}'
for program in custom:lit.vert:-DCUSTOM mapped:lit.vert:-DMAPPED shadow:lit.vert:-DSHADOW \
               cutout:lit.vert:"-DMAPPED -DSHADOW" motion:motion.vert: motionmapped:motion.vert:-DMAPPED \
               accumulate:accum.vert:; do
    name=${program%%:*}; rest=${program#*:}; source=${rest%%:*}; define=${rest#*:}
    { sed -n 1p "$source"; echo '#define VERTEX'; echo '#define DATA'; for d in $define; do echo "#define ${d#-D}"; done
      tail -n +2 "$source"; echo "$vertex"; } >"$check/$name.vert"
    glslangValidator -V "$check/$name.vert" -o "$check/$name.vert.spv" >/dev/null
    naga --keep-coordinate-space "$check/$name.vert.spv" "$check/$name.vert.wgsl" >/dev/null
done
