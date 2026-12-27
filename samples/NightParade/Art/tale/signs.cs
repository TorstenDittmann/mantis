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

Sheet Paint(string name, int wide, int high, Action<Sheet> paint) { if (args.Length > 1 && !args[1..].Contains(name)) return new(1, 1); var s = new Sheet(wide, high); paint(s); var o = new byte[wide * high * 4]; for (int i = 0; i < wide * high; i++) { float k = Math.Clamp(s.Ink[i], 0, 1), r = Math.Clamp(s.Red[i], 0, 1), under = r * .75f, cover = 1 - (1 - k) * (1 - under), share = cover > .001f ? k / cover : 0; o[i * 4] = (byte)(255 * (share * .075f + (1 - share) * .72f)); o[i * 4 + 1] = (byte)(255 * (share * .06f + (1 - share) * .17f)); o[i * 4 + 2] = (byte)(255 * (share * .055f + (1 - share) * .10f)); o[i * 4 + 3] = (byte)(255 * cover); } 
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

// What the hands have learnt: somebody lets go from a high rock, with arms like wings, and a lower one waits.
Paint("hands_leap", 460, 340, s =>
{
    // Two rocks. The wind goes through between them in one long dry pull.
    Wash(s, [(8, 336), (20, 210), (14, 150), (26, 112), (92, 104), (112, 118), (104, 176), (122, 250), (128, 336)], .20f, false, 3); Pull(s, [(10, 332, 4), (20, 212, 7), (14, 150, 5), (28, 110, 7), (94, 102, 8), (114, 120, 5)], 1.0f, .95f, false, 5); Pull(s, [(112, 122, 4), (102, 178, 7), (122, 252, 6), (128, 334, 3)], .8f, .95f, false, 6); Pull(s, [(50, 140, 2), (56, 214, 4), (48, 292, 1)], .5f, .6f, false, 7); Pull(s, [(84, 168, 1), (78, 240, 3), (90, 312, 1)], .5f, .5f, false, 8);
    Wash(s, [(346, 336), (356, 282), (350, 252), (424, 244), (446, 258), (440, 296), (454, 336)], .20f, false, 13); Pull(s, [(346, 334, 3), (356, 284, 6), (348, 254, 6), (424, 242, 8), (448, 258, 5)], 1.0f, .95f, false, 15); Pull(s, [(446, 258, 4), (438, 296, 6), (454, 334, 3)], .8f, .95f, false, 16); Pull(s, [(390, 270, 1), (396, 306, 3), (388, 332, 1)], .5f, .5f, false, 17);
    Pull(s, [(128, 70, 1), (190, 24, 4), (272, 28, 6), (350, 92, 5), (394, 196, 1)], .35f, .40f, false, 21); Pull(s, [(150, 96, 1), (204, 62, 2), (262, 62, 3)], .4f, .3f, false, 22);
    // The straw hat, the back, the arms with wide sleeves, and one leg far ahead of the other.
    Pull(s, [(262, 98, 9), (264, 106, 7)], 1.1f, .95f, false, 32); Wash(s, [(230, 104), (250, 86), (266, 78), (280, 86), (302, 99), (264, 98)], .9f, false, 30); Pull(s, [(228, 105, 2), (264, 97, 4), (304, 99, 2)], 1.1f, .98f, false, 31); Pull(s, [(260, 112, 11), (246, 142, 13), (232, 166, 10)], 1.15f, .95f, false, 33);
    Pull(s, [(258, 118, 8), (296, 122, 9), (330, 104, 5), (344, 98, 2)], 1.1f, .95f, false, 34); Pull(s, [(300, 124, 4), (312, 142, 7), (318, 150, 1)], .8f, .7f, false, 35); Pull(s, [(252, 116, 8), (214, 104, 9), (184, 80, 5), (172, 68, 2)], 1.1f, .95f, false, 36); Pull(s, [(212, 108, 4), (200, 126, 7), (192, 136, 1)], .8f, .7f, false, 37);
    Pull(s, [(236, 166, 9), (272, 182, 9), (300, 204, 5), (314, 204, 3)], 1.1f, .95f, false, 38); Pull(s, [(230, 164, 9), (206, 190, 8), (168, 196, 5), (158, 188, 2)], 1.1f, .95f, false, 39); Pull(s, [(240, 146, 3), (196, 158, 3), (140, 152, 1.2f)], 1.2f, .95f, false, 40);
    // The strip of cloth on the lower rock shows where the wind goes.
    Pull(s, [(402, 246, 2.4f), (404, 196, 2)], 2, .95f, false, 51); Pull(s, [(404, 198, 3), (424, 192, 6), (440, 200, 4), (456, 194, 1)], 1.1f, .95f, true, 52); Spray(s, 262, 140, 84, 7, 61);
});
// Somebody swims under the water, close over the weed. The hat has stayed on top.
Paint("hands_breath", 460, 340, s =>
{
    Wash(s, [(6, 96), (90, 88), (180, 98), (270, 86), (360, 96), (454, 86), (452, 330), (240, 336), (8, 330)], .13f, false, 3); Pull(s, [(6, 98, 2), (70, 84, 5), (134, 98, 5), (196, 86, 3)], 1.0f, .9f, false, 5); Pull(s, [(300, 92, 3), (356, 82, 5), (408, 96, 5), (456, 84, 2)], 1.0f, .9f, false, 6); Pull(s, [(40, 118, 1), (92, 110, 2.4f), (150, 120, 1)], .8f, .4f, false, 7); Pull(s, [(330, 118, 1), (384, 108, 2.4f), (430, 116, 1)], .8f, .4f, false, 8);
    Wash(s, [(208, 82), (232, 60), (248, 50), (264, 60), (290, 80), (250, 88)], .9f, false, 30); Pull(s, [(204, 84, 2), (248, 87, 5), (294, 81, 2)], 1.1f, .98f, false, 31); Pull(s, [(236, 90, 2), (228, 106, 2.4f), (238, 120, 1.6f), (230, 134, 1)], 1.1f, .95f, true, 32);
    // The head, the long back, both arms ahead, and the legs in their stroke.
    Pull(s, [(304, 178, 13), (308, 181, 12)], 1.1f, .95f, false, 40); Pull(s, [(292, 164, 5), (284, 158, 4)], 1.1f, .95f, false, 47); Pull(s, [(286, 190, 13), (244, 196, 15), (200, 200, 12)], 1.15f, .95f, false, 41); Pull(s, [(284, 196, 9), (322, 204, 9), (360, 190, 5), (378, 184, 2)], 1.1f, .95f, false, 42); Pull(s, [(290, 186, 7), (330, 170, 6), (366, 166, 4), (382, 168, 2)], 1.1f, .85f, false, 43);
    Pull(s, [(206, 198, 10), (164, 182, 10), (128, 194, 6), (106, 184, 4), (96, 172, 2)], 1.1f, .95f, false, 44); Pull(s, [(206, 204, 10), (160, 216, 9), (118, 232, 6), (96, 230, 3)], 1.1f, .95f, false, 45); Pull(s, [(262, 206, 4), (240, 226, 8), (216, 232, 1)], .8f, .7f, false, 46);
    foreach (var (x, y, r) in new[] { (322, 152, 5f), (314, 134, 7f), (330, 118, 4f), (308, 110, 4f) }) Pull(s, [(x - r, y, 1.2f), (x, y - r, 1.6f), (x + r, y, 1.6f), (x, y + r, 1.4f), (x - r + .5f, y + 1, 1)], 2, .8f, false, x);
    for (int k = 0; k < 9; k++) { float x = 40 + k * 47 + 9 * (k % 3), h = 46 + 22 * (k * 5 % 4); Pull(s, [(x, 334, 4), (x + 7, 334 - h * .4f, 4.5f), (x - 4 + 3 * (k % 2), 334 - h * .8f, 3), (x + 9, 334 - h, 1)], 1.0f, .55f + .1f * (k % 4), false, 60 + k); }
});
// Somebody stands low, the blade across, and something great comes down on it. A small one holds on behind.
Paint("hands_half", 460, 340, s =>
{
    // One eye, wide open, with the lid drawn once more above it, and the brow.
    Pull(s, [(60, 190, 2), (120, 138, 9), (196, 124, 11), (272, 150, 7), (330, 196, 2)], 1.2f, .97f, false, 3); Pull(s, [(66, 194, 1.5f), (136, 228, 5), (214, 236, 6), (286, 218, 4), (330, 196, 1.5f)], 1.1f, .85f, false, 4);
    Pull(s, [(84, 150, 2), (142, 106, 5), (206, 94, 5), (282, 118, 2)], .8f, .55f, false, 5); Pull(s, [(52, 104, 4), (128, 58, 14), (218, 48, 12), (310, 78, 3)], .7f, .9f, false, 6);
    Wash(s, [(152, 178), (166, 148), (196, 138), (226, 150), (238, 180), (226, 212), (196, 224), (166, 210)], .55f, false, 7); Wash(s, [(176, 180), (184, 164), (197, 159), (211, 165), (217, 181), (210, 197), (196, 202), (182, 196)], .98f, false, 8);
    // What comes, in it before it is there: one stroke, red, that ends at the pupil.
    Pull(s, [(452, 24, 2), (388, 62, 9), (318, 110, 11), (248, 158, 6), (208, 178, 1.5f)], .75f, .95f, true, 9); Pull(s, [(458, 52, 1), (404, 82, 3), (346, 118, 3), (296, 150, 1)], .5f, .7f, true, 10);
    // It hurts.
    Pull(s, [(196, 240, 2), (197, 268, 3), (195, 300, 4.6f)], 1.0f, .85f, true, 11); Spray(s, 198, 316, 24, 6, 12);
});
Paint("hands_warm", 460, 360, s =>
{
    // The ice from above and from below, and the hole that has come into it.
    for (int k = 0; k < 7; k++) { float x = 296 + 24 * k, l = 70 + 34 * ((k * 5) % 4) - 10 * Math.Abs(k - 3); Pull(s, [(x, 6, 12), (x + 3, l * .6f, 9), (x + 2, l + 34, 1)], .75f, .34f + .08f * (k % 3), false, 3 + k); }
    for (int k = 0; k < 6; k++) { float x = 306 + 26 * k, l = 48 + 26 * ((k * 3) % 4); Pull(s, [(x, 356, 13), (x + 2, 356 - l * .6f, 9), (x + 4, 350 - l, 1)], .75f, .30f + .08f * (k % 3), false, 13 + k); }
    // A breath that widens and loses itself.
    Pull(s, [(168, 176, 4), (222, 172, 13), (280, 168, 26), (336, 176, 30), (372, 190, 10)], .42f, .34f, false, 20); Pull(s, [(168, 182, 3), (214, 192, 9), (262, 208, 16), (304, 216, 6)], .42f, .30f, false, 21); Pull(s, [(170, 170, 3), (216, 150, 7), (262, 132, 11), (296, 122, 3)], .40f, .28f, false, 22);
    // The head under the hat, the hand before the mouth, the shoulders, and the back.
    Pull(s, [(128, 154, 17), (134, 168, 18), (142, 178, 11)], 1.1f, .95f, false, 40); Wash(s, [(70, 142), (100, 116), (126, 104), (150, 112), (182, 140), (128, 138)], .92f, false, 41); Pull(s, [(64, 144, 2), (126, 139, 5), (190, 142, 2)], 1.1f, .98f, false, 42);
    Pull(s, [(116, 200, 22), (92, 252, 32), (86, 312, 38), (88, 352, 40)], 1.15f, .95f, false, 43); Pull(s, [(116, 214, 14), (152, 262, 12), (186, 236, 8), (178, 206, 7), (170, 196, 4)], 1.15f, .92f, false, 44); Pull(s, [(172, 204, 4), (186, 190, 3), (190, 176, 1.5f)], 1.1f, .95f, false, 45); Pull(s, [(176, 208, 3), (194, 198, 2.6f), (200, 186, 1.2f)], 1.1f, .95f, false, 46);
    // What runs down where it was warm.
    Pull(s, [(330, 214, 3), (331, 250, 2.4f), (330, 274, 3.4f)], .8f, .6f, false, 60); Pull(s, [(356, 220, 2), (357, 240, 2.6f)], .8f, .55f, false, 61); Spray(s, 332, 286, 30, 6, 62);
});
Paint("hands_guard", 460, 380, s =>
{
    // What comes: three great strokes out of the upper corner that bend round where one stands.
    Pull(s, [(452, 22, 6), (372, 74, 26), (300, 128, 20), (262, 150, 4)], .55f, .55f, false, 3); Pull(s, [(456, 96, 5), (384, 132, 18), (316, 160, 14), (276, 168, 3)], .55f, .42f, false, 4); Pull(s, [(398, 8, 4), (318, 50, 15), (252, 84, 12), (196, 88, 7), (140, 104, 2)], .6f, .40f, false, 5); Pull(s, [(452, 190, 3), (392, 212, 11), (344, 246, 8), (330, 300, 2)], .6f, .35f, false, 6);
    // The blade, both arms, the head under the hat, the back, and the feet wide apart.
    Pull(s, [(206, 182, 3), (262, 156, 4), (318, 120, 1.5f)], 1.3f, .98f, false, 10); Pull(s, [(180, 194, 4.5f), (208, 181, 4.5f)], 1.3f, .98f, false, 11);
    Pull(s, [(150, 214, 10), (176, 218, 8), (196, 188, 6)], 1.15f, .95f, false, 40); Pull(s, [(148, 220, 9), (196, 214, 7), (238, 170, 5)], 1.15f, .92f, false, 41); Pull(s, [(152, 188, 12), (156, 192, 11)], 1.1f, .95f, false, 42);
    Wash(s, [(116, 188), (130, 166), (150, 156), (166, 162), (182, 184), (150, 184)], .92f, false, 43); Pull(s, [(112, 190, 2), (150, 185, 4.5f), (188, 187, 2)], 1.1f, .98f, false, 44); Pull(s, [(120, 190, 2), (98, 196, 2.6f), (84, 186, 2), (62, 194, 1)], 1.1f, .95f, true, 45);
    Pull(s, [(150, 210, 14), (138, 244, 17), (142, 270, 15)], 1.15f, .95f, false, 46); Pull(s, [(144, 272, 14), (188, 290, 12), (196, 326, 8), (204, 344, 6), (228, 346, 2)], 1.1f, .95f, false, 47); Pull(s, [(138, 274, 13), (104, 300, 11), (76, 330, 7), (58, 346, 5), (78, 350, 2)], 1.1f, .95f, false, 48);
    // The small one.
    Pull(s, [(84, 246, 9), (86, 249, 8)], 1.1f, .95f, false, 50); Pull(s, [(82, 262, 9), (76, 288, 12), (72, 306, 8)], 1.1f, .85f, false, 51); Pull(s, [(84, 266, 5), (106, 262, 4), (126, 256, 3)], 1.1f, .9f, false, 52); Pull(s, [(70, 304, 4), (60, 332, 3), (50, 336, 1)], 1.0f, .8f, false, 53);
    // What the feet have pushed together.
    Pull(s, [(28, 356, 1), (110, 362, 5), (214, 356, 5), (282, 362, 2)], .5f, .4f, false, 60); Spray(s, 250, 340, 70, 8, 61);
});
// Somebody swings on a rope that lies over a dead trunk. The water falls beside them.
Paint("hands_rope", 460, 420, s =>
{
    for (int k = 0; k < 6; k++) { float x = 338 + k * 19; Pull(s, [(x - 8, 52 + 7 * (k % 3), 2), (x + 2, 170, 6), (x + 5 * (k % 2), 300, 7), (x + 3, 408 - 9 * (k % 3), 2)], .55f, .20f + .10f * (k % 3), false, 20 + k); }
    Pull(s, [(12, 112, 17), (130, 78, 19), (260, 50, 16), (392, 20, 9)], .9f, .95f, false, 3); Pull(s, [(150, 70, 7), (166, 40, 5), (160, 14, 2)], 1.0f, .9f, false, 4); Pull(s, [(306, 40, 5), (330, 58, 4), (352, 60, 1)], 1.0f, .9f, false, 5);
    // The rope: twice round the trunk, down to the hands, and its loose end below.
    Pull(s, [(226, 34, 4), (238, 56, 4.5f), (232, 78, 4)], 1.3f, .98f, false, 8); Pull(s, [(240, 32, 4), (251, 52, 4.5f), (244, 76, 4)], 1.3f, .98f, false, 9); Pull(s, [(236, 74, 3.4f), (214, 134, 3.2f), (192, 194, 3.2f)], 1.3f, .98f, false, 10); Pull(s, [(190, 200, 3), (168, 268, 3), (158, 330, 2.8f), (172, 376, 2.2f), (158, 404, 1)], 1.3f, .9f, false, 11);
    // Both arms up, the head back under the hat, the body in a bow, and the legs thrown forward.
    Pull(s, [(203, 160, 7), (184, 184, 7), (164, 212, 10)], 1.15f, .95f, false, 40); Pull(s, [(194, 188, 7), (190, 208, 6), (170, 222, 9)], 1.15f, .9f, false, 41); Pull(s, [(140, 196, 12), (143, 200, 11)], 1.1f, .95f, false, 42);
    Wash(s, [(108, 208), (116, 186), (134, 170), (150, 172), (164, 190), (136, 196)], .92f, false, 43); Pull(s, [(104, 211, 2), (136, 199, 4.5f), (168, 189, 2)], 1.1f, .98f, false, 44); Pull(s, [(116, 210, 2), (100, 226, 2.6f), (104, 242, 2), (86, 256, 1)], 1.1f, .95f, true, 45);
    Pull(s, [(162, 216, 13), (150, 252, 16), (162, 288, 14)], 1.15f, .95f, false, 46); Pull(s, [(160, 288, 12), (204, 302, 11), (246, 290, 7), (282, 296, 5), (296, 288, 2)], 1.1f, .95f, false, 47); Pull(s, [(158, 292, 11), (194, 328, 10), (232, 340, 6), (262, 356, 5), (278, 350, 2)], 1.1f, .92f, false, 48);
    Pull(s, [(142, 254, 5), (112, 282, 8), (80, 292, 1)], .8f, .7f, false, 49); Pull(s, [(150, 274, 3), (104, 306, 3), (62, 318, 1)], 1.0f, .85f, false, 50);
    Pull(s, [(60, 372, 1), (112, 392, 3), (190, 398, 3), (286, 380, 1)], .5f, .35f, false, 60); Pull(s, [(330, 404, 2), (384, 396, 5), (444, 406, 2)], .6f, .4f, false, 61);
});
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
// Where something slides into the water on its belly, again and again: a smooth trough between two banks, and scales in it.
Paint("find_slide", 420, 320, s =>
{
    Pull(s, [(70, 40, 5), (112, 110, 9), (176, 176, 10), (246, 226, 6)], 1.0f, .9f, false, 3); Pull(s, [(176, 26, 4), (212, 92, 7), (268, 146, 8), (326, 182, 5)], 1.0f, .85f, false, 13);
    Wash(s, [(92, 40), (168, 30), (206, 98), (262, 154), (318, 190), (252, 224), (184, 172), (122, 106)], .20f, false, 23); foreach (var (x, y, k) in new[] { (128, 66, 1), (166, 92, 2), (188, 132, 3), (226, 158, 4), (252, 190, 5) }) Pull(s, [(x - 7, y + 4, 1.6f), (x, y - 5, 2.4f), (x + 8, y + 3, 1.4f)], 1.1f, .85f, false, 30 + k);
    for (int k = 0; k < 3; k++) Pull(s, [(210 - k * 26, 252 + k * 20, 1.4f), (276, 244 + k * 22, 3.2f), (340 + k * 12, 236 + k * 24, 3), (398, 246 + k * 20, 1)], .8f, .7f, false, 50 + k);
});
// An arrow whose point has met something hard.
Paint("find_arrow", 440, 280, s =>
{
    Pull(s, [(58, 52, 4), (190, 122, 4.5f), (326, 192, 4.5f)], 1.1f, .92f, false, 3); Pull(s, [(322, 190, 8), (356, 210, 9), (374, 196, 7), (362, 172, 2)], 1.1f, .95f, false, 9);
    for (int k = 0; k < 6; k++) { float x = 66 + k * 13, y = 56 + k * 6.9f; Pull(s, [(x, y, 2.4f), (x - 6, y - 16, 2.2f), (x - 20, y - 27, 1)], 1.0f, .8f, false, 20 + k); Pull(s, [(x, y, 2.4f), (x - 15, y + 8, 2.2f), (x - 32, y + 8, 1)], 1.0f, .8f, false, 40 + k); }
    Pull(s, [(300, 170, 5), (306, 182, 5), (302, 190, 4)], 1.1f, .6f, true, 60);
});
// A gate in a channel, and under it nothing but cracks.
Paint("find_sluice", 420, 330, s =>
{
    Pull(s, [(112, 30, 7), (116, 130, 8), (112, 232, 7)], 1.1f, .92f, false, 3); Pull(s, [(306, 26, 7), (302, 128, 8), (308, 236, 7)], 1.1f, .92f, false, 13); Pull(s, [(78, 58, 6), (210, 50, 8), (344, 60, 5)], 1.0f, .92f, false, 23);
    for (int k = 0; k < 3; k++) Pull(s, [(128, 96 + k * 26, 7), (210, 92 + k * 26, 9), (292, 97 + k * 26, 7)], .95f, .55f, false, 30 + k);
    Pull(s, [(150, 214, 3), (176, 240, 2.4f), (170, 276, 1.6f), (188, 302, 1)], 1.0f, .9f, false, 41); Pull(s, [(176, 240, 2.4f), (214, 246, 2.6f), (250, 226, 2), (268, 212, 1)], 1.0f, .9f, false, 42); Pull(s, [(214, 246, 2.4f), (226, 274, 2), (260, 296, 1)], 1.0f, .9f, false, 43); Pull(s, [(226, 274, 1.6f), (204, 290, 1)], 1.0f, .9f, false, 44);
});
// A hole that a hand has dug, with the marks of the fingers at its edge.
Paint("find_spring", 420, 300, s =>
{
    Pull(s, [(92, 168, 5), (120, 104, 8), (206, 78, 9), (296, 100, 8), (330, 166, 6)], 1.0f, .92f, false, 3); Pull(s, [(330, 166, 5), (292, 222, 7), (208, 240, 8), (122, 222, 6), (92, 172, 3)], .85f, .85f, false, 13);
    Wash(s, [(116, 166), (140, 122), (208, 104), (280, 122), (306, 166), (276, 206), (208, 220), (138, 204)], .62f, false, 23); for (int k = 0; k < 4; k++) Pull(s, [(320 + k * 9, 92 + k * 17, 5), (346 + k * 8, 72 + k * 18, 4), (376 + k * 5, 60 + k * 19, 1.4f)], 1.0f, .85f, false, 30 + k);
    Pull(s, [(172, 178, 1), (206, 186, 2.6f), (244, 176, 1)], .9f, .3f, true, 50);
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
// What one finds in the yard of the bath: a towel that is a board of ice among soft ones, a comb with long hair, two bare feet that go to the water, a new bar in an old gate.
Paint("find_water_towel", 440, 320, s =>
{
    Pull(s, [(14, 44, 6), (150, 36, 7), (300, 40, 7), (428, 32, 4)], .8f, .95f, false, 3);
    foreach (var (x, seed) in new[] { (34, 5), (330, 15) }) { Wash(s, [(x, 44), (x + 74, 42), (x + 80, 120), (x + 68, 176), (x + 76, 226), (x + 40, 218), (x + 6, 232), (x + 14, 170), (x - 6, 110)], .26f, false, seed); Pull(s, [(x, 44, 3), (x - 7, 110, 4), (x + 14, 172, 3), (x + 5, 234, 2)], .8f, .9f, false, seed + 1); Pull(s, [(x + 74, 42, 3), (x + 82, 118, 4), (x + 67, 178, 3), (x + 77, 228, 2)], .7f, .9f, false, seed + 2); Pull(s, [(x + 4, 234, 2), (x + 40, 218, 4), (x + 77, 228, 2)], 1, .85f, false, seed + 3); Pull(s, [(x + 30, 60, 1), (x + 38, 130, 3), (x + 30, 200, 1)], .4f, .5f, false, seed + 4); }
    Pull(s, [(174, 40, 5), (182, 250, 6)], 1.2f, .95f, false, 31); Pull(s, [(272, 38, 5), (284, 246, 6)], 1.2f, .95f, false, 32); Pull(s, [(182, 250, 5), (232, 252, 6), (284, 246, 5)], 1.2f, .95f, false, 33); Pull(s, [(200, 70, 1), (252, 150, 3), (262, 220, 1)], .3f, .45f, false, 34); Pull(s, [(206, 120, 1), (236, 176, 2), (242, 226, 1)], .3f, .4f, false, 35);
    for (int i = 0; i < 6; i++) { float x = 190 + i * 17, l = 22 + 34 * Hash(i, 2, 7); Pull(s, [(x, 250, 5), (x + 1, 250 + l * .5f, 3), (x + 2, 250 + l, .5f)], 1.2f, .92f, false, 40 + i); }
});
Paint("find_water_comb", 460, 300, s =>
{
    for (int i = 0; i < 9; i++) { float a = Hash(i, 1, 5), b = Hash(i, 2, 5), c = Hash(i, 3, 5); Pull(s, [(150 + i * 13, 120 + 8 * a, 1), (170 + 70 * a, 190 + 40 * b, 2.2f), (260 + 60 * b, 236 + 40 * a, 2.6f), (350 + 50 * c, 190 + 80 * b, 1.6f), (440 - 40 * a, 150 + 120 * c, .5f)], .95f, .9f, false, 60 + i); }
    Wash(s, [(84, 118), (92, 74), (140, 42), (206, 32), (270, 48), (308, 84), (312, 120)], .62f, true, 5); Pull(s, [(82, 122, 5), (94, 70, 7), (200, 28, 9), (300, 70, 7), (314, 124, 5)], 1.2f, .95f, false, 1); Pull(s, [(82, 122, 4), (200, 128, 4), (314, 124, 4)], 1.2f, .95f, false, 2);
    for (int k = 0; k < 15; k++) { if (k is 5 or 11) continue; float x = 94 + k * 15; Pull(s, [(x, 126, 3.2f), (x + (x - 200) * .02f, 186 - .0011f * (x - 200) * (x - 200), 1.6f)], 1.2f, .92f, false, 10 + k); }
});
Paint("find_water_feet", 400, 340, s =>
{
    // The water has a round edge, and the feet stop before it.
    Pull(s, [(12, 74, 3), (110, 40, 8), (240, 34, 9), (388, 66, 3)], .6f, .8f, false, 3); Pull(s, [(60, 30, 1), (180, 12, 4), (320, 20, 1)], .4f, .5f, false, 4); foreach (var (x, side) in new[] { (140f, 1), (262f, -1) })
    {
        Pull(s, [(x - 4 * side, 300, 17), (x + 5 * side, 250, 14), (x + 2 * side, 200, 22), (x - 2 * side, 164, 26)], 1.2f, .84f, false, 20 + side); for (int i = 0; i < 5; i++) { float tx = x + (27 - i * 13.5f) * side, ty = 124 + (i == 0 ? 0 : 1.6f * i * i - 2), r = i == 0 ? 9 : 6.4f - i * .5f; Pull(s, [(tx, ty + 3, r), (tx, ty - 4, r * .9f)], 1.2f, .9f, false, 30 + i + side * 7); }
    }
    Spray(s, 200, 200, 150, 7, 9);
});
Paint("find_water_bar", 420, 330, s =>
{
    Pull(s, [(22, 46, 9), (210, 34, 12), (400, 48, 8)], .6f, .95f, false, 3); Pull(s, [(82, 44, 11), (78, 180, 12), (84, 322, 10)], .55f, .92f, false, 4); Pull(s, [(338, 42, 11), (344, 190, 12), (336, 322, 10)], .55f, .92f, false, 5);
    Wash(s, [(52, 148), (372, 156), (372, 184), (52, 176)], .10f, false, 6); foreach (var (a, b) in new[] { ((50, 146, 4), (374, 154, 4)), ((50, 178, 4), (374, 186, 4)), ((50, 146, 4), (50, 178, 4)), ((374, 154, 4), (374, 186, 4)) }) Pull(s, [a, b], 1.2f, .96f, false, 7 + a.Item1); Pull(s, [(96, 164, 1), (210, 160, 2), (330, 172, 1)], .7f, .5f, false, 9);
    Pull(s, [(80, 158, 5), (81, 159, 5)], 1.2f, .95f, true, 12); Pull(s, [(342, 168, 5), (343, 169, 5)], 1.2f, .95f, true, 13);
});

sealed class Sheet(int wide, int high) { public readonly int Wide = wide, High = high; public readonly float[] Ink = new float[wide * high], Red = new float[wide * high]; }
