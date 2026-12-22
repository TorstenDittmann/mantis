using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound of the valley, synthesized from seeded noise so nothing needs a recording.</summary>
internal static class Sounds
{
    private const int Rate = SoundClip.SampleRate;

    /// <summary>Wind in the crowns of the firs: a soft hiss that swells and fades.</summary>
    public static readonly SoundClip Crowns = Loop(8, 31, (noise, t, state) => (.8f + .35f * Sin(Tau * t / 8) * Sin(Tau * t / 4)) * (state.Low(noise, 1500) - .8f * state.Low2(noise, 330)));
    /// <summary>Open wind over the clearing and the ridge.</summary>
    public static readonly SoundClip Wind = Loop(6, 32, (noise, t, state) => (1.5f + .6f * Sin(Tau * t / 6)) * state.Low2(state.Low(noise, 380), 240));
    /// <summary>A step on moss and needles, and one on stones.</summary>
    public static readonly SoundClip Soft = Step(51, 520, .06f), Gravel = Step(53, 2600, .05f);

    private sealed class Filter
    {
        private float _a, _b;
        public float Low(float x, float hz) => _a += (x - _a) * (1 - Exp(-Tau * hz / Rate));
        public float Low2(float x, float hz) => _b += (x - _b) * (1 - Exp(-Tau * hz / Rate));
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

    private static SoundClip Step(int seed, float hz, float length)
    {
        var random = new Random(seed);
        var state = new Filter();
        var samples = new float[(int)(Rate * .16f)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate, heel = Exp(-t / (length * .3f)), toe = t > .045f ? .5f * Exp(-(t - .045f) / (length * .35f)) : 0;
            samples[i] = .55f * state.Low(random.NextSingle() * 2 - 1, hz) * (heel + toe) + .12f * Sin(Tau * 92 * t) * Exp(-t / .03f);
        }
        return new(samples);
    }
}
