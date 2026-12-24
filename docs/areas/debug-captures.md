# Debug captures

**Guide:** [Debug captures](../render-debug.md).

**Read first:** [Encodings](../../src/Mantis.Rendering/RenderDebug.cs), [GPU host](../../src/Mantis.Graphics/DebugCapture.cs), and `lit.frag`.

**Checks:** Run `RenderDebugTests` and `AgentTests`, then `dotnet run tests/debug-smoke.cs` with Lavapipe and Chromium. A `lit.frag` change requires `compile.sh` and a fresh Verdigris `prepare`.
