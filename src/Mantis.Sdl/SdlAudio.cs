using System.Runtime.InteropServices;
using static SDL3.SDL;

namespace Mantis.Sdl;

/// <summary>Optional stereo effects. Use and dispose on the host thread before destroying the SDL host.</summary>
public sealed class SdlAudio(int sampleRate, int voiceLimit = 16) : IDisposable
{
    private struct Voice
    {
        public float[]? Samples;
        public int Offset;
        public float Left, Right, TargetLeft, TargetRight;
    }

    private readonly Voice[] _voices = new Voice[voiceLimit > 0 ? voiceLimit :
        throw new ArgumentOutOfRangeException(nameof(voiceLimit))];
    private readonly float[] _stereo = new float[2048];
    private AudioStreamCallback? _fill;
    private nint _stream;
    private bool _attempted, _initialized;
    private int _next;

    public bool Muted { get; private set; }
    public int ClipsQueued { get; private set; }
    public string? Driver { get; private set; }

    private void Open()
    {
        // A silent project never opens a device. Missing audio does not prevent play.
        _attempted = true;
        _initialized = InitSubSystem(InitFlags.Audio);
        if (!_initialized) return;
        var spec = new AudioSpec
        {
            Format = BitConverter.IsLittleEndian ? AudioFormat.AudioF32LE : AudioFormat.AudioF32BE,
            Channels = 2,
            Freq = sampleRate
        };
        _fill = Fill;
        _stream = OpenAudioDeviceStream(AudioDeviceDefaultPlayback, in spec, _fill, nint.Zero);
        if (_stream == 0) return;
        if (ResumeAudioStreamDevice(_stream)) Driver = GetCurrentAudioDriver();
        else
        {
            DestroyAudioStream(_stream);
            _stream = 0;
        }
    }

    // SDL holds the stream lock. Mix only the requested frames, with no allocation or calls
    // into gameplay code. SDL handles resampling to the actual device format.
    private void Fill(nint userData, nint stream, int additional, int total)
    {
        while (additional > 0)
        {
            int frames = Math.Min(_stereo.Length / 2, 1 + (additional - 1) / (2 * sizeof(float)));
            var output = _stereo.AsSpan(0, frames * 2);
            output.Clear();
            bool active = false;
            foreach (ref var voice in _voices.AsSpan())
            {
                if (voice.Samples is not { } samples) continue;
                active = true;
                int count = Math.Min(frames, samples.Length - voice.Offset);
                float dl = (voice.TargetLeft - voice.Left) / frames, dr = (voice.TargetRight - voice.Right) / frames;
                for (int i = 0; i < count; i++)
                {
                    float value = samples[voice.Offset++];
                    output[2 * i] += value * voice.Left;
                    output[2 * i + 1] += value * voice.Right;
                    voice.Left += dl;
                    voice.Right += dr;
                }
                voice.Left = voice.TargetLeft;
                voice.Right = voice.TargetRight;
                if (voice.Offset == samples.Length) voice = default;
            }
            if (!active) return;
            for (int i = 0; i < output.Length; i++) output[i] = Math.Clamp(output[i], -1, 1);
            var pcm = MemoryMarshal.AsBytes(output);
            if (!PutAudioStreamData(stream, pcm, pcm.Length)) return;
            additional -= pcm.Length;
        }
    }

    public void Play(ReadOnlySpan<float> samples)
    {
        if (Muted || samples.IsEmpty) return;
        Start(_next, samples.ToArray(), 1, 1);
        _next = (_next + 1) % _voices.Length;
    }

    /// <summary>Start an immutable mono buffer in a slot with independent stereo gains.</summary>
    public bool Start(int slot, float[] samples, float left, float right)
    {
        if (Muted || samples.Length == 0) return false;
        if (!_attempted) Open();
        if (_stream == 0 || !LockAudioStream(_stream)) return false;
        try
        {
            _voices[slot] = new Voice
            {
                Samples = samples, Left = left, Right = right, TargetLeft = left, TargetRight = right
            };
            ClipsQueued++;
            return true;
        }
        finally { UnlockAudioStream(_stream); }
    }

    public bool Update(int slot, float left, float right)
    {
        if (_stream == 0 || !LockAudioStream(_stream)) return false;
        try
        {
            ref var voice = ref _voices[slot];
            if (voice.Samples == null) return false;
            voice.TargetLeft = left;
            voice.TargetRight = right;
            return true;
        }
        finally { UnlockAudioStream(_stream); }
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        if (Muted) Stop();
    }

    public void Stop()
    {
        if (_stream == 0 || !LockAudioStream(_stream)) return;
        try
        {
            Array.Clear(_voices);
            ClearAudioStream(_stream);
        }
        finally { UnlockAudioStream(_stream); }
    }

    public void Dispose()
    {
        _attempted = true;
        if (_stream != 0) DestroyAudioStream(_stream);
        GC.KeepAlive(_fill);
        _fill = null;
        if (_initialized) QuitSubSystem(InitFlags.Audio);
        _stream = 0;
        _initialized = false;
        Array.Clear(_voices);
    }
}
