# After the Rain

[3D plan](../../docs/high-end-3d.md#showcase-checklist) · [Route test](../../tests/after-rain-smoke.cs) · [Route check](../../tools/routes/after-the-rain.json) · [Assets](ASSETS.md)

[![The street as the rain ends, the baker's window, the low camera at the bend and the same street in mist](../../docs/after-the-rain.jpg)](../../docs/after-the-rain.jpg)

A walk down a wet cobbled street at night. Eight lanterns stand along the right side and three more swing on ropes between the houses. The rain has put one of them out. Light it again and go on to the clock tower.

One recorded route plays the walk in 48 seconds. It runs after the rain, in rain, in mist and on dry stone with the same input, so any tick can be compared across them.

| Ticks | Where | What to look for |
| --- | --- | --- |
| 1–150 | Start | A low camera while the last drops fall. The paving mirrors the sky and the lanterns |
| 151–820 | First lanterns | Glints move over the setts with the camera. The baker's window lies on the wet lane |
| 821–1050 | Paving | The camera looks down until no lantern is in the picture. Their light on the stones must stay |
| 1565 | Dark lantern | It lights, and with it the wall, the paving and the traveller |
| 1875–2304 | Bend | A camera 40 cm above the paving. The traveller's reflection walks along below them |
| 2305–2905 | Tower | The lit clock and the gate |

## Run it

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`. The seed picks the weather.

| Seed | Condition |
| --- | --- |
| 0 | After the rain. The last drops fall in the first seven seconds, and the water stays |
| 1 | Steady rain |
| 2 | Thick mist over the wet street |
| 3 | The same night on dry stone, the reference for the wet surfaces |

```sh
mantis play --project samples/AfterTheRain
mantis run --project samples/AfterTheRain --verify --expect-complete --save after.json
mantis inspect --project samples/AfterTheRain after.json lanterns --tick 1600
mantis export web --project samples/AfterTheRain --out artifacts/after-the-rain
dotnet run tests/after-rain-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device. Add `?seed=1` to the exported page for rain.

| Action | Keyboard and mouse |
| --- | --- |
| Walk, run | WASD, Shift |
| Look | Mouse |
| Light the lantern | F |
| Next weather | R |
| Follow camera or the fixed low cameras | Tab |

## How the light works

**Reflections.** Wet stone traces the picture first. Where the trace finds nothing, it falls back to four [reflection probes](../../docs/reflections.md) along the street. [Night.cs](Night.cs) computes them at startup from the same lanterns, walls and sky, so a lantern above the picture still shines on the stones. The lane is 25,000 separate setts laid in arcs, and each breaks the mirror image a little.

**Lanterns.** Each one is a downward [spot light](../../docs/local-lights.md) and a weak point light for the walls. A spot needs one shadow view where a point light needs six. All eleven lanterns and the baker's window cast shadows. Their twelve views fit the default [shadow budget](../../docs/local-lights.md#budget-shadows) of 24, so none has to fade out for another. The walls and the paving receive shadows but cast none. The fill light has no highlight of its own, so the stones mirror each lantern once.

**Weather.** The [timeline](../../docs/weather.md) starts 150 seconds before the walk, so the street is soaked. After the rain, water still drips from the eaves and `Ripples` keeps a few rings in the puddles.

**Fog.** Thin [fog](../../docs/atmosphere.md) puts a halo around every lantern. It marches one ray for each 2 x 2 pixels, which is enough for fog this soft. There is no sun and no moonlight, because the houses stand too close for either to reach the paving.

## Compare images

Reflections and temporal anti-aliasing read the previous frames, so a single `capture` shows only the fallback. Capture a short sequence and use its last frame:

```sh
mantis sequence --project samples/AfterTheRain --tick 1952 --until 1960 --quality standard \
  --width 1920 --height 1080 --out artifacts/bend-wet
mantis sequence --project samples/AfterTheRain --seed 3 --tick 1952 --until 1960 --quality standard \
  --width 1920 --height 1080 --out artifacts/bend-dry
```

The [route test](../../tests/after-rain-smoke.cs) replays all four seeds and requires the same events and the same walk. On the desktop it checks that wet paving follows the traveller at least twice as much as dry paving does, that the picture is equally bright with and without traced reflections while every lantern is offscreen, and that shadows do not pop on nine ticks between two lanterns. It then compares wet against dry stone, mist against clear air, and the desktop against Chromium.

## Files

- [Street.cs](Street.cs) holds the measurements in meters, the lanterns, the colliders and the sheltered boxes. [Houses.cs](Houses.cs) builds the paving, houses, tower and ironwork with [Mason.cs](Mason.cs).
- [Night.cs](Night.cs) holds the weather, the sky and the reflection probes. [View.cs](View.cs) lights and draws the scene.
- [Traveller.cs](Traveller.cs) dresses the skinned figure and holds its animation graph. [Sounds.cs](Sounds.cs) synthesizes the rain, the gutters and the footsteps.
- [Route.cs](Route.cs) is the recorded input, written as legs. [Game.cs](Game.cs) holds the rules, cameras and state.

## Showcase

This sample covers [SHOW-02](https://github.com/TorstenDittmann/mantis/issues/312). Its [test](../../tests/after-rain-smoke.cs) checks moving reflections, the offscreen fallback, wetness, fog and steady shadows.

## Known limits

- It misses 60 FPS at 1080p on an Apple M3 Pro: p95 is 25 to 31 ms on the wet street. A window lowers its render scale to make up for it. The [handoff](../../docs/progress/2026-12-22-show-02-after-the-rain.md#frame-times) has every number.
- The first frame after a camera cut has no history, so its reflections come from the probes alone.
- Small bright specks flicker on the wet setts close to the camera.
