using System.Numerics;

namespace Mantis.Game;

public enum AudioGroup { Effects, Ambience, Music, Dialogue, UI }

/// <summary>World-space listening position and the direction of the listener's right ear.</summary>
public readonly record struct AudioListener(Vector3 Position, Vector3 Right);

/// <summary>A mono effect. Omit Position for a centered sound independent of listener movement.</summary>
public readonly record struct SpatialSound(SoundClip Clip, Vector3? Position = null, float Volume = 1,
    float ReferenceDistance = 1, float MaxDistance = 50, AudioGroup Group = AudioGroup.Effects);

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
/// Called by a playback host after each live or replay tick. The host replaces a voice on Start,
/// and returns false from Update when that voice has finished or stopped.
/// </summary>
public sealed class AudioPlayer
{
    public const int VoiceLimit = 16;
    public delegate bool Start(int slot, float[] samples, float left, float right);
    public delegate bool Update(int slot, float left, float right);
    private readonly Start _start;
    private readonly Update _update;
    private readonly Voice[] _voices = new Voice[VoiceLimit];
    private long _serial;

    private record struct Voice(SpatialSound Sound, float Level, long Order);

    public AudioPlayer(Start start, Update update)
    {
        _start = start;
        _update = update;
    }

    public void Advance(Game game)
    {
        var listener = game.Listener;
        for (int i = 0; i < _voices.Length; i++)
        {
            ref var voice = ref _voices[i];
            if (voice.Order == 0) continue;
            var (left, right) = game.Audio.Gains(voice.Sound, listener);
            if (!_update(i, left, right)) voice = default;
            else voice.Level = left * left + right * right;
        }

        foreach (var item in game.Events)
        {
            if (game.SpatialSoundFor(item) is not { } sound) continue;
            var (left, right) = game.Audio.Gains(sound, listener);
            float level = left * left + right * right;
            if (level == 0) continue;
            int slot = AvailableVoice();
            ref var voice = ref _voices[slot];
            // A distant effect should not interrupt a louder one.
            if (voice.Level > level) continue;
            voice = _start(slot, sound.Clip.Samples, left, right) ? new(sound, level, ++_serial) : default;
        }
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
