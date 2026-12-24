**PLAY-16 · Switchback, a stunt race with rewind**

Issue: [#552](https://github.com/TorstenDittmann/mantis/issues/552). Guide: [Rewind](../rewind.md). The engine half is in the [first handoff](2026-12-24-play-16-rewind.md).

- [Switchback](../../samples/Switchback) is a race over two jumps, a banked spiral and a loop. The player can go back eight seconds, replay the last seven at half speed from trackside cameras, stop the world for a picture and race the best run so far.
- The recorded drive ends with the same digest of every body on .NET and in WebAssembly. Going back 50 ticks in the browser and driving on gives the digest of the drive without a rewind.
- `float.Lerp` in the track code gave other last bits in WebAssembly than on x64, where it uses a fused multiply. The simulation now writes `a + (b - a) * t`.

```sh
mantis run --project samples/Switchback --verify --expect-complete
dotnet run tests/examples-smoke.cs
```

Not tried on a hardware GPU, on macOS or Windows, with a gamepad or with an audio device.
