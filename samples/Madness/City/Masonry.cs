using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>One storey of a building: a plan that rises along a profile in courses of blocks, and that time has broken from above.</summary>
/// <param name="Sides">3 and more for a polygon, 0 for a circle, -5 for a star with five points.</param>
/// <param name="Shape">Its radius from the foot (0) to the top (1), as a share of <paramref name="Radius"/>.</param>
/// <param name="Ruin">How much of its height time has taken, from 0 to 1.</param>
internal sealed record Tier(int Sides, Vector3 Foot, Vector2 Radius, float Height, Func<float, float> Shape, float Ruin = 0, float Turn = 0, int Seed = 0)
{
    /// <summary>Share of blocks that are missing in the wall, and rows of openings.</summary>
    public float Holes { get; init; } = .012f;
    public int Doors { get; init; }
    /// <summary>How large its blocks are. Above 1 they differ in length and height, the crest is torn, and blocks near it are loose or gone.</summary>
    public float Stone { get; init; } = 1;
    /// <summary>Another part stands on top of it, so its crest is whole.</summary>
    public bool Bears { get; init; }
}

/// <summary>
/// Builds the stones of the Old Ones: dark blocks without mortar, about eight feet by five, whose joints, edges and gaps are real geometry up close and a
/// pattern from afar. The surface city_wall reads the same pattern: UV counts blocks along the wall and courses up.
/// </summary>
internal static class Masonry
{
    public const float Course = 1.5f, Long = 2.6f;
    /// <summary>How far each level may be off, in metres. Five levels, from single blocks to a handful of triangles.</summary>
    public static readonly float[] Error = [0, .10f, .75f, 2.2f, 5.5f];

    public static uint Mix(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263) ^ (uint)c * 2246822519u; h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; h *= 2654435769; return h ^ h >> 15; }
    public static float Hash(int a, int b, int c) => Mix(a, b, c) / 4294967296f;
    private static float Wave(float x, int seed) { int i = (int)MathF.Floor(x); float t = x - i; t = t * t * (3 - 2 * t); return Hash(i, seed, 71) * (1 - t) + Hash(i + 1, seed, 71) * t; }

    private sealed class Stones
    {
        public readonly List<Vertex> Vertices = []; public readonly List<uint> Order = []; public float Tint;
        public int Add(Vector3 at, Vector3 normal, float shade, float kind, Vector2 uv) { Vertices.Add(new(at, normal, new(shade, kind, Tint, 1), uv)); return Vertices.Count - 1; }
        public void Face(int a, int b, int c, int d) { Order.Add((uint)a); Order.Add((uint)b); Order.Add((uint)c); Order.Add((uint)a); Order.Add((uint)c); Order.Add((uint)d); }
        /// <summary>Four corners, counter-clockwise from outside.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float shade, float kind, Vector2 uv, Vector2 size = default) { var n = Vector3.Cross(b - a, c - a); float l = n.Length(); if (l < 1e-6f) { n = Vector3.Cross(c - a, d - a); l = n.Length(); if (l < 1e-6f) return; } n /= l; Face(Add(a, n, shade, kind, uv), Add(b, n, shade, kind, uv + new Vector2(size.X, 0)), Add(c, n, shade, kind, uv + size), Add(d, n, shade, kind, uv + new Vector2(0, size.Y))); }
    }

    // ---- The plan of a storey

    private sealed class Plan
    {
        public readonly Vector2[] Points; public readonly float[] Along; public readonly float Length; public readonly bool Round; private readonly Tier _tier;
        public Plan(Tier tier)
        {
            _tier = tier; Round = tier.Sides == 0; int n = Round ? 32 : tier.Sides < 0 ? 10 : tier.Sides; Points = new Vector2[n + 1]; float first = tier.Sides == 4 ? MathF.PI / 4 : 0, grow = tier.Sides == 4 ? MathF.Sqrt(2) : 1;
            for (int i = 0; i <= n; i++) { float a = first + MathF.Tau * i / n, r = grow * (tier.Sides < 0 && i % 2 == 1 ? .46f : 1); Points[i] = new(MathF.Sin(a) * r * tier.Radius.X, MathF.Cos(a) * r * tier.Radius.Y); }
            Along = new float[n + 1]; for (int i = 1; i <= n; i++) Along[i] = Along[i - 1] + Vector2.Distance(Points[i - 1], Points[i]); Length = Along[^1]; for (int i = 1; i <= n; i++) Along[i] /= Length;
        }
        /// <summary>The place on the plan and which way is out. The side is that of the point just after <paramref name="s"/>.</summary>
        public (Vector2 At, Vector2 Out) At(float s)
        {
            s -= MathF.Floor(s); int i = Array.BinarySearch(Along, s); if (i < 0) i = ~i - 1; i = Math.Clamp(i, 0, Points.Length - 2); float t = (s - Along[i]) / (Along[i + 1] - Along[i]); var way = Vector2.Normalize(Points[i + 1] - Points[i]); var at = Vector2.Lerp(Points[i], Points[i + 1], t);
            if (Round) { float a = MathF.Tau * (i + t) / (Points.Length - 1); at = new(MathF.Sin(a) * _tier.Radius.X, MathF.Cos(a) * _tier.Radius.Y); return (at, Vector2.Normalize(new(MathF.Sin(a) / _tier.Radius.X, MathF.Cos(a) / _tier.Radius.Y))); } var side = new Vector2(-way.Y, way.X); return (at, Vector2.Dot(side, at) < 0 ? -side : side);
        }
        /// <summary>Corners strictly between two places, the later one may be beyond 1.</summary>
        public void Corners(float from, float to, List<float> into) { if (Round) return; for (int turn = 0; turn < 2; turn++) foreach (float c in Along.AsSpan(1)) { float s = c + turn; if (s > from + 1e-4f && s < to - 1e-4f) into.Add(s); } into.Sort(); }
    }

    /// <summary>How high the wall still stands at a place of the plan, in courses.</summary>
    private static int Crest(Tier t, float s, int courses) => (int)MathF.Round(Line(t, s, courses));
    // The same without steps, so that a break can run straight through a block.
    private static float Line(Tier t, float s, int courses)
    {
        if (t.Bears || t.Ruin <= 0 && t.Stone <= 1) return courses; s -= MathF.Floor(s); float a = MathF.Tau * s, x = MathF.Cos(a), y = MathF.Sin(a); float broad = Wave(3 + 1.3f * x, t.Seed) * .5f + Wave(9 + 1.3f * y, t.Seed + 1) * .5f, fine = Wave(20 + 5 * x, t.Seed + 2) * .5f + Wave(40 + 5 * y, t.Seed + 3) * .5f;
        if (t.Stone > 1)
        {
            // Teeth, notches that run far down, and single blocks that stay when their neighbours are gone.
            float teeth = Wave(s * t.Radius.X * 6.28f / (Long * t.Stone * 1.6f), t.Seed + 4) - .5f, wide = Wave(s * t.Radius.X * 6.28f / (Long * t.Stone * 6), t.Seed + 5), crack = MathF.Max(0, .24f - wide) * 2.2f; float lost = MathF.Max(.10f, t.Ruin) * Math.Clamp((broad - .3f) * 2f + (fine - .5f) * .7f, 0, 1.1f) + crack * .6f + 3f / courses * (teeth + .5f); return Math.Clamp(courses * (1 - lost), MathF.Min(2, courses), courses);
        }
        float gone = t.Ruin * Math.Clamp((broad - .3f) * 2.2f + (fine - .5f) * .7f, 0, 1.15f); return Math.Clamp(courses * (1 - gone), MathF.Min(2, courses), courses);
    }

    /// <summary>One building as a mesh, with its foot at the origin.</summary>
    /// <param name="level">0 for single blocks, 1 for flat blocks, 2 to 4 for walls with fewer and fewer corners.</param>
    public static (Vertex[] Vertices, uint[] Order) Build(IReadOnlyList<Tier> tiers, int level)
    {
        var stones = new Stones(); foreach (var tier in tiers) { stones.Tint = Hash(tier.Seed, 5, 5); if (level == 4 && tiers.Count > 2 && tier.Radius.X * tier.Height < .12f * tiers.Max(t => t.Radius.X * t.Height)) continue; if (level <= 1) Blocks(stones, tier, level == 0); else Walls(stones, tier, level); }
        return ([.. stones.Vertices], [.. stones.Order]);
    }

    private static void Blocks(Stones stones, Tier tier, bool fine)
    {
        // A second wall behind the first one, so that no daylight comes through the joints.
        if (MathF.Min(tier.Radius.X, tier.Radius.Y) > 6 * tier.Stone) Walls(stones, tier with { Radius = tier.Radius - new Vector2(2.6f * tier.Stone) }, 2, lining: true);
        float big = tier.Stone; var plan = new Plan(tier); int courses = Math.Max(1, (int)MathF.Round(tier.Height / (Course * big))); float high = tier.Height / courses; var turn = Matrix4x4.CreateRotationY(tier.Turn); var cuts = new List<float>(); int sill = tier.Foot.Y < 0 ? (int)MathF.Round(-tier.Foot.Y / high) : 1;
        float Bed(int k) => big > 1 && k > 0 && k < courses ? (k + .55f * (Hash(k, tier.Seed, 8) - .5f)) * high : k * high;
        Vector3 On(Vector2 p, float share, float y, Vector2 way, float inward) { var q = p * share - way * inward; return Vector3.Transform(new Vector3(q.X, y, q.Y), turn) + tier.Foot; }
        Vector3 Way(Vector2 way, float up) { var n = Vector3.Normalize(new Vector3(way.X, up, way.Y)); return Vector3.TransformNormal(n, turn); }
        float Share(int k) => tier.Shape(Math.Clamp((float)k / courses, 0, 1)); int lowest = courses; float thick = 2.2f * big;
        for (int k = 0; k < courses; k++)
        {
            // A course leans when the wall leans, and stands upright where the profile jumps.
            float below = Share(k), above = Share(k + 1), jump = MathF.Abs(above - below) * tier.Radius.X; if (jump > high * .85f) above = below; float mean = MathF.Max(.02f, (below + above) / 2), lean = (below - above) * MathF.Min(tier.Radius.X, tier.Radius.Y) / high;
            int count = Math.Max(3, (int)MathF.Round(plan.Length * mean / (Long * big))); float shift = Hash(k, tier.Seed, 1), y0 = Bed(k), y1 = Bed(k + 1); float bevel = fine ? .07f * big : 0, deep = fine ? .09f * big : 0;
            for (int j = 0; j < count; j++)
            {
                float Cut(int i) => big > 1 ? (i - shift + .6f * (Hash(i % count, k, tier.Seed + 9) - .5f)) / count : (i - shift) / count; float s0 = Cut(j), s1 = Cut(j + 1); if (s0 < 0) { s0 += 1; s1 += 1; } float middle = (s0 + s1) / 2; int crest = Crest(tier, middle, courses); if (crest < lowest) lowest = crest;
                // Great blocks break where the line of the ruin crosses them.
                float left = k + 1, right = k + 1; if (big > 1)
                {
                    (left, right) = (Line(tier, s0, courses), Line(tier, s1, courses)); if (MathF.Max(left, right) < k + .15f) continue;
                    // Where the break is steep the block is short, else its top slopes.
                    float steep = left - right; if (MathF.Abs(steep) > .9f && MathF.Min(left, right) < k + 1)
                    {
                        float keep = Math.Clamp((MathF.Max(left, right) - k - .5f) / MathF.Abs(steep) + .25f * (Hash(j, k, tier.Seed + 12) - .5f), 0, 1); if (keep < .08f) continue;
                        if (steep > 0) s1 = s0 + (s1 - s0) * keep; else s0 = s1 - (s1 - s0) * keep; (left, right) = (k + 1, k + 1);
                    }
                    else (left, right) = (MathF.Max(k + .1f, MathF.Min(k + 1, left)), MathF.Max(k + .1f, MathF.Min(k + 1, right)));
                    crest = Math.Max(crest, k + 1);
                }
                else if (k >= crest) continue;
                float Y(float u) => y1 - (y1 - y0) * Math.Clamp(k + 1 - float.Lerp(left, right, u), 0, 1); uint mix = Mix(j, k, tier.Seed); bool top = k >= crest - 1 || MathF.Min(left, right) < k + 1, broken = (tier.Ruin > 0 || big > 1) && k >= crest - (big > 1 ? 5 : 2), loose = big > 1 && k >= crest - 4, hole = k > 0 && !top && (mix & 1023) < tier.Holes * 1024;
                int storey = big > 1 ? (k - sill) % 13 : k - sill; int upper = big > 1 ? (k - sill) / 13 : 0; bool door = tier.Doors > 0 && k >= sill && (storey is 0 or 1 || big <= 1 && storey is 7 && (j & 3) == 0) && crest > k + 2 && (j * tier.Doors / count != (j + 1) * tier.Doors / count) && (upper == 0 || Hash(j * tier.Doors / count, upper, tier.Seed) < .45f), band = k > sill && (big > 1 ? storey == 2 : storey == 2 || storey == 9) && tier.Doors > 0; cuts.Clear(); cuts.Add(s0); plan.Corners(s0, s1, cuts); cuts.Add(s1); var uv = new Vector2(j + .001f, k + .001f); float shade = .62f + .38f * MathF.Min(1, (k + .5f) / 5);
                if (hole || door)
                {
                    var (p, a) = plan.At(s0 + 1e-4f); var (q, b) = plan.At(s1 - 1e-4f); float far = (door ? 2.4f : 1.1f) * big; Vector3 A = On(p, below, y0, a, 0), B = On(q, below, y0, b, 0), C = On(q, above, y1, b, 0), D = On(p, above, y1, a, 0), E = On(p, below, y0, a, far), F = On(q, below, y0, b, far), G = On(q, above, y1, b, far), H = On(p, above, y1, a, far);
                    stones.Quad(E, F, G, H, .05f, .5f, uv); if (broken || tier.Ruin > 0) stones.Quad(F, E, H, G, .05f, .5f, uv); stones.Quad(A, B, F, E, .5f, .1f, uv); stones.Quad(H, G, C, D, .2f, 0, uv); stones.Quad(A, E, H, D, .3f, 0, uv); stones.Quad(B, C, G, F, .3f, 0, uv); continue;
                }
                float push = (fine ? ((mix >> 10 & 255) / 255f - .5f) * .11f * big + ((mix >> 18 & 63) == 0 ? .16f * big : 0) : 0) + (band && fine ? .32f * MathF.Sqrt(big) : 0) + (loose && fine ? ((mix >> 14 & 255) / 255f - .3f) * .5f * big : 0), wear = fine ? bevel * (.7f + .9f * ((mix >> 24) / 255f)) : 0; int n = cuts.Count;
                if (!fine) { int last = -1, lastTop = -1; for (int c = 0; c < n; c++) { bool end = c == n - 1; for (int half = c == 0 || end ? 1 : 0; half < 2; half++) { var (p, w) = plan.At(end || half == 0 ? cuts[c] - 1e-4f : cuts[c] + 1e-4f); float u = (cuts[c] - s0) / (s1 - s0); int a = stones.Add(On(p, below, y0, w, -push), Way(w, lean), shade, 0, uv + new Vector2(u * .998f, 0)), b = stones.Add(On(p, above, Y(u), w, -push), Way(w, lean), shade, 0, uv + new Vector2(u * .998f, .998f)); if (last >= 0 && half == 0 || end) stones.Face(last, a, b, lastTop); (last, lastTop) = (a, b); } } }
                else
                {
                    // The face stands out a little, and its worn edges run back to the joints.
                    int fa = -1, fb = -1, oa = -1, ob = -1; float edge = wear / MathF.Max(.5f, plan.Length * mean);
                    for (int c = 0; c < n; c++)
                    {
                        bool start = c == 0, end = c == n - 1;
                        for (int half = start || end ? 1 : 0; half < 2; half++)
                        {
                            bool before = end || half == 0; var (p, w) = plan.At(before ? cuts[c] - 1e-4f : cuts[c] + 1e-4f); var (pi, _) = start ? plan.At(s0 + edge) : end ? plan.At(s1 - edge) : (p, w); float u = (cuts[c] - s0) / (s1 - s0) * .998f; var side = Way(w, lean); var along = Vector3.TransformNormal(new Vector3(w.Y, 0, -w.X), turn) * (start ? -1 : end ? 1 : 0) * (Vector2.Dot(plan.At(s1 - 1e-4f).At - plan.At(s0 + 1e-4f).At, new Vector2(w.Y, -w.X)) < 0 ? -1 : 1);
                            float s = shade * .55f; int na = stones.Add(On(pi, below, y0 + wear, w, -push), side, shade, 0, uv + new Vector2(u, 0)), nb = stones.Add(On(pi, above, MathF.Max(y0 + wear, Y(u) - wear), w, -push), side, shade, 0, uv + new Vector2(u, .998f)), pa = stones.Add(On(p, below, y0, w, deep), Vector3.Normalize(side + along - Vector3.UnitY * .8f), s, 0, uv + new Vector2(u, 0)), pb = stones.Add(On(p, above, Y(u), w, deep), Vector3.Normalize(side + along + Vector3.UnitY * .8f), s, 0, uv + new Vector2(u, .998f));
                            if (start) stones.Face(pa, na, nb, pb); if (fa >= 0 && (half == 0 || end)) { stones.Face(fa, na, nb, fb); stones.Face(oa, pa, na, fa); stones.Face(fb, nb, pb, ob); } if (end) stones.Face(na, pa, pb, nb); (fa, fb, oa, ob) = (na, nb, pa, pb);
                        }
                    }
                }
                if (!broken) continue;
                // The top of a broken wall shows its whole thickness.
                for (int c = 0; c + 1 < n; c++)
                {
                    var (p, a) = plan.At(cuts[c] + 1e-4f); var (q, b) = plan.At(cuts[c + 1] - 1e-4f); float yp = Y((cuts[c] - s0) / (s1 - s0)), yq = Y((cuts[c + 1] - s0) / (s1 - s0)); Vector3 A = On(p, below, y0, a, deep), B = On(q, below, y0, b, deep), C = On(q, above, yq, b, deep), D = On(p, above, yp, a, deep), E = On(p, below, y0, a, thick), F = On(q, below, y0, b, thick), G = On(q, above, yq, b, thick), H = On(p, above, yp, a, thick);
                    if (top) stones.Quad(D, C, G, H, 1, 1, uv, new(.99f, .99f)); stones.Quad(F, E, H, G, .5f, 0, uv, new(.99f, .99f)); if (c == 0) stones.Quad(E, A, D, H, .7f, 0, uv, new(.99f, .99f)); if (c + 2 == n) stones.Quad(B, F, G, C, .7f, 0, uv, new(.99f, .99f));
                }
            }
            if (jump > high * .85f) Ledge(stones, plan, tier, Share(k), Share(k + 1), y1, turn);
        }
        Inside(stones, plan, tier, lowest, courses, high, turn, Math.Clamp((int)(plan.Length / 3), 12, 40), thick);
    }

    // The ring where a storey steps back, or hangs over.
    private static void Ledge(Stones stones, Plan plan, Tier tier, float from, float to, float y, Matrix4x4 turn)
    {
        int n = plan.Round ? 24 : plan.Points.Length - 1; for (int i = 0; i < n; i++) { Vector2 p = plan.Round ? plan.At((float)i / n).At : plan.Points[i], q = plan.Round ? plan.At((float)(i + 1) / n).At : plan.Points[i + 1]; Vector3 V(Vector2 v, float s) => Vector3.Transform(new Vector3(v.X * s, y, v.Y * s), turn) + tier.Foot; if (from > to) stones.Quad(V(p, from), V(q, from), V(q, to), V(p, to), .8f, 1, new(i, 0), new(1, 1)); else stones.Quad(V(p, to), V(p, from), V(q, from), V(q, to), .25f, 0, new(i, 0), new(1, 1)); }
    }

    // What one sees from above: a floor of snow below the crest, and the wall around it from within.
    private static void Inside(Stones stones, Plan plan, Tier tier, int lowest, int courses, float high, Matrix4x4 turn, int parts, float thick)
    {
        float share = tier.Shape(Math.Clamp((float)Math.Max(0, lowest - 2) / courses, 0, 1)), y = tier.Ruin > 0 ? MathF.Max(.3f, (lowest - 2.4f) * high) : courses * high; if (tier.Ruin <= 0) share = tier.Shape(1); if (share * MathF.Min(tier.Radius.X, tier.Radius.Y) < .3f) return; float inward = tier.Ruin > 0 ? thick : .05f;
        if (share * MathF.Min(tier.Radius.X, tier.Radius.Y) < inward + .5f) inward = 0; var cuts = new List<float> { 0 }; if (plan.Round) for (int i = 1; i < parts; i++) cuts.Add((float)i / parts); else { foreach (float c in plan.Along.AsSpan(1, plan.Along.Length - 2)) cuts.Add(c); }
        Vector3 On(float s, float at, float up, float inw) { var (p, _) = plan.At(s); float l = p.Length(), r = MathF.Max(0, l * at - inw * (plan.Round ? 1 : 1.2f)); p *= r / l; return Vector3.Transform(new Vector3(p.X, up, p.Y), turn) + tier.Foot; }
        var middle = Vector3.Transform(new Vector3(0, y + (tier.Ruin > 0 ? .8f : .0f), 0), turn) + tier.Foot; int centre = stones.Add(middle, Vector3.UnitY, tier.Ruin > 0 ? .75f : 1, 1, default);
        for (int i = 0; i < cuts.Count; i++)
        {
            float a = cuts[i], b = i + 1 < cuts.Count ? cuts[i + 1] : 1; var A = On(a, share, y, inward); var B = On(b - 1e-5f, share, y, inward); int p = stones.Add(A, Vector3.UnitY, tier.Ruin > 0 ? .4f : 1, 1, new(1, 0)), q = stones.Add(B, Vector3.UnitY, tier.Ruin > 0 ? .4f : 1, 1, new(1, 1)); stones.Order.AddRange([(uint)centre, (uint)p, (uint)q]);
            if (tier.Ruin <= 0) continue; int steps = Math.Max(1, (int)((b - a) * plan.Length / 6)); for (int m = 0; m < steps; m++) { float c = a + (b - a) * m / steps, d = a + (b - a) * (m + 1) / steps - 1e-5f; int top = Math.Max(lowest, Math.Min(Crest(tier, c, courses), Crest(tier, d, courses))) - 1; float at = tier.Shape(Math.Clamp((float)top / courses, 0, 1)), t = top * high; if (t <= y) continue; stones.Quad(On(d, share, y, inward), On(c, share, y, inward), On(c, at, t, inward), On(d, at, t, inward), .35f, 0, new(c * plan.Length / Long, y / high), new((d - c) * plan.Length / Long, (t - y) / high)); }
        }
    }

    private static void Walls(Stones stones, Tier tier, int level, bool lining = false)
    {
        if (level == 4 && tier.Ruin > 0) { float left = 1 - tier.Ruin * .45f; var shape = tier.Shape; tier = tier with { Ruin = 0, Height = tier.Height * left, Shape = t => shape(t * left) }; }
        var plan = new Plan(tier); int courses = Math.Max(1, (int)MathF.Round(tier.Height / (Course * tier.Stone))); float high = tier.Height / courses; var turn = Matrix4x4.CreateRotationY(tier.Turn); float grain = level == 2 ? 5 * MathF.Sqrt(tier.Stone) : level == 3 ? 16 * MathF.Sqrt(tier.Stone) : 1000; int round = level == 2 ? 16 : level == 3 ? 8 : 5;
        // Upright cuts at the corners and between them, and level ones where the profile bends.
        var cuts = new List<float>(); if (plan.Round) for (int i = 0; i <= Math.Max(round, (int)(plan.Length / grain / 1.5f)); i++) cuts.Add((float)i / Math.Max(round, (int)(plan.Length / grain / 1.5f))); else for (int i = 0; i + 1 < plan.Along.Length; i++) { float a = plan.Along[i], b = plan.Along[i + 1]; int m = tier.Ruin > 0 ? Math.Max(1, (int)((b - a) * plan.Length / grain)) : 1; for (int c = 0; c < m; c++) cuts.Add(a + (b - a) * c / m); if (i + 2 == plan.Along.Length) cuts.Add(1); }
        float allowed = Error[level] * .7f / MathF.Max(1, tier.Radius.X); var rows = new List<int> { 0 }; void Bend(int a, int b) { if (b - a < 2) return; int worst = -1; float most = allowed; for (int k = a + 1; k < b; k++) { float off = MathF.Abs(tier.Shape((float)k / courses) - float.Lerp(tier.Shape((float)a / courses), tier.Shape((float)b / courses), (float)(k - a) / (b - a))); if (off > most) (most, worst) = (off, k); } if (worst < 0) return; Bend(a, worst); rows.Add(worst); Bend(worst, b); } Bend(0, courses); rows.Add(courses);
        Vector3 On(Vector2 p, float k) { float s = tier.Shape(Math.Clamp(k / courses, 0, 1)); return Vector3.Transform(new Vector3(p.X * s, k * high, p.Y * s), turn) + tier.Foot; } int lowest = courses;
        for (int i = 0; i + 1 < cuts.Count; i++)
        {
            float a = cuts[i], b = cuts[i + 1]; var (p, w0) = plan.At(a + 1e-5f); var (q, w1) = plan.At(b - 1e-5f); int crest = Crest(tier, (a + b) / 2, courses); crest = Math.Max(1, crest); lowest = Math.Min(lowest, crest);
            for (int r = 0; r + 1 < rows.Count; r++)
            {
                int k0 = rows[r], k1 = Math.Min(rows[r + 1], crest); if (k0 >= k1) break; Vector3 A = On(p, k0), B = On(q, k0), C = On(q, k1), D = On(p, k1); float lean = (tier.Shape((float)k0 / courses) - tier.Shape((float)k1 / courses)) * tier.Radius.X / MathF.Max(.1f, (k1 - k0) * high); lean = MathF.Min(lean, 6); float mean = (tier.Shape((float)k0 / courses) + tier.Shape((float)k1 / courses)) / 2, blocks = plan.Length * mean / (Long * tier.Stone);
                Vector3 N(Vector2 w) => Vector3.TransformNormal(Vector3.Normalize(new Vector3(w.X, lean, w.Y)), turn); float s0 = .62f + .38f * MathF.Min(1, k0 / 5f), s1 = .62f + .38f * MathF.Min(1, k1 / 5f); float kind = lean > 3 ? 1 : 0;
                stones.Face(stones.Add(A, N(w0), s0, kind, new(a * blocks, k0)), stones.Add(B, N(w1), s0, kind, new(b * blocks, k0)), stones.Add(C, N(w1), s1, kind, new(b * blocks, k1)), stones.Add(D, N(w0), s1, kind, new(a * blocks, k1)));
            }
        }
        if (lining) return; Inside(stones, plan, tier, tier.Ruin > 0 ? lowest : courses, courses, high, turn, round, level == 2 ? 2.2f * tier.Stone : 0); if (level == 2 && tier.Ruin > 0) Rim(stones, plan, tier, cuts, courses, high, turn);
    }

    // The snow on top of a broken wall, for the level between.
    private static void Rim(Stones stones, Plan plan, Tier tier, List<float> cuts, int courses, float high, Matrix4x4 turn)
    {
        for (int i = 0; i + 1 < cuts.Count; i++) { float a = cuts[i], b = cuts[i + 1]; int crest = Math.Max(1, Crest(tier, (a + b) / 2, courses)); float s = tier.Shape(Math.Clamp((float)crest / courses, 0, 1)); Vector3 On(float at, float inw) { var (p, _) = plan.At(at); float l = p.Length(), r = MathF.Max(0, l * s - inw); p *= r / l; return Vector3.Transform(new Vector3(p.X, crest * high, p.Y), turn) + tier.Foot; } stones.Quad(On(a + 1e-5f, 0), On(b - 1e-5f, 0), On(b - 1e-5f, 2.2f), On(a + 1e-5f, 2.2f), 1, 1, new(a, 0)); }
    }

    // ---- What stands beside the road

    /// <summary>A tower of its own that stands so close to the eye that one sees each block of it, with what has come down from it at its foot.</summary>
    /// <param name="ground">How high the ground lies around its foot.</param>
    public static (Vertex[] Vertices, uint[] Order) Tower(int kind, float wide, float high, int level, int seed, Func<float, float, float> ground)
    {
        const float Stone = 2.6f; var stones = new Stones(); foreach (var tier in Kind(kind)) { var own = tier with { Radius = tier.Radius * wide, Height = tier.Height * high, Foot = tier.Foot * new Vector3(wide, high, wide), Stone = Stone, Doors = Math.Max(5, (int)(tier.Radius.X * wide / 7)), Holes = .006f, Seed = tier.Seed + seed }; stones.Tint = Hash(own.Seed, 5, 5); if (level <= 1) Blocks(stones, own, level == 0); else Walls(stones, own, level); }
        if (level > 2) return ([.. stones.Vertices], [.. stones.Order]);
        float foot = Kind(kind).Max(t => t.Radius.X) * wide; int all = level == 2 ? 90 : 420; for (int i = 0; i < all; i++)
        {
            float H(int k) => Hash(i, seed, 1700 + k); float a = MathF.Tau * (H(0) + .06f * MathF.Floor(H(1) * 4)), far = foot * (.96f + .9f * H(2) * H(2) * H(2)), size = Stone * (.35f + 1.1f * H(3) * H(3)), x = MathF.Sin(a) * far, z = MathF.Cos(a) * far, near = Math.Clamp(1.25f - far / foot, 0, 1); var half = new Vector3(1.3f * (.6f + .7f * H(4)), .75f, .9f * (.7f + .5f * H(5))) * size;
            var turn = Matrix4x4.CreateFromYawPitchRoll(H(6) * 6.28f, (H(7) - .5f) * 1.1f, (H(8) - .5f) * .8f); var at = new Vector3(x, ground(x, z) + size * .2f + near * 16 * Stone * H(9) * .5f, z); Vector3 P(int u, int v, int t) => Vector3.Transform(new Vector3(u, v, t) * half, turn) + at; var uv = new Vector2(i + .3f, seed + .3f); stones.Tint = H(10);
            stones.Quad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), .95f, .1f, uv, new(.4f, .4f)); stones.Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), .7f, 0, uv, new(.4f, .4f)); stones.Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), .7f, 0, uv, new(.4f, .4f)); stones.Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), .7f, 0, uv, new(.4f, .4f)); stones.Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), .7f, 0, uv, new(.4f, .4f));
        }
        return ([.. stones.Vertices], [.. stones.Order]);
    }

    // ---- The kinds of buildings

    private static float One(float t) => 1;
    private static Func<float, float> Cone(float top) => t => 1 - (1 - top) * t;
    private static Func<float, float> Steps(int n, float top) => t => 1 - (1 - top) * MathF.Min(n - 1, MathF.Floor(t * n + 1e-3f)) / Math.Max(1, n - 1);
    private static Func<float, float> Bulb(float top) => t => { float x = 2 * t - .75f; return top + (1 - top) * MathF.Sqrt(MathF.Max(0, 1 - x * x / 1.6f)); };
    private static Func<float, float> Disks(int n, float thin) => t => MathF.Floor(t * n * 2 + 1e-3f) % 2 == 0 ? 1 - .45f * t : thin * (1 - .4f * t);
    private static Func<float, float> Flare => t => .74f + .26f * MathF.Abs(2 * t - 1) * MathF.Abs(2 * t - 1);

    /// <summary>How many kinds of buildings there are.</summary>
    public const int Kinds = 54;
    /// <summary>The storeys of a kind of building, with a radius of 9 to 40 metres. Kinds that end with the same digit belong to one family.</summary>
    public static List<Tier> Kind(int kind)
    {
        int n = 0; float R() => Hash(kind, n++, 1931); float R2(float a, float b) => a + (b - a) * R(); var t = new List<Tier>(); int seed = kind * 97 + 13; float ruin = R() < .22f ? 0 : R2(.15f, .75f);
        void Add(int sides, Vector3 foot, float rx, float rz, float high, Func<float, float> shape, float broken, float turn = 0, int doors = 0, float holes = .012f) => t.Add(new(sides, foot, new(rx, rz), high, shape, broken, turn, seed + t.Count * 7) { Doors = doors, Holes = holes });
        const float Under = -7;
        switch (kind % 9)
        {
            case 0: { float r = R2(13, 24), h = r * R2(1.3f, 2.3f); Add(0, new(0, Under, 0), r, r, h - Under, Cone(R2(.35f, .6f)), ruin, doors: 7); if (R() < .5f) Add(0, new(0, 0, 0), r * 1.35f, r * 1.35f, R2(4, 9), One, R2(.2f, .6f)); break; }
            case 1: { float r = R2(9, 17), h = R2(9, 30); Add(4, new(0, Under, 0), r, r * R2(.7f, 1.4f), h - Under, Cone(.70f + .25f * Hash(kind, 90, 1931)), MathF.Max(.35f, ruin), doors: 5, holes: R() < .4f ? .09f : .012f); if (R() < .7f) { float q = r * R2(.5f, .8f); Add(4, new(r * R2(-.9f, .9f), Under, r * R2(.8f, 1.2f)), q, q, h * R2(.4f, 1.5f) - Under, Cone(.85f), .25f + R2(0, .5f)); } if (R() < .5f) Add(4, new(0, h * .5f, 0), r * .55f, r * .55f, h * R2(.6f, 1.1f), Cone(.8f), .3f + ruin * .5f); break; }
            case 2: { float r = R2(16, 30), h = r * R2(.9f, 1.5f); int s = 3 + (int)(R() * 5); Add(4, new(0, Under, 0), r, r, h - Under, Steps(s, R2(.15f, .35f)), ruin * .35f); if (R() < .6f) Add(0, new(0, h - 1, 0), r * .14f, r * .14f, r * R2(.5f, 1), One, .3f); break; }
            case 3: { float r = R2(7, 14), h = R2(24, 52); Add(0, new(0, Under, 0), r, r, h - Under, R() < .5f ? One : Flare, ruin, doors: 4); Add(R() < .5f ? 0 : 5, new(0, Under, 0), r * 1.6f, r * 1.6f, h * R2(.15f, .4f) - Under, One, R2(0, .5f)); if (ruin == 0) Add(0, new(0, h, 0), r * .55f, r * .55f, h * .45f, Disks(6, .62f), 0); break; }
            // Five round towers about a middle one.
            case 4: { float r = R2(6, 10), far = r * R2(1.9f, 2.5f), h = R2(14, 30); for (int i = 0; i < 5; i++) { float a = i * MathF.Tau / 5; Add(0, new(MathF.Sin(a) * far, Under, MathF.Cos(a) * far), r, r, h * R2(.6f, 1.1f) - Under, R() < .5f ? One : Cone(.7f), R2(0, .8f)); } Add(5, new(0, Under, 0), far * .9f, far * .9f, h * R2(.9f, 1.9f) - Under, Cone(R2(.36f, .6f)), MathF.Max(.2f, ruin), doors: 5); break; }
            case 5: { float r = R2(20, 36), h = R2(7, 18); Add(-5, new(0, Under, 0), r, r, h - Under, Cone(R2(.8f, 1)), ruin * .7f, doors: 10); Add(5, new(0, 0, 0), r * .4f, r * .4f, h * R2(1.5f, 3.2f), Cone(R2(.3f, .8f)), ruin); break; }
            case 6: { float r = R2(9, 17), h = r * R2(1.6f, 2.4f); Add(0, new(0, Under, 0), r, r, h - Under, Bulb(R2(.1f, .3f)), ruin * .5f); if (ruin < .3f) Add(0, new(0, h - 1.5f, 0), r * .3f, r * .3f, h * .7f, Disks(5 + (int)(R() * 4), .6f), 0); break; }
            // A long terrace with cubes on it.
            case 7: { float x = R2(22, 38), z = R2(9, 14), h = R2(5, 14); Add(4, new(0, Under, 0), x, z, h - Under, Steps(2, .86f), ruin * .5f, doors: 9); int m = 2 + (int)(R() * 3); for (int i = 0; i < m; i++) { float q = z * R2(.35f, .65f); Add(R() < .7f ? 4 : 0, new(x * ((i + .5f) / m * 2 - 1) * .8f, h - 1.5f, z * R2(-.3f, .3f)), q, q, R2(5, 22), R() < .6f ? Cone(.8f) : Cone(.4f), .2f + R2(0, .7f)); } break; }
            // A needle of disks on a drum, as slender as nothing else.
            default: { float r = R2(9, 15), h = R2(10, 18); Add(8, new(0, Under, 0), r, r, h - Under, Steps(3, .7f), ruin * .3f, doors: 6); Add(0, new(0, h - 1, 0), r * .42f, r * .42f, h * R2(2.2f, 3.6f), Disks(9 + (int)(R() * 8), R2(.62f, .8f)), R() < .4f ? R2(.2f, .5f) : 0, holes: 0); break; }
        }
        // What carries another part has kept its whole height.
        for (int i = 0; i < t.Count; i++) { float top = t[i].Foot.Y + t[i].Height; if (t.Exists(o => o.Foot.Y > 0 && MathF.Abs(o.Foot.Y - top) < 2.5f)) t[i] = t[i] with { Bears = true }; }
        return t;
    }
}
