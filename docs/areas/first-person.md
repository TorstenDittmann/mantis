# First-person hands

**Guide:** [Keep hands in front of the world](../render-graph.md#keep-hands-in-front-of-the-world).

**Read first:** `FirstPersonDepth`, `SetDepthRange` and `KeepDepth` in [the shared camera depth](../../src/Mantis.Graphics/SharedDepth.cs). The depth copy that later passes sample gets the real depth back in [neardepth.frag.wgsl](../../src/Mantis.Graphics/Shaders/neardepth.frag.wgsl), so those passes know nothing of the range.

**Checks:** `dotnet run tests/first-person-smoke.cs`.
