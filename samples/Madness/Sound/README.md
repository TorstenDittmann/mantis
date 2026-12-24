# The sound of Madness

`Art/sound/forge.cs` cuts every sound out of real CC0 recordings. `Sound/` decides when they play.

## Play a sound

Say a cue, and it is heard: `world.Say("crack", at, direction, strength, who, what)`. [Sounds.cs](Sounds.cs) is the list of cues with their recordings. The most exact entry counts, so `shot:revolver` comes before `shot`. For something new, say a new cue and add a line there, or ask the Sound thread for a recording. `MAD_SOUND=log` lists every cue that has no sound yet.

- **Rooms.** `Level.Zones` give a place its echo: `open`, `tent`, `cabin`, `cave`, `hall`, `vault`, `tunnel`, `tower`, `alley`. The echo also keeps out the wind, and `Shelter` can say more. What stands between the ear and a sound is found by rays, so nothing has to be set up.
- **Wind** follows `World.Air`: speed, gusts, `Drift`, `Snow` and `Deep`.
- **Silence.** `world.Say("hush", at, strength: 6)` takes the breath of the place away for six seconds: wind, drips, far ice. Use it before something happens.
- **Lines** play when a recording `say_<id>` exists, and a line is as long as its recording.
- **What begins with a line.** `says:c07.piping` plays when that line begins, so a sound can answer the talk without a cue from the chapter.
- **What lasts** (`pipe`, `gust` with who `pass`, `scrape`) is said again every few ticks. It is a loop that follows the strength, and it stops when nobody says it any more.
- **The chase.** `grip` of a shoggoth is its pulse: a thud through the rock from far away, a wet hand close by. Its music has no drum, so nothing else beats the time.

## Hear it without a window

```sh
dotnet run samples/Madness/Art/listen.cs -- /tmp/storm.wav night:storm 60          # what a player hears, faster than it plays
dotnet run samples/Madness/Art/listen.cs -- /tmp/talk.wav cave 60 --only dialogue  # one group alone
```

## Make the sounds

```sh
dotnet run -c Release --file samples/Madness/Art/sound/forge.cs -- TAPES            # everything
dotnet run -c Release --file samples/Madness/Art/sound/forge.cs -- TAPES step_ shot_ # only what begins with these names
```

`TAPES` is a folder with the recordings, each named after its number on Freesound. They come from [freesound-laion-640k](https://huggingface.co/datasets/benjamin-paine/freesound-laion-640k), a set that names the licence of every clip, and only clips that it marks CC0-1.0 are used. `Art/sound/sources.json` has the title, the author and the SHA-256 of each.
