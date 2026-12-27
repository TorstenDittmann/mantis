# Night Parade

[Game feel guide](../../docs/game-feel.md) · [Commands](../../docs/commands.md)

A first-person game about a yokai hunter on an island in the Japan of old monster books. It begins in a bridal litter, as bait for a giant ape: fight it, track it through a forest with your dog, work out what it is, and decide how it ends. Behind its den the island lies open, with four regions that each keep one season. What is not finished yet is grey.

```sh
dotnet run samples/NightParade/Art/recipes.cs
mantis prepare --project samples/NightParade
mantis play --project samples/NightParade
```

| Action | Keyboard and mouse | Controller |
| --- | --- | --- |
| Move, run, sneak | W A S D, Shift, C | Left stick, its click, B |
| Cut. The way you move is the way you cut. Hold for a heavy one | Left mouse | Right trigger |
| Guard. In the last moment it turns the blow away | Right mouse | Left trigger |
| Step aside | Space with a direction | A |
| Dog: find the trail, hold the beast | Q | Up |
| Look closer, pet the dog | E | Y |
| Scroll with the names. In a fight: let a picture out | R | X |
| Throw a paper charm, lay a rope | F, G | Down, left |

## Where things are

Each part has a recipe for its models, surfaces and sounds in `Art/recipes`. `Art/recipes.cs` joins them, and what `mantis prepare` makes from them stays out of Git.

Each folder is one part of the game with a namespace of its own: `Core` the frame, `Blade` your body and the fight, `Hounds` the dog and the trail, `Great` the large yokai, `Island` the land, `Skies` light and weather, `Homes` buildings, `Folk` people, `Tale` words and menus, `Sounds` everything one hears.

- `Ground` answers where one can stand. `Isle` has the shape of the land, the roads and every named place.
- A place gets its solids and its things to use from a `Plan`, a fight gets a `Foe`, a contract is a `Hunt` with steps, and a person is a `Soul`. What the world remembers are its `Facts`.
- `Show` is the studio: `NIGHT_STAGE="place:momiji@18.5" mantis capture --project samples/NightParade --tick 90` takes a picture of a place at an hour.

## How it works

- **One set of numbers.** The capsules in the picture are the ones that the blade cuts and that hit you. `Great/Ape.cs` moves the hands along the path of a `Blow`, and `Blade/Hunter.cs` sweeps the blade between two ticks through the same capsules. A blow follows you until the last quarter of its windup and then goes where it goes, so a step aside works because the fist misses.
- **Wounds stay.** What a part has suffered slows the blows of an arm and ends the leaps of a leg, for the whole hunt. Where you stab from the litter is the first choice.
- **Three beasts that look alike.** `Nature.cs` holds what each one is, the signs only it leaves, what it does differently in a fight and what it wants. The first three hunts bring all three.
- **An opening is worth a few cuts.** After a parry, a fall or a charm the ape takes a set amount and then tears loose, so nothing holds it down for good.
- **A dog beside the marks.** `Trail.cs` tells it the next sign, and the goal (`Tale/Goals.cs`: a line, a mark in the world and on the map) goes where it goes. Whoever turns the marks off in the settings has only the dog.
- **The same everywhere.** Ticks use only plain arithmetic from `Exact.cs`, so a recording repeats on every machine.

## Let it play itself

`Pilot.cs` plays with the same buttons as a person. Its skill is how often it answers a blow in time.

```sh
dotnet run -c Release samples/NightParade/Art/rounds.cs -- 3 .8     # one hunt, told event by event
dotnet run -c Release samples/NightParade/Art/rounds.cs -- all 24   # many hunts of different skill, one line each
dotnet run -c Release samples/NightParade/Art/rounds.cs -- roads    # walks every road of the island
```

Where the sounds come from is in [ASSETS.md](ASSETS.md).
