# Automatic exposure, color grading, depth of field, motion blur and Flow XDoG

**Checks:** [Post effects](../post-effects.md), `PostEffectTests`, `LensFlareTests`, `RenderGraphTests`, `dotnet run tests/effects-smoke.cs`, `tests/coat-pattern-flare-smoke.cs`, `tests/bloom-smoke.cs`, `tests/hdr-smoke.cs`, `tests/temporal-smoke.cs` and `tests/screen-smoke.cs`. Rebuild `effects.frag`, `post.frag` and `bloom.frag` with `compile.sh`.

[Flow XDoG](../post-effects.md#flow-xdog-lines) uses [handwritten WGSL](../../src/Mantis.Graphics/Shaders/flowxdog.frag.wgsl). Run `tests/etch-smoke.cs` on the [Etch export](../../samples/Etch) for the transition back to a picture without ink.
