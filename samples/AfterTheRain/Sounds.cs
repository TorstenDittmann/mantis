using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound of the street, synthesized from seeded noise so nothing needs a recording.</summary>
internal static class Sounds
{
    private const int Rate = SoundClip.SampleRate;

    public static readonly SoundClip Rain = Loop(5, 22, (noise, t, state) => .34f * noise - .3f * state.Low(noise, 1400));
    public static readonly SoundClip Air = Loop(6, 23, (noise, t, state) => (1.3f + .5f * Sin(Tau * t / 6)) * state.Low2(state.Low(noise, 420), 260));
    /// <summary>Water that still runs in the gutters, with single drops falling into it.</summary>
    public static readonly SoundClip Gutter = Trickle();
    public static readonly SoundClip Stone = Step(41, 900, .055f), Splash = Step(43, 2300, .09f);
    public static readonly SoundClip Strike = SoundClip.Sweep(300, 2600, 900, .9f, .09f), Creak = SoundClip.Sweep(420, 340, 260, .12f, .05f);
    public static readonly SoundClip Clock = SoundClip.Notes(520, 392, 330);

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

    private static SoundClip Trickle()
    {
        var random = new Random(24);
        var state = new Filter();
        var samples = new float[6 * Rate];
        for (int i = 0; i < samples.Length; i++)
        {
            float noise = random.NextSingle() * 2 - 1;
            samples[i] = .1f * (state.Low(noise, 2800) - state.Low2(noise, 700));
        }
        for (int k = 0; k < 26; k++)
        {
            int at = random.Next(samples.Length - 3000);
            float loud = .05f + .2f * Pow(random.NextSingle(), 2), hz = 700 + 1100 * random.NextSingle();
            // A drop rings as its bubble closes, so its pitch rises.
            for (int i = 0; i < 2600; i++) samples[at + i] += loud * Sin(Tau * hz * (1 + i / 6000f) * i / Rate) * Exp(-i / 420f);
        }
        return new(samples);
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
