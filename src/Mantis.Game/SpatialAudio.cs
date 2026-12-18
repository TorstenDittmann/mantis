using System.Numerics;

namespace Mantis.Game;

public enum AudioGroup { Effects, Ambience, Music, Dialogue, UI }

/// <summary>World-space listening position and the direction of the listener's right ear.</summary>
public readonly record struct AudioListener(Vector3 Position, Vector3 Right);

/// <summary>
/// A mono effect. Omit Position for a centered sound independent of listener movement. Pitch is a
/// playback rate from 1/8 to 8: 2 plays an octave higher and twice as fast.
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
}

/// <summary>Stereo gains and playback rate for one host voice.</summary>
public readonly record struct VoiceMix(float Left, float Right, float Pitch = 1);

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

/// <summary>Shared stereo gain law for native and web audio.</summary>
public sealed class AudioMixer
{
    private readonly float[] _groups = [1, 1, 1, 1, 1];
    private float _master = 1;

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
    /// The first sample a voice plays for <see cref="SpatialSound.StartOffset"/>, wrapped into a loop's
    /// cycle. Returns null for a one-shot that would start past its end.
    /// </summary>
    public static int? StartSample(SpatialSound sound, bool loop)
    {
        ArgumentNullException.ThrowIfNull(sound.Clip);
        float seconds = sound.StartOffset;
        if (!(float.IsFinite(seconds) && seconds >= 0))
            throw new ArgumentOutOfRangeException(nameof(sound), "Start offset must be finite and not negative.");
        int length = sound.Clip.Samples.Length;
        double sample = Math.Round((double)seconds * SoundClip.SampleRate);
        if (loop) return (int)(sample % length);
        return sample < length ? (int)sample : null;
    }

    /// <summary>Stereo gains and validated pitch for a sound.</summary>
    public VoiceMix Mix(SpatialSound sound, AudioListener listener)
    {
        var (left, right) = Gains(sound, listener);
        return new(left, right, Pitch(sound));
    }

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
/// Called by a playback host after each live or replay tick. One-shot event voices use slots
/// 0 to <see cref="VoiceLimit"/> - 1 and loops use the slots after them, up to
/// <see cref="SlotCount"/>. The host replaces a voice on Start, returns false from Update when
/// that voice has finished or stopped, and fades a voice out on Stop. Every command derives from
/// game state and events, so the same replay sends the same commands in the same order.
/// </summary>
public sealed class AudioPlayer
{
    public const int VoiceLimit = 16;
    public const int LoopLimit = AudioLoops.Limit;
    public const int SlotCount = VoiceLimit + LoopLimit;
    public delegate bool Start(int slot, float[] samples, float left, float right);
    public delegate bool Update(int slot, float left, float right);
    public delegate bool StartVoice(int slot, float[] samples, bool loop, VoiceMix mix);
    /// <summary>Start a voice at sample offset, which is always less than the sample count.</summary>
    public delegate bool StartVoiceAt(int slot, float[] samples, bool loop, VoiceMix mix, int offset);
    public delegate bool UpdateVoice(int slot, VoiceMix mix);
    public delegate void StopVoice(int slot);
    private readonly StartVoiceAt _start;
    private readonly UpdateVoice _update;
    private readonly StopVoice _stop;
    private readonly Voice[] _voices = new Voice[VoiceLimit];
    private readonly Loop[] _loops = new Loop[LoopLimit];
    private readonly AudioLoops _wanted = new();
    private long _serial;

    private record struct Voice(SpatialSound Sound, float Level, long Order);
    private record struct Loop(string? Key, SpatialSound Sound, bool Playing);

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

    public AudioPlayer(StartVoiceAt start, UpdateVoice update, StopVoice stop)
    {
        _start = start;
        _update = update;
        _stop = stop;
    }

    public void Advance(Game game)
    {
        var listener = game.Listener;
        for (int i = 0; i < _voices.Length; i++)
        {
            ref var voice = ref _voices[i];
            if (voice.Order == 0) continue;
            var mix = game.Audio.Mix(voice.Sound, listener);
            if (!_update(i, mix)) voice = default;
            else voice.Level = mix.Left * mix.Left + mix.Right * mix.Right;
        }

        AdvanceLoops(game, listener);

        foreach (var item in game.Events)
        {
            if (game.SpatialSoundFor(item) is not { } sound) continue;
            var mix = game.Audio.Mix(sound, listener);
            float level = mix.Left * mix.Left + mix.Right * mix.Right;
            if (level == 0 || AudioMixer.StartSample(sound, false) is not { } offset) continue;
            int slot = AvailableVoice();
            ref var voice = ref _voices[slot];
            // A distant effect should not interrupt a louder one.
            if (voice.Level > level) continue;
            voice = _start(slot, sound.Clip.Samples, false, mix, offset) ? new(sound, level, ++_serial) : default;
        }
    }

    private void AdvanceLoops(Game game, AudioListener listener)
    {
        _wanted.Clear();
        game.Loops(_wanted);

        // Stop loops the game no longer wants. Their slots stay fading until the next tick.
        int released = 0;
        for (int i = 0; i < _loops.Length; i++)
        {
            ref var loop = ref _loops[i];
            if (loop.Key == null || _wanted.Contains(loop.Key)) continue;
            if (loop.Playing)
            {
                _stop(VoiceLimit + i);
                released |= 1 << i;
            }
            loop = default;
        }

        for (int n = 0; n < _wanted.Count; n++)
        {
            var (key, sound) = _wanted[n];
            var mix = game.Audio.Mix(sound, listener);
            int offset = AudioMixer.StartSample(sound, true)!.Value;
            int index = LoopSlot(key, released);
            ref var loop = ref _loops[index];
            int slot = VoiceLimit + index;
            if (loop.Key != null && !ReferenceEquals(loop.Sound.Clip, sound.Clip) && loop.Playing)
            {
                // A new clip under the same key restarts the voice.
                _stop(slot);
                loop.Playing = false;
            }
            loop.Key = key;
            loop.Sound = sound;
            // An active loop keeps its phase even while silent. A muted or interrupted host
            // reports false, and the loop restarts once the host can play again.
            if (loop.Playing && _update(slot, mix)) continue;
            loop.Playing = (mix.Left > 0 || mix.Right > 0) && _start(slot, sound.Clip.Samples, true, mix, offset);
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

    private int AvailableVoice()
    {
        int best = 0;
        for (int i = 0; i < _voices.Length; i++)
        {
            ref var voice = ref _voices[i];
            if (voice.Order == 0) return i;
            if (voice.Level < _voices[best].Level ||
                voice.Level == _voices[best].Level && voice.Order < _voices[best].Order) best = i;
        }
        return best;
    }
}
