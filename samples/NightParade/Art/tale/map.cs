#!/usr/bin/env dotnet
// Paints the map of the island in ink, from the same land that one walks on: coast, waves, hills, roads and woods. The names come later, in the game.
// One pixel is 2.6 metres. The upper left corner is at Corner, see Tale/Chart.cs, which draws it.
// Usage: dotnet run -c Release --file samples/NightParade/Art/tale/map.cs
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
#:property ExperimentalFileBasedProgramEnableIncludeDirective=true
#:include ../../../../tools/Support/Zip.cs
#:include ../../../../tools/Support/Png.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Island;
using MantisProject.Tale;
using Mantis.Tools;

const int S = Chart.Size; const float M = Chart.Metre; var corner = Chart.Corner; var ink = new float[S * S]; var red = new float[S * S];
float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 16777216f; }
float Noise(float x, float y, int s) { int a = (int)MathF.Floor(x), b = (int)MathF.Floor(y); float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (Hash(a, b, s) * (1 - u) + Hash(a + 1, b, s) * u) * (1 - v) + (Hash(a, b + 1, s) * (1 - u) + Hash(a + 1, b + 1, s) * u) * v; }
float Step(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
var land = new float[S * S]; Parallel.For(0, S, y => { for (int x = 0; x < S; x++) land[y * S + x] = Isle.Shape(corner.X + x * M, corner.Y + y * M); });
float L(int x, int y) => land[Math.Clamp(y, 0, S - 1) * S + Math.Clamp(x, 0, S - 1)]; float Lf(float x, float y) { int a = (int)MathF.Floor(x), b = (int)MathF.Floor(y); float u = x - a, v = y - b; return (L(a, b) * (1 - u) + L(a + 1, b) * u) * (1 - v) + (L(a, b + 1) * (1 - u) + L(a + 1, b + 1) * u) * v; }
var broad = new float[S * S]; Parallel.For(0, S, y => { for (int x = 0; x < S; x++) { float sum = 0; int n = 0; for (int dy = -9; dy <= 9; dy += 3) for (int dx = -9; dx <= 9; dx += 3) { sum += MathF.Max(Isle.Sea, L(x + dx, y + dy)); n++; } broad[y * S + x] = sum / n; } });
float B(int x, int y) => broad[Math.Clamp(y, 0, S - 1) * S + Math.Clamp(x, 0, S - 1)];

void Dab(float x, float y, float r, float strength, float[]? to = null)
{
    to ??= ink; for (int j = (int)(y - r - 1); j <= y + r + 1; j++) for (int i = (int)(x - r - 1); i <= x + r + 1; i++) if (i >= 0 && j >= 0 && i < S && j < S) { float d = MathF.Sqrt((i - x) * (i - x) + (j - y) * (j - y)), a = strength * Math.Clamp(r + .5f - d, 0, 1); ref float v = ref to[j * S + i]; v = MathF.Max(v, a); }
}
void Pull(Vector2 a, Vector2 b, Vector2 bend, float r0, float r1, float strength, float[]? to = null) { float l = (b - a).Length(); int n = (int)(l * 2) + 2; for (int k = 0; k <= n; k++) { float t = k / (float)n; var p = Vector2.Lerp(Vector2.Lerp(a, bend, t), Vector2.Lerp(bend, b, t), t); Dab(p.X, p.Y, r0 + (r1 - r0) * t + .3f * (Noise(p.X / 5, p.Y / 5, 3) - .5f), strength * (.8f + .35f * Noise(p.X / 9, p.Y / 9, 4)), to); } }

// The sea: a wash along the coast that fades out, and waves in rows.
Parallel.For(0, S, y => { for (int x = 0; x < S; x++) if (L(x, y) < Isle.Sea)
{
    float near = 99; for (int a = 0; a < 24; a++) for (float r = 2; r < 34; r += 4) { float an = a * MathF.Tau / 24; if (Lf(x + MathF.Cos(an) * r, y + MathF.Sin(an) * r) > Isle.Sea) { near = MathF.Min(near, r); break; } }
    ink[y * S + x] = .22f * Step(34, 2, near) * (.7f + .6f * Noise(x / 26f, y / 26f, 7));
} });
for (int y = 14; y < S - 8; y += 15) for (int x = 10 + y / 15 % 2 * 14; x < S - 16; x += 28) { float px = x + 9 * (Hash(x, y, 1) - .5f), py = y + 7 * (Hash(x, y, 2) - .5f); if (L((int)px, (int)py) > Isle.Sea || L((int)px + 16, (int)py) > Isle.Sea || L((int)px + 8, (int)py - 5) > Isle.Sea || Hash(x, y, 3) < .35f) continue; for (int k = 0; k < 2; k++) Pull(new(px + k * 7, py), new(px + 7 + k * 7, py), new(px + 3.5f + k * 7, py - 4.5f), .35f, .55f, .42f); }

// Hills as the old painters saw them: from the side, one crest behind the other, dark at the top and lost in mist below. What is high rises on the paper.
float Lift(int x, int y) => MathF.Max(0, B(x, y) - 34) * .46f + MathF.Max(0, B(x, y) - 12) * .10f;
var source = new int[S * S]; Array.Fill(source, -1); Parallel.For(0, S, x =>
{
    // From the south to the north: only what stands higher than everything before it can be seen.
    int seen = S; for (int y = S - 1; y >= 0; y--) { int top = L(x, y) < Isle.Sea ? y : Math.Max(0, (int)(y - Lift(x, y))); for (int k = top; k < seen; k++) source[k * S + x] = y; seen = Math.Min(seen, top); }
});
Parallel.For(1, S - 1, y => { for (int x = 1; x < S - 1; x++)
{
    int i = y * S + x, from = source[i]; if (from < 0 || L(x, from) < Isle.Sea) continue; float lift = Lift(x, from), body = Step(3, 26, lift); if (body <= 0) continue;
    // Gullies run down the slope, and the side away from the light is darker. Snow stays white at the top.
    float side = B(x + 5, from) - B(x - 5, from), slope = Step(4, 30, MathF.Abs(side) + MathF.Abs(B(x, from + 5) - B(x, from - 5))), run = MathF.Atan2(from - 383, x - 480) * 22, vein = Noise(run + 3 * Noise(x / 14f, y / 14f, 18), lift / 46f, 19) * .6f + Noise(run * 2.3f, lift / 30f, 20) * .4f;
    float shade = Step(-10, 26, side); ink[i] = MathF.Max(ink[i], body * slope * (.10f + .30f * shade + .62f * Step(.50f, .74f, vein) * (.35f + .65f * shade)) * (1 - .8f * Step(84, 104, lift - 14 * vein)));
} });
for (int y = 3; y < S - 3; y++) for (int x = 1; x < S - 1; x++) { int a = source[(y - 1) * S + x], b = source[y * S + x]; if (a < 0 || b < 0 || L(x, b) < Isle.Sea || b - a >= -0 && b - a < 5) continue; float strong = Step(4, 50, Math.Abs(b - a)); if (Lift(x, b) > 2) Dab(x, y, .35f + 1.5f * strong * (.5f + Noise(x / 21f, y / 21f, 16)), .45f + .5f * strong); }
// The coast in one dark line that swells.
for (int y = 1; y < S - 1; y++) for (int x = 1; x < S - 1; x++) if (L(x, y) >= Isle.Sea && (L(x - 1, y) < Isle.Sea || L(x + 1, y) < Isle.Sea || L(x, y - 1) < Isle.Sea || L(x, y + 1) < Isle.Sea)) Dab(x, y, .5f + 1.3f * MathF.Pow(Noise(x / 30f, y / 30f, 15), 1.6f), .9f);

// What grows there: maples in vermilion dots, reeds, blossom, bare winter wood. Never on a road.
for (int y = 6; y < S - 6; y += 8) for (int x = 6; x < S - 6; x += 8)
{
    float px = x + 7 * (Hash(x, y, 21) - .5f), py = y + 7 * (Hash(x, y, 22) - .5f), wx = corner.X + px * M, wz = corner.Y + py * M; float h = Lf(px, py); if (h < Isle.Sea + 2.5f || h > 130 || Isle.RoadOff(wx, wz) < 16 || h > 62 || Noise(px / 34, py / 34, 23) * .6f + Noise(px / 13, py / 13, 24) * .4f < .43f + .1f * Hash(x, y, 25) || Isle.Places.Any(q => Vector2.Distance(new(q.At.X, q.At.Z), new(wx, wz)) < q.Radius + 12)) continue; var c = new Vector2(px, py);
    switch (Isle.At(new(wx + 260 * (Noise(px / 22, py / 22, 26) - .5f), 0, wz + 260 * (Noise(px / 22, py / 22, 27) - .5f))))
    {
        case Region.Red: Pull(c + new Vector2(0, 4), c, c + new Vector2(.6f, 2), .4f, .3f, .7f); for (int k = 0; k < 4; k++) Dab(px + 5 * (Hash(x, y, 30 + k) - .5f), py - 1.5f + 4 * (Hash(x, y, 40 + k) - .5f), .8f + .9f * Hash(x, y, 50 + k), .75f, red); break;
        case Region.Rain: for (int k = -1; k <= 1; k++) Pull(c + new Vector2(k * 1.3f, 3), c + new Vector2(k * 3.2f, -3), c + new Vector2(k * 1.3f, -1), .4f, .2f, .5f); break;
        case Region.White: Pull(c + new Vector2(0, 4), c, c + new Vector2(-.6f, 2), .4f, .3f, .55f); for (int k = 0; k < 5; k++) Dab(px + 6 * (Hash(x, y, 30 + k) - .5f), py - 1.5f + 4 * (Hash(x, y, 40 + k) - .5f), .5f + .3f * Hash(x, y, 50 + k), .30f, red); break;
        case Region.Shut: Pull(c + new Vector2(0, 4), c - new Vector2(0, 4), c, .5f, .2f, .65f); Pull(c, c + new Vector2(2.6f, -2), c + new Vector2(1, -.6f), .3f, .2f, .5f); Pull(c + new Vector2(0, 1), c + new Vector2(-2.6f, -1), c + new Vector2(-1, .4f), .3f, .2f, .5f); break;
    }
}
// Roads: the paper is wiped clean, and two pale lines of dots go along.
foreach (var bed in Isle.Beds) { for (int i = 0; i + 1 < bed.Count; i++) for (float t = 0; t < 1; t += .12f) { var p = Vector3.Lerp(bed[i], bed[i + 1], t); float cx = (p.X - corner.X) / M, cy = (p.Z - corner.Y) / M; for (int y = (int)cy - 4; y <= cy + 4; y++) for (int x = (int)cx - 4; x <= cx + 4; x++) if (x >= 0 && y >= 0 && x < S && y < S) { float keep = Step(1.2f, 4, MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy))); int q = y * S + x; ink[q] = MathF.Min(ink[q], .06f + keep); red[q] = MathF.Min(red[q], keep); } } }
foreach (var bed in Isle.Beds) { float since = 0; for (int i = 0; i + 1 < bed.Count; i++) { Vector2 a = new((bed[i].X - corner.X) / M, (bed[i].Z - corner.Y) / M), b = new((bed[i + 1].X - corner.X) / M, (bed[i + 1].Z - corner.Y) / M); float l = (b - a).Length(); for (float t = 0; t < l; t += .4f) { since += .4f; if (since % 6 < 3.6f) { var p = Vector2.Lerp(a, b, t / l); Dab(p.X, p.Y, .55f, .62f); } } } }

var o = new byte[S * S * 4]; for (int i = 0; i < S * S; i++)
{
    int x = i % S, y = i / S; float rim = Step(0, 26, MathF.Min(MathF.Min(x, y), MathF.Min(S - 1 - x, S - 1 - y)) + 14 * (Noise(x / 20f, y / 20f, 61) - .5f)), black = ink[i] * rim * (.9f + .2f * Noise(x / 2.2f, y / 2.2f, 62)), under = red[i] * rim * .85f, cover = Math.Clamp(1 - (1 - black) * (1 - under), 0, 1), share = cover > .001f ? Math.Clamp(black / cover, 0, 1) : 0;
    o[i * 4] = (byte)(255 * (share * .075f + (1 - share) * .72f)); o[i * 4 + 1] = (byte)(255 * (share * .06f + (1 - share) * .17f)); o[i * 4 + 2] = (byte)(255 * (share * .055f + (1 - share) * .10f)); o[i * 4 + 3] = (byte)(255 * cover);
}
string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!; File.WriteAllBytes(Path.Combine(Here(), "map.png"), Png.Write(new(S, S, 4, o)));
