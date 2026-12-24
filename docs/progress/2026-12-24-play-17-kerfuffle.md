**PLAY-17: Kerfuffle, a kart race for four players at one screen**

[Issue 555](https://github.com/TorstenDittmann/mantis/issues/555) · [Guide](../split-screen.md) · [Engine handoff](2026-12-24-play-17-split-screen.md)

[Kerfuffle](../../samples/Kerfuffle) races four karts through a vegetable garden for three laps. The game drives the karts that nobody sits in, so a friend can join or leave in the middle of a lap. The karts are ordinary `Vehicle`s. Every model, sound and surface is made in code, and only the font is a file.

- The recording holds four players for 6,241 ticks. The third and the fourth join late, and the second loses their controller for two seconds.
- `dotnet run tests/kerfuffle-smoke.cs` replays it, also from a checkpoint in the middle, and checks that only the unplugged kart loses speed. With `-- --shaders` it checks that every shader is ready before the start. With `-- --web` it compares the digest of every body in every tick with WebAssembly.
- `dotnet run tools/kerfuffle_race.cs` records the race again after a change of the track, the karts or the physics. Four seats follow the game's own driver, and only their controls go into the file.
- Plants come in squares of 64 units with a fine and a coarse mesh. One view draws about a million triangles, and four views draw them four times.

Not tried on a hardware GPU, on macOS or Windows, with real controllers or with an audio device. The frame rate of four views is not measured.
