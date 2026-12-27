using System.Diagnostics;
using System.Runtime.InteropServices;
using static System.Math;

/// <summary>Seeded noise and choices. The same name always gives the same sound.</summary>
sealed class Dice(int seed)
{
    private readonly Random _random = new(seed);
    private double _spare = double.NaN;
    public double Unit() => _random.NextDouble();
    public double Between(double low, double high) => low + (high - low) * _random.NextDouble();
    /// <summary>A value around 1 that is as often half as it is double when spread is 2.</summary>
    public double Around(double spread) => Pow(spread, 2 * _random.NextDouble() - 1);
    public double White() => 2 * _random.NextDouble() - 1;
    public int Pick(int count) => _random.Next(count);
    public double Gauss()
    {
        if (!double.IsNaN(_spare)) { double s = _spare; _spare = double.NaN; return s; }
        double u = Max(1e-12, Unit()), v = Tau * Unit(), r = Sqrt(-2 * Log(u));
        _spare = r * Sin(v); return r * Cos(v);
    }
    public static int Seed(string text) { uint h = 2166136261; foreach (char c in text) h = (h ^ c) * 16777619; return (int)(h & 0x7fffffff); }
}

/// <summary>Points in time joined by smooth or straight segments. Holds the first and the last value outside.</summary>
sealed class Curve(params (double T, double V)[] points)
{
    public double At(double t)
    {
        if (t <= points[0].T) return points[0].V;
        for (int i = 1; i < points.Length; i++)
            if (t < points[i].T)
            {
                double u = (t - points[i - 1].T) / (points[i].T - points[i - 1].T);
                return points[i - 1].V + (points[i].V - points[i - 1].V) * u * u * (3 - 2 * u);
            }
        return points[^1].V;
    }
}

/// <summary>A second-order filter with fixed settings, after Robert Bristow-Johnson's cookbook.</summary>
struct Biquad
{
    private double _b0, _b1, _b2, _a1, _a2, _z1, _z2;
    public double Run(double x) { double y = _b0 * x + _z1; _z1 = _b1 * x - _a1 * y + _z2; _z2 = _b2 * x - _a2 * y + Dsp.Dust; return y; }
    private static Biquad Of(double b0, double b1, double b2, double a0, double a1, double a2) => new() { _b0 = b0 / a0, _b1 = b1 / a0, _b2 = b2 / a0, _a1 = a1 / a0, _a2 = a2 / a0 };
    private static (double Cos, double Alpha) Prepare(double hz, double q) { double w = Tau * Min(hz, .49 * Dsp.Rate) / Dsp.Rate; return (Cos(w), Sin(w) / (2 * q)); }
    public static Biquad Low(double hz, double q = .7071) { var (c, a) = Prepare(hz, q); return Of((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a); }
    public static Biquad High(double hz, double q = .7071) { var (c, a) = Prepare(hz, q); return Of((1 + c) / 2, -1 - c, (1 + c) / 2, 1 + a, -2 * c, 1 - a); }
    /// <summary>Unity gain at the centre.</summary>
    public static Biquad Band(double hz, double q) { var (c, a) = Prepare(hz, q); return Of(a, 0, -a, 1 + a, -2 * c, 1 - a); }
    public static Biquad Bell(double hz, double q, double db) { var (c, a) = Prepare(hz, q); double g = Pow(10, db / 40); return Of(1 + a * g, -2 * c, 1 - a * g, 1 + a / g, -2 * c, 1 - a / g); }
    public static Biquad ShelfLow(double hz, double db) => Shelf(hz, db, 1);
    public static Biquad ShelfHigh(double hz, double db) => Shelf(hz, db, -1);
    private static Biquad Shelf(double hz, double db, int side)
    {
        double g = Pow(10, db / 40); var (c, _) = Prepare(hz, 1); double w = Tau * Min(hz, .49 * Dsp.Rate) / Dsp.Rate, a = Sin(w) / 2 * Sqrt(2), r = 2 * Sqrt(g) * a, s = side;
        return Of(g * (g + 1 - s * (g - 1) * c + r), s * 2 * g * (g - 1 - s * (g + 1) * c), g * (g + 1 - s * (g - 1) * c - r), g + 1 + s * (g - 1) * c + r, -s * 2 * (g - 1 + s * (g + 1) * c), g + 1 + s * (g - 1) * c - r);
    }
}

/// <summary>A state variable filter whose corner may move on every sample without clicks.</summary>
struct Svf
{
    private double _s1, _s2;
    public double Lp, Bp, Hp;
    /// <summary>Bp is scaled to unity at the centre.</summary>
    public void Run(double x, double hz, double q)
    {
        double g = Tan(PI * Clamp(hz, 5, .47 * Dsp.Rate) / Dsp.Rate), k = 1 / q, a = 1 / (1 + g * (g + k));
        double v3 = x - _s2, v1 = a * (_s1 + g * v3), v2 = _s2 + g * v1;
        _s1 = 2 * v1 - _s1 + Dsp.Dust; _s2 = 2 * v2 - _s2; Lp = v2; Bp = v1 * k; Hp = x - k * v1 - v2;
    }
}

/// <summary>One way a solid body rings.</summary>
readonly record struct Mode(double Hz, double T60, double Gain);

/// <summary>Buffers of mono samples at 48 kHz and everything that is done to them.</summary>
static class Dsp
{
    public const int Rate = 48000;
    /// <summary>Keeps a filter that rings out from reaching the numbers that a processor is very slow with.</summary>
    public const double Dust = 1e-30;
    public static double[] New(double seconds) => new double[Max(1, (int)Ceiling(seconds * Rate))];
    public static double Db(double db) => Pow(10, db / 20);
    public static double Ease(double t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    public static double Hz(double note) => 440 * Pow(2, (note - 69) / 12);

    public static double[] Mix(this double[] into, double[] from, double at = 0, double gain = 1)
    {
        int first = (int)Round(at * Rate);
        for (int i = Max(0, -first); i < from.Length && i + first < into.Length; i++) into[i + first] += from[i] * gain;
        return into;
    }
    public static double[] Scale(this double[] x, double gain) { for (int i = 0; i < x.Length; i++) x[i] *= gain; return x; }
    public static double[] Shape(this double[] x, Func<double, double> gain) { for (int i = 0; i < x.Length; i++) x[i] *= gain((double)i / Rate); return x; }
    public static double[] Through(this double[] x, Biquad filter) { for (int i = 0; i < x.Length; i++) x[i] = filter.Run(x[i]); return x; }
    public static double[] Low(this double[] x, double hz, double q = .7071) => x.Through(Biquad.Low(hz, q));
    public static double[] High(this double[] x, double hz, double q = .7071) => x.Through(Biquad.High(hz, q));
    public static double[] Band(this double[] x, double hz, double q) => x.Through(Biquad.Band(hz, q));
    public static double[] Bell(this double[] x, double hz, double q, double db) => x.Through(Biquad.Bell(hz, q, db));
    /// <summary>Round the peaks off, more the harder it is driven. Small signals keep their level times drive.</summary>
    public static double[] Drive(this double[] x, double drive) { for (int i = 0; i < x.Length; i++) x[i] = Tanh(x[i] * drive); return x; }
    public static double[] Fade(this double[] x, double attack, double release)
    {
        int a = (int)(attack * Rate), r = (int)(release * Rate);
        for (int i = 0; i < a && i < x.Length; i++) x[i] *= Ease((double)i / a);
        for (int i = 0; i < r && i < x.Length; i++) x[x.Length - 1 - i] *= Ease((double)i / r);
        return x;
    }
    public static double Peak(this double[] x) { double p = 0; foreach (double v in x) p = Max(p, Abs(v)); return p; }
    /// <summary>Take away what is too low to hear, where there is any. It moves nothing but the speaker, and a reverb piles it up until the limiter has no room left.</summary>
    public static double[] Steady(this double[] x) { double all = 0, deep = 0; foreach (double v in x) all += v * v; foreach (double v in ((double[])x.Clone()).Low(18).Low(18)) deep += v * v; return deep < .01 * all ? x : x.High(24); }
    public static double[] Level(this double[] x, double peak) { double p = x.Peak(); return p > 0 ? x.Scale(peak / p) : x; }
    /// <summary>The loudest stretch of the given length, as a root mean square.</summary>
    public static double Loudest(this double[] x, double seconds)
    {
        int n = Min(x.Length, Max(1, (int)(seconds * Rate))); double sum = 0, best = 0;
        for (int i = 0; i < x.Length; i++) { sum += x[i] * x[i]; if (i >= n) sum -= x[i - n] * x[i - n]; best = Max(best, sum); }
        return Sqrt(best / n);
    }

    public static double[] White(double seconds, Dice dice) { var x = New(seconds); for (int i = 0; i < x.Length; i++) x[i] = dice.White(); return x; }
    /// <summary>Noise that loses 3 dB per octave, close to unit peak.</summary>
    public static double[] Pink(double seconds, Dice dice)
    {
        var x = New(seconds); double a = 0, b = 0, c = 0, d = 0, e = 0, f = 0, g = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double w = dice.White(); a = .99886 * a + w * .0555179; b = .99332 * b + w * .0750759; c = .969 * c + w * .153852; d = .8665 * d + w * .3104856; e = .55 * e + w * .5329522; f = -.7616 * f - w * .016898;
            x[i] = .11 * (a + b + c + d + e + f + g + w * .5362); g = w * .115926;
        }
        return x;
    }
    /// <summary>A slow random curve between -1 and 1 that turns about `hz` times a second.</summary>
    public static double[] Drift(double seconds, double hz, Dice dice)
    {
        var x = New(seconds); int knots = (int)(seconds * hz) + 4; var k = new double[knots]; for (int i = 0; i < knots; i++) k[i] = dice.White();
        for (int i = 0; i < x.Length; i++)
        {
            double p = (double)i / Rate * hz; int j = (int)p; double t = p - j, a = k[Max(0, j - 1)], b = k[j], c = k[j + 1], d = k[j + 2];
            x[i] = ((((.5 * (d - a) + 1.5 * (b - c)) * t + a - 2.5 * b + 2 * c - .5 * d) * t) + .5 * (c - a)) * t + b;
        }
        return x;
    }

    /// <summary>Let a force excite a set of modes. This is how anything hard sounds when it is struck.</summary>
    public static double[] Ring(double[] force, double seconds, IEnumerable<Mode> modes)
    {
        var y = New(seconds); int last = force.Length; while (last > 1 && force[last - 1] == 0) last--;
        foreach (var m in modes)
        {
            if (m.Hz is < 15 or > 21000 || m.Gain == 0) continue;
            double w = Tau * m.Hz / Rate, r = Pow(10, -3 / (m.T60 * Rate)), a1 = 2 * r * Cos(w), a2 = -r * r, g = m.Gain * Sin(w), y1 = 0, y2 = 0;
            int stop = Min(y.Length, last + (int)(1.6 * m.T60 * Rate));
            for (int i = 0; i < stop; i++) { double v = a1 * y1 + a2 * y2 + (i < last ? g * force[i] : 0); y2 = y1; y1 = v; y[i] += v; }
        }
        return y;
    }
    /// <summary>
    /// A wooden box around a string: dozens of narrow resonances. A vibrato runs over them, so every overtone shimmers in its
    /// own time. That, more than the wave itself, is what tells the ear that something is bowed.
    /// </summary>
    public static double[] Wood(this double[] x, double low, double high, int count, double depth, int seed)
    {
        var dice = new Dice(seed); var y = (double[])x.Clone(); y.Scale(1 - .5 * depth);
        for (int k = 0; k < count; k++)
        {
            double hz = low * Pow(high / low, (k + dice.Between(.1, .9)) / count), q = dice.Between(9, 24), g = depth * dice.Around(2.2) * (dice.Unit() < .5 ? -1.7 : 1.7); var f = Biquad.Band(hz, q);
            for (int i = 0; i < x.Length; i++) y[i] += g * f.Run(x[i]);
        }
        return y;
    }
    /// <summary>One push of a contact: half a sine wave with unit area.</summary>
    public static void Push(this double[] force, double at, double width, double strength)
    {
        double n = Max(1.5, width * Rate); double start = at * Rate;
        for (int i = (int)Ceiling(start); i < start + n && i < force.Length; i++) if (i >= 0) force[i] += strength * Sin(PI * (i - start) / n) * PI / 2 / n;
    }
    /// <summary>A few echoes from walls close by, so that a dry sound has a place.</summary>
    public static double[] Walls(this double[] x, Dice dice, double amount, double near = .006, double far = .042, int count = 9, double dark = 3800)
    {
        var y = (double[])x.Clone();
        for (int k = 0; k < count; k++)
        {
            double u = (double)(k + 1) / count, delay = near * Pow(far / near, u) * dice.Between(.9, 1.1); var low = Biquad.Low(dark * (1.25 - .75 * u));
            int d = (int)(delay * Rate); double g = amount * (1.05 - u) * (dice.Unit() < .5 ? -1 : 1);
            for (int i = d; i < y.Length; i++) y[i] += g * low.Run(x[i - d]);
        }
        return y;
    }
}

/// <summary>A pair of channels.</summary>
sealed class Stereo(double[] left, double[] right)
{
    public readonly double[] L = left, R = right;
    public Stereo(double seconds) : this(Dsp.New(seconds), Dsp.New(seconds)) { }
    public double Seconds => (double)L.Length / Dsp.Rate;
    /// <summary>Add a mono sound at a place from -1, left, to 1, right.</summary>
    public Stereo Add(double[] x, double at = 0, double gain = 1, double pan = 0)
    {
        double a = (Clamp(pan, -1, 1) + 1) * PI / 4; L.Mix(x, at, gain * Cos(a) * Sqrt(2)); R.Mix(x, at, gain * Sin(a) * Sqrt(2)); return this;
    }
    public Stereo Add(Stereo x, double at = 0, double gain = 1) { L.Mix(x.L, at, gain); R.Mix(x.R, at, gain); return this; }
    public Stereo Each(Func<double[], double[]> change) { var (l, r) = (change(L), change(R)); if (!ReferenceEquals(l, L)) l.AsSpan(0, L.Length).CopyTo(L); if (!ReferenceEquals(r, R)) r.AsSpan(0, R.Length).CopyTo(R); return this; }
    public Stereo Scale(double gain) { L.Scale(gain); R.Scale(gain); return this; }
    public double Peak() => Max(L.Peak(), R.Peak());
    /// <summary>Fold what sounds after the end back over the start, so that the result loops without a seam.</summary>
    public Stereo Loop(double seconds)
    {
        var y = new Stereo(seconds);
        for (int i = 0; i < L.Length; i++) { y.L[i % y.L.Length] += L[i]; y.R[i % y.R.Length] += R[i]; }
        return y;
    }
    /// <summary>Cross-fade the end of a bed of noise into its start.</summary>
    public Stereo Weave(double blend)
    {
        int n = (int)(blend * Dsp.Rate), length = L.Length - n; var y = new Stereo((double)length / Dsp.Rate);
        for (int i = 0; i < length && i < y.L.Length; i++)
        {
            double u = i < n ? (double)i / n : 1, a = Sin(u * PI / 2), b = i < n ? Cos(u * PI / 2) : 0;
            y.L[i] = a * L[i] + (b > 0 ? b * L[i + length] : 0); y.R[i] = a * R[i] + (b > 0 ? b * R[i + length] : 0);
        }
        return y;
    }
}

/// <summary>
/// A hall: sixteen delay lines that feed each other through a Hadamard matrix, each a little out of tune over time and
/// darker with every pass. Early echoes come from the walls of a box.
/// </summary>
sealed class Hall(double seconds, double size = 1, double dark = 5200, double low = 1.15, double delay = .022, int seed = 5)
{
    public Stereo Of(Stereo x, double tail)
    {
        const int N = 16; var y = new Stereo(x.Seconds + tail); var dice = new Dice(seed);
        int[] primes = [1433, 1601, 1867, 2053, 2251, 2399, 2617, 2797, 3019, 3221, 3433, 3643, 3863, 4099, 4337, 4567];
        var lines = new double[N][]; var length = new double[N]; var gain = new double[N]; var bass = new double[N]; var damp = new double[N]; var phase = new double[N]; var speed = new double[N]; var lowState = new double[N]; var state = new double[N];
        double k = Exp(-Tau * dark / Dsp.Rate), kl = Exp(-Tau * 240 / Dsp.Rate);
        for (int i = 0; i < N; i++)
        {
            length[i] = primes[i] * size; lines[i] = new double[(int)length[i] + 64]; gain[i] = Pow(10, -3 * length[i] / Dsp.Rate / seconds); bass[i] = Pow(10, -3 * length[i] / Dsp.Rate / (seconds * low)) - gain[i];
            phase[i] = dice.Between(0, Tau); speed[i] = Tau * dice.Between(.11, .53) / Dsp.Rate; damp[i] = 0;
        }
        int pre = (int)(delay * Dsp.Rate), n = y.L.Length; var v = new double[N]; int head = 0;
        var early = Enumerable.Range(0, 14).Select(i => (Delay: (int)((.007 + .068 * Pow((i + 1) / 14.0, 1.4)) * size * dice.Between(.88, 1.12) * Dsp.Rate), Gain: .42 * Pow(.86, i) * (dice.Unit() < .5 ? -1 : 1), Pan: dice.White())).ToArray();
        // Smear the input first, so that a drum does not rattle.
        var smear = new[] { 229, 331, 557, 787 }.Select(d => (Left: new double[(int)(d * Sqrt(size)) + 1], Right: new double[(int)(d * 1.07 * Sqrt(size)) + 1])).ToArray();
        for (int t = 0; t < n; t++)
        {
            double l = t - pre >= 0 && t - pre < x.L.Length ? x.L[t - pre] : 0, r = t - pre >= 0 && t - pre < x.R.Length ? x.R[t - pre] : 0;
            foreach (var (a, b) in smear)
            {
                int i = t % a.Length, j = t % b.Length; double u = a[i], w = b[j]; a[i] = l + .62 * u; l = u - .62 * a[i]; b[j] = r + .62 * w; r = w - .62 * b[j];
            }
            for (int i = 0; i < N; i++)
            {
                var line = lines[i]; phase[i] += speed[i]; double p = head - length[i] - 9 * (1 + Sin(phase[i])); int whole = (int)Floor(p); double f = p - whole; int m = line.Length;
                double s = line[((whole % m) + m) % m] * (1 - f) + line[(((whole + 1) % m) + m) % m] * f;
                damp[i] = s + k * (damp[i] - s) + Dsp.Dust; lowState[i] = damp[i] + kl * (lowState[i] - damp[i]); v[i] = damp[i] * gain[i] + lowState[i] * bass[i];
            }
            double outL = 0, outR = 0; for (int i = 0; i < N; i++) if ((i & 1) == 0) outL += v[i] * ((i & 2) == 0 ? 1 : -1); else outR += v[i] * ((i & 2) == 0 ? 1 : -1);
            for (int step = 1; step < N; step <<= 1) for (int i = 0; i < N; i += 2 * step) for (int j = i; j < i + step; j++) { double a = v[j], b = v[j + step]; v[j] = a + b; v[j + step] = a - b; }
            for (int i = 0; i < N; i++) { var line = lines[i]; line[head % line.Length] = v[i] * .25 + ((i & 1) == 0 ? l : r) * ((i & 4) == 0 ? .5 : -.5); }
            head++;
            y.L[t] = .5 * outL; y.R[t] = .5 * outR;
        }
        foreach (var e in early)
            for (int t = 0; t < x.L.Length && t + e.Delay < n; t++) { double m = .5 * (x.L[t] + x.R[t]) * e.Gain; y.L[t + e.Delay] += (m + .35 * e.Gain * x.L[t]) * (1 - .6 * e.Pan) * .5; y.R[t + e.Delay] += (m + .35 * e.Gain * x.R[t]) * (1 + .6 * e.Pan) * .5; }
        return y;
    }
    /// <summary>The dry sound with the hall around it.</summary>
    public Stereo Around(Stereo x, double wet, double tail, double dry = 1) => Of(x, tail).Scale(wet).Add(x, 0, dry);
}

/// <summary>Writes the finished sounds and keeps the list of them.</summary>
sealed class Book(string folder, string[] only)
{
    public readonly SortedDictionary<string, string> Lines = new(StringComparer.Ordinal);
    private readonly List<(string Name, Action Work)> _work = [];
    public bool Wants(string name) => only.Length == 0 || only.Any(o => name.StartsWith(o, StringComparison.Ordinal));

    /// <summary>Several takes of a mono sound. Each is brought to the same loudness, and no peak passes -1 dB.</summary>
    public void Takes(string name, int count, Func<int, Dice, double[]> make, double loudness = -16, double quality = 4, int rate = 48000)
    {
        if (Wants(name)) for (int k = 0; k < count; k++) { int take = k; _work.Add(($"{name}_{take}", () => Save($"{name}_{take}", [Trim(make(take, new(Dice.Seed($"{name}/{take}"))).Steady())], loudness, .08, quality, rate))); }
    }
    /// <summary>Something said. It ends in a second of silence, so that a game that runs a little late never hears it begin again.</summary>
    public void Said(string name, Func<Dice, Stereo> make, double loudness, double quality, int rate = 48000)
    {
        if (Wants(name)) _work.Add((name, () => { var s = make(new(Dice.Seed(name))); double[][] all = ReferenceEquals(s.L, s.R) ? [s.L] : [s.L, s.R]; Save(name, [.. all.Select(c => c.Fade(.004, .05).Concat(Dsp.New(1)).ToArray())], loudness, .4, quality, rate); }));
    }
    /// <summary>One stereo sound, such as a bed or a stem. Level is the gain, or null to bring it to the loudness.</summary>
    public void Wide(string name, Func<Dice, Stereo> make, double? loudness = -20, double quality = 4, int rate = 48000)
    {
        if (Wants(name)) _work.Add((name, () => { var s = make(new(Dice.Seed(name))); Save(name, ReferenceEquals(s.L, s.R) ? [s.L] : [s.L, s.R], loudness, 3, quality, rate); }));
    }
    /// <summary>A mono sound that loops, such as a fire. It is saved from end to end, without fades.</summary>
    public void Bed(string name, int count, Func<Dice, double[]> make, double loudness = -20, double quality = 2)
    {
        if (Wants(name)) for (int k = 0; k < count; k++) { string full = $"{name}_{k}"; _work.Add((full, () => Save(full, [make(new(Dice.Seed(full)))], loudness, 3, quality, 48000))); }
    }
    /// <summary>
    /// A piece of music in layers that fit over each other. All of them get the gain that brings the whole to the loudness,
    /// so the balance between them stays as it was played.
    /// </summary>
    public void Layers(string name, double loudness, double quality, params (string Name, Func<Dice, Stereo> Play)[] layers)
    {
        if (Wants(name)) _work.Add((name, () =>
        {
            var played = new (string Name, Stereo Sound)[layers.Length]; Parallel.For(0, layers.Length, i => played[i] = (layers[i].Name, layers[i].Play(new(Dice.Seed(name + layers[i].Name))))); var whole = new Stereo(played.Max(p => p.Sound.Seconds)); foreach (var p in played) whole.Add(p.Sound);
            double power = 0; foreach (var c in new[] { whole.L, whole.R }) power += Pow(((double[])c.Clone()).Through(Biquad.ShelfHigh(1680, 4)).High(38, .5).Loudest(3), 2);
            double gain = Dsp.Db(loudness - 10 * Log10(power / 2 + 1e-20)); foreach (var p in played) { string full = p.Name.Length > 0 ? $"{name}_{p.Name}" : name; p.Sound.Scale(gain); Save(full, [p.Sound.L, p.Sound.R], null, 3, quality, 48000); if (p.Name != "") lock (Lines) Lines[name] = string.Join("\n", Lines.GetValueOrDefault(name), Lines[full]).Trim(); }
        }));
    }
    public void Run() => Parallel.ForEach(_work, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, w =>
    {
        var clock = Stopwatch.StartNew(); w.Work(); Console.WriteLine($"{Lines[w.Name]}  ({clock.Elapsed.TotalSeconds:F1} s)");
    });

    private static double Power(double[] x) { double sum = 0; foreach (double v in x) sum += v * v; return sum; }

    private static double[] Trim(double[] x)
    {
        // Cut the silence at the end, and fade the last of the tail.
        double floor = x.Peak() * .0012; int end = x.Length; while (end > 1 && Abs(x[end - 1]) < floor) end--;
        return x[..Min(x.Length, end + 200)].Fade(.0004, Min(.03, .2 * end / Dsp.Rate));
    }

    private void Save(string name, double[][] channels, double? loudness, double window, double quality, int rate)
    {
        int n = channels[0].Length;
        // The browser fetches every one of these. Ask for no more samples a second than the sound has treble for, and for
        // half the bits: what stays lies under the sound itself.
        double Above(double hz) => 10 * Log10(channels.Sum(c => Power(((double[])c.Clone()).High(hz, .5412).High(hz, 1.3066))) / (channels.Sum(c => Power(((double[])c.Clone()).High(300))) + 1e-20) + 1e-20);
        if (rate == 48000) rate = Above(10800) < -26 ? 24000 : Above(14500) < -26 ? 32000 : 48000;
        quality = Max(0, quality - (rate == 48000 && n < 2 * Dsp.Rate ? 2 : 3)); // A crack of wood or steel needs more than a hum does.

        // Weigh the loudness as the ear does, after ITU-R BS.1770.
        double power = 0, peak = 0;
        foreach (var c in channels)
        {
            var heard = ((double[])c.Clone()).Through(Biquad.ShelfHigh(1680, 4)).High(38, .5); power += Pow(heard.Loudest(window), 2); peak = Max(peak, c.Peak());
        }
        double level = 10 * Log10(power / channels.Length + 1e-20), gain = loudness is { } want ? Dsp.Db(want - level) : 1, limit = Dsp.Db(-1);
        var data = new float[n * channels.Length];
        for (int c = 0; c < channels.Length; c++)
        {
            var x = channels[c];
            for (int i = 0; i < n; i++)
            {
                // Straight up to -5 dB, then bend into the ceiling.
                double v = x[i] * gain, a = Abs(v); const double Knee = .56; if (a > Knee) v = CopySign(Knee + (limit - Knee) * Tanh((a - Knee) / (limit - Knee)), v);
                data[i * channels.Length + c] = (float)v;
            }
        }
        Directory.CreateDirectory(folder);
        var info = new ProcessStartInfo("ffmpeg") { RedirectStandardInput = true, UseShellExecute = false };
        foreach (string a in new[] { "-loglevel", "error", "-y", "-f", "f32le", "-ar", $"{Dsp.Rate}", "-ac", $"{channels.Length}", "-i", "-", "-ar", $"{rate}", "-c:a", "libvorbis", "-q:a", FormattableString.Invariant($"{quality}"), "-fflags", "+bitexact", "-flags:a", "+bitexact", "-map_metadata", "-1", Path.Combine(folder, name + ".ogg") }) info.ArgumentList.Add(a);
        using var process = Process.Start(info)!; process.StandardInput.BaseStream.Write(MemoryMarshal.AsBytes<float>(data)); process.StandardInput.Close(); process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException($"ffmpeg failed on {name}.");
        lock (Lines) Lines[name] = $"{name,-22} {(double)n / Dsp.Rate,6:F2} s  {level + (loudness is null ? 0 : 20 * Log10(gain)),6:F1} dB  peak {20 * Log10(peak * gain + 1e-9),6:F1} dB";
    }
}
