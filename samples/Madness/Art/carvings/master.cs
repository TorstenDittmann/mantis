#!/usr/bin/env dotnet
// Carve the one band that is seen from close by: the raising of the great stone, as the old masters cut it, and as the others copied it later.
// Usage: dotnet run -c Release --file samples/Madness/Art/carvings/master.cs -- [--copy] [--tall 512] [--from 0 --to 8] [--look OUT.png]     Without --look it writes master.glb and mock.glb.
// Figures are modelled in the round, as tubes, turned bodies and skins, seen from the front, and then pressed flat as a sculptor does it: the large forms
// lose their depth and the small ones keep it. One unit is the height of the band, three feet. Height 0 is the wall before the chisel, -Deep the ground.
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using static Form;

string? Value(string name) => Array.IndexOf(args, name) is >= 0 and var i ? args[i + 1] : null; string here = Path.GetDirectoryName(Here())!;
float Number(string name, float or) => Value(name) is { } v ? float.Parse(v, System.Globalization.CultureInfo.InvariantCulture) : or;
S = (int)Number("--tall", Value("--look") == null ? 2016 : 512);
if (Value("--look") is { } look) { var wall = new Wall(args.Contains("--copy")); Scenes.Raising(wall); wall.Finish(); wall.Look(look, Number("--from", 0), Number("--to", 8), Number("--side", -1)); return; }
foreach (bool copy in (bool[])[false, true]) { var wall = new Wall(copy); Scenes.Raising(wall); wall.Finish(); wall.Save(Path.Combine(here, copy ? "mock.glb" : "master.glb"), copy ? "mock" : "master"); }
static string Here([CallerFilePath] string path = "") => path;

/// <summary>Chance that a seed repeats.</summary>
sealed class Dice(int seed) { private uint _s = (uint)seed * 2654435761u + 1; public float Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return (_s >> 8) / 16777216f; } public float In(float a, float b) => a + (b - a) * Next(); public bool Yes(float p) => Next() < p; }

static class Form
{
    /// <summary>Points for each unit.</summary>
    public static int S = 512; public const float Pi = MathF.PI, Deep = .056f, Low = .062f, None = -9;
    public static Vector2 V(float x, float y) => new(x, y); public static Vector3 V(float x, float y, float z) => new(x, y, z); public static Vector2 Dir(float a) => new(MathF.Cos(a), MathF.Sin(a));
    public static float Mix(float a, float b, float t) => a + (b - a) * t; public static float Clamp(float x, float a = 0, float b = 1) => Math.Clamp(x, a, b); public static float Step(float a, float b, float x) { x = Clamp((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    public static float Max(float a, float b, float k) { if (k <= 0) return MathF.Max(a, b); float h = MathF.Max(k - MathF.Abs(a - b), 0) / k; return MathF.Max(a, b) + h * h * k * .25f; }
    public static float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }
    public static float Noise(float x, float y, int s) { int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (Hash(i, j, s) * (1 - u) + Hash(i + 1, j, s) * u) * (1 - v) + (Hash(i, j + 1, s) * (1 - u) + Hash(i + 1, j + 1, s) * u) * v; }
    public static float Rough(float x, float y, int s, int n = 4) { float sum = 0, a = .5f; for (int i = 0; i < n; i++) { sum += a * (Noise(x, y, s + i) - .5f); x *= 2.03f; y *= 2.03f; a *= .5f; } return sum; }
    /// <summary>A groove for a line that lies at distance <paramref name="d"/>: -1 on it, 0 beside it.</summary>
    public static float Cut(float d, float wide) { float t = MathF.Abs(d) / wide; return t < 1 ? -(1 - t * t) * (1 - t * t) : 0; }
    /// <summary>A soft curve through points.</summary>
    public static Vector3[] Curve(int n, params Vector3[] p)
    {
        var o = new List<Vector3>(); for (int i = 0; i + 1 < p.Length; i++) { Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; for (int k = 0; k < n; k++) { float t = k / (float)n; o.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); } } o.Add(p[^1]); return [.. o];
    }
    /// <summary>A line that curls more and more toward its end.</summary>
    public static Vector3[] Curl(Vector3 from, float angle, float length, float bend, int n = 10, float tight = 1.6f, float rise = 0) { var v = new Vector3[n + 1]; v[0] = from; for (int i = 0; i < n; i++) { var d = Dir(angle + bend * MathF.Pow((i + .5f) / n, tight)) * length / n; v[i + 1] = v[i] + V(d.X, d.Y, rise * length / n); } return v; }
    public static float Poly(Vector2 p, Vector2[] v)
    {
        float d = (p - v[0]).LengthSquared(), s = 1; for (int i = 0, j = v.Length - 1; i < v.Length; j = i++) { var e = v[j] - v[i]; var w = p - v[i]; var b = w - e * Clamp(Vector2.Dot(w, e) / e.LengthSquared()); d = MathF.Min(d, b.LengthSquared()); bool c0 = p.Y >= v[i].Y, c1 = p.Y < v[j].Y, c2 = e.X * w.Y > e.Y * w.X; if (c0 == c1 && c1 == c2) s = -s; } return s * MathF.Sqrt(d);
    }
    public static Vector2[] Star(Vector2 at, float r, float inner, float turn = Pi / 2, int n = 5) => [.. Enumerable.Range(0, n * 2).Select(i => at + Dir(turn + i * Pi / n) * (i % 2 == 0 ? r : r * inner))];
}

/// <summary>One figure in the round, before it is pressed into the wall.</summary>
sealed class Layer
{
    public readonly int X0, Y0, W, H; public readonly float[] Z;
    public Layer(float left, float low, float right, float high) { X0 = (int)(left * S); Y0 = (int)(low * S); W = (int)((right - left) * S); H = (int)((high - low) * S); Z = new float[W * H]; Array.Fill(Z, None); }
    /// <summary>Let <paramref name="form"/> say the height at each point of a box, None where it has nothing, and join it to what is there.</summary>
    public void Put(Vector2 low, Vector2 high, float k, Func<float, float, float> form)
    {
        int x0 = Math.Max(0, (int)(low.X * S) - X0), x1 = Math.Min(W - 1, (int)(high.X * S) + 1 - X0), y0 = Math.Max(0, (int)(low.Y * S) - Y0), y1 = Math.Min(H - 1, (int)(high.Y * S) + 1 - Y0); if (x1 < x0 || y1 < y0) return;
        void Row(int y) { for (int x = x0; x <= x1; x++) { float z = form((x + X0 + .5f) / S, (y + Y0 + .5f) / S); if (z <= None) continue; ref float o = ref Z[y * W + x]; o = o <= None ? z : Max(o, z, k); } }
        if ((x1 - x0) * (long)(y1 - y0) > 9000) Parallel.For(y0, y1 + 1, Row); else for (int y = y0; y <= y1; y++) Row(y);
    }
    /// <summary>Change the height where there is something already.</summary>
    public void Work(Vector2 low, Vector2 high, Func<float, float, float, float> tool)
    {
        int x0 = Math.Max(0, (int)(low.X * S) - X0), x1 = Math.Min(W - 1, (int)(high.X * S) + 1 - X0), y0 = Math.Max(0, (int)(low.Y * S) - Y0), y1 = Math.Min(H - 1, (int)(high.Y * S) + 1 - Y0); if (x1 < x0 || y1 < y0) return;
        void Row(int y) { for (int x = x0; x <= x1; x++) { ref float o = ref Z[y * W + x]; if (o > None) o = tool((x + X0 + .5f) / S, (y + Y0 + .5f) / S, o); } }
        if ((x1 - x0) * (long)(y1 - y0) > 9000) Parallel.For(y0, y1 + 1, Row); else for (int y = y0; y <= y1; y++) Row(y);
    }
    public float At(float x, float y) { int i = (int)(x * S) - X0, j = (int)(y * S) - Y0; return i < 0 || j < 0 || i >= W || j >= H ? None : Z[j * W + i]; }
    /// <summary>A round limb along a line, thinner or thicker from point to point.</summary>
    /// <param name="skin">What its surface adds: how far along in units, and how far across from -1 to 1.</param>
    public void Tube(Vector3[] p, float r0, float r1, float k = .006f, Func<float, float, float>? skin = null, float full = 1)
    {
        var low = new Vector2(p.Min(a => a.X), p.Min(a => a.Y)); var high = new Vector2(p.Max(a => a.X), p.Max(a => a.Y)); float most = MathF.Max(r0, r1); int n = p.Length - 1; var far = new float[n + 1]; for (int i = 0; i < n; i++) far[i + 1] = far[i] + (p[i + 1] - p[i]).Length();
        Put(low - V(most, most), high + V(most, most), k, (x, y) =>
        {
            float best = None, along = 0, across = 0; for (int i = 0; i < n; i++)
            {
                float ax = p[i].X, ay = p[i].Y, ex = p[i + 1].X - ax, ey = p[i + 1].Y - ay, l = ex * ex + ey * ey, px = x - ax, py = y - ay, t = l < 1e-12f ? 0 : Clamp((px * ex + py * ey) / l), dx = px - ex * t, dy = py - ey * t, r = Mix(r0, r1, (far[i] + (far[i + 1] - far[i]) * t) / MathF.Max(1e-6f, far[n])), d = dx * dx + dy * dy; if (d >= r * r) continue;
                float z = Mix(p[i].Z, p[i + 1].Z, t) + MathF.Sqrt(r * r - d) * full; if (z > best) { best = z; along = far[i] + (far[i + 1] - far[i]) * t; across = MathF.Sqrt(d) / r * MathF.Sign(ex * dy - ey * dx); }
            }
            return best > None && skin != null ? best + skin(along, across) : best;
        });
    }
    public void Ball(Vector3 c, float r, float k = .004f, float full = 1) => Put(V(c.X - r, c.Y - r), V(c.X + r, c.Y + r), k, (x, y) => { float d = r * r - (x - c.X) * (x - c.X) - (y - c.Y) * (y - c.Y); return d > 0 ? c.Z + MathF.Sqrt(d) * full : None; });
    /// <summary>Something turned on a wheel: a body, a trunk, a tower.</summary>
    /// <param name="wide">Half its width at a height from 0 to 1.</param>
    /// <param name="skin">What its surface adds at a height from 0 to 1 and an angle, 0 toward you.</param>
    public void Turned(Vector3 foot, float tall, float lean, float most, Func<float, float> wide, Func<float, float, float>? skin = null, float k = .004f, float full = 1)
    {
        var (s, c) = MathF.SinCos(lean); var top = new Vector2(foot.X - s * tall, foot.Y + c * tall); var at = V(foot.X, foot.Y); var m = V(most * 1.15f, most * 1.15f);
        Put(Vector2.Min(at, top) - m, Vector2.Max(at, top) + m, k, (x, y) => { float dx = x - at.X, dy = y - at.Y, u = c * dx + s * dy, t = (c * dy - s * dx) / tall; if (t < 0 || t > 1) return None; float w = wide(t); if (w <= 0) return None; float q = u / w; if (q <= -1 || q >= 1) return None; return foot.Z + w * MathF.Sqrt(1 - q * q) * full + (skin?.Invoke(t, MathF.Asin(q)) ?? 0); });
    }
    /// <summary>A flat thing with a soft edge.</summary>
    public void Plate(Vector2[] v, float z, float bevel = .006f, float k = 0, Func<float, float, float>? skin = null)
    { var low = new Vector2(v.Min(a => a.X), v.Min(a => a.Y)); var high = new Vector2(v.Max(a => a.X), v.Max(a => a.Y)); Put(low, high, k, (x, y) => { float d = Form.Poly(V(x, y), v); if (d >= 0) return None; float t = Clamp(-d / bevel); return z - bevel * (1 - MathF.Sqrt(1 - (1 - t) * (1 - t))) + (skin?.Invoke(x, y) ?? 0); }); }
    /// <summary>Cut a line into what is there.</summary>
    public void Groove(Vector3[] p, float wide, float deep)
    {
        var low = new Vector2(p.Min(a => a.X), p.Min(a => a.Y)) - V(wide, wide); var high = new Vector2(p.Max(a => a.X), p.Max(a => a.Y)) + V(wide, wide);
        Work(low, high, (x, y, z) => { float d = 9; for (int i = 0; i + 1 < p.Length; i++) { float ex = p[i + 1].X - p[i].X, ey = p[i + 1].Y - p[i].Y, px = x - p[i].X, py = y - p[i].Y, t = Clamp((px * ex + py * ey) / MathF.Max(1e-12f, ex * ex + ey * ey)); px -= ex * t; py -= ey * t; d = MathF.Min(d, px * px + py * py); } return z + deep * Cut(MathF.Sqrt(d), wide); });
    }
}

/// <summary>The band under the chisel.</summary>
sealed class Wall
{
    public readonly int W = 8 * S, T = S; public readonly float[] Z; public readonly bool Copy; private float[] _open = [], _paint = []; public readonly float[] Paint;
    public Wall(bool copy) { Copy = copy; Z = new float[W * T]; _rest = copy ? new float[W * T] : []; Paint = new float[W * T]; Parallel.For(0, T, y => { for (int x = 0; x < W; x++) { float u = x / (float)S, v = y / (float)S; Z[y * W + x] = -Deep + Rough(u * 3, v * 3, 3) * .006f; } }); }

    /// <summary>
    /// Press a figure into the wall. Large forms lose most of their depth, small ones keep it, and nothing stands higher than the wall once did.
    /// </summary>
    /// <param name="level">How far above the ground its edge stands.</param>
    /// <param name="flat">How much of the depth of its large forms stays.</param>
    /// <param name="halo">How far the ground around it is cut away, so that it stands free.</param>
    public void Press(Layer f, float level, float flat = .3f, float keep = .8f, float halo = .012f, float paint = 0)
    {
        int w = f.W, h = f.H, r = Math.Max(1, (int)(.032f * S)); var mask = new float[w * h]; var form = new float[w * h]; float low = 9; for (int i = 0; i < mask.Length; i++) if (f.Z[i] > None) { mask[i] = 1; form[i] = f.Z[i]; low = MathF.Min(low, f.Z[i]); }
        var soft = Blur(form, w, h, r); var part = Blur(mask, w, h, r); int q = Math.Max(1, (int)(halo * S)); var near = Blur(mask, w, h, q);
        Parallel.For(0, h, y => { int Y = y + f.Y0; if (Y < 0 || Y >= T) return; for (int x = 0; x < w; x++) { int X = x + f.X0, i = y * w + x; if (X < 0 || X >= W) continue; ref float o = ref Z[Y * W + X]; if (mask[i] == 0) { if (near[i] > .001f && o > -Deep) o = MathF.Max(-Deep - .003f, o - near[i] * 1.6f * MathF.Min(.016f, o + Deep + .003f)); continue; }
            float large = soft[i] / part[i], up = (large - low) * flat + (form[i] - large) * keep, room = Deep - level - .002f, knee = room * .45f; up = up > knee ? knee + (room - knee) * (1 - MathF.Exp(-(up - knee) / (room - knee) * .80f)) : up; float z = -Deep + level + up; o = MathF.Max(z, -Deep + .002f); if (paint > 0) Paint[Y * W + X] = paint; } });
    }
    /// <summary>A drilled dot, as they wrote.</summary>
    public void Dot(Vector2 at, float r, float deep) { for (int y = Math.Max(0, (int)((at.Y - r) * S)); y <= Math.Min(T - 1, (int)((at.Y + r) * S)); y++) for (int x = Math.Max(0, (int)((at.X - r) * S)); x <= Math.Min(W - 1, (int)((at.X + r) * S)); x++) { float l = V((x + .5f) / S - at.X, (y + .5f) / S - at.Y).Length() / r; if (l < 1) Z[y * W + x] = MathF.Min(Z[y * W + x], -Deep - deep * MathF.Sqrt(1 - l * l)); } }
    public static float[] Blur(float[] from, int w, int h, int r)
    {
        var a = from; for (int pass = 0; pass < 2; pass++) { var b = new float[a.Length]; var s = a; Parallel.For(0, h, y => { double sum = 0; for (int x = -r; x <= r; x++) sum += x >= 0 && x < w ? s[y * w + x] : 0; for (int x = 0; x < w; x++) { b[y * w + x] = (float)(sum / (2 * r + 1)); sum += (x + r + 1 < w ? s[y * w + x + r + 1] : 0) - (x - r >= 0 ? s[y * w + x - r] : 0); } });
            var c = new float[a.Length]; Parallel.For(0, (w + 63) / 64, n => { int x0 = n * 64, x1 = Math.Min(w, x0 + 64); var sum = new double[64]; for (int y = -r; y <= r; y++) if (y >= 0 && y < h) for (int x = x0; x < x1; x++) sum[x - x0] += b[y * w + x]; for (int y = 0; y < h; y++) for (int x = x0; x < x1; x++) { c[y * w + x] = (float)(sum[x - x0] / (2 * r + 1)); sum[x - x0] += (y + r + 1 < h ? b[(y + r + 1) * w + x] : 0) - (y - r >= 0 ? b[(y - r) * w + x] : 0); } }); a = c; } return a;
    }
    public float At(int x, int y) => Z[Math.Clamp(y, 0, T - 1) * W + Math.Clamp(x, 0, W - 1)];

    /// <summary>The marks of a tool, stroke by stroke. Each follows the form that it meets, as a hand would.</summary>
    /// <param name="teeth">How many points the chisel has.</param>
    /// <param name="cover">How often each place is met.</param>
    /// <param name="below">Only what lies lower than this is touched.</param>
    public void Strokes(float wide, float shortest, float longest, float deep, int teeth, float cover, float below, int seed)
    {
        var soft = Blur(Z, W, T, Math.Max(1, S / 40)); var cut = new float[Z.Length]; var dice = new Dice(seed); int count = (int)(8 * cover / (wide * (shortest + longest) / 2));
        for (int n = 0; n < count; n++)
        {
            float x = dice.In(0, 8), y = dice.In(0, 1), l = dice.In(shortest, longest) / 2, w = wide * dice.In(.7f, 1.2f) / 2, d = deep * dice.In(.4f, 1), skew = dice.In(-.35f, .35f); int i = (int)(x * S), j = (int)(y * S), g = Math.Max(1, S / 60); if (i < g || j < g || i >= W - g || j >= T - g || Z[j * W + i] > below) continue;
            var slope = V(soft[j * W + i + g] - soft[j * W + i - g], soft[(j + g) * W + i] - soft[(j - g) * W + i]); float free = Rough(x * 1.7f, y * 1.7f, seed + 1, 2) * 7 + .8f; var way = slope.Length() * S / g > .35f ? V(-slope.Y, slope.X) : Dir(free); way /= way.Length(); var turned = Dir(MathF.Atan2(way.Y, way.X) + skew); float r = MathF.Max(l, w) + 1f / S; float bend = dice.In(-2.5f, 2.5f);
            for (int b = Math.Max(0, (int)((y - r) * S)); b <= Math.Min(T - 1, (int)((y + r) * S)); b++) for (int a = Math.Max(0, (int)((x - r) * S)); a <= Math.Min(W - 1, (int)((x + r) * S)); a++)
            {
                float px = (a + .5f) / S - x, py = (b + .5f) / S - y, u = (px * turned.X + py * turned.Y) / l, v = (py * turned.X - px * turned.Y - bend * u * u * l * l) / w; if (u * u >= 1 || v * v >= 1) continue; float point = (v + 1) * .5f * teeth, q = 2 * (point - MathF.Floor(point)) - 1, c = d * (1 - q * q) * Step(-1, -.55f, u) * MathF.Sqrt(Clamp((1 - u) * 2.2f)) * (teeth > 1 ? Hash((int)point, n, 5) * .8f + .2f : 1); ref float o = ref cut[b * W + a]; if (c > o) o = c;
            }
        }
        Parallel.For(0, Z.Length / W, k => { for (int i = k * W; i < k * W + W; i++) if (Z[i] <= below) Z[i] -= cut[i]; });
    }

    /// <summary>Thirty million years: edges go first, then flakes, then a crack that runs through everything.</summary>
    public void Finish()
    {
        // The ground still has the strokes of a tooth chisel; the figures were rubbed smooth.
        if (!Copy) Strokes(.026f, .03f, .075f, .0024f, 5, 1.5f, -Deep + .007f, 170);
        int r = Math.Max(1, S / 160); var soft = Blur(Z, W, T, r); var old = (float[])Z.Clone();
        Parallel.For(0, T, y => { for (int x = 0; x < W; x++)
        {
            float u = x / (float)S, v = y / (float)S, z = old[y * W + x], edge = z - soft[y * W + x], worn = Step(-.05f, .22f, Rough(u * 1.7f, v * 1.7f, 40)); if (y < 2 * r || y >= T - 2 * r) edge = 0;
            // What stands out is rubbed down, more in some places than in others.
            if (edge > 0) z -= edge * Mix(.05f, .45f, worn); else z -= edge * .10f;
            // Small chips along edges.
            float chip = Rough(u * 26, v * 26, 50, 3); if (edge > .0015f) z -= Step(.10f, .20f, chip) * MathF.Min(.012f, edge * 2.2f);
            // Flakes: a broken face that ignores what was carved there.
            float where = Rough(u * 1.35f + 7, v * 1.35f, 60, 3) + Rough(u * 14, v * 14, 66, 3) * .16f, loss = Step(.205f, .225f, where); if (loss > 0) { float broken = -.021f - .05f * (where - .205f) + Rough(u * 7, v * 7, 70, 6) * .042f + MathF.Abs(Rough(u * 21, v * 21, 77, 3)) * .012f; z = Mix(z, MathF.Min(z, broken), loss); }
            // Grain of the stone.
            z += Rough(u * 60, v * 60, 80, 3) * .0011f; Z[y * W + x] = z;
        } });
        foreach (var (a, b, seed) in ((Vector2, Vector2, int)[])[(V(2.62f, 1), V(2.98f, 0), 5), (V(5.1f, 1), V(4.86f, 0), 9), (V(7.3f, .62f), V(8, .30f), 12)])
        {
            // A crack wanders, and is widest where two of its pieces meet.
            int n = 60; var p = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = Vector2.Lerp(a, b, t) + V(Rough(t * 5, seed, seed) * .16f + Rough(t * 23, seed, seed + 9) * .035f, 0); }
            int x0 = Math.Max(0, (int)((p.Min(c => c.X) - .03f) * S)), x1 = Math.Min(W - 1, (int)((p.Max(c => c.X) + .03f) * S)); Parallel.For(0, T, y => { for (int x = x0; x <= x1; x++) { var q = V((x + .5f) / S, (y + .5f) / S); float d = 9, at = 0; for (int i = 0; i < n; i++) { var e = p[i + 1] - p[i]; float t = Clamp(Vector2.Dot(q - p[i], e) / e.LengthSquared()), l = (q - p[i] - e * t).Length(); if (l < d) { d = l; at = i + t; } } float wide = .0011f + .0022f * Noise(at * .35f, 1, seed) + .0045f * Step(.68f, .92f, Noise(at * .9f, 2, seed)); if (d < wide * 2.5f) Z[y * W + x] -= .018f * Clamp(1 - d / wide) + .003f * Clamp(1 - d / wide / 2.5f); } });
        }
        Slope(5); Open();
    }
    /// <summary>No side stands steeper than this: a chisel leaves a little foot, and the eye of the game sees steep sides badly.</summary>
    private void Slope(float most)
    {
        float a = most / S, b = a * 1.4142f; for (int pass = 0; pass < 2; pass++) { int d = pass == 0 ? 1 : -1; for (int y = pass == 0 ? 1 : T - 2; y >= 0 && y < T; y += d) { for (int x = 1; x < W - 1; x++) { ref float o = ref Z[y * W + x]; int up = (y - d) * W + x; o = MathF.Max(o, MathF.Max(Z[up] - a, MathF.Max(Z[up - 1], Z[up + 1]) - b)); } for (int x = 1; x < W; x++) Z[y * W + x] = MathF.Max(Z[y * W + x], Z[y * W + x - 1] - a); for (int x = W - 2; x >= 0; x--) Z[y * W + x] = MathF.Max(Z[y * W + x], Z[y * W + x + 1] - a); } }
    }
    /// <summary>How much of the room each point sees, from twelve sides.</summary>
    private void Open()
    {
        int q = Math.Max(1, S / 512), w = W / q, h = T / q; var z = new float[w * h]; Parallel.For(0, h, y => { for (int x = 0; x < w; x++) z[y * w + x] = Z[y * q * W + x * q] * h; }); var o = new float[w * h];
        Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { float sum = 0, at = z[y * w + x], spin = Hash(x & 3, y & 3, 1) * Pi / 6; for (int k = 0; k < 12; k++) { var d = Dir(k * Pi / 6 + spin); float up = 0; for (float l = 1.5f; l < h * .16f; l *= 1.45f) { int X = Math.Clamp((int)(x + d.X * l), 0, w - 1), Y = Math.Clamp((int)(y + d.Y * l), 0, h - 1); up = MathF.Max(up, (z[Y * w + X] - at) / l); } sum += 1 - up / MathF.Sqrt(1 + up * up); } o[y * w + x] = sum / 12; } });
        o = Blur(o, w, h, 1); _open = new float[W * T]; Parallel.For(0, T, y => { for (int x = 0; x < W; x++) { float fx = Clamp((x + .5f) / q - .5f, 0, w - 1.01f), fy = Clamp((y + .5f) / q - .5f, 0, h - 1.01f); int i = (int)fx, j = (int)fy; fx -= i; fy -= j; _open[y * W + x] = Mix(Mix(o[j * w + i], o[j * w + i + 1], fx), Mix(o[j * w + w + i], o[j * w + w + i + 1], fx), fy); } });
    }

    /// <summary>Light from one side, low, as a torch held against the wall.</summary>
    public void Look(string path, float from, float to, float side)
    {
        int x0 = (int)(from * S), w = (int)((to - from) * S), h = T; var rgba = new byte[w * h * 4]; var light = Vector3.Normalize(new Vector3(side * .80f, .34f, .46f)); float flat = MathF.Sqrt(1 - light.Z * light.Z);
        Parallel.For(0, h, j => { int y = h - 1 - j; for (int i = 0; i < w; i++) { int x = i + x0; float z = At(x, y) * S, dx = (At(x + 1, y) - At(x - 1, y)) * S / 2, dy = (At(x, y + 1) - At(x, y - 1)) * S / 2; var n = Vector3.Normalize(new Vector3(-dx, -dy, 1)); float lit = MathF.Max(0, Vector3.Dot(n, light)), shade = 1;
            for (float k = 1; k < S * .16f && shade > 0; k *= 1.12f) { float up = z + k * light.Z / flat; if (up > 0) break; float over = At((int)(x + light.X / flat * k), (int)(y + light.Y / flat * k)) * S - up; if (over > 0) shade = MathF.Max(0, shade - over / (k * .08f + .3f)); }
            float open = _open[y * W + x], v = (.10f * open + 1.05f * lit * shade) * Mix(.45f, 1, open); var tone = new Vector3(.60f, .55f, .47f) * v; int o = (j * w + i) * 4; for (int c = 0; c < 3; c++) rgba[o + c] = (byte)Math.Clamp(MathF.Pow(tone[c], 1 / 2.2f) * 255, 0, 255); rgba[o + 3] = 255; } });
        File.WriteAllBytes(path, Png.Write(w, h, rgba)); Console.WriteLine(path);
    }
    /// <summary>Two rows of four courses, with a margin around each that repeats its neighbours. The first picture holds the slope, the second, of half the size, the height, how open it is, and what is left of the paint.</summary>
    public void Save(string path, string name)
    {
        int pad = 64, brim = 16, w = W / 2 + 2 * pad, one = T + 2 * brim, h = one * 2; var slope = new byte[w * h * 4]; var data = new byte[w * h]; Parallel.For(0, h, j => { int y = Math.Clamp(T - 1 + brim - j % one, 0, T - 1), left = j / one * (W / 2) - pad; for (int i = 0; i < w; i++) { int x = Math.Clamp(left + i, 0, W - 1), o = (j * w + i) * 4; var n = Vector3.Normalize(new Vector3((At(x - 1, y) - At(x + 1, y)) * S / 2, (At(x, y - 1) - At(x, y + 1)) * S / 2, 1)); slope[o] = (byte)(n.X * 127.5f + 127.5f); slope[o + 1] = (byte)(n.Y * 127.5f + 127.5f); slope[o + 2] = (byte)(n.Z * 127.5f + 127.5f); slope[o + 3] = 255;
            if ((i & 1) == 0 && (j & 1) == 0) { int q = (j / 2 * (w / 2) + i / 2) * 4; float u = x / (float)S, v = y / (float)S, z = (At(x, y) + At(x + 1, y) + At(x, y - 1) + At(x + 1, y - 1)) / 4; data[q] = (byte)Math.Clamp((1 + z / Low) * 255 + .5f, 0, 255); data[q + 1] = (byte)(_open[y * W + x] * 255); data[q + 2] = (byte)(255 * Clamp(Paint[y * W + x] * Step(.02f, .07f, Rough(u * 13, v * 13, 120, 5) * .55f + Rough(u * 2.2f, v * 2.2f, 126, 2) * .5f + (.60f - _open[y * W + x]) * .55f - .03f))); data[q + 3] = 255; } } });
        File.WriteAllBytes(path, Glb.Swatch(name, Png.Write(w, h, slope), Png.Write(w / 2, h / 2, data)));
    }
    /// <summary>
    /// What the copyist did: planed the old picture away, though not all of it, and cut a new one into its place with a tool that was too wide, by a will that had only seen it done.
    /// </summary>
    public void Plane(Wall old) => Parallel.For(0, Z.Length, i => Z[i] = -Deep + .012f * Clamp((old.Z[i] + Deep) / Deep) + .10f * (old.Z[i] - MathF.Max(old.Z[Math.Max(0, i - S / 90)], -Deep)));
    public void Coarse()
    {
        var soft = Blur(Z, W, T, Math.Max(1, S / 190)); Parallel.For(0, T, y => { for (int x = 0; x < W; x++)
        {
            float u = x / (float)S, v = y / (float)S, e = MathF.Min(v, 1 - v), calm = Step(0, .05f, e); int sx = (int)((u + calm * (Rough(u * 3, v * 3, 130, 2) * .055f + Rough(u * 14, v * 14, 131, 2) * .010f)) * S), sy = (int)((v + calm * (Rough(u * 3, v * 3, 140, 2) * .055f + Rough(u * 14, v * 14, 141, 2) * .010f) + (1 - calm) * Rough(u * 2, 0, 142, 2) * .02f) * S); float z = soft[Math.Clamp(sy, 0, T - 1) * W + Math.Clamp(sx, 0, W - 1)];
            _rest[y * W + x] = MathF.Min(z, e < .05f ? -.004f : -.014f);
        } }); Array.Copy(_rest, Z, Z.Length); Strokes(.0100f, .04f, .10f, .0055f, 1, 2.6f, 0, 160);
    }
    private readonly float[] _rest;
}

/// <summary>What they knew how to carve.</summary>
static class Figure
{
    /// <summary>An arm: where on the body it begins, as an angle with 0 toward you, where its hand is, in heights of the body, and how the hand opens.</summary>
    public readonly record struct Arm(float Socket, Vector3 Hand, float Bow = .12f, float Open = .8f, float Curl = .9f);
    public sealed record Pose { public Arm[] Arms = []; public float Lean = 0, Turn = .3f, Tilt = 0, Wings = 0, WingTurn = 0; public bool Section = false, Swims = false; public int Points = 5; }

    private static float Girth(float t) => .168f * MathF.Pow(MathF.Sin(Pi * Mix(.16f, .90f, t)), .72f);
    /// <summary>An Old One. It is one unit tall in its own measure, with its feet at the origin.</summary>
    public static void Elder(Layer f, Vector2 at, float size, Pose pose, Dice dice, bool flip = false)
    {
        var (sin, cos) = MathF.SinCos(pose.Lean); float side = flip ? -1 : 1; Vector3 P(float x, float y, float z) { x *= side; return V(at.X + (cos * x - sin * y) * size, at.Y + (sin * x + cos * y) * size, z * size); } float A(float a) => (flip ? Pi - a : a) + pose.Lean; float k = .010f * size;
        if (pose.Wings > .02f) foreach (int s in (int[])[-1, 1]) Wing(f, P(s * .05f, .60f, -.05f), size * (.40f + .34f * pose.Wings), A(Pi / 2 - s * (.10f + pose.WingTurn)), A(Pi / 2 - s * (.55f + 1.6f * pose.Wings)), size);
        // The five limbs of the base, each with a web at its end.
        for (int i = 0; i < 5; i++)
        {
            int n = i switch { 0 => 0, 1 => 4, 2 => 1, 3 => 3, _ => 2 }; float t = (n - 2) / 2f, front = 1 - MathF.Abs(t); var hip = P(t * .055f, .19f, .02f + front * .05f); if (pose.Swims) { var tail = Curl(hip, A(-Pi / 2 + t * .30f), .30f * size, t * .7f * side, 10); f.Tube(tail, .034f * size, .012f * size, k); continue; }
            var toe = P(t * .24f, .050f, .02f + front * .09f); f.Tube(Curve(6, hip, P(t * .15f, .135f, .05f + front * .07f), toe), .040f * size, .013f * size, k * 2, (a, c) => .0016f * size * MathF.Sin(a / size * 210) * (1 - c * c));
            float d = A(-Pi / 2 + t * .9f); var heel = V(toe.X, toe.Y); float reach = .105f * size; f.Put(heel - V(reach, reach), heel + V(reach, reach), k, (x, y) => { float px = x - heel.X, py = y - heel.Y, l = MathF.Sqrt(px * px + py * py), a = MathF.IEEERemainder(MathF.Atan2(py, px) - d, 2 * Pi); if (l > reach * (.86f + .14f * MathF.Cos(a * 16)) || MathF.Abs(a) > .50f) return None; return toe.Z + size * (.014f - .010f * l / reach + .0045f * MathF.Pow(MathF.Abs(MathF.Cos(a * 8)), 3)); });
        }
        // Arms behind the body come first, then the body, then those in front.
        void Limb(Arm arm)
        {
            float w = Girth(.55f); var from = P(MathF.Sin(arm.Socket) * w * .93f, .475f, MathF.Cos(arm.Socket) * w * .93f); var to = P(arm.Hand.X, arm.Hand.Y, arm.Hand.Z); var way = V(to.X - from.X, to.Y - from.Y); float l = way.Length(); var off = V(-way.Y, way.X) * arm.Bow; var m1 = Vector3.Lerp(from, to, .33f) + V(off.X, off.Y, .035f * size); var m2 = Vector3.Lerp(from, to, .70f) + V(off.X, off.Y, .025f * size) * .85f;
            var line = Curve(8, from, m1, m2, to); f.Tube(line, .0225f * size, .0125f * size, k * 1.6f, (a, c) => .0020f * size * Cut(MathF.IEEERemainder(a / size + c * c * .006f, .014f), .0045f)); f.Tube([line[^2], to], .013f * size, .016f * size, k); var end = line[^1] - line[^3]; float dir = MathF.Atan2(end.Y, end.X);
            for (int i = 0; i < 5; i++)
            {
                int n = i switch { 0 => 0, 1 => 4, 2 => 1, 3 => 3, _ => 2 }; float t = (n - 2) / 2f, turn = arm.Curl * (t == 0 ? .35f : t) * side; var stem = Curl(to, dir + t * arm.Open, .115f * size, turn, 8, 1.4f, .10f * (1 - MathF.Abs(t))); f.Tube(stem, .0100f * size, .0062f * size, k * .6f, (a, c) => .0009f * size * MathF.Sin(a / size * 420) * (1 - c * c)); var tip = stem[^1] - stem[^2]; float d = MathF.Atan2(tip.Y, tip.X);
                for (int j = 0; j < 5; j++) { float q = (j - 2) / 2f; f.Tube(Curl(stem[^1], d + q * .55f, dice.In(.075f, .115f) * size, q * 1.5f + turn * .5f, 9, 1.3f), .0046f * size, .0012f * size, k * .3f); }
            }
        }
        foreach (var arm in pose.Arms) if (MathF.Cos(arm.Socket) < -.05f) Limb(arm);
        // The barrel: five swollen ridges with furrows between them, and fine lines that follow the swelling.
        f.Turned(P(0, .165f, 0), .56f * size, pose.Lean, .175f * size, t => Girth(t) * size, (t, a) =>
        {
            float b = side * a + pose.Turn, lobe = MathF.Abs(MathF.Cos(b * 2.5f)), ridge = MathF.Pow(lobe, .62f), z = (.078f * ridge - .062f) * MathF.Sin(Pi * Mix(.12f, .9f, t));
            float line = t * 27 + lobe * 1.1f, band = MathF.IEEERemainder(line, 1); z += .0075f * Cut(band, .24f) * Step(.12f, .4f, lobe) * Step(.9995f, .992f, lobe) * Step(0, .1f, t) * Step(1, .92f, t) + .0040f * Cut(MathF.IEEERemainder(b * 2.5f / Pi, 1), .035f); return z * size;
        }, k);
        if (pose.Section)
        {
            // Half of it is open, as they liked to draw: a thick wall, five chambers, and the cord with its knots.
            var low = Vector2.Min(V(P(0, .2f, 0).X, P(0, .2f, 0).Y), V(P(.16f, .7f, 0).X, P(.16f, .7f, 0).Y)) - V(.03f, .03f) * size; var high = Vector2.Max(V(P(0, .2f, 0).X, P(0, .2f, 0).Y), V(P(.16f, .7f, 0).X, P(.16f, .7f, 0).Y)) + V(.05f, .05f) * size;
            f.Work(low, high, (x, y, z) =>
            {
                float dx = (x - at.X) / size, dy = (y - at.Y) / size, u = side * (cos * dx + sin * dy), v = cos * dy - sin * dx, t = (v - .165f) / .56f; if (t < .04f || t > .95f || u < .010f) return z; float w = Girth(t) - .020f, d = MathF.Min(MathF.Min(u - .010f, w - u), MathF.Min(t - .04f, .95f - t) * .56f); if (d < 0) return z; float face = .118f * size, o = face - size * .040f * Step(0, .006f, d);
                float c = t * 5 - .22f, n = MathF.Floor(c); if (n >= 0 && n < 5) { float py = (c - n - .5f) * .112f, px = (u - .020f - w * .47f), rx = w * .40f, q = MathF.Sqrt(px * px / (rx * rx) + py * py / (.043f * .043f)); if (q < 1) o = MathF.Max(o, face - size * (.040f - .034f * MathF.Sqrt(1 - q * q)) + size * .010f * Cut(q - .52f, .16f) - size * .012f * Step(.24f, .18f, q)); }
                float knot = MathF.IEEERemainder(v, .037f), r = .0085f * (1 + .5f * MathF.Exp(-knot * knot * 9000)); float s = (u - .020f) / r; if (s * s < 1) o = MathF.Max(o, face - size * (.034f - r * 1.6f * MathF.Sqrt(1 - s * s))); return o;
            });
        }
        foreach (var arm in pose.Arms) if (MathF.Cos(arm.Socket) >= -.05f) Limb(arm);
        // Neck with gills, and the star of the head as from above, with an eye at each point.
        f.Turned(P(0, .69f, .02f), .085f * size, pose.Lean, .09f * size, t => (.062f + .026f * MathF.Sin(t * Pi)) * size, (t, a) => .0045f * size * Cut(MathF.IEEERemainder(t * 4 + MathF.Abs(a) * .5f, 1), .35f), k);
        if (pose.Points == 0) { for (int i = 0; i < 9; i++) f.Tube(Curl(P((i - 4) * .013f, .745f, .03f), A(Pi / 2) - (i - 4) * .22f, dice.In(.03f, .075f) * size, dice.In(-1.2f, 1.2f), 6), .010f * size, .003f * size, k); return; }
        var star = P(0, .862f, 0); float clear = .205f * size; f.Work(V(star.X - clear, star.Y - clear), V(star.X + clear, star.Y + clear), (x, y, z) => { float l = MathF.Sqrt((x - star.X) * (x - star.X) + (y - star.Y) * (y - star.Y)) / clear; return z < star.Z ? z - .06f * size * Step(1, .8f, l) : z; });
        Head(f, P(0, .862f, .105f), .150f * size, A(Pi / 2) + pose.Tilt * side, dice, pose.Points);
    }
    /// <summary>The starfish head: five swollen points, eyes on them, mouths between them, and the hair.</summary>
    public static void Head(Layer f, Vector3 c, float r, float turn, Dice dice, int n = 5)
    {
        for (int i = 0; i < n; i++) { float a = turn + (i + .5f) * 2 * Pi / n; for (int j = 0; j < 9; j++) { float t = (j - 4) / 4f; f.Tube(Curl(c + V(0, 0, -.25f * r), a + t * .46f, r * dice.In(.92f, 1.10f) * (1 - .10f * t * t), t * .7f + dice.In(-.25f, .25f), 8), r * .024f, r * .008f, 0); } }
        for (int i = 0; i < n; i++) { float a = turn + (i + .5f) * 2 * Pi / n; var d = Dir(a); var end = c + V(d.X * r * .62f, d.Y * r * .62f, r * .05f); f.Tube([c + V(d.X * r * .2f, d.Y * r * .2f, 0), end], r * .085f, r * .062f, .02f * r); f.Ball(end, r * .105f, .02f * r); f.Work(V(end.X - r * .1f, end.Y - r * .1f), V(end.X + r * .1f, end.Y + r * .1f), (x, y, z) => { float l = MathF.Sqrt((x - end.X) * (x - end.X) + (y - end.Y) * (y - end.Y)) / r; return z - .10f * r * Step(.062f, .035f, l); }); }
        for (int i = 0; i < n; i++)
        {
            float a = turn + i * 2 * Pi / n; var d = Dir(a); f.Tube(Curve(5, c + V(0, 0, r * .10f), c + V(d.X * r * .5f, d.Y * r * .5f, r * .10f), c + V(d.X * r * .88f, d.Y * r * .88f, r * .02f)), r * .27f, r * .070f, .10f * r, (s, q) => r * (.030f * Cut(q, .16f) + .018f * Cut(MathF.IEEERemainder(s / r * 9 + MathF.Abs(q) * 1.2f, 1), .30f) * Step(.12f, .35f, MathF.Abs(q))));
            var eye = c + V(d.X * r * .98f, d.Y * r * .98f, r * .06f); f.Ball(eye, r * .165f, .03f * r); f.Work(V(eye.X - r * .17f, eye.Y - r * .17f), V(eye.X + r * .17f, eye.Y + r * .17f), (x, y, z) => { float l = MathF.Sqrt((x - eye.X) * (x - eye.X) + (y - eye.Y) * (y - eye.Y)) / r; return z + r * (.035f * Cut(l - .105f, .028f) - .075f * Step(.050f, .030f, l)); });
        }
        f.Ball(c + V(0, 0, r * .16f), r * .23f, .10f * r); f.Work(V(c.X - r * .2f, c.Y - r * .2f), V(c.X + r * .2f, c.Y + r * .2f), (x, y, z) => z + r * .05f * Cut(Form.Poly(V(x, y), Star(V(c.X, c.Y), r * .15f, .45f, turn, n)), .022f * r));
    }
    /// <summary>A wing like a fan: ribs, skin that sags between them, and a ragged edge.</summary>
    public static void Wing(Layer f, Vector3 root, float length, float a0, float a1, float size)
    {
        int ribs = 8; float Reach(float t) => length * (.80f + .20f * MathF.Sin(Pi * Clamp(t * .85f + .15f))); f.Put(V(root.X - length, root.Y - length), V(root.X + length, root.Y + length), .003f * size, (x, y) =>
        {
            float px = x - root.X, py = y - root.Y, l = MathF.Sqrt(px * px + py * py), a = MathF.Atan2(py, px), span = a1 - a0, t = MathF.IEEERemainder(a - (a0 + a1) / 2, 2 * Pi) / span + .5f; if (t < -.01f || t > 1.01f || l < .01f) return None; float g = t * ribs, b = MathF.IEEERemainder(g, 1), far = Reach(t) * (1 - .085f * (1 - MathF.Pow(MathF.Abs(b) * 2 - 1, 2)) + .010f * MathF.Cos(g * 2 * Pi * 5)); if (l > far) return None;
            float q = l / far, z = root.Z + size * (.030f * q - .026f * (1 - MathF.Cos(b * 2 * Pi)) * .5f * Step(.05f, .5f, q)); float arc = MathF.IEEERemainder(q * 13 + .28f * MathF.Cos(b * 2 * Pi), 1); z += size * .0024f * Cut(arc, .20f) * Step(.2f, .35f, q); float across = MathF.Abs(b) / ribs * MathF.Abs(span) * l, thick = size * Mix(.0115f, .0045f, q); if (across < thick) z = MathF.Max(z, root.Z + size * .030f * q + MathF.Sqrt(thick * thick - across * across) * 1.1f); return z;
        });
    }
    /// <summary>Foam that wants to be something: a heavy mass, packed with bubbles, and here and there an eye.</summary>
    /// <param name="mass">Balls that the mass is made of.</param>
    public static void Shoggoth(Layer f, (Vector3 At, float R)[] mass, (Vector3[] Line, float R0, float R1)[] arms, Dice dice, Vector2 looks, float eyes = .16f)
    {
        foreach (var (line, r0, r1) in arms) f.Tube(line, r0, r1, .05f, null, .8f); foreach (var (at, r) in mass) f.Ball(at, r, .085f, .62f);
        // It never lies still: folds run down over it and along its limbs.
        var low = V(mass.Min(m => m.At.X - m.R), 0); var high = V(mass.Max(m => m.At.X + m.R), 1); foreach (var a in arms) { low = Vector2.Min(low, V(a.Line.Min(p => p.X) - .1f, 0)); high = Vector2.Max(high, V(a.Line.Max(p => p.X) + .1f, 1)); }
        f.Work(low, high, (x, y, z) => { float a = Rough(x * 3, y * 3, 200, 2), b = Rough(x * 6 + a * 3, y * 2.2f, 203, 3); return z + .13f * a - .055f * MathF.Exp(-b * b * 900); });
        // Large bubbles first, then smaller ones into what is left. They come in shoals: here a boil, there smooth hide.
        var all = new List<Vector3>(); var grid = new Dictionary<(int, int), List<Vector3>>(); (int, int) Cell(float x, float y) => ((int)(x / .13f), (int)(y / .13f));
        bool Free(float x, float y, float r) { var (i, j) = Cell(x, y); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (grid.TryGetValue((i + a, j + b), out var l)) foreach (var o in l) { float d = MathF.Max(r, o.Z) + MathF.Min(r, o.Z) * .86f; if ((o.X - x) * (o.X - x) + (o.Y - y) * (o.Y - y) < d * d) return false; } return true; }
        const int tries = 90000; for (int n = 0; n < tries; n++)
        {
            float x = dice.In(low.X, high.X), y = dice.In(low.Y, high.Y), shoal = Noise(x * 6, y * 6, 210), r = (.060f * MathF.Pow(1 - n / (float)tries, 2.6f) + .0040f) * Mix(.55f, 1.15f, shoal); if (r > .02f && shoal < .42f) continue; bool on = f.At(x, y) > None; for (int k = 0; k < 6 && on; k++) { var d = Dir(k * Pi / 3) * r * .85f; on = f.At(x + d.X, y + d.Y) > None; } if (!on || !Free(x, y, r)) continue;
            all.Add(V(x, y, r)); var c = Cell(x, y); if (!grid.TryGetValue(c, out var l)) grid[c] = l = []; l.Add(V(x, y, r));
        }
        foreach (var b in all)
        {
            float r = b.Z; bool eye = r > .012f && dice.Yes(eyes * (r > .022f ? 1.5f : 1)); var way = looks - V(b.X, b.Y); way /= MathF.Max(.01f, way.Length()); var iris = V(b.X, b.Y) + way * r * .30f; var (ss, cc) = MathF.SinCos(dice.In(-Pi, Pi)); bool burst = !eye && r > .010f && dice.Yes(.12f); int kind = (int)(dice.Next() * 3); float tall = dice.In(.55f, .8f);
            f.Work(V(b.X - r, b.Y - r), V(b.X + r, b.Y + r), (x, y, z) =>
            {
                float px = x - b.X, py = y - b.Y, q = (px * px + py * py) / (r * r); if (q >= 1) return z; float l = MathF.Sqrt(q), o = z + r * (tall * MathF.Sqrt(1 - q) - .10f); if (burst) return z + r * (.26f * MathF.Exp(-(l - .78f) * (l - .78f) * 60) - .42f * Step(.72f, .35f, l) * (.8f + .4f * Noise(x * 90, y * 90, 3)));
                if (!eye) return o; float ix = x - iris.X, iy = y - iris.Y, ex = cc * ix + ss * iy, ey = cc * iy - ss * ix, i = MathF.Sqrt(ix * ix + iy * iy) / r; o += r * .10f * Cut(i - .46f, .07f) + r * .05f * MathF.Cos(MathF.Atan2(iy, ix) * 14) * Step(.44f, .36f, i) * Step(.16f, .22f, i);
                // Pupils of three kinds: a hole, a slit, and a cross like that of a goat or a squid.
                float hole = kind switch { 0 => i - .17f, 1 => MathF.Max(MathF.Abs(ex) / r * 2.6f, MathF.Abs(ey) / r * .55f) - .17f, _ => MathF.Min(MathF.Max(MathF.Abs(ex) * 3, MathF.Abs(ey) * .7f), MathF.Max(MathF.Abs(ey) * 3, MathF.Abs(ex) * .7f)) / r - .17f }; return o - r * .32f * Step(.03f, -.05f, hole);
            });
        }
    }
}

/// <summary>What grows, and what was built.</summary>
static class Thing
{
    /// <summary>A scale tree: a trunk with the scars of its leaves in slanting rows, and a crown that hangs.</summary>
    public static void Scales(Layer f, Vector2 foot, float tall, float wide, float lean, Dice dice)
    {
        f.Turned(V(foot.X, foot.Y, 0), tall, lean, wide * 2, t => wide * (1 - .42f * t + .8f * MathF.Exp(-t * 16)), (t, a) => { float u = a / 1.12f * 3, v = t * tall / wide * 1.15f, p = MathF.IEEERemainder(u + v, 1), q = MathF.IEEERemainder(u - v, 1), e = MathF.Max(MathF.Abs(p), MathF.Abs(q)); return wide * (.16f * Step(.48f, .30f, e) - .13f * Step(.17f, .06f, e)); });
        var (s, c) = MathF.SinCos(lean); var top = V(foot.X - s * tall, foot.Y + c * tall, .02f); for (int i = 0; i < 5; i++) { float a = Pi / 2 + (i - 2) * .52f + lean; var branch = Curl(top - V(0, .01f, 0), a, tall * .20f, (i - 2) * -.25f, 8); f.Tube(branch, wide * .42f, wide * .22f, .01f, (l, q) => wide * .07f * MathF.Cos(l / wide * 9 + q * 3)); foreach (int k in (int[])[4, 6, 8]) for (int j = 0; j < 9; j++) { float t = (j - 4) / 4f; f.Tube(Curl(branch[k], a + t * 1.7f, dice.In(.10f, .16f) * tall, -t * 1.5f - MathF.Cos(a + t) * .9f, 10, 1.1f), .0050f, .0012f, 0); } }
    }
    /// <summary>A frond: a stalk with leaflets that get shorter toward a tip that is still rolled up.</summary>
    public static void Frond(Layer f, Vector3 from, float angle, float length, float bend, float leaf, int pairs = 22)
    {
        var line = Curl(from, angle, length, bend, 26, 1.5f); for (int i = 2; i < pairs; i++) { float t = i / (float)pairs; int k = Math.Min(24, (int)(t * 25)); var d = line[k + 1] - line[k]; float a = MathF.Atan2(d.Y, d.X), l = leaf * MathF.Sin(Pi * Clamp(.12f + t * .86f)) * (1 - .35f * t); foreach (int s in (int[])[-1, 1]) Leaf(f, line[k], a + s * 1.05f, l, l * .17f, -s * .45f); } f.Tube(line, .0085f, .0028f, .002f, (_, q) => .0016f * Cut(q, .4f)); f.Tube(Curl(line[^1], MathF.Atan2((line[^1] - line[^2]).Y, (line[^1] - line[^2]).X), leaf * .55f, MathF.Sign(bend) * 7, 18, .8f), .0050f, .0025f, 0);
    }
    /// <summary>One leaf with a rib, thick in the middle.</summary>
    public static void Leaf(Layer f, Vector3 from, float angle, float length, float wide, float bend = 0)
    {
        var line = Curl(from, angle, length, bend, 5); var low = new Vector2(line.Min(p => p.X), line.Min(p => p.Y)) - V(wide, wide); var high = new Vector2(line.Max(p => p.X), line.Max(p => p.Y)) + V(wide, wide);
        f.Put(low, high, 0, (x, y) => { float best = 9, at = 0; for (int i = 0; i < 5; i++) { float ex = line[i + 1].X - line[i].X, ey = line[i + 1].Y - line[i].Y, px = x - line[i].X, py = y - line[i].Y, t = Clamp((px * ex + py * ey) / (ex * ex + ey * ey)); px -= ex * t; py -= ey * t; float d = px * px + py * py; if (d < best) { best = d; at = (i + t) / 5; } } float w = wide * MathF.Pow(MathF.Sin(Pi * Clamp(at * .90f + .08f)), .7f); best = MathF.Sqrt(best); if (best >= w) return None; float q = best / w; return from.Z + wide * (.75f * MathF.Sqrt(1 - q * q * .9f) + .30f * Cut(best, wide * .22f)); });
    }
    /// <summary>A horsetail: joints, with a wheel of needles at each.</summary>
    public static void Joints(Layer f, Vector2 foot, float tall, float wide, float lean, Dice dice)
    {
        int n = 7; f.Turned(V(foot.X, foot.Y, 0), tall, lean, wide * 1.4f, t => wide * (1 - .55f * t) * (1 + .16f * MathF.Pow(MathF.Abs(MathF.Cos(t * n * Pi)), 12)), (t, a) => wide * (.10f * MathF.Cos(a * 11) - .30f * MathF.Pow(MathF.Abs(MathF.Cos(t * n * Pi)), 40))); var (s, c) = MathF.SinCos(lean);
        for (int i = 2; i <= n; i++) { float t = i / (float)n; var at = V(foot.X - s * tall * t, foot.Y + c * tall * t, wide * .5f); for (int j = 0; j < 10; j++) { float a = Pi / 2 + lean + (j - 4.5f) * .30f; f.Tube(Curl(at, a, tall * .17f * (1.15f - t * .6f) * dice.In(.9f, 1.1f), -(j - 4.5f) * .10f, 7), .0036f, .0010f, 0); } }
        f.Turned(V(foot.X - s * tall, foot.Y + c * tall, 0), tall * .10f, lean, wide, t => wide * .75f * MathF.Sqrt(MathF.Max(.02f, 1 - t * t)), (t, a) => wide * .12f * MathF.Cos(t * 22) * MathF.Cos(a * 8));
    }
    /// <summary>A tower of the city, of one of five kinds.</summary>
    public static void Tower(Layer f, float x, float foot, float wide, float tall, int kind, float z, Dice dice)
    {
        float r = wide / 2; float Windows(float t, float a, float rows, float cols) { float u = a * cols / Pi, v = t * rows, p = MathF.IEEERemainder(u, 1), q = MathF.IEEERemainder(v, 1); return Hash((int)MathF.Round(u) + 50, (int)MathF.Round(v), (int)(x * 977)) < .82f ? -.012f * Step(.30f, .22f, MathF.Sqrt(p * p * 2.2f + q * q)) : 0; }
        switch (kind)
        {
            case 0: // A cone in courses with a needle.
                f.Turned(V(x, foot, z), tall, 0, r, t => r * (1 - .80f * t), (t, a) => .0035f * Cut(MathF.IEEERemainder(t * tall / .030f, 1), .20f) + (t < .75f ? Windows(t, a, tall / .06f, 5) : 0)); f.Tube([V(x, foot + tall * .97f, z), V(x, foot + tall * 1.35f, z)], r * .16f, .0018f, .004f); f.Ball(V(x, foot + tall * 1.08f, z), r * .26f, .004f); break;
            case 1: // A shaft that carries discs with scalloped rims.
                f.Turned(V(x, foot, z), tall, 0, r, t => r * .56f * (1 + .25f * MathF.Exp(-t * 14)), (t, a) => .003f * MathF.Cos(a * 16) + Windows(t, a, tall / .07f, 4)); for (int i = 0; i < 4; i++) { float y = foot + tall * (.86f + i * .075f), w = r * (1.18f - i * .22f); f.Turned(V(x, y, z), tall * .045f, 0, w, t => w * (.86f + .14f * MathF.Sin(t * Pi)), (t, a) => .007f * MathF.Abs(MathF.Cos(a * 9)) - .004f); } f.Tube([V(x, foot + tall * 1.1f, z), V(x, foot + tall * 1.38f, z)], r * .12f, .0015f); break;
            case 2: // Cubes that cling to each other.
                { float y = foot, w = r; for (int i = 0; i < 4; i++) { float h = tall / 4 * dice.In(.85f, 1.15f), off = dice.In(-.2f, .2f) * r; float cx = x + off, cy = y; f.Plate([V(cx - w, cy), V(cx + w * .55f, cy), V(cx + w * .55f, cy + h), V(cx - w, cy + h)], z + r * .75f, .004f, 0, (px, py) => { float u = MathF.IEEERemainder((px - cx) / .034f, 1), v = MathF.IEEERemainder((py - cy) / .052f - .5f, 1); return -.010f * Step(.32f, .24f, MathF.Max(MathF.Abs(u), MathF.Abs(v) * .8f)); }); f.Plate([V(cx + w * .55f, cy), V(cx + w, cy + .012f), V(cx + w, cy + h + .012f), V(cx + w * .55f, cy + h)], z + r * .45f, .003f, 0); f.Plate([V(cx - w, cy + h), V(cx + w * .55f, cy + h), V(cx + w, cy + h + .012f), V(cx - w * .55f, cy + h + .012f)], z + r * .60f, .002f, 0); y += h; w *= .82f; } break; }
            case 3: // Steps, with a star on top.
                for (int i = 0; i < 7; i++) { float w = r * (1 - i * .125f), y = foot + tall * i / 7f; f.Plate([V(x - w, y), V(x + w, y), V(x + w, y + tall / 7), V(x - w, y + tall / 7)], z + r * (.8f - i * .07f), .005f, 0, (px, py) => .0035f * Cut(MathF.IEEERemainder((px - x) / .024f, 1) * .024f, .0032f)); } f.Plate(Star(V(x, foot + tall * 1.09f), r * .36f, .45f), z + r * .5f, .006f); break;
            default: // Cut open: floors, and the ramp that winds up through them.
                { float n = MathF.Max(3, MathF.Round(tall / .085f)); f.Turned(V(x, foot, z), tall, 0, r, t => r * (1 - .22f * t), (t, a) => 0, 0, .5f); f.Work(V(x - r, foot), V(x + r, foot + tall), (px, py, h) => { float t = (py - foot) / tall, w = r * (1 - .22f * t) - .012f, u = px - x; if (MathF.Abs(u) > w || t < .02f || t > .97f) return h; float v = t * n, q = v - MathF.Floor(v), face = z + r * .55f; int k = (int)v; float slope = (k % 2 == 0 ? u : -u) / w * .5f + .5f, ramp = q - slope * .86f; float o = face - .026f; if (q < .10f || q > .97f) o = face; if (MathF.Abs(ramp) < .07f) o = face - .004f; if (ramp < 0 && q > .1f) o = MathF.Max(o, face - .017f + .003f * Cut(MathF.IEEERemainder(u / .018f, 1), .25f)); return o; }); f.Turned(V(x, foot + tall, z), tall * .12f, 0, r, t => r * .80f * MathF.Sqrt(MathF.Max(.001f, 1 - t * t)), (t, a) => .003f * MathF.Cos(a * 15)); break; }
        }
    }
    /// <summary>A stone of the city: a front with a star and rows of dots, a side and a top.</summary>
    public static void Block(Layer f, Vector2 c, float w, float h, float turn, float z)
    {
        var (s, q) = MathF.SinCos(turn); Vector2 P(float x, float y) => c + V(q * x - s * y, s * x + q * y); float d = .07f; f.Plate([P(-w, -h), P(w, -h), P(w, h), P(-w, h)], z, .008f, 0, (x, y) =>
        {
            float u = q * (x - c.X) + s * (y - c.Y), v = q * (y - c.Y) - s * (x - c.X); float o = 0, frame = MathF.Max(MathF.Abs(u) - w, MathF.Abs(v) - h); o += .007f * Cut(frame + .028f, .006f) + .004f * Cut(frame + .042f, .004f); float star = Form.Poly(V(u, v), Star(default, h * .74f, .40f)); o += .010f * Cut(star, .007f) + (star < 0 ? .006f * Cut(MathF.IEEERemainder(star / .021f, 1) * .021f, .0045f) : 0); foreach (int m in (int[])[-1, 1]) for (int i = 0; i < 3; i++) for (int j = 0; j < 5; j++) if (Hash(i + 7 * m, j, 3) < .7f) { float e = V(u - m * (w * .66f + i * .034f - .02f), v - (j - 2) * .042f).Length(); o -= .011f * Step(.0105f, .006f, e); } return o;
        });
        f.Plate([P(-w, h), P(w, h), P(w + d, h + d * .6f), P(-w + d, h + d * .6f)], z - .025f, .004f, 0, (x, y) => .0025f * Cut(MathF.IEEERemainder((q * (x - c.X) + s * (y - c.Y) - (q * (y - c.Y) - s * (x - c.X)) * 1.6f) / .03f, 1), .2f)); f.Plate([P(w, -h), P(w + d, -h + d * .6f), P(w + d, h + d * .6f), P(w, h)], z - .045f, .004f);
    }
}

static class Scenes
{
    /// <summary>How they raised the first stone of the city in their fern country, by the hands of others.</summary>
    public static void Raising(Wall w)
    {
        if (w.Copy) { var old = new Wall(false); Raising(old); w.Plane(old); Mock(w); return; }
        Frame(w); var dice = new Dice(11); const float G = .092f;
        void One(Vector2 at, float size, Figure.Pose pose, float level, int seed, bool flip = false, float paint = .75f) { float m = size * 1.05f; var f = new Layer(at.X - m, MathF.Max(0, at.Y - size * .75f), at.X + m, MathF.Min(1, at.Y + size * 1.25f)); Figure.Elder(f, at, size, pose, new Dice(seed), flip); w.Press(f, level, .20f, 1.15f, paint: paint); }
        Ground(w, G);
        // Far away and low: hills with groves, a line of others that drag stones, and the stars of that age above.
        var far = new Layer(.36f, .05f, 7.66f, .95f); far.Put(V(.36f, .05f), V(7.66f, .6f), 0, (x, y) => { float top = G + .13f + Rough(x * 1.3f, 3, 95, 3) * .34f, d = top - y; return d < 0 ? None : .010f * MathF.Min(1, d / .012f) + .0035f * Cut(MathF.IEEERemainder(d / .030f + Rough(x * 4, d * 9, 96) * .8f, 1), .16f); }); w.Press(far, .003f, .5f, .9f, 0);
        far = new Layer(.36f, .05f, 7.66f, .95f); for (int i = 0; i < 46; i++) { float x = dice.In(.4f, 7.6f), y = G + .11f + Rough(x * 1.3f, 3, 95, 3) * .34f, t = dice.In(.06f, .13f); if (x is > 3.3f and < 5.1f) continue; if (dice.Yes(.5f)) { far.Tube([V(x, y, 0), V(x + dice.In(-.01f, .01f), y + t, 0)], .0055f, .0035f, 0); for (int j = 0; j < 9; j++) far.Tube(Curl(V(x, y + t, .003f), Pi / 2 + (j - 4) * .5f, t * .42f, -(j - 4) * .35f, 7), .0028f, .0012f, 0); } else { far.Tube([V(x, y, 0), V(x, y + t * 1.2f, 0)], .004f, .0015f, 0); for (int j = 1; j < 6; j++) foreach (int m in (int[])[-1, 1]) far.Tube(Curl(V(x, y + t * j * .2f, .002f), Pi / 2 - m * .9f, t * .28f * (1.1f - j * .13f), m * .8f, 5), .0022f, .0010f, 0); } } w.Press(far, .009f, .6f, .9f, .004f);
        var sky = new Layer(.36f, .55f, 7.66f, .95f); for (int i = 0; i < 60; i++) { float x = dice.In(.42f, 7.6f), y = dice.In(.60f, .92f), t = dice.In(.007f, .017f); sky.Plate(Star(V(x, y), t, .42f, dice.In(0, 6)), .008f, .004f); } w.Press(sky, .004f, .5f, 1, .003f);
        // The grove.
        var back = new Layer(.38f, .05f, 2.3f, .99f); Thing.Joints(back, V(.66f, G), .52f, .020f, .04f, dice); Thing.Joints(back, V(.80f, G), .38f, .016f, -.05f, dice); Thing.Joints(back, V(1.98f, G), .46f, .019f, -.03f, dice); Thing.Joints(back, V(2.10f, G), .34f, .015f, .06f, dice); w.Press(back, .008f, .22f, .75f, .006f);
        var trees = new Layer(.38f, .05f, 2.3f, .99f); Thing.Scales(trees, V(.98f, G), .62f, .050f, .03f, dice); w.Press(trees, .016f, .26f, .8f); trees = new Layer(1.2f, .05f, 2.3f, .99f); Thing.Scales(trees, V(1.78f, G), .56f, .044f, -.05f, dice); w.Press(trees, .013f, .26f, .8f);
        var fern = new Layer(.36f, .05f, 2.4f, .95f); foreach (var (x, n, l) in ((float, int, float)[])[(.55f, 7, .34f), (1.21f, 6, .26f), (2.02f, 7, .30f)]) { f_Trunk(fern, x, G, l); for (int i = 0; i < n; i++) { float t = (i - (n - 1) / 2f) / ((n - 1) / 2f); Thing.Frond(fern, V(x, G + l * .55f, .012f * (1 - MathF.Abs(t))), Pi / 2 - t * 1.05f, l * dice.In(.9f, 1.1f), -t * 1.7f - .001f, l * .24f); } } w.Press(fern, .022f, .3f, .85f, .008f, .7f);
        One(V(1.46f, G - .01f), .66f, new() { Turn = .1f, Lean = .05f, Tilt = .12f, Wings = .10f, Arms = [new(-2.0f, V(-.36f, .60f, -.02f), -.14f), new(-.75f, V(-.30f, .37f, .15f), .14f, .7f, 1.2f), new(.45f, V(.24f, .30f, .20f), -.2f, .7f, 1.2f), new(1.7f, V(.40f, .62f, .05f), -.22f)] }, .026f, 21);
        // A command is not a gesture but a thought, and they drew it: rings that go out from the star and close around the thing.
        Song(w, V(2.86f, .78f), 2.9f, 5.2f, .010f);
        // The one who commands, larger than the others, and the thing that has to lift.
        One(V(2.86f, G - .01f), .80f, new() { Turn = .32f, Lean = .03f, Tilt = -.10f, Wings = .62f, Arms = [new(-2.1f, V(-.34f, .30f, -.02f), .12f), new(-1.1f, V(-.30f, .52f, .12f), -.2f), new(.35f, V(.36f, .46f, .20f), -.18f, .85f, .6f), new(1.35f, V(.44f, .74f, .08f), -.2f, .95f, .5f)] }, .028f, 22);
        var beast = new Layer(3.1f, 0, 5.4f, 1); Vector3 stone = V(4.22f, .735f, .16f); Thing.Block(beast, V(stone.X, stone.Y), .40f, .135f, .055f, .20f); w.Press(beast, .030f, .35f, .9f);
        beast = new Layer(3.1f, 0, 5.4f, 1); Figure.Shoggoth(beast, [(V(4.20f, .27f, 0), .27f), (V(3.93f, .22f, 0), .20f), (V(4.50f, .21f, 0), .20f), (V(4.33f, .40f, 0), .17f), (V(4.05f, .41f, 0), .16f), (V(3.72f, .15f, 0), .11f), (V(4.72f, .14f, 0), .10f), (V(4.22f, .14f, 0), .16f)],
            [(Curve(8, V(3.95f, .38f, .05f), V(3.74f, .50f, .06f), V(3.70f, .66f, .10f), V(3.80f, .79f, .16f), V(3.92f, .80f, .19f)), .085f, .040f), (Curve(8, V(4.48f, .36f, .05f), V(4.74f, .46f, .06f), V(4.79f, .66f, .10f), V(4.70f, .83f, .16f), V(4.56f, .87f, .18f)), .080f, .036f), (Curve(8, V(4.20f, .45f, .05f), V(4.17f, .56f, .12f), V(4.14f, .66f, .20f)), .095f, .055f), (Curve(8, V(3.75f, .14f, 0), V(3.58f, .12f, .01f), V(3.44f, .11f, 0)), .075f, .024f), (Curve(8, V(4.72f, .13f, 0), V(4.90f, .12f, .01f), V(5.04f, .10f, 0)), .07f, .02f)], new Dice(5), V(2.86f, .78f)); w.Press(beast, .008f, .26f, .85f, .016f, .8f);
        // Three who measure, one behind the other, and one of them opened.
        One(V(5.86f, G + .012f), .64f, new() { Turn = .5f, Lean = .02f, Wings = 0, Arms = [new(-1.4f, V(-.32f, .66f, .05f), .2f), new(.8f, V(.26f, .30f, .16f), -.14f)] }, .012f, 25, true); One(V(5.56f, G), .68f, new() { Turn = .2f, Lean = .04f, Section = true, Arms = [new(-1.9f, V(-.38f, .58f, 0), .16f), new(-.8f, V(-.30f, .34f, .15f), .15f), new(1.6f, V(.36f, .70f, .05f), -.2f)] }, .021f, 24); One(V(5.22f, G - .01f), .72f, new() { Turn = -.1f, Lean = .06f, Tilt = .1f, Wings = .12f, Arms = [new(-1.8f, V(-.40f, .70f, .02f), .2f, .9f, .5f), new(-.6f, V(-.34f, .44f, .18f), .16f), new(.5f, V(.20f, .27f, .2f), -.16f), new(1.8f, V(.34f, .50f, 0), -.2f)] }, .029f, 23);
        // Names and numbers stand beside whoever they belong to.
        foreach (var (x, y, rows, seed) in ((float, float, int, int)[])[(2.14f, .87f, 3, 1), (3.30f, .16f, 2, 2), (5.36f, .84f, 3, 3), (6.10f, .60f, 5, 4), (1.28f, .60f, 2, 5), (.46f, .84f, 3, 6)]) for (int i = 0; i < rows; i++) for (int j = 0; j < 3; j++) if (Hash(i + seed * 9, j, 13) < .66f) w.Dot(V(x + j * .030f, y - i * .034f), .0085f, .012f);
        // The city as it was going to be, and two who come down to it.
        for (int row = 0; row < 3; row++) { var city = new Layer(6.0f, .05f, 7.7f, .99f); int n = 7 - row; for (int i = 0; i < n; i++) { float x = 6.32f + (i + .5f + dice.In(-.15f, .15f)) * 1.28f / n, t = 1 - MathF.Abs((x - 7.0f) / .75f) * .55f; Thing.Tower(city, x, G + .07f * (2 - row) * .5f, dice.In(.13f, .20f) * (1 + row * .10f), dice.In(.8f, 1.1f) * t * (.56f - row * .15f), (i * 3 + row * 2) % 5, 0, dice); } w.Press(city, .004f + row * .010f, .30f, .8f, .006f, .6f); }
        One(V(6.42f, .60f), .34f, new() { Turn = .2f, Lean = -.9f, Swims = true, Wings = .8f, Arms = [new(-.6f, V(-.24f, .36f, .15f), .15f), new(.6f, V(.22f, .34f, .15f), -.15f)] }, .020f, 31); One(V(7.56f, .66f), .28f, new() { Turn = .1f, Lean = .8f, Swims = true, Wings = .8f, Arms = [new(-.6f, V(-.24f, .36f, .15f), .15f), new(.6f, V(.22f, .34f, .15f), -.15f)] }, .016f, 32);
    }
    /// <summary>The same picture, made by the one who had to lift. It stands where the master stood and has given itself his shape, and those who carry the stone have lost something.</summary>
    private static void Mock(Wall w)
    {
        Frame(w); var dice = new Dice(77); const float G = .092f; void One(Vector2 at, float size, Figure.Pose pose, float level, bool flip = false) { float m = size * 1.05f; var f = new Layer(at.X - m, MathF.Max(0, at.Y - size * .75f), at.X + m, MathF.Min(1, at.Y + size * 1.25f)); Figure.Elder(f, at, size, pose, new Dice(5), flip); w.Press(f, level, .24f, 1.3f, .03f); } Ground(w, G);
        // Trees that bear hands, all of them the same tree.
        foreach (float x in (float[])[.62f, 1.06f, 1.94f]) { var f = new Layer(.36f, .05f, 2.4f, .97f); f.Turned(V(x, G, 0), .44f, .05f, .08f, t => .040f - .012f * t, (t, a) => .010f * MathF.Cos(t * 40)); for (int i = 0; i < 6; i++) { float a = Pi / 2 + (i - 2.5f) * .62f; var arm = Curl(V(x - .02f, G + .42f, .02f), a, .20f, (i - 2.5f) * -.3f, 8); f.Tube(arm, .020f, .012f, .01f); for (int j = 0; j < 5; j++) f.Tube(Curl(arm[^1], a + (j - 2) * .5f, .11f, (j - 2) * 1.1f, 9), .010f, .004f, .004f); } w.Press(f, .020f, .3f, .8f, .02f); }
        // Angles and spirals in fives, which do not close.
        foreach (var (x, y, q, turn) in ((float, float, float, float)[])[(.85f, .80f, .11f, .2f), (1.48f, .84f, .085f, 1.9f), (2.18f, .80f, .11f, 4), (5.36f, .86f, .07f, 1), (6.06f, .78f, .12f, 2.6f), (6.62f, .85f, .08f, .7f), (7.30f, .82f, .11f, 3.3f), (3.62f, .20f, .09f, 5)]) { var f = new Layer(x - .16f, MathF.Max(0, y - .16f), x + .16f, MathF.Min(1, y + .16f)); var line = new List<Vector3>(); for (int i = 0; i < 17; i++) { var d = Dir(turn + i * 2 * Pi / 5.23f) * q * MathF.Pow(1 - i / 18f, .9f); line.Add(V(x + d.X, y + d.Y, 0)); } f.Tube([.. line], .010f, .007f, 0); w.Press(f, .016f, .5f, .8f, .006f); }
        var bow = new Figure.Pose() { Points = 0, Turn = .3f, Lean = .16f, Arms = [new(-1.9f, V(-.30f, .80f, .02f), .16f, .8f, .4f), new(-.7f, V(-.24f, .32f, .18f), .12f), new(.7f, V(.12f, .92f, .12f), -.2f, .8f, .4f), new(1.8f, V(.34f, .84f, .02f), -.2f, .8f, .4f)] };
        One(V(1.50f, G - .01f), .60f, bow with { Lean = .3f }, .016f); One(V(4.62f, G - .01f), .60f, bow, .014f); One(V(4.12f, G - .01f), .60f, bow, .018f); var stone = new Layer(3.3f, 0, 5.4f, 1); Thing.Block(stone, V(4.34f, .765f), .43f, .115f, -.07f, .20f); w.Press(stone, .030f, .35f, .9f, .02f);
        foreach (float x in (float[])[5.24f, 5.62f, 6.00f]) One(V(x, G - .01f), .60f, bow with { Lean = .16f + (x - 5) * .1f }, .020f);
        for (int i = 0; i < 6; i++) { var f = new Layer(6.2f, .05f, 7.7f, .95f); float x = 6.42f + i * .22f, tall = .56f - .07f * (i % 3); f.Turned(V(x, G, 0), tall, (i - 2.5f) * .05f, .12f, t => .105f * (1 - .75f * t), (t, a) => .006f * MathF.Cos(t * 44 + a)); float ey = G + tall * .45f; f.Ball(V(x, ey, .055f), .036f, .01f); f.Work(V(x - .04f, ey - .04f), V(x + .04f, ey + .04f), (px, py, z) => z - .03f * Step(.014f, .010f, V(px - x, py - ey).Length())); w.Press(f, .010f + .006f * (i % 2), .4f, .9f, .015f); }
        w.Coarse();
        // Itself it drew with care, and nothing on this wall is as well made.
        Song(w, V(2.70f, .74f), 2.72f, 5.25f, .009f); var mass = new List<(Vector3, float)> { (V(2.72f, .20f, 0), .19f), (V(2.70f, .32f, .02f), .20f), (V(2.70f, .45f, .02f), .185f), (V(2.71f, .57f, .01f), .14f), (V(2.70f, .76f, .05f), .085f), (V(2.52f, .12f, 0), .10f), (V(2.92f, .12f, 0), .11f) }; var arms = new List<(Vector3[], float, float)>();
        for (int i = 0; i < 6; i++) { var d = Dir(Pi / 2 + .12f + i * 2 * Pi / 6); arms.Add((Curve(6, V(2.70f, .76f, .06f), V(2.70f + d.X * .10f, .76f + d.Y * .10f, .06f), V(2.70f + d.X * .185f, .76f + d.Y * .165f, .04f)), .060f, .026f)); } void Reach(params Vector3[] p) => arms.Add((Curve(8, p), .058f, .020f)); Reach(V(2.58f, .47f, .05f), V(2.38f, .56f, .06f), V(2.28f, .44f, .05f), V(2.22f, .52f, .04f)); Reach(V(2.57f, .36f, .05f), V(2.40f, .34f, .06f), V(2.30f, .24f, .05f), V(2.18f, .27f, .04f)); Reach(V(2.82f, .50f, .06f), V(3.00f, .44f, .08f), V(3.12f, .56f, .06f), V(3.10f, .70f, .05f), V(3.20f, .76f, .04f)); Reach(V(2.83f, .37f, .06f), V(3.04f, .30f, .08f), V(3.20f, .40f, .06f), V(3.34f, .38f, .04f)); Reach(V(2.90f, .13f, .02f), V(3.10f, .12f, .02f), V(3.26f, .10f, 0)); Reach(V(2.52f, .12f, .02f), V(2.36f, .12f, .02f), V(2.22f, .10f, 0));
        var self = new Layer(2.0f, 0, 3.6f, 1); Figure.Shoggoth(self, [.. mass], [.. arms], new Dice(9), V(2.7f, .4f), .42f); w.Press(self, .010f, .26f, .85f, .020f, .6f);
    }
    private static void Song(Wall w, Vector2 from, float left, float right, float high) { var song = new Layer(left, .1f, right, .95f); song.Put(V(left, .1f), V(right, .945f), 0, (x, y) => { float dx = x - from.X, dy = y - from.Y, l = MathF.Sqrt(dx * dx + dy * dy * 1.3f), a = MathF.Atan2(dy, dx), fan = Step(.62f, .48f, MathF.Abs(a + .22f)); if (l < .30f || fan <= 0) return None; float ring = MathF.Abs(MathF.IEEERemainder(l + .006f * MathF.Cos(a * 40), .058f)), wide = .0075f * fan * Step(1.9f, 1.2f, l); return ring < wide && w.At((int)(x * S), (int)(y * S)) < -.036f ? high * MathF.Sqrt(1 - ring * ring / wide / wide) : None; }); w.Press(song, .003f, .6f, 1, 0); }
    private static void f_Trunk(Layer f, float x, float g, float l) => f.Turned(V(x, g, 0), l * .58f, 0, .04f, t => .026f * (1 - .2f * t + .5f * MathF.Exp(-t * 12)), (t, a) => .005f * MathF.Sin(t * 60 + MathF.Abs(a) * 4));
    private static void Ground(Wall w, float g)
    {
        var f = new Layer(.36f, .03f, 7.66f, .2f); f.Put(V(.36f, .03f), V(7.66f, .2f), 0, (x, y) => { float top = g - .012f + Rough(x * 2.4f, 1, 90) * .035f; return y < top ? .02f + .008f * Cut(MathF.IEEERemainder((top - y) / .017f, 1), .25f) + .05f * MathF.Min(.02f, top - y) : None; }); w.Press(f, .020f, .2f, .8f, .004f);
    }
    /// <summary>The rims, with their beads, and a tablet of dots at each end.</summary>
    private static void Frame(Wall w)
    {
        Parallel.For(0, w.T, y => { for (int x = 0; x < w.W; x++) { float u = x / (float)S, v = y / (float)S, e = MathF.Min(v, 1 - v); float z = None; if (e < .082f) { z = -.001f; if (e > .044f) z = -.010f * Step(.044f, .056f, e) - .003f - (Deep - .013f) * Step(.058f, .082f, e); float b = MathF.IEEERemainder(u, .024f), q = (b * b + (e - .030f) * (e - .030f)) / (.0092f * .0092f); if (MathF.Abs(e - .030f) < .0125f) z = -.012f + (q < 1 ? .011f * MathF.Sqrt(1 - q) : 0); z += .004f * Cut(e - .009f, .0025f); }
            float end = MathF.Min(u, 8 - u); if (end < .335f && z <= None) { float d = MathF.Min(MathF.Min(end - .035f, .300f - end), e - .095f); z = -.004f - .034f * Step(0, .010f, d); if (d > .014f) { float gu = (end - .1675f) / .052f, gv = (v - .5f) / .058f; int i = (int)MathF.Round(gu), j = (int)MathF.Round(gv); if (Math.Abs(i) <= 1 && Math.Abs(j) <= 6 && Hash(i + 20, j + (u > 4 ? 90 : 30), 7) < .62f) { float l = V((gu - i) * .052f, (gv - j) * .058f).Length(); z -= .013f * Step(.0165f, .010f, l); } } z += .003f * Cut(d + .012f, .003f); }
            if (z > None) w.Z[y * w.W + x] = z; } });
    }
}

static class Glb
{
    /// <summary>A file with one swatch, so that `mantis prepare` packs the pictures for every graphics card.</summary>
    public static byte[] Swatch(string name, byte[] slope, byte[] data)
    {
        float[] f = [0, 0, 0, .01f, 0, 0, 0, .01f, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1]; var bin = new MemoryStream(); var views = new List<string>(); var shape = new byte[96]; Buffer.BlockCopy(f, 0, shape, 0, 96); foreach (var part in (byte[][])[shape, slope, data]) { while (bin.Length % 4 != 0) bin.WriteByte(0); views.Add($"{{\"buffer\":0,\"byteOffset\":{bin.Length},\"byteLength\":{part.Length}}}"); bin.Write(part); } while (bin.Length % 4 != 0) bin.WriteByte(0);
        string json = $$"""{"asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[0]}],"nodes":[{"name":"{{name}}","mesh":0}],"meshes":[{"name":"{{name}}","primitives":[{"attributes":{"POSITION":0,"NORMAL":1,"TEXCOORD_0":2},"material":0}]}],"materials":[{"name":"{{name}}","normalTexture":{"index":0},"pbrMetallicRoughness":{"metallicRoughnessTexture":{"index":1} } }],"textures":[{"source":0},{"source":1}],"images":[{"bufferView":1,"mimeType":"image/png"},{"bufferView":2,"mimeType":"image/png"}],"buffers":[{"byteLength":{{bin.Length}} }],"bufferViews":[{{string.Join(',', views)}}],"accessors":[{"bufferView":0,"componentType":5126,"count":3,"type":"VEC3","min":[0,0,0],"max":[0.01,0.01,0]},{"bufferView":0,"byteOffset":36,"componentType":5126,"count":3,"type":"VEC3"},{"bufferView":0,"byteOffset":72,"componentType":5126,"count":3,"type":"VEC2"}]}"""; json = json.PadRight((json.Length + 3) / 4 * 4);
        using var file = new MemoryStream(); using (var o = new BinaryWriter(file)) { o.Write(0x46546C67); o.Write(2); o.Write((uint)(12 + 8 + json.Length + 8 + bin.Length)); o.Write(json.Length); o.Write(0x4E4F534A); o.Write(System.Text.Encoding.ASCII.GetBytes(json)); o.Write((uint)bin.Length); o.Write(0x004E4942); o.Write(bin.ToArray()); } return file.ToArray();
    }
}

static class Png
{
    public static byte[] Write(int width, int height, byte[] rgba)
    {
        using var output = new MemoryStream(); output.Write([137, 80, 78, 71, 13, 10, 26, 10]); var head = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(head, width); BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), height); head[8] = 8; head[9] = 6; Chunk("IHDR"u8, head);
        using var packed = new MemoryStream(); using (var z = new ZLibStream(packed, CompressionLevel.Fastest, true)) { var line = new byte[width * 4 + 1]; line[0] = 2; for (int y = 0; y < height; y++) { for (int i = 0; i < width * 4; i++) line[i + 1] = (byte)(rgba[y * width * 4 + i] - (y > 0 ? rgba[(y - 1) * width * 4 + i] : 0)); z.Write(line); } }
        Chunk("IDAT"u8, packed.ToArray()); Chunk("IEND"u8, []); return output.ToArray();
        void Chunk(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data) { Span<byte> word = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(word, data.Length); output.Write(word); output.Write(type); output.Write(data); uint c = ~0u; foreach (byte b in type) c = Crc(c, b); foreach (byte b in data) c = Crc(c, b); BinaryPrimitives.WriteUInt32BigEndian(word, ~c); output.Write(word); }
    }
    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; return c; })];
    private static uint Crc(uint c, byte b) => Table[(c ^ b) & 255] ^ (c >> 8);
}
