using Mantis.Game;
using Mantis.Platform;

namespace Mantis.Native;

/// <summary>
/// Plays the shared <see cref="SoundMixer"/> on the default output device in stereo at the given
/// rate, 48 kHz by default. The device opens on the first voice, so a silent project never opens
/// one. Use and dispose on the host thread before destroying the host. Drive it with
/// <c>new AudioPlayer(audio)</c>.
/// </summary>
public sealed class NativeAudio(int sampleRate = NativeAudio.DefaultRate, int slots = AudioPlayer.SlotCount) : IAudioHost, IDisposable
{
    public const int DefaultRate = 48_000;
    private readonly SoundMixer _mixer = new(sampleRate, slots);
    private readonly object _quiet = new();
    private AudioDevice? _device;
    private bool _attempted;
    private long _retry;
    private int _taken, _pastUnderruns, _pastReopened;
    private bool _suspended;
    private WaveRecorder? _recorder;

    public bool Muted { get; private set; }
    public int ClipsQueued { get { lock (Sync) return _mixer.ClipsStarted; } }
    public int LoopsStarted { get { lock (Sync) return _mixer.LoopsStarted; } }
    public int SampleRate => _mixer.SampleRate;
    /// <summary>Times the device ran short of samples, from the driver or a late mix. Zero before it opens.</summary>
    public int Underruns => _pastUnderruns + (_device?.Underruns ?? 0);
    /// <summary>Times the sound moved to another device, because the one it played on was unplugged or stopped being the default.</summary>
    public int Reopened => _pastReopened + (_device?.Reopened ?? 0);
    public string? Driver => _device?.Driver;
    /// <summary>Errors that silenced a voice, bypassed an effect or stopped a recording instead of ending the game.</summary>
    public int Faults => _mixer.Faults;

    /// <summary>Take the oldest unread error. Poll it from the host thread, which costs one read while nothing failed.</summary>
    public bool TryTakeFault(out AudioFault fault)
    {
        fault = default;
        if (_mixer.Faults == _taken) return false;
        lock (Sync)
        {
            if (_mixer.TryTakeFault(out fault)) return true;
            _taken = _mixer.Faults;
            return false;
        }
    }

    // Before the device opens nothing else touches the mixer, but a lock keeps the rules simple.
    private object Sync => _device?.Sync ?? _quiet;

    private void Open()
    {
        // Missing audio does not prevent play. On Windows a computer without a device can get one later, and looking
        // for it costs little.
        _attempted = true;
        _retry = OperatingSystem.IsWindows() ? Environment.TickCount64 + 5000 : long.MaxValue;
        _device = AudioDevice.Open(_mixer.SampleRate, 2, Fill);
    }

    // The device holds its lock. Mix only the requested frames, with no allocation or calls into
    // gameplay code. The platform layer converts to the device's own format when it must.
    private void Fill(Span<float> output) => _mixer.Mix(output);

    public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset)
    {
        if (Muted) return false;
        if (!_attempted || _device == null && Environment.TickCount64 >= _retry) Open();
        if (_device == null) return false;
        // Decode a short recording before taking the lock, so the audio thread never waits on it.
        if (!clip.Streamed) _ = clip.Samples;
        lock (Sync) return _mixer.Start(slot, clip, loop, mix, offset);
    }

    public bool Update(int slot, VoiceMix mix)
    {
        if (_device == null) return false;
        lock (Sync) return _mixer.Update(slot, mix);
    }

    /// <summary>Fade one voice to silence over the next mixed block, then free its slot.</summary>
    public void Stop(int slot)
    {
        if (_device == null) return;
        lock (Sync) _mixer.Stop(slot);
    }

    public void Configure(Mantis.Game.AudioMixer settings)
    {
        lock (Sync) _mixer.Configure(settings);
    }

    /// <summary>Fade out every loop while playback holds a tick. The next played tick restarts them.</summary>
    public void HoldLoops()
    {
        lock (Sync) _mixer.HoldLoops();
    }

    /// <summary>
    /// Write everything the device plays from now on to a new 32-bit float stereo WAV file, until
    /// disposal or <see cref="StopRecording"/>.
    /// </summary>
    public void Record(string path)
    {
        var recorder = WaveRecorder.Create(path, _mixer.SampleRate);
        lock (Sync)
        {
            _recorder?.Dispose();
            _mixer.Capture = _recorder = recorder;
        }
    }

    public void StopRecording()
    {
        lock (Sync) CloseRecorder();
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        if (Muted) Stop();
    }

    /// <summary>
    /// Give the device back while nobody can hear the game, as when a phone shows another app. What plays stands still
    /// and goes on after <see cref="Resume"/>.
    /// </summary>
    public void Suspend()
    {
        if (_device is not { } device) return;
        _suspended = true;
        (_pastUnderruns, _pastReopened) = (Underruns, Reopened);
        _device = null;
        device.Dispose();
    }

    public void Resume()
    {
        if (!_suspended) return;
        _suspended = false;
        Open();
    }

    /// <summary>Silence every voice and effect tail at once, such as after a seek.</summary>
    public void Stop()
    {
        lock (Sync) _mixer.Stop();
    }

    public void Dispose()
    {
        (_attempted, _retry) = (true, long.MaxValue);
        _device?.Dispose();
        _device = null;
        _mixer.Stop();
        CloseRecorder();
    }

    private void CloseRecorder()
    {
        // The mixer lets go of a recording that failed, such as on a full disk. Finishing it can fail again.
        bool failed = _recorder != null && _mixer.Capture == null;
        _mixer.Capture = null;
        try { _recorder?.Dispose(); }
        catch (IOException) when (failed) { }
        _recorder = null;
    }
}
