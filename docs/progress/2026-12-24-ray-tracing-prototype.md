**Hardware ray tracing prototype**

NEXT-02. The branch `torsten/project-thread-atv3dz` traces sun shadows, reflections and live light with ray queries. It is not merged. The answer is "not yet": [the comparison](../ray-tracing.md) has the reasons, and [the Windows record](../ray-tracing/windows.md) the numbers and pictures.

The prototype needs the patched wgpu-native from [tools/ray-query](../../tools/ray-query/README.md) and `MANTIS_RAYS`. Without them, frames take the shipped path.

Verification, from the repository root:

```sh
dotnet build src/Mantis.Cli -c Release
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~LightScene|FullyQualifiedName~LiveLight"
dotnet run tools/ray-query/measure.cs -- LIBRARY OUT --probe
```

The 24 tests pass. On an RTX 5050 with Vulkan, the probe and 34 timing runs finish without a hang.

A first version hung on an M3 Pro and the Mac restarted. `while (rayQueryProceed(&query)) {}` never ends in the Metal code that naga 29.0.3 writes. The loop is gone, but nobody has run the fix on a Mac. Save your work first and start with `--probe`.

Not checked: Metal after the fix, the full Release suite, browser builds, and the frames in which geometry breaks.
