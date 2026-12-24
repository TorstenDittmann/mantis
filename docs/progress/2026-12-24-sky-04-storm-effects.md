**SKY-04, part one: Bolts, splashes and drips**

[Issue #545](https://github.com/TorstenDittmann/mantis/issues/545). Guides: [lightning bolts](../weather.md#lightning-bolts) and [splashes and drips](../weather.md#splashes-and-drips).

- **Bolts.** `LightningBolts` draws a branching bolt for each `LightningStrike` and lights the surroundings of the eye with one shadowed spotlight. `LightningStrike.From` takes a strike of the `WeatherTimeline`. The seed of the strike gives its shape.
- **Splashes and drips.** `RainSplashes` finds where rain lands, and where edges drip, in the `RainMap`. Each drop follows from its place in the world and the time.
- **Lights.** `LocalLight.Near` keeps the shadow of a light that stands hundreds of units away fine enough in depth.
- **No shader changed**, so prepared surfaces stay as they are.

[The check](../../tests/storm-effects-smoke.cs) on the desktop (software Vulkan) and in Chromium (software WebGPU):

| Check | Desktop | Browser |
| --- | ---: | ---: |
| Rows of the sky that the bolt crosses, of 121 | 121 | 121 |
| Light on the ground in the open and in the shadow of the roof, of 255 | 104 and 27 | 104 and 27 |
| Pixels that splashes change, from above | 391 | 390 |
| Pixels that drips change along the edge | 63 | 62 |

At most 308 pixels per frame differ by more than 8 of 255 levels between the two. A seek repeats every pixel. No hardware GPU has timed or drawn this.

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/storm-effects-smoke.cs
```

Next: tracks of feet and wheels in lying snow, which new snow fills again. They need `lit.frag`. The issue stays open until then.
