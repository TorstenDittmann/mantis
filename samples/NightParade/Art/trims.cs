#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
// dotnet run -c Release --file samples/NightParade/Art/trims.cs            fits close shapes around what is painted on the leaf cards and prints the table for Island/Cuts.cs
// dotnet run -c Release --file samples/NightParade/Art/trims.cs -- check   says whether all of the paint still lies inside the shapes that the game has
using System.Globalization;
using System.Numerics;
using MantisProject.Island;

string folder = Path.Combine(AppContext.GetData("EntryPointFileDirectoryPath") as string ?? "samples/NightParade/Art", "island", "made"); const float Air = .0025f, Gutter = .035f; bool check = args.Contains("check"), good = true; double before = 0, after = 0;
(string Sheet, Vector4[] Cuts)[] sheets =
[
    ("boughs", [new(.012f, .488f, .012f, .488f), new(.512f, .988f, .012f, .488f), new(.030f, .470f, .505f, .940f), new(.515f, .985f, .515f, .985f)]),
    ("needles", [new(.02f, .48f, .02f, .49f), new(.52f, .98f, .02f, .49f), new(.02f, .48f, .52f, .99f), new(.52f, .98f, .52f, .99f)]),
    ("cedars", [new(.057f, .435f, .009f, .490f), new(.577f, .940f, .005f, .490f), new(.044f, .381f, .509f, .990f), new(.543f, .897f, .509f, .990f)]),
    ("leaves", [new(.02f, .245f, .515f, .985f), new(.325f, .52f, .70f, .985f), new(.514f, .748f, .53f, .985f), new(.754f, .988f, .53f, .985f)]),
];
foreach (var (sheet, cuts) in sheets)
{
    using var file = File.OpenRead(Path.Combine(folder, sheet + "-color.png")); var picture = Mantis.Game.Assets.ReadPng(file); int W = picture.Width, H = picture.Height; var bytes = picture.Pixels;
    foreach (var cut in cuts)
    {
        // What counts as painted is what the game draws of it: more than a third covered.
        var all = new List<Vector2>(); for (int y = (int)(cut.Z * H); y < (int)(cut.W * H); y++) { int first = -1, last = -1; for (int x = (int)(cut.X * W); x < (int)(cut.Y * W); x++) if (bytes[(y * W + x) * 4 + 3] > 85) { if (first < 0) first = x; last = x; } if (first >= 0) foreach (int x in (int[])[first, last + 1]) { all.Add(new((float)x / W, (float)y / H)); all.Add(new((float)x / W, (y + 1f) / H)); } }
        // The paint of the neighbours, which no shape may touch. Only its edge counts.
        bool Paint(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && bytes[(y * W + x) * 4 + 3] > 40; var foreign = new List<Vector2>(); for (int y = Math.Max(0, (int)((cut.Z - Gutter) * H)); y < Math.Min(H, (cut.W + Gutter) * H); y++) for (int x = Math.Max(0, (int)((cut.X - Gutter) * W)); x < Math.Min(W, (cut.Y + Gutter) * W); x++) if ((x + 1 <= cut.X * W || x >= cut.Y * W || y + 1 <= cut.Z * H || y >= cut.W * H) && Paint(x, y)) foreign.Add(new((x + .5f) / W, (y + .5f) / H));
        var hull = Hull(all); float area = (cut.Y - cut.X) * (cut.W - cut.Z);
        if (check)
        {
            if (!Cuts.Of.TryGetValue(cut, out var has)) { Console.WriteLine($"{sheet} {cut} has no shape"); good = false; continue; }
            foreach (var (name, shape) in new[] { ("four", has.Four), ("six", has.Six), ("fold", Ring(has.Fold)) }) { float worst = hull.Max(p => Outside(shape, p)); if (worst > .0021f) { good = false; Console.WriteLine($"{sheet} {cut}: {name} leaves paint outside, {worst * W:0} points of the sheet"); } before += area; after += Area(shape); }
            continue;
        }
        // The edges that a shape may have: those of the paint with some air around it, and those of the square, which keep it off its neighbour.
        var edges = new List<(Vector2 N, float D)>(); for (int i = 0; i < hull.Count; i++) { var d = hull[(i + 1) % hull.Count] - hull[i]; if (d.Length() < .006f) continue; var n = Vector2.Normalize(new(d.Y, -d.X)); edges.Add((n, Vector2.Dot(n, hull[i]) + Air)); }
        for (int a = 0; a < 36; a++) { var (s, c) = MathF.SinCos(a * MathF.Tau / 36); var n = new Vector2(c, s); edges.Add((n, hull.Max(p => Vector2.Dot(n, p)) + Air)); } foreach (var (n, d) in ((Vector2, float)[])[(Vector2.UnitX, cut.Y), (-Vector2.UnitX, -cut.X), (Vector2.UnitY, cut.W), (-Vector2.UnitY, -cut.Z)]) edges.Add((n, d)); edges = [.. edges.OrderBy(e => MathF.Atan2(e.N.Y, e.N.X))];
        var four = Best(edges, 4, cut, foreign); var six = Best(edges, 6, cut, foreign); var fold = Fold(hull, cut);
        Console.WriteLine($"        // {sheet}: of the square {Area(four) / area:0%}, {Area(six) / area:0%} and {Area(Ring(fold)) / area:0%}, the paint alone {Area([.. hull]) / area:0%}\n        [new({F(cut.X)}, {F(cut.Y)}, {F(cut.Z)}, {F(cut.W)})] = new([{Say(four)}],\n            [{Say(six)}],\n            [{Say(fold)}]),");
    }
}
if (check) { Console.WriteLine(good ? $"All paint lies inside. The shapes have {after / before:0%} of the surface of their squares." : "Run this tool without check and put its table into Island/Cuts.cs."); return good ? 0 : 1; }
return 0;

static string F(float v) => v.ToString("0.0###", CultureInfo.InvariantCulture).TrimStart('0') + "f";
static string Say(Vector2[] all) => string.Join(", ", all.Select(p => $"new({F(p.X)}, {F(p.Y)})"));
static float Area(Vector2[] p) { float s = 0; for (int i = 0; i < p.Length; i++) { var (a, b) = (p[i], p[(i + 1) % p.Length]); s += a.X * b.Y - b.X * a.Y; } return MathF.Abs(s) / 2; }
// Low left, low middle, low right, then the same above: as the points of a folded card lie.
static Vector2[] Ring(Vector2[] f) => [f[0], f[1], f[2], f[5], f[4], f[3]];
static float Outside(Vector2[] shape, Vector2 p) { float worst = float.MinValue, turn = 0; for (int i = 0; i < shape.Length; i++) { var (a, b) = (shape[i], shape[(i + 1) % shape.Length]); turn += a.X * b.Y - b.X * a.Y; } for (int i = 0; i < shape.Length; i++) { var (a, b) = (shape[i], shape[(i + 1) % shape.Length]); var d = b - a; if (d.Length() < 1e-5f) continue; var n = Vector2.Normalize(new(d.Y, -d.X)) * MathF.Sign(turn); worst = MathF.Max(worst, Vector2.Dot(n, p - a)); } return worst; }
static List<Vector2> Hull(List<Vector2> all)
{
    var p = all.Distinct().OrderBy(q => q.X).ThenBy(q => q.Y).ToList(); List<Vector2> Half(IEnumerable<Vector2> some) { var o = new List<Vector2>(); foreach (var q in some) { while (o.Count > 1 && Cross(o[^1] - o[^2], q - o[^2]) <= 0) o.RemoveAt(o.Count - 1); o.Add(q); } o.RemoveAt(o.Count - 1); return o; }
    return [.. Half(p), .. Half(p.AsEnumerable().Reverse())];
}
static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
static bool In(Vector2 p, Vector4 cut) => p is { X: >= 0 and <= 1, Y: >= 0 and <= 1 } && p.X > cut.X - Gutter && p.X < cut.Y + Gutter && p.Y > cut.Z - Gutter && p.Y < cut.W + Gutter;
// The smallest shape with so many corners whose edges are among these. Each part of the way round is solved once for every edge that one may begin with.
static Vector2[] Best(List<(Vector2 N, float D)> edges, int corners, Vector4 cut, List<Vector2> foreign)
{
    bool Square((Vector2 N, float D) e) => e.N.X * e.N.Y == 0 && (e.D == cut.Y || e.D == -cut.X || e.D == cut.W || e.D == -cut.Z); int n = edges.Count; Vector2? Meet(int a, int b) { var (e, f) = (edges[a], edges[b]); float det = Cross(e.N, f.N); if (det < .05f) return null; var p = new Vector2(e.D * f.N.Y - f.D * e.N.Y, f.D * e.N.X - e.D * f.N.X) / det; return In(p, cut) ? p : null; }
    var meet = new Vector2?[n, n]; for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) meet[a, b] = a == b ? null : Meet(a, b);
    float least = float.MaxValue; Vector2[] best = []; var way = new int[corners];
    void Go(int depth, float area)
    {
        if (depth == corners) { if (meet[way[^1], way[0]] is not { } last) return; var p = new Vector2[corners]; p[^1] = last; for (int i = 0; i + 1 < corners; i++) p[i] = meet[way[i], way[i + 1]]!.Value; for (int i = 0; i < corners; i++) { var m = edges[way[i]].N; if (Vector2.Dot(p[i] - p[(i + corners - 1) % corners], new(-m.Y, m.X)) < 0) return; } float s = Area(p); if (s < least && !foreign.Any(q => Outside(p, q) < 0)) (least, best) = (s, p); return; }
        for (int k = way[depth - 1] + 1; k < n; k++) if (meet[way[depth - 1], k] != null) { way[depth] = k; Go(depth + 1, area); }
    }
    // Six corners out of some forty edges are too many ways, so the edges that say almost the same are left out.
    if (corners > 4) { var few = new List<(Vector2 N, float D)>(); foreach (var e in edges) if (few.Count == 0 || MathF.Abs(Cross(few[^1].N, e.N)) > .16f || Square(e) && !few.Contains(e)) few.Add(e); if (few.Count < edges.Count) return Best(few, corners, cut, foreign); }
    for (int a = 0; a < n; a++) { way[0] = a; Go(1, 0); } if (best.Length == 0) throw new("No shape fits " + cut); return best;
}
// Two upright edges, and a corner in the middle of the square above and below, because the card is folded there.
static Vector2[] Fold(List<Vector2> hull, Vector4 cut)
{
    float mid = (cut.X + cut.Y) / 2, l = MathF.Max(hull.Min(p => p.X) - Air, cut.X), r = MathF.Min(hull.Max(p => p.X) + Air, cut.Y); bool In(Vector2 p, Vector4 c) => p.X > c.X - .001f && p.X < c.Y + .001f && p.Y > c.Z - .001f && p.Y < c.W + .001f;
    (float, float, float) Side(int s)
    {
        float least = float.MaxValue; (float, float, float) best = default; float top = hull.Max(p => p.Y * s) + Air;
        for (int k = 0; k <= 200; k++)
        {
            float m = top - .08f + k * .0008f, a = float.MinValue, b = float.MinValue; if (hull.Any(p => MathF.Abs(p.X - mid) < .004f && p.Y * s + Air > m)) continue;
            foreach (var p in hull) { if (p.X < mid - .004f) a = MathF.Max(a, m + (p.Y * s + Air - m) * (mid - l) / (mid - p.X)); if (p.X > mid + .004f) b = MathF.Max(b, m + (p.Y * s + Air - m) * (r - mid) / (p.X - mid)); }
            float size = (a + m) * (mid - l) + (b + m) * (r - mid); if (!In(new(mid, m * s), cut) || !In(new(l, a * s), cut) || !In(new(r, b * s), cut)) continue; if (size < least) (least, best) = (size, (a * s, m * s, b * s));
        }
        if (least == float.MaxValue) { float flat = s > 0 ? cut.W : cut.Z; return (flat, flat, flat); } return best;
    }
    var (a0, m0, b0) = Side(-1); var (a1, m1, b1) = Side(1); return [new(l, a0), new(mid, m0), new(r, b0), new(l, a1), new(mid, m1), new(r, b1)];
}
