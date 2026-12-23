using System.Globalization;
using static System.Math;

/// <summary>What a throat does for two milliseconds.</summary>
struct Moment
{
    public double F1, F2, F3, F4, B1, B2, B3, Pitch, Voice, Breath, Rough, Hiss, HissHz, HissQ, Tilt, Air;
}

/// <summary>
/// A throat: folds that buzz, air that rushes past them, and the hollow of the mouth as five resonances in a row, after Dennis
/// Klatt. Speech, whispers, grunts and howls are all the same machine with other hands on it.
/// </summary>
static class Voices
{
    public const int Step = 96;
    static readonly double[] Upper = [4300, 5200];

    public static double[] Sing(Dice dice, Moment[] track, double size = 1, double wet = 0)
    {
        var y = new double[track.Length * Step]; var z = new double[12]; var b = new double[6]; var c = new double[6]; var a = new double[6];
        double phase = 0, jitter = 1, shimmer = 1, tilt = 0, low = 0, flow = 0; int beat = 0; var hiss = new Svf(); var lips = new Svf(); var flutter = Dsp.Drift((double)y.Length / Dsp.Rate, 23, dice); var noiseLow = 0.0; double every = 0;
        void Set(int k, double hz, double wide) { double r = Exp(-PI * wide / Dsp.Rate); c[k] = -r * r; b[k] = 2 * r * Cos(Tau * Min(hz, 21000) / Dsp.Rate); a[k] = 1 - b[k] - c[k]; }
        for (int i = 0; i < y.Length; i++)
        {
            int n = i / Step; var m = track[n];
            if (i % Step == 0) { Set(0, m.F1 * size, m.B1 + 60 * m.Breath); Set(1, m.F2 * size, m.B2 + 40 * m.Breath); Set(2, m.F3 * size, m.B3); Set(3, m.F4 * size, 220); Set(4, Upper[0] * size, 300); Set(5, Upper[1] * size, 400); }
            // The next cycle is never quite like the last. A rough voice skips and doubles its beats.
            phase += m.Pitch * jitter / Dsp.Rate;
            if (phase >= 1) { phase -= 1; beat++; jitter = 1 + (.008 + .11 * m.Rough) * dice.Gauss(); shimmer = 1 + (.04 + .35 * m.Rough) * dice.Gauss(); every = beat % 2 == 0 ? 1 : 1 - .75 * m.Rough; if (beat % 3 == 0) every *= 1 - .4 * m.Rough; }
            // Air through the folds: it opens slowly and is cut off fast.
            double open = .62 + .25 * m.Breath, u = phase / open, glottis = u < 1 ? u * u * (3 - 4 * u + u * u * .0) * 1.0 : 0, pulse = (glottis - flow) * Dsp.Rate / Max(60, m.Pitch) * .16; flow = glottis; tilt += (1 - .82 * m.Tilt) * (pulse - tilt);
            double white = dice.White(); noiseLow += .55 * (white - noiseLow);
            double source = m.Voice * tilt * shimmer * every + m.Breath * noiseLow * .30 * (m.Voice > .02 ? .45 + .9 * (u < 1 ? u : 0) : 1) * (1 + .25 * flutter[i]);
            double x = source; for (int k = 0; k < 6; k++) { double v = a[k] * x + b[k] * z[2 * k] + c[k] * z[2 * k + 1]; z[2 * k + 1] = z[2 * k]; z[2 * k] = v + Dsp.Dust; x = v; }
            if (m.Hiss > 0) { hiss.Run(white, m.HissHz, m.HissQ); x += m.Hiss * hiss.Bp * .5; }
            // What escapes past the teeth never went through the hollow of the mouth.
            if (m.Air > 0) { lips.Run(white, 5200 + .8 * m.F2, .7); x += m.Air * lips.Bp * (1 + .3 * flutter[i]); }
            // A wet throat: spit that bubbles.
            if (wet > 0) { low += .004 * (white - low); x *= 1 + wet * Tanh(40 * low); }
            y[i] = x;
        }
        return y.High(55);
    }

    // ---------------------------------------------------------------- speech

    enum Kind { Vowel, Soft, Nose, Hiss, Stop, Rest }
    sealed record Sound(Kind Kind, double Ms, double F1, double F2, double F3, double Voice = 1, double F1b = 0, double F2b = 0, double F3b = 0, double HissHz = 0, double HissQ = 1, double Hiss = 0, double Tail = 0);
    static readonly Dictionary<string, Sound> Sounds = new()
    {
        ["IY"] = new(Kind.Vowel, 130, 290, 2270, 2980), ["IH"] = new(Kind.Vowel, 95, 410, 1950, 2550), ["EH"] = new(Kind.Vowel, 110, 560, 1800, 2500), ["AE"] = new(Kind.Vowel, 145, 690, 1690, 2440), ["AA"] = new(Kind.Vowel, 150, 740, 1130, 2450), ["AO"] = new(Kind.Vowel, 150, 580, 890, 2430),
        ["UH"] = new(Kind.Vowel, 95, 450, 1060, 2280), ["UW"] = new(Kind.Vowel, 130, 320, 960, 2250), ["AH"] = new(Kind.Vowel, 105, 630, 1210, 2450), ["ER"] = new(Kind.Vowel, 140, 480, 1320, 1680), ["AX"] = new(Kind.Vowel, 58, 500, 1450, 2480), ["IX"] = new(Kind.Vowel, 58, 420, 1780, 2500),
        ["EY"] = new(Kind.Vowel, 150, 480, 1950, 2550, 1, 330, 2230, 2850), ["OW"] = new(Kind.Vowel, 155, 540, 1020, 2350, 1, 390, 820, 2280), ["AY"] = new(Kind.Vowel, 170, 740, 1200, 2480, 1, 400, 2030, 2600), ["AW"] = new(Kind.Vowel, 170, 740, 1300, 2460, 1, 430, 920, 2300), ["OY"] = new(Kind.Vowel, 175, 530, 880, 2380, 1, 380, 1950, 2520),
        ["W"] = new(Kind.Soft, 65, 300, 640, 2200, .85), ["Y"] = new(Kind.Soft, 60, 275, 2230, 2960, .85), ["L"] = new(Kind.Soft, 70, 370, 1080, 2720, .85), ["R"] = new(Kind.Soft, 70, 330, 1120, 1530, .85),
        ["M"] = new(Kind.Nose, 95, 270, 1050, 2200, .75), ["N"] = new(Kind.Nose, 78, 270, 1600, 2550, .75), ["NG"] = new(Kind.Nose, 80, 280, 2150, 2700, .75),
        ["S"] = new(Kind.Hiss, 110, 330, 1720, 2550, 0, HissHz: 6600, HissQ: 1.5, Hiss: .5), ["Z"] = new(Kind.Hiss, 80, 300, 1720, 2550, .55, HissHz: 6400, HissQ: 1.4, Hiss: .3), ["SH"] = new(Kind.Hiss, 115, 320, 1850, 2600, 0, HissHz: 3300, HissQ: 1.3, Hiss: .5), ["ZH"] = new(Kind.Hiss, 80, 300, 1850, 2600, .55, HissHz: 3200, HissQ: 1.2, Hiss: .3),
        ["F"] = new(Kind.Hiss, 95, 340, 1050, 2250, 0, HissHz: 5200, HissQ: .5, Hiss: .20), ["V"] = new(Kind.Hiss, 60, 290, 1050, 2250, .7, HissHz: 4800, HissQ: .5, Hiss: .09), ["TH"] = new(Kind.Hiss, 95, 330, 1350, 2550, 0, HissHz: 6200, HissQ: .5, Hiss: .15), ["DH"] = new(Kind.Hiss, 45, 290, 1350, 2550, .75, HissHz: 5800, HissQ: .5, Hiss: .06), ["HH"] = new(Kind.Hiss, 92, 0, 0, 0, 0),
        ["P"] = new(Kind.Stop, 105, 300, 860, 2150, 0, HissHz: 650, HissQ: .5, Hiss: .7), ["T"] = new(Kind.Stop, 95, 300, 1780, 2650, 0, HissHz: 4600, HissQ: .9, Hiss: .7), ["K"] = new(Kind.Stop, 118, 300, 1900, 2350, 0, HissHz: 2000, HissQ: 1.8, Hiss: 1.0),
        ["CH"] = new(Kind.Stop, 165, 310, 1820, 2600, 0, HissHz: 3300, HissQ: 1.2, Hiss: .75, Tail: 42), ["JH"] = new(Kind.Stop, 140, 290, 1820, 2600, .4, HissHz: 3200, HissQ: 1.2, Hiss: .7, Tail: 40),
        ["B"] = new(Kind.Stop, 75, 260, 860, 2150, .4, HissHz: 900, HissQ: .7, Hiss: .4), ["D"] = new(Kind.Stop, 70, 260, 1780, 2650, .4, HissHz: 3900, HissQ: .9, Hiss: .5), ["G"] = new(Kind.Stop, 75, 260, 1900, 2300, .4, HissHz: 1900, HissQ: 1.8, Hiss: .6),
        ["'"] = new(Kind.Rest, 55, 480, 1400, 2450, 0), [","] = new(Kind.Rest, 190, 480, 1400, 2450, 0), ["."] = new(Kind.Rest, 380, 480, 1400, 2450, 0),
    };

    /// <summary>
    /// Say a line written in ARPAbet, with 1 after a stressed vowel, 2 after a half stressed one, a comma for a short pause and
    /// a point for a long one. Voice from 0, a whisper, to 1. Pace stretches time.
    /// </summary>
    public static double[] Say(Dice dice, string line, double pitch, double voice, double breath, double pace, double rough = 0, double size = 1, double most = 99)
    {
        var parts = new List<(Sound Sound, int Stress, double Ms)>(); foreach (string word in line.Split((char[])[' ', '/'], StringSplitOptions.RemoveEmptyEntries)) { string name = word.TrimEnd('0', '1', '2'); int stress = word.Length > name.Length ? word[^1] - '0' : 0; var s = Sounds[name]; double ms = s.Ms * (s.Kind == Kind.Vowel ? stress switch { 1 => 1.22, 2 => 1.0, _ => .82 } : 1); parts.Add((s, stress, ms)); }
        // The last syllable before a pause is drawn out.
        for (int i = 0; i < parts.Count; i++) if (i + 1 == parts.Count || parts[i + 1].Sound.Kind == Kind.Rest) for (int j = i; j >= 0 && j > i - 5 && parts[j].Sound.Kind != Kind.Rest; j--) { bool vowel = parts[j].Sound.Kind == Kind.Vowel; parts[j] = parts[j] with { Ms = parts[j].Ms * (vowel ? 1.5 : 1.18) }; if (vowel) break; }
        double total = parts.Sum(p => p.Ms) * pace / 1000; if (total > most) pace *= most / total;
        int lead = 20, count = lead + (int)(parts.Sum(p => p.Ms * pace) / 2) + 90; var track = new Moment[count]; var starts = new double[parts.Count + 1]; starts[0] = lead; for (int i = 0; i < parts.Count; i++) starts[i + 1] = starts[i] + parts[i].Ms * pace / 2;
        // Where the mouth wants to be in each sound. Air before a vowel already has the shape of the vowel.
        (double, double, double) Mouth(int i, bool end) { i = Clamp(i, 0, parts.Count - 1); var s = parts[i].Sound; if (s.F1 == 0) { return i + 1 < parts.Count ? Mouth(i + 1, false) : (500, 1450, 2450); } if (s.Kind == Kind.Stop && s.HissHz is 2000 or 1900 && s.F2 == 1900) { var next = parts[Min(i + 1, parts.Count - 1)].Sound; double f2 = next.Kind is Kind.Vowel or Kind.Soft ? Clamp(next.F2 * 1.08 + 120, 1050, 2350) : 1900; return (s.F1, f2, f2 > 1700 ? 2500 : 2200); } return end && s.F1b > 0 ? (s.F1b, s.F2b, s.F3b) : (s.F1, s.F2, s.F3); }
        double phrase = lead, phraseEnd = 0; var sway = Dsp.Drift(count * 2 / 1000.0 + .1, 2.2, dice); double accent = 0;
        for (int i = 0, n = 0; n < count; n++)
        {
            while (i < parts.Count - 1 && n >= starts[i + 1]) i++;
            var (s, stress, _) = parts[i]; double length = starts[i + 1] - starts[i], u = Clamp((n - starts[i]) / length, 0, 1), fromStart = (n - starts[i]) * 2, toEnd = (starts[i + 1] - n) * 2;
            if (s.Kind == Kind.Rest) { phrase = starts[i + 1]; phraseEnd = 0; } if (phraseEnd == 0) { int j = i; while (j < parts.Count && (parts[j].Sound.Kind != Kind.Rest || j == i)) j++; phraseEnd = starts[Min(j, parts.Count)]; }
            // Glide from one mouth to the next around the border between them.
            var (a1, a2, a3) = Mouth(i, false); var (b1, b2, b3) = Mouth(i, true); double inside = s.F1b > 0 ? Dsp.Ease((u - .25) / .6) : 0; double f1 = a1 + (b1 - a1) * inside, f2 = a2 + (b2 - a2) * inside, f3 = a3 + (b3 - a3) * inside;
            double reach = Min(42 * Sqrt(pace), length);
            // Lips and tongue let go of an m or an n all at once. The first resonance jumps, or it would be a w.
            double Snap(int a, int b) => parts[a].Sound.Kind == Kind.Nose || parts[b].Sound.Kind == Kind.Nose ? .3 : 1;
            if (i > 0 && fromStart < reach) { var (p1, p2, p3) = Mouth(i - 1, true); double w = .5 - .5 * Dsp.Ease(fromStart / reach); f1 += (p1 - f1) * (.5 - .5 * Dsp.Ease(fromStart / reach / Snap(i - 1, i))); f2 += (p2 - f2) * w; f3 += (p3 - f3) * w; } if (i + 1 < parts.Count && toEnd < reach) { var (q1, q2, q3) = Mouth(i + 1, false); double w = .5 - .5 * Dsp.Ease(toEnd / reach); f1 += (q1 - f1) * (.5 - .5 * Dsp.Ease(toEnd / reach / Snap(i, i + 1))); f2 += (q2 - f2) * w; f3 += (q3 - f3) * w; }
            // The tune of a tired man: it falls through the phrase, lifts a little on what matters and sinks at the end.
            double way = Clamp((n - phrase) / Max(1, phraseEnd - phrase), 0, 1); double want = s.Kind == Kind.Vowel ? stress == 1 ? 1 : stress == 2 ? .45 : 0 : accent * .985; accent += .05 * (want - accent);
            double hz = pitch * (1.13 - .20 * way - (way > .85 ? .10 * (way - .85) / .15 : 0)) * (1 + .15 * accent) * (1 + .02 * sway[n * Step]);
            double loudV = s.Voice, loudH = 0, air = 1, b1w = 70, hissHz = Max(200, s.HissHz), hissQ = s.HissQ, push = 1.0;
            // K and g break open where the next vowel begins.
            if (s.Kind == Kind.Stop && s.F2 == 1900) (hissHz, push) = f2 > 1700 ? (2750.0, 2.0) : (f2 * 1.12, 1.0);
            switch (s.Kind)
            {
                case Kind.Vowel: loudV = .82 + .22 * (stress == 1 ? 1 : 0); break;
                case Kind.Nose: b1w = 130; air = .5; break;
                case Kind.Hiss: loudH = s.Hiss * Min(1, Min(fromStart, toEnd) / 28 + .15); air = s.HissHz == 0 ? 1.5 : .12; if (s.HissHz == 0) loudV = 0; break;
                case Kind.Rest: loudV = 0; air = 0; if (fromStart < 60 && i > 0 && parts[i - 1].Sound.Kind == Kind.Vowel) air = .5 * (1 - fromStart / 60); break;
                case Kind.Stop:
                    // Closed, then a burst, then the breath that follows it.
                    double shut = length * 2 * (s.Voice > 0 ? .66 : .5), after = fromStart - shut; bool last = i + 1 >= parts.Count || parts[i + 1].Sound.Kind is Kind.Rest;
                    if (after < 0) { loudV = s.Voice * .35; air = 0; b1w = 300; } else { loudH = push * s.Hiss * Exp(-after / (s.Tail > 0 ? s.Tail : s.Voice > 0 ? 6 : 11)); loudV = s.Voice > 0 ? .7 : 0; air = s.Voice > 0 ? .5 : last ? .5 * Exp(-after / 30) : 1.15; }
                    break;
            }
            double edge = Min(1, Min(n - lead + 6, count - n) / 14.0); if (n >= starts[^1]) { loudV *= Max(0, 1 - (n - starts[^1]) / 28); air *= Max(0, 1 - (n - starts[^1]) / 45); loudH = 0; } if (n < lead) { loudV = 0; loudH = 0; }
            var m = new Moment { F1 = f1, F2 = f2, F3 = f3, F4 = 3500, B1 = b1w, B2 = 95, B3 = 150, Pitch = hz, Voice = loudV * voice * Max(0, edge), Breath = air * (breath + (s.Voice == 0 ? .35 * voice : 0)) * Max(0, edge) * (s.Kind == Kind.Vowel ? 1 : .85), Rough = rough, Hiss = loudH * (.55 + .45 * Max(breath, voice)), HissHz = hissHz, HissQ = hissQ, Tilt = .35 + .3 * (1 - (stress == 1 ? 1 : 0)), Air = .05 * air * breath * Max(0, edge) };
            if (voice < .3) { m.F1 *= 1.12; m.B1 += 40; m.B2 += 30; }
            // Between two sentences he breathes in.
            if (s.Kind == Kind.Rest && length * 2 > 260 && i + 1 < parts.Count) { double draw = Sin(PI * Clamp((u - .3) / .62, 0, 1)); m.Breath = .30 * draw * (breath + .4 * voice); m.Air = .035 * draw; m.F1 = 480; m.F2 = 1650; m.F3 = 2700; m.B1 = 160; }
            // Nothing in a mouth jumps. Follow the wish within a few milliseconds.
            if (n > 0) { var o = track[n - 1]; double k = .55; m.Voice = o.Voice + k * (m.Voice - o.Voice); m.Breath = o.Breath + k * (m.Breath - o.Breath); m.F1 = o.F1 + .4 * (m.F1 - o.F1); m.F2 = o.F2 + .4 * (m.F2 - o.F2); m.F3 = o.F3 + .4 * (m.F3 - o.F3); m.B1 = o.B1 + .4 * (m.B1 - o.B1); m.Tilt = o.Tilt + .1 * (m.Tilt - o.Tilt); m.Air = o.Air + .5 * (m.Air - o.Air); }
            track[n] = m;
        }
        return Sing(dice, track, size);
    }

    /// <summary>A voice from inside a steel helmet: a small hard room around the mouth, and slits instead of lips.</summary>
    public static double[] Behind(this double[] x, double how) { var inside = ((double[])x.Clone()).Helmet(); return x.Scale(1 - how).Mix(inside, 0, how); }
    static double[] Helmet(this double[] x) => x.Bell(420, 3, 5).Bell(980, 5, 6).Bell(1750, 6, 5).Bell(2900, 5, 3).Walls(new(4), .3, .0006, .0042, 7, 7000);

    // ---------------------------------------------------------------- without words

    /// <summary>A cry, from curves over its length: pitch in hertz, voice, breath, roughness, and how open the mouth is.</summary>
    public static double[] Cry(Dice dice, double seconds, Curve pitch, Curve voice, Curve breath, Curve rough, Curve open, double front = 1300, double size = 1, double wet = 0, double shake = .02)
    {
        var track = new Moment[(int)(seconds * 500)]; var a = Dsp.Drift(seconds + .1, 7, dice); var b = Dsp.Drift(seconds + .1, 2.3, dice);
        for (int n = 0; n < track.Length; n++)
        {
            double u = (double)n / track.Length, o = open.At(u), edge = Min(1, Min(n, track.Length - n) / 8.0); int i = n * Step;
            track[n] = new() { F1 = (260 + 560 * o) * (1 + .05 * a[i]), F2 = front * (1 + .10 * b[i]) * (.85 + .2 * o), F3 = 2450 * (1 + .04 * a[i]), F4 = 3500, B1 = 90, B2 = 110, B3 = 170, Pitch = pitch.At(u) * (1 + shake * a[i] + .5 * shake * b[i]), Voice = voice.At(u) * edge, Breath = breath.At(u) * edge, Rough = rough.At(u), Tilt = .2, Air = .045 * breath.At(u) * edge };
        }
        return Sing(dice, track, size, wet);
    }
    static Curve C(params (double, double)[] p) => new(p);

    /// <summary>Behind a blow: the air is pressed out, and the folds only catch it for a moment. Power from 0, a breath, to 1, a shout.</summary>
    public static double[] Effort(Dice dice, double hz, double power, double size, double rough)
    {
        double s = dice.Between(.22, .32) + .16 * power, top = hz * (1.2 + .5 * power) * dice.Between(.94, 1.08), wide = dice.Between(1080, 1500);
        return Cry(dice, s, C((0, hz * .8), (.16, top), (.4, top * .86), (1, hz * .55)), C((0, 0), (.12, .10 + .45 * power), (.35, .25 * power), (.6, .04), (1, 0)), C((0, .2), (.1, 1.2), (.45, 1.6), (1, 0)), C((0, .5), (.2, .12 + .5 * rough), (.5, .5), (1, .8)), C((0, .15), (.15, .5 + .5 * power), (.6, .45), (1, .2)), wide, size, .1, .04).Mix(Steel.Snap(dice, 300, 1800, .012, .06), 0, .05);
    }
    public static double[] Hurt(Dice dice, double hz, double power, double size, double rough)
    {
        double s = dice.Between(.34, .5) + .25 * power, top = hz * dice.Between(1.5, 2.0), wide = dice.Between(1150, 1550);
        return Cry(dice, s, C((0, hz), (.09, top), (.35, top * .78), (1, hz * .6)), C((0, .1), (.08, .8), (.3, .5), (.6, .15), (1, 0)), C((0, .5), (.1, 1.2), (.5, 1.7), (1, .2)), C((0, .5), (.12, .10 + .5 * rough), (.45, .4), (1, .8)), C((0, .3), (.12, .95), (.5, .6), (1, .25)), wide, size, .1, .045);
    }
    public static double[] Dying(Dice dice, double hz, double size, double rough, double wet)
    {
        double s = dice.Between(1.3, 1.9); return Cry(dice, s, C((0, hz * 1.5), (.15, hz * 1.3), (.6, hz * .8), (1, hz * .5)), C((0, .3), (.06, 1), (.4, .5), (.75, .22), (1, 0)), C((0, .6), (.4, .8), (.8, 1), (1, 0)), C((0, .5 * rough), (.5, .5 * rough + .1), (1, .9)), C((0, .4), (.08, .95), (.5, .7), (1, .25)), 1250, size, .5 * wet, .035);
    }
    /// <summary>Somebody falls and there is no ground. The cry gets smaller, and the air takes over.</summary>
    public static double[] Plunge(Dice dice, double hz, double size)
    {
        double s = dice.Between(1.7, 2.1); var y = Cry(dice, s, C((0, hz * 1.4), (.08, hz * 2.7), (.35, hz * 2.4), (1, hz * 1.5)), C((0, .2), (.05, 1), (.5, .8), (1, .3)), C((0, .9), (.5, .7), (1, .5)), C((0, .4), (.12, .06), (1, .2)), C((0, .4), (.07, 1), (.5, .85), (1, .6)), 1250, size, 0, .035).Level(1);
        double fall = s + .3; for (int i = 0; i < y.Length; i++) { double u = (double)i / y.Length; y[i] *= Pow(1 - .93 * u, 1.6); } var low = 0.0; for (int i = 0; i < y.Length; i++) { double k = .75 - .62 * i / y.Length; low += k * (y[i] - low); y[i] = low; }
        return Dsp.New(fall).Mix(y).Mix(Steel.Gust(dice, fall, 300, 900, .5).Level(1), 0, .22).Fade(.002, .3);
    }
    /// <summary>In and out, behind a visor.</summary>
    public static double[] Pant(Dice dice, bool inward, double force)
    {
        double s = dice.Between(.42, .55) + .25 * (1 - force); return Cry(dice, s, C((0, 90)), C((0, 0), (.4, inward ? 0 : .05 * force), (1, 0)), C((0, 0), (inward ? .6 : .2, .8 + .5 * force), (1, 0)), C((0, .3)), C((0, inward ? .15 : .5), (1, inward ? .3 : .35)), inward ? 1700 : 1250);
    }

    /// <summary>A thrall moans the way a sleeper does who is not allowed to wake.</summary>
    public static double[] Moan(Dice dice) { double s = dice.Between(1.3, 2.3), hz = dice.Between(95, 135); return Cry(dice, s, C((0, hz * .9), (.3, hz * 1.15), (.7, hz), (1, hz * .75)), C((0, 0), (.25, .7), (.7, .5), (1, 0)), C((0, .3), (.5, .5), (1, .8)), C((0, .5), (1, .8)), C((0, .1), (.5, .55), (1, .2)), dice.Between(850, 1150), .97, .35, .03).Low(5000); }
    /// <summary>A strigoi. The throat is too dry for a voice, so several things in it sound at once.</summary>
    public static double[] Shriek(Dice dice, double seconds, double top)
    {
        var a = Cry(dice, seconds, C((0, top * .45), (.12, top), (.55, top * .86), (1, top * .4)), C((0, .2), (.08, 1), (.6, .8), (1, 0)), C((0, 1), (1, 1.3)), C((0, .7), (.4, .35), (1, 1)), C((0, .4), (.2, 1), (1, .5)), 1900, 1.18, .5, .05);
        var b = Cry(dice, seconds, C((0, top * .31), (.2, top * .52), (1, top * .22)), C((0, .3), (.1, .8), (1, 0)), C((0, .5)), C((0, 1)), C((0, .5), (.2, .9), (1, .4)), 1500, 1.05, .6, .07);
        return a.Level(1).Mix(b.Level(1), 0, .6).Drive(2.2).High(180).Low(9500);
    }
    public static double[] Hiss(Dice dice)
    {
        double s = dice.Between(.7, 1.2); var y = Cry(dice, s, C((0, 70)), C((0, 0)), C((0, .2), (.15, 1.4), (.6, 1), (1, 0)), C((0, 1)), C((0, .2), (.3, .5), (1, .3)), 1900, 1.05).Level(1); var air = Dsp.White(s, dice); var move = Dsp.Drift(s, 6, dice); var rattle = Dsp.Drift(s, 38, dice); var f = new Svf();
        for (int i = 0; i < y.Length && i < air.Length; i++) { double u = (double)i / air.Length, e = Pow(Sin(PI * Pow(u, .45)), 1.4); f.Run(air[i], 4300 * Pow(2, .3 * move[i] - .3 * u), .9); y[i] = y[i] * (.8 + .5 * rattle[i]) + .75 * f.Bp * e * (.75 + .5 * rattle[i]); }
        return y.High(300).Low(11000);
    }
    /// <summary>Low and wet, with the ribs in it.</summary>
    public static double[] Growl(Dice dice, double seconds, double hz, double size) { var x = Cry(dice, seconds, C((0, hz), (.3, hz * 1.6), (1, hz * .7)), C((0, 0), (.15, 1), (.7, .8), (1, 0)), C((0, 1), (.5, 1.3), (1, 1)), C((0, .9), (.3, .55), (1, .95)), C((0, .15), (.3, .75), (1, .25)), 900, size, .35, .04); return x.Level(1).Drive(2.2).Low(5000); }
    /// <summary>Teeth: quick dry clicks, for those who crawl on ceilings.</summary>
    public static double[] Clicks(Dice dice) { var y = Dsp.New(.9); double at = 0, gap = .045; while (at < .7) { y.Mix(Dsp.Ring(Steel.Chatter(dice, .006, 1, .001, .00012), .05, [new(dice.Between(1100, 1500), .012, 1), new(dice.Between(2300, 2900), .009, .8), new(4300, .006, .4)]).Level(1), at, dice.Between(.4, 1) * (1 - at)); at += gap * dice.Between(.7, 1.4); gap *= dice.Between(.85, 1.12); } return y; }
    /// <summary>One who sleeps in a stone box, and has not needed air for years.</summary>
    public static double[] Sleeper(Dice dice) { double s = dice.Between(2.6, 3.6); return Cry(dice, s, C((0, 60)), C((0, 0), (.6, .10), (1, 0)), C((0, 0), (.3, .7), (.48, .05), (.7, .9), (1, 0)), C((0, 1)), C((0, .1), (.35, .3), (.5, .1), (.75, .5), (1, .2)), 1300, .98, .4).Low(3400); }

    /// <summary>Radu loses his manners.</summary>
    public static double[] Roar(Dice dice, double seconds)
    {
        var y = Growl(dice, seconds, 62, .84).Mix(Cry(dice, seconds, C((0, 105), (.2, 190), (.6, 165), (1, 80)), C((0, .1), (.12, 1), (.7, .8), (1, 0)), C((0, .8), (1, 1)), C((0, .5), (.5, .4), (1, .9)), C((0, .3), (.2, 1), (1, .4)), 1150, .87, .3, .04).Level(1), 0, .9).Mix(Cry(dice, seconds, C((0, 52), (.2, 94), (1, 40)), C((0, .1), (.15, 1), (1, 0)), C((0, .3)), C((0, 1)), C((0, .3), (.2, .9), (1, .3)), 900, .8, .5).Level(1), .01, .7);
        return y.Level(1).Drive(1.8).Walls(dice, .2, .01, .1);
    }

    /// <summary>A wolf, or three, across a valley.</summary>
    public static double[] Howl(Dice dice, int wolves)
    {
        var y = Dsp.New(7.5);
        for (int w = 0; w < wolves; w++)
        {
            double s = dice.Between(3.2, 4.8), hz = dice.Between(330, 430) * (1 + .07 * w), at = w * dice.Between(.5, 1.3); int n = (int)(s * Dsp.Rate); var x = new double[n]; var drift = Dsp.Drift(s, 3, dice); double phase = 0; var bend = C((0, .62), (.10, 1), (.55, dice.Between(1.04, 1.12)), (.85, .95), (1, .6));
            for (int i = 0; i < n; i++) { double u = (double)i / n, e = Pow(Sin(PI * Pow(u, .7)), .8); phase += Tau * hz * bend.At(u) * (1 + .006 * drift[i] + .004 * Sin(Tau * 5.4 * u * s)) / Dsp.Rate; x[i] = e * (Sin(phase) + .30 * Sin(2 * phase) + .13 * Sin(3 * phase) + .05 * Sin(4 * phase)); }
            y.Mix(x.Mix(Dsp.Pink(s, dice).Band(hz * 1.3, 2).Shape(t => .25 * Sin(PI * t / s))), at, 1 - .25 * w);
        }
        // What the valley makes of it.
        var far = y.Low(1500); var echo = Dsp.New(7.5); foreach (var (d, g) in new[] { (.43, .4), (.71, .33), (1.13, .24), (1.7, .16) }) echo.Mix(((double[])far.Clone()).Low(900), d, g); return far.Mix(echo).Walls(dice, .5, .03, .3, 14, 1200).Fade(.05, 1);
    }

    /// <summary>A raven has an opinion.</summary>
    public static double[] Raven(Dice dice)
    {
        var y = Dsp.New(1.6); int calls = 1 + dice.Pick(3); double at = 0; for (int k = 0; k < calls; k++) { double s = dice.Between(.28, .4), hz = dice.Between(290, 360); var c = Cry(dice, s, C((0, hz * .9), (.25, hz * 1.1), (1, hz * .75)), C((0, .3), (.12, 1), (.7, .8), (1, 0)), C((0, 1)), C((0, .45), (1, .8)), C((0, .6), (.25, 1.1), (1, .6)), 1500, 1.3, .1, .03); y.Mix(c.Level(1).Drive(2), at, 1 - .15 * k); at += s + dice.Between(.08, .2); }
        return y.High(450).Low(5200).Walls(dice, .3, .02, .2, 10, 2200);
    }

    /// <summary>The fallen, all at once and none of them clearly: the oath in whispers that do not keep time.</summary>
    public static Stereo Fallen(Dice dice, double seconds)
    {
        const double Blend = 3; var y = new Stereo(seconds + Blend + 6);
        const string Oath = "F IY1 D EH M S EH R V AA1 B OW , UH1 S K W EH AA D M AO1 R T EH M ."; for (int k = 0; k < 26; k++) { var x = Say(dice, Oath, dice.Between(80, 120), 0, 1, dice.Between(1.1, 1.8), size: dice.Between(.92, 1.08)); y.Add(x.Level(1).Low(dice.Between(2500, 6500)), dice.Unit() * (seconds + Blend - 1), dice.Between(.2, 1), dice.White()); }
        for (int c = 0; c < 2; c++) { var x = c == 0 ? y.L : y.R; Array.Clear(x, (int)((seconds + Blend) * Dsp.Rate), x.Length - (int)((seconds + Blend) * Dsp.Rate)); }
        return new Stereo(y.L[..(int)((seconds + Blend) * Dsp.Rate)], y.R[..(int)((seconds + Blend) * Dsp.Rate)]).Weave(Blend);
    }
}
