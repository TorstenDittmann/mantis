# Crash reports

[Ship desktop builds](shipping.md) · [Own the main loop](game-loop.md) · [Sound](audio.md) · [Inspect and share replays](replay.md)

When a desktop game crashes, it writes one JSON file on the player's computer. The file holds what you need to understand the crash, and for a game on the generated host it can play the crash again. Nothing is sent anywhere. The game can show a message on its next start, and the player decides whether to pass the file on.

## Where the file is

| System | Folder |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Mantis\Crashes\<game>` |
| macOS | `~/Library/Application Support/Mantis/Crashes/<game>` |
| Linux | `~/.local/share/Mantis/Crashes/<game>`, or below `XDG_DATA_HOME` |

`<game>` is the title in lowercase with dashes, such as `lantern-run`. A crash inside the game's constructor happens before the title is known and uses `Product` from the project file instead. The path is also printed on standard error. Each game keeps its ten newest reports.

`mantis play` and exports write reports. Captures, benchmarks, tests and headless runs do not. A mistake on the command line is not a crash.

## What it holds

| Field | Content |
| --- | --- |
| `error`, `thread` | The exception with inner exceptions, its stack and the thread that threw |
| `game`, `mantis`, `assets` | Versions. `game.version` is `Version` from the project file. `game.build` identifies the exact assemblies. `assets.version` is a hash over the contents of the [asset packs](assets.md#ship-assets-in-packs). Embedded assets are part of the build. |
| `system`, `graphics` | Operating system, architecture, processors, memory, graphics device and driver |
| `tick`, `frames` | The tick, and the last 60 frames, oldest first, with [where each one's time went](frame-traces.md#read-the-result) |
| `log` | The last 100 lines the game wrote to the console |
| `details` | Whatever the game adds, see [below](#games-that-own-their-loop) |
| `replay` | The seed and every input, for [playing the crash again](#play-a-crash-again) |

User folders are replaced with `~` in every text, and typed letters and digits in the inputs become `x`. The report has no user name, computer name or address of its own. It cannot know what your game prints, so keep personal data out of the console and out of `details`.

## Tell the player on the next start

Add `ICrashReportGame` to the `ProjectGame` class. The host calls it once after a crash, before the first reset:

```csharp
public sealed class ProjectGame : CommandGame, ICrashReportGame
{
    private CrashReport? _crash;
    public void PreviousCrash(CrashReport report) => _crash = report;

    // In Draw: "Lantern Run closed unexpectedly. The report is at {_crash.Path}."
}
```

Use it for drawing only. Replays and headless runs never call it, so a simulation that reads it would not replay. A report counts as seen before the game hears about it, so a game that crashes while showing the message starts normally the next time.

## Play a crash again

```sh
mantis run --project . --replay crash-20261222-184512-031-4242.json
```

The run uses the report's seed and inputs. If the simulation throws again, the result has `reproduced: true` with the tick and the stack, and the exit code is 1. Run it under a debugger, or fix the bug and run it again.

A crash in drawing, sound or a worker thread does not happen in a headless run, which then ends with `reproduced: false`. Save the run and play it in a window instead:

```sh
mantis run --project . --replay crash-20261222-184512-031-4242.json --save crash.trace.json
mantis play --project . --from crash.trace.json
```

Use the version of the game that crashed. Another build prints a warning. The report holds the whole run for up to 36,000 ticks with input, which is ten minutes of constant input. A longer run keeps only its last 600 to 1,200 such ticks, has `complete: false` and cannot be played from the start. A game that reads a [saved profile](saves.md) starts without it here, so it can differ too.

## Games that own their loop

[`LoopHost`](game-loop.md) writes the same report from its constructor until it is disposed, except offscreen. It does not know the game's simulation, so add what matters:

```csharp
using var host = new LoopHost(options);
if (host.Crashes is { } crashes)
{
    if (crashes.TakePrevious() is { } crash) menu.ShowCrash(crash.Path);
    crashes.Details = () => new JsonObject { ["map"] = sim.Map, ["seed"] = sim.Seed, ["commands"] = recorder.Recent() };
}
```

`Details` runs on the thread that crashed while others may still run. Read simple values and take no locks. If it throws, the report says so and is written anyway. `crashes.Log(text)` adds a line without printing it.

An exception that nothing catches is reported by itself, on any thread. If the game catches everything around its loop, call `crashes.Report(exception)` there, before the host is disposed. Set `LoopOptions.CrashReports` to false to turn reports off, or `CrashFolder` to choose the folder.

## Sound errors do not end the game

An exception on the audio thread used to close the game. The mixer now catches it and silences only what failed:

| What failed | What happens |
| --- | --- |
| A voice | It stops |
| An effect | The bus plays on without it, until the game puts a new effect object in its place |
| A recording to a WAV file, such as on a full disk | The recording stops |

Each error prints a line and writes a file that starts with `audio-` and has `fatal: false`, at most three a run. These files do not count as a crash on the next start. `Faults` on `NativeAudio`, `LoopAudio` and `SoundMixer` counts them. The browser host survives the same errors and logs them to the page's console.

## Limits

A report needs .NET to still be running. A crash inside a graphics driver or another native library, a lost graphics device, a stack overflow, a kill by the system or a power cut leaves none. An exception in a task that nobody awaits does not end a .NET program, so it is only added to the log. Web exports write no reports.

The stack always names the `OnTick` or `OnCommand` that crashed. .NET can merge other small methods into their callers once a game has run for a while, so a short helper, or a very short `Draw`, may be missing from it. Put `[MethodImpl(MethodImplOptions.NoInlining)]` on a method that you always want to see.

## Verification

`dotnet run tests/crash-smoke.cs` crashes a real window in a tick, in `Draw`, on a worker thread and in an audio effect, and repeats two of them in a trimmed export. It checks each report, the message on the next start and the replay. It needs Xvfb and a Vulkan driver. The [unit tests](../tests/Mantis.Tests/CrashReportTests.cs) run on every system.
