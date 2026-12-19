**Test and tool scripts move from Python to C#**

New scripts are single-file C# apps that run with `dotnet run path/to/script.cs`, so the engine, its tests and its tooling share one language and only need the .NET SDK. Scripts that drive a browser or read pixels reference the [test support library](../../tests/Support) with `#:project Support/Mantis.TestSupport.csproj` and set `#:property PublishAot=false`, because Playwright serializes with reflection. The library has Playwright with the WebGPU flags, a loopback static server, a CLI runner, PNG frames decoded by the engine's own reader and Pillow-compatible luma differences.

- [roadmap.cs](../../tools/roadmap.cs) replaces `roadmap.py`. On this checkout both printed the same table. [roadmap-smoke.cs](../../tests/roadmap-smoke.cs) keeps the four cases.
- [astrolabe-smoke.cs](../../tests/astrolabe-smoke.cs) replaces `astrolabe-smoke.py`, with the cinematic helpers in [Cinematic.cs](../../tests/Support/Cinematic.cs). It passed against a local export with Chromium and SwiftShader in 42 s.
- A cached script starts in about 0.2 s. The first run, or a run after an edit, compiles it in about 5 s.

- All render probes are C# now, and `render_probe.py` is gone. The effects, atmosphere and weather references that used NumPy are plain C# loops, so the test setup no longer installs NumPy. The effects test matched every shot within 1/255 on both hosts, and the texture test passed 21 sets with the same coverage and cost numbers as before.

- The audit, mesh-details, asset-targets, Blender reimport and agent iteration tests are C#, and `cinematic_smoke.py` is gone. Shared helpers run a fresh game project ([GameProject.cs](../../tests/Support/GameProject.cs)) and any command with input and environment control ([Command.cs](../../tests/Support/Command.cs)). All five passed locally, the Blender test with Blender 4.3.2 and the agent test also against a packed SDK.

Remaining Python, in suggested order: the other CLI, SDK and release tests in the headless workflow, then the tools and the sample and website generators. `mantis_reimport.py` can move into the `mantis` CLI. Code that runs inside Blender stays Python, as Blender only runs Python: [mantis_blender.py](../../tools/mantis_blender.py), [semaphore-blender.py](../../tests/semaphore-blender.py), [courtyard-reference.py](../../tests/courtyard-reference.py) and [create_door.py](../../samples/Threshold/Art/create_door.py). Please write new scripts in C#.
