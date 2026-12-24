**Rendering · Vulkan stays first on Windows, and profiles report the time between passes**

`gpuBetweenMs` in a [profile](../render-profiling.md) is the GPU time between the first and the last timed pass in which none ran: copies outside passes, barriers and waits. With it, the stages add up to the frame's GPU span. `GpuHost.GpuBetweenPassesMs` has it for one frame.

Direct3D 12 was compared with Vulkan at `74137ba0` on an RTX 5050 laptop, driver 610.91, at 1920 × 1080 standard without a window:

- **GPU time:** Direct3D 12 took about 4 to 24% more in six places of First Light, Wilderness, Courtyard, Ridgeway and After the Rain.
- **Start:** First Light's forest took 22 s to the first picture with a warm pipeline cache, and 7 s on Vulkan. About 15.7 s of it rebuilt 47 pipelines. The gorge stalled for almost 10 s after its first frame, probably on 15 more.
- **Pictures:** 31 of 32 views differ from Vulkan by more than 2 of 255. Most of it is noise at edges and on textured ground. Verdigris has two spots of about 10 pixels that Vulkan does not have.

So Windows still opens Vulkan first.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~GpuTimingTests
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll benchmark --project samples/Courtyard --quality review --tick 480 --frames 60 --width 480 --height 270
```

On software Vulkan the benchmark reports 290 ms in the stages and 19 ms between them, and waits 311 ms for the queue.

Open:

- `gpuBetweenMs` has not been read on hardware.
- In short Direct3D 12 runs `gpuStages` read too high, by up to a third against a separate trace. The likely cause is the tick calibration after a long compile. Over 600 frames the two nearly agree.
- The Vulkan pictures of all 22 hardware reference views now differ from the reviewed ones, by up to 182 of 255. They need a new review.
- The cause of the Direct3D 12 differences and of its slow compiles is not known.
