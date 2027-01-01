# Spatial audio

The interactive desktop and browser hosts play event sounds and looping beds, generated or recorded. Both run the same C# [mixer](../src/Mantis.Game/SoundMixer.cs) at the device's rate in stereo, so a replay sounds the same in a window and in a browser. Existing `SoundFor` overrides keep working and play at equal volume in both channels. Headless runs, replay verification and seeking skip playback and never decode a sound. In a browser, click or press a key to enable Web Audio. Press M to mute or unmute.

A browser can delay or deny audio while an embedded game is running. The player ignores one-shot effects until the audio clock is running. It stops existing voices when the clock is suspended. A permission denial leaves the game running silently. Choose **Retry sound** or press **M** after allowing audio. New events can play immediately after activation. Events from the silent interval are discarded.

The [browser regression](../tests/project-web-smoke.cs) holds a resume request open, completes a rescue, rejects the request, then allows a second attempt. It checks that exactly one fresh sound starts after restart and that mixed samples reach the page's AudioWorklet. The permission decision is simulated. Follow the [device check](playability.md#check-a-physical-device) to verify what reaches speakers or headphones.

## Load recorded sounds

List Ogg Vorbis and WAV files in the `sounds` section of `Assets/manifest.json`, then look them up by ID. WAV files may hold 8, 16, 24 or 32-bit PCM or 32 or 64-bit float samples. Both formats may be mono or stereo at any rate from 8 to 192 kHz. The mixer resamples each clip to the device.

```json
{
  "sounds": {
    "door": "Sounds/door.wav",
    "rifle": "Sounds/rifle.ogg",
    "rain": { "path": "Ambience/rain.ogg", "loopStart": 0.5 },
    "theme": { "path": "Music/theme.ogg", "stream": true, "loopStart": 12.0, "loopEnd": 96.0 }
  }
}
```

```csharp
private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
private static readonly SoundClip Door = Files.Sound("door"), Theme = Files.Sound("theme");
```

Loading reads only each file's headers and keeps the encoded bytes, so a project with hundreds of recordings loads quickly and headless runs stay cheap. A clip of up to 12 seconds decodes once, on its first playback, and keeps its samples. A longer clip streams: each voice decodes it in small buffers as it plays, and the clip never holds every sample. A streaming voice holds a window of 1,032 decoded frames when the clip's rate matches the device's, enough for one 128-frame chunk at the highest pitch, scaled by the ratio of the two rates otherwise, plus its decoder's state. A four-minute music bed costs a voice about as much memory as a footstep. Set `stream` to choose either way, in the manifest or in a [preparation recipe](preparation.md). Ten seconds of stereo take about 15 ms to decode at once, longer than a frame leaves, while a streaming voice starts in well under a millisecond. Call `Preload()` on a clip, or on every value of `Assets.Sounds`, during a loading screen to move the first decode out of play. The [loader test](../tests/Mantis.Tests/AudioFileTests.cs) loads 300 clips and checks that only their encoded bytes are held.

A looping recording plays from its start offset to the end of its loop region, then repeats the region. The region comes from `loopStart` and `loopEnd` in seconds, then from `LOOPSTART` with `LOOPLENGTH` or `LOOPEND` comments in a Vorbis file, then from the first loop of a WAV sampler chunk, and covers the whole clip otherwise. `clip.WithLoop(start, end)` makes a variant in code that shares the samples. `StartOffset`, pitch and every mixing control work on recordings as they do on generated clips.

The decoder is part of Mantis and needs no native library. It handles every Vorbis I stream current encoders write, apart from the long-obsolete floor 0, and its output stays within 4e-5 of libvorbis on the [reference fixtures](../tests/fixtures/audio/README.md). An invalid file fails when the assets load, with the asset's ID and path in the message.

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

Read game state in `Loops` and never change it. A loop is a function of the current tick, so replays, seeks and restarts play the same loops at the same volume and pitch, and the [same replay sends the same commands](../tests/Mantis.Tests/LoopingAudioTests.cs). The position within a loop's cycle is not part of that contract, except after a [rewind](rewind.md#sound). Loops are silent while playback holds a tick, such as when paused, stepping or finished. The next played tick starts them again. Muting stops loops too. They return on the first tick after the sound comes back.

## Start partway through a clip

Set `StartOffset` to the seconds into the clip where a voice begins. Layered music that always starts from the top lines up the same way every run. A start point picked once from the seeded random state varies the layers and keeps replays identical.

```csharp
private float _padStart;

protected override void OnReset() => _padStart = new Random(Seed).NextSingle() * Pad.Duration;

public override void Loops(AudioLoops loops) =>
    loops.Add("pad", new(Pad, Group: AudioGroup.Music) { StartOffset = _padStart });
```

The offset is in clip time, so `Pitch` does not move it. A loop wraps it into one cycle and applies it each time its voice starts, including after a mute or a hold. Changing it while the loop plays has no effect until the loop restarts. A one-shot uses the same offset and stays silent when it would start past its end. `SoundClip.Duration` gives the clip length in seconds. A negative or non-finite offset throws. Hosts built with the older `StartVoice` callback ignore the offset and start every voice at the top.

To slow sound down with the game, set [`Audio.Speed`](game-feel.md#sound) in every tick.

For dialogue and music that stay in step with a cutscene through pauses and skips, use [`TimelineSounds`](timeline.md#sound).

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

All controls default to 1. Leave some headroom for overlapping voices. The [mixer](../src/Mantis.Game/SpatialAudio.cs) uses equal-power stereo panning and inverse-distance attenuation. A positioned sound has full power through its reference distance and fades to zero at its maximum distance. Defaults are 1 and 50. Pan softens inside the reference radius so crossing a source does not abruptly swap ears. A centered spatial source has about 0.707 gain per channel. A centered unpositioned cue uses 1 per channel for compatibility. A stereo clip keeps its two channels, and a position balances them, so use mono recordings for point sources.

## Voices and priorities

Up to 64 one-shot voices play at once, plus up to 16 loops. Change the limit with `Audio.VoiceLimit`, from 1 to 256. Silent events are skipped. When every voice is busy, a new sound replaces the voice with the lowest `Priority`, then the quietest by stereo gain, then the oldest. It never replaces a voice of higher priority, and among equal priorities a quieter incoming sound is dropped. Group volumes count toward loudness. Give dialogue and the player's own weapon a higher priority so a burst of distant impacts cannot cut them off.

```csharp
"line" => new(Line, Group: AudioGroup.Dialogue) { Priority = 10 },
```

`AudioPlayer.Stolen` and `AudioPlayer.Dropped` count replaced and dropped one-shots. Mute stops active sounds.

Set `Emitter` to a stable source ID and `EmitterLimit` to a positive count on each one-shot from a noisy source. For example, `new SpatialSound(impact) { Emitter = weaponId, EmitterLimit = 2 }` drops the third concurrent impact before voice selection. Count these rejections in `EmitterDrops`, a subset of `Dropped`. Zero leaves the cap off. Loops and [AI hearing](ai.md#hear-around-corners) are independent.

## Buses and effects

Every voice feeds a bus. The master bus is `Audio.Master`, and each group has its own bus, `Audio.Bus(AudioGroup.Effects)` and so on, which feeds the master. `Audio.AddBus(name, output)` adds a bus, up to 32 in all. Route a sound to it by name with `SpatialSound.Bus`. A bus sums its input, runs its effects in order, applies its `Volume` and passes the result to its output bus.

```csharp
// In the constructor: a cave with its own reverb, under the effects group.
_cave = Audio.AddBus("cave", Audio.Bus(AudioGroup.Effects));
_cave.Effects.Add(_caveVerb = new Reverb { RoomSize = .85f, Damping = .4f, Wet = .35f });
Audio.Bus(AudioGroup.Music).Effects.Add(new Compressor { Threshold = -20, Ratio = 3 });
Audio.Bus(AudioGroup.UI).Effects.Add(new HighPassFilter { Cutoff = 180 });

// Each tick: the room grows as the player walks into the hall.
_caveVerb.RoomSize = .6f + .35f * _hallDepth;

// An event in the cave.
"drip" => new(Drip, _dripPosition) { Bus = "cave" },
```

| Effect | Settings |
| --- | --- |
| `Reverb` | `RoomSize`, `Damping`, `Wet`, `Dry` and `Width` from 0 to 1. A comb and all-pass network in the Freeverb style. All five glide to new values within a block. |
| `LowPassFilter`, `HighPassFilter` | `Cutoff` in hertz and `Resonance` (Q, 0.707 is flat). 12 dB per octave. |
| `Compressor` | `Threshold` in dBFS, `Ratio`, `Attack` and `Release` in seconds, `Makeup` and `Knee` in dB. Stereo-linked peak detection. |
| `Limiter` | `Ceiling` in dBFS and `Release` in seconds. Gain drops instantly, so no sample exceeds the ceiling. The master bus starts with one at -1 dBFS. |
| `Delay` | `Time` up to 2 seconds, `Feedback` up to 0.95, `Wet` and `Dry`. A change of time glides like tape. |

Set `Enabled` to false to bypass an effect. Settings are game state, so set them in the constructor, `OnReset` or a tick, like any other state that a replay must reproduce. Hosts copy the layout and settings on every played tick. A setting change keeps an effect's tail. Replacing or removing an effect object drops its tail. Out-of-range values throw where they are set.

## Distance, occlusion and Doppler

Each voice has its own low-pass filter. `LowPass` sets a cutoff in hertz, such as for a radio. `DistanceLowPass` names the cutoff a positioned sound reaches at its maximum distance, falling from 20 kHz at the reference distance, so far gunfire loses its crack. `Occlusion` from 0 to 1 halves the gain at 1 and filters down to 600 Hz, for a wall or a closed door. The lowest of the three cutoffs applies, and the filter glides across a block as values change.

`Doppler` sets the strength of the pitch shift from `Velocity` on the sound and on the listener, where 1 is physical. `Audio.SpeedOfSound` defaults to 343 units per second. Velocities are clamped to 90% of it and the shifted pitch to 1/8 through 8.

```csharp
public override AudioListener Listener => new(_eye, _right) { Velocity = _playerVelocity };

loops.Add("car", new(Engine, _carPosition, MaxDistance: 120)
{
    Velocity = _carVelocity, Doppler = 1, DistanceLowPass = 2500, Occlusion = _behindWall ? .8f : 0
});
```

## Rooms, portals and reverb

An `AudioEnvironment` describes the spaces of a level as boxes with their own acoustics and the openings between them. It adds an `acoustics` bus with a `Reverb` that follows the listener, and rewrites positioned sounds for where the listener stands. Build it in the constructor and update it in a tick, like any other mix setting. The [Cloister sample](../samples/Cloister/Game.cs) walks from a courtyard through an arch into a stone hall, then opens a door to a vestry where a voice is speaking.

```csharp
private readonly AudioEnvironment _acoustics;
private readonly AcousticPortal _door;

public ProjectGame()
{
    _acoustics = new AudioEnvironment(Audio) { Blend = 2.5f };
    var hall = _acoustics.AddRoom("hall", new(-6, 0, -14), new(6, 8, 6), RoomAcoustics.Hall);
    var vestry = _acoustics.AddRoom("vestry", new(6, 0, -10), new(11, 3.5f, -4), RoomAcoustics.Room);
    _acoustics.AddPortal("arch", new(0, 1.8f, 6), hall);            // to the outdoors
    _door = _acoustics.AddPortal("door", new(6, 1.1f, -7), vestry, hall, open: 0);
}

protected override void OnTick(GameInput input)
{
    _door.Open = _doorSwing;           // 0 shut, 1 wide open
    _acoustics.Update(_eye);           // blend the reverb for the listener
}

public override void Loops(AudioLoops loops) =>
    loops.Add("voice", _acoustics.Place(new(Voice, _speaker, Group: AudioGroup.Dialogue), _eye));
```

`Update` weighs each room by how deep the listener stands inside it, across `Blend` units around its walls, and gives the rest to `Outdoors`. Walking through the arch grows the hall's tail over about a second instead of switching it at the threshold, and standing in a doorway between two rooms mixes their two reverbs. Floors and ceilings bound a room without blending, so a listener on the floor is still deep inside. `RoomAcoustics.Outdoors`, `Room` and `Hall` are starting points. Any `RoomSize`, `Damping` and `Wet` from 0 to 1 works.

`Place` returns the sound to play. A sound in the listener's own space is unchanged apart from its bus. A sound in another space searches up to three portals for the most open path. With no open path it gets `WallOcclusion`, 1 by default: half the gain and a 600 Hz low-pass. Through open portals the occlusion falls to `PortalLoss` per portal, 0.15 by default, and the sound moves so that it arrives from the first portal on the listener's side, at the length of the path around the walls. A half-open door sits between the two. The stronger of the sound's own `Occlusion` and the computed one applies, a sound with its own `Bus` keeps it, and a sound without a position passes through untouched, so non-diegetic music stays dry. `Trace` returns the same path, distance and occlusion for a HUD, a test or the game's state.

Everything here is a function of the rooms, the portals' openness and the positions, so replays send the same commands. The environment adds one bus and changes its reverb's settings, which glide within a block. Up to 32 rooms and 64 portals fit. `Sound` holds the same rooms and portals for the [hearing of an AI](ai.md#hear-around-corners). Rooms are axis-aligned boxes. Give a curved or diagonal space several boxes, with open portals between them.

## Underruns

A device underruns when it asks for samples that are not ready and plays silence instead. `NativeAudio.Underruns`, the `underruns` field of `LoopAudio.Report()` and of the desktop receipt's `audio` object count them: an underrun reported by ALSA, a dummy device that fell behind the clock, or any block that took longer to mix than to play. The browser host counts the times its AudioWorklet ran dry while playing. Read them from `mantisAudio()` as `underruns`, `starvedFrames` and `resyncs`. Each underrun moves the page's mix-ahead 40 ms further, from 80 ms up to 240 ms, which `lead` reports in seconds. The [Cloister regression](../tests/cloister-smoke.cs) plays the walk twice in headless Chromium. Each walk may have at most two underruns and 20 ms of silence in all, recovered below the largest lead, because a shared CI runner drawing WebGPU in software can stall the page for a moment. It then blocks the main thread for 400 ms and requires the stall to be counted.

## When the output device goes away

When the player unplugs the headphones, the sound moves to the new default device. On Windows it also moves when another device becomes the default, within about a second. Until there is a device the mixer goes on in silence and in real time, so a voice line ends when it should and nothing is played late. `NativeAudio.Reopened` counts the moves. The game has nothing to do.

## Record the sound

`mantis sequence --project DIR --out DIR --audio run.wav` mixes the same range offline into a 48 kHz, 32-bit float stereo WAV, at exactly 800 audio frames per tick, so the frames and sound line up when encoded together:

```sh
mantis sequence --project . --from trace.json --out frames --audio frames/audio.wav
ffmpeg -framerate 60 -i frames/%06d.png -i frames/audio.wav -c:v libx264 -pix_fmt yuv420p -c:a aac run.mp4
```

With `--stride N`, use a frame rate of 60 / N. The receipt's `audio` object records the path, rate, frames and clips started. The MCP `sequence` tool takes `"audio": true` and writes `audio.wav` beside the frames. `mantis play --record-audio FILE.wav` saves what the device plays during an interactive session. In code, assign a `WaveRecorder` to `SoundMixer.Capture`.

A game that [owns its main loop](game-loop.md) films itself the same way. `LoopAudio.Record(path)` and `--record-audio FILE.wav` save what the device plays. An offscreen host or headless `LoopAudio` has no device, so each `EndTick` mixes that tick's share of a 48 kHz file instead. With `--offscreen --lockstep` the sound then matches the captured frames, even when a frame takes a second to draw. A recording can start and stop at any tick, and the voices already playing join it where they have got to.

## Implement a host

A game that owns its main loop uses `LoopAudio` instead and never sees these pieces. See [Own the main loop](game-loop.md#sound-and-rumble). `AudioPlayer.Advance(mixer, listener, sounds, loops)` is the same step without a `Game`.

Create a `SoundMixer` at the output rate, call `AudioPlayer.Advance(game)` on a player built with `new AudioPlayer(mixer)` once after each successful playback tick, and call `mixer.Mix` for interleaved stereo blocks. The mixer is not thread-safe: hold one lock around both, as the [native host](../src/Mantis.Native/NativeAudio.cs) does with the device's lock. `NativeAudio` opens the device at 48 kHz on the first voice and lets the [platform layer](../src/Mantis.Platform/README.md) and the operating system convert to another device rate. Call `HoldLoops` while playback holds a tick and `Stop` after a seek.

The mixer interpolates with a cubic Hermite curve and ramps gain, pitch, filter cutoff and bus volume across each 512-frame block, so per-tick changes never click. One-shots use slots 0 to 255, of which the game's voice limit are used, and loops slots 256 to 271, so `AudioPlayer.SlotCount` is 272. A damaged stream stops its own voice and counts in `DecodeErrors`. No error in a voice or an effect ends the game: the mixer [silences what failed and reports it](crash-reports.md#sound-errors-do-not-end-the-game).

The [browser host](../src/Mantis.Web/wwwroot/main.js) creates the same mixer at the AudioContext's rate. Every 20 ms it mixes enough frames to stay about 80 ms ahead of the audio clock and posts them to an AudioWorklet, which plays them in order and keeps at most half a second queued. After a stall it starts again from the clock instead of falling behind, and each [underrun](#underruns) adds lead. The mixer refuses new voices while the page is muted, hidden or waiting for permission. Add `audiotrace=1` to the page address to record every command for tests. The [browser regression](../tests/loops-web-smoke.cs) plays the Outpost replay twice and checks the cross-fade, the fan's rise, the release when the replay ends, identical commands across runs and mixed samples reaching the worklet.

Hosts that pass callbacks instead of a mixer keep working. They receive mono 24 kHz sample arrays, skip recordings at other rates, stereo and streamed clips, and ignore buses. A callback without the offset parameter starts every voice at the top. The [unit tests](../tests/Mantis.Tests/SoundMixerTests.cs) cover bus routing, every effect, voice stealing by priority, streaming against a full decode and identical mixes across replays.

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
