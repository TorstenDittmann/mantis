# Spatial audio

The interactive desktop and browser hosts play event sounds. Existing `SoundFor` overrides keep working and play at equal volume in both channels. Headless runs, replay verification and seeking skip playback. In a browser, click or press a key to enable Web Audio. Press M to mute or unmute.

A browser can delay or deny audio while an embedded game is running. The player ignores one-shot effects until the audio clock is running. It stops existing voices when the clock is suspended. A permission denial leaves the game running silently. Choose **Retry sound** or press **M** after allowing audio. New events can play immediately after activation. Events from the silent interval are discarded.

The [browser regression](../tests/project-web-smoke.py) holds a resume request open, completes a rescue, rejects the request, then allows a second attempt. It checks the actual audio graph for a fresh sound after restart. The permission decision is simulated. Follow the [device check](playability.md#check-a-physical-device) to verify what reaches speakers or headphones.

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

Playback supports up to 16 simultaneous one-shot voices. Silent events are skipped. When full, the player replaces the quietest voice by stereo gain, choosing the oldest on ties. A quieter incoming sound is dropped. Group volumes count toward that decision. Mute stops active sounds.

## Implement a host

Call `AudioPlayer.Advance(game)` on the player instance once after each successful playback tick. Its start callback receives a slot, immutable mono samples at 24 kHz, and left and right gains. Its update callback receives the slot and new gains. Return false if playback failed or the slot has finished. The [SDL host](../src/Mantis.Sdl/SdlAudio.cs) mixes to stereo in the audio callback and lets SDL resample for the device. The [browser host](../src/Mantis.Web/wwwroot/main.js) feeds two gain nodes and a stereo channel merger.
