using System.Numerics;

namespace Mantis.Game;

public enum AudioGroup { Effects, Ambience, Music, Dialogue, UI }

/// <summary>World-space listening position and the direction of the listener's right ear.</summary>
public readonly record struct AudioListener(Vector3 Position, Vector3 Right)
{
    /// <summary>Units per second, for Doppler. Zero for a still listener.</summary>
    public Vector3 Velocity { get; init; }
}

/// <summary>
/// A sound to play. Omit Position for a centered sound independent of listener movement. Pitch is a
/// playback rate from 1/8 to 8: 2 plays an octave higher and twice as fast. A positioned stereo
/// clip keeps its channels and is balanced by the pan, so use mono clips for point sources.
/// </summary>
public readonly record struct SpatialSound(SoundClip Clip, Vector3? Position = null, float Volume = 1,
    float ReferenceDistance = 1, float MaxDistance = 50, AudioGroup Group = AudioGroup.Effects, float Pitch = 1)
{
    public const float MinPitch = .125f, MaxPitch = 8;

    /// <summary>
    /// Seconds into the clip where a voice starts, measured at the clip's own rate. A loop wraps the
    /// offset into its cycle and applies it whenever its voice starts or restarts. A one-shot that
    /// starts past its end stays silent. Derive it from game state, such as a seeded random value
    /// chosen on reset, so replays send the same commands.
    /// </summary>
    public float StartOffset { get; init; }

    /// <summary>
    /// When every one-shot voice is busy, a sound only replaces one of equal or lower priority. Among
    /// equals the quietest and then the oldest goes. Use higher values for dialogue or the player's
    /// own weapon, so a crowd of quiet impacts cannot steal them.
    /// </summary>
    public int Priority { get; init; }

    /// <summary>Optional game ID for a source of one-shot sounds. Loops have their own slots.</summary>
    public int? Emitter { get; init; }
    /// <summary>Drop this one-shot if the emitter already has this many active voices. Zero disables the cap.</summary>
    public int EmitterLimit { get; init; }

    /// <summary>
    /// Keep the pitch while <see cref="AudioMixer.Speed"/> slows the rest of the game, for example for the player's own
    /// heartbeat. Music and UI sounds always do.
    /// </summary>
    public bool KeepSpeed { get; init; }

    /// <summary>The name of a bus from <see cref="AudioMixer.AddBus"/>. Null routes to the Group's bus.</summary>
    public string? Bus { get; init; }

    /// <summary>Low-pass cutoff in hertz for this voice, such as a muffled radio. Zero leaves it open.</summary>
    public float LowPass { get; init; }

    /// <summary>
    /// Low-pass cutoff in hertz the voice reaches at MaxDistance, falling from 20 kHz at the reference
    /// distance, so far sounds lose their edge. Zero turns it off. Needs a Position.
    /// </summary>
    public float DistanceLowPass { get; init; }

    /// <summary>From 0, clear, to 1, behind a wall: the voice loses half its gain and is filtered down to 600 Hz.</summary>
    public float Occlusion { get; init; }

    /// <summary>Source velocity in units per second, for Doppler.</summary>
    public Vector3 Velocity { get; init; }

    /// <summary>Doppler strength: 0 is off, 1 is physical. Shifts the pitch from source and listener velocities.</summary>
    public float Doppler { get; init; }
}

/// <summary>
/// Stereo gains, playback rate, bus and per-voice low-pass cutoff (0 for open) for one host voice.
/// </summary>
public readonly record struct VoiceMix(float Left, float Right, float Pitch = 1)
{
    /// <summary>The <see cref="AudioBus.Index"/> the voice feeds. Zero is the master bus.</summary>
    public int Bus { get; init; }
    /// <summary>Low-pass cutoff in hertz, or zero for none.</summary>
    public float Cutoff { get; init; }
}

/// <summary>
/// The looping sounds a game wants audible after the current tick, keyed by stable names.
/// A key keeps its voice while it stays in the set. Leaving it out stops the voice.
/// </summary>
public sealed class AudioLoops
{
    public const int Limit = 16;
    private readonly List<(string Key, SpatialSound Sound)> _items = new(Limit);

    public int Count => _items.Count;
    public (string Key, SpatialSound Sound) this[int index] => _items[index];

    /// <summary>Keep a loop playing. Change Volume and Pitch from tick to tick for fades and sags.</summary>
    public void Add(string key, SpatialSound sound)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(sound.Clip);
        foreach (var item in _items)
            if (item.Key == key) throw new ArgumentException($"Loop '{key}' was added twice in one tick.", nameof(key));
        if (_items.Count == Limit) throw new InvalidOperationException($"At most {Limit} loops can play at once.");
        _items.Add((key, sound));
    }

    public bool Contains(string key)
    {
        foreach (var item in _items)
            if (item.Key == key) return true;
        return false;
    }

    public void Clear() => _items.Clear();
}

/// <summary>
/// Shared gain law and bus layout for native and web audio. The master bus is index 0 and starts
/// with a <see cref="Limiter"/>. Each <see cref="AudioGroup"/> has a bus after it, in enum order.
/// </summary>
public sealed class AudioMixer
{
    public const int DefaultVoiceLimit = AudioPlayer.VoiceLimit;
    private readonly float[] _groups = [1, 1, 1, 1, 1];
    private readonly List<AudioBus> _buses = [];
    private float _master = 1, _speed = 343, _pace = 1;
    private int _voiceLimit = DefaultVoiceLimit;

    public AudioMixer()
    {
        var master = new AudioBus("master", 0, null);
        master.Effects.Add(new Limiter());
        _buses.Add(master);
        foreach (var group in Enum.GetValues<AudioGroup>())
            _buses.Add(new AudioBus(group.ToString().ToLowerInvariant(), _buses.Count, master));
    }

    public float MasterVolume
    {
        get => _master;
        set => _master = Volume(value);
    }

    public float this[AudioGroup group]
    {
        get => _groups[Index(group)];
        set => _groups[Index(group)] = Volume(value);
    }

    /// <summary>How many one-shot voices may play at once, from 1 to <see cref="AudioPlayer.MaxVoices"/>. Defaults to 64.</summary>
    public int VoiceLimit
    {
        get => _voiceLimit;
        set => _voiceLimit = value is >= 1 and <= AudioPlayer.MaxVoices ? value
            : throw new ArgumentOutOfRangeException(nameof(value), $"Voice limit must be between 1 and {AudioPlayer.MaxVoices}.");
    }

    /// <summary>
    /// How fast the game's time passes, from 0 to 8. It multiplies the pitch of effects, ambience and dialogue, also of
    /// voices that already play, so slow motion sounds slow. Music, UI and sounds with <see cref="SpatialSound.KeepSpeed"/>
    /// stay as they are, and no voice goes below the lowest pitch of 1/8. Set it in every tick from
    /// <see cref="Mantis.Core.GameClock.SoundSpeed"/>, so a seek sets it too.
    /// </summary>
    public float Speed
    {
        get => _pace;
        set => _pace = value is >= 0 and <= 8 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Speed must be between 0 and 8.");
    }

    // The speed of a slow instant replay, on top of the game's own.
    internal float Replaying = 1;

    internal static bool KeepsSpeed(SpatialSound sound) => sound.KeepSpeed || sound.Group is AudioGroup.Music or AudioGroup.UI;

    /// <summary>Units per second, for Doppler. Defaults to 343, metres per second in air.</summary>
    public float SpeedOfSound
    {
        get => _speed;
        set => _speed = float.IsFinite(value) && value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    public AudioBus Master => _buses[0];
    public IReadOnlyList<AudioBus> Buses => _buses;
    public AudioBus Bus(AudioGroup group) => _buses[1 + Index(group)];

    public AudioBus Bus(string name)
    {
        foreach (var bus in _buses)
            if (bus.Name == name) return bus;
        throw new ArgumentException($"Unknown audio bus '{name}'.", nameof(name));
    }

    /// <summary>
    /// Add a bus that feeds output, or the master bus. Route a sound to it with
    /// <see cref="SpatialSound.Bus"/>, for example a cave bus with its own reverb.
    /// </summary>
    public AudioBus AddBus(string name, AudioBus? output = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        output ??= Master;
        if (!_buses.Contains(output)) throw new ArgumentException("The output bus belongs to another mixer.", nameof(output));
        if (_buses.Any(bus => bus.Name == name)) throw new ArgumentException($"Bus '{name}' already exists.", nameof(name));
        if (_buses.Count == SoundMixer.MaxBuses) throw new InvalidOperationException($"At most {SoundMixer.MaxBuses} buses.");
        var added = new AudioBus(name, _buses.Count, output);
        _buses.Add(added);
        return added;
    }

    private int Index(AudioGroup group) => (uint)group < _groups.Length ? (int)group
        : throw new ArgumentOutOfRangeException(nameof(group));

    /// <summary>Equal-power gains for a cross-fade. Progress 0 is all From and 1 is all To.</summary>
    public static (float From, float To) CrossFade(float progress)
    {
        if (float.IsNaN(progress)) throw new ArgumentOutOfRangeException(nameof(progress));
        float angle = Math.Clamp(progress, 0, 1) * MathF.PI / 2;
        return progress <= 0 ? (1, 0) : progress >= 1 ? (0, 1) : (MathF.Cos(angle), MathF.Sin(angle));
    }

    /// <summary>Validate a playback rate before it reaches a device.</summary>
    public static float Pitch(SpatialSound sound) =>
        sound.Pitch is >= SpatialSound.MinPitch and <= SpatialSound.MaxPitch ? sound.Pitch
        : throw new ArgumentOutOfRangeException(nameof(sound), "Pitch must be between 1/8 and 8.");

    /// <summary>
    /// The first frame a voice plays for <see cref="SpatialSound.StartOffset"/>. A loop wraps it into
    /// the clip's loop region. Returns null for a one-shot that would start past its end.
    /// </summary>
    public static int? StartSample(SpatialSound sound, bool loop)
    {
        ArgumentNullException.ThrowIfNull(sound.Clip);
        float seconds = sound.StartOffset;
        if (!(float.IsFinite(seconds) && seconds >= 0))
            throw new ArgumentOutOfRangeException(nameof(sound), "Start offset must be finite and not negative.");
        var clip = sound.Clip;
        double sample = Math.Round((double)seconds * clip.Rate);
        if (loop)
            return sample < clip.LoopEnd ? (int)sample
                : clip.LoopStart + (int)((sample - clip.LoopStart) % (clip.LoopEnd - clip.LoopStart));
        return sample < clip.Frames ? (int)sample : null;
    }

    /// <summary>Stereo gains, pitch with Doppler, bus and low-pass cutoff for a sound.</summary>
    public VoiceMix Mix(SpatialSound sound, AudioListener listener)
    {
        var (left, right) = Gains(sound, listener);
        float pitch = Pitch(sound), cutoff = Check(sound.LowPass, 0, float.MaxValue, "Low-pass cutoff");
        float pace = _pace * Replaying;
        if (pace != 1 && !KeepsSpeed(sound)) pitch = Math.Clamp(pitch * pace, SpatialSound.MinPitch, SpatialSound.MaxPitch);
        float occlusion = Check(sound.Occlusion, 0, 1, "Occlusion");
        float doppler = Check(sound.Doppler, 0, 10, "Doppler");
        Check(sound.DistanceLowPass, 0, float.MaxValue, "Distance low-pass");
        if (occlusion > 0)
        {
            float muffle = 20_000 * MathF.Pow(600f / 20_000, occlusion);
            cutoff = cutoff > 0 ? MathF.Min(cutoff, muffle) : muffle;
            left *= 1 - .5f * occlusion;
            right *= 1 - .5f * occlusion;
        }
        if (sound.Position is { } source)
        {
            var offset = listener.Position - source;
            float distance = offset.Length();
            if (sound.DistanceLowPass > 0 && distance > sound.ReferenceDistance)
            {
                float t = Math.Clamp((distance - sound.ReferenceDistance) / (sound.MaxDistance - sound.ReferenceDistance), 0, 1);
                float far = 20_000 * MathF.Pow(MathF.Min(sound.DistanceLowPass, 20_000) / 20_000, t);
                cutoff = cutoff > 0 ? MathF.Min(cutoff, far) : far;
            }
            if (doppler > 0 && distance > 0)
            {
                // Velocities along the line between them: the source toward the listener, the listener toward the source.
                var toward = offset / distance;
                float limit = .9f * _speed;
                float sourceSpeed = Math.Clamp(doppler * Vector3.Dot(Finite(sound.Velocity), toward), -limit, limit);
                float listenerSpeed = Math.Clamp(doppler * Vector3.Dot(Finite(listener.Velocity), -toward), -limit, limit);
                pitch = Math.Clamp(pitch * (_speed + listenerSpeed) / (_speed - sourceSpeed), SpatialSound.MinPitch, SpatialSound.MaxPitch);
            }
        }
        int bus = sound.Bus is { } name ? Bus(name).Index : 1 + Index(sound.Group);
        return new(left, right, pitch) { Bus = bus, Cutoff = cutoff };
    }

    private static Vector3 Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z) ? v
        : throw new ArgumentException("Velocities must be finite.");

    private static float Check(float value, float min, float max, string name) =>
        float.IsFinite(value) && value >= min && value <= max ? value
            : throw new ArgumentOutOfRangeException(nameof(value), $"{name} must be between {min} and {max}.");

    private static float Volume(float value) => value is >= 0 and <= 1 ? value
        : throw new ArgumentOutOfRangeException(nameof(value), "Volume must be between zero and one.");

    public (float Left, float Right) Gains(SpatialSound sound, AudioListener listener)
    {
        ArgumentNullException.ThrowIfNull(sound.Clip);
        float gain = MasterVolume * this[sound.Group] * Volume(sound.Volume);
        if (sound.Position is not { } source) return (gain, gain);

        float near = sound.ReferenceDistance, far = sound.MaxDistance;
        if (!(near > 0 && near < far && float.IsFinite(far)))
            throw new ArgumentOutOfRangeException(nameof(sound), "Expected 0 < reference distance < maximum distance.");
        var offset = source - listener.Position;
        float distance = offset.Length(), width = listener.Right.Length();
        if (!(width > 0 && float.IsFinite(width) && float.IsFinite(distance)))
            throw new ArgumentException("Use finite positions and a nonzero listener right vector.");
        if (distance >= far) return (0, 0);

        // Inverse distance, normalized to silence at the cutoff. Soften the pan near the listener.
        if (distance > near) gain *= (near / distance) * ((far - distance) / (far - near));
        float pan = Vector3.Dot(offset / MathF.Max(distance, near), listener.Right / width);
        pan = Math.Clamp(pan, -1, 1);
        return (gain * MathF.Sqrt(.5f * (1 - pan)), gain * MathF.Sqrt(.5f * (1 + pan)));
    }
}

/// <summary>
/// Called by a playback host after each live or replay tick. One-shot event voices use slots 0 to
/// <see cref="MaxVoices"/> - 1, of which the game's <see cref="AudioMixer.VoiceLimit"/> are used,
/// and loops use the <see cref="LoopLimit"/> slots after them, up to <see cref="SlotCount"/>. The
/// host replaces a voice on Start, returns false from Update when that voice has finished or
/// stopped, and fades a voice out on Stop. Every command derives from game state and events, so
/// the same replay sends the same commands in the same order.
/// </summary>
public sealed partial class AudioPlayer
{
    /// <summary>The default one-shot voice limit. Games change it with <see cref="AudioMixer.VoiceLimit"/>.</summary>
    public const int VoiceLimit = 64;
    public const int MaxVoices = 256;
    public const int LoopLimit = AudioLoops.Limit;
    public const int SlotCount = MaxVoices + LoopLimit;
    public delegate bool Start(int slot, float[] samples, float left, float right);
    public delegate bool Update(int slot, float left, float right);
    public delegate bool StartVoice(int slot, float[] samples, bool loop, VoiceMix mix);
    /// <summary>Start a voice at sample offset, which is always less than the sample count.</summary>
    public delegate bool StartVoiceAt(int slot, float[] samples, bool loop, VoiceMix mix, int offset);
    public delegate bool UpdateVoice(int slot, VoiceMix mix);
    public delegate void StopVoice(int slot);
    private readonly IAudioHost _host;
    private readonly Voice[] _voices = new Voice[MaxVoices];
    private readonly Loop[] _loops = new Loop[LoopLimit];
    private readonly AudioLoops _wanted = new();
    private long _serial;
    private readonly Dictionary<int, int> _emitterCounts = [];

    /// <summary>One-shots rejected before global voice selection, included in Dropped.</summary>
    public int EmitterDrops { get; private set; }

    private record struct Voice(SpatialSound Sound, float Level, long Order);
    private record struct Loop(string? Key, SpatialSound Sound, bool Playing);

    /// <summary>One-shots that replaced a playing voice.</summary>
    public int Stolen { get; private set; }
    /// <summary>One-shots rejected by an emitter cap or by the global voice limit.</summary>
    public int Dropped { get; private set; }

    /// <summary>A host without pitch or loop support. Loops stay silent and pitch is ignored.</summary>
    public AudioPlayer(Start start, Update update) : this(
        (slot, samples, loop, mix) => !loop && start(slot, samples, mix.Left, mix.Right),
        (slot, mix) => update(slot, mix.Left, mix.Right),
        slot => update(slot, 0, 0))
    { }

    /// <summary>A host without start offsets. Every voice starts at the top of its clip.</summary>
    public AudioPlayer(StartVoice start, UpdateVoice update, StopVoice stop) :
        this((slot, samples, loop, mix, _) => start(slot, samples, loop, mix), update, stop)
    { }

    /// <summary>
    /// A host that plays mono 24 kHz sample arrays. It skips recordings at other rates, stereo
    /// clips and streamed clips, and ignores buses. Prefer <see cref="AudioPlayer(IAudioHost)"/>.
    /// </summary>
    public AudioPlayer(StartVoiceAt start, UpdateVoice update, StopVoice stop) : this(new Callbacks(start, update, stop)) { }

    /// <summary>Drive a host such as <see cref="SoundMixer"/> that plays any clip and runs the buses.</summary>
    public AudioPlayer(IAudioHost host) => _host = host ?? throw new ArgumentNullException(nameof(host));

    private sealed class Callbacks(StartVoiceAt start, UpdateVoice update, StopVoice stop) : IAudioHost
    {
        public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset) =>
            !clip.Streamed && clip.Channels == 1 && clip.Rate == SoundClip.SampleRate && start(slot, clip.Samples, loop, mix, offset);
        public bool Update(int slot, VoiceMix mix) => update(slot, mix);
        public void Stop(int slot) => stop(slot);
        public void Configure(AudioMixer settings) { }
    }

    public void Advance(Game game)
    {
        var listener = game.Listener;
        var settings = game.Audio;
        _wanted.Clear();
        game.Loops(_wanted);
        Retarget(settings, listener, _wanted);
        foreach (var item in game.Events)
            if (game.SpatialSoundFor(item) is { } sound) StartOneShot(settings, listener, sound);
    }

    /// <summary>
    /// Advance one tick without a <see cref="Game"/>, for a game that owns its loop: retarget playing voices
    /// to the listener, keep exactly the given loops and start the tick's one-shots in order, with the same
    /// priority, stealing and filtering as <see cref="Advance(Game)"/>. Mantis.Native.LoopAudio wraps it.
    /// </summary>
    public void Advance(AudioMixer settings, AudioListener listener, ReadOnlySpan<SpatialSound> sounds, AudioLoops loops)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(loops);
        Retarget(settings, listener, loops);
        foreach (var sound in sounds) StartOneShot(settings, listener, sound);
    }

    private void Retarget(AudioMixer settings, AudioListener listener, AudioLoops wanted)
    {
        _host.Configure(settings);
        _emitterCounts.Clear();
        for (int i = 0; i < _voices.Length; i++)
        {
            ref var voice = ref _voices[i];
            if (voice.Order == 0) continue;
            var mix = settings.Mix(voice.Sound, listener);
            if (!_host.Update(i, mix)) voice = default;
            else
            {
                voice.Level = mix.Left * mix.Left + mix.Right * mix.Right;
                if (voice.Sound.Emitter is { } id) _emitterCounts[id] = _emitterCounts.GetValueOrDefault(id) + 1;
            }
        }
        AdvanceLoops(settings, listener, wanted);
    }

    private void StartOneShot(AudioMixer settings, AudioListener listener, SpatialSound sound)
    {
        // Reject a saturated source before computing distance, occlusion and filter settings.
        if (sound.EmitterLimit < 0 || sound.EmitterLimit > 0 && sound.Emitter == null)
            throw new ArgumentException("A positive voice cap requires an emitter ID.", nameof(sound));
        if (sound.EmitterLimit > 0 && _emitterCounts.GetValueOrDefault(sound.Emitter!.Value) >= sound.EmitterLimit)
        {
            EmitterDrops++;
            Dropped++;
            return;
        }
        var mix = settings.Mix(sound, listener);
        float level = mix.Left * mix.Left + mix.Right * mix.Right;
        if (level == 0 || AudioMixer.StartSample(sound, false) is not { } offset) return;
        int slot = AvailableVoice(settings.VoiceLimit);
        ref var voice = ref _voices[slot];
        if (voice.Order != 0)
        {
            // A distant or minor effect should not interrupt a louder or more important one.
            if (voice.Sound.Priority > sound.Priority || voice.Sound.Priority == sound.Priority && voice.Level > level)
            {
                Dropped++;
                return;
            }
            Stolen++;
            if (voice.Sound.Emitter is { } old) _emitterCounts[old]--;
        }
        voice = _host.Start(slot, sound.Clip, false, mix, offset) ? new(sound, level, ++_serial) : default;
        if (voice.Order != 0 && sound.Emitter is { } id) _emitterCounts[id] = _emitterCounts.GetValueOrDefault(id) + 1;
    }

    private void AdvanceLoops(AudioMixer settings, AudioListener listener, AudioLoops wanted)
    {
        // Stop loops the game no longer wants. Their slots stay fading until the next tick.
        int released = 0;
        for (int i = 0; i < _loops.Length; i++)
        {
            ref var loop = ref _loops[i];
            if (loop.Key == null || wanted.Contains(loop.Key)) continue;
            if (loop.Playing)
            {
                _host.Stop(MaxVoices + i);
                released |= 1 << i;
            }
            loop = default;
        }

        for (int n = 0; n < wanted.Count; n++)
        {
            var (key, sound) = wanted[n];
            var mix = settings.Mix(sound, listener);
            int offset = AudioMixer.StartSample(sound, true)!.Value;
            int index = LoopSlot(key, released);
            ref var loop = ref _loops[index];
            int slot = MaxVoices + index;
            if (loop.Key != null && !ReferenceEquals(loop.Sound.Clip, sound.Clip) && loop.Playing)
            {
                // A new clip under the same key restarts the voice.
                _host.Stop(slot);
                loop.Playing = false;
            }
            loop.Key = key;
            loop.Sound = sound;
            // An active loop keeps its phase even while silent. A muted or interrupted host
            // reports false, and the loop restarts once the host can play again.
            if (loop.Playing && _host.Update(slot, mix)) continue;
            loop.Playing = (mix.Left > 0 || mix.Right > 0) && _host.Start(slot, sound.Clip, true, mix, offset);
        }
    }

    private int LoopSlot(string key, int released)
    {
        int free = -1, fading = -1;
        for (int i = 0; i < _loops.Length; i++)
        {
            if (_loops[i].Key == key) return i;
            if (_loops[i].Key != null) continue;
            if ((released & 1 << i) == 0) free = free < 0 ? i : free;
            else fading = fading < 0 ? i : fading;
        }
        // Prefer a quiet slot, so a new loop does not cut off one that is still fading out.
        return free >= 0 ? free : fading;
    }

    // A free slot, or the one to steal: lowest priority, then quietest, then oldest.
    private int AvailableVoice(int limit)
    {
        int best = 0;
        for (int i = 0; i < limit; i++)
        {
            ref var voice = ref _voices[i];
            if (voice.Order == 0) return i;
            ref var current = ref _voices[best];
            if (voice.Sound.Priority < current.Sound.Priority ||
                voice.Sound.Priority == current.Sound.Priority &&
                (voice.Level < current.Level || voice.Level == current.Level && voice.Order < current.Order)) best = i;
        }
        return best;
    }
}
