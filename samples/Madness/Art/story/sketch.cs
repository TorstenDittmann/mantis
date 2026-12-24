#!/usr/bin/env dotnet
// Draw the pictures of the notebook in pencil. Each one is a small world of distance functions: a ray for every point finds what stands there and how light
// it is, and then a hand draws it, outlines first, and after them lines of shade that follow the shapes. The game sets the same strokes in the same order.
// Usage: dotnet run samples/Madness/Art/story/sketch.cs -- [--look DIR] [NAME...]      writes Art/story/sketches/NAME.sketch, and a PGM to look at
#:property PublishAot=false
#:property AssemblyName=sketch
#:property Optimize=true
#:property AllowUnsafeBlocks=true
#:project ../../Game.csproj
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject;
using Path = System.IO.Path;
using static System.MathF;
using static Shapes;

string here = Path.GetDirectoryName(Here())!, look = ""; var names = new List<string>();
for (int i = 0; i < args.Length; i++) if (args[i] == "--look") look = args[++i]; else names.Add(args[i]);
Directory.CreateDirectory(Path.Combine(here, "sketches"));
foreach (var picture in Pictures.All) if (names.Count == 0 || names.Contains(picture.Name))
{
    var watch = System.Diagnostics.Stopwatch.StartNew(); var strokes = Artist.Draw(picture); string file = Path.Combine(here, "sketches", picture.Name + ".sketch"); Save(file, picture, strokes);
    Console.WriteLine($"{picture.Name,-12} {strokes.Count,6} strokes {new FileInfo(file).Length / 1024,5} KB {watch.Elapsed.TotalSeconds,5:0.0} s");
    if (look != "")
    {
        var sheet = new Sheet(); sheet.Sketch(new Drawing { Tall = picture.Tall, Strokes = [.. strokes] }, 100, 100, 1000, 1); sheet.Finish(); using var o = new BinaryWriter(File.Create(Path.Combine(look, picture.Name + ".pgm")));
        o.Write(System.Text.Encoding.ASCII.GetBytes($"P5 {Sheet.Wide} {Sheet.Tall} 255\n")); for (int i = 0; i < Sheet.Wide * Sheet.Tall; i++) o.Write((byte)(238 - sheet.Pixels[i * 4] * .82f));
    }
}

static void Save(string file, Picture picture, List<Drawing.Stroke> strokes)
{
    using var o = new BinaryWriter(new DeflateStream(File.Create(file), CompressionLevel.SmallestSize)); o.Write((ushort)(picture.Tall * 1000)); var all = strokes.SelectMany(Split).ToList(); o.Write(all.Count);
    foreach (var (wide, points) in all)
    {
        o.Write((byte)Math.Clamp(wide * 10, 1, 255)); o.Write((byte)points.Length); int x = 0, y = 0;
        for (int k = 0; k < points.Length; k++)
        {
            int px = Math.Clamp((int)(points[k].X * 4096), 0, 65535), py = Math.Clamp((int)(points[k].Y * 4096), 0, 65535);
            if (k == 0) { o.Write((ushort)px); o.Write((ushort)py); (x, y) = (px, py); } else { int dx = Math.Clamp(px - x, -127, 127), dy = Math.Clamp(py - y, -127, 127); o.Write((sbyte)dx); o.Write((sbyte)dy); (x, y) = (x + dx, y + dy); }
            o.Write((byte)(Math.Clamp(points[k].Z, 0, 1) * 15.99f * 17));
        }
    }
}
static IEnumerable<Drawing.Stroke> Split(Drawing.Stroke s) { for (int i = 0; i < s.Points.Length - 1; i += 250) yield return new(s.Wide, s.Points[i..Math.Min(s.Points.Length, i + 251)]); }
static string Here([CallerFilePath] string path = "") => path;

/// <param name="World">The distance to the nearest thing, and what it is: a tone from 0, black, to 1, paper, in the fraction, and its number in front.</param>
/// <param name="Haze">At this distance only half of everything is left.</param>
internal sealed record Picture(string Name, float Tall, Vector3 Eye, Vector3 To, float Degrees, Vector3 Light, Func<Vector3, Vector2> World)
{
    public float Haze { get; init; } = 1e9f; public float Far { get; init; } = 400; public float Loose { get; init; } = 1; public float Dark { get; init; } = 1; public float Room { get; init; } = 1;
    /// <summary>How dark the sky is at a place of the picture, from 0 to 1.</summary>
    public Func<Vector2, float>? Sky { get; init; }
    /// <summary>Only the outlines, for something drawn in a hurry.</summary>
    public bool Lines { get; init; }
    /// <summary>The picture fades out toward its edges, like a vignette in a book.</summary>
    public float Fade { get; init; } = .12f;
}

/// <summary>Distance functions.</summary>
internal static class Shapes
{
    public static float Len(Vector3 v) => v.Length();
    public static float Ball(Vector3 p, Vector3 c, float r) => (p - c).Length() - r;
    public static float Egg(Vector3 p, Vector3 c, Vector3 r) { var q = (p - c) / r; float k = q.Length(); return k < 1e-4f ? -Min(r.X, Min(r.Y, r.Z)) : k * (k - 1) / (q / r).Length(); }
    public static float Box(Vector3 p, Vector3 c, Vector3 half, float round = 0) { var q = Vector3.Abs(p - c) - half + new Vector3(round); return Vector3.Max(q, Vector3.Zero).Length() + Min(Max(q.X, Max(q.Y, q.Z)), 0) - round; }
    public static float Rod(Vector3 p, Vector3 a, Vector3 b, float r) => Rod(p, a, b, r, r);
    public static float Rod(Vector3 p, Vector3 a, Vector3 b, float r, float r2) { var ab = b - a; float t = Math.Clamp(Vector3.Dot(p - a, ab) / Vector3.Dot(ab, ab), 0, 1); return (p - a - ab * t).Length() - (r + (r2 - r) * t); }
    /// <summary>An upright cylinder or cone from the foot up.</summary>
    public static float Cone(Vector3 p, Vector3 foot, float high, float r, float top) { var q = p - foot; float d = Sqrt(q.X * q.X + q.Z * q.Z), t = Math.Clamp(q.Y / high, 0, 1), wide = r + (top - r) * t; float side = (d - wide) / Sqrt(1 + (r - top) * (r - top) / (high * high)), cap = Max(-q.Y, q.Y - high); return Max(side, cap) < 0 ? Max(side, cap) : new Vector2(Max(side, 0), Max(cap, 0)).Length(); }
    public static float Ring(Vector3 p, Vector3 c, float r, float thick) { var q = p - c; float a = Sqrt(q.X * q.X + q.Z * q.Z) - r; return Sqrt(a * a + q.Y * q.Y) - thick; }
    public static float Soft(float a, float b, float k) { float h = Max(k - Abs(a - b), 0) / k; return Min(a, b) - h * h * k * .25f; }
    public static float Cut(float a, float b) => Max(a, -b);
    public static Vector3 Turn(Vector3 p, float a) => new(p.X * Cos(a) + p.Z * Sin(a), p.Y, -p.X * Sin(a) + p.Z * Cos(a));
    public static Vector3 Lean(Vector3 p, float a) => new(p.X * Cos(a) - p.Y * Sin(a), p.X * Sin(a) + p.Y * Cos(a), p.Z);
    public static Vector3 Nod(Vector3 p, float a) => new(p.X, p.Y * Cos(a) - p.Z * Sin(a), p.Y * Sin(a) + p.Z * Cos(a));
    private static float H(int x, int y, int z) { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683); h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) / (float)uint.MaxValue; }
    public static float Hash(float a) => H((int)Floor(a * 17), 5, 3);
    public static float Noise(Vector3 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float A(int k) => (H(x, y, z + k) * (1 - u) + H(x + 1, y, z + k) * u) * (1 - v) + (H(x, y + 1, z + k) * (1 - u) + H(x + 1, y + 1, z + k) * u) * v; return A(0) * (1 - w) + A(1) * w;
    }
    public static float Rough(Vector3 p, int n = 4) { float a = .5f, s = 0; for (int i = 0; i < n; i++) { s += a * Noise(p); p = p * 2.03f + new Vector3(3.1f, 7.7f, 1.3f); a *= .5f; } return s; }
    /// <summary>Mountains with sharp ridges, from 0 to about 1.</summary>
    public static float Ridge(float x, float z, int n = 6) { float a = .55f, s = 0, w = 1; var p = new Vector3(x, 0, z); for (int i = 0; i < n; i++) { float r = 1 - Abs(2 * Noise(p) - 1); r *= r; s += a * r * w; w = Math.Clamp(r * 1.6f, 0, 1); p = p * 2.07f + new Vector3(5.3f, 0, 2.9f); a *= .5f; } return s; }
    /// <summary>Whichever is nearer.</summary>
    public static Vector2 Or(Vector2 a, float d, float id) => d < a.X ? new(d, id) : a;
    public static Vector2 Or(Vector2 a, Vector2 b) => b.X < a.X ? b : a;

    /// <summary>A man in furs, 1.8 tall, looking along +Z.</summary>
    public static float Man(Vector3 p, float stride = .15f, float arm = .1f)
    {
        float d = Egg(p, new(0, 1.12f, 0), new(.25f, .40f, .19f)); d = Soft(d, Ball(p, new(0, 1.62f, .03f), .155f), .10f); d = Soft(d, Rod(p, new(-.11f, .85f, 0), new(-.12f, .10f, stride), .12f, .085f), .08f); d = Soft(d, Rod(p, new(.11f, .85f, 0), new(.12f, .10f, -stride), .12f, .085f), .08f);
        d = Soft(d, Rod(p, new(-.25f, 1.36f, 0), new(-.34f, .88f, arm), .085f, .075f), .06f); return Soft(d, Rod(p, new(.25f, 1.36f, 0), new(.34f, .88f, -arm + .1f), .085f, .075f), .06f);
    }
    /// <summary>Head, two arms and two legs point to the five corners of a star.</summary>
    public static float Man(Vector3 p)
    {
        var q = p with { X = Abs(p.X) }; float d = Rod(q, new(0, 0, .00f), new(.055f, .02f, .36f), .150f, .150f); d = Soft(d, Rod(q, new(0, 0, -.06f), new(.05f, 0, -.12f), .135f, .125f), .08f); d = Soft(d, Rod(q, new(0, .02f, .47f), new(.17f, .02f, .43f), .050f, .070f), .09f);
        d = Soft(d, Rod(q, new(0, .02f, .48f), new(0, .04f, .60f), .060f, .055f), .05f); d = Soft(d, Egg(q, new(0, .05f, .71f), new(.082f, .10f, .118f)), .03f); d = Min(d, Egg(q, new(.084f, .03f, .70f), new(.014f, .02f, .032f)));
        Vector3 arm = new(.951f, 0, .309f), leg = new(.500f, 0, -.866f), side = new(-.309f, 0, .951f), shoulder = new(.20f, .02f, .42f), hip = new(.10f, 0, -.16f); Vector3 A(float t, float across = 0, float up = 0) => shoulder + arm * t + side * across + new Vector3(0, up, 0);
        d = Soft(d, Rod(q, A(0), A(.27f), .062f, .046f), .05f); d = Soft(d, Rod(q, A(.27f), A(.36f, .004f), .046f, .050f), .03f); d = Soft(d, Rod(q, A(.36f), A(.53f), .048f, .029f), .03f); d = Soft(d, Egg(Turn(q - A(.60f)), default, new(.052f, .022f, .046f)), .025f);
        for (int k = 0; k < 4; k++) { float way = .50f - k * .32f; var root = A(.630f, .034f - k * .023f); d = Soft(d, Rod(q, root, root + Vector3.Normalize(arm + side * way) * (k == 0 ? .082f : k == 3 ? .070f : .098f), .0125f, .0100f), .004f); } d = Soft(d, Rod(q, A(.575f, .035f), A(.640f, .112f), .015f, .012f), .012f);
        Vector3 G(float t, float across = 0) => hip + leg * t + new Vector3(.866f, 0, .5f) * across; d = Soft(d, Rod(q, G(0), G(.42f), .098f, .060f), .07f); d = Soft(d, Rod(q, G(.42f), G(.56f, .008f), .058f, .062f), .03f); d = Soft(d, Rod(q, G(.56f, .006f), G(.84f), .060f, .036f), .03f); d = Soft(d, Rod(q, G(.86f), G(.96f, .055f) + new Vector3(0, .05f, 0), .040f, .034f), .03f); return d;
        Vector3 Turn(Vector3 v) => new(Vector3.Dot(v, arm), v.Y, Vector3.Dot(v, side));
    }
    public static float Dog(Vector3 p, bool sits = false)
    {
        if (sits) { float s = Rod(p, new(0, .22f, -.12f), new(0, .52f, .10f), .15f, .115f); s = Soft(s, Rod(p, new(-.07f, .42f, .13f), new(-.07f, .03f, .17f), .05f, .035f), .05f); s = Soft(s, Rod(p, new(.07f, .42f, .13f), new(.07f, .03f, .17f), .05f, .035f), .05f); s = Soft(s, Ball(p, new(0, .70f, .16f), .10f), .09f); s = Soft(s, Rod(p, new(0, .68f, .22f), new(0, .65f, .34f), .055f, .035f), .04f); s = Min(s, Rod(p, new(-.055f, .77f, .14f), new(-.065f, .87f, .12f), .032f, .008f)); s = Min(s, Rod(p, new(.055f, .77f, .14f), new(.065f, .87f, .12f), .032f, .008f)); return Soft(s, Rod(p, new(0, .08f, -.24f), new(.16f, .10f, -.36f), .06f, .04f), .05f); }
        float d = Rod(p, new(0, .50f, -.28f), new(0, .52f, .24f), .125f, .145f); foreach (float x in (float[])[-.08f, .08f]) { d = Soft(d, Rod(p, new(x, .42f, .24f), new(x, .03f, .27f + x * .8f), .05f, .034f), .05f); d = Soft(d, Rod(p, new(x, .42f, -.28f), new(x, .03f, -.31f - x), .06f, .034f), .05f); }
        d = Soft(d, Rod(p, new(0, .56f, .26f), new(0, .74f, .40f), .10f, .085f), .07f); d = Soft(d, Ball(p, new(0, .77f, .44f), .092f), .05f); d = Soft(d, Rod(p, new(0, .75f, .50f), new(0, .72f, .62f), .05f, .032f), .04f); foreach (float x in (float[])[-.05f, .05f]) d = Min(d, Rod(p, new(x, .83f, .42f), new(x * 1.2f, .93f, .40f), .032f, .008f)); return Soft(d, Rod(p, new(0, .56f, -.36f), new(0, .80f, -.44f), .045f, .06f), .06f);
    }
    /// <summary>An Old One: eight feet, a ridged barrel, five arms that branch, five wings, a starfish for a head. The foot of its body is at 0.7.</summary>
    public static Vector2 Elder(Vector3 p, float spread = 1, float raise = .35f, bool wings = true)
    {
        // One sector of five stands for all.
        const float fifth = Tau / 5; float a = Atan2(p.X, p.Z); a -= fifth * Round(a / fifth); float r = Sqrt(p.X * p.X + p.Z * p.Z); var q = new Vector3(Sin(a) * r, p.Y, Cos(a) * r); // the ridge lies along +Z
        float t = Math.Clamp((p.Y - .72f) / 1.38f, 0, 1), belly = .20f + .33f * Pow(Sin(PI * (.09f + .82f * t)), .8f); float d = Max(r - belly * (1 + .11f * Cos(5 * Atan2(p.X, p.Z)) + .012f * Cos(p.Y * 70)), Max(.70f - p.Y, p.Y - 2.12f)) * .75f; var best = new Vector2(d, 1.62f);
        // The neck and the starfish on it: five points with an eye at each end, and tubes between them.
        best = Or(best, Soft(Cone(p, new(0, 2.08f, 0), .16f, .15f, .13f), Ball(p, new(0, 2.26f, 0), .13f), .06f), 2.80f);
        best = Or(best, Soft(Rod(q, new(0, 2.27f, .05f), new(0, 2.38f, .48f), .115f, .045f), Rod(q, new(0, 2.38f, .48f), new(0, 2.45f, .56f), .024f, .024f), .04f), 2.80f); best = Or(best, Ball(q, new(0, 2.47f, .575f), .046f), 3.25f);
        float b = Atan2(p.X, p.Z) + fifth / 2; b -= fifth * Round(b / fifth); var m = new Vector3(Sin(b) * r, p.Y, Cos(b) * r); best = Or(best, Rod(m, new(0, 2.31f, .09f), new(0, 2.52f, .20f), .020f, .026f), 3.66f);
        // Arms from the middle of each ridge. Each branches into five, and each of these again.
        var root = new Vector3(0, 1.45f, .50f); var bend = new Vector3(0, 1.45f + raise * .55f, .50f + .34f * spread); float arm = Soft(Rod(q, root - Vector3.UnitZ * .06f, bend, .055f, .042f), Rod(q, bend, bend + new Vector3(0, raise * .5f + .02f, .22f * spread), .042f, .034f), .05f); var wrist = bend + new Vector3(0, raise * .5f + .02f, .22f * spread);
        for (int f = -2; f <= 2; f++) { var way = Vector3.Normalize(new Vector3(f * .42f, raise * .8f + .12f * Abs(f), .8f)); var knuckle = wrist + way * .19f; arm = Soft(arm, Rod(q, wrist, knuckle, .024f, .017f), .03f); for (int g = -1; g <= 1; g++) arm = Min(arm, Rod(q, knuckle, knuckle + Vector3.Normalize(way + new Vector3(g * .5f, -.12f * Abs(g), 0)) * .17f, .013f, .006f)); } best = Or(best, arm, 4.72f);
        // Legs: five that taper and end in a paddle.
        float leg = Soft(Rod(q, new(0, .72f, .12f), new(0, .20f, .42f), .085f, .045f), Rod(q, new(0, .20f, .42f), new(0, .06f, .62f), .045f, .05f), .05f); leg = Soft(leg, Max(Egg(q, new(0, .05f, .78f), new(.24f * Math.Clamp((q.Z - .5f) / .4f, .2f, 1), .035f, .26f)), -1), .04f); best = Or(best, leg, 5.66f);
        if (wings)
        {
            // Wings in the furrows between the ridges, like fans with ribs.
            float reach = Sqrt((m.Z - .35f) * (m.Z - .35f) + (m.Y - 1.05f) * (m.Y - 1.05f)), at = Atan2(m.Y - 1.05f, m.Z - .35f); float rib = Abs(Sin(at * 9)), edge = .80f + .75f * Math.Clamp(at, 0, 1.2f) - .12f * rib; float w = Max(Abs(m.X) - .012f - .016f * Pow(1 - rib, 6), Max(reach - edge, Max(at - 1.30f, .15f - at))); w = Max(w, .32f - m.Z); if (p.Z < 0 && Abs(p.X) < .6f * -p.Z) w = 1; best = Or(best, w * .7f, 6.78f);
        }
        return best;
    }
    /// <summary>A penguin of the deep, six feet, white and blind.</summary>
    public static float Bird(Vector3 p) { float d = Egg(p, new(0, .82f, 0), new(.36f, .72f, .33f)); d = Soft(d, Egg(p, new(0, 1.52f, .05f), new(.17f, .21f, .19f)), .22f); d = Soft(d, Rod(p, new(0, 1.55f, .2f), new(0, 1.50f, .47f), .055f, .012f), .06f); foreach (int s in (int[])[-1, 1]) { d = Min(d, Egg(Lean(p - new Vector3(s * .38f, 1.2f, 0), s * .28f), new(0, -.40f, 0), new(.045f, .46f, .13f))); d = Min(d, Egg(p, new(s * .17f, .05f, .15f), new(.12f, .055f, .22f))); } return d; }
    /// <summary>A star with five points, lying flat, with rounded rays.</summary>
    public static float Star(Vector3 p, float r, float thick) { float a = Atan2(p.X, p.Z), f = Tau / 5; a -= f * Round(a / f); float d = Sqrt(p.X * p.X + p.Z * p.Z); var q = new Vector2(Abs(Sin(a) * d), Cos(a) * d); var tip = new Vector2(0, r); var notch = new Vector2(Sin(f / 2), Cos(f / 2)) * r * .45f; var e = tip - notch; var n = Vector2.Normalize(new Vector2(-e.Y, e.X)); if (n.X < 0) n = -n; float side = Vector2.Dot(q - notch, n); return new Vector2(Max(side + thick * .5f, 0), Max(Abs(p.Y) - thick * .5f, 0)).Length() - thick * .5f + Min(0, Max(side, Abs(p.Y) - thick)); }
}

internal static class Artist
{
    private const int W = 1000;
    public static List<Drawing.Stroke> Draw(Picture picture)
    {
        int h = (int)(W * picture.Tall); int n = W * h; var depth = new float[n]; var kind = new float[n]; var tone = new float[n]; var normal = new Vector3[n]; var flow = new Vector2[n];
        var forward = Vector3.Normalize(picture.To - picture.Eye); var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY)); var up = Vector3.Cross(right, forward); float half = Tan(picture.Degrees * PI / 360); var light = Vector3.Normalize(picture.Light); var world = picture.World;
        Vector2 Project(Vector3 v) => new(Vector3.Dot(v, right), -Vector3.Dot(v, up));
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x; var way = Vector3.Normalize(forward + right * ((x + .5f) / W * 2 - 1) * half - up * ((y + .5f) * 2 / W - picture.Tall) * half); float t = 0; Vector2 hit = default; int steps = 0;
                for (; steps < 260 && t < picture.Far; steps++) { hit = world(picture.Eye + way * t); if (hit.X < .0006f * t + .0004f) break; t += hit.X * .85f; }
                if (t >= picture.Far || hit.X > .02f * t) { depth[i] = 1e9f; kind[i] = -1; tone[i] = 1 - (picture.Sky?.Invoke(new((x + .5f) / W, (y + .5f) / W)) ?? 0); flow[i] = new(1, .04f); continue; }
                var p = picture.Eye + way * t; float e = Max(.0008f, t * .0011f); var g = Vector3.Normalize(new Vector3(world(p + new Vector3(e, 0, 0)).X - world(p - new Vector3(e, 0, 0)).X, world(p + new Vector3(0, e, 0)).X - world(p - new Vector3(0, e, 0)).X, world(p + new Vector3(0, 0, e)).X - world(p - new Vector3(0, 0, e)).X) + new Vector3(1e-9f));
                depth[i] = t; kind[i] = Floor(hit.Y); normal[i] = g; float own = hit.Y - Floor(hit.Y);
                // Light, a soft shadow, and how closed in the place is.
                float lit = Max(0, Vector3.Dot(g, light)), shade = 1; if (lit > 0) { float s = e * 8; for (int k = 0; k < 60 && s < picture.Room * 40; k++) { float d = world(p + g * e * 3 + light * s).X; shade = Min(shade, 9 * d / s); if (shade < .02f) { shade = 0; break; } s += Max(e * 4, Min(d, picture.Room * 2)); } }
                float open = 0; for (int k = 1; k <= 4; k++) { float s = picture.Room * .09f * k * k; open += Math.Clamp(world(p + g * s).X / s, 0, 1) / 4; }
                float value = own * (.20f + .30f * open * (.6f + .4f * g.Y) + .75f * lit * Max(0, shade)); value = 1 - (1 - Math.Clamp(value * 1.25f, 0, 1)) * Exp(-t / picture.Haze * .7f) * picture.Dark; tone[i] = value;
                // Lines of shade run down a slope and around whatever is round.
                var down = Abs(g.Y) > .86f ? Vector3.Cross(g, right) + right * 1.6f : Vector3.Cross(g, Vector3.UnitY); if (Abs(g.Y) is > .25f and < .86f) down = Vector3.Cross(Vector3.Cross(g, Vector3.UnitY), g); var f = Project(down); flow[i] = f.LengthSquared() < 1e-6f ? new(1, 0) : Vector2.Normalize(f);
            }
        });
        // The picture runs out toward its edges.
        for (int y = 0; y < h; y++) for (int x = 0; x < W; x++) { float edge = Min(Min(x, W - x), Min(y, h - y)) / (float)W + (Sheet.Noise(x * .012f, y * .012f) - .5f) * picture.Fade * .9f; float keep = Math.Clamp(edge / picture.Fade, 0, 1); int i = y * W + x; tone[i] = 1 - (1 - tone[i]) * keep; if (keep < .25f) kind[i] = -2; }
        var random = new Random(7); var lines = Outlines(depth, kind, normal, h, picture, random); if (!picture.Lines) lines.AddRange(Shade(depth, kind, normal, tone, flow, h, random)); return lines;
    }

    private static List<Drawing.Stroke> Outlines(float[] depth, float[] kind, Vector3[] normal, int h, Picture picture, Random random)
    {
        int n = W * h; var edge = new float[n]; var near = new float[n];
        for (int y = 2; y < h - 2; y++) for (int x = 2; x < W - 2; x++)
        {
            int i = y * W + x; if (kind[i] == -2) continue; float s = 0, d = depth[i], close = d;
            foreach (int k in (int[])[i + 1, i + W]) { if (kind[k] == -2) continue; close = Min(close, depth[k]); if (kind[k] != kind[i]) s = Max(s, 1); float a = Min(d, depth[k]), b = Max(d, depth[k]); if (a < 1e8f) { float jump = (b - a) / a; if (b > 1e8f) s = Max(s, 1.2f); else if (jump > .035f) s = Max(s, Min(1.1f, .5f + jump * 4)); else if (Vector3.Dot(normal[i], normal[k]) < .62f) s = Max(s, .52f); } }
            edge[i] = s; near[i] = close;
        }
        var used = new bool[n]; var paths = new List<(float Order, Drawing.Stroke Stroke)>(); var starts = Enumerable.Range(0, n).Where(i => edge[i] > .5f).OrderByDescending(i => edge[i] + .0001f * (i % 97)).ToArray();
        foreach (int start in starts)
        {
            if (used[start]) continue; var way = new List<(int X, int Y)> { (start % W, start / W) }; used[start] = true;
            for (int side = 0; side < 2; side++)
            {
                int cx = start % W, cy = start / W; Vector2 dir = way.Count > 1 ? Vector2.Normalize(new(way[0].X - way[Math.Min(5, way.Count - 1)].X, way[0].Y - way[Math.Min(5, way.Count - 1)].Y)) : default;
                for (int guard = 0; guard < 900; guard++)
                {
                    int best = -1; float score = -9; for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) { if (dx == 0 && dy == 0) continue; int x = cx + dx, y = cy + dy; if (x < 1 || y < 1 || x >= W - 1 || y >= h - 1) continue; int k = y * W + x; if (used[k] || edge[k] <= .5f) continue; float len = Sqrt(dx * dx + dy * dy), along = dir == default ? 0 : (dx * dir.X + dy * dir.Y) / len; if (dir != default && along < .25f) continue; float v = along * 1.5f - len * .45f + edge[k] * .3f; if (v > score) (score, best) = (v, k); }
                    if (best < 0) break; int nx = best % W, ny = best / W; var step = new Vector2(nx - cx, ny - cy); dir = dir == default ? Vector2.Normalize(step) : Vector2.Normalize(dir * .75f + Vector2.Normalize(step) * .35f); (cx, cy) = (nx, ny);
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int k = (cy + dy) * W + cx + dx; if (k >= 0 && k < n) used[k] = true; } if (side == 0) way.Add((cx, cy)); else way.Insert(0, (cx, cy));
                }
            }
            if (way.Count < 9) continue;
            // A hand lifts now and then, begins a little early and ends a little late.
            int at = 0; while (at < way.Count - 3)
            {
                int len = Math.Min(way.Count - at, 60 + random.Next(170)); var points = new List<Vector3>(); float seed = random.NextSingle() * 90, weight = .55f + .35f * Min(1, edge[way[at + len / 2].Y * W + way[at + len / 2].X]); float far = near[way[at + len / 2].Y * W + way[at + len / 2].X]; weight *= .45f + .55f * Exp(-far / picture.Haze * .8f);
                for (int k = 0; k < len; k += 5)
                {
                    int m = at + Math.Min(k, len - 1); Vector2 mean = default; int c = 0; for (int q = Math.Max(0, m - 4); q <= Math.Min(way.Count - 1, m + 4); q++) { mean += new Vector2(way[q].X, way[q].Y); c++; } mean /= c;
                    var shake = new Vector2(Sheet.Noise(k * .035f, seed) - .5f, Sheet.Noise(k * .035f, seed + 30) - .5f) * 3.2f * picture.Loose; float ends = Math.Clamp(Min(k, len - k) / 14f, .25f, 1); points.Add(new((mean.X + shake.X) / W, (mean.Y + shake.Y) / W, weight * ends * (.75f + .4f * Sheet.Noise(k * .06f, seed + 60))));
                }
                if (points.Count > 2) { var a = points[0]; var b = points[1]; points.Insert(0, new(a.X * 2 - b.X, a.Y * 2 - b.Y, a.Z * .5f)); float order = Floor(way[at].Y / 260f) * 10 + way[at].X / (float)W * 9; paths.Add((order, new(2.9f + 1.5f * weight, [.. points]))); if (weight > .72f && random.NextSingle() < .4f * picture.Loose) paths.Add((order + .5f, new(2.2f, [.. points.Select((p, z) => new Vector3(p.X + (Sheet.Noise(z * .2f, seed + 7) - .5f) * .006f, p.Y + (Sheet.Noise(z * .2f, seed + 17) - .5f) * .006f, p.Z * .55f))]))); }
                at += Math.Max(8, len - 7);
            }
        }
        return [.. paths.OrderBy(p => p.Order).Select(p => p.Stroke)];
    }

    // Lines that never come too close to each other, closer where it is darker. A second and a third set cross the first in the dark.
    private static List<Drawing.Stroke> Shade(float[] depth, float[] kind, Vector3[] normal, float[] tone, Vector2[] flow, int h, Random random)
    {
        var result = new List<Drawing.Stroke>(); int n = W * h; var order = Enumerable.Range(0, n / 7).Select(_ => random.Next(n)).ToArray();
        (float From, float Turn, float Close, float Wide, float Strong)[] sets = [(.92f, 0, 3.3f, 2.7f, .60f), (.56f, .95f, 3.6f, 2.8f, .62f), (.30f, -.72f, 3.4f, 3.6f, .75f)];
        foreach (var (from, turn, close, wide, strong) in sets)
        {
            const int cell = 3; int cw = W / cell + 1, ch = h / cell + 1; var taken = new List<Vector2>?[cw * ch]; var set = new List<(float, Drawing.Stroke)>();
            bool Free(Vector2 p, float gap) { int cx = (int)p.X / cell, cy = (int)p.Y / cell, r = (int)(gap / cell) + 1; for (int y = Math.Max(0, cy - r); y <= Math.Min(ch - 1, cy + r); y++) for (int x = Math.Max(0, cx - r); x <= Math.Min(cw - 1, cx + r); x++) if (taken[y * cw + x] is { } list) foreach (var q in list) if ((q - p).LengthSquared() < gap * gap) return false; return true; }
            float Gap(float t) => close * (1 + 2.6f * Pow(Math.Clamp(t / from, 0, 1), 2.2f));
            foreach (int seed in order)
            {
                float t0 = tone[seed]; if (t0 > from || kind[seed] == -2) continue; var start = new Vector2(seed % W, seed / W); if (!Free(start, Gap(t0))) continue; var line = new List<Vector3>(); float reach = 26 + 62 * random.NextSingle();
                foreach (int side in (int[])[1, -1])
                {
                    var p = start; float dir = 0; bool first = true; for (float s = 0; s < reach; s += 3)
                    {
                        int x = (int)p.X, y = (int)p.Y; if (x < 1 || y < 1 || x >= W - 1 || y >= h - 1) break; int i = y * W + x; if (tone[i] > from || kind[i] != kind[seed] || depth[i] < 1e8f && Abs(depth[i] - depth[seed]) > depth[seed] * .12f + .02f || Vector3.Dot(normal[i], normal[seed]) < .55f && kind[i] >= 0) break;
                        if (s > 0 && !Free(p, Gap(tone[i]) * .62f)) break; var f = flow[i]; float a = Atan2(f.Y, f.X) + turn; if (!first) { while (a - dir > PI / 2) a -= PI; while (a - dir < -PI / 2) a += PI; a = dir + Math.Clamp(a - dir, -.22f, .22f); } dir = a; first = false;
                        float dark = Math.Clamp((from - tone[i]) / from * 1.5f + .22f, 0, 1); var point = new Vector3(p.X / W, p.Y / W, strong * dark); if (side == 1) line.Add(point); else if (s > 0) line.Insert(0, point); p += new Vector2(Cos(a), Sin(a)) * 3 * side;
                    }
                }
                if (line.Count < 4) continue; foreach (var q in line) { int c = (int)(q.Y * W) / cell * cw + (int)(q.X * W) / cell; (taken[c] ??= []).Add(new(q.X * W, q.Y * W)); }
                var thin = line.Where((_, k) => k % 3 == 0 || k == line.Count - 1).ToArray(); for (int k = 0; k < thin.Length; k++) thin[k].Z *= Math.Clamp(.35f + k * .4f, 0, 1) * Math.Clamp(.25f + (thin.Length - 1 - k) * .35f, 0, 1) * (.8f + .4f * random.NextSingle()); if (thin.Length < 2) continue;
                set.Add((Floor(start.Y / 170) * 10 + start.X / W * 9 + random.NextSingle() * 2.4f, new(wide, thin)));
            }
            result.AddRange(set.OrderBy(s => s.Item1).Select(s => s.Item2));
        }
        return result;
    }
}

internal static class Pictures
{
    private static readonly Vector2 None = new(1e9f, 0);
    private static float Hill(Vector3 p, float height) => (p.Y - height) * .55f;

    // ---- Things that stand in several pictures

    private static Vector2 Tent(Vector3 p, float seed) { float sag = .10f * Sin(p.Z * 2.1f + seed) * Sin(p.Y * 1.4f); float a = (Abs(p.X) * .80f + p.Y * .60f - 1.45f + sag) * .9f; float d = Max(a, Max(Abs(p.Z) - 2.1f, -p.Y)); d = Cut(d, Box(p, new(0, .6f, 2.1f), new(.35f - .2f * Math.Clamp(p.Y - .3f, 0, 1), .75f, .3f))); return Or(new(d, 11.86f), Min(Rod(p, new(0, 0, 2.12f), new(0, 2.6f, 2.12f), .035f), Min(Rod(p, new(0, 2.42f, 2.1f), new(0, .0f, 4.4f), .018f), Min(Rod(p, new(1.0f, 1.1f, 2.0f), new(2.7f, 0, 2.6f), .014f), Rod(p, new(-1.0f, 1.1f, 2.0f), new(-2.7f, 0, 2.6f), .014f)))), 12.55f); }
    private static Vector2 Plane(Vector3 p)
    {
        // A big high-winged machine with a boxy body, two engines and skis. It flies along +Z.
        float body = Box(p, new(0, 0, -.6f), new(.62f - .035f * Math.Clamp(-p.Z, 0, 9), .72f - .055f * Math.Clamp(-p.Z, 0, 9), 5.4f), .25f); body = Soft(body, Egg(p, new(0, -.05f, 4.8f), new(.6f, .66f, 1.3f)), .4f); var d = new Vector2(body, 21.72f);
        d = Or(d, Box(p, new(0, .98f + .02f * Abs(p.X) * .3f, 1.4f), new(9.2f, .13f, 1.15f - .035f * Abs(p.X)), .1f), 22.80f); foreach (int s in (int[])[-1, 1]) { d = Or(d, Soft(Egg(p, new(s * 2.9f, .45f, 2.2f), new(.42f, .42f, 1.25f)), Ball(p, new(s * 2.9f, .45f, 3.1f), .40f), .2f), 23.55f); d = Or(d, Max(Ring(new(p.X - s * 2.9f, p.Z - 3.62f, p.Y - .45f), default, .8f, .035f) - .02f, -9), 24.92f); d = Or(d, Rod(p, new(s * .6f, -.5f, 1.4f), new(s * 5.2f, .9f, 1.4f), .06f), 25.6f); d = Or(d, Min(Rod(p, new(s * 1.1f, -1.55f, .2f), new(s * 1.1f, -1.55f, 2.9f), .11f), Min(Rod(p, new(s * .5f, -.5f, 1.2f), new(s * 1.1f, -1.5f, 1.2f), .05f), Rod(p, new(s * .5f, -.5f, 2.2f), new(s * 1.1f, -1.5f, 2.2f), .05f))), 26.4f); }
        d = Or(d, Box(p, new(0, .35f, -5.6f), new(2.3f, .06f, .6f), .05f), 27.75f); d = Or(d, Box(p, new(0, 1.0f, -5.7f), new(.06f, .95f, .65f), .05f), 28.75f); for (int k = 0; k < 4; k++) d = Or(d, Box(p, new(.60f, .15f, 2.6f - k * 1.3f), new(.12f, .2f, .28f), .05f), 29.05f); d = Or(d, Box(p, new(0, .55f, 4.35f), new(.48f, .20f, .5f), .1f), 29.1f); return d;
    }
    private static Vector2 Derrick(Vector3 p) { var d = None; for (int k = 0; k < 3; k++) { float a = k * Tau / 3 + .4f; d = Or(d, Rod(p, new(Cos(a) * 1.8f, 0, Sin(a) * 1.8f), new(0, 6.4f, 0), .07f), 31.5f); float b = a + Tau / 3; foreach (float t in (float[])[.3f, .58f]) d = Or(d, Rod(p, new(Cos(a) * 1.8f * (1 - t), 6.4f * t, Sin(a) * 1.8f * (1 - t)), new(Cos(b) * 1.8f * (1 - t), 6.4f * t, Sin(b) * 1.8f * (1 - t)), .035f), 31.5f); } d = Or(d, Rod(p, new(0, -1, 0), new(0, 6.0f, 0), .045f), 32.25f); d = Or(d, Ring(new(p.X, p.Z, p.Y - 6.2f), default, .26f, .06f), 33.4f); d = Or(d, Rod(p, new(.26f, 6.2f, 0), new(2.9f, .9f, .6f), .014f), 33.3f); d = Or(d, Box(p, new(3.1f, .55f, .6f), new(.62f, .42f, .4f), .06f), 34.45f); d = Or(d, Ring(new(p.X - 3.1f, p.Z - 1.1f, p.Y - .75f), default, .42f, .05f), 34.3f); return Or(d, Rod(p, new(3.5f, .9f, .4f), new(3.5f, 1.75f, .4f), .05f), 35.2f); }
    private static Vector2 Sledge(Vector3 p) { var d = None; foreach (float x in (float[])[-.32f, .32f]) { d = Or(d, Rod(p, new(x, .05f, -1.5f), new(x, .05f, 1.3f), .03f), 41.4f); d = Or(d, Rod(p, new(x, .05f, 1.3f), new(x, .42f, 1.75f), .03f), 41.4f); for (float z = -1.3f; z < 1.4f; z += .55f) d = Or(d, Rod(p, new(x, .05f, z), new(x, .30f, z), .022f), 41.4f); } for (float z = -1.4f; z < 1.5f; z += .24f) d = Or(d, Box(p, new(0, .32f, z), new(.36f, .015f, .05f)), 42.6f); return d; }
    private static float Kites(Vector3 p) { float d = 1e9f; for (int k = 0; k < 9; k++) { var c = new Vector3(-60 + k * 17 + 9 * Sin(k * 2.1f), 60 + 9 * Sin(k * 1.7f), 160 + 20 * Cos(k)); d = Min(d, Star(Nod(p - c, .8f + .2f * Sin(k)), 1.6f, .1f)); } return d; }

    /// <summary>The city: a crowd of blocks, cones, tubes and terraces in rows of streets.</summary>
    private static Vector2 City(Vector3 p, float seed, float low = 6, float high = 34)
    {
        const float grid = 26; int cx = (int)Round(p.X / grid), cz = (int)Round(p.Z / grid); var best = new Vector2(9, 0);
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
        {
            float k = (cx + i) * 7.13f + (cz + j) * 3.77f + seed, a = Hash(k), b = Hash(k + 11), c = Hash(k + 23); if (a > .93f) continue; var q = p - new Vector3((cx + i) * grid + (b - .5f) * 6, 0, (cz + j) * grid + (c - .5f) * 6); float tall = low + (high - low) * b * b * (a > .6f ? 1.25f : 1), wide = 7 + 5 * c; float id = 50 + (int)(a * 40) % 7, d; q = Turn(q, (int)(c * 5) * .31f);
            if (a < .26f) { d = Box(q, new(0, tall / 2, 0), new(wide, tall / 2, wide * .85f)); d = Min(d, Box(q, new(wide * .2f, tall * .65f, 0), new(wide * .55f, tall * .65f, wide * .5f))); }
            else if (a < .46f) { d = Cone(q, default, tall * 1.25f, wide * 1.05f, wide * .30f); d = Min(d, Cone(q, new(0, tall * 1.25f, 0), 1.6f, wide * .52f, wide * .52f)); }
            else if (a < .62f) { d = 1e9f; for (int s = 0; s < 4; s++) d = Min(d, Cone(q, new(0, tall * .22f * s, 0), tall * .22f, wide * (1.15f - s * .24f), wide * (1.10f - s * .24f))); }
            else if (a < .78f) { d = 1e9f; for (int s = 0; s < 5; s++) { float t = s * Tau / 5; d = Min(d, Cone(q, new(Cos(t) * wide * .78f, 0, Sin(t) * wide * .78f), tall * (.7f + .1f * (s % 3)), wide * .30f, wide * .26f)); } d = Min(d, Cone(q, default, tall * 1.1f, wide * .62f, wide * .50f)); }
            else { float s = Atan2(q.X, q.Z); s -= Tau / 5 * Round(s / (Tau / 5)); float r = Sqrt(q.X * q.X + q.Z * q.Z); d = Max(r * Cos(s) - wide * (.62f + .75f * Max(0, .3f - Abs(s))), Max(-q.Y, q.Y - tall * .8f)) * .7f; }
            // Ruin: tops that broke away, and rows of openings.
            d = Max(d, (q.Y - tall * (.72f + .75f * Noise(new Vector3(q.X * .16f, k, q.Z * .16f)))) * .6f); if (d < 1) { var o = new Vector3(q.X - 3.6f * Round(q.X / 3.6f), q.Y - 4.2f * (Floor(q.Y / 4.2f) + .5f), q.Z - 3.6f * Round(q.Z / 3.6f)); if (Hash(k + Floor(q.Y / 4.2f) * 1.7f) > .25f) d = Cut(d, new Vector3(o.X, o.Y, o.Z).Length() - .85f); }
            best = Or(best, d, id + .62f);
        }
        return best;
    }

    private static float Peaks(float x, float z) { float r = Ridge(x * .0042f + 3.3f, z * .0042f + 1.7f); return r * r; }

    public static readonly Picture[] All =
    [
        // The mountains, higher than anything, with cubes on their flanks.
        new("mountains", .62f, new(0, 26, 0), new(0, 118, 400), 62, new(-.75f, .38f, -.45f), p =>
        {
            float back = Math.Clamp((p.Z - 210) / 260, 0, 1), foot = Math.Clamp((p.Z - 120) / 160, 0, 1); float h = 5 * Rough(new(p.X * .02f, 0, p.Z * .02f)) + foot * 26 * Ridge(p.X * .012f, p.Z * .012f, 4) + back * (46 + 210 * Pow(Ridge(p.X * .0088f + 3.3f, p.Z * .0066f + 1.7f), 1.7f)) * (1 + .35f * Sin(p.X * .011f + 1.2f)); var d = new Vector2(Hill(p, h) * .62f, p.Y > 34 ? 1.40f : 2.96f);
            for (int k = 0; k < 11; k++) { float x = -190 + k * 38 + 13 * Sin(k * 5.1f), z = 330 + 14 * Sin(k * 3.3f); float y = Math.Clamp((z - 210) / 260, 0, 1) * (46 + 210 * Pow(Ridge(x * .0088f + 3.3f, z * .0066f + 1.7f), 1.7f)) * (1 + .3f * Sin(x * .011f + 1.2f)); d = Or(d, Box(Turn(p - new Vector3(x, y + 5, z - 4), k), default, new(4 + k % 3 * 1.6f, 5.5f, 4)), 3.7f); } return d;
        }) { Far = 900, Haze = 1500, Room = 14, Fade = .09f, Sky = u => .30f * Math.Clamp(1 - u.Y * 3.4f, 0, 1) },

        // The ship before the barrier, with the volcano behind.
        new("chapter01", 1.18f, new(-6, 5, -34), new(4, 14, 40), 58, new(-.6f, .55f, -.55f), p =>
        {
            float wave = .16f * Sin(p.X * .9f + p.Z * 1.7f) + .12f * Sin(p.X * 1.9f - p.Z * .7f) + .3f * Noise(new(p.X * .3f, 0, p.Z * .5f)); var d = new Vector2((p.Y - wave) * .8f, 1.80f);
            float cliff = 46 + 7 * Noise(new(p.X * .05f, 0, 0)) + 2.2f * Rough(new(p.X * .28f, p.Y * .09f, 0)); d = Or(d, Box(p, new(0, 7, cliff + 100), new(300, 13 + 1.2f * Noise(new(p.X * .1f, 3, 0)), 100), .4f) * .8f, 2.98f);
            float r = Sqrt((p.X - 46) * (p.X - 46) + (p.Z - 330) * (p.Z - 330)); d = Or(d, (p.Y - (118 * Exp(-r * .0105f) - 8 + 9 * Ridge(p.X * .02f, p.Z * .02f) * Exp(-r * .004f) - 16 * Math.Clamp(1 - r / 13, 0, 1))) * .5f, 3.93f); for (int k = 0; k < 5; k++) d = Or(d, Ball(p, new(48 + k * 13, 116 + k * 6.5f, 330), 7 + k * 3.6f) + 4 * Rough(p * .10f), 4.93f);
            // A barque under bare yards, with a funnel.
            var q = Turn(p - new Vector3(-7, 0, 13), 1.05f); float bow = Math.Clamp((Abs(q.Z) - 5) / 8.5f, 0, 1), beam = 2.7f * (1 - bow * bow) * (.72f + .28f * Math.Clamp(q.Y / 2.6f, 0, 1)); float hull = Max(Abs(q.X) - beam, Max(-1 - q.Y, q.Y - 2.6f - .9f * bow * bow)) * .7f; hull = Max(hull, Abs(q.Z) - 13); d = Or(d, hull, 5.22f); d = Or(d, Box(q, new(0, 3.3f, -7.5f), new(1.6f, .9f, 2.2f), .1f), 6.7f); d = Or(d, Cone(q, new(0, 2.6f, -3.4f), 4.2f, .62f, .6f), 7.35f); d = Or(d, Rod(q, new(0, 3.4f, 12), new(0, 5.6f, 18.5f), .16f, .07f), 8.4f);
            foreach (var (z, high) in ((float, float)[])[(8.2f, 15.5f), (.8f, 17), (-8.8f, 13)]) { d = Or(d, Rod(q, new(0, 2, z), new(0, high, z - .6f), .20f, .06f), 8.4f); for (int y = 0; y < 3; y++) d = Or(d, Rod(q, new(-4.4f + y, 6.4f + y * 3.4f - (17 - high) * .5f, z), new(4.4f - y, 6.4f + y * 3.4f - (17 - high) * .5f, z), .085f), 9.4f); foreach (int s in (int[])[-1, 1]) { d = Or(d, Rod(q, new(s * 2.4f, 2.5f, z - 1.4f), new(0, high * .82f, z - .5f), .035f), 10.4f); d = Or(d, Rod(q, new(s * 2.4f, 2.5f, z + .8f), new(0, high * .82f, z - .5f), .035f), 10.4f); } }
            d = Or(d, Rod(q, new(0, 14.5f, 7.8f), new(0, 5.4f, 17.8f), .035f), 10.4f); d = Or(d, Rod(q, new(0, 16, .3f), new(0, 14.3f, 7.8f), .03f), 10.4f);
            for (int k = 0; k < 9; k++) { float x = -26 + k * 7.1f + 3 * Sin(k * 4f), z = -9 + 9.5f * Sin(k * 2.7f); if (Abs(x + 7) < 10 && z > 3) continue; d = Or(d, Box(Turn(p - new Vector3(x, .15f, z), k), default, new(1.9f + k % 3, .5f, 1.5f + k % 2), .2f) + .25f * Rough(p * .8f), 12.97f); }
            // The rowing boat with four men.
            var b = Turn(p - new Vector3(5.5f, .15f, -7), -1.0f); float side = .85f * Sqrt(Max(0, 1 - b.Z * b.Z / 9)); float boat = Max(Abs(b.Z) - 3, Max(Abs(b.X) - side, Max(-.2f - b.Y, b.Y - .62f))) * .7f; boat = Cut(boat, Max(Abs(b.X) - side + .14f, .12f - b.Y)); d = Or(d, boat, 13.45f); for (int k = 0; k < 3; k++) d = Or(d, Man(new Vector3(b.X, (b.Y + .42f), b.Z - 1.3f + k * 1.3f)), 14.4f); foreach (int s in (int[])[-1, 1]) d = Or(d, Rod(b, new(s * .5f, .85f, .1f), new(s * 3.1f, -.05f, -.6f), .035f, .05f), 15.4f); return d;
        }) { Far = 700, Haze = 420, Room = 3, Sky = u => u.Y < .5f ? .10f * Sheet.Noise(u.X * 4, u.Y * 14) : 0 },

        // The bore hole.
        new("chapter02", 1.12f, new(-7.5f, 2.6f, -9.5f), new(.9f, 2.9f, 0), 52, new(-.7f, .5f, -.35f), p =>
        {
            float h = .25f * Rough(new(p.X * .35f, 0, p.Z * .35f)) + .02f * Sin(p.X * 6 + 3 * Noise(new(p.X, 0, p.Z))) + 90 * Math.Clamp((p.Z - 90) / 200, 0, 1) * Ridge(p.X * .012f + 2, p.Z * .012f, 5); var d = new Vector2(Hill(p, h), p.Z > 60 ? 2.75f : 1.97f); d = Or(d, Derrick(p)); d = Or(d, Man(Turn(p - new Vector3(-1.9f, .1f, -.7f), 1.2f), .12f, .3f), 43.42f); d = Or(d, Man(Turn(p - new Vector3(1.6f, .1f, -1.6f), -.5f), .2f), 44.42f); d = Or(d, Sledge(Turn(p - new Vector3(-3.6f, .15f, 2.6f), .6f)));
            d = Or(d, Box(Turn(p - new Vector3(-3.6f, .75f, 2.6f), .6f), default, new(.33f, .28f, .8f), .05f), 45.5f); for (int k = 0; k < 4; k++) d = Or(d, Dog(Turn(p - new Vector3(-6.0f + k * .75f, .12f, 4.6f + (k % 2) * 1.0f), .6f + k * .3f), k % 2 == 1), 46.4f); for (int k = 0; k < 9; k++) d = Or(d, Egg(p, new(1.2f + Cos(k * 2.4f) * (.6f + .1f * k), .12f, 1.0f + Sin(k * 2.4f) * .8f), new(.32f, .24f, .28f)) + .08f * Rough(p * 5), 47.62f); return d;
        }) { Far = 500, Haze = 230, Room = 1 },

        // The cave of pillars and bones, from the foot of the shaft.
        new("chapter03", 1.15f, new(0, 1.5f, -6.5f), new(.3f, 1.75f, 4), 66, new(.15f, .9f, -.55f), p =>
        {
            float wall = 5.4f - Sqrt(p.X * p.X * .55f + (p.Y - 2.2f) * (p.Y - 2.2f) * 1.6f) - 1.3f * Rough(p * .55f) + Max(0, p.Z) * .04f; var d = new Vector2(Min(wall, (14 - p.Z) + 2 * Rough(p * .5f)) * .55f, 1.80f); d = Or(d, (p.Y + .45f - .55f * Rough(new(p.X * .8f, 0, p.Z * .8f))) * .6f, 2.80f);
            for (int k = 0; k < 26; k++) { float x = 5.2f * (Hash(k * 1.3f) - .5f) * 2, z = -2 + 13 * Hash(k * 2.7f + 1), l = .5f + 1.7f * Hash(k * 3.1f + 5); if (Abs(x) < .8f && z < 3) continue; d = Or(d, Cone(new(p.X, -p.Y, p.Z), new(x, -4.6f, z), 1.4f + l, .30f, .015f), 3.86f); if (k % 3 == 0) d = Or(d, Cone(p, new(x + .3f, -.2f, z), .5f + l * .5f, .28f, .03f), 3.86f); if (k % 7 == 2) d = Or(d, Soft(Cone(p, new(x, -.3f, z + 1), 2.6f, .5f, .16f), Cone(p, new(x, 2, z + 1), 3, .16f, .6f), .3f), 3.86f); }
            // Ribs, a long skull, shells.
            for (int k = 0; k < 9; k++) { var q = Turn(p - new Vector3(-1.5f + k * .36f, .1f, 1.2f + k * .10f), -.3f); float s = .95f - .05f * Abs(k - 3); d = Or(d, Max(Abs(Sqrt(q.Z * q.Z + (q.Y) * (q.Y)) - s) - .045f, Max(Abs(q.X) - .05f, -q.Y - .2f)), 4.95f); } d = Or(d, Rod(p, new(-1.9f, .98f, 1.0f), new(1.8f, .85f, 2.1f), .085f), 4.95f);
            var skull = Turn(p - new Vector3(-1.2f, .20f, -1.7f), 1.0f); float sk = Soft(Egg(skull, new(0, .12f, -.2f), new(.24f, .22f, .34f)), Rod(skull, new(0, .06f, .1f), new(0, .02f, .85f), .13f, .06f), .15f); sk = Cut(sk, Ball(skull, new(.16f, .2f, .0f), .10f)); sk = Cut(sk, Ball(skull, new(-.16f, .2f, .0f), .10f)); d = Or(d, sk, 5.95f);
            for (int k = 0; k < 24; k++) { float a = Hash(k * 5.3f) * 7, x = -2.8f + 5.6f * Hash(k * 1.9f), z = -3 + 5.5f * Hash(k * 4.1f), y = -.40f + .5f * Rough(new(x * .8f, 0, z * .8f)); var way = new Vector3(Cos(a), .15f, Sin(a)) * (.2f + .3f * Hash(k)); float bone = Soft(Rod(p, new Vector3(x, y, z) - way, new Vector3(x, y, z) + way, .032f), Min(Ball(p, new Vector3(x, y, z) - way, .055f), Ball(p, new Vector3(x, y, z) + way, .055f)), .05f); d = Or(d, bone, 6.95f); }
            d = Or(d, Man(Turn(p - new Vector3(1.55f, -.15f, .2f), -.55f), .12f, .4f), 7.35f); return d;
        }) { Far = 40, Haze = 26, Room = 1.1f, Dark = 1 },

        // Lake's camp in its last evening. Something lies on the sledge.
        new("chapter04", 1.15f, new(-5, 2.4f, -13.5f), new(1.4f, 5.4f, 10), 58, new(.8f, .34f, -.35f), p =>
        {
            float back = Math.Clamp((p.Z - 90) / 200, 0, 1); float h = .3f * Rough(new(p.X * .22f, 0, p.Z * .22f)) + .05f * Sin(p.X * 1.6f + p.Z * 3 + 4 * Noise(new(p.X * .3f, 0, p.Z * .3f))) + back * 260 * Peaks(p.X * 1.2f + 90, p.Z * 1.2f); var d = new Vector2(Hill(p, h) * (back > 0 ? .6f : 1), p.Z > 88 ? 1.55f : 2.97f);
            d = Or(d, Tent(Turn(p - new Vector3(-2.6f, .1f, 2.2f), .35f), 1)); d = Or(d, Tent(Turn(p - new Vector3(3.6f, .1f, 5.0f), -.15f), 2)); d = Or(d, Tent(Turn(p - new Vector3(-7.6f, .1f, 9), .1f), 3)); d = Or(d, Tent(Turn(p - new Vector3(9.5f, .1f, 11), -.3f), 4));
            var s = Turn(p - new Vector3(1.4f, .2f, -5.8f), 1.0f); d = Or(d, Sledge(s)); float thing = Egg(s, new(0, .62f, -.1f), new(.36f, .34f, 1.1f)) + .05f * Cos(5 * Atan2(s.X, s.Y - .62f)) + .02f * Sin(s.Z * 15 + s.X * 9); d = Or(d, thing * .8f, 48.62f); for (float z = -.8f; z < .9f; z += .55f) d = Or(d, Max(Abs(thing) - .018f, Abs(s.Z - z) - .02f), 49.2f);
            d = Or(d, Dog(Turn(p - new Vector3(-1.6f, .13f, -7.0f), .75f) / 1.05f, true) * 1.05f, 50.36f); d = Or(d, Man(Turn(p - new Vector3(-.1f, .15f, -2.6f), 2.6f), .1f, .1f), 51.36f); d = Or(d, Man(Turn(p - new Vector3(5.2f, .15f, 1.3f), 2.0f), .2f, .1f), 52.36f);
            d = Or(d, Rod(p, new(1.1f, 0, 9), new(1.1f, 9.2f, 9), .06f, .04f), 53.3f); d = Or(d, Rod(p, new(1.1f, 9, 9), new(-7.6f, 2.7f, 9), .014f), 53.3f); d = Or(d, Rod(p, new(1.1f, 9, 9), new(9.5f, 2.7f, 11), .014f), 53.3f); return d;
        }) { Far = 700, Haze = 520, Room = 1.2f, Sky = u => .16f + .45f * Pow(Sheet.Noise(u.X * 2.2f + u.Y * 1.5f, u.Y * 9), 1.4f) * Math.Clamp(1.1f - u.Y * 1.6f, 0, 1) },

        // The plane below a city that hangs in the sky upside down.
        new("chapter05", 1.15f, new(-19, 5.5f, 21), new(4, 8.5f, -8), 50, new(-.6f, .6f, .5f), p =>
        {
            var d = Plane(Lean(Turn(p - new Vector3(0, 2.4f, 0), .15f), .10f)); d = Or(d, (p.Y + 24 - 1.4f * Rough(new(p.X * .06f, 0, p.Z * .06f)) - 34 * Math.Clamp((-p.Z - 60) / 160, 0, 1) * Ridge(p.X * .02f, p.Z * .02f, 5)) * .5f, 2.97f);
            if (p.Z < -90) { var q = new Vector3(p.X, 118 + 8 * Sin(p.X * .03f) - p.Y, p.Z); var c = City(q * .8f, 4, 8, 62); d = Or(d, Max(c.X / .8f, Max(-170 - p.Z, p.Z + 104)) * .8f, c.Y); } else d.X = Min(d.X, p.Z + 90 + 2); return d;
        }) { Far = 420, Haze = 105, Room = 1.4f, Sky = u => u.Y > .1f ? .12f * Sheet.Noise(u.X * 3, u.Y * 22) : 0 },

        // Six mounds with five points.
        new("chapter06", 1.10f, new(-3.4f, 3.1f, -7.6f), new(.7f, 1.6f, 3), 58, new(.75f, .42f, .25f), p =>
        {
            float back = Math.Clamp((p.Z - 90) / 200, 0, 1); float h = .22f * Rough(new(p.X * .3f, 0, p.Z * .3f)) + .03f * Sin(p.X * 3 + p.Z * 5 + 4 * Noise(new(p.X * .5f, 0, p.Z * .5f))) + back * 230 * Peaks(p.X * 1.1f + 420, p.Z * 1.1f + 30); var d = new Vector2(Hill(p, h) * (back > 0 ? .6f : 1), p.Z > 88 ? 1.6f : 2.97f);
            for (int k = 0; k < 6; k++) { var c = new Vector3(-2.6f + (k % 3) * 2.9f + (k / 3) * .8f, .12f, -1.6f + (k / 3) * 3.6f + .3f * Sin(k * 2)); var q = Turn(p - c, k * .5f); float star = Star(new(q.X, 0, q.Z), 1.30f, .10f), rise = Math.Clamp(-star / .42f, 0, 1); rise = .62f * Sqrt(rise * (2 - rise)); d = Or(d, Max(star, q.Y - rise) * .5f + .025f * Rough(p * 5) - .012f, 3.96f); for (int dot = 0; dot < 14; dot++) { float a = dot * 2.4f, r = .11f * Sqrt(dot + .5f); d = Or(d, Ball(q, new(Cos(a) * r, .615f - r * .14f, Sin(a) * r), .024f), 4.1f); } }
            var t = Tent(Turn(p - new Vector3(8.5f, -.5f, 13), 1.0f), 5); d = Or(d, t); d = Or(d, Rod(p, new(3.9f, 0, 9), new(5.0f, 5.2f, 9.5f), .05f), 5.3f); d = Or(d, Rod(p, new(5.0f, 5.2f, 9.5f), new(6.2f, 2.0f, 8.6f), .02f), 5.3f); d = Or(d, Man(Turn(p - new Vector3(-1.9f, .15f, 6.6f), 2.9f), .02f, .02f), 6.35f); return d;
        }) { Far = 700, Haze = 480, Room = 1.1f, Sky = u => .07f },

        // Through the pass, past the mouths of caves.
        new("chapter07", 1.18f, new(-3, 44, -60), new(5, 62, 60), 62, new(-.8f, .5f, -.2f), p =>
        {
            float x = Abs(p.X - 5 * Sin(p.Z * .03f)), gap = Math.Clamp((x - 15) / 66, 0, 1); float h = 24 + 9 * Ridge(p.X * .03f, p.Z * .03f, 4) + 205 * Pow(gap, .85f) * (.42f + .9f * Ridge(p.X * .010f + (p.X > 0 ? 4 : 9), p.Z * .010f + 2.2f)); var d = new Vector2(Hill(p, h) * .5f, p.Y > 70 ? 1.52f : 2.80f);
            for (int k = 0; k < 9; k++) { int s = k % 2 == 0 ? 1 : -1; float z = -8 + k * 12, y = 46 + 16 * Hash(k * 3.3f), wide = 25 + 6 * Hash(k * 1.7f); var c = new Vector3(5 * Sin(z * .03f) + s * wide, y, z); d.X = Max(d.X, -(Max(Abs(p.X - c.X) - 13, Max(Abs(p.Z - z) - 3.3f, Abs(p.Y - y) - 3.6f)))); if (Abs(p.X - c.X) < 13 && Abs(p.Z - z) < 3.4f && Abs(p.Y - y) < 3.7f && d.X < .3f) d.Y = 3.06f; d = Or(d, Box(p, c + new Vector3(s * 3, 9.5f, 6), new(5, 3.4f, 3.2f)), 4.7f); }
            d = Or(d, Plane(Lean(p - new Vector3(1.5f, 60, -12), -.28f) / 1.0f)); return d;
        }) { Far = 420, Haze = 190, Room = 8, Sky = u => .30f * Math.Clamp(1 - u.Y * 1.6f, 0, 1) },

        // The dead city from its edge.
        new("chapter08", 1.15f, new(-13, 62, -92), new(4, 26, 40), 56, new(-.75f, .40f, -.3f), p =>
        {
            float ice = 4 + 2.4f * Rough(new(p.X * .05f, 0, p.Z * .05f)); var d = new Vector2((p.Y - ice) * .7f, 1.98f); d = Or(d, City(p + new Vector3(13, 0, 13), 1.7f, 9, 52));
            // A bridge from tower to tower.
            float arch = Max(Abs(p.Z + 6) - 2.4f, Max(p.Y - 27, 24 - p.Y - .012f * (p.X - 2) * (p.X - 2))); arch = Max(arch, Abs(p.X - 2) - 24); d = Or(d, arch * .8f, 59.66f); float back = Math.Clamp((p.Z - 330) / 200, 0, 1); d = Or(d, (p.Y - back * 260 * Peaks(p.X + 60, p.Z)) * .3f, 60.72f); return d;
        }) { Far = 800, Haze = 210, Room = 6, Sky = u => .05f },

        // One of them, as the walls show it.
        new("chapter09", 1.25f, new(.6f, 2.3f, -7.4f), new(0, 1.34f, 0), 29, new(-.65f, .6f, -.6f), p => Elder(Turn(p, .10f), 1, .30f)) { Far = 20, Haze = 90, Room = .55f, Fade = .04f },

        // The great tower from the foot of its ramp.
        new("chapter10", 1.2f, new(-11, 4.2f, -17), new(4, 9.5f, 9), 84, new(.35f, .9f, -.4f), p =>
        {
            float r = Sqrt(p.X * p.X + p.Z * p.Z), a = Atan2(p.X, p.Z); var d = new Vector2(Max(30 - r - .4f * Rough(p * .4f), p.Y - 62 + 6 * Noise(new(a * 3, 1, 0))) * .8f, 1.62f); if (p.Y > 63) d.X = Max(d.X, 1); d = Or(d, p.Y - .2f * Rough(p * .7f), 2.75f);
            // The ramp winds up the wall, and bands of carving follow it.
            float turn = (a + PI) / Tau, y = p.Y - (turn + 0) * 15, k = Round(y / 15); float ramp = Max(Abs(y - k * 15 - 0) - .9f, 24.6f - r); if (k >= 0 && k < 4) d = Or(d, ramp * .7f, 3.80f); if (k < 0) d = Or(d, Max(Abs(p.Y - turn * 15) - .9f, 24.6f - r) * .7f, 3.80f); float band = y - k * 15; if (d.X < .5f && d.Y < 2 && band is > 4 and < 8) { d.X -= .16f * Pow(Abs(Sin(a * 40) * Sin(band * 1.6f + 2 * Sin(a * 13))), .6f); d.Y = 4.62f; }
            // What they left: three sledges at the foot, under a tarpaulin.
            for (int s = 0; s < 3; s++) { var q = Turn(p - new Vector3(-4.2f + s * 1.9f, .15f, -7 + s * .8f), .5f + s * .15f); d = Or(d, Sledge(q)); d = Or(d, Egg(q, new(0, .60f, 0), new(.42f, .34f + .1f * (s % 2), 1.2f)) + .05f * Rough(q * 4) + .02f * Sin(q.Z * 13), 48.5f); } d = Or(d, Man(Turn(p - new Vector3(-6.3f, .1f, -5.6f), 1.2f), .1f, .3f), 49.3f); for (int s = 0; s < 14; s++) d = Or(d, Box(Turn(p - new Vector3(8 + 9 * (Hash(s * 1.7f) - .5f), .5f, 2 + 14 * (Hash(s * 2.9f) - .5f)), s), default, new(.9f + Hash(s), .5f, .8f), .1f), 50.6f); return d;
        }) { Far = 120, Haze = 75, Room = 2.4f },

        // Home, before the ice, by one who flew.
        new("chapter11", 1.12f, new(-10, 42, -46), new(6, 24, 60), 62, new(-.7f, .6f, -.1f), p =>
        {
            var d = new Vector2((p.Y - 1.5f * Rough(new(p.X * .1f, 0, p.Z * .1f))) * .7f, 1.93f); d = Or(d, City(p + new Vector3(7, 0, 9), 8.3f, 12, 60)); foreach (var (at, turn, big) in ((Vector3, float, float)[])[(new(-3, 34, -26), .4f, 1.6f), (new(17, 44, 6), 1.3f, 2.0f), (new(-24, 50, 30), 2.0f, 2.4f)]) { var e = Elder(Nod(Turn(p - at, turn), -.55f) / big, 1, .1f); d = Or(d, e.X * big, 70 + e.Y); } return d;
        }) { Far = 420, Haze = 130, Room = 6 },

        // A white bird, taller than the man beside it, without eyes.
        new("chapter12", 1.2f, new(.6f, 1.25f, -4.7f), new(.12f, 1.12f, 0), 40, new(-.7f, .5f, -.5f), p =>
        {
            var d = new Vector2(Bird(Turn(p - new Vector3(-.35f, 0, 0), 2.75f)), 1.98f); d = Or(d, Bird(Turn(p - new Vector3(1.35f, 0, 1.9f), 3.5f)), 1.98f); d = Or(d, Bird(Turn(p - new Vector3(-1.7f, 0, 3.0f), 2.2f)), 1.98f); d = Or(d, (p.Y - .05f * Rough(p * 1.2f)) * .8f, 2.72f);
            float r = Sqrt(p.X * p.X * .8f + (p.Y - .6f) * (p.Y - .6f)); d = Or(d, (3.3f - r - .35f * Rough(p * .9f)) * .7f, 3.45f); return d;
        }) { Far = 40, Haze = 34, Room = .9f },

        // What came out of the mist, as far as a hand would draw it.
        new("chapter13", 1.15f, new(.4f, 1.6f, -9), new(-.1f, 2.0f, 4), 58, new(.4f, .5f, -.75f), p =>
        {
            float r = Sqrt(p.X * p.X * .9f + (p.Y - 1.6f) * (p.Y - 1.6f)); var d = new Vector2((3.5f - r - .16f * Rough(p * 1.1f) - .10f * Max(0, Sin(p.Z * 1.6f) - .9f) * 10) * .7f, 1.72f); d = Or(d, (p.Y + .15f) * .8f, 2.78f);
            float body = Egg(p, new(0, 1.55f, 7.5f), new(3.3f, 3.0f, 4.6f)); for (int k = 0; k < 34; k++) { float a = Hash(k * 1.9f) * Tau, s = Sqrt(Hash(k * 3.7f)) * 2.6f, big = .22f + .55f * Hash(k * 5.1f); var c = new Vector3(Cos(a) * s, 1.55f + Sin(a) * s * .95f, 3.7f + s * s * .25f); body = Soft(body, Ball(p, c, big), .22f); } d = Or(d, body * .8f, 3.24f);
            for (int k = 0; k < 17; k++) { float a = Hash(k * 2.3f + 4) * Tau, s = Sqrt(Hash(k * 4.9f + 2)) * 2.4f, big = .10f + .15f * Hash(k * 6.1f); var c = new Vector3(Cos(a) * s, 1.55f + Sin(a) * s * .95f, 2.95f + s * s * .25f - .22f); d = Or(d, Ball(p, c, big), 4.98f); d = Or(d, Ball(p, c - new Vector3(0, 0, big * .82f), big * .36f), 5.02f); } for (int k = 0; k < 6; k++) { float a = k * 1.1f - .4f; d = Or(d, Rod(p, new(Cos(a) * 1.6f, 1.2f + Sin(a), 3.6f), new(Cos(a) * 2.7f, .3f + Sin(a) * 1.6f, .3f + k * .3f), .22f, .05f), 3.24f); } return d;
        }) { Far = 40, Haze = 60, Room = .8f, Loose = 2.6f },

        // What lay behind the violet mountains. He never finished it.
        new("chapter14", .95f, new(0, 60, -40), new(0, 120, 400), 60, new(.8f, .25f, .1f), p =>
        {
            float back = Math.Clamp((p.Z - 260) / 200, 0, 1); return new(Hill(p, 8 * Rough(new(p.X * .02f, 0, p.Z * .02f)) + back * 420 * Peaks(p.X * .8f + 700, p.Z * .8f + 200)) * .5f, p.Z > 250 ? 1.4f : 2.95f);
        }) { Far = 1200, Haze = 900, Room = 14, Loose = 4.5f, Sky = u => u.Y < .5f ? .25f * Sheet.Noise(u.X * 5, u.Y * 30) : 0 },

        // ---- Finds

        new("star", .82f, new(0, 3.1f, -2.4f), new(0, 0, .05f), 42, new(-.7f, .55f, -.2f), p => { var d = new Vector2(Star(p, 1.05f, .16f) + .015f * Rough(p * 7), 1.66f); for (int k = 0; k < 40; k++) { float a = k * 2.39996f, r = .085f * Sqrt(k + .5f); if (r > .5f) break; d.X = Cut(d.X, Ball(p, new(Cos(a) * r, .17f, Sin(a) * r), .032f)); } d = Or(d, p.Y + .1f, 2.99f); return d; }) { Far = 20, Room = .35f, Fade = .06f },
        new("print", .75f, new(0, 3.0f, -2.2f), new(0, 0, 0), 46, new(-.8f, .38f, .1f), p => { float slab = Box(p, new(0, -.2f, 0), new(1.35f, .2f, .92f), .03f) + .10f * Rough(p * 1.6f) - .05f; float a = Atan2(p.X, p.Z + .62f), r = Sqrt(p.X * p.X + (p.Z + .62f) * (p.Z + .62f)); if (Abs(a) < .50f && r is > .12f and < 1.22f) slab += .06f * (.5f + .5f * Cos(a * 38)) * Math.Clamp((.50f - Abs(a)) * 14, 0, 1) * Math.Clamp((1.22f - r) * 10, 0, 1); var d = new Vector2(slab * .7f, 1.60f); return Or(d, p.Y + .4f, 2.99f); }) { Far = 20, Room = .35f, Fade = .06f },
        // A man on a table, from straight above, laid out like a star. Outlines only: whoever drew this saw no light and no skin, only where he ends.
        new("man", 1.0f, new(0, 4.6f, -.1f), new(0, 0, .02f), 25.5f, new(-.6f, .7f, .3f), p => Or(new Vector2(Man(p), 1.8f), p.Y + .16f, 2.99f)) { Far = 20, Lines = true, Fade = .0f, Loose = .15f },
        new("juno", 1.0f, new(-1.0f, .72f, 1.75f), new(0, .47f, 0), 34, new(-.6f, .6f, .5f), p => Or(new Vector2(Dog(p, true) + .006f * Noise(p * 60), 1.55f), (p.Y - .02f * Rough(p * 3)) * .8f, 2.99f)) { Far = 12, Room = .25f, Fade = .07f },
        new("sledge", .55f, new(-3.2f, 1.9f, -3.4f), new(0, .15f, 0), 34, new(-.6f, .7f, -.2f), p => Or(Sledge(p), (p.Y - .03f * Rough(p * 2)) * .8f, 1.98f)) { Far = 20, Room = .5f, Fade = .06f },
        new("plane", .55f, new(-15, 6.5f, 19), new(0, .1f, 0), 38, new(-.5f, .7f, .4f), p => Plane(p)) { Far = 60, Room = 1.2f, Fade = .03f },
    ];
}
