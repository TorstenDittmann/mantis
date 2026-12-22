using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound of the square, synthesized from seeded noise so nothing needs a recording.</summary>
internal static class Sounds
{
    private const int Rate = SoundClip.SampleRate;

    public static readonly SoundClip Fountain = Loop(4, 21, (noise, t, state) => .5f * state.Low(noise, 2600) - .35f * state.Low2(noise, 500));
    public static readonly SoundClip Rain = Loop(5, 22, (noise, t, state) => .34f * noise - .3f * state.Low(noise, 1400));
    public static readonly SoundClip Air = Loop(6, 23, (noise, t, state) => (1.3f + .5f * Sin(Tau * t / 6)) * state.Low2(state.Low(noise, 420), 260));
    public static readonly SoundClip Fire = Crackle();
    public static readonly SoundClip Stone = Step(41, 900, .055f), Wood = Step(42, 420, .08f);
    public static readonly SoundClip Rung = SoundClip.Sweep(90, 210, 120, .5f, .16f), Cloth = SoundClip.Sweep(160, 300, 90, .9f, .05f);
    public static readonly SoundClip Key = SoundClip.Notes(70, 1760, 2217, 2637), Bolt = SoundClip.Sweep(170, 620, 210, .45f, .2f);
    public static readonly SoundClip Lock = SoundClip.Sweep(120, 900, 320, .5f, .2f), Hinge = SoundClip.Sweep(900, 190, 300, .2f, .09f);
    public static readonly SoundClip Strike = SoundClip.Sweep(300, 2600, 900, .9f, .09f), Home = SoundClip.Notes(260, 392, 494, 587, 784);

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

    private static SoundClip Crackle()
    {
        var random = new Random(24);
        var state = new Filter();
        var samples = new float[4 * Rate];
        for (int i = 0; i < samples.Length; i++) samples[i] = .5f * state.Low(random.NextSingle() * 2 - 1, 160);
        for (int k = 0; k < 46; k++)
        {
            int at = random.Next(samples.Length - 900);
            float loud = .08f + .3f * Pow(random.NextSingle(), 3);
            for (int i = 0; i < 700; i++) samples[at + i] += loud * (random.NextSingle() * 2 - 1) * Exp(-i / 90f);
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
