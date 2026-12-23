**Level building on a Windows GPU, and display modes with a decimal comma**

The [level building tools](2026-12-23-level-building.md) of #520 at dcada556 on Windows 11 with an RTX 5050 Laptop GPU (NVIDIA 610.91, Vulkan). The browser halves ran in Edge with software WebGPU.

- `water-smoke`, `foliage-smoke`, `terrain-smoke` and `pop-in-smoke` passed. The widening river is 19 pixels wide at one end and 74 at the other, as on Linux.
- 1,777 unit tests passed and one failed. `DisplayMode.ToString` wrote `1920x1080@59,94Hz` on a system with a decimal comma. It now writes a point everywhere, and the test runs with a comma.

```sh
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~PlatformTests"
```
