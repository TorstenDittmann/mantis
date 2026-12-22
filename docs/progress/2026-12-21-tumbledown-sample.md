**Tumbledown: eight demolition puzzles on rigid bodies.** [`PHYS-01`](https://github.com/TorstenDittmann/mantis/issues/301)

[Tumbledown](../../samples/Tumbledown) is a cannon, eight small levels and one rule: drop what flies a red banner and spare what flies a blue one. It exercises the parts of `RigidWorld` a game needs together: contacts, joints, body removal, sleep, and saved states for an instant retry. The engine is unchanged. The [published build](https://cool-fish-049a.yeet.page/index.html) plays in a WebGPU browser.

The first version was a single viaduct and was won in two shots. It gave no reason to play again, so the viaduct is now the last of the eight levels.

## Evidence

- `dotnet run tests/examples-smoke.cs` checks the gold run through all eight levels (6,021 ticks), running out of shots, a fallen blue banner, a cancelled tap, a retry, the level choice and a clean geometry audit at tick 60. It also repeats the gold run without hardware intrinsics, and every tick must match. Audits at the start of the other seven levels were clean too.
- The remaining numbers come from a scratch program and are not in the suite.
- Every untouched level kept the same world digest for 3,600 ticks with every body asleep. A retry has the same digest as a fresh start.
- A gold shot still earned gold half a degree off in 80 to 100% of tries, depending on the level. The two shots of the finale, tried from many positions, won 44 of 48 times.
- Random angle, power, position and ammunition won 0 to 7% of games. A program that aims at random loose pieces does better, from 5% in Powder Trail to 69% in The Stacks, so the early levels forgive a player who only shoots at what is visible.
- A tick took 0.06 to 0.97 ms on average, depending on the level, on a shared Linux container. The slowest tick took 15 ms, in the finale.
- The web export matched the CPU trace in Chromium with software WebGPU, including the world digest. Mouse, keyboard, retry, level choice and medals after a reload worked there without console errors.

Whether the levels are fun, frame rate on a physical GPU, audible output and gamepads are unmeasured.

## Engine findings

- `mantis audit` reports `invalidTransform` for every rounded `Hud.Panel` without a border. Panels pack their layout into the instance matrix, which is singular when the border color is zero. The audit already exempts particle data for the same reason. Tumbledown gives its panels a border, so it does not trip on this.
- `mantis audit` reports `invalidNormal` and `degenerateTriangle` while impact ribbons are visible, in The Crossing at tick 790 as well as here.
- `Vector3.Lerp` and `Vector3.Transform` use fused multiply-add where the processor has it, and WebAssembly has none. One `Lerp` in a level's ropes gave the browser another world from tick 2,057 on. `RigidMath` avoids this inside the engine, but [the physics guide](../physics.md) does not warn games. `DOTNET_EnableHWIntrinsic=0` reproduces the difference on a desktop in seconds, without a web export.
- `mantis run --save` accepts a state whose top-level values are not objects, but `mantis compare` and the browser refuse that recording with "Invalid recording at tick 0".
- A session stops ticking when `IsComplete` is true. A game that lets players return to earlier levels must therefore not complete while a player is present, so Tumbledown completes only without a profile.

Next: play it on real hardware and adjust the levels, then fix the two audit reports and add the rounding advice to the physics guide.
