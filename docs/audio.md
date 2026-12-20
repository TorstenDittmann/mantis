# Spatial audio

The interactive desktop and browser hosts play event sounds and looping beds. Existing `SoundFor` overrides keep working and play at equal volume in both channels. Headless runs, replay verification and seeking skip playback. In a browser, click or press a key to enable Web Audio. Press M to mute or unmute.

A browser can delay or deny audio while an embedded game is running. The player ignores one-shot effects until the audio clock is running. It stops existing voices when the clock is suspended. A permission denial leaves the game running silently. Choose **Retry sound** or press **M** after allowing audio. New events can play immediately after activation. Events from the silent interval are discarded.

The [browser regression](../tests/project-web-smoke.cs) holds a resume request open, completes a rescue, rejects the request, then allows a second attempt. It checks the actual audio graph for a fresh sound after restart. The permission decision is simulated. Follow the [device check](playability.md#check-a-physical-device) to verify what reaches speakers or headphones.

## Put a sound in the world

Cache a [SoundClip](../src/Mantis.Game/SoundClip.cs) and override `Listener` and `SpatialSoundFor` on your game. This example assumes a player looking down negative Z at yaw zero, with positive yaw turning right. All positions and distances use the game's own units.

```csharp
private static readonly SoundClip Latch = SoundClip.Sweep(240, 450, 85, noise: .25f);
private static readonly SoundClip Ready = SoundClip.Notes(100, 440, 660);

public override AudioListener Listener =>
    new(_eye, new Vector3(MathF.Cos(_yaw), 0, MathF.Sin(_yaw)));

public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
{
    "opened" => new(Latch, _doorPosition, Volume: .8f,
        ReferenceDistance: 2, MaxDistance: 24),
    "ready" => new(Ready, Group: AudioGroup.UI),
    _ => base.SpatialSoundFor(item)
};
```

Use `System.Numerics.Vector3` for positions and directions. In 2D, map XY positions to `new Vector3(x, y, 0)` and use `Vector3.UnitX` for the listener's right direction. The [Outpost sample](../samples/Outpost/Game.cs) places the listener at the player's eye and sounds at the shutter, supply case and extraction pad.

A source stays at the position supplied by its event. Turning or moving the listener changes active voices on subsequent playback ticks. Omit the position for sounds that should follow the player at full volume. Return `null` for silence. Calling the base implementation preserves any existing `SoundFor` mapping.

## Loop beds and machines

Override `Loops` to name the continuous sounds that should be audible after the current tick. A loop starts when its key first appears with some volume, keeps playing while the key stays in the set and fades out within a few milliseconds when the key is left out. Change `Volume` and `Pitch` from tick to tick to fade a bed or bend a machine. Both hosts ramp between tick values, so the changes do not click.

```csharp
private static readonly SoundClip Rain = SoundClip.Hum(1500, 40, noise: .9f, volume: .12f);
private static readonly SoundClip Wind = SoundClip.Hum(2000, 30, noise: .7f, volume: .12f);
private static readonly SoundClip Fan = SoundClip.Hum(500, 118, noise: .3f, volume: .1f);

public override void Loops(AudioLoops loops)
{
    // Cross-fade the beds over two seconds after the storm turns.
    var (rain, wind) = AudioMixer.CrossFade((Tick - _turned) / 120f);
    if (rain > 0) loops.Add("rain", new(Rain, Volume: rain, Group: AudioGroup.Ambience));
    if (wind > 0) loops.Add("wind", new(Wind, Volume: wind, Group: AudioGroup.Ambience));
    // The fan sags an octave when the power drops.
    loops.Add("fan", new(Fan, _fanPosition, ReferenceDistance: 2, MaxDistance: 20,
        Pitch: _powered ? 1 : .5f + .5f * _charge));
}
```

`SoundClip.Hum` builds a tone and filtered noise whose end meets its start. Any clip loops, but a clip with a fade-in or fade-out will pulse. `AudioMixer.CrossFade` returns equal-power gains, so a mix of two similar beds keeps its loudness through the change. Add up to 16 loops per tick, each with a unique key. Use constant strings for keys. A different clip under the same key restarts that loop. The [Outpost sample](../samples/Outpost/Game.cs) fades wind into the hangar hum as the shutter opens and spins up the extraction pad's fan after the pickup.

Read game state in `Loops` and never change it. A loop is a function of the current tick, so replays, seeks and restarts play the same loops at the same volume and pitch, and the [same replay sends the same commands](../tests/Mantis.Tests/LoopingAudioTests.cs). The position within a loop's cycle is not part of that contract. Loops are silent while playback holds a tick, such as when paused, stepping or finished. The next played tick starts them again. Muting stops loops too. They return on the first tick after the sound comes back.

## Start partway through a clip

Set `StartOffset` to the seconds into the clip where a voice begins. Layered music that always starts from the top lines up the same way every run. A start point picked once from the seeded random state varies the layers and keeps replays identical.

```csharp
private float _padStart;

protected override void OnReset() => _padStart = new Random(Seed).NextSingle() * Pad.Duration;

public override void Loops(AudioLoops loops) =>
    loops.Add("pad", new(Pad, Group: AudioGroup.Music) { StartOffset = _padStart });
```

The offset is in clip time, so `Pitch` does not move it. A loop wraps it into one cycle and applies it each time its voice starts, including after a mute or a hold. Changing it while the loop plays has no effect until the loop restarts. A one-shot uses the same offset and stays silent when it would start past its end. `SoundClip.Duration` gives the clip length in seconds. A negative or non-finite offset throws. Hosts built with the older `StartVoice` callback ignore the offset and start every voice at the top.

## Bend pitch

`Pitch` sets the playback rate of any sound, one-shot or loop, from 1/8 to 8. A value of 2 plays an octave higher and twice as fast, and 0.5 an octave lower and half as fast. A one-shot keeps the pitch of the event that started it. Hosts resample with linear interpolation.

## Set the mix

Use linear volume from 0 through 1. The host multiplies master, group and individual cue volumes. Changes also affect sounds that are already playing.

```csharp
Audio.MasterVolume = .85f;
Audio[AudioGroup.Effects] = .9f;
Audio[AudioGroup.Music] = .45f;
Audio[AudioGroup.Ambience] = .6f;
Audio[AudioGroup.Dialogue] = 1;
Audio[AudioGroup.UI] = .75f;
```

All controls default to 1. Leave some headroom for overlapping voices. The [mixer](../src/Mantis.Game/SpatialAudio.cs) uses equal-power stereo panning and inverse-distance attenuation. A positioned sound has full power through its reference distance and fades to zero at its maximum distance. Defaults are 1 and 50. Pan softens inside the reference radius so crossing a source does not abruptly swap ears. A centered spatial source has about 0.707 gain per channel. A centered unpositioned cue uses 1 per channel for compatibility.

Playback supports up to 16 simultaneous one-shot voices, plus up to 16 loops. Silent events are skipped. When full, the player replaces the quietest voice by stereo gain, choosing the oldest on ties. A quieter incoming sound is dropped. Group volumes count toward that decision. Mute stops active sounds.

## Implement a host

Call `AudioPlayer.Advance(game)` on the player instance once after each successful playback tick. Its start callback receives a slot, immutable mono samples at 24 kHz, whether the voice loops, a `VoiceMix` with left and right gains and the pitch, and the first sample to play. That offset is always inside the clip. A callback without the offset parameter keeps working and starts at the top. Its update callback receives the slot and a new mix. Return false if playback failed or the slot has finished. A loop that reports false starts again on the same tick, which recovers loops after a mute or a cleared device. The stop callback fades a loop out and frees its slot. One-shots use slots 0 to 15 and loops slots 16 to 31, so give the host `AudioPlayer.SlotCount` voices. A host built with the older two-callback constructor keeps its one-shots, ignores pitch and plays no loops.

The [native host](../src/Mantis.Native/NativeAudio.cs) mixes to stereo in the audio callback, ramps gain and pitch across each block and lets the [platform layer](../src/Mantis.Platform/README.md) and the operating system resample for the device. Call `HoldLoops` while playback holds a tick. The [browser host](../src/Mantis.Web/wwwroot/main.js) feeds two gain nodes and a stereo channel merger and smooths `playbackRate` with the gains. The [browser regression](../tests/loops-web-smoke.cs) plays the Outpost replay twice and checks the cross-fade, the fan's rise, the release when the replay ends and identical commands across runs.

## Rumble the controller

Return a `Rumble` from `RumbleFor` to shake the player's controller for an event. Like sound, rumble is host-only feedback and never reaches a replay. `Strong` drives the low-frequency motor and `Weak` the high-frequency one, from 0 to 1. A later rumble replaces an earlier one.

```csharp
public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
{
    "hit" => new Rumble(Strong: .8f, Weak: .3f, Milliseconds: 180),
    _ => null
};
```

The desktop host drives XInput, HID, evdev and GameController motors, and the browser uses the Gamepad API's `dual-rumble` effect where the browser offers it. See [Mantis.Platform](../src/Mantis.Platform/README.md#known-limits) for the pads that cannot rumble.
