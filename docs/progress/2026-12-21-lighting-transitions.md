**Lighting transitions and material shading.** Follow-up to [LIT-01](https://github.com/TorstenDittmann/mantis/issues/251), [MAT-01](https://github.com/TorstenDittmann/mantis/issues/247) and [SCALE-04](https://github.com/TorstenDittmann/mantis/issues/263).

The physically based shader uses the final surface normal to skip cascade sampling when direct sunlight cannot contribute. The twelve Poisson taps use constant indices. The shadows debug view still evaluates visibility. Re-prepare custom materials to use the updated template.

The pipeline cache now checks for a compatible weather or local-light program before compiling a new variant when those effects switch off. The sun texture layout must match. First use of an effect can still require compilation.

On macOS, run `dotnet run tests/lighting-transitions.cs` for the four weather and light combinations. They matched the cold reference within 1/255 without additional specialized pipelines. The cascade, weather and local-light smoke tests passed on Metal and Chrome. All 1,051 unit tests passed in three successive runs after one intermittent allocation failure in `MeshOcclusionTests.SteadyQueriesAllocateNothingAndRasterizeOncePerCamera`. See the [hardware record](../releases.md#candidate-record) for the separate platform qualification process. Next, check cold startup and transitions from dry scenes to the first use of rain.
