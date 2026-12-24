**LIT-05: Lamp shadows in fog, and smoke that casts shadows**

[Issue #543](https://github.com/TorstenDittmann/mantis/issues/543). Guides: [lamps behind walls](../atmosphere.md#lamps-behind-walls) and [smoke shadows](../fire-and-smoke.md#let-smoke-cast-shadows).

- **Fog.** A local light with a shadow lights only the air it can see. `fog.frag` reads the atlas that the lit surfaces already use, for the glow in even fog, for fog volumes and for rain and snow. No map is drawn twice. In even fog the smooth five-sample sum stays, and 8 to 40 dithered shadow samples scale it. This is always on, because the old picture was wrong. Lamps without `Shadows` still light the fog behind a wall.
- **Smoke.** `Scene.SmokeShadows` is new and off by default. The CPU sums every puff along the light into a 128 × 128 map for the sun and a 64 × 64 octahedral map for each of up to eight lamps. A map keeps the optical depth at eight planes, so smoke also shades itself. The maps sit beside the light records in the texture that surfaces already read, so no binding was added to the lit program. They come from the scene alone, and a seek gives the same picture.
- **Prepared surfaces.** `lit.frag` changed, so the samples and the engine's own programs are prepared again. A game's older surfaces keep working until it turns on `SmokeShadows`, and then the frame names the surface to prepare.

[The check](../../tests/air-shadows-smoke.cs) gives the same numbers on the desktop (software Vulkan) and in Chromium (software WebGPU):

| Compared with | Result |
| --- | --- |
| Fog: a fine march with exact walls, seven setups | 0.04 to 0.25 of 255 levels apart on average, at most 3.3 at the 99th percentile |
| A lamp in the next room, door closed | 0 levels here, against 49 with its shadow off |
| Smoke in sunlight: exact rays through each ball | 0.001 to 0.002 apart on average, at worst 0.03 for a cloud and 0.10 for a single ball |
| Smoke before a lamp: exact rays | 0.019 apart on average, 0.17 at worst |
| Smoke shadow: how much the drawn smoke covers | 101% for a cloud, 95% for a single ball |

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/air-shadows-smoke.cs
```

160 puffs take about 0.6 ms of CPU for the sun and 1.3 ms for each lamp on the review machine. No hardware GPU has timed or drawn this.

Next: a sample that turns smoke shadows on. Tinderbox fits, and its look is for Torsten to judge.
