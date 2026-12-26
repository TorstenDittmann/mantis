#!/usr/bin/env dotnet
// The icon of the game: a five-pointed stone of the makers with an eye on each arm, on black slate, as somebody finds it with a lantern. It writes Ship/icon.png.
// Usage: dotnet run samples/Madness/Art/icon.cs
#:property PublishAot=false
#:include ../../../tools/Support/Png.cs
#:include ../../../tools/Support/Zip.cs
using System.Numerics;
using Mantis.Tools;

const int N = 1024, S = 2, M = N * S; const float Margin = 100f / N, Corner = 185f / N, Size = .340f, Lean = .10f;
var high = new float[M * M]; var stone = new float[M * M];
Parallel.For(0, M, y => { for (int x = 0; x < M; x++) { var p = new Vector2((x + .5f) / M - .5f, .508f - (y + .5f) / M) / Size; float star = Star(p), slab = Slab(p); high[y * M + x] = MathF.Max(star, slab); stone[y * M + x] = Math.Clamp((star - slab) * 60, 0, 1); } });
var lamp = new Vector3(-.62f, .70f, .62f); var picture = new Vector3[M * M];
Parallel.For(0, M, y =>
{
    for (int x = 0; x < M; x++)
    {
        float H(int i, int j) => high[Math.Clamp(j, 0, M - 1) * M + Math.Clamp(i, 0, M - 1)]; const float Step = 1f / (M * Size); float h = H(x, y); var at = new Vector3(((x + .5f) / M - .5f) / Size, (.508f - (y + .5f) / M) / Size, h);
        var n = Vector3.Normalize(new(H(x - 2, y) - H(x + 2, y), H(x, y + 2) - H(x, y - 2), 4 * Step)); var to = lamp * 1.45f - at; float far = to.Length(); to /= far;
        // Whatever stands between a point and the lantern takes its light, softly at the edge.
        float light = 1; for (float t = .012f; t < 1.1f; t += .010f + t * .03f) { var q = at + to * t; if (q.Z > .75f) break; float over = H((int)((q.X * Size + .5f) * M), (int)((.508f - q.Y * Size) * M)) - q.Z; light = MathF.Min(light, 1 - Math.Clamp(over / (.012f + t * .10f) + .35f, 0, 1)); }
        // Corners get less of the sky.
        float open = 0; for (int k = 0; k < 24; k++) { float a = k * 2.399f, r = .02f + .20f * k / 24; open += Math.Clamp(1 - (H(x + (int)(MathF.Cos(a) * r * Size * M), y + (int)(MathF.Sin(a) * r * Size * M)) - h) / r * 1.3f, 0, 1); } open /= 24;
        float s = stone[y * M + x], vein = Noise(new(at.X * 3 + 3 * Noise(new(at.X * 1.3f, at.Y * 5), 3), at.Y * 9), 4); var tone = Vector3.Lerp(new Vector3(.017f, .024f, .030f) * (1 + .5f * vein), new Vector3(.40f, .47f, .40f) * (1 + .32f * vein), s);
        var eye = new Vector3(0, 0, 1); var half = Vector3.Normalize(to + eye); float shine = MathF.Pow(MathF.Max(0, Vector3.Dot(n, half)), 26) * (.03f + .18f * s);
        float day = MathF.Max(0, Vector3.Dot(n, to)) * light * 2.5f / (far * far * far) * 1.35f; picture[y * M + x] = tone * (new Vector3(1.55f, 1.16f, .74f) * day * 1.5f + new Vector3(.16f, .30f, .40f) * open * open * (.55f + .45f * n.Y)) + new Vector3(1.4f, 1.1f, .8f) * shine * light * 1.4f / far;
    }
});
var rgba = new byte[N * N * 4];
Parallel.For(0, N, y =>
{
    for (int x = 0; x < N; x++)
    {
        var sum = Vector3.Zero; float cover = 0;
        for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { sum += picture[(y * S + j) * M + x * S + i]; var p = Vector2.Abs(new Vector2(x + (i + .5f) / S, y + (j + .5f) / S) / N - new Vector2(.5f)); var q = Vector2.Max(p - new Vector2(.5f - Margin - Corner), Vector2.Zero); cover += Math.Clamp(.5f + (Corner - MathF.Pow(MathF.Pow(q.X, 2.4f) + MathF.Pow(q.Y, 2.4f), 1 / 2.4f)) * N, 0, 1); }
        sum /= S * S; var c = Vector3.One - new Vector3(MathF.Exp(-sum.X * 1.5f), MathF.Exp(-sum.Y * 1.5f), MathF.Exp(-sum.Z * 1.5f)); int o = (y * N + x) * 4;
        for (int k = 0; k < 3; k++) rgba[o + k] = (byte)MathF.Round(255 * MathF.Pow(c[k], 1 / 2.2f)); rgba[o + 3] = (byte)MathF.Round(255 * cover / (S * S)); if (rgba[o + 3] == 0) rgba[o] = rgba[o + 1] = rgba[o + 2] = 0;
    }
});
string path = Path.Combine(Path.GetDirectoryName(Here())!, "../Ship/icon.png"); File.WriteAllBytes(path, Png.Write(new(N, N, 4, rgba))); Console.WriteLine($"{Path.GetFullPath(path)} {new FileInfo(path).Length / 1024} KB");

static string Here([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;
static float Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 8388607.5f - 1; }
static float Value(Vector2 p) { int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y); float u = p.X - x, v = p.Y - y; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return float.Lerp(float.Lerp(Hash(x, y), Hash(x + 1, y), u), float.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), u), v); }
static float Noise(Vector2 p, int octaves) { float sum = 0, much = .5f; for (int i = 0; i < octaves; i++) { sum += Value(p) * much; much *= .5f; p = p * 2.03f + new Vector2(17.1f, 9.7f); } return sum; }
static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
// Slate that was split by hand: layers with broken edges.
static float Slab(Vector2 p) { float n = Noise(new(p.X * .7f + p.Y * .3f + 5, p.Y * 1.1f), 6) * 2.6f, f = n - MathF.Floor(n); return (MathF.Floor(n) + Smooth(.0f, .16f, f)) * .045f + .012f * Noise(p * 11, 4) - .02f; }
// The stone: straight arms with a tip that is cut off, a mouth with five sides, and an eye with six sides on each arm. All of it is cut with a flat iron, so it has edges.
static float Star(Vector2 p)
{
    float a = MathF.Atan2(p.X, p.Y) - Lean, part = MathF.Round(a / (MathF.Tau / 5)), off = a - part * MathF.Tau / 5, d = p.Length(), along = d * MathF.Cos(off), across = d * MathF.Sin(off), side = MathF.Abs(across), rim = MathF.Min((.43f - .25f * along - side) * .97f, 1 - along);
    rim -= .012f + .020f * MathF.Max(0, Noise(p * 7 + new Vector2(part * 3, 1), 3)); if (rim < 0) return -1;
    float high = .10f + MathF.Min(rim * 2.2f, .13f + rim * .42f); foreach (float cut in (ReadOnlySpan<float>)[.385f, .455f]) high -= MathF.Max(0, .020f - MathF.Abs(along - cut)) * 1.7f;
    if (along < .300f) high = MathF.Max(high, .38f - MathF.Max(0, along - .280f) * 6); if (along < .245f) high = MathF.Max(.27f, .38f - (.245f - along) * 6); if (along < .180f) high = MathF.Max(.27f - (.180f - along) * 5, .04f);
    if (along is < .200f and > .03f) high = MathF.Max(high, .31f - side * 6.5f / (.15f + along * 5) * .30f - (.200f - along) * .7f);
    float to = along - .715f, eye = MathF.Max(MathF.Abs(to), MathF.Abs(to) * .5f + side * .866f); if (eye < .185f) high = MathF.Max(high, .31f); if (eye < .165f) high = MathF.Max(.12f, .31f - (.165f - eye) * 5); if (eye < .122f) high = .12f + MathF.Sqrt(MathF.Max(0, .122f * .122f - eye * eye)) * 1.25f + (to > .010f ? .030f : 0);
    return high + .006f * MathF.Abs((along * 21 + across * 7 + part * .37f + 50) % 1 - .5f) + .010f * Noise(p * 9, 4);
}
