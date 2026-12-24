**WORLD-11 · Castellan, a new castle for every seed**

The demo of [WORLD-11](https://github.com/TorstenDittmann/mantis/issues/561): [Castellan](../../samples/Castellan). Guide: [Levels from a seed](../levels.md).

- One seed makes a curtain wall of tiles, a keep of 2 or 3 floors with two keys and a crown, and a village. All of it stands on one navigation mesh.
- A knight finds the way alone until the player takes over. The keep opens above their head, floor by floor.
- Building it found a gap between stairs and floors on the navigation mesh, fixed with the engine half.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~EveryCastleCanBeTaken
dotnet run tests/castellan-smoke.cs
```

The unit test builds 1,000 castles and reaches every room, key and doorstep on foot. In Chromium all 2,804 ticks of the replay had the same state as in .NET, and building a castle took at most 96 ms on a shared cloud machine.

Not measured: frame rates on a graphics card. The pictures come from software Vulkan and software WebGPU.

Next: Torsten's look at the demo.
