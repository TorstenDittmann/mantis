# Slipface

[Loose sand, snow and mud](../../docs/loose-ground.md) · [Vehicles](../../docs/physics.md) · [Roadmap item LAND-05](https://github.com/TorstenDittmann/mantis/issues/558) · [Browser test](../../tests/slipface-smoke.cs) · [Assets](ASSETS.md)

[![The truck before the dunes, on a slipface, in the ruts of the lake and at the camp in the snow](../../docs/slipface.jpg)](../../docs/slipface.jpg)

The last truck of the year crosses a dune sea, a drying lake and a pass in the snow to a camp. The ground gives way under it. Wheels sink in, throw sand and bog down, steep faces slide, and every rut stays until the end.

Follow the blue scarves. The pressure of the tires decides how you travel. Soft tires are wide and float on sand and snow, but they are slow and drag in mud. Hard ones are fast on firm ground and cut into everything else. When the truck is stuck, dig.

One recorded drive plays it in 1 minute 54 seconds.

| Ticks | Where | What to look for |
| --- | --- | --- |
| 1–2645 | Dunes | The driver lets air out first. Berms rise beside the ruts, and sand runs down the slipfaces after the truck |
| 2646–3938 | Lake | The tires are pumped up again. Mud is pushed out to the sides and keeps the walls of the ruts |
| 3939–4505 | Foot of the pass | At medium pressure the tires cut deep into the snow until the truck barely moves |
| 4506–4644 | A stop | Air out, then eight spades cut a ramp in front of the wheels |
| 4645–6523 | Pass | On soft tires it climbs in the light of its own lamps |
| 6524–6824 | Camp | The engine stops. Turn around: the ruts are still there |

The hour follows the way and not the clock, so every driver arrives at dusk.

## Run it

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`. The seed changes nothing.

```sh
mantis play --project samples/Slipface
mantis run --project samples/Slipface --verify --expect-complete --save drive.json
mantis export web --project samples/Slipface --out artifacts/slipface --player
```

| Action | Keyboard and mouse |
| --- | --- |
| Drive, steer, back out | WASD |
| Let air out | C |
| Pump up | Shift |
| Dig, while the truck stands | Hold E |
| Handbrake | Space |
| Back to the last pole | R |
| Look around | Mouse |

A gamepad works too.

## How it works

**Ground.** [Land.cs](Land.cs) is a function from a place to a height, a depth and a material: 2.5 m of sand, a crust of mud over a hard bed, and drifts of snow up to 85 cm. [`LooseGround`](../../docs/loose-ground.md) does the rest. The state reports `ground.added` once a second, the volume that the drive has made or lost. It is zero to the last grain, however much the truck moves and however many ruts have been packed away behind it.

**Truck.** [Truck.cs](Truck.cs) is a [`Vehicle`](../../docs/physics.md). A pressure is a width of the tread, a top speed and what the tires lose on each ground. `SetTread` changes the width while it drives, and the loose ground works out the rest: how deep a wheel sinks, how it grips and when it buries itself.

**Digging.** Every fifth of a second a spade cuts a ramp in front of one wheel with `Dig`, throws the same volume aside with `Pour` and treads the ramp down with `Press`.

**Marks.** `LooseGeometry` passes what lies on each place to the [surface shader](Art/ground.glsl) in the vertex color, so pressed sand turns dark and smooth and loose sand loses its ripples. [Marks.cs](Marks.cs) lays the pattern of the tread into the ruts and throws dust, clods and snow. All of it follows from the tick, so a rewind shows the same cloud.

**Light.** [View.cs](View.cs) takes the sun and the sky from [DaySky](../../docs/day-night.md). Two spotlights are the lamps of the truck.

**Sound.** [Sounds.cs](Sounds.cs) mixes three recordings of old trucks by the speed of the engine and its load. The ground under the tires is made of hundreds of short pieces of real steps and spades.

**Same on every machine.** The rules use `PortableMath.Lerp`. `float.Lerp` rounds once on most desktop processors and twice in WebAssembly, and one boulder that lay a millionth of a meter aside was enough to end in another place.

## Files

- [Game.cs](Game.cs) holds the rules, the camera, the state and the checkpoints. [Drive.cs](Drive.cs) is the recorded drive.
- [View.cs](View.cs) draws the scene and [Instruments.cs](Instruments.cs) the display. [Scenes.cs](Scenes.cs) loads the models.
- [Film.cs](Film.cs) puts the camera beside the truck for pictures and films, with `SLIP_EYE`.
- [Art](Art) holds the shaders and the scripts that make the models, the pictures and the sounds.
