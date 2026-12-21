# Picket

A sentry walks a fenced yard and shoots pop-up targets. Picket owns its main loop: its [simulation](Sim.cs) knows nothing about Mantis and steps its own [binary command](Sim.cs). The [controls](Controls.cs) define 35 remappable actions, including weapon slots, zeroing steps and emotes carried as payloads. [Program.cs](Program.cs) feeds raw platform events from a `LoopHost` into an `ActionInput`, samples it once per tick and draws the yard at display rate with interpolation. [Sound.cs](Sound.cs) plays shots, hits, reloads, landings, footsteps and a wind bed through `LoopAudio`, with a reverb bus and rumble, and holds the loops while paused. See [Own the main loop](../../docs/game-loop.md).

```sh
dotnet build samples/Picket -c Release
dotnet samples/Picket/bin/Release/net11.0/Picket.dll play
dotnet samples/Picket/bin/Release/net11.0/Picket.dll play --profile --frames 600
dotnet samples/Picket/bin/Release/net11.0/Picket.dll play --bindings picket-bindings.json --bind KeyW=KeyI
dotnet samples/Picket/bin/Release/net11.0/Picket.dll headless --frames 120 --script events.json --audio-trace audio.json
```

A hit throws sparks and painted splinters from the target. [View.cs](View.cs) records each hit with its tick in an [`ImpactEffects`](../../docs/impacts.md), which draws the pieces at any time between two ticks.

WASD moves, the mouse looks, the left button fires, R reloads, 1 to 5 choose a weapon, the wheel cycles it, Page Up and Page Down change the zeroing, Escape pauses and F9 mutes. A gamepad works too. The program prints a JSON report with the state, a hash of every command and, in `play`, the loop host's report. [picket-smoke](../../tests/picket-smoke.cs) runs the same events headless and in a window and compares them.

The ground is an unlit [surface function](Art/turf.glsl) that draws mown lanes from the project global `mow`. [Art/prepare.json](Art/prepare.json) declares it with the sounds, and `mantis prepare` compiles it into `Assets/` as for a `Game` project. Edit it live with the CLI, which runs `Picket play --reload SIGNAL` and prepares each change:

```sh
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll prepare --project samples/Picket
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll check --project samples/Picket
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --watch --project samples/Picket
```

The sounds in [Art/Sounds](Art/Sounds) were synthesised from filtered noise and sine tones for this sample and are covered by the repository's license.
