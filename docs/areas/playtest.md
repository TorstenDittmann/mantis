# Playtest

**Guide:** [Find faults with a playtest](../playtest.md).

**Read first:** [Headless part](../../src/Mantis.Headless/PlaytestCommand.cs), [pictures](../../src/Mantis.Native/PlaytestPictures.cs), [browser](../../src/Mantis.Cli/Playtest) and the measures in `src/Mantis.Game/Playtest*.cs`. After changing a threshold, run it on a few healthy samples, because a false alarm costs more trust than a missed fault.

**Checks:** Run `PlaytestTests`, `ScenePickerTests` and `AgentTests`, then `dotnet run tests/playtest-smoke.cs` with Chromium.
