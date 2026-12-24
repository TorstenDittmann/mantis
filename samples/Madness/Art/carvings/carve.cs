#!/usr/bin/env dotnet
// Carve the walls of the city. Every relief is a drawing in code, so that hundreds of metres tell something and never repeat.
// Usage: dotnet run -c Release --file samples/Madness/Art/carvings/carve.cs -- [--rows 3,6] [--half] [--look OUT.png]     Without --look it writes sheets.glb. Art/recipes.cs does that when this file has changed.
// A course is three feet high and is one unit here. A sheet holds eight rows of eight units. Height 1 is the wall as it was before the chisel, 0 lies two inches deep.
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using static Draw;

string? look = Value("--look"); bool half = args.Contains("--half"); int[] only = Value("--rows")?.Split(',').Select(int.Parse).ToArray() ?? [.. Enumerable.Range(0, Story.Rows.Length)];
string? Value(string name) => Array.IndexOf(args, name) is >= 0 and var i ? args[i + 1] : null; string here = Path.GetDirectoryName(Here())!;
var slabs = new Slab[only.Length]; Parallel.For(0, only.Length, i => { var slab = new Slab(half ? 256 : 512); Story.Rows[only[i]](slab, new Dice(only[i] * 977 + 5)); slab.Finish(only[i]); slabs[i] = slab; });
if (look != null) { Look(slabs, look); return; }
// Eight rows are a sheet of 4096 x 4096. One picture holds the slope, the other the height, how open it is, and what is left of the paint.
var glb = new Glb(); int sheets = Story.Rows.Length / 8;
for (int k = 0; k < sheets; k++)
{
    var eight = slabs[(k * 8)..(k * 8 + 8)]; int w = eight[0].W, t = eight[0].T; var slope = new byte[w * t * 8 * 4]; var data = new byte[slope.Length]; float deep = .055f * t;
    Parallel.For(0, t * 8, y => { var s = eight[y / t]; int v = y % t; for (int x = 0; x < w; x++) { int o = (y * w + x) * 4; var n = Vector3.Normalize(new Vector3((s.At(x - 1, v) - s.At(x + 1, v)) * deep / 2, (s.At(x, v + 1) - s.At(x, v - 1)) * deep / 2, 1)); slope[o] = (byte)(n.X * 127.5f + 127.5f); slope[o + 1] = (byte)(n.Y * 127.5f + 127.5f); slope[o + 2] = (byte)(n.Z * 127.5f + 127.5f); slope[o + 3] = 255; data[o] = (byte)(s.At(x, v) * 255); data[o + 1] = (byte)(s.Open(x, v) * 255); data[o + 2] = 0; data[o + 3] = 255; } });
    glb.Sheet(Story.Sheets[k], Png.Write(w, t * 8, slope), Png.Write(w, t * 8, data));
}
glb.Save(Path.Combine(here, "sheets.glb")); Console.WriteLine($"{sheets} sheets, {new FileInfo(Path.Combine(here, "sheets.glb")).Length / 1048576} MB");

// Light from the left, low, as a torch held against the wall.
static void Look(Slab[] slabs, string path)
{
    int w = slabs[0].W, t = slabs[0].T, h = t * slabs.Length; var rgba = new byte[w * h * 4]; var light = Vector3.Normalize(new Vector3(-.86f, .30f, .40f));
    for (int n = 0; n < slabs.Length; n++) { var s = slabs[n]; int row = n; Parallel.For(0, t, y => { for (int x = 0; x < w; x++) {
        float deep = .055f * t, z = s.At(x, y) * deep, dx = (s.At(x + 1, y) - s.At(x - 1, y)) * deep / 2, dy = (s.At(x, y + 1) - s.At(x, y - 1)) * deep / 2; var normal = Vector3.Normalize(new Vector3(-dx, dy, 1)); float lit = MathF.Max(0, Vector3.Dot(normal, light)), shade = 1;
        for (int k = 1; k < 40 && shade > 0; k++) { float far = k * .0032f * t, up = z + far * light.Z / .91f; if (up > deep) break; float over = s.At((int)(x + light.X / .91f * far), (int)(y - light.Y / .91f * far)) * deep - up; if (over > 0) shade = MathF.Max(0, shade - over / (far * .10f + .4f)); }
        float v = (.05f + .10f * s.Open(x, y) + 1.15f * lit * shade) * (.62f + .38f * s.Open(x, y)); var tone = new Vector3(.62f, .60f, .54f) * v; int o = ((row * t + y) * w + x) * 4; for (int c = 0; c < 3; c++) rgba[o + c] = (byte)Math.Clamp(MathF.Pow(tone[c], 1 / 2.2f) * 255, 0, 255); rgba[o + 3] = 255; } }); }
    File.WriteAllBytes(path, Png.Write(w, h, rgba)); Console.WriteLine(path);
}
static string Here([CallerFilePath] string path = "") => path;

/// <summary>Chance that a seed repeats.</summary>
sealed class Dice(int seed) { private uint _s = (uint)seed * 2654435761u + 1; public float Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return (_s >> 8) / 16777216f; } public float In(float a, float b) => a + (b - a) * Next(); public int Of(int n) => (int)(Next() * n) % n; public bool Yes(float p) => Next() < p; public float Sign => Next() < .5f ? -1 : 1; }

/// <summary>Where a drawing goes: origin, size, turn, and whether it is mirrored.</summary>
readonly record struct Pen(Vector2 At, float Size = 1, float Turn = 0, bool Flip = false)
{
    public Vector2 Out(Vector2 p) { if (Flip) p.X = -p.X; var (s, c) = MathF.SinCos(Turn); return At + new Vector2(c * p.X - s * p.Y, s * p.X + c * p.Y) * Size; }
    public Vector2 In(Vector2 q) { q = (q - At) / Size; var (s, c) = MathF.SinCos(Turn); var p = new Vector2(c * q.X + s * q.Y, -s * q.X + c * q.Y); if (Flip) p.X = -p.X; return p; }
    public Pen On(float x, float y, float size = 1, float turn = 0, bool flip = false) => new(Out(new(x, y)), Size * size, Turn + (Flip ? -turn : turn), Flip ^ flip);
}

/// <summary>A shape as the distance to its edge, negative inside, with the box that holds it.</summary>
readonly record struct Shape(Func<Vector2, float> Far, Vector2 Low, Vector2 High)
{
    public Shape Or(Shape o) { var (a, b) = (Far, o.Far); return new(p => MathF.Min(a(p), b(p)), Vector2.Min(Low, o.Low), Vector2.Max(High, o.High)); }
    public Shape And(Func<Vector2, float> f) { var a = Far; return this with { Far = p => MathF.Max(a(p), f(p)) }; }
    public Shape Not(Shape o) { var (a, b) = (Far, o.Far); return this with { Far = p => MathF.Max(a(p), -b(p)) }; }
}

static class Draw
{
    public const float Tau = MathF.Tau;
    public static Vector2 V(float x, float y) => new(x, y);
    public static Vector2 Dir(float a) => new(MathF.Cos(a), MathF.Sin(a));
    public static float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public static Shape Disc(float x, float y, float r) => new(p => (p - new Vector2(x, y)).Length() - r, V(x - r, y - r), V(x + r, y + r));
    public static Shape Oval(float x, float y, float rx, float ry) => new(p => { var q = (p - new Vector2(x, y)) / new Vector2(rx, ry); float l = q.Length(); return l < 1e-4f ? -MathF.Min(rx, ry) : (l - 1) * l / (q / new Vector2(rx, ry)).Length(); }, V(x - rx, y - ry), V(x + rx, y + ry));
    public static Shape Box(float x0, float y0, float x1, float y1) => new(p => { float dx = MathF.Max(x0 - p.X, p.X - x1), dy = MathF.Max(y0 - p.Y, p.Y - y1); return MathF.Min(MathF.Max(dx, dy), 0) + new Vector2(MathF.Max(dx, 0), MathF.Max(dy, 0)).Length(); }, V(x0, y0), V(x1, y1));
    public static Shape Poly(params Vector2[] v) => new(p =>
    {
        float d = (p - v[0]).LengthSquared(), s = 1; for (int i = 0, j = v.Length - 1; i < v.Length; j = i++) { var e = v[j] - v[i]; var w = p - v[i]; var b = w - e * Math.Clamp(Vector2.Dot(w, e) / e.LengthSquared(), 0, 1); d = MathF.Min(d, b.LengthSquared()); bool c0 = p.Y >= v[i].Y, c1 = p.Y < v[j].Y, c2 = e.X * w.Y > e.Y * w.X; if (c0 == c1 && c1 == c2) s = -s; }
        return s * MathF.Sqrt(d);
    }, new(v.Min(q => q.X), v.Min(q => q.Y)), new(v.Max(q => q.X), v.Max(q => q.Y)));
    /// <summary>A line that gets thinner from one end to the other.</summary>
    public static Shape Limb(Vector2[] v, float r0, float r1) => new(p =>
    {
        float best = 9; for (int i = 0; i + 1 < v.Length; i++) { var e = v[i + 1] - v[i]; float t = Math.Clamp(Vector2.Dot(p - v[i], e) / MathF.Max(1e-9f, e.LengthSquared()), 0, 1); best = MathF.Min(best, (p - v[i] - e * t).Length() - (r0 + (r1 - r0) * (i + t) / (v.Length - 1))); }
        return best;
    }, new Vector2(v.Min(q => q.X), v.Min(q => q.Y)) - new Vector2(MathF.Max(r0, r1)), new Vector2(v.Max(q => q.X), v.Max(q => q.Y)) + new Vector2(MathF.Max(r0, r1)));
    public static Shape Star(float x, float y, float r, float inner, int points = 5, float turn = MathF.PI / 2) => Poly([.. Enumerable.Range(0, points * 2).Select(i => V(x, y) + Dir(turn + i * MathF.PI / points) * (i % 2 == 0 ? r : r * inner))]);
    /// <summary>A line that curls more and more toward its end.</summary>
    public static Vector2[] Curl(Vector2 from, float angle, float length, float bend, int n = 10, float tight = 1.6f) { var v = new Vector2[n + 1]; v[0] = from; for (int i = 0; i < n; i++) v[i + 1] = v[i] + Dir(angle + bend * MathF.Pow((i + .5f) / n, tight)) * length / n; return v; }
    public static Vector2[] Bow(Vector2 a, Vector2 b, float bend, int n = 8) { var m = (a + b) / 2 + new Vector2(a.Y - b.Y, b.X - a.X) * bend; return [.. Enumerable.Range(0, n + 1).Select(i => { float t = i / (float)n; return a * (1 - t) * (1 - t) + m * 2 * t * (1 - t) + b * t * t; })]; }
    public static float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }
    public static float Noise(float x, float y, int s) { int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (Hash(i, j, s) * (1 - u) + Hash(i + 1, j, s) * u) * (1 - v) + (Hash(i, j + 1, s) * (1 - u) + Hash(i + 1, j + 1, s) * u) * v; }
}

/// <summary>One row of wall under the chisel.</summary>
sealed class Slab
{
    public readonly int W, T; public readonly float[] H; private float[] _open = [];
    public const float Rim = .05f;
    public Slab(int tall) { T = tall; W = tall * 8; H = new float[W * T]; for (int y = 0; y < T; y++) { float v = (y + .5f) / T, d = MathF.Min(v, 1 - v); Array.Fill(H, d < Rim ? 1 : 0, y * W, W); } }
    public float At(int x, int y) => H[Math.Clamp(y, 0, T - 1) * W + Math.Clamp(x, 0, W - 1)];
    public float Open(int x, int y) => _open[y * W + x];
    private void Each(Pen pen, Shape shape, float more, Func<float, float, float> cut, bool overRim)
    {
        Vector2 low = new(99), high = new(-99); foreach (var c in (Vector2[])[shape.Low, shape.High, V(shape.Low.X, shape.High.Y), V(shape.High.X, shape.Low.Y)]) { var o = pen.Out(c); low = Vector2.Min(low, o); high = Vector2.Max(high, o); }
        float edge = overRim ? 0 : Rim; int x0 = Math.Max(0, (int)((low.X - more) * T)), x1 = Math.Min(W - 1, (int)((high.X + more) * T) + 1), y0 = Math.Max((int)(edge * T), (int)((1 - high.Y - more) * T)), y1 = Math.Min(T - 1 - (int)(edge * T), (int)((1 - low.Y + more) * T) + 1);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { var p = pen.In(new((x + .5f) / T, 1 - (y + .5f) / T)); float d = shape.Far(p) * pen.Size; if (d < more) H[y * W + x] = Math.Clamp(cut(H[y * W + x], d), 0, 1); }
    }
    /// <summary>Leave a figure standing. Its edge is cut straight down and its top swells.</summary>
    /// <param name="gap">How wide the cut is that parts it from what lies behind it.</param>
    public Slab Raise(Pen pen, Shape shape, float top = .8f, float round = .04f, float gap = .010f, float edge = .55f, bool over = false)
    {
        float px = .7f / T; Each(pen, shape, gap + px, (h, d) => { float t = Math.Clamp(-d / round, 0, 1), body = top * (edge + (1 - edge) * MathF.Sqrt(1 - (1 - t) * (1 - t))), inside = Math.Clamp(.5f - d / px / 2, 0, 1), away = Math.Clamp((gap - d) / px, 0, 1) * (1 - inside); return h * (1 - away) * (1 - inside) + MathF.Min(h, .06f) * away + body * inside; }, over); return this;
    }
    /// <summary>Cut a line along the edge of a shape, or along a limb of no thickness.</summary>
    public Slab Line(Pen pen, Shape shape, float wide = .006f, float deep = .22f, bool over = false) { Each(pen, shape, wide, (h, d) => { float t = MathF.Abs(d) / wide; return t < 1 ? h - MathF.Min(h, deep) * (1 - t * t) : h; }, over); return this; }
    /// <summary>Cut a hollow with a flat floor.</summary>
    public Slab Sink(Pen pen, Shape shape, float deep = .4f, float slope = .004f, bool over = false) { Each(pen, shape, 0, (h, d) => h - MathF.Min(h, deep) * Math.Clamp(-d / slope, 0, 1), over); return this; }
    public Slab Lift(Pen pen, Shape shape, float up = .2f, float slope = .01f) { Each(pen, shape, 0, (h, d) => h + up * Step(0, 1, -d / slope), false); return this; }

    /// <summary>Half a million years: chipped edges, soft corners, a few losses. And how open each point is to the room.</summary>
    public void Finish(int seed)
    {
        var old = (float[])H.Clone(); Parallel.For(0, T, y => { for (int x = 0; x < W; x++) { float u = x / (float)T, v = y / (float)T, c = 0, n = 0, m = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { float q = old[Math.Clamp(y + j, 0, T - 1) * W + Math.Clamp(x + i, 0, W - 1)]; c += q; n++; m = MathF.Max(m, q); }
            float soft = c / n, chip = Noise(u * 34, v * 34, seed) * .6f + Noise(u * 90, v * 90, seed + 1) * .4f, edge = MathF.Abs(old[y * W + x] - soft); float h = old[y * W + x] * .35f + soft * .65f; h -= Step(.62f, .82f, chip) * Step(.03f, .14f, edge) * .25f; h += (Noise(u * 11, v * 11, seed + 2) - .5f) * .022f; H[y * W + x] = Math.Clamp(h, 0, 1); } });
        // Two blurs of the height: whatever lies below its surroundings sees less of the room.
        var near = Blur(H, T / 64); var far = Blur(H, T / 20); _open = new float[H.Length]; for (int i = 0; i < H.Length; i++) _open[i] = Math.Clamp(1 - 1.5f * MathF.Max(0, near[i] - H[i]) - .8f * MathF.Max(0, far[i] - H[i]), .12f, 1);
    }
    private float[] Blur(float[] from, int r)
    {
        var a = from; for (int pass = 0; pass < 2; pass++) { var b = new float[a.Length]; var s = a; Parallel.For(0, T, y => { float sum = 0; for (int x = -r; x <= r; x++) sum += s[y * W + Math.Clamp(x, 0, W - 1)]; for (int x = 0; x < W; x++) { b[y * W + x] = sum / (2 * r + 1); sum += s[y * W + Math.Min(W - 1, x + r + 1)] - s[y * W + Math.Max(0, x - r)]; } });
            var c = new float[a.Length]; Parallel.For(0, W, x => { float sum = 0; for (int y = -r; y <= r; y++) sum += b[Math.Clamp(y, 0, T - 1) * W + x]; for (int y = 0; y < T; y++) { c[y * W + x] = sum / (2 * r + 1); sum += b[Math.Min(T - 1, y + r + 1) * W + x] - b[Math.Max(0, y - r) * W + x]; } }); a = c; } return a;
    }
}

/// <summary>What they knew how to draw.</summary>
static class Stamp
{
    /// <summary>How an Old One holds itself. A hand is a point in its own measure, in which it is one unit tall.</summary>
    public sealed record Pose { public (float X, float Y)[] Hands = [(-.42f, .62f), (.42f, .62f), (-.36f, .34f), (.36f, .34f)]; public float Wings = 0, Lean = 0; public bool Head = true, Feet = true, Cut = true, Swims = false, Wrapped = false; public int Points = 5; }
    private static readonly Pose Calm = new();

    /// <summary>An Old One from the side, with its head from above and one half cut open: three views in one, as their eyes were used to.</summary>
    public static void Elder(Slab s, Pen pen, Pose? pose = null, Dice? dice = null)
    {
        pose ??= Calm; pen = pen.On(0, 0, 1, pose.Lean);
        // Wings: fans with ribs, and a scalloped edge.
        if (pose.Wings > .05f) foreach (int side in (int[])[-1, 1])
        {
            var root = V(side * .09f, .60f); int ribs = 7; float a0 = MathF.PI / 2 - side * .15f, a1 = MathF.PI / 2 - side * (.35f + 1.75f * pose.Wings), long_ = .34f + .36f * pose.Wings; var edge = new List<Vector2> { root };
            for (int i = 0; i <= ribs * 4; i++) { float t = i / (ribs * 4f), dip = .93f + .07f * MathF.Abs(MathF.Cos(t * ribs * MathF.PI)); edge.Add(root + Dir(a0 + (a1 - a0) * t) * long_ * dip * (.86f + .14f * MathF.Sin(t * MathF.PI))); }
            s.Raise(pen, Poly([.. edge]), .42f, .02f, .010f, .8f); for (int i = 0; i <= ribs; i++) s.Raise(pen, Limb([root, root + Dir(a0 + (a1 - a0) * i / ribs) * long_ * .97f * (.86f + .14f * MathF.Sin(i / (float)ribs * MathF.PI))], .009f, .005f), .62f, .008f, 0, .7f);
            for (int i = 0; i < 3; i++) { float r = long_ * (.42f + i * .17f); s.Line(pen, Limb([.. Enumerable.Range(0, 15).Select(k => root + Dir(a0 + (a1 - a0) * k / 14f) * r)], 0, 0), .0035f, .10f); }
        }
        // The feet of the base: five blades, or a tail of them when it swims.
        for (int i = 0; i < 5; i++) { float t = (i - 2) / 2f, a = -MathF.PI / 2 + (pose.Swims ? t * .28f : t * 1.12f), l = pose.Swims ? .34f : .21f; if (!pose.Feet) break; s.Raise(pen, Limb(Curl(V(t * .055f, .175f), a, l, pose.Swims ? t * .5f : t * .55f, 6), .030f, .012f), .55f + .05f * (2 - MathF.Abs(i - 2)), .02f, .006f); if (!pose.Swims) s.Raise(pen, Poly(V(t * .20f - .035f, .0f), V(t * .20f + .035f, .0f), V(t * .15f, .06f)), .6f, .015f, 0); }
        // Arms behind the body come first.
        for (int i = pose.Hands.Length - 1; i >= 0; i--) Arm(s, pen, V(pose.Hands[i].X < 0 ? -.085f : .085f, .50f - (i / 2) * .035f), V(pose.Hands[i].X, pose.Hands[i].Y), dice);
        // The barrel with its ridges.
        float Wide(float y) { float t = (y - .16f) / .54f; return .062f + .083f * MathF.Sin(MathF.PI * Math.Clamp(t * .94f + .03f, 0, 1)); }
        var body = new List<Vector2>(); for (int i = 0; i <= 12; i++) { float y = .16f + .54f * i / 12; body.Add(V(Wide(y), y)); } for (int i = 12; i >= 0; i--) { float y = .16f + .54f * i / 12; body.Add(V(-Wide(y), y)); }
        s.Raise(pen, Poly([.. body]), .92f, .06f, .010f, .5f);
        foreach (float f in pose.Wrapped ? (float[])[] : pose.Cut ? [-.72f, -.30f] : [-.72f, -.30f, .30f, .72f]) s.Line(pen, Limb([.. Enumerable.Range(0, 11).Select(i => { float y = .175f + .51f * i / 10; return V(Wide(y) * f, y); })], 0, 0), .008f, .30f);
        if (pose.Wrapped) for (int i = 0; i < 9; i++) { float y = .19f + i * .056f; s.Line(pen, Limb(Bow(V(-.15f, y), V(.15f, y + .02f), i % 2 == 0 ? .1f : -.06f), 0, 0), .006f, .3f); }
        else if (pose.Cut)
        {
            // The right half is open: a wall, five chambers, and the cord with its knots.
            s.Sink(pen, new Shape(p => MathF.Max(.012f - p.X, p.X - Wide(p.Y) + .020f), V(0, .19f), V(.15f, .67f)).And(p => MathF.Max(.19f - p.Y, p.Y - .67f)), .42f);
            for (int i = 0; i < 5; i++) { float y = .235f + i * .098f, w = Wide(y) - .040f; s.Raise(pen, Oval(.020f + w * .55f, y, w * .42f, .036f), .74f, .02f, 0, .6f); s.Line(pen, Disc(.020f + w * .55f, y, w * .16f), .005f, .25f); }
            s.Raise(pen, Limb([V(.016f, .19f), V(.016f, .67f)], .007f, .007f), .8f, .007f, 0); for (int i = 0; i < 6; i++) s.Raise(pen, Disc(.016f, .21f + i * .088f, .012f), .9f, .012f, 0);
        }
        // Neck with gills, and the star of the head as from above, an eye at each point.
        if (!pose.Head) { s.Raise(pen, Poly(V(-.05f, .69f), V(.05f, .69f), V(.035f, .735f), V(.012f, .72f), V(-.01f, .745f), V(-.035f, .725f)), .75f, .01f, .004f); return; }
        s.Raise(pen, Poly(V(-.055f, .69f), V(.055f, .69f), V(.075f, .755f), V(-.075f, .755f)), .7f, .02f, .006f); for (int i = -2; i <= 2; i++) s.Line(pen, Limb([V(i * .018f, .695f), V(i * .026f, .75f)], 0, 0), .005f, .25f);
        var middle = V(0, .85f); int n = pose.Points; for (int i = 0; i < n; i++) { float a = MathF.PI / 2 + (i + .5f) * Tau / n; for (int k = -1; k <= 1; k++) s.Raise(pen, Limb([middle + Dir(a + k * .16f) * .05f, middle + Dir(a + k * .2f) * .115f], .007f, .003f), .5f, .006f, 0); }
        s.Raise(pen, Star(middle.X, middle.Y, .150f, .46f, n), .95f, .035f, .008f, .5f); for (int i = 0; i < n; i++) { float a = MathF.PI / 2 + i * Tau / n; var tip = middle + Dir(a) * .128f; s.Line(pen, Limb([middle + Dir(a) * .03f, middle + Dir(a) * .10f], 0, 0), .005f, .2f); s.Raise(pen, Disc(tip.X, tip.Y, .027f), 1, .02f, .004f); s.Sink(pen, Disc(tip.X, tip.Y, .012f), .5f); }
        s.Sink(pen, Star(middle.X, middle.Y, .030f, .5f, n, -MathF.PI / 2), .35f);
    }
    /// <summary>One arm that branches, and branches again: a stalk, five stems, and fingers.</summary>
    private static void Arm(Slab s, Pen pen, Vector2 from, Vector2 to, Dice? dice)
    {
        float side = to.X < from.X ? -1 : 1, a = MathF.Atan2(to.Y - from.Y, to.X - from.X), l = (to - from).Length(); var bow = Bow(from, to, -.16f * side); s.Raise(pen, Limb(bow, .024f, .013f), .72f, .02f, .006f);
        for (int i = 0; i < 5; i++) { float t = (i - 2) / 2f; var stem = Curl(to, a + t * .75f, .085f, t * .7f, 5); s.Raise(pen, Limb(stem, .0095f, .006f), .68f, .009f, .003f); for (int k = -1; k <= 1; k += 2) s.Raise(pen, Limb(Curl(stem[^1], a + t * 1.1f + k * .28f, .042f, k * 1.2f, 4), .005f, .0025f), .6f, .005f, 0); }
    }

    /// <summary>A heap of bubbles that wants to be something.</summary>
    /// <param name="arms">Where it puts out a limb, from its middle.</param>
    public static void Shoggoth(Slab s, Pen pen, float wide, float tall, Dice dice, params (Vector2 To, float Thick)[] arms)
    {
        foreach (var (to, thick) in arms) { var bow = Bow(V(0, tall * .4f), to, dice.In(-.25f, .25f), 10); s.Raise(pen, Limb(bow, thick * 1.5f, thick), .66f, thick, .008f); for (int i = 2; i < 10; i++) s.Raise(pen, Disc(bow[i].X + dice.In(-.4f, .4f) * thick, bow[i].Y + dice.In(-.4f, .4f) * thick, thick * dice.In(.35f, .75f)), .8f, thick * .5f, .002f); }
        var bubbles = new List<(float X, float Y, float R)>(); for (int i = 0; i < 90; i++) { float a = dice.In(0, MathF.PI), r = MathF.Sqrt(dice.Next()); float x = MathF.Cos(a) * r * wide, y = MathF.Sin(a) * r * tall, size = dice.In(.10f, .30f) * MathF.Min(wide, tall) * (1.15f - r * .5f); bubbles.Add((x, MathF.Max(size * .8f, y), size)); }
        var hull = bubbles.Select(b => Disc(b.X, b.Y, b.R * 1.05f)).Aggregate((a, b) => a.Or(b)); s.Raise(pen, hull, .5f, .03f, .014f);
        foreach (var (x, y, r) in bubbles.OrderByDescending(b => b.R)) { s.Raise(pen, Disc(x, y, r), .62f + .3f * dice.Next(), r * .9f, .004f, .45f); if (r * pen.Size > .022f && dice.Yes(.42f)) { s.Line(pen, Oval(x, y, r * .62f, r * .42f), .005f, .3f); s.Raise(pen, Disc(x, y, r * .26f), 1, r * .2f, 0); s.Sink(pen, Disc(x, y, r * .11f), .6f); } }
    }

    /// <summary>A tower of the city, one of six kinds. Some are cut open and show their ramps.</summary>
    public static void Tower(Slab s, float x, float foot, float wide, float tall, int kind, Dice dice, float top = .75f)
    {
        var pen = new Pen(V(x, foot)); float w = wide / 2;
        void Slots(float y0, float y1, float width) { for (float y = y0 + .02f; y < y1 - .025f; y += .042f) for (float q = -width + .018f; q < width - .012f; q += .030f) if (dice.Yes(.8f)) s.Sink(pen, Oval(q, y, .0055f, .011f), .45f); }
        void Needle(float y, float l) { s.Raise(pen, Limb([V(0, y - .01f), V(0, y + l)], .010f, .0015f), top, .006f, .004f); s.Raise(pen, Disc(0, y + l * .35f, .012f), top + .1f, .010f, 0); }
        switch (kind)
        {
            // A cone with courses and a needle.
            case 0: s.Raise(pen, Poly(V(-w, 0), V(w, 0), V(w * .16f, tall), V(-w * .16f, tall)), top, .05f); for (float t = .12f; t < 1; t += .11f) { float r = w * (1 - .84f * t); s.Line(pen, Limb(Bow(V(-r, tall * t), V(r, tall * t), -.06f), 0, 0), .0045f, .2f); } Slots(.02f, tall * .45f, w * .5f); Needle(tall, tall * .5f); break;
            // A shaft with thin scalloped discs on top.
            case 1: s.Raise(pen, Box(-w * .55f, 0, w * .55f, tall), top - .1f, .05f); Slots(.02f, tall * .9f, w * .45f); for (int i = 0; i < 5; i++) { float y = tall * (.80f + i * .075f), r = w * (1.15f - i * .17f); s.Raise(pen, Oval(0, y, r, .012f), top + .1f, .012f, .005f); for (float q = -r + .012f; q < r - .008f; q += .020f) s.Raise(pen, Disc(q, y - .008f, .008f), top, .008f, 0); } Needle(tall * 1.12f, tall * .22f); break;
            // Cubes on cubes, as they cling to the mountains.
            case 2: { float y = 0, r = w; int n = 3 + dice.Of(2); for (int i = 0; i < n; i++) { float h = tall / n * dice.In(.9f, 1.1f), off = dice.In(-.12f, .12f) * w; s.Raise(new(V(x + off, foot + y)), Box(-r, 0, r, h - .004f), top - i * .03f + .05f, .012f, .006f, .8f); s.Line(new(V(x + off, foot + y)), Box(-r + .012f, .012f, r - .012f, h - .016f), .004f, .2f); if (i % 2 == 0) s.Sink(new(V(x + off, foot + y)), Star(0, h / 2, MathF.Min(h, r) * .30f, .45f), .35f); y += h; r *= .78f; } break; }
            // A pyramid of steps with a finial.
            case 3: for (int i = 0; i < 7; i++) { float r = w * (1 - i * .135f); s.Raise(pen, Box(-r, tall * i / 7f, r, tall * (i + 1) / 7f), top - .05f * (i % 2), .008f, 0, .85f); for (float q = -r + .02f; q < r - .015f; q += .032f) s.Line(pen, Limb([V(q, tall * i / 7f + .008f), V(q, tall * (i + 1) / 7f - .008f)], 0, 0), .003f, .15f); } Needle(tall, tall * .4f); break;
            // Cut open: floors, a ramp that winds up, and a star where the plan is drawn.
            case 4: s.Raise(pen, Poly(V(-w, 0), V(w, 0), V(w * .8f, tall), V(-w * .8f, tall)), top, .012f, .010f, .9f); s.Sink(pen, Poly(V(-w * .86f, .015f), V(w * .86f, .015f), V(w * .68f, tall - .015f), V(-w * .68f, tall - .015f)), .5f); { int n = Math.Max(2, (int)(tall / .11f)); for (int i = 0; i < n; i++) { float y0 = .015f + (tall - .03f) * i / n, y1 = .015f + (tall - .03f) * (i + 1) / n, r = w * .8f; s.Raise(pen, Limb([V(i % 2 == 0 ? -r : r, y0), V(i % 2 == 0 ? r : -r, y1)], .006f, .006f), top, .005f, 0); s.Raise(pen, Limb([V(-r * .95f, y1), V(r * .95f, y1)], .004f, .004f), top - .1f, .004f, 0); } } s.Raise(pen, Star(0, tall + w * .55f, w * .62f, .45f), top + .1f, .02f, .006f); s.Line(pen, Star(0, tall + w * .55f, w * .34f, .45f), .004f, .25f); break;
            // A bundle of tubes.
            default: for (int i = 0; i < 5; i++) { float q = (i - 2) * w * .40f, h = tall * (1 - .17f * MathF.Abs(i - 2)) * dice.In(.92f, 1.05f); s.Raise(pen, Box(q - w * .20f, 0, q + w * .20f, h), top, w * .2f, .003f); s.Raise(pen, Oval(q, h, w * .24f, .010f), top + .12f, .01f, .003f); s.Sink(pen, Oval(q, h, w * .13f, .005f), .4f); for (float y = .04f; y < h - .03f; y += .06f) s.Line(pen, Limb([V(q - w * .18f, y), V(q + w * .18f, y)], 0, 0), .003f, .16f); } break;
        }
    }
    public static void City(Slab s, float x0, float x1, float foot, float low, float high, Dice dice, float top = .75f)
    {
        // Far towers first, then the near ones, then bridges between them.
        for (int layer = 0; layer < 2; layer++) for (float x = x0 + (layer == 0 ? .05f : 0); x < x1 - .05f;) { float w = dice.In(.11f, .23f); float hump = MathF.Sin(MathF.PI * (x + w / 2 - x0) / (x1 - x0)); Tower(s, x + w / 2, foot, w, (low + (high - low) * hump) * dice.In(.62f, 1) * (layer == 0 ? 1.15f : .8f), dice.Of(6), dice, layer == 0 ? top - .25f : top); x += w * (layer == 0 ? 1.25f : 1.12f); }
        for (float x = x0 + .1f; x < x1 - .3f; x += dice.In(.3f, .6f)) Bridge(s, x, x + dice.In(.14f, .22f), foot + dice.In(.06f, low * .7f));
    }
    public static void Bridge(Slab s, float x0, float x1, float y) { var pen = new Pen(V(0, 0)); s.Raise(pen, Limb(Bow(V(x0, y), V(x1, y), .12f), .011f, .011f), .85f, .008f, .006f); for (float x = x0 + .02f; x < x1 - .01f; x += .022f) s.Line(pen, Limb([V(x, y - .02f), V(x, y + .03f)], 0, 0), .003f, .15f); }

    /// <summary>The sea as they drew it: rows of curling lines.</summary>
    public static void Waves(Slab s, float x0, float x1, float y, int rows = 2, float top = .5f)
    {
        for (int r = 0; r < rows; r++) { float yy = y - r * .035f; for (float x = x0 + (r % 2) * .04f; x < x1; x += .08f) { s.Raise(new(V(x, yy)), Limb([.. Enumerable.Range(0, 9).Select(i => { float t = i / 8f; return V(.085f * t, .018f * MathF.Sin(t * MathF.PI)); })], .005f, .005f), top, .005f, .003f); s.Raise(new(V(x + .042f, yy + .016f)), Limb(Curl(default, .3f, .045f, 4.2f, 8, 1), .005f, .003f), top + .1f, .005f, 0); } }
    }
    public static void Ground(Slab s, float x0, float x1, float y, Dice dice) { var v = new List<Vector2> { V(x0, 0) }; for (float x = x0; x < x1; x += .06f) v.Add(V(x, y + dice.In(-.008f, .008f))); v.Add(V(x1, y)); v.Add(V(x1, 0)); s.Raise(new(default), Poly([.. v]), .62f, .02f, .004f, .7f); for (int i = 0; i < (x1 - x0) * 26; i++) s.Sink(new(default), Disc(dice.In(x0 + .01f, x1 - .01f), dice.In(Slab.Rim + .008f, y - .012f), .0045f), .25f); }
    /// <summary>A star of the sky, with the number of dots that names it.</summary>
    public static void Sun(Slab s, float x, float y, float r, int rays, int dots) { var pen = new Pen(V(x, y)); for (int i = 0; i < rays; i++) s.Raise(pen, Limb([Dir(i * Tau / rays) * r * 1.15f, Dir(i * Tau / rays) * r * (i % 2 == 0 ? 2 : 1.6f)], r * .10f, r * .02f), .55f, r * .08f, 0); s.Raise(pen, Disc(0, 0, r), .9f, r * .7f, .004f); for (int i = 0; i < dots; i++) { var d = Dir(MathF.PI / 2 + i * Tau / dots) * r * .55f; s.Sink(pen, Disc(d.X, d.Y, r * .13f), .5f); } }
    public static void Orbit(Slab s, float x, float y, float r, int balls, Dice dice, float flat = 1) { var pen = new Pen(V(x, y)); s.Raise(pen, Limb([.. Enumerable.Range(0, 49).Select(i => { var d = Dir(i * Tau / 48) * r; return V(d.X, d.Y * flat); })], .0035f, .0035f), .45f, .004f, 0); for (int i = 0; i < balls; i++) { var d = Dir(dice.In(0, Tau)) * r; s.Raise(pen, Disc(d.X, d.Y * flat, dice.In(.012f, .026f)), .85f, .02f, .006f); } }
    /// <summary>A plant like a feather, for the bottom of the sea and for the forests of the first land.</summary>
    public static void Frond(Slab s, float x, float y, float tall, float lean, Dice dice, float top = .55f) { var stem = Curl(V(x, y), MathF.PI / 2 - lean * .3f, tall, -lean, 12); var pen = new Pen(default); s.Raise(pen, Limb(stem, .008f, .003f), top + .1f, .006f, .004f); for (int i = 2; i < 12; i++) { var d = Vector2.Normalize(stem[i] - stem[i - 1]); float a = MathF.Atan2(d.Y, d.X), l = tall * .24f * MathF.Sin((i + 1) / 13f * MathF.PI); foreach (int k in (int[])[-1, 1]) s.Raise(pen, Limb(Curl(stem[i], a + k * 1.0f, l, -k * .7f, 5), .006f, .002f), top, .005f, .002f); } }
    public static void Cycad(Slab s, float x, float y, float tall, Dice dice) { var pen = new Pen(V(x, y)); s.Raise(pen, Limb([V(0, 0), V(dice.In(-.02f, .02f), tall)], .022f, .014f), .7f, .02f, .006f); for (float q = .015f; q < tall; q += .018f) s.Line(pen, Limb([V(-.02f, q), V(0, q - .008f), V(.02f, q)], 0, 0), .0035f, .25f); for (int i = 0; i < 9; i++) { float t = (i - 4) / 4f; var leaf = Curl(V(0, tall), MathF.PI / 2 - t * 1.15f, tall * .62f, -t * 1.5f, 9); s.Raise(pen, Limb(leaf, .006f, .002f), .65f, .005f, .003f); for (int k = 1; k < 9; k++) { var d = Vector2.Normalize(leaf[k] - leaf[k - 1]); float a = MathF.Atan2(d.Y, d.X); foreach (int z in (int[])[-1, 1]) s.Raise(pen, Limb([leaf[k], leaf[k] + Dir(a + z * .8f) * tall * .085f], .0038f, .0015f), .55f, .004f, 0); } } }
}

static class Story
{
    private static readonly Pen Page = new(default);
    public static readonly string[] Sheets = ["story", "ornament"];
    public static readonly Action<Slab, Dice>[] Rows = [Stars, Rising, Stars, Rising, Stars, Rising, Stars, Rising, .. Ornament.Rows];

    /// <summary>A pillar with their sign, where one chapter ends and the next begins.</summary>
    static void Post(Slab s, float x) { s.Raise(Page, Box(x - .045f, 0, x + .045f, 1), 1, .004f, .006f, .95f); for (int i = 0; i < 5; i++) s.Sink(Page, Star(x, .14f + i * .18f, .030f, .42f), .45f); for (int i = 0; i < 4; i++) for (int k = -1; k <= 1; k++) s.Sink(Page, Disc(x + k * .018f, .23f + i * .18f, .006f), .4f); }

    // They come from the stars.
    static void Stars(Slab s, Dice d)
    {
        Post(s, .045f); Stamp.Sun(s, .62f, .52f, .10f, 20, 5); for (int i = 1; i <= 4; i++) Stamp.Orbit(s, .62f, .52f, .16f + i * .062f, 1 + d.Of(2), d);
        for (int i = 0; i < 9; i++) Stamp.Sun(s, d.In(1.1f, 7.6f), d.In(.12f, .90f), d.In(.012f, .026f), 10, 0);
        // The swarm, small and far, then large and near.
        for (int i = 0; i < 8; i++) { float t = i / 7f; Stamp.Elder(s, new(V(1.2f + t * 3.5f + d.In(-.05f, .05f), .28f + .40f * MathF.Abs(MathF.Sin(i * 2.1f)) - t * .12f), .20f + .30f * t, -1.15f + d.In(-.12f, .12f)), new() { Wings = 1, Swims = true, Cut = i % 2 == 0, Hands = [(-.3f, .85f), (.3f, .85f), (-.36f, .60f), (.36f, .60f)] }, d); }
        // The young earth, all water, and the moon that was torn from it.
        var earth = new Pen(V(6.55f, .47f)); s.Raise(earth, Disc(0, 0, .36f), .55f, .22f, .012f); for (int i = -4; i <= 4; i++) for (float x = -.30f; x < .28f; x += .07f) if (x * x + i * i * .0052f < .085f) s.Raise(earth, Limb(Curl(V(x, i * .070f), .3f, .055f, 3.6f, 7, 1), .0055f, .003f), .78f, .005f, 0);
        s.Raise(earth, Disc(.62f, .24f, .095f), .8f, .06f, .010f); foreach (var (x, y, r) in ((float, float, float)[])[(.60f, .27f, .022f), (.65f, .22f, .030f), (.59f, .20f, .014f)]) s.Line(earth, Disc(x, y, r), .007f, .25f); for (int i = 0; i < 7; i++) s.Raise(earth, Limb(Bow(Dir(.05f + i * .09f) * .39f, V(.62f, .24f) + Dir(MathF.PI + .7f - i * .2f) * .12f, .05f), .006f, .003f), .5f, .005f, 0);
        Stamp.Elder(s, new(V(5.35f, .30f), .52f, -1.35f), new() { Wings = 1, Swims = true, Hands = [(-.3f, .9f), (.3f, .9f), (-.4f, .62f), (.4f, .62f)] }, d);
    }

    // Their tools learn to think.
    static void Rising(Slab s, Dice d)
    {
        Post(s, .045f); Stamp.Ground(s, .1f, 7.95f, .12f, d);
        // It lifts for them.
        Stamp.Elder(s, new(V(.42f, .12f), .62f), new() { Hands = [(-.36f, .55f), (.48f, .72f), (-.30f, .32f), (.42f, .48f)] }, d); s.Raise(new(V(1.36f, .70f)), Box(-.24f, 0, .24f, .16f), .85f, .010f, .008f, .85f); s.Line(new(V(1.36f, .70f)), Box(-.22f, .02f, .22f, .14f), .005f, .25f); s.Sink(new(V(1.36f, .78f)), Star(0, 0, .05f, .45f), .4f); Stamp.Shoggoth(s, new(V(1.36f, .12f)), .30f, .36f, d, (V(-.16f, .57f), .032f), (V(.16f, .57f), .032f), (V(0, .57f), .026f));
        // It looks back, with a star that is not quite a star.
        Stamp.Shoggoth(s, new(V(2.42f, .12f)), .32f, .44f, d, (V(-.30f, .62f), .024f), (V(.05f, .72f), .026f), (V(.34f, .56f), .024f)); s.Raise(new(V(2.47f, .86f)), Star(0, 0, .10f, .46f, 6), .9f, .03f, .008f); Stamp.Elder(s, new(V(3.12f, .12f), .62f, .16f), new() { Hands = [(-.50f, .80f), (.36f, .82f), (-.46f, .50f), (.34f, .52f)] }, d);
        // The passage, and what fills it.
        for (int i = 0; i < 2; i++) { s.Raise(Page, Box(3.62f, i == 0 ? .12f : .80f, 5.55f, i == 0 ? .17f : .95f), .95f, .01f, 0, .9f); } for (float x = 3.68f; x < 5.5f; x += .115f) s.Line(Page, Limb([V(x, .81f), V(x, .94f)], 0, 0), .005f, .25f);
        Stamp.Shoggoth(s, new(V(4.92f, .17f)), .52f, .58f, d, (V(-.72f, .16f), .032f), (V(-.62f, .46f), .024f)); Stamp.Elder(s, new(V(3.86f, .17f), .56f), new() { Head = false, Hands = [(-.34f, .30f), (.30f, .28f), (-.24f, .18f), (.24f, .16f)] }, d);
        // The weapon that takes things apart.
        for (int i = 0; i < 3; i++) Stamp.Elder(s, new(V(6.02f + i * .42f, .12f), .60f, 0, true), new() { Wings = i == 1 ? .5f : 0, Cut = i != 1, Hands = [(-.30f, .58f), (.46f, .66f), (-.30f, .32f), (.42f, .50f)] }, d);
        for (int i = 0; i < 5; i++) s.Raise(Page, Limb([.. Enumerable.Range(0, 13).Select(k => V(5.74f - k * .012f, .54f + (i - 2) * (.008f + k * .010f) + .008f * MathF.Sin(k * 2.2f)))], .004f, .006f), .8f, .005f, .003f);
        Stamp.City(s, 7.12f, 7.92f, .12f, .25f, .46f, d);
    }
}

/// <summary>What lies between the pictures: lines cut one to two inches deep, all of them made from the number five. And their writing, which is dots.</summary>
static class Ornament
{
    public static readonly Action<Slab, Dice>[] Rows = [Five, Lattice, Petals, Coils, Five, Straps, Words, Words];
    private static readonly Pen Page = new(default);
    private static void Fill(Slab s) => s.Raise(Page, Box(0, 0, 8, 1), 1, .004f, 0, 1, true);
    private static void Borders(Slab s) { foreach (float y in (float[])[.045f, .075f, .925f, .955f]) s.Line(Page, Limb([V(-.1f, y), V(8.1f, y)], 0, 0), .009f, .6f, true); for (float x = .025f; x < 8; x += .05f) foreach (float y in (float[])[.06f, .94f]) s.Sink(Page, Disc(x, y, .006f), .4f, .003f, true); }
    /// <summary>Cut along the lines where a wave over the wall has given heights.</summary>
    private static void Contours(Slab s, Func<float, float, float> wave, float lines, float wide, float deep, float low = .095f, float high = .905f) => Parallel.For(0, s.T, y =>
    {
        float v = 1 - (y + .5f) / s.T; if (v < low || v > high) return; float e = .5f / s.T; for (int x = 0; x < s.W; x++) { float u = (x + .5f) / s.T, f = wave(u, v) * lines, gx = (wave(u + e, v) * lines - f) / e, gy = (wave(u, v + e) * lines - f) / e, g = MathF.Sqrt(gx * gx + gy * gy) + .5f, d = MathF.Abs(f - MathF.Round(f)) / g; if (d < wide) { float t = d / wide; s.H[y * s.W + x] -= deep * MathF.Sqrt(1 - t * t); } }
    });
    // Five waves that cross at equal angles. The pattern has an order, and it never comes back.
    private static void Five(Slab s, Dice d) { Fill(s); float p = d.In(0, 40), q = d.In(0, 40); float k = d.In(20, 26); Contours(s, (x, y) => { float f = 0; for (int i = 0; i < 5; i++) { var n = Dir(i * Tau / 5); f += MathF.Cos(k * (n.X * (x + p) + n.Y * (y + q))); } return f * .5f; }, 1.0f, .0085f, .85f); Borders(s); }
    // Five families of straight lines, as if the stone had grown that way.
    private static void Lattice(Slab s, Dice d) { Fill(s); float p = d.In(0, 30); for (int i = 0; i < 5; i++) { var n = Dir(i * Tau / 5 + .157f); float shift = d.Next(); Contours(s, (x, y) => (n.X * (x + p) + n.Y * y) * 4.3f + shift, 1, .0065f, .7f); } Contours(s, (x, y) => { float f = 0; for (int i = 0; i < 5; i++) { var n = Dir(i * Tau / 5 + .157f); f += MathF.Cos(Tau * 2.15f * (n.X * (x + p) + n.Y * y)); } return f * .25f; }, 1, .005f, .45f); Borders(s); }
    // Rosettes that roll into each other.
    private static void Petals(Slab s, Dice d)
    {
        Fill(s); for (int k = 0; k < 10; k++) { var c = V(.4f + k * .8f, .5f); for (int ring = 0; ring < 5; ring++) { float r = .37f - ring * .062f, a = ring * .21f + k * .628f, b = ring % 2 == 0 ? .16f : -.22f; s.Line(new(c), Limb([.. Enumerable.Range(0, 91).Select(i => { float t = i * Tau / 90; return Dir(t + a) * r * (1 + b * MathF.Cos(5 * t)) * .92f; })], 0, 0), .009f, .85f, true); } s.Sink(new(c), Star(0, 0, .05f, .42f), .8f, .02f, true);
            foreach (float y in (float[])[-.33f, .33f]) for (int ring = 0; ring < 3; ring++) s.Line(new(c + V(.4f, y)), Star(0, 0, .075f - ring * .022f, .5f, 5, y > 0 ? -MathF.PI / 2 : MathF.PI / 2), .006f, .7f, true); } Borders(s);
    }
    // Five arms that wind out of a star, and meet the arms of the next one, which winds the other way.
    private static void Coils(Slab s, Dice d)
    {
        Fill(s); float turn = d.Next(); Contours(s, (x, y) => { int k = (int)MathF.Floor(x); float px = x - k - .5f, py = y - .5f, r = MathF.Sqrt(px * px + py * py) + 1e-4f; float a = MathF.Atan2(py, px * (k % 2 == 0 ? 1 : -1)); return 5 * a / Tau + 1.9f * MathF.Log(r) + turn; }, 1, .0095f, .85f);
        for (int k = 0; k < 8; k++) { var pen = new Pen(V(k + .5f, .5f)); s.Raise(pen, Disc(0, 0, .085f), 1, .004f, .012f, 1, true); s.Sink(pen, Star(0, 0, .06f, .44f), .75f, .02f, true); s.Line(Page, Limb([V(k, .08f), V(k, .92f)], 0, 0), .009f, .85f, true); for (int j = 0; j < 9; j++) s.Sink(Page, Disc(k + .035f, .14f + j * .09f, .008f), .5f, .005f, true); } Borders(s);
    }
    private static void Straps(Slab s, Dice d) { Fill(s); float p = d.In(0, 40), q = d.In(0, 40); Contours(s, (x, y) => { float f = 0; for (int i = 0; i < 5; i++) { var n = Dir(i * Tau / 5 + MathF.PI / 2); f += MathF.Cos(37 * (n.X * (x + p) + n.Y * (y + q))); } return MathF.Tanh(f * .5f); }, 1.7f, .0075f, .8f); Borders(s); }
    /// <summary>Smooth fields sunk into the wall, and in them the dots. Each word is five places around a sixth, and what is said depends on which are filled.</summary>
    private static void Words(Slab s, Dice d)
    {
        Five(s, d); for (int k = 0; k < 8; k++) { float x0 = k + .10f, x1 = k + .90f; var field = new Shape(q => { float dx = MathF.Max(0, MathF.Abs(q.X - (x0 + x1) / 2) - (x1 - x0) / 2 + .09f), dy = MathF.Max(0, MathF.Abs(q.Y - .5f) - .20f); return MathF.Sqrt(dx * dx + dy * dy) - .09f; }, V(x0, .2f), V(x1, .8f)); s.Raise(Page, field with { Low = field.Low - V(.03f, .03f), High = field.High + V(.03f, .03f), Far = q => field.Far(q) - .03f }, 1, .01f, 0, .92f, true); s.Sink(Page, field, .72f, .012f, true);
            for (int row = 0; row < 3; row++) for (int col = 0; col < 5; col++) { if (d.Yes(.08f)) continue; var c = V(x0 + .10f + col * .15f + (row % 2) * .02f, .665f - row * .165f); int word = d.Of(63) + 1; for (int i = 0; i < 6; i++) if ((word >> i & 1) != 0) { var o = i == 5 ? c : c + Dir(MathF.PI / 2 + i * Tau / 5) * .042f; s.Sink(Page, Disc(o.X, o.Y, i == 5 ? .013f : .011f), .28f, .008f, true); } } }
    }
}

/// <summary>A file with one swatch for each sheet, so that `mantis prepare` packs the pictures for every graphics card.</summary>
sealed class Glb
{
    private readonly MemoryStream _bin = new(); private readonly List<string> _views = [], _images = [], _textures = [], _materials = [], _meshes = [], _nodes = []; private int _shape = -1;
    private int View(byte[] data) { while (_bin.Length % 4 != 0) _bin.WriteByte(0); _views.Add($"{{\"buffer\":0,\"byteOffset\":{_bin.Length},\"byteLength\":{data.Length}}}"); _bin.Write(data); return _views.Count - 1; }
    private int Picture(byte[] png) { _images.Add($"{{\"bufferView\":{View(png)},\"mimeType\":\"image/png\"}}"); _textures.Add($"{{\"source\":{_images.Count - 1}}}"); return _textures.Count - 1; }
    public void Sheet(string name, byte[] slope, byte[] data)
    {
        if (_shape < 0) { float[] f = [0, 0, 0, .01f, 0, 0, 0, .01f, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1]; var b = new byte[96]; Buffer.BlockCopy(f, 0, b, 0, 96); _shape = View(b); }
        _materials.Add($"{{\"name\":\"{name}\",\"normalTexture\":{{\"index\":{Picture(slope)}}},\"pbrMetallicRoughness\":{{\"metallicRoughnessTexture\":{{\"index\":{Picture(data)}}}}}}}"); _meshes.Add($"{{\"name\":\"{name}\",\"primitives\":[{{\"attributes\":{{\"POSITION\":0,\"NORMAL\":1,\"TEXCOORD_0\":2}},\"material\":{_materials.Count - 1}}}]}}"); _nodes.Add($"{{\"name\":\"{name}\",\"mesh\":{_meshes.Count - 1}}}");
    }
    public void Save(string path)
    {
        while (_bin.Length % 4 != 0) _bin.WriteByte(0); string J(List<string> l) => string.Join(',', l); string json = $"{{\"asset\":{{\"version\":\"2.0\"}},\"scene\":0,\"scenes\":[{{\"nodes\":[{string.Join(',', Enumerable.Range(0, _nodes.Count))}]}}],\"nodes\":[{J(_nodes)}],\"meshes\":[{J(_meshes)}],\"materials\":[{J(_materials)}],\"textures\":[{J(_textures)}],\"images\":[{J(_images)}],\"buffers\":[{{\"byteLength\":{_bin.Length}}}],\"bufferViews\":[{J(_views)}],\"accessors\":[{{\"bufferView\":{_shape},\"componentType\":5126,\"count\":3,\"type\":\"VEC3\",\"min\":[0,0,0],\"max\":[0.01,0.01,0]}},{{\"bufferView\":{_shape},\"byteOffset\":36,\"componentType\":5126,\"count\":3,\"type\":\"VEC3\"}},{{\"bufferView\":{_shape},\"byteOffset\":72,\"componentType\":5126,\"count\":3,\"type\":\"VEC2\"}}]}}";
        json = json.PadRight((json.Length + 3) / 4 * 4); using var file = new BinaryWriter(File.Create(path)); file.Write(0x46546C67); file.Write(2); file.Write((uint)(12 + 8 + json.Length + 8 + _bin.Length)); file.Write(json.Length); file.Write(0x4E4F534A); file.Write(System.Text.Encoding.ASCII.GetBytes(json)); file.Write((uint)_bin.Length); file.Write(0x004E4942); file.Write(_bin.ToArray());
    }
}

static class Png
{
    public static byte[] Write(int width, int height, byte[] rgba)
    {
        using var output = new MemoryStream(); output.Write([137, 80, 78, 71, 13, 10, 26, 10]); var head = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(head, width); BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), height); head[8] = 8; head[9] = 6; Chunk("IHDR"u8, head);
        // Each row as the difference to the one above it, which suits smooth heights.
        using var packed = new MemoryStream(); using (var z = new ZLibStream(packed, CompressionLevel.Optimal, true)) { var line = new byte[width * 4 + 1]; line[0] = 2; for (int y = 0; y < height; y++) { for (int i = 0; i < width * 4; i++) line[i + 1] = (byte)(rgba[y * width * 4 + i] - (y > 0 ? rgba[(y - 1) * width * 4 + i] : 0)); z.Write(line); } }
        Chunk("IDAT"u8, packed.ToArray()); Chunk("IEND"u8, []); return output.ToArray();
        void Chunk(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data) { Span<byte> word = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(word, data.Length); output.Write(word); output.Write(type); output.Write(data); uint c = ~0u; foreach (byte b in type) c = Crc(c, b); foreach (byte b in data) c = Crc(c, b); BinaryPrimitives.WriteUInt32BigEndian(word, ~c); output.Write(word); }
    }
    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; return c; })];
    private static uint Crc(uint c, byte b) => Table[(c ^ b) & 255] ^ (c >> 8);
}
