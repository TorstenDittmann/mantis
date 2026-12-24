using System.Diagnostics;

namespace Mantis.Platform;

/// <summary>Fill interleaved 32-bit float frames. Runs on the device thread while holding <see cref="AudioDevice.Sync"/>.</summary>
public delegate void AudioMixer(Span<float> interleaved);

/// <summary>
/// A float32 output stream to the default device. Windows uses WASAPI in shared mode, macOS uses an
/// AudioQueue and Linux tries PulseAudio (including PipeWire's server) and then ALSA. Set
/// <c>MANTIS_AUDIO_DRIVER</c> to <c>dummy</c> to consume audio in real time without a device, to <c>none</c> for
/// no audio or to one driver name to skip the others.
/// </summary>
public sealed class AudioDevice : IDisposable
{
    /// <summary>Frames per mixed block. About 21 ms at 24 kHz.</summary>
    internal const int BlockFrames = 512;

    private readonly AudioOutput _output;

    private AudioDevice(AudioOutput output, string driver)
    {
        _output = output;
        Driver = driver;
    }

    /// <summary>The driver in use, such as wasapi, coreaudio, pulseaudio, alsa or dummy.</summary>
    public string Driver { get; }
    public int SampleRate => _output.SampleRate;
    public int Channels => _output.Channels;

    /// <summary>Hold this lock while changing state that the mixer reads.</summary>
    public object Sync => _output.Sync;

    /// <summary>
    /// Times the device ran short of samples: a driver-reported underrun, or a mix that took longer than the
    /// audio it produced, which leaves the device nothing to play.
    /// </summary>
    public int Underruns => _output.Underruns;

    /// <summary>Open and start the default output, or return null when no device is available.</summary>
    public static AudioDevice? Open(int sampleRate, int channels, AudioMixer mixer)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sampleRate, 8000);
        ArgumentOutOfRangeException.ThrowIfLessThan(channels, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(channels, 8);
        ArgumentNullException.ThrowIfNull(mixer);
        string? wanted = Environment.GetEnvironmentVariable("MANTIS_AUDIO_DRIVER") is { Length: > 0 } name
            ? name.ToLowerInvariant() : null;
        if (wanted == "none") return null;
        string[] drivers = wanted != null ? [wanted] :
            OperatingSystem.IsWindows() ? ["wasapi"] :
            OperatingSystem.IsMacOS() ? ["coreaudio"] :
            OperatingSystem.IsLinux() ? ["pulseaudio", "alsa"] : [];
        foreach (string driver in drivers)
        {
            AudioOutput? output;
            try
            {
                output = driver switch
                {
                    "dummy" => new DummyOutput(sampleRate, channels, mixer),
                    "wasapi" when OperatingSystem.IsWindows() => Windows.WasapiOutput.Create(sampleRate, channels, mixer),
                    "coreaudio" when OperatingSystem.IsMacOS() => MacOS.AudioQueueOutput.Create(sampleRate, channels, mixer),
                    "pulseaudio" when OperatingSystem.IsLinux() => Linux.PulseOutput.Create(sampleRate, channels, mixer),
                    "alsa" when OperatingSystem.IsLinux() => Linux.AlsaOutput.Create(sampleRate, channels, mixer),
                    _ => null
                };
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
            {
                output = null;
            }
            if (output != null) return new AudioDevice(output, driver);
        }
        return null;
    }

    public void Dispose() => _output.Dispose();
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
    public readonly object Sync = new();
    public int SampleRate { get; } = sampleRate;
    public int Channels { get; } = channels;
    protected AudioClock Clock { get; } = clock ?? AudioClock.System;
    private int _underruns;
    private bool _warm;
    public int Underruns => Volatile.Read(ref _underruns);

    protected void Mix(Span<float> interleaved)
    {
        TimeSpan start = Clock.Now;
        lock (Sync) mixer(interleaved);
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
    private readonly Thread _thread;
    private volatile bool _stopping;

    protected ThreadedOutput(int sampleRate, int channels, AudioMixer mixer, string name, AudioClock? clock = null) : base(sampleRate, channels, mixer, clock)
    {
        _thread = new Thread(Run) { IsBackground = true, Name = name, Priority = ThreadPriority.AboveNormal };
    }

    protected void Start() => _thread.Start();

    private void Run()
    {
        var block = new float[AudioDevice.BlockFrames * Channels];
        while (!_stopping)
        {
            Mix(block);
            if (!Write(block)) break;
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
