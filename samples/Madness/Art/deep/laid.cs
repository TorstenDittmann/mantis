#!/usr/bin/env dotnet
// Lay the scarf over Gedney as he lies on the sledge of chapter 10, as cloth over his coat, and press the plaster on the skin of his neck.
// Both are kept in Art/deep/laid, where the game reads them. Run this again when his coat, his face or the way he lies has changed.
// Usage: dotnet run -c Release samples/Madness/Art/deep/laid.cs
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../Game.csproj
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject;
using static System.MathF;
using Path = System.IO.Path;

foreach (string group in (string[])["c10", .. Outfit.Groups("gedney")]) Stock.Of(group);
var sledge = new Wrapped(Matrix4x4.Identity); foreach (float _ in sledge.Load()) if (sledge.Lies != null) break;
var (_, limbs) = sledge.Lies!.Value; var bind = Wardrobe.Worlds(Wardrobe.Rest); Vector3 Bone(string name) => limbs[Wardrobe.Bone(name)].Translation;
Vector3 neck = Bone("neck_01"), head = Bone(Wardrobe.Rest.Any(b => b.Name == "Head") ? "Head" : "head"), axis = Vector3.Normalize(head - neck), up = Vector3.Normalize(Vector3.UnitY - axis * axis.Y), side = Vector3.Cross(axis, up);

// His coat and his skin as they are when he lies there.
var skin = new List<(Vector3 A, Vector3 B, Vector3 C)>(); var coat = new List<(Vector3 P, Vector3 N)>();
foreach (var part in Wardrobe.Cut("gedney", 2).Parts)
{
    var v = part.Mesh.Vertices; var at = new Vector3[v.Length]; var n = new Vector3[v.Length]; var move = part.Palette.Select(b => Matrix4x4.Invert(bind[b], out var undo) ? undo * limbs[b] : default).ToArray();
    for (int i = 0; i < v.Length; i++) { var w = part.Influences[i]; foreach (var (joint, much) in ((int, float)[])[(w.A, w.Weights.X), (w.B, w.Weights.Y), (w.C, w.Weights.Z), (w.D, w.Weights.W)]) if (much > 0) { at[i] += Vector3.Transform(v[i].Position, move[joint]) * much; n[i] += Vector3.TransformNormal(v[i].Normal, move[joint]) * much; } n[i] = Vector3.Normalize(n[i]); }
    Console.WriteLine($"{part.Name}: {v.Length} corners, {at.Aggregate(Vector3.Min):F2} to {at.Aggregate(Vector3.Max):F2}");
    if (part.Name == "skin") { var ids = part.Mesh.Indices!; for (int i = 0; i < ids.Length; i += 3) skin.Add((at[ids[i]], at[ids[i + 1]], at[ids[i + 2]])); }
    if (part.Name is "cloth" or "skin") for (int i = 0; i < at.Length; i++) if (at[i].Z > head.Z - .05f && at[i].Z < neck.Z + .62f) coat.Add((at[i], n[i]));
}
Console.WriteLine($"neck {neck:F3}, head {head:F3}, up {up:F2}, side {side:F2}, {skin.Count} triangles of skin, {coat.Count} corners of cloth");

Casts.Folder = Path.Combine(Path.GetDirectoryName(Here())!, "laid"); if (args.Length == 0 || args[0] == "scarf") Casts.Of("scarf", Scarf); if (args.Length == 0 || args[0] == "plaster") Casts.Of("plaster", Plaster);
foreach (string line in Casts.Made) Console.WriteLine(line);
static string Here([CallerFilePath] string file = "") => file;

Mesh Scarf()
{
    // Balls just below his coat stand for it.
    const float Ball = .030f; var balls = new List<Vector3>(); foreach (var (p, n) in coat) { var c = p - n * Ball; if (balls.All(b => Vector3.DistanceSquared(b, c) > .023f * .023f)) balls.Add(c); }
    var under = balls.Select(b => ClothCollider.Sphere(b, Ball)).ToList(); under.Add(ClothCollider.Box(new(0, .322f, .05f), new(.31f, .04f, 1.16f), Quaternion.Identity)); under.Add(ClothCollider.Plane(default, Vector3.UnitY)); Console.WriteLine($"{balls.Count} balls");
    float Over(float x, float z) { float top = .362f; foreach (var b in balls) { if (b.Z < neck.Z + .03f) continue; float d = (b.X - x) * (b.X - x) + (b.Z - z) * (b.Z - z), r = Ball + .015f; if (d < r * r) top = Max(top, b.Y + Ball); } return top; }

    // Where its middle runs before it is let go: around the back of his neck, one end over his arm and out over the edge of the sledge, the other straight down his chest.
    var way = new List<(Vector3 P, Vector3 N)>(); (Vector3, Vector3) Along(Vector2 a, Vector2 b, Vector2 c, float t) { var p = a * (1 - t) * (1 - t) + b * 2 * t * (1 - t) + c * t * t; return (new(p.X, 0, p.Y), Vector3.UnitY); }
    var far = new List<(Vector3 P, Vector3 N)>(); var down = new List<(Vector3 P, Vector3 N)>(); float s = Sign(side.X); // The side that one sees him from.
    for (int k = 1; k <= 60; k++) { float t = k / 60f; far.Add(Along(new(neck.X + s * .095f, neck.Z + .09f), new(neck.X + s * .13f, neck.Z + .24f), new(neck.X + s * .52f, neck.Z + .22f), t)); if (k <= 44) down.Add(Along(new(neck.X - s * .100f, neck.Z + .03f), new(neck.X - s * .110f, neck.Z + .22f), new(neck.X - s * .055f, neck.Z + .64f), t)); }
    void Lift(List<(Vector3 P, Vector3 N)> line) { float high = 0; for (int k = 0; k < line.Count; k++) { var p = line[k].P; float top = Over(p.X, p.Z) + .030f; high = Abs(p.X) > .36f ? Max(top, high - .002f) : top; line[k] = (p with { Y = high }, Vector3.UnitY); } }
    Lift(far); Lift(down); way.AddRange(Enumerable.Reverse(down)); int first = way.Count;
    for (int k = 0; k <= 24; k++) { float a = k / 24f * PI; var (sin, cos) = SinCos(a); way.Add((new(neck.X - s * cos * .088f, float.Lerp(down[0].P.Y, neck.Y - .088f, Sqrt(Max(0, sin))), neck.Z + .06f - .070f * sin), Vector3.Normalize(new(-s * cos, .02f - sin + (1 - sin) * 1.2f, 0)))); } int last = way.Count; way.AddRange(far);
    for (int turn = 0; turn < 6; turn++) for (int k = 1; k + 1 < way.Count; k++) way[k] = ((way[k - 1].P + way[k].P * 2 + way[k + 1].P) / 4, Vector3.Normalize(way[k - 1].N + way[k].N * 2 + way[k + 1].N));
    const float Step = .017f, Broad = .165f; const int Across = 10; var line2 = new List<(Vector3 P, Vector3 N, bool Kept)>(); float gone = 0, next = 0; for (int k = 0; k + 1 < way.Count; k++) { float d = Vector3.Distance(way[k].P, way[k + 1].P); while (next <= gone + d) { float t = (next - gone) / d; line2.Add((Vector3.Lerp(way[k].P, way[k + 1].P, t), Vector3.Normalize(Vector3.Lerp(way[k].N, way[k + 1].N, t)), k > first + 4 && k < last - 5)); next += Step; } gone += d; }
    int rows = line2.Count; var flat = new Vector3[rows * (Across + 1)]; var start = new Vector3[flat.Length]; var threads = new List<int>(); bool[] kept = new bool[flat.Length];
    for (int j = 0; j < rows; j++) for (int i = 0; i <= Across; i++)
    {
        int o = j * (Across + 1) + i; float x = i / (float)Across - .5f; flat[o] = new(x * Broad, 0, j * Step); var ahead = Vector3.Normalize(line2[Math.Min(rows - 1, j + 1)].P - line2[Math.Max(0, j - 1)].P); var right = Vector3.Normalize(Vector3.Cross(line2[j].N, ahead)); kept[o] = line2[j].Kept;
        // Around the neck it is gathered in folds.
        float tight = line2[j].Kept ? .42f : 1; start[o] = line2[j].P + right * (x * Broad * tight) + line2[j].N * (line2[j].Kept ? .008f * Sin(x * 22) : 0); if (i < Across && j + 1 < rows) threads.AddRange([o, o + Across + 1, o + 1, o + 1, o + Across + 1, o + Across + 2]);
    }
    var design = new ClothDesign(flat, threads.ToArray()); var cloth = new Cloth(design, p => line2[(int)Round(p.Z / Step)].Kept ? 0 : float.PositiveInfinity, new() { Weight = .5f, Stiffness = .08f, Friction = .9f, Damping = .5f, Drag = .1f, Room = .009f, LayerRoom = .010f, Steps = 10, JumpDistance = 50 });
    cloth.Reset(start); for (int t = 0; t < 420; t++) cloth.Step(start, null, under.ToArray());

    if (args.Contains("--say")) for (int j = 0; j < rows; j += 2) { Vector3 now = cloth.At(j * (Across + 1) + Across / 2), was = line2[j].P; Console.WriteLine($"{j,3} from {was:F2} to {now:F2}, coat {Over(now.X, now.Z):F2} {(line2[j].Kept ? "kept" : "")}"); }

    // A finer surface through the same points.
    const int Fine = 4; int wide = Across * Fine, high2 = (rows - 1) * Fine; Vector3 P(int j, int i) => cloth.At(Math.Clamp(j, 0, rows - 1) * (Across + 1) + Math.Clamp(i, 0, Across));
    static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    var net = new Vector3[high2 + 1, wide + 1]; for (int j = 0; j <= high2; j++) for (int i = 0; i <= wide; i++) { int J = Math.Min(rows - 2, j / Fine), I = Math.Min(Across - 1, i / Fine); float v = j / (float)Fine - J, u = i / (float)Fine - I; Vector3 Row(int q) => Curve(P(q, I - 1), P(q, I), P(q, I + 1), P(q, I + 2), u); net[j, i] = Curve(Row(J - 1), Row(J), Row(J + 1), Row(J + 2), v); }
    Vector3 Ahead(int j, int i) => Vector3.Normalize(net[Math.Min(high2, j + 1), i] - net[Math.Max(0, j - 1), i]); Vector3 Out(int j, int i) => Vector3.Normalize(Vector3.Cross(Ahead(j, i), net[j, Math.Min(wide, i + 1)] - net[j, Math.Max(0, i - 1)]));
    // Thick wool: an upper and a lower side with a round edge between them, and at both ends some rows that were knitted the other way.
    var made = new List<Vertex>(); var ids = new List<uint>(); int ring = 2 * (wide + 1); var places = new Vector3[(high2 + 1) * ring];
    for (int j = 0; j <= high2; j++) for (int k = 0; k < ring; k++)
    {
        bool top = k <= wide; int i = top ? k : ring - 1 - k; float x = i / (float)wide * 2 - 1, end = Min(j, high2 - j) * Step / Fine, thick = .0050f * Pow(Max(0, 1 - Pow(Abs(x), 7)), .5f) * Min(1, .35f + end * 130) + (end < .034f ? .0011f * Sin(end * Tau / .0062f) : 0) + (Abs(x) > .86f ? .0010f : 0) * (1 - Pow(Abs(x), 20)); places[j * ring + k] = net[j, i] + Out(j, i) * (top ? thick : -thick * .7f);
    }
    var soft = new Vector3[places.Length]; void Face(int a, int b, int c) { var n = Vector3.Cross(places[b] - places[a], places[c] - places[a]); soft[a] += n; soft[b] += n; soft[c] += n; ids.Add((uint)a); ids.Add((uint)b); ids.Add((uint)c); }
    for (int j = 0; j < high2; j++) for (int k = 0; k < ring; k++) { int a = j * ring + k, b = j * ring + (k + 1) % ring, c = a + ring, d = b + ring; Face(a, c, b); Face(b, c, d); }
    for (int i = 0; i < places.Length; i++) { int j = i / ring, k = i % ring; bool top = k <= wide; int q = top ? k : ring - 1 - k; made.Add(new(places[i], Vector3.Normalize(soft[i]), Vector4.One, new((q / (float)wide - .5f) * Broad * (top ? 1 : -1), j * Step / Fine))); }
    // Yarns, two and two, that hang or lie as they want to.
    foreach (bool tail in (bool[])[false, true]) for (int k = 0; k < 17; k++) for (int twin = 0; twin < 2; twin++)
    {
        int j = tail ? high2 : 0, i = (int)Round((k + .5f) / 17 * wide); var p = net[j, i]; var dir = Vector3.Normalize(Ahead(j, i) * (tail ? 1 : -1) + new Vector3(Noise(k, twin), 0, Noise(k + 40, twin)) * .30f); var line = new Vector3[8]; line[0] = p - dir * .004f;
        for (int m = 1; m < 8; m++) { dir = Vector3.Normalize(dir + new Vector3(Noise(k * 3 + m, twin + 5) * .22f, -.30f, Noise(k * 3 + m, twin + 9) * .22f)); var q = line[m - 1] + dir * .0085f; for (int again = 0; again < 3; again++) foreach (var b in balls) { var off = q - b; float d = off.Length(); if (d < Ball + .004f) q = b + off / d * (Ball + .004f); } line[m] = q; }
        var yarn = Keepsakes.Wire(null, null, line, t => .0017f + .0005f * Sin(t * 26) - .0006f * t, false, 6); uint at = (uint)made.Count; foreach (var v in yarn.Vertices) made.Add(v); foreach (uint v in yarn.Indices!) ids.Add(at + v);
    }
    Console.WriteLine($"scarf: {rows} rows, ends at {net[0, wide / 2]:F2} and {net[high2, wide / 2]:F2}"); return new([.. made], [.. ids]);
}
static float Noise(int a, int b) => Maker.Hash(a, b) * 2 - 1;

Mesh Plaster()
{
    var middle = Vector3.Lerp(neck, head, 1) - axis * .030f; const float Around = .075f; var near = skin.Where(t => Vector3.Distance(t.A, middle) < .16f).ToArray();
    // The skin that a ray from outside comes to first.
    Vector3 Skin(float along, float z)
    {
        float a = 1.32f + along / Around; var o = up * Cos(a) + side * Sin(a); var from = middle + axis * z + o * .20f; float best = .20f - Around; foreach (var (A, B, C) in near)
        {
            var e = B - A; var f = C - A; var h = Vector3.Cross(-o, f); float det = Vector3.Dot(e, h); if (Abs(det) < 1e-12f) continue; var q = from - A; float u = Vector3.Dot(q, h) / det; if (u < 0 || u > 1) continue; var r = Vector3.Cross(q, e); float v = Vector3.Dot(-o, r) / det; if (v < 0 || u + v > 1) continue; float t = Vector3.Dot(f, r) / det; if (t > .05f && t < best) best = t;
        }
        return from - o * best;
    }
    const float Small = .92f; const float Reach = .062f, Cell = .0015f; int size = (int)(Reach / Cell); var map = new Vector3[2 * size + 1, 2 * size + 1]; for (int i = -size; i <= size; i++) for (int j = -size; j <= size; j++) map[i + size, j + size] = Skin(i * Cell, j * Cell);
    // What is pressed on bridges the small hollows.
    for (int turn = 0; turn < 5; turn++) { var was = (Vector3[,])map.Clone(); for (int i = 1; i < 2 * size; i++) for (int j = 1; j < 2 * size; j++) map[i, j] = (was[i, j] * 4 + was[i - 1, j] + was[i + 1, j] + was[i, j - 1] + was[i, j + 1]) / 8; }
    Vector3 At(Vector2 p) { float x = Math.Clamp(p.X / Cell + size, 0, 2 * size - .001f), y = Math.Clamp(p.Y / Cell + size, 0, 2 * size - .001f); int i = (int)x, j = (int)y; return Vector3.Lerp(Vector3.Lerp(map[i, j], map[i + 1, j], x - i), Vector3.Lerp(map[i, j + 1], map[i + 1, j + 1], x - i), y - j); }
    Vector3 Normal(Vector2 p) { const float E = .003f; var n = Vector3.Normalize(Vector3.Cross(At(p + new Vector2(E, 0)) - At(p - new Vector2(E, 0)), At(p + new Vector2(0, E)) - At(p - new Vector2(0, E)))); return Vector3.Dot(n, At(p) - middle) < 0 ? -n : n; }
    const float PadX = .027f * Small, PadY = .021f * Small; float Pad(Vector2 p) { float d = Max(Abs(p.X) - PadX, Abs(p.Y) - PadY); return .0034f * Math.Clamp(-d / .004f + .25f, 0, 1); }
    var made = new List<Vertex>(); var ids = new List<uint>(); void Sheet(int n, int m, Func<float, float, Vector2> where, Func<Vector2, float, float, float> high, Func<Vector2, float, float, Vector2> uv)
    {
        uint first = (uint)made.Count; var all = new Vector3[(n + 1) * (m + 1)]; for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++) { float u = i / (float)n, v = j / (float)m; var p = where(u, v); all[j * (n + 1) + i] = At(p) + Normal(p) * high(p, u, v); }
        for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++) { float u = i / (float)n, v = j / (float)m; var p = where(u, v); Vector3 Q(int a, int b) => all[Math.Clamp(b, 0, m) * (n + 1) + Math.Clamp(a, 0, n)]; var o = Vector3.Normalize(Vector3.Cross(Q(i + 1, j) - Q(i - 1, j), Q(i, j + 1) - Q(i, j - 1))); if (Vector3.Dot(o, Normal(p)) < 0) o = -o; made.Add(new(Q(i, j), o, Vector4.One, uv(p, u, v))); }
        // Its outer side must turn the way of the clock on the screen, whichever way his neck runs.
        bool other = Vector3.Dot(Vector3.Cross(all[1] - all[0], all[n + 1] - all[0]), Normal(where(0, 0))) < 0; for (uint j = 0; j < m; j++) for (uint i = 0; i < n; i++) { uint a = first + j * (uint)(n + 1) + i, b = a + 1, c = a + (uint)n + 1, d = c + 1; ids.AddRange(other ? [a, c, b, b, c, d] : [a, b, c, b, d, c]); }
    }
    Sheet(44, 34, (u, v) => new((u * 2 - 1) * (PadX + .001f), (v * 2 - 1) * (PadY + .001f)), (p, u, v) => Pad(p) - .0004f, (p, u, v) => new(p.Length(), 2 + v));
    // Three tapes at the same distance, cut to the same length. Then two that hold their ends.
    foreach (var (at0, turn, half0) in ((Vector2, float, float)[])[(new(0, -.0155f), 0, .046f), (new(0, .0155f), 0, .046f), (new(-.040f, 0), PI / 2, .030f), (new(.040f, 0), PI / 2, .030f)])
    {
        var (at, half) = (at0 * Small, half0 * Small); var way = new Vector2(Cos(turn), Sin(turn)); var across = new Vector2(-way.Y, way.X); bool holds = turn > 0; const float Half = .0068f * Small;
        Sheet(70, 14, (u, v) => at + way * ((u * 2 - 1) * (half + .0005f * Sin(v * 40))) + across * ((v * 2 - 1) * Half + .0003f * Sin(u * 50 + at.X * 900)), (p, u, v) =>
        {
            float rim = Min(Min(u, 1 - u) * 2 * half, Min(v, 1 - v) * 2 * Half), lies = .0009f * Min(1, rim / .0005f) - .0003f, pucker = .0003f * Sin(u * 90 + 5 * Sin(v * 4)) * Exp(-Pow((Abs(p.X) - PadX) / .006f, 2)); return Pad(p) + lies + pucker + (holds && Abs(Abs(p.Y) - .0155f * Small) < Half + .0004f ? .0008f : 0);
        }, (p, u, v) => new((u * 2 - 1) * half, v));
    }
    return new([.. made], [.. ids]);
}
