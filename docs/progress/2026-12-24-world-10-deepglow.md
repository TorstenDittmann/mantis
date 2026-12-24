**WORLD-10, a mining game in a glowing cave, December 24, 2026.**

The demo half of [WORLD-10](https://github.com/TorstenDittmann/mantis/issues/554). [Deepglow](../../samples/Deepglow) sends a player down a lift to dig, climb and blast three hearts out of a cave.

- One `Sculpture` holds the whole cave. The recorded run digs, throws four sticks of dynamite and ends after 12,271 ticks, and Chromium WebAssembly repeats its states, digests included.
- A chunk now asks for the parts of a shape near each of its eighths. Its samples are the same as before, and this cave loads 40% faster.
- `GameProfile.SaveInBackground` stopped every web export of a game that used it, because the trimmer refused its serializer. It no longer does.
- Pictures used a software Vulkan driver. Sounds were chosen by their waveforms. Nobody has judged the feel, the mix or the frame rate on real hardware yet.

```sh
dotnet run tests/examples-smoke.cs -- Deepglow
dotnet run tests/deepglow-smoke.cs
```
