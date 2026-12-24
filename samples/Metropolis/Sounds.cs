using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound of the town, synthesized from seeded noise and tones so nothing needs a recording.</summary>
internal static class Sounds
{
    private const int Rate = SoundClip.SampleRate;

    public static readonly SoundClip Crowd = Babble();
    public static readonly SoundClip Traffic = Loop(6, 31, (noise, t, f) => (2.6f + .5f * Sin(Tau * t / 6)) * f.Low2(f.Low(noise, 240), 150) + .05f * (noise - f.Low3(noise, 900)));
    public static readonly SoundClip Sea = Loop(8, 32, (noise, t, f) => (.42f + .3f * Sin(Tau * t / 4) + .12f * Sin(Tau * t / 8 + 1)) * f.Low2(f.Low(noise, 900), 700));
    public static readonly SoundClip Wind = Loop(4, 33, (noise, t, f) => (.9f + .25f * Sin(Tau * t / 2)) * f.Low2(f.Low(noise, 520), 340));
    /// <summary>One second of a small single-cylinder engine at 38 strokes a second.</summary>
    public static readonly SoundClip Engine = Motor();
    public static readonly SoundClip Step = Heel(41, 1100), OtherStep = Heel(43, 1350);
    /// <summary>The two calls that tell people who cannot see the lights which way is free.</summary>
    public static readonly SoundClip Cuckoo = Call((0, 1180), (.16f, 930)), Chirp = Call((0, 2100), (.09f, 2500), (.18f, 2100));
    public static readonly SoundClip Key = SoundClip.Sweep(900, 2100, 2600, .25f, .05f), Bell = SoundClip.Notes(659, 784, 988);

    private sealed class Filter
    {
        private float _a, _b, _c;
        private static float Share(float hz) => 1 - Exp(-Tau * hz / Rate);
        public float Low(float x, float hz) => _a += (x - _a) * Share(hz);
        public float Low2(float x, float hz) => _b += (x - _b) * Share(hz);
        public float Low3(float x, float hz) => _c += (x - _c) * Share(hz);
    }

    // Noise beds overlap their own start by half a second, so the loop has no seam.
    private static SoundClip Loop(int seconds, int seed, Func<float, float, Filter, float> voice)
    {
        int length = seconds * Rate, fade = Rate / 2;
        var random = new Random(seed);
        var state = new Filter();
        var raw = new float[length + fade];
        for (int i = 0; i < raw.Length; i++) raw[i] = voice(random.NextSingle() * 2 - 1, i / (float)Rate, state) * .5f;
        for (int i = 0; i < fade; i++)
        {
            float t = i / (float)fade;
            raw[i] = raw[i] * Sin(t * PI / 2) + raw[length + i] * Cos(t * PI / 2);
        }
        return new(raw.AsSpan(0, length));
    }

    /// <summary>Dozens of voices that say nothing: buzzing tones through two moving formants, in syllables.</summary>
    private static SoundClip Babble()
    {
        const int length = 6 * Rate;
        var random = new Random(37);
        var samples = new float[length];
        for (int speaker = 0; speaker < 26; speaker++)
        {
            float pitch = random.Next(2) == 0 ? 105 + 40 * random.NextSingle() : 190 + 60 * random.NextSingle(), loud = .02f + .05f * random.NextSingle() * random.NextSingle();
            int at = random.Next(length);
            for (int spoken = 0; spoken < length;)
            {
                int syllable = (int)(Rate * (.09f + .13f * random.NextSingle())), pause = random.Next(7) == 0 ? (int)(Rate * (.3f + .9f * random.NextSingle())) : Rate / 50;
                float first = 320 + 480 * random.NextSingle(), second = 900 + 1300 * random.NextSingle(), tone = pitch * (.88f + .28f * random.NextSingle());
                float low = 0, lowSpeed = 0, high = 0, highSpeed = 0, phase = 0;
                float a = Tau * first / Rate, b = Tau * second / Rate;
                for (int i = 0; i < syllable; i++)
                {
                    phase += tone / Rate;
                    phase -= Floor(phase);
                    float buzz = 1 - 2 * phase;
                    // Two resonators make the vowel.
                    lowSpeed += a * (buzz - low - .22f * lowSpeed);
                    low += a * lowSpeed;
                    highSpeed += b * (buzz - high - .16f * highSpeed);
                    high += b * highSpeed;
                    samples[(at + spoken + i) % length] += loud * Sin(PI * i / syllable) * (.5f * lowSpeed + .3f * highSpeed);
                }
                spoken += syllable + pause;
            }
        }
        return new(samples);
    }

    private static SoundClip Motor()
    {
        var random = new Random(39);
        var state = new Filter();
        var samples = new float[Rate];
        for (int k = 0; k < 38; k++)
        {
            int at = k * Rate / 38, length = Rate / 38;
            float loud = .8f + .2f * random.NextSingle();
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                samples[at + i] = loud * (.5f * Sin(Tau * 96 * t) * Exp(-t * 90) + .24f * Sin(Tau * 262 * t) * Exp(-t * 170)) + .05f * state.Low(random.NextSingle() * 2 - 1, 1500) * Exp(-t * 60);
            }
        }
        return new(samples);
    }

    private static SoundClip Heel(int seed, float hz)
    {
        var random = new Random(seed);
        var state = new Filter();
        var samples = new float[(int)(Rate * .16f)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate, heel = Exp(-t / .016f), toe = t > .05f ? .5f * Exp(-(t - .05f) / .02f) : 0;
            samples[i] = .5f * state.Low(random.NextSingle() * 2 - 1, hz) * (heel + toe) + .12f * Sin(Tau * 92 * t) * Exp(-t / .03f);
        }
        return new(samples);
    }

    private static SoundClip Call(params ReadOnlySpan<(float At, float Hz)> notes)
    {
        var samples = new float[(int)(Rate * .42f)];
        foreach (var (start, hz) in notes)
            for (int i = 0, at = (int)(start * Rate); at + i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                samples[at + i] += .3f * Min(1, t * 200) * Exp(-t * 13) * (Sin(Tau * hz * t) + .18f * Sin(Tau * 2 * hz * t));
            }
        return new(samples);
    }
}
