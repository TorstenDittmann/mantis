**Test and tool scripts move from Python to C#**

New scripts are single-file C# apps that run with `dotnet run path/to/script.cs`, so the engine, its tests and its tooling share one language and only need the .NET SDK. Scripts that drive a browser or read pixels reference the [test support library](../../tests/Support) with `#:project Support/Mantis.TestSupport.csproj` and set `#:property PublishAot=false`, because Playwright serializes with reflection. The library has Playwright with the WebGPU flags, a loopback static server, a CLI runner, PNG frames decoded by the engine's own reader and Pillow-compatible luma differences.

- [roadmap.cs](../../tools/roadmap.cs) replaces `roadmap.py`. On this checkout both printed the same table. [roadmap-smoke.cs](../../tests/roadmap-smoke.cs) keeps the four cases.
- [astrolabe-smoke.cs](../../tests/astrolabe-smoke.cs) replaces `astrolabe-smoke.py`, with the cinematic helpers in [Cinematic.cs](../../tests/Support/Cinematic.cs). It passed against a local export with Chromium and SwiftShader in 42 s.
- A cached script starts in about 0.2 s. The first run, or a run after an edit, compiles it in about 5 s.

Remaining Python, in suggested order: the other 14 tests on `cinematic_smoke.py`, the 21 tests on `render_probe.py`, the CLI, SDK and release tests in the headless workflow, then the tools and the sample and website generators. `mantis_reimport.py` can move into the `mantis` CLI. Code that runs inside Blender stays Python, as Blender only runs Python: [mantis_blender.py](../../tools/mantis_blender.py), [semaphore-blender.py](../../tests/semaphore-blender.py), [courtyard-reference.py](../../tests/courtyard-reference.py) and [create_door.py](../../samples/Threshold/Art/create_door.py). Please write new scripts in C#.
