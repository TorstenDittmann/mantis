**Rendering · A loading screen can build shaders on more threads**

Shaders built with half of the processor's threads and at most four, also while nothing else ran. No Man's Village spends about 40 of its 56 seconds to the first picture on Direct3D 12 there, almost all of it in the shader compiler.

- `GpuHost.PipelineThreads` sets how many build at once, and 0 goes back to the default. A change takes effect during a build. `mantis play` and exported desktop games use all threads but one behind their loading bar.
- Opening the [pipeline cache](../pipeline-cache.md) and `BuildPrepared(wait: true)` use all threads but one, because nothing else runs until they return.
- Phones keep the default, and a browser page decides for itself.

```sh
dotnet run tests/shader-stalls.cs
dotnet run tests/pipeline-cache-smoke.cs
```

Not measured: how much sooner a game opens on hardware. It depends on how well the driver's compiler shares its work.
