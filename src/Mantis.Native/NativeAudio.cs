using Mantis.Platform;

namespace Mantis.Native;

/// <summary>
/// Optional stereo effects and loops. Use and dispose on the host thread before destroying the host.
/// Give voiceLimit as AudioPlayer.SlotCount to make room for loops.
/// </summary>
public sealed class NativeAudio(int sampleRate, int voiceLimit = 16) : IDisposable
{
    internal struct Voice
    {
        public float[]? Samples;
        public double Position;
        public bool Loop, Ending;
        public float Left, Right, TargetLeft, TargetRight, Pitch, TargetPitch;
    }

    private readonly Voice[] _voices = new Voice[voiceLimit > 0 ? voiceLimit :
        throw new ArgumentOutOfRangeException(nameof(voiceLimit))];
    private const int BlockSamples = 2048;
    private AudioDevice? _device;
    private bool _attempted;
    private int _next;

    public bool Muted { get; private set; }
    public int ClipsQueued { get; private set; }
    public int LoopsStarted { get; private set; }
    public string? Driver { get; private set; }

    private void Open()
    {
        // A silent project never opens a device. Missing audio does not prevent play.
        _attempted = true;
        _device = AudioDevice.Open(sampleRate, 2, Fill);
        Driver = _device?.Driver;
    }

    // The device holds its lock. Mix only the requested frames, with no allocation or calls
    // into gameplay code. The platform layer resamples to the actual device format.
    private void Fill(Span<float> output)
    {
        while (!output.IsEmpty)
        {
            var block = output[..Math.Min(output.Length, BlockSamples)];
            if (!MixInto(_voices, block))
            {
                output.Clear();
                return;
            }
            for (int i = 0; i < block.Length; i++) block[i] = Math.Clamp(block[i], -1, 1);
            output = output[block.Length..];
        }
    }

    /// <summary>
    /// Mix every voice into interleaved stereo. Gains and pitch move linearly across the block,
    /// so per-tick changes never click. Pitch reads between samples with linear interpolation.
    /// A stopped voice frees its slot once its gains have ramped to silence.
    /// </summary>
    internal static bool MixInto(Span<Voice> voices, Span<float> output)
    {
        output.Clear();
        int frames = output.Length / 2;
        bool active = false;
        foreach (ref var voice in voices)
        {
            if (voice.Samples is not { } samples) continue;
            active = true;
            float dl = (voice.TargetLeft - voice.Left) / frames, dr = (voice.TargetRight - voice.Right) / frames;
            float dp = (voice.TargetPitch - voice.Pitch) / frames;
            int length = samples.Length;
            double position = voice.Position;
            bool finished = false;
            for (int i = 0; i < frames; i++)
            {
                int index = (int)position;
                float fraction = (float)(position - index), value = samples[index];
                if (fraction != 0)
                {
                    int next = index + 1 < length ? index + 1 : voice.Loop ? 0 : -1;
                    value += fraction * ((next < 0 ? 0 : samples[next]) - value);
                }
                output[2 * i] += value * voice.Left;
                output[2 * i + 1] += value * voice.Right;
                voice.Left += dl;
                voice.Right += dr;
                voice.Pitch += dp;
                position += voice.Pitch;
                if (position >= length)
                {
                    if (!voice.Loop)
                    {
                        finished = true;
                        break;
                    }
                    position %= length;
                }
            }
            voice.Position = position;
            voice.Left = voice.TargetLeft;
            voice.Right = voice.TargetRight;
            voice.Pitch = voice.TargetPitch;
            if (finished || voice.Ending) voice = default;
        }
        return active;
    }

    public void Play(ReadOnlySpan<float> samples)
    {
        if (Muted || samples.IsEmpty) return;
        Start(_next, samples.ToArray(), 1, 1);
        _next = (_next + 1) % _voices.Length;
    }

    /// <summary>Start an immutable mono buffer in a slot with independent stereo gains.</summary>
    public bool Start(int slot, float[] samples, float left, float right) =>
        Start(slot, samples, false, left, right, 1);

    /// <summary>Start an immutable mono buffer, once or looping, with stereo gains and a playback rate.</summary>
    public bool Start(int slot, float[] samples, bool loop, float left, float right, float pitch) =>
        Start(slot, samples, loop, left, right, pitch, 0);

    /// <summary>Start a voice at a sample offset, such as a music layer that joins mid-phrase.</summary>
    public bool Start(int slot, float[] samples, bool loop, float left, float right, float pitch, int offset)
    {
        CheckPitch(pitch);
        if ((uint)offset >= (uint)samples.Length && samples.Length > 0)
            throw new ArgumentOutOfRangeException(nameof(offset), "Expected an offset inside the clip.");
        if (Muted || samples.Length == 0 || (uint)slot >= (uint)_voices.Length) return false;
        if (!_attempted) Open();
        if (_device == null) return false;
        lock (_device.Sync)
        {
            _voices[slot] = new Voice
            {
                Samples = samples, Position = offset, Loop = loop, Left = left, Right = right,
                TargetLeft = left, TargetRight = right, Pitch = pitch, TargetPitch = pitch
            };
            ClipsQueued++;
            if (loop) LoopsStarted++;
            return true;
        }
    }

    public bool Update(int slot, float left, float right)
    {
        if (_device == null || (uint)slot >= (uint)_voices.Length) return false;
        lock (_device.Sync)
        {
            ref var voice = ref _voices[slot];
            return voice.Samples != null && Retarget(ref voice, left, right, voice.TargetPitch);
        }
    }

    public bool Update(int slot, float left, float right, float pitch)
    {
        CheckPitch(pitch);
        if (_device == null || (uint)slot >= (uint)_voices.Length) return false;
        lock (_device.Sync)
        {
            ref var voice = ref _voices[slot];
            return voice.Samples != null && Retarget(ref voice, left, right, pitch);
        }
    }

    // The mixer resamples on the device thread. Reject rates it cannot step through safely.
    private static void CheckPitch(float pitch)
    {
        if (!(pitch is >= .125f and <= 8)) throw new ArgumentOutOfRangeException(nameof(pitch));
    }

    private static bool Retarget(ref Voice voice, float left, float right, float pitch)
    {
        if (voice.Ending) return false;
        voice.TargetLeft = left;
        voice.TargetRight = right;
        voice.TargetPitch = pitch;
        return true;
    }

    /// <summary>Fade one voice to silence over the next mixed block, then free its slot.</summary>
    public void Stop(int slot)
    {
        if (_device == null || (uint)slot >= (uint)_voices.Length) return;
        lock (_device.Sync)
        {
            ref var voice = ref _voices[slot];
            if (voice.Samples == null) return;
            voice.TargetLeft = voice.TargetRight = 0;
            voice.Ending = true;
        }
    }

    /// <summary>Fade out every loop while playback holds a tick. The next played tick restarts them.</summary>
    public void HoldLoops()
    {
        if (_device == null) return;
        lock (_device.Sync)
        {
            foreach (ref var voice in _voices.AsSpan())
                if (voice is { Samples: not null, Loop: true })
                {
                    voice.TargetLeft = voice.TargetRight = 0;
                    voice.Ending = true;
                }
        }
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        if (Muted) Stop();
    }

    public void Stop()
    {
        if (_device == null) return;
        lock (_device.Sync)
        {
            Array.Clear(_voices);
        }
    }

    public void Dispose()
    {
        _attempted = true;
        _device?.Dispose();
        _device = null;
        Array.Clear(_voices);
    }
}
