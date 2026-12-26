# Shake, hit stop, slow motion, easing, random numbers and noise

**Guide:** [Shake, hit stop, slow motion, easing, random numbers and noise](../game-feel.md).

**Read first:** [Clock](../../src/Mantis.Core/GameClock.cs), [timers](../../src/Mantis.Core/TickTimer.cs), [random numbers](../../src/Mantis.Core/SeededRandom.cs), [noise](../../src/Mantis.Core/SeededNoise.cs) and [shake](../../src/Mantis.Rendering/CameraShake.cs). Use plain arithmetic only: `MathF.Sin`, `Pow` and `Lerp` may round differently in a browser.

**Checks:** Run `GameFeelTests`, `TimelineTests` and `dotnet run tests/game-feel-web-smoke.cs`.
