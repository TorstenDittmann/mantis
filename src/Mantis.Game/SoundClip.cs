namespace Mantis.Game;

/// <summary>A reusable mono effect for the desktop and Web Audio hosts. Treat Samples as immutable.</summary>
public sealed class SoundClip
{
    public const int SampleRate = 24_000;
    public float[] Samples { get; }

    public SoundClip(ReadOnlySpan<float> samples)
    {
        ArgumentOutOfRangeException.ThrowIfZero(samples.Length);
        foreach (float sample in samples)
            if (!float.IsFinite(sample) || sample is < -1 or > 1)
                throw new ArgumentException("Expected finite mono samples in [-1, 1].", nameof(samples));
        Samples = samples.ToArray();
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
}
