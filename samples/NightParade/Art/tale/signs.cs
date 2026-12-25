#!/usr/bin/env dotnet
// Paint the small signs of the scroll that have no model to be drawn from: prints, a bitten cucumber, a tally.
// Usage: dotnet run -c Release --file samples/NightParade/Art/tale/signs.cs -- samples/NightParade/Art/tale/pictures
#:property PublishAot=false
#:property ExperimentalFileBasedProgramEnableIncludeDirective=true
#:include ../../../../tools/Support/Zip.cs
#:include ../../../../tools/Support/Png.cs
using Mantis.Tools;

float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 16777216f; }
float Noise(float x, float y, int s) { int a = (int)MathF.Floor(x), b = (int)MathF.Floor(y); float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (Hash(a, b, s) * (1 - u) + Hash(a + 1, b, s) * u) * (1 - v) + (Hash(a, b + 1, s) * (1 - u) + Hash(a + 1, b + 1, s) * u) * v; }
float Cloud(float x, float y, int s) => Noise(x, y, s) * .55f + Noise(x * 2.1f, y * 2.1f, s + 1) * .3f + Noise(x * 4.3f, y * 4.3f, s + 2) * .15f;
float Step(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

Sheet Paint(string name, int wide, int high, Action<Sheet> paint) { var s = new Sheet(wide, high); paint(s); var o = new byte[wide * high * 4]; for (int i = 0; i < wide * high; i++) { float k = Math.Clamp(s.Ink[i], 0, 1), r = Math.Clamp(s.Red[i], 0, 1), under = r * .75f, cover = 1 - (1 - k) * (1 - under), share = cover > .001f ? k / cover : 0; o[i * 4] = (byte)(255 * (share * .075f + (1 - share) * .72f)); o[i * 4 + 1] = (byte)(255 * (share * .06f + (1 - share) * .17f)); o[i * 4 + 2] = (byte)(255 * (share * .055f + (1 - share) * .10f)); o[i * 4 + 3] = (byte)(255 * cover); } 
    // Only as much air as the brush needs, so that it stands large on the paper.
    int l = wide, r2 = 0, t = high, b = 0; for (int i = 0; i < wide * high; i++) if (o[i * 4 + 3] > 40) { l = Math.Min(l, i % wide); r2 = Math.Max(r2, i % wide); t = Math.Min(t, i / wide); b = Math.Max(b, i / wide); } l = Math.Max(0, l - 4); t = Math.Max(0, t - 4); int cw = Math.Min(wide, r2 + 5) - l, ch = Math.Min(high, b + 5) - t; var cut = new byte[cw * ch * 4]; for (int y = 0; y < ch; y++) Array.Copy(o, ((t + y) * wide + l) * 4, cut, y * cw * 4, cw * 4);
    File.WriteAllBytes(Path.Combine(args[0], name + ".png"), Png.Write(new(cw, ch, 4, cut))); Console.WriteLine(name); return s; }

// One pull of the brush through some points. It swells and thins between the widths, and runs dry towards its end.
void Pull(Sheet s, (float X, float Y, float R)[] through, float wet = .8f, float strong = .92f, bool red = false, int seed = 1)
{
    var line = new List<(float X, float Y, float R, float T)>(); int n = through.Length;
    for (int i = 0; i + 1 < n; i++) { var a = through[Math.Max(0, i - 1)]; var b = through[i]; var c = through[i + 1]; var d = through[Math.Min(n - 1, i + 2)]; for (int k = 0; k < 24; k++) { float t = k / 24f, u = t * t, v = u * t; float C(float p, float q, float r, float w) => .5f * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - w) * u + (3 * q - p - 3 * r + w) * v); line.Add((C(a.X, b.X, c.X, d.X), C(a.Y, b.Y, c.Y, d.Y), Math.Max(.4f, C(a.R, b.R, c.R, d.R)), (i + t) / (n - 1))); } }
    var last = through[^1]; line.Add((last.X, last.Y, Math.Max(.4f, last.R), 1)); var layer = red ? s.Red : s.Ink;
    Parallel.For(0, s.High, y => { for (int x = 0; x < s.Wide; x++)
    {
        float best = 9, side = 0, at = 0; for (int i = 0; i + 1 < line.Count; i++) { var a = line[i]; var b = line[i + 1]; float dx = b.X - a.X, dy = b.Y - a.Y, l = dx * dx + dy * dy + 1e-6f, t = Math.Clamp(((x - a.X) * dx + (y - a.Y) * dy) / l, 0, 1), px = x - a.X - dx * t, py = y - a.Y - dy * t, r = a.R + (b.R - a.R) * t, f = MathF.Sqrt(px * px + py * py) / r; if (f < best) { best = f; side = (px * dy - py * dx) / MathF.Sqrt(l) / r; at = a.T + (b.T - a.T) * t; } }
        float rough = (Cloud(x / 9f, y / 9f, seed) - .5f) * .22f, ink = 1 - Step(.84f, 1.02f, best + rough); if (ink <= 0) continue;
        // Hairs of the brush: long streaks along the stroke, where the ink runs out.
        float hair = Noise(side * 7 + 20, at * 5, seed + 40), dry = Step(wet, 1.25f, at + hair * .45f - .1f); ink *= 1 - dry * Step(.35f, .60f, hair); ink *= strong * (.80f + .28f * Cloud(x / 26f, y / 26f, seed + 9)); int q = y * s.Wide + x; layer[q] = 1 - (1 - layer[q]) * (1 - Math.Clamp(ink, 0, 1));
    } });
}
// Thin ink that lies in a shape and gathers at its edge.
void Wash(Sheet s, (float X, float Y)[] shape, float strong, bool red = false, int seed = 3)
{
    var layer = red ? s.Red : s.Ink; Parallel.For(0, s.High, y => { for (int x = 0; x < s.Wide; x++)
    {
        bool inside = false; float edge = 1e9f; for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++) { var a = shape[i]; var b = shape[j]; if (a.Y > y != b.Y > y && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside; float dx = b.X - a.X, dy = b.Y - a.Y, t = Math.Clamp(((x - a.X) * dx + (y - a.Y) * dy) / (dx * dx + dy * dy + 1e-6f), 0, 1), px = x - a.X - dx * t, py = y - a.Y - dy * t; edge = Math.Min(edge, MathF.Sqrt(px * px + py * py)); }
        float d = (inside ? edge : -edge) + (Cloud(x / 14f, y / 14f, seed) - .5f) * 9; float k = Step(-1, 2, d) * strong * (.55f + .5f * Cloud(x / 40f, y / 40f, seed + 5) + .5f * MathF.Exp(-Math.Max(0, d) / 5)); int q = y * s.Wide + x; layer[q] = 1 - (1 - layer[q]) * (1 - Math.Clamp(k, 0, 1));
    } });
}
void Spray(Sheet s, float cx, float cy, float far, int many, int seed) { for (int k = 0; k < many; k++) { float a = Hash(k, 1, seed) * MathF.Tau, f = far * (.5f + .6f * Hash(k, 2, seed)), r = .8f + 2.6f * MathF.Pow(Hash(k, 3, seed), 4); Pull(s, [(cx + MathF.Cos(a) * f, cy + MathF.Sin(a) * f, r), (cx + MathF.Cos(a) * f + 1, cy + MathF.Sin(a) * f, r)], 2, .75f, false, seed + k); } }
(float, float)[] Turned((float X, float Y)[] all, float cx, float cy, float turn, float size) { float c = MathF.Cos(turn), n = MathF.Sin(turn); return [.. all.Select(p => (cx + (p.X * c - p.Y * n) * size, cy + (p.X * n + p.Y * c) * size))]; }

// Four toes with skin between them. The toes point up.
void Webbed(Sheet s, float cx, float cy, float turn, float size, int seed)
{
    (float X, float Y)[] tips = [(-.62f, -.62f), (-.24f, -.98f), (.22f, -1.0f), (.62f, -.66f)]; var web = new List<(float, float)> { (-.12f, .42f), (-.40f, -.10f) };
    for (int i = 0; i < 4; i++) { web.Add((tips[i].X * .86f, tips[i].Y * .86f)); if (i < 3) web.Add(((tips[i].X + tips[i + 1].X) * .36f, (tips[i].Y + tips[i + 1].Y) * .36f)); } web.Add((.40f, -.10f)); web.Add((.14f, .42f));
    Wash(s, Turned([.. web], cx, cy, turn, size), .34f, false, seed);
    foreach (var (tx, ty) in tips) { var p = Turned([(tx * .10f, .30f), (tx * .55f, ty * .45f), (tx * .92f, ty * .92f), (tx * 1.05f, ty * 1.10f)], cx, cy, turn, size); Pull(s, [(p[0].Item1, p[0].Item2, size * .055f), (p[1].Item1, p[1].Item2, size * .085f), (p[2].Item1, p[2].Item2, size * .095f), (p[3].Item1, p[3].Item2, size * .012f)], .85f, .95f, false, seed++); }
    var h = Turned([(0, .28f), (0, .62f)], cx, cy, turn, size); Pull(s, [(h[0].Item1, h[0].Item2, size * .15f), (h[1].Item1, h[1].Item2, size * .13f)], .95f, .9f, false, seed);
}
// The foot of an ape: a long sole, four toes, and a thumb that stands away.
void Ape(Sheet s, float cx, float cy, float turn, float size, int side, int seed)
{
    var sole = Turned([(-.02f * side, .82f), (.02f * side, .30f), (.05f * side, -.22f)], cx, cy, turn, size); Pull(s, [(sole[0].Item1, sole[0].Item2, size * .20f), (sole[1].Item1, sole[1].Item2, size * .21f), (sole[2].Item1, sole[2].Item2, size * .30f)], 1.25f, .85f, false, seed);
    for (int i = 0; i < 4; i++) { float x = (-.24f + i * .17f) * side + .05f * side, y = -.62f - (i is 1 or 2 ? .10f : 0); var p = Turned([(x, y + .10f), (x * 1.12f, y - .22f)], cx, cy, turn, size); Pull(s, [(p[0].Item1, p[0].Item2, size * .078f), (p[1].Item1, p[1].Item2, size * .055f)], 1.1f, .92f, false, seed + i + 1); }
    var t = Turned([(-.34f * side, .06f), (-.62f * side, -.22f)], cx, cy, turn, size); Pull(s, [(t[0].Item1, t[0].Item2, size * .10f), (t[1].Item1, t[1].Item2, size * .07f)], 1.1f, .9f, false, seed + 7);
}

Paint("find_steps", 420, 300, s => { Webbed(s, 122, 188, -.14f, 92, 11); Webbed(s, 296, 128, .10f, 86, 31); Spray(s, 210, 160, 120, 9, 5); });
Paint("find_gift", 440, 300, s =>
{
    // Two cucumbers. One is bitten through, and the bite has the edge of a beak.
    Wash(s, [(34, 172), (70, 134), (150, 104), (226, 92), (236, 112), (222, 124), (240, 138), (170, 158), (92, 190), (50, 198)], .52f, false, 3); Pull(s, [(36, 176, 5), (80, 128, 7), (156, 100, 6), (228, 90, 3)], .8f, .95f, false, 5); Pull(s, [(38, 184, 5), (94, 194, 7), (172, 160, 6), (238, 138, 3)], .8f, .95f, false, 6); Pull(s, [(230, 90, 4), (240, 112, 3), (220, 124, 4), (242, 138, 4)], 2, .95f, false, 7);
    Wash(s, [(286, 92), (300, 110), (284, 120), (298, 134), (346, 128), (392, 136), (404, 116), (372, 96), (330, 86)], .52f, false, 4); Pull(s, [(288, 90, 3), (334, 84, 6), (382, 98, 6), (406, 122, 4)], .9f, .95f, false, 8); Pull(s, [(298, 136, 3), (348, 130, 6), (394, 138, 4)], .9f, .95f, false, 9); Pull(s, [(286, 92, 4), (302, 110, 3), (282, 121, 4), (298, 136, 4)], 2, .95f, false, 10);
    for (int i = 0; i < 9; i++) { float x = 78 + i * 17, y = 172 - i * 7.2f + (i % 2 == 0 ? -9 : 8); Pull(s, [(x, y, 2.6f), (x + 2, y + 1, 1.8f)], 2, .9f, false, 50 + i); }
    Pull(s, [(70, 250, 5), (150, 236, 9), (262, 238, 8), (372, 228, 3)], .45f, .6f, false, 21); Spray(s, 262, 112, 40, 8, 77);
});
Paint("find_wheel", 300, 320, s =>
{
    // The post of the wheel, and a tally on it as the miller keeps one: five strokes make a sign.
    Pull(s, [(62, 8, 7), (58, 160, 9), (64, 312, 6)], .7f, .95f, false, 3); Pull(s, [(236, 10, 6), (242, 150, 8), (234, 310, 7)], .7f, .95f, false, 4); Pull(s, [(92, 40, 2), (96, 130, 3), (88, 280, 1)], .3f, .4f, false, 5); Pull(s, [(208, 60, 1), (204, 190, 3), (212, 290, 2)], .3f, .4f, false, 6);
    void Five(float x, float y, float z, int many, int seed) { (float X, float Y, float R)[][] five = [[(x - z, y - z, z * .13f), (x + z, y - z * 1.06f, z * .15f)], [(x, y - z, z * .14f), (x + z * .03f, y + z, z * .13f)], [(x + z * .1f, y - z * .08f, z * .13f), (x + z * .78f, y - z * .12f, z * .10f)], [(x - z * .62f, y - z * .22f, z * .14f), (x - z * .60f, y + z * .95f, z * .11f)], [(x - z * 1.1f, y + z, z * .14f), (x + z * 1.15f, y + z * .96f, z * .17f)]]; for (int i = 0; i < many; i++) Pull(s, five[i], 1, .95f, seed == 90, seed + i); }
    Five(122, 78, 21, 5, 20); Five(182, 80, 21, 5, 30); Five(122, 146, 21, 5, 40); Five(182, 148, 21, 5, 50); Five(150, 226, 30, 5, 90);
});
Paint("find_Satori1", 400, 300, s => { Ape(s, 128, 150, MathF.PI + .16f, 128, 1, 3); Ape(s, 268, 146, MathF.PI - .12f, 128, -1, 23); });
Paint("find_Sarugami3", 460, 300, s => { Ape(s, 60, 236, .10f, 54, 1, 3); Ape(s, 118, 156, .06f, 54, -1, 13); Ape(s, 62, 78, .55f, 54, 1, 23); Pull(s, [(116, 70, 2), (206, 28, 4), (302, 44, 5), (356, 92, 1)], .35f, .55f, true, 41); Ape(s, 382, 150, .10f, 54, -1, 33); Ape(s, 420, 74, .06f, 54, 1, 43); });
Paint("find_Sarugami2", 460, 260, s =>
{
    // Seven combs in a row that comes nearer. The first has lost its red and most of its teeth.
    for (int i = 0; i < 7; i++)
    {
        float near = .55f + i * .095f, x = 42 + i * 52 + i * i * 1.9f, y = 56 + i * 21, z = 34 * near, turn = -.20f + .10f * (i % 3); (float X, float Y, float R)[] At(params (float X, float Y, float R)[] p) => [.. p.Select(q => { var t = Turned([(q.X, q.Y)], x, y, turn, z); return (t[0].Item1, t[0].Item2, q.R * z); })];
        var back = Turned([(-1, .1f), (-.92f, -.35f), (-.5f, -.72f), (0, -.84f), (.5f, -.72f), (.92f, -.35f), (1, .1f)], x, y, turn, z); if (i > 0) Wash(s, back, .55f + .06f * i, true, 5 + i);
        Pull(s, At((-1, .1f, .07f), (-.86f, -.45f, .10f), (0, -.86f, .12f), (.86f, -.45f, .10f), (1, .1f, .06f)), 1.2f, .95f, false, i * 9); Pull(s, At((-1, .1f, .06f), (0, .14f, .05f), (1, .1f, .06f)), 1.2f, .9f, false, i * 9 + 1);
        for (int k = 0; k < 9; k++) { if (Hash(k, i, 91) < (6 - i) * .13f) continue; float tx = -.84f + k * .21f; Pull(s, At((tx, .14f, .045f), (tx * .98f, .82f - .12f * tx * tx, .030f)), 1.2f, .92f, false, i * 31 + k); }
    }
});

sealed class Sheet(int wide, int high) { public readonly int Wide = wide, High = high; public readonly float[] Ink = new float[wide * high], Red = new float[wide * high]; }
