using System.Diagnostics;

namespace Mantis.Platform;

/// <summary>Fill interleaved 32-bit float frames. Runs on an audio thread while holding <see cref="AudioDevice.Sync"/>.</summary>
public delegate void AudioMixer(Span<float> interleaved);

/// <summary>
/// A float32 output stream to the default device. Windows uses WASAPI in shared mode, macOS uses an
/// AudioQueue, as iOS does, Android uses AAudio and Linux tries PulseAudio (including PipeWire's server) and then ALSA. Set
/// <c>MANTIS_AUDIO_DRIVER</c> to <c>dummy</c> to consume audio in real time without a device, to <c>none</c> for
/// no audio or to one driver name to skip the others. When the device goes away, as when headphones are unplugged,
/// the stream moves to the new default device. Until there is one it keeps mixing in real time without playing, so
/// that a sound ends when it should.
/// </summary>
public sealed class AudioDevice : IDisposable
{
    /// <summary>Frames per mixed block. About 21 ms at 24 kHz.</summary>
    internal const int BlockFrames = 512;

    // How long to wait between tries to open a device again. A device that keeps failing keeps the pause it reached.
    private static readonly TimeSpan FirstPause = TimeSpan.FromSeconds(.25), LongestPause = TimeSpan.FromSeconds(4), Steady = TimeSpan.FromSeconds(10);

    internal delegate (AudioOutput Output, string Driver)? Opener(AudioMixer mixer, Action lost);

    // Guards the output and the recovery thread. Never held while mixing.
    private readonly object _gate = new();
    private readonly AudioMixer _mixer;
    private readonly Opener _opener;
    private readonly AudioClock _clock;
    private AudioOutput? _output;
    private Thread? _recovery;
    private string _driver = "";
    private TimeSpan _pause, _opened;
    private int _pastUnderruns, _reopened;
    private volatile bool _disposed;

    internal AudioDevice(int sampleRate, int channels, AudioMixer mixer, Opener opener, AudioClock? clock = null)
    {
        (SampleRate, Channels, _opener, _clock) = (sampleRate, channels, opener, clock ?? AudioClock.System);
        _mixer = interleaved =>
        {
            lock (Sync) mixer(interleaved);
        };
    }

    /// <summary>The driver in use, such as wasapi, coreaudio, aaudio, pulseaudio, alsa or dummy.</summary>
    public string Driver => _driver;
    public int SampleRate { get; }
    public int Channels { get; }

    /// <summary>Hold this lock while changing state that the mixer reads.</summary>
    public object Sync { get; } = new();

    /// <summary>
    /// Times the device ran short of samples: a driver-reported underrun, or a mix that took longer than the
    /// audio it produced, which leaves the device nothing to play.
    /// </summary>
    public int Underruns => Volatile.Read(ref _pastUnderruns) + (Volatile.Read(ref _output)?.Underruns ?? 0);

    /// <summary>Times the stream moved to a new device because the one it played on went away or stopped being the default.</summary>
    public int Reopened => Volatile.Read(ref _reopened);

    /// <summary>Open and start the default output, or return null when no device is available.</summary>
    public static AudioDevice? Open(int sampleRate, int channels, AudioMixer mixer)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sampleRate, 8000);
        ArgumentOutOfRangeException.ThrowIfLessThan(channels, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(channels, 8);
        ArgumentNullException.ThrowIfNull(mixer);
        var device = new AudioDevice(sampleRate, channels, mixer, (mix, lost) => OpenDefault(sampleRate, channels, mix, lost));
        return device.Start() ? device : null;
    }

    private static (AudioOutput, string)? OpenDefault(int sampleRate, int channels, AudioMixer mixer, Action lost)
    {
        string? wanted = Environment.GetEnvironmentVariable("MANTIS_AUDIO_DRIVER") is { Length: > 0 } name
            ? name.ToLowerInvariant() : null;
        if (wanted == "none") return null;
        string[] drivers = wanted != null ? [wanted] :
            OperatingSystem.IsWindows() ? ["wasapi"] :
            OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() ? ["coreaudio"] :
            OperatingSystem.IsAndroid() ? ["aaudio"] :
            OperatingSystem.IsLinux() ? ["pulseaudio", "alsa"] : [];
        foreach (string driver in drivers)
        {
            AudioOutput? output;
            try
            {
                output = driver switch
                {
                    "dummy" => new DummyOutput(sampleRate, channels, mixer),
                    "wasapi" when OperatingSystem.IsWindows() => Windows.WasapiOutput.Create(sampleRate, channels, mixer, lost),
                    "coreaudio" when OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() => MacOS.AudioQueueOutput.Create(sampleRate, channels, mixer),
                    "aaudio" when OperatingSystem.IsAndroid() => AAudioOutput.Create(sampleRate, channels, mixer, lost),
                    "pulseaudio" when OperatingSystem.IsLinux() => Linux.PulseOutput.Create(sampleRate, channels, mixer, lost),
                    "alsa" when OperatingSystem.IsLinux() => Linux.AlsaOutput.Create(sampleRate, channels, mixer, lost),
                    _ => null
                };
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
            {
                output = null;
            }
            if (output != null) return (output, driver);
        }
        return null;
    }

    internal bool Start()
    {
        lock (_gate) return TryOpen();
    }

    private bool TryOpen()
    {
        if (_opener(_mixer, Lost) is not { } opened) return false;
        _opened = _clock.Now;
        _driver = opened.Driver;
        Volatile.Write(ref _output, opened.Output);
        return true;
    }

    // An output calls this from its own thread as the last thing it does, and never twice.
    private void Lost()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _recovery = new Thread(Recover) { IsBackground = true, Name = "Mantis audio recovery" };
            _recovery.Start();
        }
    }

    private void Recover()
    {
        lock (_gate)
        {
            if (_disposed || _output == null) return;
            _output.Dispose();
            Volatile.Write(ref _pastUnderruns, _pastUnderruns + _output.Underruns);
            Volatile.Write(ref _output, null);
            if (_clock.Now - _opened > Steady) _pause = TimeSpan.Zero;
        }
        var unheard = new float[BlockFrames * Channels];
        TimeSpan mixed = _clock.Now;
        while (true)
        {
            // Voices go on in silence until the next try.
            for (TimeSpan until = _clock.Now + _pause; _clock.Now < until && !_disposed;)
            {
                _mixer(unheard);
                mixed += TimeSpan.FromSeconds((double)BlockFrames / SampleRate);
                if (mixed > _clock.Now) _clock.Sleep(mixed - _clock.Now);
            }
            _pause = _pause == TimeSpan.Zero ? FirstPause : _pause * 2 < LongestPause ? _pause * 2 : LongestPause;
            lock (_gate)
            {
                if (_disposed) return;
                if (!TryOpen()) continue;
                Interlocked.Increment(ref _reopened);
                return;
            }
        }
    }

    public void Dispose()
    {
        AudioOutput? output;
        Thread? recovery;
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            (output, recovery) = (_output, _recovery);
        }
        // Outside the lock, because an output that is lost at this moment waits for it.
        output?.Dispose();
        recovery?.Join(2000);
    }
}

/// <summary>The time an output measures its mixer against. A test replaces it, so that a busy computer cannot make a block late.</summary>
internal class AudioClock
{
    public static readonly AudioClock System = new();
    public virtual TimeSpan Now => Stopwatch.GetElapsedTime(0);
    public virtual void Sleep(TimeSpan time) => Thread.Sleep(time);
}

/// <summary>A running output. Subclasses call <see cref="Mix"/> from their device thread.</summary>
internal abstract class AudioOutput(int sampleRate, int channels, AudioMixer mixer, AudioClock? clock = null) : IDisposable
{
    public int SampleRate { get; } = sampleRate;
    public int Channels { get; } = channels;
    protected AudioClock Clock { get; } = clock ?? AudioClock.System;
    private int _underruns;
    private bool _warm;
    public int Underruns => Volatile.Read(ref _underruns);

    protected void Mix(Span<float> interleaved)
    {
        TimeSpan start = Clock.Now;
        mixer(interleaved);
        // A block that took longer to mix than to play has starved the device, whatever its buffering.
        double seconds = (Clock.Now - start).TotalSeconds;
        // The first block compiles the mixer and plays before the device has started its clock.
        if (_warm && seconds > (double)interleaved.Length / Channels / SampleRate) Underrun();
        _warm = true;
    }

    /// <summary>Count one underrun, from the driver or from a late mix.</summary>
    protected void Underrun() => Interlocked.Increment(ref _underruns);

    public abstract void Dispose();
}

/// <summary>An output that runs a blocking write loop on its own thread.</summary>
internal abstract class ThreadedOutput : AudioOutput
{
    private readonly Action? _lost;
    private readonly Thread _thread;
    private volatile bool _stopping;

    protected ThreadedOutput(int sampleRate, int channels, AudioMixer mixer, string name, AudioClock? clock = null, Action? lost = null)
        : base(sampleRate, channels, mixer, clock)
    {
        _lost = lost;
        _thread = new Thread(Run) { IsBackground = true, Name = name, Priority = ThreadPriority.AboveNormal };
    }

    protected void Start() => _thread.Start();

    private void Run()
    {
        var block = new float[AudioDevice.BlockFrames * Channels];
        while (!_stopping)
        {
            Mix(block);
            if (Write(block)) continue;
            if (!_stopping) _lost?.Invoke();
            return;
        }
    }

    /// <summary>Write one block, blocking while the device buffer is full. Return false on a fatal error.</summary>
    protected abstract bool Write(float[] block);

    protected abstract void Close();

    public override void Dispose()
    {
        if (_stopping) return;
        _stopping = true;
        if (_thread.IsAlive) _thread.Join(2000);
        Close();
    }
}

/// <summary>Consumes mixed blocks at the real-time rate and discards them.</summary>
internal sealed class DummyOutput : ThreadedOutput
{
    private readonly TimeSpan _start;
    private long _frames;

    public DummyOutput(int sampleRate, int channels, AudioMixer mixer, AudioClock? clock = null)
        : base(sampleRate, channels, mixer, "Mantis dummy audio", clock)
    {
        _start = Clock.Now;
        Start();
    }

    private double Elapsed => (Clock.Now - _start).TotalSeconds;

    protected override bool Write(float[] block)
    {
        _frames += block.Length / Channels;
        double ahead = (double)_frames / SampleRate - Elapsed;
        if (ahead > 0) Clock.Sleep(TimeSpan.FromSeconds(ahead));
        else if (ahead < -(double)AudioDevice.BlockFrames / SampleRate)
        {
            // A real device would have played silence. Count it and continue from the clock.
            Underrun();
            _frames = (long)(Elapsed * SampleRate);
        }
        return true;
    }

    protected override void Close() { }
}
