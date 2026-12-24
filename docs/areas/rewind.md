# Rewind, instant replays, ghosts and photo mode

**Guide:** [Rewind, instant replays, ghosts and photo mode](../rewind.md).

**Read first:** [Orders](../../src/Mantis.Game/TimeControl.cs), [session](../../src/Mantis.Game/Rewind.cs), [sound](../../src/Mantis.Game/RewindAudio.cs), [ghosts](../../src/Mantis.Core/Ghost.cs) and [free camera](../../src/Mantis.Rendering/FreeCamera.cs). Both hosts call `Blend`, `Finished`, `Played` and `AudioPlayer.Advance(session)`.

**Checks:** Run `RewindTests`, `CheckpointTests`, `HotReloadTests` and `dotnet run tests/rewind-web-smoke.cs`.
