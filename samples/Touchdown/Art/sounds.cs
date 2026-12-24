#!/usr/bin/env dotnet
#:property AllowUnsafeBlocks=true
// Builds Assets/sounds from public-domain (CC0) recordings: layers, pitch, space, loops and the score.
//   dotnet run --file Art/sounds.cs -- <folder with the source .wav files> Assets/sounds [name ...]
// Sources are single clips of FSD50K, named by their Freesound number. ASSETS.md lists them. Needs ffmpeg for the Ogg files.
using System.Diagnostics;
using static System.MathF;

const int Rate = 48000;
string source = args[0], target = args[1]; Directory.CreateDirectory(target); var only = args.Skip(2).ToHashSet(); var cache = new System.Collections.Concurrent.ConcurrentDictionary<int, float[]>(); var used = new System.Collections.Concurrent.ConcurrentDictionary<int, byte>(); var report = new System.Collections.Concurrent.ConcurrentBag<string>(); Mix.Room = Echo;

// Reading -----------------------------------------------------------------------------------------------------------

float[] Load(int id)
{
    used[id] = 1;
    return cache.GetOrAdd(id, _ =>
    {
        var b = File.ReadAllBytes($"{source}/{id}.wav"); int p = 12, rate = 44100, channels = 1; float[] s = [];
        while (p + 8 <= b.Length)
        {
            string tag = System.Text.Encoding.ASCII.GetString(b, p, 4); int n = BitConverter.ToInt32(b, p + 4); p += 8;
            if (tag == "fmt ") { channels = BitConverter.ToInt16(b, p + 2); rate = BitConverter.ToInt32(b, p + 4); if (BitConverter.ToInt16(b, p + 14) != 16) throw new InvalidDataException("16 bit only"); }
            if (tag == "data") { n = Math.Min(n, b.Length - p); s = new float[n / 2 / channels]; for (int i = 0; i < s.Length; i++) for (int c = 0; c < channels; c++) s[i] += BitConverter.ToInt16(b, p + (i * channels + c) * 2) / 32768f / channels; }
            p += n + (n & 1);
        }
        return Speed(s, rate / (float)Rate);
    });
}

// Tape speed: 0.5 is an octave down and twice as long.
float[] Speed(float[] s, float speed)
{
    if (speed > 1.02f) s = Low(s, Rate * .45f / speed, 2);
    var o = new float[(int)(s.Length / speed)]; for (int i = 0; i < o.Length; i++)
    {
        double x = i * (double)speed; int k = (int)x; float f = (float)(x - k); float A(int j) => j < 0 || j >= s.Length ? 0 : s[j]; float a = A(k - 1), b = A(k), c = A(k + 1), d = A(k + 2);
        o[i] = b + .5f * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)));
    }
    return o;
}

/// A piece of a recording: seconds from, length, speed, with short fades and its peak at 1.
float[] Cut(int id, float from = 0, float length = 99, float speed = 1, float fadeOut = .08f, float fadeIn = .003f)
{
    var s = Load(id); int a = Math.Clamp((int)(from * Rate), 0, s.Length - 10), n = Math.Min((int)(length * Rate), s.Length - a); return Top(Fade(Speed(s[a..(a + n)], speed), fadeIn, fadeOut / speed));
}

/// Loudest moment of a recording, with a little before it.
float[] Hit(int id, float length = 3, float speed = 1, float before = .012f)
{
    var s = Load(id); int best = 0; float top = 0; for (int i = 0; i < s.Length; i++) if (Abs(s[i]) > top) { top = Abs(s[i]); best = i; }
    int first = best; for (int i = best; i > Math.Max(0, best - Rate / 6); i--) if (Abs(s[i]) > top * .25f) first = i;
    return Cut(id, Math.Max(0, first / (float)Rate - before), length, speed, length * .4f);
}

// Shaping -----------------------------------------------------------------------------------------------------------

float[] Fade(float[] s, float a, float b) { int n = s.Length, x = Math.Min((int)(a * Rate), n), y = Math.Min((int)(b * Rate), n); var o = (float[])s.Clone(); for (int i = 0; i < x; i++) o[i] *= i / (float)x; for (int i = 0; i < y; i++) { float k = i / (float)y; o[n - 1 - i] *= k * k; } return o; }
float[] Top(float[] s, float to = 1) { float t = 1e-6f; foreach (float v in s) t = Max(t, Abs(v)); return Gain(s, to / t); }
float[] Level(float[] s, float rms) { double e = 1e-12; foreach (float v in s) e += v * v; return Gain(s, rms / (float)Math.Sqrt(e / s.Length)); }
float[] Gain(float[] s, float g) { var o = new float[s.Length]; for (int i = 0; i < o.Length; i++) o[i] = s[i] * g; return o; }
float[] Shape(float[] s, Func<float, float> at) { var o = new float[s.Length]; for (int i = 0; i < o.Length; i++) o[i] = s[i] * at(i / (float)Rate); return o; }
float[] Pass(float[] s, float hz, bool high, int times)
{
    float w = 2 * PI * Min(hz, Rate * .47f) / Rate, c = Cos(w), a = Sin(w) / 1.41421f, n = 1 + a, b1 = high ? -(1 + c) / n : (1 - c) / n, b0 = high ? (1 + c) / 2 / n : (1 - c) / 2 / n, a1 = -2 * c / n, a2 = (1 - a) / n; var o = (float[])s.Clone();
    for (int t = 0; t < times; t++) { double x1 = 0, x2 = 0, y1 = 0, y2 = 0; for (int i = 0; i < o.Length; i++) { double x = o[i], y = b0 * x + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; o[i] = (float)y; } }
    return o;
}
float[] Low(float[] s, float hz, int times = 1) => Pass(s, hz, false, times);
float[] High(float[] s, float hz, int times = 1) => Pass(s, hz, true, times);
/// Lift everything above 3 kHz by some decibels.
float[] Air(float[] s, float db) { var h = High(s, 3000); float g = Pow(10, db / 20) - 1; var o = new float[s.Length]; for (int i = 0; i < o.Length; i++) o[i] = s[i] + h[i] * g; return o; }
float Slow(float t, float hz, int seed) { t *= hz; int k = (int)Floor(t); float f = t - k; f = f * f * (3 - 2 * f); float H(int i) { uint h = (uint)(i * 374761393 + seed * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f * 2 - 1; } return H(k) + (H(k + 1) - H(k)) * f; }
float[] Sub(float seconds, float from, float to, float decay, float bend = 9) { var o = new float[(int)(seconds * Rate)]; double p = 0; for (int i = 0; i < o.Length; i++) { float t = i / (float)Rate; p += (to + (from - to) * Exp(-t * bend)) / Rate; o[i] = Sin((float)(p % 1) * 2 * PI) * Exp(-t * decay) * Min(1, t * 400); } return Fade(o, 0, .1f); }

// Texture: overlapping grains from good stretches of recordings, wrapped at the end so that it loops without a seam.
float[] Cloth((int Id, float From, float To)[] parts, float seconds, float speed, float grain, int seed, bool wrap = true)
{
    int n = (int)(seconds * Rate); var o = new float[n]; var d = new Random(seed); int size = (int)(grain * Rate), hop = size / 2, count = n / hop; hop = n / count; size = hop * 2; var src = parts.Select(p => { var s = Load(p.Id); return Level(Speed(s[(int)(p.From * Rate)..Math.Min(s.Length, (int)(p.To * Rate))], speed), .2f); }).ToArray();
    for (int g = 0; g < count; g++)
    {
        var s = src[d.Next(src.Length)]; int from = d.Next(Math.Max(1, s.Length - size)); float back = d.Next(2) == 0 ? 1 : 1;
        for (int i = 0; i < size && from + i < s.Length; i++) { int k = g * hop + i; if (k >= n) { if (!wrap) break; k -= n; } o[k] += s[from + i] * Sin(PI * (i + .5f) / size) * back; }
    }
    return o;
}

float[] Echo(float[] s, float seconds, float bright, float early, int seed, bool wrap)
{
    // A room or a street: scattered early reflections, then a tail that darkens.
    var d = new Random(seed); var h = new float[(int)(seconds * Rate)]; float low = 0;
    for (int i = 0; i < h.Length; i++) { float t = i / (float)Rate, k = 1 - Exp(-2 * PI * (400 + bright * Exp(-t * 4 / seconds)) / Rate); low += ((float)d.NextDouble() * 2 - 1 - low) * k; h[i] = low * Exp(-6.9f * t / seconds) * Min(1, t / early); }
    for (int e = 0; e < 14; e++) h[(int)(early * (.25f + 1.6f * (float)d.NextDouble()) * Rate) % h.Length] += ((float)d.NextDouble() * 2 - 1) * 3f * Exp(-e * .13f);
    double q = 0; foreach (float v in h) q += v * v; return Fold(s, Gain(h, 1 / (float)Math.Sqrt(q)), wrap);
}
float[] Fold(float[] a, float[] b, bool wrap)
{
    int n = 1; while (n < a.Length + b.Length) n <<= 1; var x = new System.Numerics.Complex[n]; for (int i = 0; i < a.Length; i++) x[i] += a[i]; for (int i = 0; i < b.Length; i++) x[i] += new System.Numerics.Complex(0, b[i]);
    Fft(x, false); var y = new System.Numerics.Complex[n]; for (int i = 0; i < n; i++) { var p = x[i]; var q = System.Numerics.Complex.Conjugate(x[(n - i) % n]); y[i] = (p + q) * .5 * ((p - q) * new System.Numerics.Complex(0, -.5)); }
    Fft(y, true); int length = wrap ? a.Length : a.Length + b.Length; var o = new float[length]; for (int i = 0; i < a.Length + b.Length; i++) o[wrap ? i % a.Length : i] += (float)y[i].Real; return o;
}
static void Fft(System.Numerics.Complex[] x, bool inverse)
{
    int n = x.Length; for (int i = 1, j = 0; i < n; i++) { int bit = n >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) (x[i], x[j]) = (x[j], x[i]); }
    for (int len = 2; len <= n; len <<= 1) { int half = len / 2; var w = new System.Numerics.Complex[half]; for (int k = 0; k < half; k++) w[k] = System.Numerics.Complex.FromPolarCoordinates(1, (inverse ? 2 : -2) * Math.PI * k / len); System.Threading.Tasks.Parallel.For(0, n / len, i => { int at = i * len; for (int k = 0; k < half; k++) { var u = x[at + k]; var v = x[at + k + half] * w[k]; x[at + k] = u + v; x[at + k + half] = u - v; } }); }
    if (inverse) for (int i = 0; i < n; i++) x[i] /= n;
}

// Recipes -----------------------------------------------------------------------------------------------------------

int[] cracks = [183453, 183450, 109359, 164472, 386224, 144890, 351422, 183451, 354104, 403642]; cracks = [.. cracks.Where(i => File.Exists($"{source}/{i}.wav"))];
int[] bits = [354099, 354097, 400653, 422623, 406093, 104003]; int[] stones = [369109, 369075, 332668, 13862, 386224, 321143]; int[] sheets = [340494, 340583, 340566, 332058, 334683, 48980]; int[] panes = [353626, 343756, 422240, 347648, 367624, 203372, 147867];

/// A part of a timber building: a dull blow, joints that let go one after another, boards that splinter, light pieces that land.
Mix Timber(int seed, float seconds, float size)
{
    var d = new Random(seed); float In(float a, float b) => a + (b - a) * (float)d.NextDouble(); var m = new Mix(seconds);
    m.Add(Low(Hit(d.Next(2) == 0 ? 186952 : 366088, 1.6f, In(.8f, 1.1f)), 170), 0, .55f * size); m.Add(Sub(.8f, 74, 38, 5), 0, .5f * size); m.Add(Low(Hit(54850, .8f, In(.45f, .7f)), 900), .01f, .6f * size, In(-.4f, .4f));
    float t = 0; for (int i = 0; i < 9 + (int)(12 * size); i++) { int id = cracks[d.Next(cracks.Length)]; float k = i < 3 ? 1 : In(.25f, .8f); m.Add(High(Hit(id, In(.4f, 1.1f), In(.42f, .95f)), 90), t, k * .75f, In(-.8f, .8f)); t += i < 3 ? In(.02f, .07f) : -Log(1 - (float)d.NextDouble() * .96f) * seconds * .055f; }
    for (int i = 0; i < 6; i++) m.Add(High(Cut(bits[d.Next(bits.Length)], 0, 3, In(.6f, 1.1f), .4f), 200), In(.05f, seconds * .4f), In(.2f, .5f), In(-1, 1));
    m.Add(Shape(High(Hit(321143, 2.4f, In(.75f, 1)), 260), x => Exp(-x * 1.1f)), In(.15f, .35f), .4f, In(-.5f, .5f)); m.Add(Shape(Cut(78484, .3f, 3, In(.6f, .8f), 1), x => Exp(-x * 1.6f)), .1f, .22f, In(-.6f, .6f));
    return m.Space(1.1f, 3200, .02f, .16f, seed);
}

/// Masonry: weight first, then blocks that knock and grind, then grit.
Mix Masonry(int seed, float seconds)
{
    var d = new Random(seed); float In(float a, float b) => a + (b - a) * (float)d.NextDouble(); var m = new Mix(seconds);
    m.Add(Low(Hit(366088, 2.5f, In(.7f, .9f)), 240), 0, .8f); m.Add(Sub(1.1f, 66, 31, 3.6f), 0, .7f); m.Add(Low(Cut(366086, 1.5f, 4.5f, In(.75f, .95f), 2), 2600), 0, .55f);
    for (int i = 0; i < 34; i++) { float t = Pow((float)d.NextDouble(), 1.7f) * seconds * .72f, k = Exp(-t * 1.0f); m.Add(Low(High(Hit(stones[d.Next(stones.Length)], In(.12f, .5f), In(.38f, .85f)), 60), In(900, 3600)), t, In(.2f, .8f) * k, In(-.9f, .9f)); }
    for (int i = 0; i < 3; i++) m.Add(Low(High(Cut(391882, In(0, 7), 3, In(.4f, .6f), 1.5f, .1f), 120), 3800), In(.1f, .5f), .42f, In(-.8f, .8f));
    m.Add(Shape(High(Cut(367622, .5f, 4, In(.7f, .9f), 1.5f, .1f), 700), x => Exp(-x * .8f)), .12f, .34f, In(-.4f, .4f));
    return m.Space(1.3f, 2400, .025f, .18f, seed);
}

/// Sheet metal and light frames: a boom of the panel, a rattle, a tearing screech.
Mix Tin(int seed, float seconds, float size)
{
    var d = new Random(seed); float In(float a, float b) => a + (b - a) * (float)d.NextDouble(); var m = new Mix(seconds);
    m.Add(Hit(33913, .8f, In(.6f, .9f)), 0, .5f * size); m.Add(Low(Hit(400866, 1.2f, In(.5f, .8f)), 900), 0, .6f * size);
    for (int i = 0; i < 5 + (int)(6 * size); i++) m.Add(High(Hit(sheets[d.Next(sheets.Length)], In(.5f, 1.8f), In(.38f, .8f)), 110), i < 2 ? i * .04f : In(.05f, seconds * .5f), i < 2 ? .8f : In(.15f, .5f), In(-.8f, .8f));
    m.Add(Shape(Low(Cut(d.Next(2) == 0 ? 417658 : 417657, In(1, 5), 1.6f, In(.42f, .6f), .8f, .06f), 4200), x => Exp(-x * 1.3f)), In(.02f, .2f), .34f * size, In(-.5f, .5f));
    return m.Space(1.2f, 4200, .02f, .16f, seed);
}

Mix Panes(int seed)
{
    var d = new Random(seed); float In(float a, float b) => a + (b - a) * (float)d.NextDouble(); var m = new Mix(2.4f);
    for (int i = 0; i < 5; i++) m.Add(High(Hit(panes[d.Next(panes.Length)], In(.8f, 2), In(.62f, 1)), 240), i == 0 ? 0 : In(.01f, .5f), i == 0 ? .9f : In(.25f, .6f), In(-.8f, .8f)); m.Add(Low(Hit(155620, .5f, .8f), 1800), 0, .5f); return m.Space(.9f, 6000, .015f, .14f, seed);
}

Mix Sky(int seed)
{
    // A close strike: the tear, a blow, and a long roll that travels.
    var m = new Mix(7.5f); (int id, float from, float speed) = seed switch { 1 => (427417, 1.6f, .82f), 2 => (434126, 2.4f, .7f), _ => (240791, .7f, .62f) };
    m.Add(High(Hit(162260, 1.2f, .8f), 300), 0, .75f, -.1f); m.Add(High(Hit(183453, .5f, .6f), 500), .015f, .5f, .3f); m.Add(High(Hit(268552, 1.4f, .7f), 200), .05f, .5f, .2f);
    m.Add(Cut(id, from, 8, speed, 4), .04f, 1, -.15f); m.Add(Cut(427417, 2, 7, .6f, 3, .2f), .5f, .8f, .5f); m.Add(Cut(434126, 3, 6, .55f, 3, .3f), .9f, .7f, -.6f); m.Add(Low(Hit(366088, 5, .6f), 120), .03f, .9f); m.Add(Sub(2.2f, 60, 27, 1.8f), .02f, .8f);
    return m.Space(3.2f, 1500, .05f, .28f, seed);
}

Mix Passing(int seed)
{
    // Something heavy turns over as it passes the lens.
    var d = new Random(seed); float In(float a, float b) => a + (b - a) * (float)d.NextDouble(); var m = new Mix(1.7f); float side = d.Next(2) == 0 ? -1 : 1;
    int[] air = [60016, 60019, 367182]; m.Add(Speed(Cut(air[seed % 3], 0, 2), In(.42f, .62f)), .05f, .9f, -side * .6f); m.Add(Low(High(Cut(256862, 9.5f, 1.4f, In(.9f, 1.3f), .6f, .4f), 120), 2400), 0, .5f, side * .3f); m.Add(High(Cut(27738, 3, .9f, In(.8f, 1.1f), .4f, .3f), 300), .2f, .25f, side * .8f); return m.Space(.7f, 3000, .02f, .1f, seed);
}

Mix Bang()
{
    // The cut, the landing, the end of a building: felt more than heard.
    var m = new Mix(4.5f); m.Add(Sub(3.4f, 92, 27, 1.25f, 12), 0, 1); m.Add(Low(Hit(186949, 3, .7f), 1400), 0, .7f); m.Add(Low(Hit(430977, 4, .8f), 700), 0, .8f); m.Add(High(Low(Hit(187767, 2, .75f), 3500), 200), .004f, .3f); return m.Space(2.6f, 900, .04f, .3f, 5);
}

Mix Spark(int seed)
{
    // A transformer: the bang, the mains hum torn apart, and a shower that rains down.
    var d = new Random(seed); float In(float a, float b) => a + (b - a) * (float)d.NextDouble(); var m = new Mix(3.6f);
    m.Add(Hit(195181, 1, .7f), 0, .8f, -.2f); m.Add(Hit(186929, 2.2f, .9f), 0, .7f, .2f); m.Add(Sub(.8f, 80, 36, 4), 0, .6f); m.Add(High(Hit(162260, .8f, 1.1f), 700), 0, .45f);
    var buzz = new float[(int)(2.4f * Rate)]; for (int i = 0; i < buzz.Length; i++) { float t = i / (float)Rate; buzz[i] = Tanh(5 * Sin(2 * PI * 120 * t) + 4 * Sin(2 * PI * 360.7f * t) + 3 * Sin(2 * PI * 1080 * t)) * Exp(-t * 2.4f) * (Slow(t, 27, seed) > -.15f ? 1 : .05f); } m.Add(High(Low(buzz, 5200), 90), .01f, .42f);
    for (int i = 0; i < 6; i++) m.Add(High(Cut(396240, In(0, 3), 1.4f, In(.8f, 1.3f), .8f), 900), In(0, 1.1f), .6f, In(-.9f, .9f)); m.Add(Shape(High(Cut(198354, 19.5f, 4, 1.2f, 1), 1500), x => Exp(-x * 1.2f)), .1f, .4f, .3f); return m.Space(1.6f, 3500, .03f, .2f, seed);
}

Mix Groan(int seed)
{
    // Tons of steel that begin to give: tram rails and an iron gate, far below their own pitch.
    var m = new Mix(5); m.Add(Low(Cut(417658, seed == 1 ? .8f : 5, 1.5f, .27f, 2, .35f), 1900), 0, .8f, -.2f); m.Add(Low(Cut(399453, 0, 1.4f, .25f, 2, .3f), 1500), .5f, .75f, .3f); m.Add(Low(Cut(399449, .2f, 1.6f, .3f, 1.5f, .3f), 1300), 1.4f, .6f); m.Add(Low(Cut(14222, 1, 3, .5f, 1, .2f), 700), .2f, .6f); for (int i = 0; i < 5; i++) m.Add(Low(Hit(340493, .5f, .45f), 2600), .9f + i * .55f + .1f * Slow(i, 1, seed), .26f, i % 2 - .5f); return m.Space(2.2f, 1800, .05f, .26f, seed);
}

Mix Burst()
{
    // A million litres: the shell splits, a wall of water lands, and it runs.
    var m = new Mix(6); m.Add(Sub(2.4f, 70, 26, 1.7f), 0, .9f); m.Add(Low(Hit(366088, 4, .75f), 300), 0, .9f); m.Add(Tin(9, 3, 1).Mono(), .02f, .55f); m.Add(Shape(Cut(44880, 0, 6, .8f, 2, .12f), t => (t < .4f ? t / .4f : 1) * Exp(-Max(t - .5f, 0) * .85f)), .12f, .85f, -.35f); m.Add(Shape(Cut(222468, 2.8f, 5, .85f, 2, .15f), t => Exp(-t * .7f)), .2f, .7f, .45f);
    int[] water = [417992, 417752, 415670, 316744]; for (int i = 0; i < 8; i++) m.Add(Hit(water[i % 4], 2.2f, .45f + .06f * i), .05f + i * .13f, .5f, i % 2 == 0 ? -.8f : .8f); return m.Space(1.8f, 3500, .03f, .2f, 3);
}

Mix Wreck(int seed, float seconds)
{
    // A vehicle that lands: tyres, body, glass, and the frame under it.
    var m = new Mix(seconds); m.Add(Hit(426021, 2, seed == 1 ? .8f : .68f, .1f), 0, .9f); m.Add(Hit(332058, .9f, .7f), 0, .5f, .3f); m.Add(Hit(420356, 2.4f, .72f), .02f, .6f, -.4f); m.Add(Sub(.9f, 72, 36, 4.2f), 0, .7f); m.Add(Low(Hit(406197, 2, .6f), 800), 0, .7f); m.Add(High(Hit(367624, 1.2f, .85f), 300), .06f, .4f, .5f); m.Add(Tin(20 + seed, 2.4f, .7f).Mono(), .08f, .5f); return m.Space(1.3f, 3200, .02f, .17f, seed);
}

Mix Haul()
{
    // Box cars leave the rails: couplings, bogies, steel on steel.
    var m = new Mix(5.5f); for (int i = 0; i < 6; i++) { m.Add(Low(Hit(406197, 1.5f, .42f + .05f * i), 1300), i * .23f + .05f * Slow(i, 1, 3), .8f - .08f * i, i % 2 == 0 ? -.5f : .5f); m.Add(Hit(340493, 1, .42f + .04f * i), i * .23f, .4f, i % 2 == 0 ? .6f : -.6f); }
    m.Add(Low(Cut(417658, 1.5f, 2.2f, .5f, 1.6f, .1f), 5000), .25f, .55f, .3f); m.Add(Sub(2, 58, 29, 1.6f), 0, .8f); m.Add(Tin(31, 4, 1).Mono(), .3f, .55f); m.Add(Low(Hit(366088, 4, .7f), 260), 0, .7f); return m.Space(2.2f, 2400, .04f, .22f, 8);
}

// Beds: 24 seconds, no seam.
const float Long = 24;
Mix Roar()
{
    var m = new Mix(Long, true); float Beat(float t) => .74f + .26f * Slow(t % Long, 3.3f, 4);
    foreach (int s in (int[])[-1, 1])
    {
        m.Add(Low(Cloth([(44880, .5f, 9.5f), (383732, 1, 24)], Long, .34f, 5, 20 + s), 105, 2), 0, .8f, s * .4f); // Weight.
        m.Add(High(Low(Cloth([(276291, 8.2f, 11.5f), (330816, 6, 11)], Long, .5f, 2.6f, 30 + s), 620), 70), 0, .95f, s); // Jets, an octave down: the freight train in the sky.
        m.Add(Shape(High(Low(Cloth([(417660, 2.5f, 7), (340466, 9, 13)], Long, .46f, 1.9f, 40 + s), 900), 110), Beat), 0, .55f, s * .9f); m.Add(High(Low(Cloth([(379905, 2, 26)], Long, .7f, 3, 50 + s), 2600), 160), 0, .42f, s);
        m.Add(High(Cloth([(27738, 1, 7.8f), (256862, 9, 15)], Long, .8f, 2.4f, 60 + s), 350), 0, .24f, s * .8f);
    }
    // It has a voice. Animals, two octaves down, never twice the same.
    (int Id, float From, float Length, float Speed, float At, float Pan)[] voice = [(410343, .6f, 3, .42f, 1.2f, -.5f), (185069, 12.5f, 3, .4f, 6.5f, .6f), (253945, 2.5f, 2.6f, .3f, 11.4f, -.2f), (53760, 0, 2.6f, .36f, 16.4f, .5f), (429124, 0, 1.6f, .28f, 20.6f, -.6f)];
    foreach (var (id, from, length, speed, at, pan) in voice) m.Add(Low(High(Cut(id, from, length, speed, .9f, .5f), 45), 1100), at, .5f, pan);
    return m.Space(2.4f, 1200, .05f, .2f, 2).Swell((t, _) => .86f + .14f * Slow(t, .5f, 9) * Sin(PI * t / Long));
}
Mix Deep() { var m = new Mix(Long, true); foreach (int s in (int[])[-1, 1]) { m.Add(Low(Cloth([(44880, .5f, 9.5f), (379905, 2, 26)], Long, .3f, 6, 70 + s), 85, 2), 0, 1.2f, s * .3f); m.Add(High(Low(Cloth([(330816, 5, 12), (427417, 3, 9)], Long, .4f, 4, 80 + s), 260), 40), 0, .8f, s * .8f); } return m.Space(3, 500, .08f, .3f, 4); }
Mix Gale()
{
    var m = new Mix(Long, true);
    foreach (int s in (int[])[-1, 1]) { m.Add(High(Cloth([(182899, 1.4f, 3.6f), (82270, 2, 27), (420323, 0, 2.8f)], Long, .9f, 1.7f, 90 + s), 130), 0, .6f, s); m.Add(High(Low(Cloth([(27738, 1, 7.8f)], Long, .72f, 2.2f, 95 + s), 3000), 420), 0, .3f, s * .7f); m.Add(High(Cloth([(415236, 0, 10)], Long, .6f, 2, 97 + s), 1200), 0, .1f, s); }
    (int Id, float Speed, float At, float Pan)[] wires = [(422866, .5f, .5f, .7f), (422865, .42f, 7, -.7f), (422863, .62f, 12, .4f), (422866, .72f, 18.5f, -.5f)]; foreach (var (id, speed, at, pan) in wires) m.Add(Cut(id, 0, 7, speed, 1.5f, .8f), at, .17f, pan);
    return m.Space(1.4f, 3500, .03f, .14f, 6);
}
Mix Rain() { var m = new Mix(Long, true); foreach (int s in (int[])[-1, 1]) { m.Add(High(Cloth([(427549, 1.5f, 16)], Long, 1, 2.3f, 100 + s), 260), 0, .5f, s); m.Add(High(Cloth([(395105, 1, 18)], Long, 1.1f, 2.5f, 103 + s), 1400), 0, .5f, s * .9f); m.Add(High(Cloth([(232288, 1, 16)], Long, .9f, 2.1f, 106 + s), 1500), 0, .22f, s * .6f); } return m; }
/// Everything that is already in the air: hundreds of small hits without a beginning.
Mix Churn()
{
    var d = new Random(77); float In(float a, float b) => a + (b - a) * (float)d.NextDouble(); var m = new Mix(Long, true); int[] all = [.. cracks, .. cracks, .. bits, .. stones, .. sheets, .. sheets, .. panes];
    for (int i = 0; i < 620; i++) { float far = (float)d.NextDouble(); m.Add(Low(High(Hit(all[d.Next(all.Length)], In(.2f, .9f), In(.4f, .95f)), 90), 700 + 6500 * Pow(1 - far, 2)), In(0, Long - .01f), In(.12f, .5f) * (1.1f - far), In(-1, 1)); }
    foreach (int s in (int[])[-1, 1]) m.Add(Low(High(Cloth([(391882, 1, 10), (51105, 2, 7)], Long, .42f, 1.2f, 110 + s), 180), 2600), 0, .2f, s); return m.Space(1.8f, 2600, .03f, .3f, 7);
}
Mix Siren() { var m = new Mix(22); m.Add(High(Low(Cut(262278, 0, 22, 1, 3, 1), 3000, 2), 260, 2), 0, 1, -.25f); return m.Space(3.8f, 1500, .12f, .5f, 9); }
Mix Crossing() { var m = new Mix(3.2f, true); m.Add(Cloth([(200338, .6f, 6.6f)], 3.2f, .93f, 3.2f, 1), 0, 1); return m; }
Mix Horn() { var m = new Mix(4.4f); m.Add(High(Cut(434714, 11.2f, 4, 1, 1, .1f), 180), 0, .8f, -.1f); m.Add(High(Cut(434714, 11.2f, 4, .75f, 1, .1f), 150), .02f, .6f, .2f); return m.Space(2.6f, 1800, .08f, .35f, 3); }

Mix Neon()
{
    // The transformer of a neon sign: mains hum with the buzz of the tube.
    var m = new Mix(4, true); var s = new float[4 * Rate]; for (int i = 0; i < s.Length; i++) { float t = i / (float)Rate; s[i] = Tanh(4 * Sin(2 * PI * 120 * t)) + .4f * Sin(2 * PI * 240 * t) + .25f * Tanh(6 * Sin(2 * PI * 600 * t)); } m.Add(Low(High(s, 90), 2400), 0, .6f); m.Add(High(Cloth([(396240, 0, 4.4f)], 4, 1.2f, .7f, 5), 2500), 0, .12f); return m.Space(.5f, 3000, .01f, .15f, 5);
}

// Score: public-domain notes of a chamber orchestra (Versilian Studios), 120 beats a minute, so that every cut falls on a beat.
(int Midi, int Id)[] Notes(string s) => [.. s.Split(' ').Select(x => x.Split(':')).Select(x => (Pitch(x[0]), int.Parse(x[1])))];
static int Pitch(string n) => "C D EF G A B".IndexOf(n[0]) + (n.Contains('#') ? 1 : 0) + 12 * (n[^1] - '0' + 1);
Mix Score()
{
    var tremolo = Notes("A3:372853 B2:372842 C4:372844 D3:372845 D3:372858 F3:372849 F3:372862 E2:372860"); var spic = Notes("C2:372778 C2:372791 D3:372767 D3:372793 D3:372806 E2:372769 E2:372782 B2:372776 B2:372802 F3:372771 A3:372762 A3:372775");
    var bow = Notes("B2:372815 C2:372817 D3:372819 D3:372833 F3:372824 E2:372821 E2:372822"); var tuba = Notes("A#1:374265 A#2:374250 D#2:374252 D#2:374261 F2:374256 F2:374263 F2:374270"); var bone = Notes("A#1:374002 A#2:374003 D#2:374018 D3:374029 F2:374010 F3:374022"); var horn = Notes("A3:373261 C2:373244 D3:373269");
    var high = Notes("A4:374600 B5:374613 C5:374614 E5:374606"); var drum = Notes("A#2:373910 A#2:373919 A#2:373929 F2:373914 F2:373928 C#3:373911"); var roll = Notes("F2:373937 F2:373943 A#2:373938 A#2:373944"); var organ = Notes("C2:373674 A2:373677");
    var m = new Mix(32); var d = new Random(9); float In(float a, float b) => a + (b - a) * (float)d.NextDouble();
    void Play((int Midi, int Id)[] set, int midi, float at, float length, float loud, float pan, float attack = .02f, float release = .5f, float bright = 9000)
    {
        int near = set.Min(n => Math.Abs(n.Midi - midi)); var pick = set.Where(n => Math.Abs(n.Midi - midi) == near).ToArray(); var (root, id) = pick[d.Next(pick.Length)]; float speed = Pow(2, (midi - root + In(-.04f, .04f)) / 12); var s = Load(id);
        int skip = 0; while (skip < s.Length && Abs(s[skip]) < .01f) skip++; float have = (s.Length - skip) / (float)Rate / speed;
        // Long notes are bowed again before the sample ends.
        float t = at, left = length; bool first = true; while (left > .05f) { float take = Min(left, Max(have - .25f, .3f)); bool last = take >= left - .01f; m.Add(Low(Cut(id, skip / (float)Rate, (take + (last ? release : .3f)) * speed, speed, (last ? release : .3f) * speed, first ? attack : .28f), bright), t, loud, pan); t += take; left -= take; first = false; }
    }
    // A wall of low brass, played by twelve instead of three.
    void Brass(float at, int midi, float length, float loud) { foreach (var (o, g, p) in ((int, float, float)[])[(-12, .8f, 0), (0, 1, -.3f), (0, .9f, .35f), (7, .5f, -.5f), (12, .45f, .5f)]) { Play(tuba, midi + o, at + In(0, .012f), length, loud * g * .8f, p, .015f, 1.4f, 2600); Play(bone, midi + o + (o < 0 ? 12 : 0), at + In(0, .015f), length, loud * g, -p, .012f, 1.2f, 5200); } Play(horn, midi + 12, at, length, loud * .6f, .4f, .03f, 1.4f); }
    void Blow(float at, float loud) { Play(drum, 34, at, 2, loud, -.2f, .001f, 1.5f); Play(drum, 41, at, 2, loud * .7f, .25f, .001f, 1.5f); m.Add(Hit(375530, 5, .7f), at, loud * .5f, .1f); m.Add(Hit(375511, 3, .8f), at, loud * .22f, -.3f); m.Add(Sub(2.6f, 70, 30, 1.6f), at, loud * .55f); }
    void Swell(float to, float length, float loud) { m.Add(Shape(Cut(375549, 0, 9, .8f, .05f, .3f), t => Pow(Clamp(t / length), 2.4f) * (t < length ? 1 : 0)), to - length, loud, 0); Play(roll, 29, to - length, length, loud * .5f, .1f, length * .8f, .06f); }
    static float Clamp(float v) => Math.Clamp(v, 0, 1);

    // 0: the street. Almost nothing: one low note, a cluster that does not settle.
    Play(organ, 24, 0, 6, .32f, 0, 1.6f, .4f, 500); Play(tremolo, 48, .4f, 5.6f, .26f, -.4f, 1.5f, .3f, 4000); Play(tremolo, 51, 2, 4, .22f, .4f, 1.5f, .3f, 4000); Play(high, 73, 3, 3, .10f, .6f, 1.6f, .2f); Play(high, 74, 3.4f, 2.6f, .10f, -.6f, 1.4f, .2f); Swell(6, 2.6f, .55f);
    // 6: the houses. The cellos start to run.
    Blow(6, 1); Brass(6, 36, 1.7f, .62f); int[] run = [36, 48, 43, 48, 51, 48, 43, 48, 36, 48, 44, 48, 50, 48, 44, 48];
    for (int i = 0; i < 24; i++) { float at = 6 + i * .25f; Play(spic, run[i % 16], at, .3f, i % 4 == 0 ? .75f : .5f, -.35f, .001f, .12f); Play(spic, run[i % 16] + 12, at + .006f, .3f, .3f, .4f, .001f, .12f); }
    Brass(9, 32, 1.2f, .5f); Brass(10.5f, 34, 1, .56f); Play(drum, 34, 8, 1, .5f, 0, .001f); Play(drum, 34, 9, 1, .7f, 0, .001f); Play(drum, 41, 10.5f, 1, .7f, .2f, .001f); Play(high, 72, 8, 4, .16f, .5f, 1.2f, .3f); Play(high, 75, 9, 3, .16f, -.5f, 1.2f, .3f); Swell(12, 1.6f, .6f);
    // 12: the truck. It is held down, let go, and rises.
    Blow(12, .9f); Brass(12, 29, 1.1f, .6f); for (int i = 0; i < 6; i++) Play(spic, 41, 12 + i * .25f, .3f, .6f, 0, .001f, .12f);
    for (int i = 0; i < 7; i++) { int note = 41 + i; Play(tremolo, note, 13.5f + i * .5f, .56f, .34f + .05f * i, -.4f, .06f, .15f); Play(high, note + 24, 13.5f + i * .5f, .56f, .10f + .03f * i, .5f, .06f, .15f); Play(bone, note - 5, 13.5f + i * .5f, .52f, .16f + .05f * i, .1f, .05f, .12f, 3500); } Swell(17, 2.4f, .75f);
    // 17: the tower. Half the speed, twice the weight.
    Blow(17, 1); Brass(17, 25, 2.2f, .7f); Brass(19.5f, 24, 1.4f, .6f); Play(tremolo, 49, 17.5f, 3.4f, .32f, -.4f, .6f, .3f); Play(tremolo, 52, 17.5f, 3.4f, .28f, .4f, .6f, .3f); Swell(21.1f, 1.5f, .6f); Blow(21.1f, 1); Brass(21.1f, 32, 1.3f, .66f); Swell(23, 1.1f, .6f);
    // 23: the railway. Everything.
    Blow(23, 1); int[] last = [36, 48, 39, 48, 43, 48, 44, 48]; for (int i = 0; i < 48; i++) { float at = 23 + i * .125f; Play(spic, last[i % 8], at, .2f, i % 4 == 0 ? .78f : .42f, i % 2 == 0 ? -.4f : .3f, .001f, .08f); if (i % 4 == 0) Play(spic, last[i / 4 % 8] - 12 + 12, at, .3f, .5f, 0, .001f, .1f); }
    int[] chord = [36, 32, 34, 31]; for (int i = 0; i < 4; i++) { Brass(23 + i * 1.5f, chord[i], 1.25f, .62f + .06f * i); Play(drum, 34, 23.75f + i * 1.5f, .8f, .6f, .2f, .001f); Play(drum, 41, 24.25f + i * 1.5f, .6f, .75f, -.2f, .001f); foreach (var (o, p) in ((int, float)[])[(36, -.6f), (39, .6f), (43, .2f)]) Play(high, chord[i] + o, 23 + i * 1.5f, 1.45f, .15f + .03f * i, p, .08f, .2f); } Swell(29, 1.8f, .9f);
    // 29: black. One blow, and it rings.
    Blow(29, 1.15f); Brass(29, 24, .5f, .7f); return m.Space(2.8f, 3200, .03f, .24f, 11);
}

// Output ------------------------------------------------------------------------------------------------------------

var jobs = new List<(string Name, Func<Mix> Make, float Loud, bool Mono)>
{
    ("roar", Roar, .20f, false), ("deep", Deep, .20f, false), ("gale", Gale, .14f, false), ("rain", Rain, .10f, false), ("churn", Churn, .12f, false), ("siren", Siren, .10f, false), ("bell", Crossing, .12f, true), ("neon", Neon, .08f, true), ("score", Score, .15f, false),
    ("bang", Bang, 0, false), ("groan-1", () => Groan(1), 0, false), ("groan-2", () => Groan(2), 0, false), ("burst", Burst, 0, false), ("crash-1", () => Wreck(1, 3), 0, false), ("crash-2", () => Wreck(2, 3), 0, false), ("haul", Haul, 0, false), ("horn", Horn, 0, false)
};
for (int i = 1; i <= 6; i++) { int k = i; jobs.Add(($"house-{i}", () => Timber(100 + k, 3.4f, 1), 0, false)); }
for (int i = 1; i <= 6; i++) { int k = i; jobs.Add(($"wood-{i}", () => Timber(200 + k, 1.5f, .35f), 0, true)); jobs.Add(($"tin-{i}", () => Tin(300 + k, 2.2f, .7f), 0, true)); }
for (int i = 1; i <= 5; i++) { int k = i; jobs.Add(($"wall-{i}", () => Masonry(400 + k, 4), 0, false)); jobs.Add(($"whoosh-{i}", () => Passing(500 + k), 0, true)); } for (int i = 1; i <= 4; i++) { int k = i; jobs.Add(($"glass-{i}", () => Panes(600 + k), 0, true)); } for (int i = 1; i <= 3; i++) { int k = i; jobs.Add(($"thunder-{i}", () => Sky(k), 0, false)); jobs.Add(($"arc-{i}", () => Spark(700 + k), 0, false)); }
Parallel.ForEach(jobs.Where(j => only.Count == 0 || only.Any(o => j.Name.StartsWith(o))), new ParallelOptions { MaxDegreeOfParallelism = 4 }, job =>
{
    var m = job.Make(); // Clear the lowest octave of the beds for the blows, and open the top.
    float floor = job.Loud > 0 && job.Name is not "deep" ? 38 : 26; var (l, r) = (High(m.L, floor), High(m.R, floor)); if (job.Name is not ("deep" or "siren" or "score" or "bell" or "neon")) { l = Air(l, 5.5f); r = Air(r, 5.5f); }
    if (job.Mono) l = r = [.. l.Zip(r, (a, b) => (a + b) * .7071f)];
    // One-shots reach a common peak after gentle saturation. Beds and the score keep a common loudness.
    float top = 1e-6f; double e = 0; for (int i = 0; i < l.Length; i++) { top = Max(top, Max(Abs(l[i]), Abs(r[i]))); e += l[i] * l[i] + r[i] * r[i]; }
    float g = job.Loud > 0 ? job.Loud / (float)Math.Sqrt(e / l.Length / 2) : 1.9f / top; for (int i = 0; i < l.Length; i++) { l[i] = Tanh(l[i] * g) * .94f; r[i] = Tanh(r[i] * g) * .94f; }
    string wav = Path.Combine(Path.GetTempPath(), $"touchdown-{job.Name}.wav"), ogg = $"{target}/{job.Name}.ogg"; int channels = job.Mono ? 1 : 2; using (var w = new BinaryWriter(File.Create(wav)))
    {
        int bytes = l.Length * channels * 2; w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(Rate); w.Write(Rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16); w.Write("data"u8); w.Write(bytes);
        for (int i = 0; i < l.Length; i++) { w.Write((short)(l[i] * 32767)); if (channels == 2) w.Write((short)(r[i] * 32767)); }
    }
    using var p = Process.Start(new ProcessStartInfo("ffmpeg", ["-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", job.Loud > 0 ? "5" : "4", "-fflags", "+bitexact", "-flags:a", "+bitexact", ogg]))!; p.WaitForExit(); File.Delete(wav); if (p.ExitCode != 0) throw new InvalidOperationException(ogg);
    report.Add($"{job.Name,-10} {l.Length / (float)Rate,5:0.0}s gain {g:0.00} {new FileInfo(ogg).Length / 1024} KB");
});
foreach (string s in report.Order()) Console.WriteLine(s);
if (only.Count == 0) Console.WriteLine("Sources: " + string.Join(' ', used.Keys.Order()));

/// <summary>A stereo track. Sounds are added at a time with a place between left and right.</summary>
sealed class Mix(float length, bool loop = false)
{
    public static Func<float[], float, float, float, int, bool, float[]> Room = null!;
    public float[] L = new float[(int)(length * 48000)], R = new float[(int)(length * 48000)];
    public void Add(float[] s, float at, float loud, float pan = 0)
    {
        float a = (Math.Clamp(pan, -1, 1) + 1) * PI / 4, l = Cos(a) * loud * 1.2f, r = Sin(a) * loud * 1.2f; int from = (int)(at * 48000), n = L.Length;
        for (int i = 0; i < s.Length; i++) { int k = from + i; if (k >= n) { if (!loop) break; k %= n; } L[k] += s[i] * l; R[k] += s[i] * r; }
    }
    public float[] Mono() => [.. L.Zip(R, (a, b) => (a + b) * .5f)];
    public Mix Space(float seconds, float bright, float early, float wet, int seed)
    {
        // Each side hears its own room, so that the space opens around the listener.
        var l = Room([.. L.Zip(R, (a, b) => a * .8f + b * .3f)], seconds, bright, early, seed * 2 + 1, loop); var r = Room([.. L.Zip(R, (a, b) => b * .8f + a * .3f)], seconds, bright, early, seed * 2 + 2, loop); int n = L.Length, fade = loop ? 0 : Math.Min(n / 6, 24000);
        for (int i = 0; i < n; i++) { float k = i > n - fade ? (n - i) / (float)fade : 1; L[i] = (L[i] + l[i] * wet) * k; R[i] = (R[i] + r[i] * wet) * k; } return this;
    }
    public Mix Swell(Func<float, float, float> at) { for (int i = 0; i < L.Length; i++) { float g = at(i / 48000f, 0); L[i] *= g; R[i] *= g; } return this; }
}
