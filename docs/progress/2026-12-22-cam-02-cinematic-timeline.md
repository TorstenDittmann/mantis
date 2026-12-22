**CAM-02 · Cinematic timeline**

Issue: [#310](https://github.com/TorstenDittmann/mantis/issues/310). Guide: [Cinematic timeline](../timeline.md). Sample: [Portcullis](../../samples/Portcullis).

Games can now run a cutscene from data: shots, character clips, sound, effects, curves for light and other values, and cues. `TimelinePlayer` plays it on the fixed tick, pauses, seeks and skips it, and returns to the player's own camera and animation with a blend or a cut.

- **Same game after a skip.** Cues reach the game exactly once and in order, however far a jump goes. Only cues marked `Cosmetic` are dropped.
- **No state in the data.** Tracks, shots and curves are functions of the tick, so a seek shows what uninterrupted playback shows. `CameraDirector.Show` puts a shot over the live camera, which keeps following underneath.
- **Sound starts mid-recording.** A test that listens to the mixed samples found that a voice kept playing from its old place after a skip within one line, because a running loop ignores a new `StartOffset`. A jump now starts the voice again.
- **Facial animation (ANIM-06)** will add its channels to `MotionClip`. A face clip then goes on a `TimelineTrack<MotionClip>` at the same tick as its voice, and `TimelineMotion.Lay` gets a second span for the weights. Whichever change lands second adds that and a test that seeks into a spoken line.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~TimelineTests
dotnet run tests/portcullis-smoke.cs
```

The smoke test watches 660 ticks, skips at 60 moments and seeks the game to 6 ticks. After control returns, the traveller, gate and braziers match on every tick and the camera stays within 0.002 units. The full unit suite passes on Linux x64. Portcullis was looked at through Vulkan on Lavapipe and played once in Chromium with SwiftShader, where the timeline's voices and all one-shots started.

Not covered: a real GPU, Safari and Firefox, and a file format or editor for timelines. The Bridge Wakes keeps its own film code. Sound runs ahead of the picture on a machine that cannot keep 60 ticks per second, until the next jump or pause.
