using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A storyteller's voice without a recording: a buzz and a hiss shaped by the resonances of each mouth shape. It follows the
/// same cues as the mouth, so a lead or a lag between the two is easy to hear.
/// </summary>
internal static class Voice
{
    // Three resonances in hertz, then how loud the buzz and the hiss are.
    private static (float A, float B, float C, float Buzz, float Hiss) Sound(Viseme shape) => shape switch
    {
        Viseme.PP => (250, 900, 2200, .12f, 0), Viseme.FF => (350, 1400, 5200, .1f, .22f), Viseme.TH => (350, 1500, 4200, .25f, .12f),
        Viseme.DD => (320, 1750, 2700, .22f, .1f), Viseme.KK => (320, 1900, 2500, .12f, .14f), Viseme.CH => (320, 1900, 3000, .08f, .34f),
        Viseme.SS => (320, 1800, 6200, .06f, .34f), Viseme.NN => (300, 1500, 2500, .5f, 0), Viseme.RR => (420, 1250, 1650, .75f, 0),
        Viseme.AA => (760, 1250, 2550, 1, 0), Viseme.E => (560, 1800, 2550, .95f, 0), Viseme.IH => (360, 2150, 2850, .85f, 0),
        Viseme.OH => (520, 900, 2450, .95f, 0), Viseme.OU => (350, 950, 2300, .8f, 0), _ => (450, 1400, 2500, 0, 0)
    };

    public static SoundClip Say(MouthCue[] cues, float pitch, float end)
    {
        const int Rate = SoundClip.SampleRate;
        float length = cues[^1].Seconds;
        var samples = new float[(int)(length * Rate)];
        Span<float> state = stackalloc float[6];
        float phase = 0, low = 0, a = 450, b = 1400, c = 2500, buzz = 0, hiss = 0;
        uint random = 1;
        // Resonances glide between sounds over a few hundredths of a second, as a mouth does.
        float glide = 1 - Exp(-1f / (.018f * Rate)), fast = 1 - Exp(-1f / (.009f * Rate));
        for (int i = 0, cue = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate;
            while (cue + 1 < cues.Length && cues[cue + 1].Seconds <= t) cue++;
            var sound = Sound(cues[cue].Shape);
            a += (sound.A - a) * glide;
            b += (sound.B - b) * glide;
            c += (sound.C - c) * glide;
            buzz += (sound.Buzz - buzz) * fast;
            hiss += (sound.Hiss - hiss) * fast;
            float hz = pitch * float.Lerp(1.12f, end, t / length) * (1 + .05f * Sin(t * 9.1f) + .03f * Sin(t * 23));
            phase += hz / Rate;
            phase -= Floor(phase);
            // A soft pulse has fewer edges than a sawtooth.
            float pulse = phase < .6f ? Sin(PI * phase / .6f) * (phase / .6f) - .42f : -.42f;
            low += (pulse - low) * .45f;
            random = random * 1664525 + 1013904223;
            float noise = random / 2147483648f - 1, source = low * buzz + noise * hiss * .05f;
            float voice = Ring(state, 0, a, 80, source, Rate) + .55f * Ring(state, 2, b, 110, source, Rate) + .3f * Ring(state, 4, c, 180, source + noise * hiss * .35f, Rate);
            float fade = Min(1, Min(t / .02f, (length - t) / .05f));
            samples[i] = Tanh(voice * .9f) * .5f * fade;
        }
        return new SoundClip(samples);
    }

    private static float Ring(Span<float> state, int at, float hz, float width, float input, int rate)
    {
        float r = Exp(-PI * width / rate), turn = 2 * r * Cos(Tau * hz / rate);
        float output = input * (1 - r) * 2.2f + turn * state[at] - r * r * state[at + 1];
        (state[at + 1], state[at]) = (state[at], output);
        return output;
    }
}
