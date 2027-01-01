**[WebGPU transfers #129](https://github.com/TorstenDittmann/mantis/issues/129)**

The [transfer counters](../../src/Mantis.Gpu/Api.Transfers.cs) follow each submission, including panes. Read [Follow an upload](../render-profiling.md#follow-an-upload) for the difference between requested bytes, staging, queue writes and device copies. The CLI and MCP benchmark totals exclude warmup draws. The desktop and browser profiles now break down light uploads by camera and expose occlusion and resolve. Resolve remains part of accumulation for existing readers.

```sh
dotnet run tests/route-check.cs
dotnet run tests/commands-smoke.cs -- --visual
dotnet run tests/geometry-smoke.cs
dotnet run tests/views-smoke.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Outpost --out artifacts/outpost
dotnet run tools/stage-web.cs -- artifacts/outpost artifacts/outpost-site
dotnet run tests/command-web-smoke.cs -- artifacts/outpost-site
```

Outpost at 480 × 270, review quality, ticks 67–69 on SwiftShader Vulkan recorded 129,760 staging bytes across three chunks and 55,104 uniform bytes across three queue writes. The last frame accounted for 73,440 and 18,368 bytes respectively. Native staging used mapped buffers.

All 2,995 Release tests passed with the changes for #125 and #130 included. The native MCP check passed at all three quality presets. At tick 69 in the AOT browser export, the count and bytes of observed WebGPU queue writes agreed with the profile at review, standard and cinematic quality. The geometry fixture checked a padded texture, multiple staging chunks and the following unchanged frame on desktop and Chromium, with 20 pixel checks per host. In the camera fixture, 13 review and 13 cinematic frames matched across hosts to every RGB level.
