namespace Mantis.Game;

/// <summary>
/// A reusable sound for the desktop and Web Audio hosts: generated mono samples at 24 kHz, or an
/// Ogg Vorbis or WAV recording at its own rate, in mono or stereo. Samples are interleaved by
/// channel. Treat them as immutable.
/// </summary>
public sealed class SoundClip
{
    /// <summary>The rate of generated clips and of clips built from raw samples without a rate.</summary>
    public const int SampleRate = 24_000;
    /// <summary>Recordings longer than this stream by default. Shorter ones decode once on first use.</summary>
    public const float StreamAfterSeconds = 12;

    private readonly SoundSource? _source;
    private float[]? _samples;
    private readonly object _decode = new();

    public SoundClip(ReadOnlySpan<float> samples) : this(samples, SampleRate, 1) { }

    /// <summary>Raw interleaved samples in [-1, 1] at a rate from 8 to 192 kHz, with one or two channels.</summary>
    public SoundClip(ReadOnlySpan<float> samples, int rate, int channels)
    {
        CheckFormat(rate, channels);
        ArgumentOutOfRangeException.ThrowIfZero(samples.Length);
        if (samples.Length % channels != 0)
            throw new ArgumentException("Expected whole frames of interleaved samples.", nameof(samples));
        foreach (float sample in samples)
            if (!float.IsFinite(sample) || sample is < -1 or > 1)
                throw new ArgumentException("Expected finite samples in [-1, 1].", nameof(samples));
        _samples = samples.ToArray();
        Rate = rate;
        Channels = channels;
        Frames = samples.Length / channels;
        LoopEnd = Frames;
    }

    private SoundClip(SoundSource source, bool stream)
    {
        _source = source;
        Rate = source.Rate;
        Channels = source.Channels;
        Frames = source.Frames;
        Streamed = stream;
        LoopStart = source.LoopStart;
        LoopEnd = source.LoopEnd > LoopStart ? source.LoopEnd : Frames;
        Comments = source.Comments;
    }

    private SoundClip(SoundClip clip, int loopStart, int loopEnd)
    {
        _source = clip._source;
        _samples = clip._samples;
        _decode = clip._decode;
        Rate = clip.Rate;
        Channels = clip.Channels;
        Frames = clip.Frames;
        Streamed = clip.Streamed;
        Comments = clip.Comments;
        LoopStart = loopStart;
        LoopEnd = loopEnd;
        _shared = clip;
    }

    private readonly SoundClip? _shared;

    /// <summary>Frames per second of the clip's own samples.</summary>
    public int Rate { get; }
    /// <summary>One for mono and two for stereo.</summary>
    public int Channels { get; }
    /// <summary>Length in frames. A frame holds one sample per channel.</summary>
    public int Frames { get; }
    /// <summary>True when voices decode the clip in small buffers as they play instead of all at once.</summary>
    public bool Streamed { get; }
    /// <summary>The first frame of the looped region. Loops play from the start into the region, then repeat it.</summary>
    public int LoopStart { get; }
    /// <summary>The frame after the looped region.</summary>
    public int LoopEnd { get; }
    /// <summary>Text tags from an Ogg Vorbis file, such as TITLE or LOOPSTART.</summary>
    public IReadOnlyDictionary<string, string> Comments { get; } = new Dictionary<string, string>();

    /// <summary>Length in seconds, for example to pick a random <see cref="SpatialSound.StartOffset"/>.</summary>
    public float Duration => (float)Frames / Rate;

    /// <summary>True once the samples are in memory. Recordings decode on first playback or access.</summary>
    public bool IsDecoded => (_shared ?? this)._samples != null;

    /// <summary>
    /// Interleaved samples. A loaded recording decodes on first access. A streamed clip throws,
    /// because it never holds every sample at once.
    /// </summary>
    public float[] Samples
    {
        get
        {
            var owner = _shared ?? this;
            if (owner._samples is { } ready) return ready;
            if (Streamed) throw new InvalidOperationException("A streamed clip decodes as it plays and has no sample array.");
            lock (owner._decode)
            {
                owner._samples ??= owner._source!.DecodeAll();
                if (owner._samples.Length != Frames * Channels)
                    throw new InvalidDataException("The decoded length does not match the file's header.");
                return owner._samples;
            }
        }
    }

    /// <summary>Decode now, for example on a loading screen, so the first playback does no work.</summary>
    public SoundClip Preload()
    {
        if (!Streamed) _ = Samples;
        else (_shared ?? this)._source!.Prepare();
        return this;
    }

    internal SoundCursor OpenStream() => (_shared ?? this)._source?.Open()
        ?? throw new InvalidOperationException("Only loaded recordings stream.");

    /// <summary>
    /// The same sound with a loop region in seconds. A looping voice plays from its start offset to
    /// the region's end, then repeats the region. The samples are shared, not copied.
    /// </summary>
    public SoundClip WithLoop(float start, float? end = null)
    {
        if (!(float.IsFinite(start) && start >= 0)) throw new ArgumentOutOfRangeException(nameof(start));
        int first = (int)Math.Round((double)start * Rate);
        int last = end is { } e ? float.IsFinite(e) ? (int)Math.Round((double)e * Rate)
            : throw new ArgumentOutOfRangeException(nameof(end)) : Frames;
        if (first >= last || last > Frames) throw new ArgumentOutOfRangeException(nameof(end), "Expected 0 <= start < end <= duration.");
        return new SoundClip(_shared ?? this, first, last);
    }

    /// <summary>
    /// Read an Ogg Vorbis or WAV file (PCM 8, 16, 24 or 32-bit, or float), mono or stereo. Only the
    /// header is parsed here. Short clips decode on first use and long ones stream, unless stream
    /// says otherwise. Loop points come from LOOPSTART and LOOPLENGTH or LOOPEND tags in Vorbis
    /// comments, or from a WAV sampler chunk.
    /// </summary>
    public static SoundClip Load(byte[] data, bool? stream = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        SoundSource source = data.Length >= 4 && data.AsSpan(0, 4).SequenceEqual("OggS"u8) ? new VorbisSource(data)
            : data.Length >= 12 && data.AsSpan(0, 4).SequenceEqual("RIFF"u8) && data.AsSpan(8, 4).SequenceEqual("WAVE"u8)
                ? new WaveSource(data)
                : throw new InvalidDataException("Expected an Ogg Vorbis or WAV file.");
        CheckFormat(source.Rate, source.Channels);
        if (source.Frames == 0) throw new InvalidDataException("The sound has no samples.");
        return new SoundClip(source, stream ?? source.Frames > StreamAfterSeconds * source.Rate);
    }

    /// <summary>Read a whole Ogg Vorbis or WAV stream. See <see cref="Load(byte[], bool?)"/>.</summary>
    public static SoundClip Load(Stream stream, bool? streamed = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return Load(copy.ToArray(), streamed);
    }

    /// <summary>Read an Ogg Vorbis or WAV file from disk.</summary>
    public static SoundClip Load(string path, bool? stream = null) => Load(File.ReadAllBytes(path), stream);

    /// <summary>Bytes held for this clip: encoded bytes for recordings, plus decoded samples once decoded.</summary>
    public long MemoryBytes => ((_shared ?? this)._source?.EncodedBytes ?? 0) + ((_shared ?? this)._samples?.LongLength ?? 0) * sizeof(float);

    private static void CheckFormat(int rate, int channels)
    {
        if (rate is < 8000 or > 192_000) throw new InvalidDataException($"Unsupported sample rate {rate} Hz. Use 8 to 192 kHz.");
        if (channels is < 1 or > 2) throw new InvalidDataException($"Unsupported channel count {channels}. Use mono or stereo.");
    }

    /// <summary>Build a short pitch sweep with a soft attack and an optional burst of filtered noise.</summary>
    public static SoundClip Sweep(int milliseconds, float startHz, float endHz, float noise = 0, float volume = .18f)
    {
        if (milliseconds is < 1 or > 5000) throw new ArgumentOutOfRangeException(nameof(milliseconds));
        if (!(startHz is >= 0 and < SampleRate / 2)) throw new ArgumentOutOfRangeException(nameof(startHz));
        if (!(endHz is >= 0 and < SampleRate / 2)) throw new ArgumentOutOfRangeException(nameof(endHz));
        if (!(noise is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(noise));
        if (!(volume is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(volume));

        var samples = new float[milliseconds * (SampleRate / 1000)];
        var random = new Random(17);
        float filtered = 0, phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / (samples.Length - 1);
            float envelope = Math.Min(i / 72f, 1) * (1 - t) * (1 - t);
            phase += MathF.Tau * (startHz + t * (endHz - startHz)) / SampleRate;
            filtered = .64f * filtered + .36f * (2 * random.NextSingle() - 1);
            samples[i] = envelope * volume * ((1 - noise) * MathF.Sin(phase) + noise * filtered);
        }
        return new(samples);
    }

    /// <summary>Play several notes in sequence, e.g. a pickup or mission-complete jingle.</summary>
    public static SoundClip Notes(int millisecondsPerNote, params float[] frequencies)
    {
        if (frequencies.Length is < 1 or > 32) throw new ArgumentOutOfRangeException(nameof(frequencies));
        return new(frequencies.SelectMany(hz => Sweep(millisecondsPerNote, hz, hz).Samples).ToArray());
    }

    /// <summary>
    /// Build a seamless loop: a tone with two overtones plus optional filtered noise, such as a fan,
    /// a generator or a rain bed. The tone is rounded to whole cycles so the end meets the start.
    /// </summary>
    public static SoundClip Hum(int milliseconds, float hz, float noise = 0, float volume = .18f)
    {
        if (milliseconds is < 20 or > 10_000) throw new ArgumentOutOfRangeException(nameof(milliseconds));
        if (!(hz is >= 0 and < SampleRate / 6)) throw new ArgumentOutOfRangeException(nameof(hz));
        if (!(noise is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(noise));
        if (!(volume is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(volume));

        int length = milliseconds * (SampleRate / 1000), blend = length / 8;
        var hiss = new float[length + blend];
        var random = new Random(23);
        float filtered = 0;
        for (int i = 0; i < hiss.Length; i++)
            hiss[i] = filtered = .8f * filtered + .2f * (2 * random.NextSingle() - 1);
        // Fold the noise that runs past the end into the start, so the wrap is continuous.
        for (int i = 0; i < blend; i++)
        {
            float t = (float)i / blend;
            hiss[i] = t * hiss[i] + (1 - t) * hiss[length + i];
        }

        float cycles = MathF.Round(hz * length / SampleRate);
        var samples = new float[length];
        for (int i = 0; i < length; i++)
        {
            float phase = MathF.Tau * cycles * i / length;
            float tone = (MathF.Sin(phase) + .35f * MathF.Sin(2 * phase) + .15f * MathF.Sin(3 * phase)) / 1.5f;
            samples[i] = Math.Clamp(volume * ((1 - noise) * tone + noise * 2.5f * hiss[i]), -1, 1);
        }
        return new(samples);
    }
}
