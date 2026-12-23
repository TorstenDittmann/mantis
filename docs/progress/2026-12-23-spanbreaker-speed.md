**Spanbreaker runs about 30% faster in the browser, December 23, 2026.**

[Spanbreaker](../../samples/Spanbreaker/README.md) now draws less per frame. It has no roadmap item. Torsten asked for it directly. [PR 486](https://github.com/TorstenDittmann/mantis/pull/486) has the change and its checks.

- [`ShareDepth`](../temporal-antialiasing.md) writes motion in the camera's depth pass, so the world is drawn once less per frame. It needs a sky that writes no depth. The sky belongs to [The Bridge Wakes](../../samples/BridgeWakes/Stage.cs), which changed too. A copy of the material for the race alone cost the ending a shader that loading had not prepared.
- `Atmosphere.HalfResolution` marches a quarter of the fog's rays, and the race leaves out lamps that are off. The fog's fast lamp glow works with up to 64 lamps. The race passed 109 and now passes 25 to 65.

Two runs of each release, alternating, on an M3 Pro on mains power. Each is 60 seconds of full throttle, most of lap one, in headless Chrome 159 at 1920 by 1080, which stops at 60 frames per second:

| | Before | After |
| --- | ---: | ---: |
| Frames per second | 41.8, 42.8 | 54.8, 55.1 |
| 95th percentile frame, ms | 33.4, 33.4 | 33.3, 33.3 |
| Average resolution scale | 0.70, 0.64 | 0.86, 0.87 |
| Time to load, s | 17.8, 23.4 | 7.0, 6.6 |
| Download, MB | 58.9, 58.9 | 19.5, 19.5 |

"Before" is the release of December 22, so "after" also has the engine changes merged in between. They include faster draw recording. The shorter load comes from [assets as separate files](../assets.md#web-exports), not from this change.

```sh
dotnet run tests/spanbreaker-smoke.cs
dotnet run tests/bridge-wakes.cs
```

Both pass on Linux x64, the first also in Chromium, and so does the Release suite.

Not tested: a visible window on a 120 Hz display, laps two and three on the M3 Pro, Windows and phones.

Next: find what still makes about one frame in ten take twice as long.
