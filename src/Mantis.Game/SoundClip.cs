namespace Mantis.Game;

/// <summary>A reusable mono effect for the desktop and Web Audio hosts. Treat Samples as immutable.</summary>
public sealed class SoundClip
{
    public const int SampleRate = 24_000;
    public float[] Samples { get; }
    /// <summary>Length in seconds, for example to pick a random <see cref="SpatialSound.StartOffset"/>.</summary>
    public float Duration => (float)Samples.Length / SampleRate;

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
