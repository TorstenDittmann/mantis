**[Benchmark identity and peak memory #130](https://github.com/TorstenDittmann/mantis/issues/130)**

The [desktop host](../../templates/hosts/desktop/Program.cs) reports the engine commit alongside all three renderer module IDs. Packing the SDK records the engine revision for builds inside a game repository. The old GPU tile command was [removed](2026-12-24-audit-locked-gate.md). Its [CPU successor](../../benchmarks/Mantis.Benchmarks/TileBenchmark.cs) records the source revision, benchmark and core builds, and shares the desktop process sampler. An unavailable peak is null with a reason. The [reference check](../../tests/hardware-reference.cs) rejects missing modules in modern receipts, changed modules, mixed formats, zero peaks and comparisons across different peak availability.

```sh
dotnet run tests/hardware-reference.cs
dotnet run tests/route-check.cs
dotnet run tests/commands-smoke.cs -- --visual
```

The six synthetic hardware reference groups and five route groups passed. A local SDK pack carried the checkout revision into the packaged Native assembly. In an unpacked copy, rebuilding Gpu and Graphics separately with a diagnostic assembly attribute changed only the corresponding module ID each time. The operating system fallback was exercised with injected samples. macOS and hardware measurements remain open.
