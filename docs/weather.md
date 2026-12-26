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

## Tracks in snow

[![A cart and a walker leave tracks in the snow, and new snow fills them](snow-tracks.jpg)](../tests/snow-tracks-fixture.cs)

`SnowTracks` presses the prints of feet and wheels into lying snow. Record each contact in the tick, and show the tracks when you draw.

```csharp
private readonly SnowTracks _tracks = new(weather);

// In Tick: a foot from heel to toe, or the stretch that a wheel rolled in this tick.
if (step is { } foot) _tracks.Press(new(Tick, foot.Heel, foot.Toe, Width: .12f, Depth: .7f));
_tracks.Press(new(Tick, wheelBefore, wheelNow, Width: .2f));

// In Draw, after Scene.Weather and Scene.Lighting are set:
_tracks.Update(scene, Tick);
```

The points lie on the ground, and a track shows only on surfaces within 0.6 units of them in height, so the floor above stays untouched. `Depth` is the share of a full cover that the contact presses away. At 1 the ground shows. A shallower print leaves pressed snow with walls that catch the light. `Thickness` sets how deep a full cover looks, 0.1 units by default.

New snow fills the tracks at the rate at which it settles in the timeline, and a thaw takes them with the snow around them. Both follow from the tick. **After a seek or a restored checkpoint** call `_tracks.Rewind(Tick)`, which forgets later contacts, or press the recorded contacts again. The same contacts then show the same snow. For a rule such as following a trail, ask `_tracks.Depth(point, Tick)`.

The map covers 1024 × 1024 points at a spacing of 0.03 units, so 15 units in each direction from the eye. Tracks fade out toward its edge. For cars seen from far above, use a wider spacing: `new SnowTracks(weather, 1024, .1f)`. The map takes 8 MB on the GPU, and only squares of 32 points with new contacts, or that come into range, are drawn again.

### Draw tracks in snow of your own

A game that paints its own snow in a [surface function](surface-shaders.md) can show the same tracks there, with `SnowCover` left at 0. `snowTrack(p)` returns how the depth changes along x and z, per world unit, and the depth from 0 to 1. It is zero where nothing was pressed or while no `SnowTracks` are attached.

```glsl
vec3 track = snowTrack(i.position);
s.normal = normalize(s.normal + .1 * vec3(track.x, 0., track.y)); // Snow that lies 0.1 units deep.
s.baseColor *= 1. - .3 * track.z;
```

[Oathbreaker](../samples/Oathbreaker) does this for boots and fallen bodies.

## Lightning bolts

[![A bolt behind a shed in the rain, and splashes and drips around its roof](storm-effects.jpg)](../tests/storm-effects-fixture.cs)

`LightningBolts` draws a branching bolt for each strike and lights the ground around the eye from it. Roofs, trees and people cast shadows in that light. Record the strikes in the tick, or build them again from the timeline.

```csharp
private readonly LightningBolts _bolts = new();
private readonly List<WeatherEvent> _recent = [];

// In Draw, after Scene.Lighting and Scene.LocalLights are set:
_recent.Clear();
_weather.Events(Tick - WeatherTimeline.FlashTicks, Tick, _recent);
var strikes = _recent.Where(e => e.Kind == WeatherEventKind.Lightning)
    .Select(e => LightningStrike.From(e, center: Vector3.Zero)).ToArray();
_bolts.Draw(scene, TickAt(blend), strikes);
```

`From` puts the strike where its thunder comes from, seen from a fixed point such as the middle of the level. Strikes of the timeline are 300 to 5,000 units away, so the camera's far plane must reach them. For a strike on a tower, make your own: `new LightningStrike(tick, towerTop, seed)`. Its seed gives its shape, so a replay and a seek show the same bolt.

- **Light.** One spotlight with a shadow covers `LightRadius` around the eye, 60 units by default. A larger radius makes its shadow coarser. It takes one place in the [shadow budget](local-lights.md#budget-shadows) and lasts 24 ticks. Set `Light` to zero to leave it out. The flash from the sky in `Weather.Lightning` stays and lights everything further away.
- **Bolt.** `Width`, `Branches` and `Color` set its look. A distant bolt is drawn about a pixel and a half wide, so that it does not flicker.

## Clouds

Give the scene a [cloud layer](atmosphere.md#clouds) from the timeline, and let the [day](day-night.md) light it.

```csharp
scene.Atmosphere = new Atmosphere { Clouds = _weather.Clouds(TickAt(blend), new CloudLayer()) };
_sky.At(hours, SkyWeather.From(_weather.Conditions(Tick))).Apply(scene);
```

`Clouds` carries the layer with the mean wind since tick zero, so clouds turn with the wind instead of jumping. Its last argument is how much stronger the wind blows up there, twice by default. `Apply` closes the sky as rain or snow sets in. As `Storm` rises, clouds grow taller, denser and darker, and lightning lights them from inside. `CloudLayer.Under(weather)` returns the same layer when you do not use `DaySky`.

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
| `Puddles` | Fills the low cells of a noise pattern of `PuddleSize` units on faces within 25° of level. Water is nearly mirror-smooth and reflects the environment. `Ripples` draws expanding rings on it. A surface can [take less of it](#keep-water-and-snow-off-a-surface). |
| `SnowCover` | Covers upward faces with rough white snow. Steeper faces hold less, and walls none. A surface can [take less of it](#keep-water-and-snow-off-a-surface). |
| `Lightning`, `LightningColor` | Adds a flash of light from the sky, stronger on upward faces. Shelters block three quarters of it. |
| `Rain`, `Snow`, `Wind` | With an atmosphere: a light haze, streaks on six layers from 1.5 to 48 units from the eye and flakes on four from 1.5 to 12, slanted by the wind. |
| `Streaks`, `Flakes`, `Ripples` | The drawn drops, the drawn flakes and the rings in puddles, each in [0, 1]. Null, the default, follows `Rain`, `Snow` and `Rain`. |
| `StreakWeight` | How heavy the streaks are in [0, 1]: more, longer and wider ones for a downpour. Default 0. |
| `StreakDepth` | How much streaks change with their distance in [0, 1]: few short clear ones before the eye, many faint ones far away, in curtains that the wind drives by. Default 0. |
| `FlakeVariety` | How much flakes differ in [0, 1]: many small and few large ones, soft ones before the eyes, eddies, and two further layers. Default 0. |
| `Strokes` | How much rain and snow look painted in [0, 1]: broad strokes and dabs in groups, with open air between them. Default 0. |
| `DropColor` | Linear color multiplied into the light of streaks and flakes, white by default. Values above 1 brighten them. |
| `Shelters` | Up to eight boxes. Below a box, the sheltered values replace the open ones and nothing falls. |
| `Map` | [Shelter from the scene](#shelter-from-the-scene) itself. It adds to the boxes. |
| `SteadyWind` | The wind that tilts the map, without gusts. Null follows `Wind`. |

A point is sheltered by a box when the slanted path rain takes to reach it passes through a box's footprint above it. Rain falls at 9 units per second and snow at 1.4, so the same wind blows snow farther under a roof. The edge is soft and widens with height. `Weather.Cover(point)` returns the same value on the CPU, so gameplay can decide whether a character stays dry.

Precipitation layers are world-locked cylinders around the eye. Turning the camera does not move the drops, and a still camera at the same tick sees the same frame. A layer stops at the camera depth, so drops do not fall in front of a closer wall. Drops catch sky light, sunlight, the local lights around them and the lightning flash. Fog dims the far layers.

A streak is a few millimeters wide, but never narrower than the pixels can show. It fades by as much as it is widened, so near drops stay thin and the far layers blend into a veil at any resolution. Streaks only add light and never darken what is behind them. Flakes cover it. In a dark scene the drops are as dim as `Atmosphere.Ambient` and the lamps make them. Raise `DropColor` to show more of the rain at night.

### Keep water and snow off a surface

The engine finds level ground by the vertex normal, so the boughs of a conifer, the top of a hedge and a sandbag get puddles too, and snow lies on a warm face as on a stone. A [surface function](surface-shaders.md) sets the share that stays, from 0 to 1:

```glsl
void surface(inout Surface s, SurfaceInput i) {
    s.puddles = 0.; // Water runs off leaves.
    s.snow = 0.;    // Snow melts on skin.
}
```

`s.puddles` scales the standing water and nothing else, so leaves still get wet and glossy. A road can set it from its height map, so that water stands only in the ruts. `s.snow` scales the snow cover with its [tracks](#tracks-in-snow).

[Impostors](impostors.md) take no puddles at all, because the averaged leaves of a crown can look as level as the ground. Snow lies on them as before.

### Shelter from the scene

A [`RainMap`](../src/Mantis.Rendering/RainMap.cs) lets the real geometry keep the rain off. It holds the height of the highest surface along the path of falling drops, around the eye. Rain, snow, wetness, puddles, snow cover, the haze and `Weather.Cover` all read it. A room is dry under its roof, a hole wets the floor below it, and an archway or a turned roof shelters exactly what it covers, however many there are.

[![A village in the rain, and a room from inside. Rain falls through the hole in its roof and wets only the floor below.](rain-map.jpg)](../tests/rain-map-fixture.cs)

Create one map and keep it. Update it once per frame, after the last batch is added and `Scene.Weather` and `Scene.Lighting` are set.

```csharp
private readonly RainMap _rain = new();

// At the end of Draw:
scene.Weather = _weather.Render(Tick);
_rain.Update(scene, wait: blend == 1);   // attaches itself to scene.Weather
```

- **Slant.** Rain and snow fall at different speeds, so each has its own heights. `SteadyWind` tilts them, and `WeatherTimeline.Render` sets it to the mean wind. A new slant redraws the whole map, so gusts move only the drops. The slant snaps to steps of 1/32 and ends at 6 units sideways per unit down.
- **What shelters.** Every opaque batch that casts sun shadows, at its finest level of detail. Foliage, cutouts, skinned meshes, vertex functions and `DynamicInstances` do not. Set `Casters` to choose other batches, such as a glass roof. Add casters whether or not the camera sees them, as for sun shadows.
- **What redraws.** Squares of 32 by 32 heights: those that come into range as the eye moves, and those above or below a batch or [resident block](visibility.md) that was added, removed or replaced. A roof in [`ResidentGroups`](visibility.md#breakable-parts) needs nothing else. Append its scenes before the update.
- **Terrain.** Its shadow grids can lie above the real ground by `TerrainGeometry.ShadowError`. The map lowers them by that much, so open ground stays wet however coarse they are. Ground can then leak rain where it shelters something by less than that.
- **When it shows.** A change draws on a worker and shows a few frames later. The browser spends about 2 ms of each frame on it instead. The first update and a jump of half a map draw at once, except where rain or snow only begins (up to 0.03), because nobody sees the missing shelter yet.
- **Same tick, same picture.** Pass `wait: true` wherever the picture must depend on the tick alone, which covers captures, seeks and paused frames. The heights depend on the eye's cell, the slant and the casters, and not on how the eye got there.
- **Size.** The default is 1,024 heights per side, 0.125 units apart, which reaches 64 units from the eye. `new RainMap(2048, .1f)` reaches farther and finer. Everything outside the map is open, except under a box.

`Weather.Cover(point, normal)` gives the answer of the shaders for a surface. `Cover(point)` assumes a floor. For a rule in a tick or on a server, keep a second map that does not follow the camera. `rules.Update(weather, center, casters)` draws it at once from a list of batches. Then read `(weather with { Map = rules }).Cover(point)`.

`Land` returns where the drop that passes a point lands, for splashes, puddles or sounds:

```csharp
if (_rain.Land(Precipitation.Rain, eye + offset, out var splash)) AddSplash(splash);
```

A game that already knows its heights can answer instead of the scene. The function gets the path of a drop and returns the height of the highest surface on it. Report changes with `Invalidate`.

```csharp
var rain = new RainMap(256) { Lookup = path => _town.HighestHit(path.At(100), path.At(0)) };
rain.Invalidate(new BatchBounds(min, max));   // the wall that fell
```

### Splashes and drips

`RainSplashes` lets rain splash where it lands and water drip from the edges of roofs, walls and branches of the level. It needs a [`RainMap`](#shelter-from-the-scene) for both.

```csharp
private readonly RainSplashes _splashes = new(radius: 10);

// At the end of Draw, after _rain.Update(scene, ...):
_splashes.Draw(scene);
```

Splashes follow `Weather.Rain` within the radius around the eye. Rooms and archways stay free of them. A drip starts where the rain map drops by 0.8 units or more, falls straight down and splashes. Edges drip on after the rain until `Weather.Wetness` is gone. Every drop follows from its place and `Lighting.EyeTime.W`, so a seek shows the same drops.

`density` is the number of drops per second on a square unit in full rain, and `DripRate` the drips per second along a unit of edge. `Size` and `Color` set the look of the drops.

### Draw your own drops

Set `Streaks` or `Flakes` to zero when a game draws its own. The haze, the slant under shelters and the rings still follow `Rain` and `Snow`. To have rings without any other rain, leave `Rain` at zero and set `Ripples`.

```csharp
scene.Weather = _weather.Render(Tick, shelters) with { Streaks = 0 };          // own drops, engine haze and rings
scene.Weather = _weather.Render(Tick, shelters) with { DropColor = new(3) };   // brighter drops at night
scene.Weather = new Weather { Wetness = 1, Puddles = .5f, Ripples = .8f };     // only rings
```

A [surface function](surface-shaders.md) can ask whether the weather reaches a place, for example to draw splashes or to keep a flame lit. `rainShelter(p)` and `snowShelter(p)` return 0 in the open and 1 below cover, like `Weather.Cover` for a floor. They read the shelter boxes and the scene's rain map. The map follows only what falls or lies. Ask `snowShelter` while there is snow and `rainShelter` while it is raining or wet.

```glsl
void unlit(inout Unlit u, SurfaceInput i) {
    u.alpha *= 1. - rainShelter(i.position);   // No splash under a roof.
}
```

## Limits

- Falling rain and snow need `Scene.Atmosphere`. Use `Density = 0` for no fog. Camera views show wet surfaces but no falling drops.
- `Shelters` are boxes that ignore the scene. Use a [`RainMap`](#shelter-from-the-scene) for holes, arches and turned roofs.
- The edge of a mapped shelter is as wide as the spacing of the heights, 0.125 units by default. Smaller gaps can leak or close, and ground within that distance of a wall can look dry.
- A map keeps only the highest surface on each path. Rain does not run down walls, and drips follow edges only as finely as the map's spacing.
- The map rests in dry weather. `Weather.Cover` then answers from the boxes alone.
- Puddles follow a noise pattern, not the terrain. They appear on any level physical surface in the open, unless its surface function [keeps them off](#keep-water-and-snow-off-a-surface). A material without a function always takes them.
- Snow covers surfaces as a material. It adds no geometry. [Tracks](#tracks-in-snow) change its light and color, not the silhouette, and cast no shadows.
- Rain ripples need `Rain` above zero and puddles, and run without an atmosphere.
- The light of a bolt covers a circle around the eye. Beyond it only the flash without shadows remains. It does not light the fog.
- Native Metal shaders were generated but not run on Apple hardware.

## Cost

The surface terms add three noise lookups per lit pixel, two more on puddles while it rains, and a loop over the shelters. The atmosphere pass adds four layers with one hash each for rain and snow, and a shelter test per step for the haze. Median frame times for the [test yard](../tests/weather-fixture.cs) at 240 × 160 on llvmpipe (software Vulkan through the earlier SDL host, review quality) were 3.4 ms dry, 3.1 ms wet, 3.0 ms with puddles, 3.8 ms with a clear atmosphere and 4.4 ms with rain. Chromium's former WebGL renderer on SwiftShader took 8.6, 8.2, 8.7, 10.6 and 11.4 ms. These are software renderer times and do not qualify hardware performance.

A `RainMap` adds four texel reads to each shelter test. It takes 8 MiB of GPU memory for rain and as much for snow at the default size, again for each camera view, and twice that on the CPU. The [village test](../tests/rain-map-fixture.cs) has 59 roofs. These are times on llvmpipe with 4 cores, so compare them and do not take them as targets.

| Case | Thread that draws | Redraw on a worker | Upload |
| --- | ---: | ---: | ---: |
| Still eye | 0.002 ms | none | none |
| Walking 5 units per second | 0.002 ms, 0.3 ms when a redraw starts | 0.9 ms every 4 units | 128 KiB |
| A roof opens | 0.002 ms, 0.3 ms when a redraw starts | 0.6 ms | 56 KiB |
| New slant, whole map | 0.002 ms, 0.1 ms when a redraw starts | 8 ms | 4 MiB |
| The same with 20,000 bricks more: walk, roof, slant | as above | 1.5, 2.0 and 33 ms | as above |

With `wait`, the redraw runs on the thread that draws: 0.6 ms for the roof, and 1.8 ms with the bricks. A whole frame of the rainy village at 320 × 192 took 21.2 ms with the map and 17.0 ms without shelter.

## Verify

`WeatherTests` cover wetting, puddles, drying under cover and in the open, snow settling and melting, seeks across checkpoints, gusts, thunder delays, event ranges, shelters, the shared uniform layout and validation. A small storm game plays thunder, rain and wind loops, and a replay and a restored checkpoint produce the same events and loop levels on the same ticks.

The [yard test](../tests/weather-smoke.cs) renders a stone yard with a roof on the desktop and in the browser. It checks that open ground darkens when wet while ground under the roof keeps its exact color, that wind moves the dry patch to where the slanted path predicts, that driven rain wets sheltered ground less, puddles, snow, lightning, falling rain and snow in motion, a canopy that keeps everything dry, streaks, flakes and rain rings on their own, streaks that never darken the wall behind them, and a seeded storm that repeats exactly at the same tick and dries afterward. Desktop and browser frames are compared pixel by pixel.

```sh
dotnet run tests/weather-smoke.cs -- --out artifacts/weather
```

The [storm test](../tests/storm-effects-smoke.cs) strikes behind a shed on the desktop and in the browser. It checks the bolt, the shadow of the roof, splashes in the open, drips along the edge and exact repeats after a seek. `StormEffectTests` cover the rest without a GPU.

```sh
dotnet run tests/storm-effects-smoke.cs
```

The [track test](../tests/snow-tracks-smoke.cs) sends a walker and a cart through a snowy yard on the desktop and in the browser. It checks that tracks appear where they were pressed and nowhere else, that new snow fills them until nothing is left, and that a seek repeats every pixel.

```sh
dotnet run tests/snow-tracks-smoke.cs
```

The [village test](../tests/rain-map-smoke.cs) looks straight down on the ground around a room, an archway and 57 roofs, in rain and snow, with and without wind. Every pixel away from an edge must be dry or wet as `Weather.Cover` says, on the desktop and in the browser. It also checks that no drop falls in the closed room, that rain falls through the open roof, and that a frame repeats exactly after others. `RainMapTests` compare a map that followed the eye with one drawn from nothing. Add `-- --measure` for the times above.

```sh
dotnet run tests/rain-map-smoke.cs
```

Both need the .NET SDK with the WebAssembly packs, and a Vulkan driver; the first run restores Playwright and needs Chromium.
