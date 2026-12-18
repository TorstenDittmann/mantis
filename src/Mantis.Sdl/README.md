# Native graphics

`SdlHost` consumes the ordered batches from Mantis.Rendering. Create one host on the main thread and dispose it there. Draw into an RGBA8 texture with depth testing. A window presents that texture and a capture reads it back to PNG. Offscreen draws wait for GPU completion. `Driver` reports the actual SDL version, backend and adapter.

## Runtime

Install the .NET 10 SDK. From the repository root, `dotnet build src/Mantis.Sdl -c Release` restores SDL3-CS and the Linux, Windows and macOS native packages, all pinned to 3.4.20. Linux and Windows use Vulkan. macOS uses Metal. A desktop window needs a display server.

For CPU-only captures on Debian or Ubuntu, install the Vulkan loader and Mesa Lavapipe. Select its driver manifest before running the [capture command](../../README.md).

```sh
sudo apt install libvulkan1 mesa-vulkan-drivers
export VK_DRIVER_FILES="$(find /usr/share/vulkan/icd.d -name 'lvp_icd*.json' -print -quit)"
test -f "$VK_DRIVER_FILES"
```

The offscreen host sets SDL's video driver itself. It runs without a window server. Look for `vulkan` and `llvmpipe` in the capture metadata. Measure hardware frame times in a separate run with `VK_DRIVER_FILES` unset. Headless simulation requires none of these graphics packages.

## Lighting and shadows

Set `Scene.Lighting` to opt into the lit pipeline. A depth pass draws shadow casters before the color pass. `Lighting.DirectionalShadow` returns the light matrix for a specified focus, sun direction and world-space span. Use `StaticGeometry.AppendVisible` after setting both matrices to cull static clusters independently per pass. Reuse instance arrays so the host can retain their buffers.

The native color pass requests 4× MSAA for lit scenes on hardware. It tries 2× when needed and can fall back to single sampling. Software devices default to single sampling. Set `MANTIS_MSAA=1` to request multisampling on a software capture or `MANTIS_MSAA=0` to disable it. The 2048² depth map and basic textured pipeline stay single-sampled.

## Shaders

The native SPIR-V and Metal sources are checked in. The lighting and shadow shaders also generate the WebGL 2 module in `src/Mantis.Web/wwwroot/lighting.js`. Edit the GLSL sources in `Shaders/`, run these commands from the repository root and commit the regenerated files together.

```sh
sudo apt install glslang-tools spirv-tools spirv-cross
sh src/Mantis.Sdl/Shaders/compile.sh
```

`post.frag` is the template for [project screen functions](../../docs/screen-shaders.md) and the source of the WebGL post program in `lighting.js`. `lit.frag` is also the template for [project surface shaders](../../docs/surface-shaders.md). The script builds `custom.vert` and checks the template with an empty surface function for Vulkan and WebGL. The CLI embeds `lit.frag`, so a template edit changes the surface fingerprint. Run `mantis prepare` again for projects with surfaces, including [Verdigris](../../samples/Verdigris). When only the Metal translator differs from the committed output, keep the committed `.metal` files for unchanged SPIR-V.

## Third-party licenses

[SDL3-CS](https://www.nuget.org/packages/SDL3-CS/3.4.20) and [SDL](https://github.com/libsdl-org/SDL/blob/release-3.4.20/LICENSE.txt) use the zlib license. Keep the package's `LICENSE` and `licenses/SDL/LICENSE.txt` with redistributions. [glslang](https://github.com/KhronosGroup/glslang), [SPIRV-Tools](https://github.com/KhronosGroup/SPIRV-Tools) and [SPIRV-Cross](https://github.com/KhronosGroup/SPIRV-Cross) are build tools only.
