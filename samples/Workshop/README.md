# The Workshop

[3D plan](../../docs/high-end-3d.md#showcase-checklist) · [Test](../../tests/workshop-smoke.cs) · [Route check](../../tools/routes/workshop.json) · [Assets](ASSETS.md)

[![The closed workshop by lamplight, the lamp pushed aside, the wall open to the yard and the room seen from outside](../../docs/workshop.jpg)](../../docs/workshop.jpg)

An instrument maker's workshop, seen through the maker's eyes. Push the lamp and its light swings around the room. Take a hammer from the wall and knock out the boards on the north side, and the sun comes in, with the birds. Carry the boards back and the room is as dark and as quiet as before.

Nothing about the light or the sound is baked. The bounced light, the shadows and the echo all follow what the player does.

## Run it

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Workshop
mantis run --project samples/Workshop --verify --expect-complete --save workshop.json
mantis inspect --project samples/Workshop workshop.json lamp --tick 420
mantis export web --project samples/Workshop --out artifacts/workshop
dotnet run tests/workshop-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device.

| Action | Keyboard and mouse |
| --- | --- |
| Walk, run | WASD, Shift |
| Look | Mouse |
| Take, put down, hang up, set a board back, switch the lamp, wind the music box, leave | F |
| Strike with a hammer or the axe, push with empty hands, toss anything else | Left button |
| Tidy up | R |

A nailed board takes two blows. The first leaves it hanging from its top nail, so the maker can also shoulder through it. The visit ends at the green door.

## The recorded visit

One recorded visit plays everything in 48 seconds.

| Ticks | What to look for |
| --- | --- |
| 1–110 | The closed room. Sunlight shows only between the boards |
| 230 | The music box starts. It plays until 2150 |
| 380–700 | The lamp swings. Shadows of the tools and the light on the far walls move with it |
| 700–865 | The plane moves along the bench, and the hammer leaves its peg |
| 983–1385 | Four boards fall, two blows each |
| 1590 | The open room. The sun on the floor lights the ceiling and the walls |
| 1800–1985 | The yard, then the room from outside |
| 2065–2230 | One board goes back by hand |
| 2440–2485 | R brings everything home |
| 2620 | The same light and the same echo as at the start |

## How it works

**Light.** [Live light](../../docs/live-light.md) fills the room with 252 probes, 82 cm apart. They trace whatever the scene draws, so no code tells them about the wall. The lamp is a [point light](../../docs/local-lights.md) inside its enamel shade, and the shade itself cuts the light off at the rim. When the lamp tilts, that edge sweeps over the walls. Eyes adapt to the open wall and to daylight over about a second.

**Bodies.** A [rigid world](../../docs/physics.md) holds the lamp on a rope, the boards, eleven tools and pieces of furniture, and the maker's own body, which pushes the stool aside. Things in the hands are steered by velocity, so they still collide. A struck board becomes a dynamic body on a hinge, and the second blow removes the hinge. [Exact.cs](Exact.cs) avoids library sines, so the browser and the desktop agree to the last bit.

**Sound.** The room and the opening are a [room and a portal](../../docs/audio.md). The portal opens by as much as the boards leave free, which lets the birds in and the music box out. An open wall also reflects nothing, so the game takes up to 62% of the echo away with it.

**Setting things right.** On the way home a body leaves the simulation, glides for three quarters of a second and joins it again in its exact place. A board waits if somebody stands in the opening.

## Files

- [Room.cs](Room.cs) holds the measurements in meters and the fixed colliders. [Things.cs](Things.cs) lists everything that moves.
- [Game.cs](Game.cs) holds the rules, the hands and the state. [Sounds.cs](Sounds.cs) places and synthesizes the sounds.
- [Interior.cs](Interior.cs) and [Yard.cs](Yard.cs) build the scenery with [Carpenter.cs](Carpenter.cs). [Pictures.cs](Pictures.cs) draws the plan and the leaves.
- [View.cs](View.cs) lights and draws the scene. [Route.cs](Route.cs) is the recorded input.

## Known limits

- Frame times on a real Mac or Windows machine are not measured yet.
- The lamp casts six shadow views, and all six are drawn again on every tick that it swings.
- Things in the hands can push through a corner for a moment when the maker turns quickly.
