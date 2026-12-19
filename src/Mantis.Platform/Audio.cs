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

/// <summary>A running output. Subclasses call <see cref="Mix"/> from their device thread.</summary>
internal abstract class AudioOutput(int sampleRate, int channels, AudioMixer mixer) : IDisposable
{
    public readonly object Sync = new();
    public int SampleRate { get; } = sampleRate;
    public int Channels { get; } = channels;

    protected void Mix(Span<float> interleaved)
    {
        lock (Sync) mixer(interleaved);
    }

    public abstract void Dispose();
}

/// <summary>An output that runs a blocking write loop on its own thread.</summary>
internal abstract class ThreadedOutput : AudioOutput
{
    private readonly Thread _thread;
    private volatile bool _stopping;

    protected ThreadedOutput(int sampleRate, int channels, AudioMixer mixer, string name) : base(sampleRate, channels, mixer)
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
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private long _frames;

    public DummyOutput(int sampleRate, int channels, AudioMixer mixer) : base(sampleRate, channels, mixer, "Mantis dummy audio") => Start();

    protected override bool Write(float[] block)
    {
        _frames += block.Length / Channels;
        double ahead = (double)_frames / SampleRate - _clock.Elapsed.TotalSeconds;
        if (ahead > 0) Thread.Sleep(TimeSpan.FromSeconds(ahead));
        return true;
    }

    protected override void Close() { }
}
