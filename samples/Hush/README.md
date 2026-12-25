# Hush

![A gaunt creature hangs from the ceiling of a dark library and pulls up a man with a lantern.](../../docs/hush.jpg)

Men have come to rob an old house, and you are what lives there. You crawl over walls and ceilings, their lanterns burn you, and in the dark they are yours. Three visits in one night, eight men, about ten minutes.

| Keyboard and mouse | Action |
| --- | --- |
| W A S D, mouse | Crawl on any surface, and look |
| Shift | Gallop. It is loud |
| Space | Leap to the place you look at |
| Left button | Pull up the man below you, jump at the one before you, or throw what you hold |
| F | Put out a lamp, take a thing, lift or hang a body, slam a door |
| R | Speak with the voice of the last man you took |

From the repository root, play in a native window. The build packs the 42 surface pictures first and compresses them, which takes about a minute.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run samples/Hush/Art/forge.cs -- samples/Hush/Art
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll prepare --project samples/Hush
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Hush
```

## The rules

- **Light.** A lantern burns you, and the longer it stays on you the worse it gets. The eye at the bottom of the picture opens as light falls on you. Darkness heals, and so does blood.
- **From above.** Hang over a man and pull him up. He has no time to scream, and nobody next door hears it.
- **From the floor.** A jump works from behind, or when his lantern is out. A man who sees you coming holds his light in your face, and that throws you off.
- **Sound.** Claws make hardly a sound until you gallop. Sound goes around corners through open doors, and thunder covers almost everything.
- **Things.** A vase in the face breaks a lantern and stuns its owner. So does a body.
- **Fear.** You hear every heart through the walls, and it beats faster the more a man has seen. A body under the ceiling, a lamp that goes out, a scream from the next room: at some point he runs for the front door, or hides in a corner. Whoever gets away comes back with the last visit.
- **Voices.** The dead still speak. Their friends come and look, unless they have found the body.
- **Your heart.** The last visit knows what you are. A priest looks for your heart in the trophy room and wants to burn it in the drawing room.
- **The chandelier** hangs on one rope.

When the light wins, the same visit begins again, but whoever you took stays taken.

## Inspect the run

[Pilot.cs](Pilot.cs) plays with a player's buttons: it follows one man after the other, waits above doors, calls with stolen voices and flees from lanterns. The recorded run is one of its games.

```sh
dotnet run -c Release samples/Hush/Art/rules.cs
dotnet run -c Release samples/Hush/Art/pilot.cs -- all 12
dotnet run -c Release samples/Hush/Art/looks.cs
dotnet run tests/hush-smoke.cs
```

`rules.cs` sets up one situation after the other and checks what the rules above promise. `pilot.cs` lets twelve different games run at once and prints how each went. `looks.cs` fails when play needs a shader that was not built behind the loading bar. `look.cs` takes pictures from any place in the house.

## Showcase

This game covers [SHOW-04](https://github.com/TorstenDittmann/mantis/issues/314) in place of The Workshop. Its [test](../../tests/hush-smoke.cs) checks that a room gets dark when its lamp goes out, 30 rules of the hunt, and that a browser replays the night to the last bit. Times on real hardware are open.

## How it works

- [House.cs](House.cs) has the plan: walls, holes, rooms and stairs. [Mansion.cs](Mansion.cs) builds wallpaper, panelling, cornices, floors, curtains and the garden from it, and [Furnishing.cs](Furnishing.cs) places 74 models. [ASSETS.md](ASSETS.md) names their sources.
- [Shell.cs](Shell.cs) is the climbing. The whole house is one closed surface that answers how far away it is and which way is out. A ball at the shoulders keeps to it and one at the hips follows, so floors, walls, ceilings and door frames are all the same to them.
- `Men/` has the men. [Man.cs](Men/Man.cs) senses with the same lamps, walls and doors that the picture has, hears along the [paths of the audio environment](../../docs/audio.md), and walks on a [navigation mesh](../../docs/navigation.md). [Visits.cs](Men/Visits.cs) sends them in.
- [Figure.cs](Men/Figure.cs) makes eight people from one body: faces, bellies, beards, dyed clothes, coats and hats. [Cast.cs](Men/Cast.cs) moves them with 21 clips, turns their eyes and lanterns, and hands them to a [ragdoll](../../docs/physics.md) once claws have them.
- `Creature/` moves its body. Four hands and feet find their own holds on floors, walls and ceilings, reach out in a leap, and dig into whoever it takes.
- [View.cs](View.cs) draws. [Live light](../../docs/live-light.md) carries lamps, lanterns and lightning around corners, so a room gets dark when you put its lamp out. Only rooms behind an open door are drawn.
- [Sounds.cs](Sounds.cs) mixes three layers of music by how close the men are, and places every sound and every voice in its room.
- Things that break or fall are [rigid bodies](../../docs/physics.md). [Exact.cs](Exact.cs) avoids library sines, so the browser and the desktop agree to the last bit.
