**PHYS-06, a trap corridor to play, December 24, 2026.**

[Gauntlet](../../samples/Gauntlet/README.md) is the demo for [PHYS-06](https://github.com/TorstenDittmann/mantis/issues/548). A crate on a plate lifts a gate, one laser blinks, a block on rails cuts another one, and two blades swing across the way out. All of it runs on triggers, rays, sliders, hinges, welds, a motor and layers.

The [debug view](../debug-drawing.md) of a physics world drew capsules as balls and left out meshes, because it was written beside them. It now draws both, and triggers in orange.

```sh
dotnet run tests/gauntlet-smoke.cs
dotnet run tests/examples-smoke.cs
```

Both pass on Linux x64. The browser reaches the same state on all 1,313 ticks, with a checksum over every body.

Not tested: sound by ear, and a visible window. The game waits for a review by a person.

Next: play it, and adjust the timing of the lasers and blades if it is too hard.
