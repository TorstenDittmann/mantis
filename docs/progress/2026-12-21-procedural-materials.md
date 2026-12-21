**Procedural material specialization.** Follow-up to [MAT-01](https://github.com/TorstenDittmann/mantis/issues/247).

A [surface recipe](../surface-shaders.md#specialize-a-procedural-surface) can now select compile-time branches from a shared source. Preparation sorts and validates each list of flags and emits the same definitions for the fragment and vertex stages. The project fingerprint and individual surface key include the selected flags. Existing recipes keep their output names.

Run `dotnet run tests/vertex-smoke.cs` to compile two surfaces from a shared file, change one flag, check the mapped and unmapped programs, then compare the GPU bend against the CPU reference on desktop and in a browser. Run `dotnet run tests/surface-smoke.cs` for the parameter and lighting comparisons. The Release suite checks malformed recipes before shader tools are needed.

Choose variants for whole batches where the missing work is known to have no effect. Keep mixed batches on the general path and use the same material across detail levels. Smaller shader modules can still cost additional pipelines, draws and preparation time. Measure first use and sustained frame time before adopting a split. See the [hardware record](../releases.md#candidate-record) for platform qualification.
