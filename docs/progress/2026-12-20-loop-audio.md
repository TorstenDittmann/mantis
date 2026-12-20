**PLAY-12 follow-up · Sound and rumble for game-owned hosts ([#166](https://github.com/TorstenDittmann/mantis/issues/166)).** A game that owns its loop now gets the same sound as a `Game` without implementing it.

- `LoopAudio` in [Mantis.Native](../../src/Mantis.Native/LoopAudio.cs), exposed as `LoopHost.Audio`: set `Listener`, `Play(SpatialSound)`, fill `Loops`, then `EndTick()`. It drives the shared `AudioPlayer`, so priorities, stealing, streaming, buses, effects, filtering, occlusion and Doppler match the generated hosts. `NativeAudio` owns the device, its callback and the lock.
- `AudioPlayer.Advance(mixer, listener, sounds, loops)` is the tick step without a `Game`. `Advance(game)` now calls the same code.
- `Hold`, `Muted`/`ToggleMute`, `Stop`, `Record`, `Rumble` (also `LoopHost.Rumble`, on the pad that sent the latest pad event) and `Report`, which is part of `LoopHost.Report()`.
- Headless audio (`new LoopAudio(options, headless: true)`, and offscreen hosts) opens no device and decodes nothing. It follows voices by clip headers and the tick clock.
- `LoopOptions` reads `--mute`, `--record-audio FILE.wav` and `--audio-trace FILE.json`. A trace hashes every voice command and answers from the tick clock, so headless and windowed runs of the same input compare exactly.
- [Picket](../../samples/Picket/Sound.cs) plays recorded shots, hits, reloads, landings, footsteps and a wind bed with a reverb bus and rumble, holds loops while paused and mutes on F9.

Verification: [LoopAudioTests](../../tests/Mantis.Tests/LoopAudioTests.cs) check that the game-free step issues the same commands as `Advance(game)`, that headless audio decodes nothing, and the hold, mute, stop, rumble and option behaviour. [picket-smoke](../../tests/picket-smoke.cs) runs one event script headless and in an Xvfb window through the `dummy` audio driver and requires the same voice command hash, no decoding headless, a device and a non-silent WAV in the window, and loop restarts after pause and unmute.

Untested: speakers on a real device and physical rumble motors from a game-owned host. Focus loss keeps sound playing, as in the generated desktop host.
