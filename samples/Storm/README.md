# The Storm

[Water](../../docs/water.md) · [Weather](../../docs/weather.md) · [Rigid bodies](../../docs/physics.md#rigid-bodies) · [Surface shaders](../../docs/surface-shaders.md) · [Test](../../tests/storm-smoke.cs)

[![The red bow of a container ship comes out of a wave at night, and water breaks over her deck](../../docs/storm.jpg)](View.cs)

[Play it in the browser](https://cool-tree-72cd.yeet.page), which needs WebGPU.

A hurricane keeps every ship out of the harbour of North Haven, and its hospital has no medicine left. You are the captain of the container ship Petrel and have 200 doses on the bridge. A helicopter can pick them up, but only at the bow. Carry the case over 170 m of deck, in first person, in two to five minutes. How many doses arrive whole is your score.

One marker shows the way, and the line at the top shows how far it is. Six places lie in between:

| Place | What is there |
| --- | --- |
| The long walk | A walk under the containers with cold lamps. Waves come over the rail |
| Fallen stacks | A way through an open container and over a hatch, where two loose containers slide with every roll |
| Burning oil | A tanker blows up beside the ship and holes the tanks over the walk. Waves only beat the burning oil down, so put out three fires with foam |
| The flooded hold | Lightning takes the power. Find the watertight door by torchlight. Water runs through when the bow goes up |
| Open hatches | Nothing stops the waves here. Run from post to post, with waterspouts beside the ship |
| The bow | Hold on to the mast in the last wave, then put the case into the basket |

Hold on when a wave is called, or it takes you along and breaks 20 doses, or 10 in the hold. An empty case ends the way. R goes back to the last place.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Storm
mantis run --project samples/Storm --verify --expect-complete --save storm.json
mantis inspect --project samples/Storm storm.json ship --tick 3600
mantis capture --project samples/Storm --tick 222 --quality cinematic --out wave.png
mantis export web --player --project samples/Storm --out artifacts/storm
dotnet run -c Release tests/storm-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device. The web export is [the page that players get](../../docs/player-page.md), with the start screen in [Web/](Web).

| Action | Key |
| --- | --- |
| Walk | WASD |
| Run | Shift |
| Look around | Mouse |
| Take the case or the extinguisher, use a door | E |
| Put out a fire, turn a wheel | Hold E |
| Hold on | Hold Space |
| Watch the demo, or take over | X |
| Back to the last place, or play again | R |

## How it works

**One sea.** [Sea.cs](Sea.cs) is a sum of long waves plus up to two single waves. The ship, the containers and the captain on deck feel the same waves that [swell.glsl](Art/swell.glsl) draws. [water.py](Art/water.py) writes the waves into both files. The chop, the foam and the clouds are pictures only.

**The ship parts the sea.** The waves do not know the ship, so [Swash.cs](Swash.cs) adds what she does to them. It is a small water simulation on a grid of 232 by 104 cells that covers 464 by 208 m. The grid stays where the water is, and the hull moves through it. The hull pushes water out of the way at the bow and when it falls into a wave, and it stops what runs against its side. That water runs away as ridges on both sides, stands higher where a wave hits, lies lower on the other side, and leaves foam where it breaks. The shader of the sea reads the field from a picture that changes every frame. What the hull throws up may rise to the rail, but only a wave comes over it. Nothing in the game depends on the field.

**Water on deck.** What comes aboard lies on the ship and goes along with her. The front of a wave is fast at the rail and slows down on its way across. The rest sloshes to the lower side, falls over the edges of the hatches and drains.

**A heavy ship.** [Ship.cs](Ship.cs) averages the water under 208 m of hull, so that short waves pass below her. She heaves and pitches in eight seconds and rolls in thirteen. A cross swell from astern keeps her rolling a little. Waves from the side push in the rhythm of the roll, and waves from ahead do not. Without way the rudder has no grip.

**The way.** [Route.cs](Route.cs) holds the floors, the walls and everything to hold on to, and names the next goal. The marker, the line at the top and the demo all read it, so they always agree. [Game.cs](Game.cs) starts each part when the captain gets there. [Crossing.cs](Crossing.cs) is one value that holds everything except the containers, so a checkpoint is a copy.

**Every place has its own light.** [View.cs](View.cs) mixes the colour of the sky, the haze, the rain and the lamps from the place where the captain is. The long walk is cold, the oil is orange, the hold is red and black, the hatches are green, and the bow gets the first daylight.

**Cargo.** Every stack has lashings that wear with the push it feels. A stack that breaks free sheds its top containers as [rigid bodies](../../docs/physics.md#rigid-bodies) in the frame of the ship. They bump into their neighbours, fall over the side, float and sink.

**Nothing stands still.** [Unrest.cs](Unrest.cs) lets the same pull that wears the lashings move what is on the bridge. In the hold the water leans the other way than the ship, and drums and cartons float on it. Lamps swing and their shadows with them, a handset dangles from its cord, flasks and the fire extinguisher roll from wall to wall, and the captain sways.

**Lightning is the light.** Between two strokes only the lamps of the ship, her searchlight and the burning tanker shine. [Storm.cs](Storm.cs) picks the strokes of the weather, and [Game.cs](Game.cs) adds some behind the walls of water and the waterspouts, so that they show against the sky. During a stroke [View.cs](View.cs) moves the sun to the bolt, which throws hard shadows through the windows. A close one makes the lamps flicker. A stroke has three flashes at most.

**The autopilot.** [Autopilot.cs](Autopilot.cs) tries 17 courses against the waves and takes the best one. It turns the bow into the wall of water at the end.

**The demo.** [Pilot.cs](Pilot.cs) plays the captain with the keys of a player: the way to the next goal, and both hands on something when a wave comes. The bundled replay has the case in the basket at tick 5,293 and ends at tick 7,094.

**Pictures.** The sample brings its own surfaces: the sea and the clouds, wet windows with wipers, radar and dials, waterspouts, water that breaks on the hull, and rain that flies through the beam of the searchlight. The engine adds physical materials, shadows, fog, fire and smoke, rain and the camera's lens. [Effects.cs](Effects.cs) draws the lightning bolts.

**Water that hits.** Two impacts were computed as real fluid: a wave that runs into the side of the ship and up the stacks, and a bow that falls into a crest. [splash.cpp](Art/splash.cpp) follows up to four million particles of water around the hull with the FLIP method. [splash.py](Art/splash.py) keeps the paths of 24,576 pieces of each one in a picture, with the light that reaches them through the rest of the water. [Splash.cs](Splash.cs) and [spray.glsl](Art/spray.glsl) play them back on the graphics card. Every piece is a clump of torn water that closes to foam near the hull and tears into drops in the air. [Game.cs](Game.cs) marks the place, the time and the force of each hit, and the picture follows from these numbers alone, so any frame can be the first one. On deck [swell.glsl](Art/swell.glsl) lifts the sea over the rail, breaks it on the walkway and drains it, and [glass.glsl](Art/glass.glsl) lets the water run over the windows and the captain's eyes.

**Sound.** [sounds.py](Art/sounds.py) mixes 101 sounds and an orchestra score from CC0 recordings, and [Sounds.cs](Sounds.cs) plays them. The bridge and the hold have their own sounds, muffled and with the hum of the ship, and the deck has wind, rain and sea in the open. A close thunder or a slam pushes everything else down for a moment. The score has three layers that follow the danger. Thunder and the blast arrive as late as their distance asks, at 343 m/s.

**Assets.** Scripts in [Art/](Art) build the ship, the bridge, the containers and the harbour from scanned CC0 surfaces and models, and its sounds from CC0 recordings. See [ASSETS.md](ASSETS.md).

**First look.** The game shows the ship and every place of the way behind the loading bar, so that nothing stalls play.

## Showcase

This is the scene for [SHOW-06](https://github.com/TorstenDittmann/mantis/issues/316). Its [test](../../tests/storm-smoke.cs) plays the whole way with the demo and with a player's keys, lets go before every wave, breaks all doses, walks everywhere to look for traps, looks for open places in the plates of the ship and for things in the way of the captain's eyes, checks that thunder arrives as late as its distance asks, and compares the game with the browser. A review is open.

## Known limits

- The simulation takes 0.17 ms per tick on average on a cloud machine.
- Frame times on a graphics card are not measured yet. On software Vulkan a frame costs about as much as one of the first version, which averaged 12.2 ms on an M3 Pro at 1280 × 720.
- Nobody else is on board to see. The first mate and the crew of the helicopter are voices in the subtitles.
