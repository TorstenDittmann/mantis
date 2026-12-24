using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound is synthesized from seeded noise and decaying tones.</summary>
internal static class Sounds
{
    private const int Rate = SoundClip.SampleRate;

    /// <summary>Two steel shells ring at frequencies that share no harmonic.</summary>
    public static readonly SoundClip Steel = Strike(.5f, 5, (2310, .5f, .05f), (3870, .35f, .035f), (6120, .25f, .02f), (1240, .2f, .03f));
    public static readonly SoundClip Wood = Strike(.12f, 6, (1480, .5f, .012f), (2350, .25f, .008f));
    public static readonly SoundClip Gravel = Noise(.22f, 7, (t, noise, low) => (.75f * low + .22f * noise) * Exp(-t / .035f) + .16f * noise * Exp(-t / .09f) + .5f * Sin(Tau * 95 * t) * Exp(-t / .03f));
    public static readonly SoundClip Swing = Noise(.3f, 8, (t, _, low) => .35f * low * Sin(PI * MathF.Min(1, t / .3f)));
    public static readonly SoundClip Won = SoundClip.Notes(170, 392, 494, 587, 784), Over = SoundClip.Notes(170, 392, 330, 262);
    public static readonly SoundClip Garden = Cicadas();

    private static SoundClip Strike(float seconds, int seed, params ReadOnlySpan<(float Hertz, float Volume, float Decay)> tones)
    {
        var random = new Random(seed);
        var samples = new float[(int)(Rate * seconds)];
        foreach (var (hertz, volume, decay) in tones)
            for (int i = 0; i < samples.Length; i++) samples[i] += volume * .6f * Sin(Tau * hertz * i / Rate) * Exp(-i / (Rate * decay));
        for (int i = 0; i < 90; i++) samples[i] += .3f * (random.NextSingle() * 2 - 1) * (1 - i / 90f);
        return new(samples);
    }

    private static SoundClip Noise(float seconds, int seed, Func<float, float, float, float> voice)
    {
        var random = new Random(seed);
        var samples = new float[(int)(Rate * seconds)];
        float low = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float noise = random.NextSingle() * 2 - 1;
            low += (noise - low) * .16f;
            samples[i] = Math.Clamp(voice(i / (float)Rate, noise, low), -1, 1);
        }
        return new(samples);
    }

    // Two insects whose pulses fit the loop's length exactly, over a breath of wind that starts and ends at the same strength.
    private static SoundClip Cicadas()
    {
        const int seconds = 4;
        var random = new Random(9);
        var samples = new float[seconds * Rate];
        float low = 0, band = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate, noise = random.NextSingle() * 2 - 1;
            low += (noise - low) * .02f;
            band = .62f * band + noise;
            float chirp = Pow(MathF.Max(0, Sin(Tau * 9 * t)), 3) * (.6f + .4f * Sin(Tau * t / 4)), other = Pow(MathF.Max(0, Sin(Tau * 13.25f * t + 1)), 2);
            samples[i] = .5f * low + .035f * chirp * Sin(Tau * 4400 * t) * band + .018f * other * Sin(Tau * 5150 * t) * band;
        }
        return new(samples);
    }
}
