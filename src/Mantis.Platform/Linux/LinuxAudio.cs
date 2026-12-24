using System.Runtime.InteropServices;

namespace Mantis.Platform.Linux;

/// <summary>PulseAudio's simple API, which PipeWire also serves through pipewire-pulse.</summary>
internal sealed unsafe partial class PulseOutput : ThreadedOutput
{
    private const string Lib = "libpulse-simple.so.0";
    private nint _stream;

    [StructLayout(LayoutKind.Sequential)]
    private struct SampleSpec
    {
        public int Format;
        public uint Rate;
        public byte Channels;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BufferAttr
    {
        public uint MaxLength, TargetLength, Prebuffer, MinimumRequest, FragmentSize;
    }

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint pa_simple_new(nint server, string name, int direction, nint device, string streamName,
        SampleSpec* spec, nint map, BufferAttr* attributes, int* error);

    [LibraryImport(Lib)] private static partial int pa_simple_write(nint stream, void* data, nuint bytes, int* error);
    [LibraryImport(Lib)] private static partial void pa_simple_free(nint stream);

    private PulseOutput(nint stream, int sampleRate, int channels, AudioMixer mixer, Action lost)
        : base(sampleRate, channels, mixer, "Mantis PulseAudio", lost: lost)
    {
        _stream = stream;
        Start();
    }

    public static PulseOutput? Create(int sampleRate, int channels, AudioMixer mixer, Action lost)
    {
        const int PlaybackDirection = 1, Float32LE = 5;
        uint block = (uint)(AudioDevice.BlockFrames * channels * sizeof(float));
        var spec = new SampleSpec { Format = Float32LE, Rate = (uint)sampleRate, Channels = (byte)channels };
        // Ask for about three blocks of latency. The server may round it.
        var attributes = new BufferAttr
        {
            MaxLength = uint.MaxValue, TargetLength = block * 3, Prebuffer = uint.MaxValue,
            MinimumRequest = block, FragmentSize = uint.MaxValue
        };
        int error;
        string name = Path.GetFileNameWithoutExtension(Environment.ProcessPath) is { Length: > 0 } process ? process : "Mantis";
        nint stream = pa_simple_new(0, name, PlaybackDirection, 0, "Game audio", &spec, 0, &attributes, &error);
        return stream == 0 ? null : new PulseOutput(stream, sampleRate, channels, mixer, lost);
    }

    protected override bool Write(float[] block)
    {
        int error;
        fixed (float* data = block)
            return pa_simple_write(_stream, data, (nuint)(block.Length * sizeof(float)), &error) == 0;
    }

    protected override void Close()
    {
        if (_stream != 0) pa_simple_free(_stream);
        _stream = 0;
    }
}

/// <summary>ALSA's default PCM, for systems without a sound server.</summary>
internal sealed unsafe partial class AlsaOutput : ThreadedOutput
{
    private const string Lib = "libasound.so.2";
    private nint _pcm;

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int snd_pcm_open(out nint pcm, string name, int stream, int mode);

    [LibraryImport(Lib)]
    private static partial int snd_pcm_set_params(nint pcm, int format, int access, uint channels, uint rate,
        int softResample, uint latencyMicroseconds);

    [LibraryImport(Lib)] private static partial nint snd_pcm_writei(nint pcm, void* buffer, nuint frames);
    [LibraryImport(Lib)] private static partial int snd_pcm_recover(nint pcm, int error, int silent);
    [LibraryImport(Lib)] private static partial int snd_pcm_close(nint pcm);

    private AlsaOutput(nint pcm, int sampleRate, int channels, AudioMixer mixer, Action lost)
        : base(sampleRate, channels, mixer, "Mantis ALSA", lost: lost)
    {
        _pcm = pcm;
        Start();
    }

    public static AlsaOutput? Create(int sampleRate, int channels, AudioMixer mixer, Action lost)
    {
        const int Playback = 0, FloatLE = 14, InterleavedAccess = 3;
        if (snd_pcm_open(out nint pcm, "default", Playback, 0) < 0) return null;
        uint latency = (uint)(3_000_000L * AudioDevice.BlockFrames / sampleRate);
        if (snd_pcm_set_params(pcm, FloatLE, InterleavedAccess, (uint)channels, (uint)sampleRate, 1, latency) < 0)
        {
            snd_pcm_close(pcm);
            return null;
        }
        return new AlsaOutput(pcm, sampleRate, channels, mixer, lost);
    }

    protected override bool Write(float[] block)
    {
        int frames = block.Length / Channels, written = 0;
        fixed (float* data = block)
            while (written < frames)
            {
                nint n = snd_pcm_writei(_pcm, data + written * Channels, (nuint)(frames - written));
                if (n < 0)
                {
                    // Recover from underruns and suspends. Anything else ends playback.
                    const int BrokenPipe = -32;
                    if (n == BrokenPipe) Underrun();
                    if (snd_pcm_recover(_pcm, (int)n, 1) < 0) return false;
                    continue;
                }
                written += (int)n;
            }
        return true;
    }

    protected override void Close()
    {
        if (_pcm != 0) snd_pcm_close(_pcm);
        _pcm = 0;
    }
}
