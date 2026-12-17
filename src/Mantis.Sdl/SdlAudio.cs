using System.Runtime.InteropServices;
using static SDL3.SDL;

namespace Mantis.Sdl;

/// <summary>Optional mono effects. Use and dispose on the SDL host thread, before disposing the host.</summary>
public sealed class SdlAudio(int sampleRate) : IDisposable
{
    private const int VoiceLimit = 8;
    private readonly List<nint> _streams = new(VoiceLimit);
    private uint _device;
    private bool _attempted, _initialized;
    private int _next;

    public bool Muted { get; private set; }
    public int ClipsQueued { get; private set; }
    public string? Driver { get; private set; }

    private void Open()
    {
        // A silent project never opens a device. If audio is unavailable, keep playing the game.
        _attempted = true;
        _initialized = InitSubSystem(InitFlags.Audio);
        if (!_initialized) return;
        _device = OpenAudioDevice(AudioDeviceDefaultPlayback, nint.Zero);
        if (_device == 0) return;

        var spec = new AudioSpec
        {
            Format = BitConverter.IsLittleEndian ? AudioFormat.AudioF32LE : AudioFormat.AudioF32BE,
            Channels = 1,
            Freq = sampleRate
        };
        // SDL handles conversion to the device rate and mixes the bound streams.
        for (int i = 0; i < VoiceLimit; i++)
        {
            nint stream = CreateAudioStream(spec, nint.Zero);
            if (stream == 0) break;
            if (!BindAudioStream(_device, stream))
            {
                DestroyAudioStream(stream);
                break;
            }
            _streams.Add(stream);
        }
        if (_streams.Count > 0) Driver = GetCurrentAudioDriver();
    }

    public void Play(ReadOnlySpan<float> samples)
    {
        if (Muted || samples.IsEmpty) return;
        if (!_attempted) Open();
        if (_streams.Count == 0) return;

        // Prefer an idle voice. On a burst, replace one effect instead of queuing late audio.
        for (int i = 0; i < _streams.Count && GetAudioStreamQueued(_streams[_next]) > 0; i++)
            _next = (_next + 1) % _streams.Count;
        nint stream = _streams[_next];
        _next = (_next + 1) % _streams.Count;
        ClearAudioStream(stream);
        var pcm = MemoryMarshal.AsBytes(samples);
        if (PutAudioStreamData(stream, pcm, pcm.Length) && FlushAudioStream(stream))
            ClipsQueued++;
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        if (Muted) Stop();
    }

    public void Stop()
    {
        foreach (nint stream in _streams) ClearAudioStream(stream);
    }

    public void Dispose()
    {
        _attempted = true;
        foreach (nint stream in _streams) DestroyAudioStream(stream);
        _streams.Clear();
        if (_device != 0) CloseAudioDevice(_device);
        if (_initialized) QuitSubSystem(InitFlags.Audio);
        _device = 0;
        _initialized = false;
    }
}
