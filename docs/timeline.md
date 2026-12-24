# Cinematic timeline

[Camera rigs](cameras.md) · [Skeletal animation](animation.md) · [Audio](audio.md) · [Portcullis sample](../samples/Portcullis) · [Tests](../tests/Mantis.Tests/TimelineTests.cs)

![A traveller walks up to a gate, two braziers light, the gate rises and the player walks on](portcullis.jpg)

A timeline runs a cutscene inside a game: camera shots, character clips, sound, light, effects and events, in ticks from its start. A `TimelinePlayer` plays it on the fixed tick, pauses it, seeks, skips and gives control back. A replay plays the same cutscene, and a player who skips it ends up in the same game as one who watches.

## Play a cutscene

The data never changes, so keep it in static fields. The player is game state.

```csharp
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

static readonly Timeline Intro = new(length: 480,
    [new(150, "light", "brazier"), new(300, "clank", "gate") { Cosmetic = true }, new(360, "open", "gate")]);
static readonly TimelineShots Shots = new(
    TimelineShot.Move(0, new(0, wide), new(200, closer)),            // Cuts to a moving shot.
    TimelineShot.Still(200, gate),                                   // Cuts to a still one.
    TimelineShot.Live(420, blend: 60));                              // Moves back to the player's camera.

readonly TimelinePlayer cutscene = new();

protected override void OnReset() => cutscene.Stop();

protected override void OnCommand(PlayerCommand input)
{
    if (nearGate && !met) { met = true; cutscene.Play(Intro); }
    if ((input.Pressed & PlayerButtons.Use) != 0) cutscene.Skip();   // Does nothing outside a cutscene.

    cutscene.Advance();                                              // Once per tick, always.
    foreach (var cue in cutscene.Cues)
    {
        if (cue.Name == "open") gateOpen = true;
        Emit(new(cue.Name, cue.Target ?? ""));                       // Sound and rumble follow from events.
    }
    if (!cutscene.Playing) MovePlayer(input);

    camera.Tick(new(position));                                      // The player's camera keeps following.
    cutscene.Direct(camera, Shots);                                  // The shots go on top of it.
}
```

`Play`, `Skip` and `Seek` are requests. They take effect in the next `Advance`, so they may come from input, a menu or a cue. `Playing` is true from `Play` until the end. `Ended` is true for the one tick that reaches it.

## Cues and skipping

A cue is something that happens at a tick. The game reads `Cues` after `Advance` and acts on them in order.

| Cue | Watched | Skipped |
| --- | --- | --- |
| Default | Arrives on its tick | Arrives with the jump, in order |
| `Cosmetic = true` | Arrives on its tick | Dropped, unless the jump lands on its tick |

Put everything the game depends on in a default cue: a door that opens, an item the player gets, a character who joins. Such a cue arrives exactly once per `Play`, also after going back. Mark footsteps, sparks and other passing things as cosmetic.

A skip goes to the end. Give the timeline `skipPoints` to stop at the start of each scene instead. All skipped cues arrive on the same tick, so change the game in the cue and not by counting ticks after it. If a simulation must run between two cues, such as a falling wall, set its final state when `Jumped` is true.

`Seek(tick)` moves anywhere and `Paused` holds the timeline. To bring a game to the end of a cutscene without playing it, call `Play`, `Seek(Length)` and `Advance`.

## Shots

A `TimelineShot` runs until the next one. It cuts, or moves over from the running previous shot with `Blend` ticks. Its camera is any function of the timeline's tick, so a shot can follow a character's marks:

```csharp
new TimelineShot(200, tick => new CameraPose(eye, Marks.At(tick).Position + Vector3.UnitY * 1.6f, .7f))
```

`TimelineShot.Live` is the game's own camera. Use it last with a blend for a smooth return, or in the middle to hand the view back for a moment. Before the first shot and after the end the live camera shows too. If no live shot comes last, the end is a cut.

`Direct` needs the [`CameraDirector`](cameras.md) to `Tick` underneath in every tick, also during the cutscene. A cut, a seek and a skip each start a new `Shot`, so temporal anti-aliasing and motion blur do not smear. When a skip moves the character far, `Cut` the director instead of ticking it, or its camera swings after them.

## Characters

A `TimelineTrack<MotionClip>` holds clips with a start, a length, fades, a speed and an offset into the clip. `Lay` puts the active ones over the pose the game made, so a clip fades in from gameplay and out into it. Bones without a channel in the clip keep their own motion.

```csharp
static readonly TimelineTrack<MotionClip> Acting = new(
    new TimelineClip<MotionClip>(lookUp, Start: 160, Length: 260) { FadeIn = 24, FadeOut = 40 });

animator.Update(1 / 60f);
animator.Evaluate(bones);
cutscene.Lay(Acting, bones);                                         // Then IK, and Blend between ticks as usual.
```

Overlapping clips cross-fade when the later one fades in. Clips are listed in order of their start. Use one track per character, and a second one for gestures on top.

For a character with a [face](faces.md), pass its shape weights too. Expressions from `Act` and spoken lines from `Speak` are clips like any other. Start the line's clip and its sound on the same tick:

```csharp
static readonly TimelineTrack<MotionClip> Speech = new(
    new TimelineClip<MotionClip>(faceRig.Speak("line", cues), Start: 200, Length: 126) { FadeIn = 5, FadeOut = 5 });

animator.Evaluate(bones, weights);
face.Evaluate(weights);
cutscene.Lay(Acting, bones, weights);
cutscene.Lay(Speech, bones, weights);
```

Move a character along marks with a curve, and leave the character where the curve ends:

```csharp
static readonly TimelineCurve<JointPose> Marks = TimelineCurve.Of(new TimelineKey<JointPose>(0, door), new(140, mark));
if (cutscene.Playing || cutscene.Ended) (position, facing) = Marks.At(cutscene.Tick);
```

## Sound

Create `TimelineSounds` for dialogue, music and long effects and add them in `Loops`. Each voice starts at the point of its recording that belongs to the current tick. It is in step with the picture after a pause, a seek, a skip into the middle of a line or a mute.

```csharp
static readonly TimelineSounds Voices = new("voices",
    new TimelineClip<SpatialSound>(new(line, Group: AudioGroup.Dialogue), Start: 200, Length: 126));

public override void Loops(AudioLoops loops) =>
    Voices.AddTo(loops, cutscene, sound => sound with { Position = speaker });
```

The sounds count toward the 16 loops that can play at once. Short sounds belong in cosmetic cues.

Subtitles take the same clips in a [`TimelineTrack<Captions>`](dialogue.md#subtitles).

## Light, effects and other values

A `TimelineCurve` gives a value at any tick: a light's strength, fog, exposure, a title's opacity, the angle of a door. Read it at `cutscene.At(blend)` in `Draw` for motion between ticks, and use the game's own value outside the cutscene.

```csharp
float angle = cutscene.Playing ? Door.At(cutscene.At(blend)) : doorOpen ? 1.6f : 0;
```

`TimelineEffects` draws [fire and smoke](fire-and-smoke.md) for the length of a clip and rebuilds the same particles after a seek. It stops with the cutscene. A fire that burns on afterwards belongs to the game: start a `VisualEmitter` in a cue.

Any other type works in a `TimelineTrack<T>`. `cutscene.Sample(track, blend)` returns the active items with their time in seconds and their weight:

```csharp
foreach (var title in cutscene.Sample(Titles, blend)) DrawTitle(title.Item, opacity: title.Weight);
```

## Slow motion

Pass a [`GameClock`](game-feel.md#stop-and-slow-time) to play the cutscene at the clock's speed. Advance the clock first, and call this once in every tick:

```csharp
world.Advance();
cutscene.Advance(world);
```

Cues arrive on whole ticks of the timeline, each once. The camera, curves, clips and effects move smoothly between them when they are read at `cutscene.At(blend)`. `TimelineSounds` slow down with the picture, music on the timeline included, and pause below an eighth of the normal speed.

## Checkpoints

If the game implements `ICheckpointableGame`, save `Capture()` and pass it to `Restore` with the same timeline. The position is five plain values. Other games need nothing, because a replay seek plays the ticks again.

## Limits

- A timeline cannot play in reverse.
- A voice runs on the audio clock once it has started. On a machine that cannot keep up 60 ticks per second, the sound gets ahead of the picture until the next jump or pause.
- There is no file format or editor. A timeline is C#, and [hot reload](hot-reload.md) covers assets only.

## Test

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~TimelineTests
dotnet run tests/portcullis-smoke.cs
```

The unit tests skip a timeline at every tick, compare shots, poses and particles after seeks, and listen to the mixed sound after a pause and a skip. The smoke test plays Portcullis, skips it at 60 moments and compares the game and the camera on every tick after control returns.
