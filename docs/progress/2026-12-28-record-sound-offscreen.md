**Record the sound of an offscreen run**

An offscreen host used to refuse `--record-audio`, and headless `LoopAudio.Record` threw, because headless audio mixed nothing. A game that owns its loop could film its frames but not their sound. A headless recording now runs a `SoundMixer` beside the voice model and mixes one tick of sound in each `EndTick`, so the WAV lasts exactly as long as the ticks it covers, however slowly they draw. Tick rates that do not divide 48 kHz take a sample more in some ticks and do not drift. A recording can start mid-run: voices already playing join it at their position. Commands and their hash stay the same with or without a recording, and headless runs without one still decode nothing.

Verify: `dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~LoopAudio"`. The [tests](../../tests/Mantis.Tests/LoopAudioTests.cs) cover the length at 60 and 7 ticks per second, a recording started halfway against the same half of a full one, mute and stop, and the command hash. Usage is in [Record the sound](../audio.md#record-the-sound).

Next: frames are still captured as one PNG each, which a film pipes through a folder.
