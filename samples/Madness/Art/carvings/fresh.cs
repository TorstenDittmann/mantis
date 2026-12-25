#!/usr/bin/env dotnet
// Carve the three newest panels of the deep: birds, a plane seen from below, and two men with a light. Whoever carves here has only watched.
// Usage: dotnet run -c Release --file samples/Madness/Art/carvings/fresh.cs -- [--look OUT.png]     Without --look it writes fresh.glb.
// Few lines, each as wide as a hand and as deep as a finger, so that one torch shows them from three metres. Everything is in metres, and 0 is the wall.
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using static Tools;

var walls = new Panel[3]; Parallel.For(0, 3, i => { var wall = new Panel(i * 31 + 7); switch (i) { case 0: Pictures.Birds(wall); break; case 1: Pictures.Plane(wall); break; default: Pictures.Men(wall); break; } wall.Finish(); walls[i] = wall; });
if (Array.IndexOf(args, "--look") is >= 0 and var at) { Look(args[at + 1]); return; }
int W = Panel.W, T = Panel.T; var slope = new byte[W * T * 3 * 4]; var data = new byte[W / 2 * (T * 3 / 2) * 4];
Parallel.For(0, T * 3, j =>
{
    var wall = walls[j / T]; int y = T - 1 - j % T; for (int x = 0; x < W; x++)
    {
        var n = wall.Normal(x, y); int o = (j * W + x) * 4; slope[o] = (byte)(n.X * 127.5f + 127.5f); slope[o + 1] = (byte)(n.Y * 127.5f + 127.5f); slope[o + 2] = (byte)(n.Z * 127.5f + 127.5f); slope[o + 3] = 255; if ((x & 1) == 1 || (j & 1) == 1) continue;
        int q = (j / 2 * (W / 2) + x / 2) * 4, i = y * W + x; data[q] = (byte)Math.Clamp((wall.Z[i] / .06f + 1) * 240, 0, 255); data[q + 1] = (byte)(wall.Open[i] * 255); data[q + 2] = (byte)(Math.Clamp(wall.Fresh[i], 0, 1) * 255); data[q + 3] = 255;
    }
});
File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Here())!, "fresh.glb"), Glb.Swatch("fresh", Png.Write(W, T * 3, slope), Png.Write(W / 2, T * 3 / 2, data)));
static string Here([CallerFilePath] string path = "") => path;

void Look(string path)
{
    // Low light from the left, as of somebody who comes down the tunnel.
    int k = 2, w = Panel.W / k, t = Panel.T / k; var o = new byte[w * 3 * t * 4]; var sun = Vector3.Normalize(new(-.75f, .25f, .55f));
    Parallel.For(0, t, y => { for (int x = 0; x < w * 3; x++) { var wall = walls[x / w]; int u = x % w * k, v = (t - 1 - y) * k, i = v * Panel.W + u; float lit = MathF.Max(0, Vector3.Dot(wall.Normal(u, v), sun)) * wall.Open[i]; float tone = Mix(.22f, .80f, Math.Clamp(wall.Fresh[i], 0, 1)); byte c = (byte)(255 * MathF.Pow(Math.Clamp(tone * (lit * 1.3f + .05f), 0, 1), 1 / 2.2f)); int q = (y * w * 3 + x) * 4; o[q] = o[q + 1] = o[q + 2] = c; o[q + 3] = 255; } });
    File.WriteAllBytes(path, Png.Write(w * 3, t, o));
}

static class Tools
{
    public static float Mix(float a, float b, float t) => a + (b - a) * t; public static float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public static float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263) + (uint)s * 2147483647u; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }
    public static float Noise(float x, float y, int s) { int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return Mix(Mix(Hash(i, j, s), Hash(i + 1, j, s), u), Mix(Hash(i, j + 1, s), Hash(i + 1, j + 1, s), u), v); }
    public static float Rough(float x, float y, int s, int n = 4) { float sum = 0, a = .5f; for (int i = 0; i < n; i++) { sum += a * (Noise(x, y, s + i) - .5f); x *= 2.03f; y *= 2.03f; a *= .5f; } return sum; }
}

/// <summary>A piece of wall, 2.4 metres wide and 1.5 high.</summary>
sealed class Panel(int seed)
{
    public const int S = 800, W = (int)(2.4f * S), T = (int)(1.5f * S);
    public readonly float[] Z = new float[W * T], Fresh = new float[W * T]; public float[] Open = []; private int _strokes;

    /// <summary>One stroke through points with a width at each: x, y and half the width. It goes down in bites, as something does that has no chisel.</summary>
    public void Cut(float deep, params Vector3[] path) => Cut(deep, 1, path);
    /// <param name="white">How newly broken the stone in it looks.</param>
    public void Cut(float deep, float white, params Vector3[] path)
    {
        int own = seed * 100 + _strokes++; var p = Curve(path); int n = p.Length - 1; var far = new float[n + 1]; for (int i = 0; i < n; i++) far[i + 1] = far[i] + new Vector2(p[i + 1].X - p[i].X, p[i + 1].Y - p[i].Y).Length();
        float most = p.Max(q => q.Z) * 1.7f + .02f; int x0 = Math.Max(0, (int)((p.Min(q => q.X) - most) * S)), x1 = Math.Min(W - 1, (int)((p.Max(q => q.X) + most) * S)), y0 = Math.Max(0, (int)((p.Min(q => q.Y) - most) * S)), y1 = Math.Min(T - 1, (int)((p.Max(q => q.Y) + most) * S));
        Parallel.For(y0, y1 + 1, y =>
        {
            for (int x = x0; x <= x1; x++)
            {
                float u = (x + .5f) / S, v = (y + .5f) / S, best = 9, along = 0, wide = 0; if (n == 0) { best = MathF.Sqrt((u - p[0].X) * (u - p[0].X) + (v - p[0].Y) * (v - p[0].Y)) / p[0].Z; wide = p[0].Z; }
                for (int i = 0; i < n; i++) { float ex = p[i + 1].X - p[i].X, ey = p[i + 1].Y - p[i].Y, l = ex * ex + ey * ey, t = l < 1e-9f ? 0 : Math.Clamp(((u - p[i].X) * ex + (v - p[i].Y) * ey) / l, 0, 1), dx = u - p[i].X - ex * t, dy = v - p[i].Y - ey * t, r = Mix(p[i].Z, p[i + 1].Z, t), d = MathF.Sqrt(dx * dx + dy * dy) / r; if (d < best) { best = d; along = Mix(far[i], far[i + 1], t); wide = r; } }
                // The edge wanders, and has broken out where a bite was too greedy.
                float edge = best * (1 + .16f * Rough(u * 22, v * 22, own, 3) * MathF.Min(1, .03f / wide + .4f) * 2); if (edge > 1.6f) continue; float bite = along / .034f + .5f * Rough(u * 9, v * 9, own + 9, 2), dip = 1 - MathF.Abs(bite - MathF.Floor(bite) - .5f) * 2;
                float floor = deep * (.80f + .20f * dip) + Rough(u * 34, v * 34, own + 20, 4) * .010f * MathF.Min(1, wide / .05f), side = 1 - Step(MathF.Max(.25f, 1 - .020f / wide), 1, edge); int k = y * W + x; float z = -floor * side;
                float chip = Step(.08f, .16f, Rough(u * 30, v * 30, own + 40, 3)) * (1 - Step(1, 1.45f, edge)); z = MathF.Min(z, -chip * .006f); if (z < Z[k]) Z[k] = z; Fresh[k] = MathF.Max(Fresh[k], MathF.Max(side, chip * .9f) * white);
            }
        });
    }
    /// <summary>Ground that is ready to be carved: bruised with a thousand small blows.</summary>
    public void Peck(Vector2 low, Vector2 high, float much)
    {
        Parallel.For((int)(low.Y * S), (int)(high.Y * S), y => { for (int x = (int)(low.X * S); x < (int)(high.X * S); x++)
        {
            float u = (x + .5f) / S, v = (y + .5f) / S, inside = MathF.Min(MathF.Min(u - low.X, high.X - u), MathF.Min(v - low.Y, high.Y - v)) + Rough(u * 7, v * 7, seed + 60, 3) * .16f, here = Step(0, .10f, inside) * much; if (here <= 0) continue; float best = 9; var c = new Vector2(u, v) * 62; int i = (int)c.X, j = (int)c.Y; float kind = 0;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { float d = (c - new Vector2(i + a + .5f + .8f * (Hash(i + a, j + b, seed) - .5f), j + b + .5f + .8f * (Hash(i + a, j + b, seed + 1) - .5f))).Length() / (.35f + .4f * Hash(i + a, j + b, seed + 2)); if (d < best) { best = d; kind = Hash(i + a, j + b, seed + 3); } }
            if (kind > here) continue; float pit = 1 - Step(.2f, 1, best); int k = y * W + x; Z[k] -= pit * .0045f; Fresh[k] = MathF.Max(Fresh[k], pit * .30f);
        } });
    }
    public void Finish()
    {
        Parallel.For(0, T, y => { for (int x = 0; x < W; x++) { float u = (x + .5f) / S, v = (y + .5f) / S; Z[y * W + x] += Rough(u * 2.3f, v * 2.3f, seed + 70, 3) * .009f + Rough(u * 70, v * 70, seed + 75, 3) * .0012f - .002f; } });
        const int q = 4; int w = W / q, h = T / q; var o = new float[w * h]; Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { float at = Z[y * q * W + x * q] * S / q, sum = 0; for (int k = 0; k < 12; k++) { var (s, c) = MathF.SinCos(k * MathF.PI / 6 + Hash(x & 3, y & 3, 1) * .5f); float up = 0; for (float l = 1.4f; l < 44; l *= 1.4f) { int X = Math.Clamp((int)(x + c * l), 0, w - 1), Y = Math.Clamp((int)(y + s * l), 0, h - 1); up = MathF.Max(up, (Z[Y * q * W + X * q] * S / q - at) / l); } sum += 1 - up / MathF.Sqrt(1 + up * up); } o[y * w + x] = sum / 12; } });
        Open = new float[W * T]; Parallel.For(0, T, y => { for (int x = 0; x < W; x++) { float fx = Math.Clamp((x + .5f) / q - .5f, 0, w - 1.01f), fy = Math.Clamp((y + .5f) / q - .5f, 0, h - 1.01f); int i = (int)fx, j = (int)fy; fx -= i; fy -= j; Open[y * W + x] = Mix(Mix(o[j * w + i], o[j * w + i + 1], fx), Mix(o[j * w + w + i], o[j * w + w + i + 1], fx), fy); } });
    }
    public Vector3 Normal(int x, int y) => Vector3.Normalize(new((At(x - 1, y) - At(x + 1, y)) * S / 2, (At(x, y - 1) - At(x, y + 1)) * S / 2, 1)); private float At(int x, int y) => Z[Math.Clamp(y, 0, T - 1) * W + Math.Clamp(x, 0, W - 1)];
    private static Vector3[] Curve(Vector3[] p)
    {
        if (p.Length < 3) return p; var o = new List<Vector3>(); for (int i = 0; i + 1 < p.Length; i++) { Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; for (int k = 0; k < 6; k++) { float t = k / 6f; var m = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); o.Add(m with { Z = Mix(b.Z, c.Z, t) }); } } o.Add(p[^1]); return [.. o];
    }
}

static class Pictures
{
    private static Vector3 P(float x, float y, float r) => new(x, y, r);
    private const float Line = .020f, Deep = .042f;

    // The frame that the old ones drew around every picture. This it has learned.
    private static void Frame(Panel w, float left = .07f, float right = 2.33f) { Vector3[] Bent(float x0, float y0, float x1, float y1) => [.. Enumerable.Range(0, 9).Select(i => { float t = i / 8f, off = Rough(t * 3 + x0 * 7, y0 * 5 + x1, 5, 2) * .030f * MathF.Sin(t * MathF.PI); return P(Mix(x0, x1, t) + off * MathF.Abs(y1 - y0), Mix(y0, y1, t) + off * MathF.Abs(x1 - x0), .010f + .004f * MathF.Sin(t * 9 + x0)); })];
        w.Cut(.017f, .35f, Bent(left, .08f, right, .070f)); w.Cut(.017f, .35f, Bent(left, 1.42f, right, 1.43f)); w.Cut(.017f, .35f, Bent(left, .08f, left, 1.42f)); w.Cut(.017f, .35f, Bent(right, .070f, right, 1.43f)); }

    /// <summary>It has seen them every day of its life, and cannot do it. It has no idea how many legs belong to a bird.</summary>
    public static void Birds(Panel w)
    {
        Frame(w); Bird(w, .47f, 1.0f, 1, 2, 1); Bird(w, 1.18f, 1.12f, -1, 3, 1); Bird(w, 1.86f, .84f, 1, 2, 2);
    }
    private static void Bird(Panel w, float x, float tall, int way, int feet, int wings)
    {
        float y = .20f; w.Cut(Deep, P(x - .01f * way, y + .10f * tall, .06f * tall), P(x - .02f * way, y + .32f * tall, .155f * tall), P(x, y + .56f * tall, .135f * tall), P(x + .015f * way, y + .74f * tall, .065f * tall), P(x + .03f * way, y + .90f * tall, .080f * tall));
        w.Cut(Deep * .8f, P(x + .09f * way * tall, y + .91f * tall, .028f), P(x + .26f * way * tall, y + .885f * tall, .011f));
        for (int i = 0; i < feet; i++) { float f = (i - (feet - 1) / 2f) * .13f; w.Cut(Deep * .8f, P(x + f * .5f, y + .07f * tall, Line), P(x + f, y - .025f, Line * .9f), P(x + f + .07f * way, y - .045f, Line * .7f)); }
        foreach (int side in (int[])[-1, 1]) for (int k = 0; k < (side == way ? wings : 1); k++) w.Cut(Deep * .8f, P(x + side * .125f * tall, y + (.62f - k * .20f) * tall, Line), P(x + side * .235f * tall, y + (.47f - k * .20f) * tall, Line * 1.15f), P(x + side * .275f * tall, y + (.28f - k * .17f) * tall, Line * .7f));
    }

    /// <summary>What flew over the mountains. It has wings, so it has feathers, and where its face is there is a star.</summary>
    public static void Plane(Panel w)
    {
        Frame(w); w.Cut(Deep, P(1.2f, .30f, .030f), P(1.2f, .62f, .062f), P(1.2f, .98f, .082f), P(1.2f, 1.12f, .060f));
        w.Cut(Deep, P(.20f, .855f, .050f), P(.70f, .905f, .082f), P(1.2f, .925f, .092f), P(1.70f, .905f, .082f), P(2.20f, .855f, .050f)); w.Cut(Deep, P(.90f, .335f, .030f), P(1.2f, .365f, .046f), P(1.50f, .335f, .030f));
        foreach (int side in (int[])[-1, 1]) { w.Cut(Deep * .8f, P(1.2f + side * .22f, .62f, Line * .8f), P(1.2f + side * .22f, 1.13f, Line * .8f)); for (int i = 0; i < 4; i++) { float x = 1.2f + side * (.40f + i * .17f); w.Cut(Deep * .7f, P(x, .84f, Line * .85f), P(x + side * .05f, .69f + i * .012f, Line * .55f)); } }
        // The thing in front that cannot be seen because it turns.
        const float R = .118f; var mid = new Vector2(1.2f, 1.275f); w.Cut(Deep * .7f, [.. Enumerable.Range(0, 13).Select(i => { var (s, c) = MathF.SinCos(i * MathF.Tau / 12); return P(mid.X + s * R, mid.Y + c * R, .013f); })]); for (int i = 0; i < 5; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / 5); w.Cut(Deep * .7f, P(mid.X, mid.Y, .017f), P(mid.X + s * R * .78f, mid.Y + c * R * .78f, .007f)); }
    }

    /// <summary>Two with two legs each go down a tunnel, and one holds a light. Behind them the ground is ready, and empty.</summary>
    public static void Men(Panel w)
    {
        Frame(w); w.Peck(new(.10f, .11f), new(.98f, 1.39f), .34f);
        // The tunnel begins where they are, and it goes down. Its lines stop in the air.
        w.Cut(Deep * .75f, P(1.00f, .30f, .010f), P(1.10f, .29f, Line), P(1.75f, .235f, Line), P(2.31f, .17f, Line)); w.Cut(Deep * .75f, P(1.10f, 1.355f, .008f), P(1.22f, 1.36f, Line * .9f), P(1.80f, 1.325f, Line), P(2.31f, 1.27f, Line));
        Man(w, 1.30f, .30f, .96f, false); Man(w, 1.83f, .25f, .88f, true);
    }
    private static void Man(Panel w, float x, float y, float tall, bool light)
    {
        w.Cut(Deep, P(x - .015f, y + .42f * tall, .070f), P(x, y + .58f * tall, .092f), P(x + .012f, y + .72f * tall, .086f)); w.Cut(Deep, P(x + .035f, y + .915f * tall, .080f));
        // A step: one leg far before the other.
        w.Cut(Deep, P(x - .02f, y + .42f * tall, .044f), P(x + .055f, y + .24f * tall, .038f), P(x + .105f, y + .045f, .030f), P(x + .165f, y + .035f, .018f)); w.Cut(Deep, P(x - .02f, y + .42f * tall, .044f), P(x - .070f, y + .23f * tall, .038f), P(x - .145f, y + .050f, .030f), P(x - .095f, y + .035f, .018f));
        if (!light) { w.Cut(Deep * .9f, P(x + .01f, y + .74f * tall, .024f), P(x + .105f, y + .58f * tall, .026f), P(x + .155f, y + .48f * tall, .017f)); w.Cut(Deep * .9f, P(x - .02f, y + .74f * tall, .024f), P(x - .105f, y + .58f * tall, .026f), P(x - .120f, y + .43f * tall, .017f)); return; }
        w.Cut(Deep * .9f, P(x + .01f, y + .73f * tall, .024f), P(x + .105f, y + .64f * tall, .026f), P(x + .20f, y + .68f * tall, .019f)); w.Cut(Deep * .9f, P(x - .02f, y + .74f * tall, .024f), P(x - .10f, y + .58f * tall, .026f), P(x - .105f, y + .44f * tall, .017f));
        // The light: a hole, and what comes out of it.
        w.Cut(.05f, P(x + .235f, y + .69f * tall, .034f)); for (int i = -1; i <= 1; i++) { var (s, c) = MathF.SinCos(i * .34f - .07f); w.Cut(Deep * .7f, P(x + .245f + c * .060f, y + .69f * tall + s * .060f, .010f), P(x + .245f + c * .245f, y + .69f * tall + s * .245f, .019f)); }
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
