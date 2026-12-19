**Vertex-function surfaces draw the multisampled camera depth with a matching program**

On main at 40ceea3, First Light aborted on the first frame whenever 4× MSAA was on (auto on hardware, or `--quality cinematic`). wgpu reported an incompatible sample count: the render pass used four samples, but the pipeline used one. The [shared depth prepass](../../src/Mantis.Graphics/SharedDepth.cs) draws at the lit sample count, while a surface with a [vertex function](../../src/Mantis.Graphics/SurfacePipelines.cs) still bound its single-sampled shadow program there. The two features landed separately, and CI's software runs never multisample, so neither branch caught it.

- `SurfaceProgram.Prepass` is the moved depth program at the lit sample count. [DrawBatches](../../src/Mantis.Graphics/GpuHost.cs) uses it for the camera prepass. Single-sampled frames reuse the shadow program, so nothing extra compiles there.
- [vertex-smoke.py](../../tests/vertex-smoke.py) also runs the native probe at `cinematic` and requires four samples and four resident surface programs.

Verified on macOS arm64 (Metal): `mantis capture --project samples/FirstLight --tick 1380 --quality cinematic` aborted on main and renders with `samples: 4` here, and the review capture still reports one sample. `dotnet test -c Release` passes.
