# Explain a stutter

A window that averages 69 frames a second can still freeze once for a second. Every windowed host therefore keeps a frame trace: how long each frame took, what its time went to, and the frames around the slowest ones since the game started. It costs a few timestamps per frame, never waits for the GPU and stays the same size however long the game runs.

## Get a trace

```sh
mantis play --project samples/Outpost --trace stutter.json
```

Play until the stutter happens, then close the window. The receipt's `pacing` section has the percentiles and names the slowest frames with their likely causes. `play` prints it with or without `--trace`. The trace file adds the frames around each slow one, and `--trace` also turns on GPU times and pose changes.

| Host | Summary | Whole trace |
| --- | --- | --- |
| `mantis play` | `pacing` in the receipt | `--trace FILE.json` |
| `mantis benchmark --windowed` | `pacing` in the receipt | `--trace FILE.json` |
| `mantis benchmark` | `pacing` in the receipt with `--trace` | `--trace FILE.json`. Offscreen frames wait for the GPU, which counts as `queueWait` |
| `LoopHost` | `pacing` in `Report()` | `--trace FILE.json` or `LoopOptions.Trace`, written on disposal |
| Browser | `window.mantisFrameTrace()` | The same call. Add `?trace-frames=1` to the address for pose changes |
| Your own host | `GpuHost.WritePacing` | `GpuHost.TraceJson`, with `Trace.Detailed` for GPU times and poses |

A game with its own loop can split its share of the frame. `LoopHost` counts everything between `BeginFrame` and `Present` as `game` unless the game says otherwise:

```csharp
int steps = host.BeginFrame();
host.Renderer.Trace.Enter(FramePhase.Simulation);
for (int i = 0; i < steps; i++) world.Step();
host.Renderer.Trace.Enter(FramePhase.Scene);
host.Present(Build(host.Blend));
```

## Compare runs

`mantis benchmark --windowed` plays the replay in real time in a window and ends after `--frames` shown frames or with the replay. Choose a fixed quality preset, because `auto` can change the resolution during the run. `MANTIS_MAX_FPS` caps the rate and `MANTIS_VSYNC=0` turns off the wait for the display.

```sh
mantis benchmark --project samples/Outpost --windowed --quality standard --width 1920 --height 1080 --frames 480 --trace outpost-120.json
mantis benchmark --project samples/Outpost --quality standard --width 1920 --height 1080 --frames 240 --trace outpost-offscreen.json
```

The window's replay follows the clock, so the frame count is not the tick count. At 120 Hz, 480 frames cover 240 ticks. The offscreen benchmark draws one frame for each tick.

## Read the result

A frame runs from the end of one draw to the end of the next. `phaseMs` divides all of it, and each moment counts once.

| Phase | Time spent |
| --- | --- |
| `events`, `simulation`, `scene`, `game` | Reading input, stepping the simulation, building the scene, or all of a game-owned loop's work |
| `prepare`, `upload`, `record` | Setting up targets and lights, uploading, and recording render passes |
| `acquire` | Waiting for the window's next image, which blocks while the display or the GPU is behind |
| `queueWait` | Waiting for earlier GPU work: the limit of three queued frames on macOS, or the idle wait offscreen |
| `submit`, `present` | Handing the commands to the queue, and the present call. With `MANTIS_SUBMIT_THREAD=1` they only hold the hand-over, and waiting for the frame before counts as `acquire` |
| `pace` | Sleeping for the frame rate cap, or before asking a hidden window again |
| `finish` | Storing new pipelines and writing captures |
| `host` | Everything else. In a browser this includes the wait for the next animation frame |

Some costs lie inside those phases and are listed beside them: `compileMs` for pipelines compiled at first use, with their names in `pipelines`, `jitMs` for .NET code compiled on the main thread, and `gcPauseMs` with `collections` for garbage collections of generation 0, 1 and 2.

Each entry of `slowest` has a `cause`, which explains at least half of the time over the median:

| Cause | Meaning |
| --- | --- |
| `cold` | Something ran for the first time: `pipelineCompile` or `jit` |
| `cpu` | A CPU phase, or `garbageCollection`. `part` names it |
| `gpu` | The frame waited, and it or one of the three before it kept the GPU busy that much longer than usual |
| `synchronization` | The frame waited, and GPU times do not explain it or were not measured |
| `pacing`, `outside` | Sleeping for the cap, or time outside the engine |
| `unresolved` | No cause covers half |
| `none` | The frame took less than 1.5 times the median |

A [crash report](crash-reports.md) holds the last 60 frames in the same form.

The cause is a guess from one frame's numbers. Check it against the frames around it.

The first frame holds the load, so percentiles leave it out. Read `startup` for it. They also leave out frames that found no window image and the first one after, because a minimized window is not a stutter. `presented`, `missed`, `skipped`, `held` and `skippedDraws` count what happened to each frame. `missed` frames were drawn before the window turned out to have no image, and `skipped` ones were not drawn. The receipt's `presentation.missed` counts both. `ticks` counts simulation steps, and `droppedTicks` those a `LoopHost` left out after a stall. `poses.unique` counts frames that showed a different camera or different objects than the frame before, and `repeated` the ones that did not. Shader animation, lights and the HUD do not count as a pose.

## What it cannot see

- `presentTiming` is `estimated`. wgpu-native does not say when the display showed a frame, so `presentIntervalMs` is the time between returns of the present call. A browser page does not learn it either, and its intervals are between the ends of draws. `unsupported` lists every field a host cannot measure, and why.
- GPU times need timestamp queries and arrive a few frames late. A frame drawn while every timing buffer was still in use has `gpuMs: null`, and so does one for which the GPU left out a timestamp, which happens on Metal. A page with `trace-frames=1` records them too, if the browser has timestamp queries.
- A detailed trace includes the last 256 draws in `recentFrames`. For [half-resolution fog](atmosphere.md), `fogGpuMs.march` times the smaller image, including lamp selection and integration. `fogGpuMs.resolve` times the full-size blend, including rays marched again at depth edges. Both already count toward `gpuStageMs.atmosphere` and `gpuMs`. Clouds can add time to the atmosphere total. A full-resolution march has no separate resolve. Offscreen `phaseMs.queueWait` includes the synchronous wait and can overlap the GPU times.
- `overhead` is the trace's own cost per frame. It covers the CPU only. Compare a run without `--trace` to see whether the GPU timestamps slow a device down.
