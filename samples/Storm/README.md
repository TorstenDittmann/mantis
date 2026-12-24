# The Storm

[Water](../../docs/water.md) · [Weather](../../docs/weather.md) · [Rigid bodies](../../docs/physics.md#rigid-bodies) · [Surface shaders](../../docs/surface-shaders.md) · [Test](../../tests/storm-smoke.cs)

[![Lightning strikes ahead of a container ship at night, seen from the bridge](../../docs/storm.jpg)](View.cs)

You are the captain of the container ship Petrel. An island is running out of water and medicine, and a hurricane lies in between. Sail into it at night and bring 376 containers across, in first person, in about seven minutes. How many arrive is your score.

Keep the bow in the waves. When they catch the ship from the side, she rolls, the lashings wear out and whole stacks go over the side. On the way you meet:

| Minute | What happens |
| --- | --- |
| 0:39 | One single wave shows on the radar, 15 m high and off the bow. Turn into it |
| 1:13 | Containers float in the water. They cut the hull open |
| 1:49 | The tanker Arcturus blows up, and her oil burns on the waves |
| 2:36 | Three waterspouts wander across the course |
| 3:45 | Lightning hits the mast. The power is gone and the rudder is stuck. Go out on deck by torchlight, cross over between the stacks and close the breaker. Hold the rail when a wave comes |
| 4:44 | A second wall of water, higher than the first |
| 6:43 | The harbour lights of North Haven, before dawn |

The times are those of the pilot, who sails the bundled replay in 25,657 ticks and brings 327 containers.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Storm
mantis run --project samples/Storm --verify --expect-complete --save storm.json
mantis inspect --project samples/Storm storm.json ship --tick 3600
mantis capture --project samples/Storm --tick 12280 --quality cinematic --out strike.png
mantis export web --project samples/Storm --out artifacts/storm
dotnet run -c Release tests/storm-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device.

| Action | Key |
| --- | --- |
| Wheel, or walk | A and D, or WASD |
| Engine | W and S |
| Look around | Mouse |
| Use a door, the wheel or the breaker | E |
| Hold the rail | Space |
| Run | Shift |
| Hand the ship to the pilot, or take over | X |
| Back to the last checkpoint, or sail again | R |

Rocks, wrecks, burning oil, a hull full of holes, a roll that is too far, an empty deck and a wrong course end the crossing. Each stage starts with a checkpoint.

## How it works

**One sea.** [Sea.cs](Sea.cs) is a sum of long waves plus up to two walls of water. The ship, the containers and the captain on deck feel the same waves that [swell.glsl](Art/swell.glsl) draws. [water.py](Art/water.py) writes the waves into both files. The chop, the foam and the clouds are pictures only.

**A heavy ship.** [Ship.cs](Ship.cs) averages the water under 208 m of hull, so that short waves pass below her. She heaves and pitches in eight seconds and rolls in thirteen. A cross swell from astern keeps her rolling a little. Waves from the side push in the rhythm of the roll, and waves from ahead do not. Without way the rudder has no grip.

**Cargo.** Every stack has lashings that wear with the push it feels. A stack that breaks free sheds its top containers as [rigid bodies](../../docs/physics.md#rigid-bodies) in the frame of the ship. They bump into their neighbours, fall over the side, float and sink.

**Nothing stands still.** [Unrest.cs](Unrest.cs) lets the same pull that wears the lashings move what is on the bridge. Lamps swing and their shadows with them, a handset dangles from its cord, flasks and the fire extinguisher roll from wall to wall, and the captain sways.

**Lightning is the light.** Between two strokes only the lamps of the ship, her searchlight and the burning tanker shine. [Storm.cs](Storm.cs) picks the strokes of the weather, and [Game.cs](Game.cs) adds some behind the walls of water and the waterspouts, so that they show against the sky. During a stroke [View.cs](View.cs) moves the sun to the bolt, which throws hard shadows through the windows. A close one makes the lamps flicker. A stroke has three flashes at most.

**The story follows the ship.** [Game.cs](Game.cs) starts each part when the ship gets there. [Crossing.cs](Crossing.cs) is one value that holds everything except the containers, so a checkpoint is a copy.

**The pilot.** [Pilot.cs](Pilot.cs) steers with the keys of a player. It tries 17 courses against the waves, the floating containers, the fire and the waterspouts, and takes the best one.

**Pictures.** The sample brings its own surfaces: the sea and the clouds, wet windows with wipers, radar and dials, waterspouts, spray, and rain that flies through the beam of the searchlight. The engine adds physical materials, shadows, fog, fire and smoke, rain and the camera's lens. [Effects.cs](Effects.cs) draws the lightning bolts.

**Sound.** [Sounds.cs](Sounds.cs) computes wind, rain, engine, thunder, creaking steel, things that knock about and a score that follows the danger. Thunder and the blast arrive as late as their distance asks, at 343 m/s.

**Assets.** Scripts in [Art/](Art) build the ship, the bridge, the containers and the harbour from scanned CC0 surfaces and models. See [ASSETS.md](ASSETS.md).

**First look.** The game shows seven places of the crossing behind the loading bar, so that nothing stalls play.

## Known limits

- The simulation takes 0.12 ms per tick on average on a cloud machine.
- Frame times on a graphics card are not measured yet. On software Vulkan a frame costs a little less than one of the first version, which averaged 12.2 ms on an M3 Pro at 1280 × 720.
- Nobody walks on the bridge except the captain. The first mate is a voice in the subtitles.
