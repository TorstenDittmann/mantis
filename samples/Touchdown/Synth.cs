namespace MantisProject;

/// <summary>Every sound of the film, made from noise, resonators and envelopes. Nothing is recorded.</summary>
static class Synth
{
    const int Rate = 32000;

    /// <summary>A band-pass or low-pass filter with two poles. Its frequency can move from sample to sample.</summary>
    struct Filter
    {
        float _low, _band;
        public (float Low, float Band, float High) Next(float v, float hz, float q)
        {
            float f = 2 * Sin(PI * Min(hz, Rate * .22f) / Rate), damp = 1 / q; _low += f * _band; float high = v - _low - damp * _band; _band += f * high; return (_low, _band * damp, high);
        }
    }

    static float White(ref Dice d) => d.Next() * 2 - 1;

    static SoundClip Finish(float[] s, float peak, bool loop = false)
    {
        if (loop)
        {
            // The end runs into the start: an equal-power cross-fade over the last part.
            int fade = Rate / 2, n = s.Length - fade; var o = new float[n]; Array.Copy(s, o, n);
            for (int i = 0; i < fade; i++) { float k = i / (float)fade * PI / 2; o[i] = s[i] * Sin(k) + s[n + i] * Cos(k); }
            s = o;
        }
        float top = 1e-6f; foreach (float v in s) top = Max(top, Abs(v)); for (int i = 0; i < s.Length; i++) s[i] *= peak / top;
        return new(s, Rate, 1);
    }

    static float[] Make(float seconds, Func<int, float, float> at) { var s = new float[(int)(seconds * Rate)]; for (int i = 0; i < s.Length; i++) s[i] = at(i, i / (float)Rate); return s; }

    static float Slow(float t, float hz, int seed) => Forms.Noise(t * hz, seed * 3.7f, seed) * 2 - 1;

    /// <summary>The freight train in the sky: deep noise that beats, over a rumble below hearing.</summary>
    public static SoundClip Roar()
    {
        var d = new Dice(11); Filter a = default, b = default, c = default; float brown = 0;
        return Finish(Make(9.5f, (_, t) =>
        {
            float w = White(ref d); brown = brown * .996f + w * .06f; float beat = .72f + .28f * Slow(t, 3.1f, 4), swell = .8f + .3f * Slow(t, .7f, 5);
            return (a.Next(brown, 62 + 14 * Slow(t, .6f, 1), 1.6f).Low * 2.6f + b.Next(w, 170 + 60 * Slow(t, .8f, 2), 1.3f).Band * .42f * beat + c.Next(w, 520 + 160 * Slow(t, 1.1f, 3), .9f).Band * .15f * beat) * swell;
        }), .85f, true);
    }

    /// <summary>Wind around edges and wires: a whistle that never holds its pitch.</summary>
    public static SoundClip Howl()
    {
        var d = new Dice(12); Filter a = default, b = default, c = default;
        return Finish(Make(10.5f, (_, t) =>
        {
            float w = White(ref d), g = Pow(Max(.5f + .6f * Slow(t, .55f, 7), 0), 1.6f), h = Pow(Max(.45f + .65f * Slow(t, .8f, 9), 0), 2);
            return a.Next(w, 430 + 190 * Slow(t, .5f, 8), 9).Band * g + b.Next(w, 860 + 330 * Slow(t, .7f, 10), 12).Band * .6f * h + c.Next(w, 1500, .7f).Band * .12f;
        }), .7f, true);
    }

    /// <summary>Rain and grit on every surface.</summary>
    public static SoundClip Hiss()
    {
        var d = new Dice(13); Filter a = default, b = default; float drop = 0;
        return Finish(Make(6.5f, (_, t) => { float w = White(ref d); if (d.Next() < .011f) drop = d.In(.3f, 1); drop *= .985f; return a.Next(w, 5200, .8f).Band * .5f + b.Next(w * drop, 2600, 1.4f).Band * 1.3f; }), .5f, true);
    }

    /// <summary>A strike: the tear of the channel, then the same tear from ever farther parts of it.</summary>
    public static SoundClip Thunder(int seed)
    {
        var d = new Dice((uint)seed); Filter a = default, b = default, c = default; float brown = 0; var rolls = Enumerable.Range(0, 9).Select(i => (At: .12f + i * .42f + d.In(0, .3f), Loud: d.In(.4f, 1) * Exp(-i * .28f), Long: d.In(.16f, .5f))).ToArray();
        return Finish(Make(5.5f, (_, t) =>
        {
            float w = White(ref d); brown = brown * .994f + w * .08f; float crack = Exp(-t * 16) * (.4f + .6f * Abs(Slow(t, 70, 2))), roll = 0;
            foreach (var r in rolls) if (t > r.At) { float k = (t - r.At) / r.Long; roll += r.Loud * k * Exp(1 - k); }
            return a.Next(w, 1900 * Exp(-t * 3) + 300, .8f).Low * crack * 1.7f + b.Next(brown, 95 + 420 * Exp(-t * 1.7f), .8f).Low * (roll * 1.5f + Exp(-t * 3)) + c.Next(w, 260, .9f).Low * roll * .22f;
        }), .95f);
    }

    /// <summary>Things that break: many small cracks, each ringing in a few resonances of the material.</summary>
    static SoundClip Shatter(int seed, float seconds, float rate, float fall, (float Hz, float Decay, float Loud)[] tones, float spread, float body, float peak)
    {
        var d = new Dice((uint)seed); int n = (int)(seconds * Rate); var s = new float[n];
        for (int k = 0, count = (int)(rate * seconds); k < count; k++)
        {
            float t0 = k < 3 ? k * .012f : -Log(1 - d.Next() * .97f) / fall; int from = (int)(t0 * Rate); if (from >= n) continue; float loud = (k < 3 ? 1.4f : Pow(d.Next(), 2.2f)) * Exp(-t0 * fall * .5f), pitch = Exp(d.In(-spread, spread));
            foreach (var (hz, decay, l) in tones)
            {
                float f = hz * pitch * d.In(.9f, 1.1f), phase = d.In(0, 6.28f), step = 2 * PI * f / Rate, drop = Exp(-1 / (decay * d.In(.6f, 1.3f) * Rate)), g = loud * l; if (f > Rate * .45f) continue;
                for (int i = from; i < n && g > .0004f; i++, g *= drop, phase += step) s[i] += Sin(phase) * g;
            }
            float snap = loud * .9f; for (int i = from; i < Math.Min(n, from + Rate / 90); i++, snap *= .985f) s[i] += White(ref d) * snap;
        }
        Filter low = default; for (int i = 0; i < n; i++) { float t = i / (float)Rate; s[i] += low.Next(White(ref d), 120 + 700 * Exp(-t * 7), .9f).Low * body * Exp(-t * fall * .8f); s[i] = Tanh(s[i] * .9f) * Min(1, (n - i) / (Rate * .05f)); }
        return Finish(s, peak);
    }

    public static SoundClip Wood(int seed) => Shatter(seed, 1.5f, 42, 3.4f, [(240, .03f, .8f), (610, .018f, .9f), (1350, .010f, .7f), (2900, .005f, .5f)], .45f, .9f, .85f);
    public static SoundClip Brick(int seed) => Shatter(seed, 2.0f, 60, 2.5f, [(130, .035f, 1), (340, .014f, .7f), (900, .007f, .5f)], .4f, 1.9f, .9f);
    public static SoundClip Metal(int seed) => Shatter(seed, 2.4f, 9, 2.2f, [(173, .34f, .7f), (389, .30f, .6f), (651, .22f, .55f), (1130, .16f, .4f), (1870, .10f, .3f), (3010, .06f, .2f)], .3f, .9f, .75f);
    public static SoundClip Glass(int seed) => Shatter(seed, 1.3f, 70, 3.6f, [(2700, .05f, .5f), (4300, .04f, .5f), (6900, .028f, .4f)], .4f, .12f, .55f);

    /// <summary>A transformer: the arc's hum torn into a bang, then sparks.</summary>
    public static SoundClip Arc()
    {
        var d = new Dice(31); Filter a = default, b = default; float fizz = 0;
        return Finish(Make(3, (_, t) =>
        {
            float w = White(ref d), buzz = Tanh(6 * Sin(2 * PI * 120 * t) + 3 * Sin(2 * PI * 361 * t)); if (d.Next() < .004f * Exp(-t)) fizz = 1; fizz *= .9975f;
            return a.Next(w, 80 + 2600 * Exp(-t * 11), .8f).Low * Exp(-t * 4.5f) * 1.9f + buzz * .35f * Exp(-t * 2.4f) * (Slow(t, 24, 6) > -.2f ? 1 : .1f) + b.Next(w * fizz, 4200, 1.2f).Band * .7f * Exp(-t * .9f);
        }), .95f);
    }

    /// <summary>Steel that gives way: stick and slip through a long frame.</summary>
    public static SoundClip Groan(int seed, float hz)
    {
        var d = new Dice((uint)seed); Filter a = default, b = default, c = default; float phase = 0;
        return Finish(Make(4.2f, (_, t) =>
        {
            float bend = hz * (1 + .25f * Slow(t, .9f, seed) + .10f * t); phase += bend * (1 + .04f * White(ref d)) / Rate; phase -= Floor(phase); float saw = (phase * 2 - 1) * (.6f + .4f * Slow(t, 11, seed + 1));
            return (a.Next(saw, 310, 7).Band + b.Next(saw, 742, 9).Band * .8f + c.Next(saw, 1490, 9).Band * .4f) * Smooth(0, .5f, t) * Smooth(4.2f, 2.6f, t);
        }), .7f);
    }

    /// <summary>Hundreds of tons of water that fall and run.</summary>
    public static SoundClip Splash()
    {
        var d = new Dice(41); Filter a = default, b = default, c = default;
        return Finish(Make(3.8f, (_, t) => { float w = White(ref d), rush = t * 9 * Exp(1 - t * 3.2f); return a.Next(w, 70 + 300 * Exp(-t * 5), .9f).Low * 2.4f * Exp(-t * 2.4f) + b.Next(w, 1500 + 900 * Slow(t, 6, 3), .7f).Band * rush * .5f + c.Next(w, 4200, .8f).Band * rush * .25f * (.7f + .5f * Slow(t, 19, 5)); }), .95f);
    }

    /// <summary>A piece that passes the lens.</summary>
    public static SoundClip Whoosh(int seed)
    {
        var d = new Dice((uint)seed); Filter a = default;
        return Finish(Make(.7f, (_, t) => { float k = (t - .3f) / .12f, near = Exp(-k * k); return a.Next(White(ref d), 380 + 1100 * near - 260 * t, 1.6f).Band * near * (.6f + .4f * Sin(t * (90 + seed * 7))); }), .6f);
    }

    /// <summary>One stroke of the crossing's bell per half second.</summary>
    public static SoundClip Bell()
    {
        const float beat = .48f; (float Hz, float Decay, float Loud)[] tones = [(1108, .24f, 1), (2230, .16f, .6f), (2911, .10f, .45f), (4480, .05f, .3f)];
        var s = Make(beat * 4, (_, t) => 0); for (int k = 0; k < 4; k++) foreach (var (hz, decay, l) in tones) for (int i = 0; i < (int)(beat * Rate); i++) { float t = i / (float)Rate; s[k * (int)(beat * Rate) + i] += Sin(2 * PI * hz * t) * l * Exp(-t / decay) * Min(1, t * 900); }
        return Finish(s, .5f);
    }

    /// <summary>The engine's horn: five reeds, a little out of tune.</summary>
    public static SoundClip Horn()
    {
        float[] hz = [311.1f, 370, 415.3f, 493.9f, 622.3f]; Filter a = default; var phase = new float[5]; var d = new Dice(51);
        return Finish(Make(2.6f, (_, t) =>
        {
            float v = 0; for (int i = 0; i < 5; i++) { phase[i] += hz[i] * (1 - .05f * Exp(-t * 9) + .002f * Slow(t, 5, i)) / Rate; phase[i] -= Floor(phase[i]); v += Tanh(3 * Sin(phase[i] * 2 * PI) + 1.2f); }
            return a.Next(v + White(ref d) * .5f, 1700, .8f).Low * Smooth(0, .09f, t) * Smooth(2.6f, 2.1f, t);
        }), .6f);
    }

    /// <summary>Neon and old wiring.</summary>
    public static SoundClip Neon()
    {
        var d = new Dice(61); Filter a = default;
        return Finish(Make(3.5f, (_, t) => a.Next(Tanh(4 * Sin(2 * PI * 120 * t)) + .4f * Sin(2 * PI * 240 * t) + White(ref d) * .2f, 900, 2).Band * (.8f + .2f * Slow(t, 13, 3))), .3f, true);
    }

    /// <summary>A low chord for dread. It swells and falls away under a cut.</summary>
    public static SoundClip Drone()
    {
        float[] hz = [36.7f, 55, 73.4f, 77.8f, 110]; Filter a = default; var phase = new float[5];
        return Finish(Make(12.5f, (_, t) => { float v = 0; for (int i = 0; i < 5; i++) { phase[i] += hz[i] * (1 + .004f * Slow(t, .4f, i)) / Rate; phase[i] -= Floor(phase[i]); v += (phase[i] * 2 - 1) * (.5f + .4f * Slow(t, .3f, i + 9)) / (1 + i * .4f); } return a.Next(v, 240 + 120 * Slow(t, .25f, 3), 1.1f).Low; }), .7f, true);
    }

    /// <summary>The cut itself, felt more than heard.</summary>
    public static SoundClip Hit()
    {
        var d = new Dice(71); Filter a = default; float phase = 0;
        return Finish(Make(1.8f, (_, t) => { phase += (31 + 62 * Exp(-t * 14)) / Rate; return Sin(phase * 2 * PI) * Exp(-t * 2.6f) + a.Next(White(ref d), 180, .8f).Low * .5f * Exp(-t * 8); }), .9f);
    }

    static float Smooth(float a, float b, float v) { v = Math.Clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); }
}
