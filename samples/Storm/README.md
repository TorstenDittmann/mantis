# The Storm

[Water](../../docs/water.md) · [Weather](../../docs/weather.md) · [Rigid bodies](../../docs/physics.md#rigid-bodies) · [Surface shaders](../../docs/surface-shaders.md) · [Test](../../tests/storm-smoke.cs)

[![A container ship falls into a wave at night while another one breaks over her side](../../docs/storm.jpg)](View.cs)

[Play it in the browser](https://insightful-wave-f9f9.yeet.page), which needs WebGPU.

You are the captain of the container ship Petrel. An island is running out of water and medicine, and a hurricane lies in between. The autopilot sails her through the night. You are on foot after five seconds, and your work is out on deck: keep 376 containers on board, in first person, for six minutes. How many arrive is your score.

The ship tears at her lashings. The plan of the stacks at the top shows which ones give way, and red ones go over the side first. Tighten them, and let nothing burn next to them. When the first mate calls a wave, hold the rail, or it takes you along. On the way you meet:

| Minute | What happens |
| --- | --- |
| 0:38 | One single wave shows on the radar, 15 m high. She turns into it |
| 1:13 | Containers float in the water ahead |
| 1:49 | The tanker Arcturus blows up. Burning pieces rain on the deck and eat through the lashings |
| 2:36 | Three waterspouts wander across the course and pull at the stacks |
| 3:46 | Lightning hits the mast. No light and no rudder, and fallen stacks block the walk. Find your way between the bays by torchlight and close the breaker |
| 4:08 | A cut cable burns, and soon a second wall of water comes, higher than the first |
| 6:08 | The harbour lights of North Haven, before dawn |

The times are those of the demo, which plays the bundled replay in 23,615 ticks and brings 362 containers.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Storm
mantis run --project samples/Storm --verify --expect-complete --save storm.json
mantis inspect --project samples/Storm storm.json ship --tick 3600
mantis capture --project samples/Storm --tick 1140 --quality cinematic --out wave.png
mantis export web --player --project samples/Storm --out artifacts/storm
dotnet run -c Release tests/storm-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device. The web export is [the page that players get](../../docs/player-page.md), with the start screen in [Web/](Web).

| Action | Key |
| --- | --- |
| Walk | WASD |
| Run | Shift |
| Look around | Mouse |
| Tighten lashings, put out a fire, close the breaker | Hold E |
| Use a door | E |
| Hold the rail | Hold Space |
| Watch the demo, or take over | X |
| Back to the last checkpoint, or sail again | R |

Too many waves without a hand on the rail, an empty deck and a ship that drifts without power end the crossing. Each stage starts with a checkpoint.

## How it works

**One sea.** [Sea.cs](Sea.cs) is a sum of long waves plus up to two walls of water. The ship, the containers and the captain on deck feel the same waves that [swell.glsl](Art/swell.glsl) draws. [water.py](Art/water.py) writes the waves into both files. The chop, the foam and the clouds are pictures only.

**A heavy ship.** [Ship.cs](Ship.cs) averages the water under 208 m of hull, so that short waves pass below her. She heaves and pitches in eight seconds and rolls in thirteen. A cross swell from astern keeps her rolling a little. Waves from the side push in the rhythm of the roll, and waves from ahead do not. Without way the rudder has no grip.

**Cargo.** Every stack has lashings that wear with the push it feels. A stack that breaks free sheds its top containers as [rigid bodies](../../docs/physics.md#rigid-bodies) in the frame of the ship. They bump into their neighbours, knock down whoever stands below, fall over the side, float and sink.

**Work on deck.** [Game.cs](Game.cs) finds what the captain can reach. The plan of the stacks and the marker in [Overlay.cs](Overlay.cs) come from the same list of jobs that the demo works through, so they always agree. While the captain is on deck, a steep wave comes over the rail on their side every 14 to 20 seconds.

**Nothing stands still.** [Unrest.cs](Unrest.cs) lets the same pull that wears the lashings move what is on the bridge. Lamps swing and their shadows with them, a handset dangles from its cord, flasks and the fire extinguisher roll from wall to wall, and the captain sways.

**Lightning is the light.** Between two strokes only the lamps of the ship, her searchlight and the burning tanker shine. [Storm.cs](Storm.cs) picks the strokes of the weather, and [Game.cs](Game.cs) adds some behind the walls of water and the waterspouts, so that they show against the sky. During a stroke [View.cs](View.cs) moves the sun to the bolt, which throws hard shadows through the windows. A close one makes the lamps flicker. A stroke has three flashes at most.

**The story follows the ship.** [Game.cs](Game.cs) starts each part when the ship gets there. [Crossing.cs](Crossing.cs) is one value that holds everything except the containers, so a checkpoint is a copy.

**The autopilot.** [Autopilot.cs](Autopilot.cs) tries 17 courses against the waves, the floating containers, the fire and the waterspouts, and takes the best one. It turns the bow into the walls of water.

**The demo.** [Pilot.cs](Pilot.cs) plays the captain with the keys of a player: the most urgent job first, the shortest way between the stacks, and both hands on the rail when a wave comes.

**Pictures.** The sample brings its own surfaces: the sea and the clouds, wet windows with wipers, radar and dials, waterspouts, water that breaks on the hull, and rain that flies through the beam of the searchlight. The engine adds physical materials, shadows, fog, fire and smoke, rain and the camera's lens. [Effects.cs](Effects.cs) draws the lightning bolts.

**Water that hits.** Two impacts were computed as real fluid: a wave that runs into the side of the ship and up the stacks, and a bow that falls into a crest. [splash.cpp](Art/splash.cpp) follows up to four million particles of water around the hull with the FLIP method. [splash.py](Art/splash.py) keeps the paths of 24,576 pieces of each one in a picture, with the light that reaches them through the rest of the water. [Splash.cs](Splash.cs) and [spray.glsl](Art/spray.glsl) play them back on the graphics card. Every piece is a clump of torn water that closes to foam near the hull and tears into drops in the air. [Game.cs](Game.cs) marks the place, the time and the force of each hit, and the picture follows from these numbers alone, so any frame can be the first one. On deck [swell.glsl](Art/swell.glsl) lifts the sea over the rail, breaks it on the walkway and drains it, and [glass.glsl](Art/glass.glsl) lets the water run over the windows and the captain's eyes.

**Sound.** [sounds.py](Art/sounds.py) mixes 92 sounds and an orchestra score from CC0 recordings, and [Sounds.cs](Sounds.cs) plays them. The bridge has its own wind, rain and sea, muffled and with the hum of the ship, and the deck has them in the open. A close thunder or a slam pushes everything else down for a moment. The score has three layers that follow the danger. Thunder and the blast arrive as late as their distance asks, at 343 m/s.

**Assets.** Scripts in [Art/](Art) build the ship, the bridge, the containers and the harbour from scanned CC0 surfaces and models, and its sounds from CC0 recordings. See [ASSETS.md](ASSETS.md).

**First look.** The game shows seven places of the crossing behind the loading bar, so that nothing stalls play.

## Showcase

This is the scene for [SHOW-06](https://github.com/TorstenDittmann/mantis/issues/316). Its [test](../../tests/storm-smoke.cs) plays the whole crossing with the demo and with a player's keys, stays inside, lets go of the rail, checks that thunder arrives as late as its distance asks, and compares every part with the browser. Times on real hardware and a review are open.

## Known limits

- The simulation takes 0.12 ms per tick on average on a cloud machine.
- Frame times on a graphics card are not measured yet. On software Vulkan a frame costs about as much as one of the first version, which averaged 12.2 ms on an M3 Pro at 1280 × 720.
- Nobody walks on the bridge except the captain. The first mate is a voice in the subtitles.
