**REL-06 / ART-08 / LIT-02 / DEV-09 evidence · Windows desktop exports keep wgpu-native.** On main at 8041939, `mantis export desktop` on Windows left `wgpu_native.dll` out of the single-file publish. The exported player then stopped before its first frame with "wgpu-native is missing or incompatible". [Mantis.Gpu.targets](../../src/Mantis.Gpu/Mantis.Gpu.targets) now marks the library `ExcludeFromSingleFile`, so it stays at `runtimes/<rid>/native` beside the executable. [sdk-smoke.cs](../../tests/sdk-smoke.cs) `--desktop` and the Windows and macOS desktop jobs in [headless.yml](../../.github/workflows/headless.yml) check that the library is present.

Verified on Windows 11 with an RTX 5050 Laptop GPU (NVIDIA 610.91): the Release suite passed 844 tests, and `dotnet run tests/sdk-smoke.cs -- <packages> --desktop` passed. An Outpost export captured frames on the discrete GPU through wgpu-native's Vulkan backend. The [Windows WebGPU hardware record](../hardware/windows-webgpu-2026-12-20.md) lists the measurements in the [candidate record](../roadmap/06-release.md#candidate-record) fields:

- Outpost at 1920 × 1080: median 7.0–9.7 ms, p95 14–19 ms, worst 15–20 ms.
- LIT-02 route: passed, but GPU timings are unavailable.
- Smoke tests: temporal, glass, bloom, hdr and local-lights passed.
- DEV-09 medians: cold build 4.9 s, warm edit 3.5 s, late seek 100 ms.

No checkbox changes. LIT-02 still needs GPU time from a host that reads timestamps. The p95 frame time and startup on WebGPU are about twice those of the earlier SDL host. screen and surface need naga, which could not be built without the MSVC linker. framegraph needs `xvfb-run`.
