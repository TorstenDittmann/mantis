# Native graphics

`NativeHost` consumes the ordered batches from Mantis.Rendering. Create one host on the main thread and dispose it there. Draw into an RGBA8 texture with depth testing. A window presents that texture and a capture reads it back to PNG. Offscreen draws wait for GPU completion. Rendering goes through WebGPU in [Mantis.Gpu](../Mantis.Gpu), an SDL-GPU-shaped layer over [wgpu-native](https://github.com/gfx-rs/wgpu-native). [Mantis.Platform](../Mantis.Platform/README.md) provides the window, input, gamepads and audio with operating system libraries only. `NativeAudio` mixes sound into its audio device. `Driver` reports the wgpu-native version, backend and adapter, for example `WebGPU wgpu-native 29.0.1.1 / vulkan / llvmpipe`.

## Runtime

Install the .NET 11 SDK. From the repository root, `dotnet build src/Mantis.Native -c Release` downloads the wgpu-native v29.0.1.1 libraries for Linux, Windows and macOS (x64 and arm64). Each archive is checked against a SHA-256 hash in `Mantis.Gpu.csproj` and cached under the NuGet packages folder. Set `MantisWgpuRids=linux-x64` to fetch fewer platforms, or `MANTIS_WGPU` to load another `wgpu_native` library. Linux and Windows use Vulkan (Windows falls back to any adapter when no Vulkan driver is installed) and macOS uses Metal. Direct3D 12 is untested: it differs from Vulkan on several samples. Set `MANTIS_GPU_BACKEND` to `vulkan`, `metal`, `d3d12` or `gl` to choose one. A desktop window needs a display server: X11 or Wayland on Linux (`MANTIS_VIDEO_DRIVER` chooses), or the Windows or macOS desktop. `NativeHost.Window` exposes the [window controls](../Mantis.Platform/README.md#window-controls): fullscreen modes, monitors, the icon, the pointer and the clipboard. `Vsync` (on by default) and `MaxFrameRate` (0, uncapped, by default) pace presentation. `MANTIS_VSYNC=0` and `MANTIS_MAX_FPS=144` set them without code. Turning vsync off presents immediately where the surface allows tearing and otherwise uses mailbox presentation. `Rumble(strong, weak, duration)` drives the motors of the pad that player input follows.

For CPU-only captures on Debian or Ubuntu, install the Vulkan loader and Mesa Lavapipe. Select its driver manifest before running the [capture command](../../README.md).

```sh
sudo apt install libvulkan1 mesa-vulkan-drivers
export VK_DRIVER_FILES="$(find /usr/share/vulkan/icd.d -name 'lvp_icd*.json' -print -quit)"
test -f "$VK_DRIVER_FILES"
```

The offscreen host opens no window. It runs without a window server. Look for `vulkan` and `llvmpipe` in the capture metadata. Measure hardware frame times in a separate run with `VK_DRIVER_FILES` unset. Headless simulation requires none of these graphics packages.

## Lighting and shadows

Set `Scene.Lighting` to opt into the lit pipeline. A depth pass draws shadow casters before the color pass. `Lighting.DirectionalShadow` returns the light matrix for a specified focus, sun direction and world-space span. Use `StaticGeometry.AppendVisible` after setting both matrices to cull static clusters independently per pass. Reuse instance arrays so the host can retain their buffers.

The native color pass requests 4× MSAA for lit scenes without [temporal anti-aliasing](../../docs/temporal-antialiasing.md) on hardware and falls back to single sampling when the device or memory refuses. A window with the auto preset first lowers its [render scale](../../docs/dynamic-resolution.md) and turns multisampling off only when frames still miss the budget at the lowest scale; see [quality presets](../../docs/render-profiling.md). Software devices default to single sampling. Set `MANTIS_MSAA=1` to request multisampling on a software capture or `MANTIS_MSAA=0` to disable it, or set `LoopOptions.AntialiasLitScenes` in the game. `MANTIS_SMOOTH_EDGES=1` turns on [edge smoothing](../../docs/edge-smoothing.md), and `MANTIS_HDR=1` the output for [HDR screens](../../docs/hdr.md#show-highlights-on-an-hdr-screen). The 2048² depth map and basic textured pipeline stay single-sampled.

## Shaders

For lit WebGPU draws, binding 0 in group 1 is visible to both vertex and fragment stages. Keep the layout of `Camera` in `lit.vert`, `MantisDraw` in `lit.frag` and `GpuHost.LitUniforms` in sync. The legacy vertex variants still supply the flat attributes read by older prepared fragments.

The generated WGSL modules are checked in. The desktop and the browser load the same modules. Edit the GLSL sources in `Shaders/`, run these commands from the repository root and commit the regenerated files together.

```sh
sudo apt install glslang-tools spirv-tools
mise install    # naga-cli 31.0.1 from mise.toml, or: cargo install naga-cli --version 31.0.1 --locked
sh src/Mantis.Graphics/Shaders/compile.sh
```

`post.frag` is the template for [project screen functions](../../docs/screen-shaders.md) and the source of the built-in post program. `resolve.frag` is the template for [project resolve functions](../../docs/accumulation.md), and `accum.vert` and `accum.frag` add splats into its accumulation layer. `lit.frag` is also the template for [project surface shaders](../../docs/surface-shaders.md). The script builds `custom.vert` and checks the template with an empty surface function and compiles it to WGSL. The CLI embeds `lit.frag`, so a template edit changes the surface fingerprint. Run `mantis prepare` again for projects with surfaces, including [Verdigris](../../samples/Verdigris).

The script compiles each GLSL source through glslang to SPIR-V, after [split_samplers.cs](../../tools/split_samplers.cs) splits its combined samplers, and translates the result to WGSL with `naga --keep-coordinate-space`. Bind groups follow SDL's SPIR-V layout: group 0 holds vertex textures, 1 vertex uniforms, 2 fragment textures and 3 fragment uniforms. Texture slot n uses binding 2n and its sampler 2n+1. WGSL has no matrix vertex inputs or array varyings, so the shaders pass matrices as four columns and grades as separate varyings.

## Third-party licenses

The [shader primitives](../../docs/surface-shaders.md#shade-with-bands-and-stripes) adapt MIT-licensed code from [vGPU](https://vgpu.sh/primitives). Keep its [notice](../Mantis.Rendering/vgpu-LICENSE.txt) with the build. Desktop and phone builds carry `licenses/vgpu.txt`, and web exports carry `vgpu.txt`.

Desktop builds redistribute no SDL code; the platform layer is Mantis's own MIT code. [wgpu-native](https://github.com/gfx-rs/wgpu-native) is dual-licensed under MIT and Apache-2.0; keep `src/Mantis.Gpu/wgpu-native-LICENSE.txt` with redistributions. The library statically links about 90 Rust crates under permissive licenses (MIT, Apache-2.0, BSD, ISC, Zlib, Unicode-3.0, CC0); `src/Mantis.Gpu/wgpu-native-THIRD-PARTY.txt` carries their notices and builds copy it to `licenses/wgpu-native-third-party.txt`. Regenerate it from the wgpu-native `Cargo.lock` when `WgpuVersion` changes. The C# bindings and `layout.js` are generated from webgpu.h (BSD-3-Clause); its notice is `src/Mantis.Gpu/webgpu-headers-LICENSE.txt`, copied to `licenses/webgpu-headers.txt` and, in web exports, `webgpu-headers.txt`. Every build embeds the Brotli dictionary and transform tables from [google/brotli](https://github.com/google/brotli) to read WOFF2 fonts; keep its MIT notice, `src/Mantis.Rendering/Text/brotli-LICENSE.txt`, which builds copy to `licenses/brotli.txt` and web exports to `brotli.txt`. [glslang](https://github.com/KhronosGroup/glslang), [SPIRV-Tools](https://github.com/KhronosGroup/SPIRV-Tools) and [naga](https://github.com/gfx-rs/wgpu/tree/trunk/naga) are build tools only.
