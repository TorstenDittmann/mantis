using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound of the mountain, synthesized from seeded noise so nothing needs a recording.</summary>
internal static class Sounds
{
    private const int Rate = SoundClip.SampleRate;

    /// <summary>Open wind over the ridge, with a whistle in the rocks.</summary>
    public static readonly SoundClip Wind = Loop(8, 32, (noise, t, f) => (1.5f + .6f * Sin(Tau * t / 8) + .3f * Sin(Tau * t * 3 / 8)) * f.Low2(f.Low(noise, 420), 260) + .10f * (1 + Sin(Tau * t / 4)) * f.Band(noise, 780 + 90 * Sin(Tau * t / 8), 26));
    /// <summary>A step on stones, one in snow, and a glove on rock or rope.</summary>
    public static readonly SoundClip Gravel = Step(53, 2600, .05f, .12f), Snow = Crunch(57), Hand = Step(61, 1500, .035f, .02f);
    /// <summary>Cloth that snaps in the wind.</summary>
    public static readonly SoundClip Flag = Loop(4, 71, (noise, t, f) => f.Low(noise, 900) * (.15f + 1.3f * Pow(.5f + .5f * Sin(Tau * t * 2.75f + 1.3f * Sin(Tau * t / 2)), 6)));

    private static readonly SoundClip Calm = Breathing(4, 1, 81, .5f), Hard = Breathing(4, 2, 82, 1);
    public static SoundClip Breath(float effort) => effort < .5f ? Calm : Hard;

    private static SoundClip Breathing(int seconds, int count, int seed, float depth) => Loop(seconds, seed, (noise, t, f) =>
    {
        float p = t * count / seconds % 1, into = p < .4f ? Sin(PI * p / .4f) : 0, back = p > .46f ? Sin(PI * Pow((p - .46f) / .54f, .6f)) : 0;
        return depth * .8f * (into * .6f * f.Band(noise, 1900, 2.2f) + back * f.Band2(noise, 820, 1.6f));
    });

    private sealed class Filter
    {
        private float _a, _b, _c, _d, _e, _g;
        public float Low(float x, float hz) => _a += (x - _a) * (1 - Exp(-Tau * hz / Rate));
        public float Low2(float x, float hz) => _b += (x - _b) * (1 - Exp(-Tau * hz / Rate));
        public float Band(float x, float hz, float q) => Pass(x, hz, q, ref _c, ref _d);
        public float Band2(float x, float hz, float q) => Pass(x, hz, q, ref _e, ref _g);

        private static float Pass(float x, float hz, float q, ref float low, ref float band)
        {
            float f = 2 * Sin(PI * hz / Rate);
            low += f * band;
            band += f * (x - low - band / q);
            return band / Sqrt(q);
        }
    }

    // Noise beds overlap their own start by half a second, so the loop has no seam.
    private static SoundClip Loop(int seconds, int seed, Func<float, float, Filter, float> voice)
    {
        int length = seconds * Rate, fade = Rate / 2;
        var random = new Random(seed);
        var state = new Filter();
        var raw = new float[length + fade];
        for (int i = 0; i < raw.Length; i++) raw[i] = Math.Clamp(voice(random.NextSingle() * 2 - 1, i / (float)Rate, state) * .5f, -1, 1);
        for (int i = 0; i < fade; i++)
        {
            float t = i / (float)fade;
            raw[i] = raw[i] * Sin(t * PI / 2) + raw[length + i] * Cos(t * PI / 2);
        }
        return new(raw.AsSpan(0, length));
    }

    private static SoundClip Step(int seed, float hz, float length, float thud)
    {
        var random = new Random(seed);
        var state = new Filter();
        var samples = new float[(int)(Rate * .16f)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate, heel = Exp(-t / (length * .3f)), toe = t > .045f ? .5f * Exp(-(t - .045f) / (length * .35f)) : 0;
            samples[i] = .55f * state.Low(random.NextSingle() * 2 - 1, hz) * (heel + toe) + thud * Sin(Tau * 92 * t) * Exp(-t / .03f);
        }
        return new(samples);
    }

    // Snow gives way in many small breaks.
    private static SoundClip Crunch(int seed)
    {
        var random = new Random(seed);
        var state = new Filter();
        var samples = new float[(int)(Rate * .26f)];
        float level = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate, press = Sin(PI * Math.Clamp(t / .24f, 0, 1));
            if (random.NextSingle() < 900f / Rate) level = .4f + .6f * random.NextSingle();
            level *= Exp(-1 / (Rate * .0022f));
            samples[i] = press * (1.1f * level * state.Band(random.NextSingle() * 2 - 1, 1500, 1.4f) + .16f * state.Low(random.NextSingle() * 2 - 1, 600));
        }
        return new(samples);
    }
}
