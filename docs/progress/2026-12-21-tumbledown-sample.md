**Tumbledown: a demolition game on rigid bodies.** [`PHYS-01`](https://github.com/TorstenDittmann/mantis/issues/301)

[Tumbledown](../../samples/Tumbledown) is the first sample to use `RigidWorld`. The [rigid body handoff](2026-12-21-rigid-bodies.md) left renderer and game integration to later work, and this covers that part. A cannon with five shots has to bring down a viaduct of loose wedges and blocks without toppling a chapel tower. The engine is unchanged. The [published build](https://brilliant-moon-60ec.yeet.page/index.html) plays in a WebGPU browser.

## Evidence

- `dotnet run tests/examples-smoke.cs` checks the gold run (1,307 ticks), both ways of losing, a cancelled tap and a clean geometry audit at tick 60.
- The untouched viaduct stood for 3,600 ticks with no stone down. Every stone was asleep after tick 65. Measured with a scratch program, not in the suite.
- `mantis benchmark --project samples/Tumbledown --headless` took a median of 1,556 ms for the 1,307-tick run, 1.2 ms a tick, on a shared Linux container.
- The web export matched the CPU trace in Chromium with software WebGPU, including the world digest during the collapse. Mouse, keyboard and restart worked there without console errors.

Frame rate on a physical GPU, audible output and gamepads are unmeasured.

## Engine findings

- `mantis audit` reports `invalidTransform` for every rounded `Hud.Panel` without a border. Panels pack their layout into the instance matrix, which is singular when the border color is zero. The audit already exempts particle data for the same reason. Tumbledown gives its panels a border, so it does not trip on this.
- `mantis audit` reports `invalidNormal` and `degenerateTriangle` while impact ribbons are visible, in The Crossing at tick 790 as well as here.
- `RigidWorld` has no contact events, so [Blast.cs](../../samples/Tumbledown/Blast.cs) infers impacts from velocity changes. It has no way to remove a body, so spent powder moves to a shelf far below the scene. It cannot rewind, so a backward seek simulates from the start.

Next: decide whether contact events and body removal belong in PHYS-01, then fix the two audit reports.
