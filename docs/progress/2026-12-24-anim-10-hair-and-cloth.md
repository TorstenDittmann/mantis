**ANIM-10 · Hair that moves and cloth that keeps its layers apart**

- [Issue #540](https://github.com/TorstenDittmann/mantis/issues/540). [`Hair`](../../src/Mantis.Core/Hair.cs) simulates guides in the tick, with the body as colliders, the gusts of the [wind](../wind.md) and the combed style as its rest. [`HairMesh`](../../src/Mantis.Rendering/HairMesh.cs) draws thousands of strands between them with the existing GPU skinning, so no shader changed. See the [guide](../hair-fur-skin.md#let-hair-move).
- `ClothSettings.LayerRoom` lets [cloth collide with itself](../cloth.md#keep-layers-apart). Points meet triangles, edges meet edges, and layers that got through each other are pulled apart again. The default is 0, which gives the same folds as before.
- Hair and cloth share [the code for colliders](../../src/Mantis.Core/ClothContacts.cs), which moved out of `Cloth`.
- Both are state of the simulation: `Save`, `Load`, a seek and a teleport work as they do for cloth.

![A bust with long hair and a round cape before, during and long after a fast turn](../hair-motion.jpg)

Five characters took 4.1 ms per tick for their hair and 20 ms for capes with `LayerRoom`, against 2.7 ms without it, on one core of the Linux container. So give it to the cloth in close-up, not to a crowd.

Verified on Linux x64 with llvmpipe and Chromium's SwiftShader: the Release suite with new `HairMotionTests` and `ClothTests`, `cloth-smoke`, `hair-skin-smoke` and `dotnet run tests/hair-motion-smoke.cs`. In the last one a head turns fast, teleports, stands in the wind and rests. The hair and a heap of cloth are the same to the last bit on the desktop and in the browser, the pictures differ in at most 0.26 % of pixels, a seek draws the same frame, and nothing moves after a long rest.

Not done: hair that collides with other hair, two pieces of cloth that collide with each other, a cape that never tangles when its wearer spins several times a second, times in the browser, and physical hardware. No sample uses either yet.
