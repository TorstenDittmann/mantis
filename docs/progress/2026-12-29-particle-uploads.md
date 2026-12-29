**[Sparse particle uploads and bounds #125](https://github.com/TorstenDittmann/mantis/issues/125)**

The [emitter](../../src/Mantis.Rendering/ParticleEmitter.cs) keeps one box, count and earliest death per 256 slots for pools of at least 1,024 slots. Overwriting a slot dirties its block. A death can invalidate several blocks together. The full pool costs 8 KiB of block data. A burst across the entire pool can still require a full scan.

The [occupancy benchmark](../../benchmarks/particle-occupancy.cs) reads the batch after one spawn into a 65,536-slot pool, then reads it again without advancing. These are first-read medians of 31 trials after five warmups on a shared Linux CPU, .NET 11 Release with tiering off. The earlier build scans the written prefix. The full pool wraps on this spawn.

| Live particles | Slots before | Slots after | Before, µs | After, µs |
| ---: | ---: | ---: | ---: | ---: |
| 655 | 655 | 143 | 2.007 | 0.500 |
| 6,554 | 6,554 | 154 | 19.414 | 0.676 |
| 65,536 | 65,536 | 256 | 195.892 | 2.236 |

The second read visited zero slots in every trial. These timings exclude spawning, simulation and drawing. The desktop mode uses the [transfer counters](https://github.com/TorstenDittmann/mantis/issues/129) and reads images back separately from the measured draws.

On Linux Vulkan with SwiftShader, every occupancy level produced one draw and one 80-byte instance copy after a spawn. The logical payload and staging prefix were both 80 bytes. The unchanged draw had no instance copies or staging bytes. Sparse and full replacements produced identical PNGs, and all six images matched the earlier build. Rewinding and spawning again reproduced the same instance array. These checks establish correctness on software Vulkan. Throughput on a physical GPU remains unmeasured.

```sh
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/particle-occupancy.cs
dotnet run -c Release benchmarks/particle-occupancy.cs -- --desktop artifacts/particles
dotnet test -c Release --filter 'FullyQualifiedName~ParticleBoundsTests|FullyQualifiedName~DynamicInstancesTests'
```

The separate [particle smoke test](../../tests/particles-smoke.cs) stopped when preparing the custom dust resolve. The machine lacked glslangValidator and naga. Rerun `dotnet run tests/particles-smoke.cs` with both installed for the desktop and browser stress comparison.
