# Day and night

[Environment lighting](environment-lighting.md) · [Sun shadows](sun-shadows.md) · [Fog and clouds](atmosphere.md) · [Weather](weather.md) · [HDR](hdr.md) · [Yard test](../tests/daynight-smoke.cs)

`DaySky` draws the sky for any hour and lights the scene to match. The sun rises, reddens and sets. The moon takes over with its phase, and stars turn around the pole. Sky colors come from a model of the Earth's air, so sunlight, sky light, reflections and exposure agree without tuning each hour by hand.

[![The same yard at dawn, noon, dusk and midnight](day-night.jpg)](../tests/daynight-fixture.cs)

## Add the sky

Keep one `DaySky` for the life of the game. Ask it for a frame each time you draw, then apply that frame to the scene.

```csharp
private readonly DaySky _sky = new(new DaySkySettings { Latitude = 52, DayOfYear = 172 });

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    double hours = 6 + Tick / 3600.0;                        // One hour per minute at 60 ticks per second.
    var sky = _sky.At(hours, new SkyWeather(Clouds: .2f));
    var scene = new Scene
    {
        ViewProjection = Camera(aspect),
        Lighting = new(Lighting.DirectionalShadow(Center, sky.LightDirection, 40), new(Eye, Tick / 60f), new(0, 1, 0, 1), default, default),
        SunShadows = new SunShadows { Distance = 60 },
        Atmosphere = new Atmosphere { Density = .004f }      // Optional.
    };
    sky.Apply(scene);
    AddWorld(scene);
    return scene;
}
```

Set the camera, `Lighting` and `Atmosphere` before `Apply`. It fills in the rest: the light direction, `Scene.SunLight`, `Scene.Environment`, `Scene.HdrExposure`, the fog's ambient light and the sky itself. Pass `stops` to brighten or darken the result. The scene needs [physical materials](materials.md), like every HDR scene.

The result depends only on the hours and the weather. Derive both from the tick, never from a wall clock, and a seek shows the same pixels as playing up to that tick.

Hour 12 is noon, when the sun is highest. Hours past 24 run into the next days, which moves the season and the moon's phase along. North is -Z and east is +X. `North` turns the compass. `sky.Season(hours)` is the matching [season for plants](seasons.md).

For a month of another length, pass `moonDays` to `At`: `sky.At(hours, weather, moonDays: 14)` shows the moon of two weeks later and leaves the season alone. Set `Frame.Halo` before `Apply` to draw the ring that thin ice clouds put around the moon.

## Use the light in gameplay

A frame has the numbers a game may need: `SunDirection`, `MoonDirection`, `MoonPhase`, `SunLight`, `SkyLight`, `Exposure` and `Radiance(direction)`. `LightDirection` is the body that casts shadows. It is the sun until its disc has set, then the moon. Both are dark when they swap, so shadows do not jump.

`Moonlit` is true between sunset and sunrise. Use it to light lamps or change ambient sounds.

## Change the weather

`SkyWeather.Clouds` hides the sky and the sun behind an even gray layer. `Haze` whitens the sky and reddens a low sun. With a [weather timeline](weather.md), use `SkyWeather.From(timeline.Conditions(tick))`.

A `CloudLayer` in the [atmosphere](atmosphere.md) draws moving clouds with their own shadows. `Apply` then sets its `Coverage` from the weather and leaves the sunlight at full strength between the clouds. `SkyWeather.Storm` makes them taller and denser and the light darker. The even layer closes in from 60 percent cover.

## Settings

| Setting | Default | Effect |
| --- | ---: | --- |
| `Latitude` | 45 | Degrees north. Negative values are south of the equator. |
| `DayOfYear` | 172 | Day at hour zero. 80 and 266 are the equinoxes, 172 the June solstice. |
| `North` | 0 | Radians that turn the compass about +Y. |
| `MoonAge` | 14.8 | Days since new moon at hour zero. The moon is full near 14.8. |
| `SunIntensity` | 1.2 | Sunlight above the air. A surface facing the noon sun gets a brightness near one. |
| `MoonIntensity` | 0.01 | Light of a full moon. The real one is 400,000 times fainter than the sun, too dark to play in. |
| `MoonColor` | (0.72, 0.84, 1) | Linear color of moonlight. |
| `Ground` | (0.22, 0.2, 0.17) | Linear color of the land below the horizon. It lights the scene from below. |
| `Stars` | 1 | Brightness of the stars. Zero hides them. |
| `MilkyWay` | 0 | Brightness of the Milky Way, which turns with the stars. Zero hides it. |
| `SunSize`, `MoonSize` | 1, 1.6 | Drawn discs relative to the real ones. |
| `Adaptation` | 0.7 | How far exposure follows the light. Zero keeps one exposure. One makes night as bright as noon. |
| `MaxExposure` | 6 | Most stops that exposure opens at night. |
| `Step` | 0.25 | Degrees of travel before sky colors and reflections update. Direction and brightness follow in between. |
| `EnvironmentSize` | 16 | Face size of the environment map. [Reflection probes](reflections.md) in the scene need the same size. |

For your own exposure or sky, set the pieces from the frame instead of calling `Apply`. `Dome()` is the sky batch. `Scene.SunLight` also works without `DaySky`. It scales the direct light of `Lighting.SunExposure` on surfaces, fog, clouds and rain, and is white by default. See [how to dim the sun or moon](materials.md#dim-the-sun-or-moon).

## Use baked light

[Baked light](baked-light.md) holds the bounce of one hour. Bake with a frame of that hour, then tint the light as the day goes on.

```csharp
private static readonly DaySky Sky = new();
private static readonly DaySky.Frame Noon = Sky.At(12);

new LightBake("village") { Sun = Noon.LightDirection, SunLight = Noon.SunLight, Environment = Noon.Environment }

scene.BakedLightTint = sky.BakedTint(Noon);
```

The tint follows the brightness and color of the sky and of the sunlight that surfaces reflect. The second argument of `BakedTint` is the share of reflected sunlight. Use 0 for open land and more for rooms and narrow streets. Patches of bounced light stay where the noon sun put them.

## Prepare surface functions again

A project with [surface functions](surface-shaders.md) must run `mantis prepare` once with this SDK. Until then, a scene that uses `DaySky`, `SunLight` or `BakedLightTint` gets an error that says so. Other scenes keep working.

## Cost

The CPU computes the sky for fixed heights of the sun and moon and blends between them. While time runs, it builds the next height in small pieces, a few per frame. A jump to another hour builds what it needs at once.

| Work on the CPU | Desktop, x64 | Browser, interpreted |
| --- | ---: | ---: |
| First frame | 150 ms | 710 ms |
| Most frames | 0.01 ms | 0.1 ms |
| A frame that crosses a `Step` | 1 to 3 ms | 5 to 10 ms |
| A jump to another hour | 55 ms | 315 ms |

These are times from one cloud machine with four cores and Chromium. Create the `DaySky` and call `At` while the game loads.

The GPU cost is one full-screen draw behind the world, with sixteen texture reads per light. Direct and baked light each gain one multiplication.

A moving sun also changes what depends on it. [Sun shadow](sun-shadows.md) cascades that are kept between frames must draw again when the light direction changes. If the sun may move in steps, pass `At` a rounded hour, such as `Math.Floor(hours * 60) / 60`. Baked light shares a texture with the environment map, so each `Step` uploads both again.

## Limits

- The air is that of a viewer near the ground. The sky does not change with altitude, and distant hills take their haze from the [atmosphere](atmosphere.md), not from this model.
- The moon follows the sun's yearly path. Its own tilt, eclipses and planets are left out, and stars do not form real constellations. To add some, place them with the inverse of `Frame.StarTurn`: Z is the celestial pole, X is right ascension 0 and Y is 90 degrees.
- Reflections contain the sky and clouds' even gray layer, but not the sun and moon discs, the stars or a `CloudLayer`. The direct light adds its own highlight.
- At dusk the exposure climbs, and every lamp, flame or hand in lamplight burns white. Set `Frame.Gain` before `Apply` to make the sky and all that it lights stronger instead. `Apply` lowers the exposure by the same, so the land looks as before: `frame.Gain = MathF.Pow(2, MathF.Max(0, frame.Exposure - 5));` holds it at 5 stops.
- Stars fade while the camera turns under [temporal anti-aliasing](temporal-antialiasing.md), without leaving trails, and return when it stops. Set `Frame.Stars` below 1 to show fewer of them, for example while a long exposure holds the last light.
- [Camera views](camera-views.md) draw the sky batch with the main view's exposure.
- Apple and Windows hardware were not tested.

## Verify

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~DaySky'
dotnet run tests/daynight-smoke.cs -- --out artifacts/day-night
```

[`DaySkyTests`](../tests/Mantis.Tests/DaySkyTests.cs) check the sun's height by season, the moon's phases, smooth light through a whole day, the environment map against the sky and equal results after seeks. The [yard test](../tests/daynight-smoke.cs) renders dawn, noon, dusk and night on the desktop and in the browser. It compares sky colors, lit and shaded ground and exposure with the CPU model. It checks that the post's shadow points away from the light, that the discs stand where they should with the moon's lit side toward the sun, that baked ground keeps its look, and that a seek back repeats every pixel.
