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

## Shaders

The embedded SPIR-V and Metal sources are checked in. After editing `scene.vert` or `scene.frag`, run these commands from the repository root and commit the regenerated files alongside the GLSL.

```sh
sudo apt install glslang-tools spirv-tools spirv-cross
sh src/Mantis.Sdl/Shaders/compile.sh
```

## Third-party licenses

[SDL3-CS](https://www.nuget.org/packages/SDL3-CS/3.4.20) and [SDL](https://github.com/libsdl-org/SDL/blob/release-3.4.20/LICENSE.txt) use the zlib license. Keep the package's `LICENSE` and `licenses/SDL/LICENSE.txt` with redistributions. [glslang](https://github.com/KhronosGroup/glslang), [SPIRV-Tools](https://github.com/KhronosGroup/SPIRV-Tools) and [SPIRV-Cross](https://github.com/KhronosGroup/SPIRV-Cross) are build tools only.
