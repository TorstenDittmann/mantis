# Rain, snow and wet surfaces

[Day and night](day-night.md) · [Fog and clouds](atmosphere.md) · [Wind](wind.md) · [Render plan](render-graph.md) · [Materials](materials.md) · [Replays](replay.md) · [Test](../tests/weather-smoke.cs)

`Scene.Weather` makes physical surfaces wet, adds puddles and lying snow, and flashes lightning across the scene. With an [atmosphere](atmosphere.md), rain streaks and snowflakes fall in front of the camera. A seeded `WeatherTimeline` turns a schedule of conditions into the state for each tick, so a replay or a seek shows the same storm and plays its thunder on the same tick.

[![The same yard dry, in rain, with puddles and under snow. The roof keeps the ground below it dry.](weather.jpg)](../tests/weather-fixture.cs)

## Schedule the weather

Keys set the conditions from a tick on. The timeline blends linearly from each key to the next.

```csharp
var weather = new WeatherTimeline(seed: 7,
    new WeatherKey(0) { Sun = 1, Temperature = 14 },
    new WeatherKey(600) { Rain = 1, Storm = 1, Sun = 0, Wind = new(5, 1), Gusts = .6f, Temperature = 11 },
    new WeatherKey(4200) { Rain = .3f, Wind = new(2, 0) },
    new WeatherKey(6000) { Sun = 1, Temperature = 13 });
```

| Key field | Default | Meaning |
| --- | ---: | --- |
| `Rain`, `Snow` | 0 | Falling precipitation in [0, 1]. |
| `Storm` | 0 | Thunderstorm strength in [0, 1]. A full storm averages one strike every 6.7 seconds. |
| `Wind` | 0 | Mean wind on X and Z in units per second. |
| `Gusts` | 0 | Seeded gusts in [0, 1]. At 1 the wind speed varies from half to one and a half times the mean. |
| `Temperature` | 12 | Air temperature in degrees Celsius. Snow settles below 1 and melts above 0. |
| `Sun` | 1 | Share of direct sun that reaches the ground for drying and melting. It does not move the sun. |

In `Tick`, read the conditions, surface state and events for the current tick. In `Draw`, pass the rendered weather to the scene.

```csharp
protected override void OnTick(GameInput input)
{
    _events.Clear();
    _weather.Events(Tick - 1, Tick, _events);
    foreach (var e in _events)
        Emit(new(e.Kind == WeatherEventKind.Thunder ? "thunder" : "lightning", e.Strike.ToString()));
}

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    // ... Drops fall with Lighting.EyeTime, so set its W to TickAt(blend) / 60 ...
    scene.Weather = _weather.Render(Tick, [new WeatherShelter(new(-4, 2.6f, -3), new(-.5f, 2.8f, 1))]);
    scene.Atmosphere = new Atmosphere { Density = .01f };
    return scene;
}
```

`Conditions(tick)`, `Surfaces(tick)`, `Flash(tick)` and `Events(from, to, list)` are pure functions of the seed, the keys and the tick. Surface water and snow integrate one fixed step per tick from tick zero. The timeline caches a checkpoint every 600 ticks, so seeking backward or far ahead does not replay the whole history.

## Thunder and wind

Each 60-tick window holds at most one lightning strike. Its odds follow the storm strength at the window's start. Its tick, distance (300–5,000 units), direction and strength come from the seed. Thunder arrives `distance / 343` seconds later, rounded to a tick, with the same `Strike` number and direction. `Events` lists every strike and thunder in a half-open range of ticks in order, so stepping one tick at a time, jumping or restoring a checkpoint never drops or repeats one.

Play thunder from `SpatialSoundFor` at a position along `Direction`, and keep rain and wind loops whose volume and pitch follow `Conditions(Tick)`. They come from the tick, never from a wall clock. The gusts travel over the ground: `Wind(tick)` returns the [wind field](wind.md) that bends plants, `Conditions(tick)` reads it at the world origin and `Conditions(tick, position)` somewhere else. `Flash(tick)` returns the lightning brightness: three fading pulses over 24 ticks after each strike. `Render` copies it into `Weather.Lightning`.

## Surfaces

`Surfaces(tick)` reports five values in [0, 1].

| Value | Rises | Falls |
| --- | --- | --- |
| `Wetness` | in rain and from meltwater | with evaporation, faster with sun, wind and warmth |
| `Puddles` | in rain once the ground is soaked, and from meltwater | slowly, as water drains and evaporates |
| `Snow` | in snowfall below 1 °C | above 0 °C, faster in sun and rain |
| `ShelteredWetness` | from rain the wind drives under cover | with evaporation in shade, more slowly |
| `ShelteredSnow` | from snow the wind drives under cover | above 0 °C without sun |

`WeatherRates` sets how fast each happens, in seconds of steady full-strength weather. The defaults wet the ground in about 20 seconds of heavy rain and dry it over several minutes of sun. Puddles fill over 90 seconds and drain over 15 minutes. `Shelter` is the share of precipitation that a 10 units per second wind drives under cover. A film can use faster rates to show a full cycle.

## Rendering

The weather changes physical materials: PBR materials, surface maps and [surface shaders](surface-shaders.md) after their function runs. Legacy surfaces are unchanged.

| Weather field | Effect |
| --- | --- |
| `Wetness` | Darkens porous bases by up to half and lowers roughness toward 0.12. Walls take about half the water of the ground. |
| `Puddles` | Fills the low cells of a noise pattern of `PuddleSize` units on faces within 25° of level. Water is nearly mirror-smooth and reflects the environment. `Ripples` draws expanding rings on it. |
| `SnowCover` | Covers upward faces with rough white snow. Steeper faces hold less, and walls none. |
| `Lightning`, `LightningColor` | Adds a flash of light from the sky, stronger on upward faces. Shelters block three quarters of it. |
| `Rain`, `Snow`, `Wind` | With an atmosphere: a light haze, streaks on six layers from 1.5 to 48 units from the eye and flakes on four from 1.5 to 12, slanted by the wind. |
| `Streaks`, `Flakes`, `Ripples` | The drawn drops, the drawn flakes and the rings in puddles, each in [0, 1]. Null, the default, follows `Rain`, `Snow` and `Rain`. |
| `DropColor` | Linear color multiplied into the light of streaks and flakes, white by default. Values above 1 brighten them. |
| `Shelters` | Up to eight boxes. Below a box, the sheltered values replace the open ones and nothing falls. |

A point is sheltered when the slanted path rain takes to reach it passes through a box's footprint above it. Rain falls at 9 units per second and snow at 1.4, so the same wind blows snow farther under a roof. The edge is soft and widens with height. `Weather.Cover(point)` returns the same value on the CPU, so gameplay can decide whether a character stays dry.

Precipitation layers are world-locked cylinders around the eye. Turning the camera does not move the drops, and a still camera at the same tick sees the same frame. A layer stops at the camera depth, so drops do not fall in front of a closer wall. Drops catch sky light, sunlight, the local lights around them and the lightning flash. Fog dims the far layers.

A streak is a few millimeters wide, but never narrower than the pixels can show. It fades by as much as it is widened, so near drops stay thin and the far layers blend into a veil at any resolution. Streaks only add light and never darken what is behind them. Flakes cover it. In a dark scene the drops are as dim as `Atmosphere.Ambient` and the lamps make them. Raise `DropColor` to show more of the rain at night.

### Draw your own drops

Set `Streaks` or `Flakes` to zero when a game draws its own. The haze, the slant under shelters and the rings still follow `Rain` and `Snow`. To have rings without any other rain, leave `Rain` at zero and set `Ripples`.

```csharp
scene.Weather = _weather.Render(Tick, shelters) with { Streaks = 0 };          // own drops, engine haze and rings
scene.Weather = _weather.Render(Tick, shelters) with { DropColor = new(3) };   // brighter drops at night
scene.Weather = new Weather { Wetness = 1, Puddles = .5f, Ripples = .8f };     // only rings
```

## Limits

- Falling rain and snow need `Scene.Atmosphere`. Use `Density = 0` for no fog. Camera views show wet surfaces but no falling drops.
- Shelters are boxes. They do not use the shadow map or the scene geometry, so an archway needs a box under its vault.
- Puddles follow a noise pattern, not the terrain. They appear on any level physical surface in the open.
- Snow covers surfaces as a material. It adds no geometry, depth or footprints.
- Rain ripples need `Rain` above zero and puddles, and run without an atmosphere.
- Lightning lights surfaces but casts no shadows and draws no bolt.
- Native Metal shaders were generated but not run on Apple hardware.

## Cost

The surface terms add three noise lookups per lit pixel, two more on puddles while it rains, and a loop over the shelters. The atmosphere pass adds four layers with one hash each for rain and snow, and a shelter test per step for the haze. Median frame times for the [test yard](../tests/weather-fixture.cs) at 240 × 160 on llvmpipe (software Vulkan through the earlier SDL host, review quality) were 3.4 ms dry, 3.1 ms wet, 3.0 ms with puddles, 3.8 ms with a clear atmosphere and 4.4 ms with rain. Chromium's former WebGL renderer on SwiftShader took 8.6, 8.2, 8.7, 10.6 and 11.4 ms. These are software renderer times and do not qualify hardware performance.

## Verify

`WeatherTests` cover wetting, puddles, drying under cover and in the open, snow settling and melting, seeks across checkpoints, gusts, thunder delays, event ranges, shelters, the shared uniform layout and validation. A small storm game plays thunder, rain and wind loops, and a replay and a restored checkpoint produce the same events and loop levels on the same ticks.

The [yard test](../tests/weather-smoke.cs) renders a stone yard with a roof on the desktop and in the browser. It checks that open ground darkens when wet while ground under the roof keeps its exact color, that wind moves the dry patch to where the slanted path predicts, that driven rain wets sheltered ground less, puddles, snow, lightning, falling rain and snow in motion, a canopy that keeps everything dry, streaks, flakes and rain rings on their own, streaks that never darken the wall behind them, and a seeded storm that repeats exactly at the same tick and dries afterward. Desktop and browser frames are compared pixel by pixel.

```sh
dotnet run tests/weather-smoke.cs -- --out artifacts/weather
```

It needs the .NET SDK with the WebAssembly packs, and a Vulkan driver; the first run restores Playwright and needs Chromium.
