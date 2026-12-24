# Hush

![A gaunt creature with white, blind eyes spreads its arms between the sofas of a red drawing room at night.](../../docs/hush.jpg)

A first-person stealth game of about ten minutes. The front door of an old house falls shut behind you. It has three locks, and the three keys lie somewhere in the dark. Something else lives in the house. It is blind, but it feels light on your skin and hears every step.

| Keyboard and mouse | Action |
| --- | --- |
| W A S D, mouse | Walk and look |
| Shift | Run |
| C | Crouch. A crouching step is next to silent |
| Q and E | Lean around a corner |
| F | Open, take, hide, put out or light a lamp, turn a lock |
| R | Bolt a door |
| Left button | Throw what you hold |

From the repository root, play in a native window. The build packs the 42 surface pictures first and compresses them, which takes about a minute.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run samples/Hush/Art/forge.cs -- samples/Hush/Art
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll prepare --project samples/Hush
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Hush
```

## The rules

- **Light.** The eye at the bottom of the picture opens as you step into light, and what it shows is what the thing feels. Put lamps out, or break them from afar. Lightning lights every room with a window.
- **Sound.** The arcs beside the eye show how far you were heard. Running carries ten meters, walking four, and carpets swallow half. Sound goes around corners through open doors, and a closed door dampens it. Thunder covers almost everything, a few seconds after the flash.
- **Things.** A vase breaks where it lands and calls the hunter there. Thrown at the hunter, it makes it stagger. Held in the hand, it takes the first blow for you.
- **Doors.** A closed door blocks its sight, and a bolted one holds for three blows. After that the door is gone.
- **Wardrobes.** The hunter does not search one, unless it saw you go in.
- **Its hands.** The first time you tear loose and bleed. If it gets you again before you recover, you wake up on the doormat. Found keys stay found.
- **The chandelier.** Somebody could untie it from the gallery.

Where the keys lie depends on the moment you go inside.

## Inspect the run

[Pilot.cs](Pilot.cs) plays with a player's buttons: it creeps, waits in the dark, puts out lamps, throws, hides and runs. The recorded run is one of its games.

```sh
dotnet run -c Release samples/Hush/Art/rules.cs
dotnet run -c Release samples/Hush/Art/pilot.cs -- all 16
dotnet run -c Release samples/Hush/Art/looks.cs
dotnet run tests/hush-smoke.cs
```

`rules.cs` sets up one situation after the other and checks what the rules above promise. `pilot.cs` lets sixteen different games run at once and prints how each went. `looks.cs` fails when play needs a shader that was not built behind the loading bar. `look.cs` takes pictures from any place in the house.

## Showcase

This game covers [SHOW-04](https://github.com/TorstenDittmann/mantis/issues/314) in place of The Workshop. Its [test](../../tests/hush-smoke.cs) checks that a room gets dark when its lamp goes out, 17 rules of the hunt, and that a browser replays the night to the last bit. Times on real hardware are open.

## How it works

- [House.cs](House.cs) has the plan: walls, holes, rooms and stairs. [Mansion.cs](Mansion.cs) builds wallpaper, panelling, cornices, floors, curtains and the garden from it, and [Furnishing.cs](Furnishing.cs) places 74 models. [ASSETS.md](ASSETS.md) names their sources.
- [Hunter.cs](Hunter.cs) decides. It senses light with the same lamps, walls and doors that the picture has, and hears along the [paths of the audio environment](../../docs/audio.md). It walks on a [navigation mesh](../../docs/navigation.md), and in a room it can climb to the ceiling and wait there.
- `Creature/` moves its body. Four hands and feet find their own holds on floors, walls and ceilings, and the head turns to what it hears.
- [View.cs](View.cs) draws. [Live light](../../docs/live-light.md) carries lamps and lightning around corners, so a room gets dark when you put its lamp out. Only rooms behind an open door are drawn.
- [Sounds.cs](Sounds.cs) mixes three layers of music by how close it is to finding you, and places every sound in its room.
- Things that break or fall are [rigid bodies](../../docs/physics.md). [Exact.cs](Exact.cs) avoids library sines, so the browser and the desktop agree to the last bit.
