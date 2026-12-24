**PHYS-06, physics queries, triggers, layers, new shapes and joints, December 24, 2026.**

The engine half of [PHYS-06](https://github.com/TorstenDittmann/mantis/issues/548). The [guide](../physics.md#choose-a-shape) shows how to use it.

- Rays, moving shapes and overlap tests see static, kinematic and dynamic bodies. Results are sorted by distance and then by body, so the search structure never affects them.
- Triggers report who enters and leaves. A bullet that crosses a thin beam within one tick does both.
- 32 layers decide which bodies meet, and a filter decides what a query sees.
- New shapes are capsules, cylinders and one-sided triangle meshes for fixed scenery. A box slides over the seams of a flat mesh exactly as it does over one box.
- New joints are sliders, welds and motors. Hinges and sliders can run at a speed.
- Saves have a new version. Saves from earlier versions still load.
- Two welds in a row with long levers used to shake each other. A weld now solves its point and its turn in one step.

Unit tests compare the queries on random worlds with a march along the ray, with separating directions and with a search over every body.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~Rigid'
dotnet run tests/rigid-stress-web-smoke.cs
```

Both pass on Linux x64. The browser matches all 13,020 ticks of the twelve stress scenes, with their trigger events, query results and saves. The digests of the eleven older scenes did not change. Recordings of BridgeWakes, Keystone, Outpost, Overland, Storm, Tidewater, Tinderbox, Tumble and Tumbledown match those from main frame for frame. Oathbreaker needs prepared assets and was not compared.

On this Linux machine the page lost its WebGPU device in the Chromium that Playwright downloads. The browser check ran with an older one through `CHROMIUM_PATH`.

Known limits: a cylinder has 24 sides. A mesh does not push out a body that starts below its surface. `ConvexHull.FromPoints` rejects a few random clouds with nearly flat corners, as it did before.

Next: a trap room with laser beams, pressure plates and a swinging blade, as a sample of its own.
