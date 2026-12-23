# The sound of Oathbreaker

Nothing here was recorded. `Art/sound/foundry.cs` computes every sound and every instrument and writes them as Ogg files. `Sound/` decides when they play.

## Making it

```sh
cd samples/Oathbreaker/Art/sound
dotnet run -c Release foundry.cs              # everything, a few minutes
dotnet run -c Release foundry.cs -- parry bed_ # only what begins with these names
```

| File | Makes |
| --- | --- |
| `Dsp.cs` | Noise, filters, struck bodies, a hall, loudness after ITU-R BS.1770, the Ogg files |
| `Steel.cs`, `Ground.cs` | Blades, shields, mail, plate, flesh, boots on snow, stone, wood and water |
| `Air.cs` | Wind, rooms, river, fire, bell, gate, doors, falling pillars, small things in hands |
| `Voices.cs` | A throat with five resonances: breath, whispers, hisses, ravens and wolves |
| `Lines.cs`, `voices/` | What is said, and every grunt, moan and roar. The recordings in `voices` are the one thing here that is not arithmetic, and `Lines.cs` puts them in their place |
| `Orchestra.cs`, `Score.cs` | Bowed strings, choir, cimbalom, organ, brass, drums and bells, and the music written as text |

The voices come from [VoxCPM2](https://huggingface.co/openbmb/VoxCPM2), an open speech model under the Apache 2.0 licence. `voices/cast.json` describes each
voice in words and gives every line its direction, so no voice is a copy of anybody's, and `voices/record.py` records them. A new line in the script needs an
entry there under the same id and a recording next to it. Without them it stays silent and only the subtitle shows. What is cried in a fight lies in
`voices/cries`, named after the sound and a number. Put another file next to them and it plays too.

A line on screen lasts as long as its recording, but the scenes in `Story/Cutscenes.cs` and their music in `Score.cs` are cut by hand. Run
`OATH_SOUND=log` to see when each line starts and how long it is.

## Playing it

`Soundscape` turns cues into sounds. Call `world.Say("clash", at, direction, strength, who, by)` and it is heard. The list of names is at the top of the class. A family such as `clash_0` to `clash_8` never plays the same take twice in a row.

The air of a blade is loudest where it lands. `Soundscape.Coil` reads the ticks of the cut from the move and starts the rush of air that much earlier, so a new move needs no timing for its sound. A hard blow is made in `Soundscape.Slam`: a dry `crack` in the first instant, a deep `thud`, `dent` when it meets plate, a second crunch when both bodies come free of it, and `boom` from the walls for the heaviest. All of it grows with the strength of the cue. While the bodies hang on the blade, wind and music step back.

`Music` picks the piece and keeps it in time. Layers of a piece start together and loop together, and change only where a bar begins.

| Piece | Where | Layers |
| --- | --- | --- |
| `title`, `dawn` | Title, credits | 1 |
| `pass`, `walls`, `crypt` | The way, calm | The second comes with the fight |
| `elegy`, `chapel` | After Ilie, in the chapel | 1 |
| `duel` | Ilie, Matei, Toma, from the first blow | The third comes when one of the two is close to death |
| `courteous`, `house`, `burning` | Radu: he plays, he breaks his house, he burns | The third comes near the end of the phase |
| `scene_*` | One recording for each cutscene, timed to its shots | |

One theme carries all of it: *fidem servabo usque ad mortem*, sung on D E F A G. It never comes to rest before the ending. Parries in a row play its first five notes.

`Ambience` holds wind, rooms and fires, and lets those who wait breathe. `Rooms` gives every place its echo and muffles what is behind a wall.

## Checking it

```sh
OATH_SOUND=audition mantis sequence --project samples/Oathbreaker --out /tmp/a --until 2400 --stride 2400 --audio /tmp/a.wav  # every blow, one after another
OATH_SOUND=log OATH_RUN=down mantis sequence --project samples/Oathbreaker --out /tmp/b --until 36000 --stride 36000 --audio /tmp/b.wav  # a whole run, and what the music did
```

Ten minutes of play measure about -22 LUFS. The rest is room for hard blows: raise the mix, and the limiter takes it from them. Quiet places lie near -32 and duels near -20.
