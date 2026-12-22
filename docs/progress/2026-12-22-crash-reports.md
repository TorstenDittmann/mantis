**Crash reports and sound errors that do not end the game.** Requested for a game built on Mantis. No roadmap issue covers it.

A desktop game that crashed left a stack trace on standard error, which a player never sees. It now writes one JSON file with the error, thread, versions, system, graphics device, recent frame times and console output, for a crash on any thread. On the generated host the file also holds the seed and inputs, and `mantis run --replay REPORT.json` plays the crash again. `ICrashReportGame` and `LoopHost.Crashes` tell the next start about it. The [guide](../crash-reports.md) has the format, the privacy rules and the limits. The code is in [CrashReporter.cs](../../src/Mantis.Native/CrashReporter.cs).

[SoundMixer](../../src/Mantis.Game/SoundMixer.cs) now catches every exception on the audio thread. It stops the voice, bypasses the effect or ends the recording that failed and leaves the rest of the mix alone.

`Mantis.Native` now carries the engine's version. A checkout reads it from the CLI project. The package has it in a new `sdk/VERSION` file, because it ships no CLI project.

`dotnet run tests/crash-smoke.cs` crashes a windowed game in a tick, in `Draw`, on a worker thread and in an audio effect, and repeats the first and third in a trimmed export. It passes on lavapipe under Xvfb with the dummy audio driver. `CrashReportTests` covers the format, path removal, retention and the mixer. Windows and macOS run the unit tests in CI, but nobody has crashed a windowed game there yet. A crash inside a native library such as a graphics driver still leaves no report.
