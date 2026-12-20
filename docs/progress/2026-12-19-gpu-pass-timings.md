**The desktop host times each render pass on the GPU**

Profiles and benchmarks reported `gpuStatus: unavailable` on the WebGPU desktop host, so a GPU-bound frame could not be broken down by pass. The host never requested timestamp queries.

- [Api.Timing.cs](../../src/Mantis.Gpu/Api.Timing.cs) requests the `timestamp-query` feature when the adapter offers it. While frames are profiled, every render pass writes timestamps at its start and end, attributed to the frame stage the host names. Four frames of query sets and readback buffers stay in flight, so results arrive a few frames late and reading them never waits for the GPU.
- wgpu-native exposes no timestamp period. The host calibrates the tick against CPU submission times over half a second of frames instead of assuming nanoseconds.
- The benchmark and profile JSON report `gpuStatus`, `gpuTickNs`, `gpuStages` for every planned stage, and `gpuMs` per pass. See [Render profiling](../render-profiling.md).

Checked on software Vulkan with First Light at tick 1500, 640×360, 60 frames: the tick calibrated to 1.0 ns, and the stages summed to 14.2 s against a 14.2 s median frame. Shadows took 10.1 s of it on lavapipe.
