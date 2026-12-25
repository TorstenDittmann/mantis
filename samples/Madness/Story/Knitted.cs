using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The red scarf that Gedney's mother has knitted for him. In chapters 1 to 4 Juno wears it. In chapter 10 it lies around his own neck, and nobody says a word
/// about it: whoever packed him has seen that it was made for a man.
/// </summary>
internal static class Knitted
{
    private const float Broad = .115f, Thick = .010f;
    public static readonly string Pack = Matter.Pack("knit");
    private static ShaderMaterial? _wool; private static Mesh? _worn;
    private static ShaderMaterial Wool()
    {
        if (_wool == null) { _wool = Matter.Of("knit", new Wear(Dirt: .35f, Edges: .2f) { Uneven = .5f, Relief = 1.3f, Tint = new(1.25f, .17f, .12f, 1) }, .95f); Stock.Passing(() => (_wool, _worn) = (null, null)); } return _wool;
    }

    /// <summary>A knitted band along a way, with a soft thick edge and a fringe at both ends.</summary>
    /// <param name="off">Which way its upper side looks at each point.</param>
    /// <param name="broad">How much of its breadth it keeps there. A band that is pulled tight gathers.</param>
    private static void Band(List<Vertex> v, List<uint> ids, Vector3[] way, Vector3[] off, Func<float, float> broad, bool first, bool last)
    {
        const int Round = 20; int n = way.Length; uint start = (uint)v.Count; float along = 0; var sides = new Vector3[n]; var ups = new Vector3[n]; var ahead = new Vector3[n];
        for (int k = 0; k < n; k++) { ahead[k] = Vector3.Normalize(way[Math.Min(n - 1, k + 1)] - way[Math.Max(0, k - 1)]); sides[k] = Vector3.Normalize(Vector3.Cross(off[k], ahead[k])); ups[k] = Vector3.Cross(ahead[k], sides[k]); }
        for (int k = 0; k < n; k++)
        {
            if (k > 0) along += Vector3.Distance(way[k], way[k - 1]); float share = broad(k / (n - 1f)), wide = Broad / 2 * share, deep = Thick / 2 * (1 + (1 - share) * 1.6f);
            for (int i = 0; i <= Round; i++)
            {
                var (s, c) = SinCos(i / (float)Round * Tau); float x = Sign(c) * Pow(Abs(c), .55f), y = Sign(s) * Pow(Abs(s), .8f); // Where it is gathered it lies in folds.
                float fold = (1 - share) * .010f * Sin(x * 9 + along * 7); v.Add(new(way[k] + sides[k] * (x * wide) + ups[k] * (y * deep + fold), Vector3.Normalize(sides[k] * (c * deep * 1.5f / wide) + ups[k] * s + sides[k] * (-(1 - share) * .8f * Cos(x * 9 + along * 7) * Sign(s)) * .5f), Vector4.One, new(x * Broad / 2 * (s < 0 ? -1 : 1), along)));
            }
        }
        for (uint k = 0; k + 1 < n; k++) for (uint i = 0; i < Round; i++) { uint a = start + k * (Round + 1) + i, b = a + 1, c = a + Round + 1, d = c + 1; ids.AddRange([a, b, c, b, d, c]); }
        if (first) Fringe(0, -1); if (last) Fringe(n - 1, 1);
        void Fringe(int k, float to)
        {
            for (int j = 0; j < 13; j++)
            {
                float x = (j / 12f * 2 - 1) * .94f, lean = Sheet.Noise(j * 1.7f, k * .3f + 2) - .5f, high = (Sheet.Noise(j * 2.3f, k * .7f + 9) - .5f) * .012f; var from = way[k] + sides[k] * (x * Broad / 2 * broad(k / (n - 1f))); var line = new Vector3[5];
                for (int m = 0; m < 5; m++) { float t = m / 4f; line[m] = from + ahead[k] * (to * .038f * t) + sides[k] * (lean * .016f * t * t) + ups[k] * (high * t); } var yarn = Keepsakes.Wire(null, null, line, t => .0021f + .0009f * t, false, 6); uint at = (uint)v.Count; foreach (var p in yarn.Vertices) v.Add(p); foreach (uint q in yarn.Indices!) ids.Add(at + q);
            }
        }
    }
    private static Mesh Sewn(List<Vertex> v, List<uint> ids) => new Mesh([.. v], [.. ids]) { Shading = Wool() }.Drawn();

    /// <summary>As the dog wears it, built around her as she stands: twice around the neck, and both ends hang down before the chest.</summary>
    private static Mesh Worn()
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); Vector3 from = HoundBody.Withers, to = HoundBody.Nape, axis = Vector3.Normalize(to - from), right = Vector3.UnitX, up = Vector3.Cross(right, axis); if (up.Y < 0) up = -up; var middle = Vector3.Lerp(from, to, .42f) - up * .030f;
        var way = new List<Vector3>(); var off = new List<Vector3>(); const int N = 76; for (int k = 0; k <= N; k++) { float t = k / (float)N, a = PI + t * 2 * Tau; var (s, c) = SinCos(a); var o = right * s + up * c; way.Add(middle + axis * (-.026f + .052f * t + .012f * Sin(a * .5f + 1)) + right * (s * (.128f + .006f * t)) + up * (c * (.136f + .006f * t))); off.Add(o); }
        Band(v, ids, [.. way], [.. off], t => .60f + .08f * Sin(t * 23), false, false);
        // The ends come out from below the turns at the throat and hang.
        var throat = middle - up * .150f; foreach (var (side, far) in ((float, float)[])[(-1, .20f), (1, .155f)])
        {
            var hang = new Vector3[16]; var outward = new Vector3[16]; for (int k = 0; k < 16; k++) { float t = k / 15f; hang[k] = throat + new Vector3(side * (.012f + .030f * t), -far * t, -.010f - .012f * Sin(t * PI) + .062f * t * t); outward[k] = Vector3.Normalize(new Vector3(side * .35f, .15f, -1)); }
            Band(v, ids, hang, outward, t => .55f + .35f * Min(1, t * 1.6f), false, true);
        }
        // The knot.
        uint at = (uint)v.Count; const int Around = 18, Down = 12; for (int j = 0; j <= Down; j++) for (int i = 0; i <= Around; i++) { var (s, c) = SinCos(i / (float)Around * Tau); var (r, y) = SinCos(j / (float)Down * PI); var n = new Vector3(s * r, y, c * r); v.Add(new(throat + new Vector3(n.X * .040f, n.Y * .030f, n.Z * .028f - .006f), n, Vector4.One, new(i / (float)Around * .16f, j / (float)Down * .10f))); }
        for (uint j = 0; j < Down; j++) for (uint i = 0; i < Around; i++) { uint a = at + j * (Around + 1) + i, b = a + 1, c = a + Around + 1, d = c + 1; ids.AddRange([a, c, b, b, c, d]); }
        return Sewn(v, ids);
    }
    /// <summary>Draw it on a dog. It goes with the bone of her neck.</summary>
    public static void On(Scene scene, HoundMotion dog, float blend, in Matrix4x4 place)
    {
        if (!Stock.Core.Groups.Contains(Pack)) return; _worn ??= Worn(); var bind = HoundBody.Bind[HoundBody.Neck]; Bone a = dog.Before[HoundBody.Neck], b = dog.Bones[HoundBody.Neck]; var turn = Quaternion.Slerp(a.Rotation, b.Rotation, blend); var at = Vector3.Lerp(a.Translation, b.Translation, blend);
        scene.Batches.Add(new(_worn, [new(Matrix4x4.CreateTranslation(-bind.At) * Matrix4x4.CreateFromQuaternion(Quaternion.Conjugate(bind.Turn)) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at) * place, Vector4.One)]) { Id = "scarf" });
    }

    /// <summary>
    /// As it lies on him: around the back of his neck, one end down his chest, the other over his shoulder and over the edge of the sledge. Both ends fall like
    /// cloth onto what is there, once, while the chapter is laid out.
    /// </summary>
    /// <param name="neck">The foot of his neck.</param>
    /// <param name="head">From there to his head.</param>
    /// <param name="bones">Where his bones are in the world.</param>
    /// <param name="floor">How high the world is at a point, without him.</param>
    /// <param name="over">The side on which one end hangs over the edge: 1 or -1.</param>
    public static IEnumerable<Mesh?> Laid(Vector3 neck, Vector3 head, Vector3 up, Matrix4x4[] bones, Func<Vector3, float> floor, float over)
    {
        var side = Vector3.Cross(up, head); const float Cell = .007f, Low = -.80f, Far = -.62f; const int W = 230, D = 120; var field = new float[W * D];
        // Seen from above: how high his clothes lie at each point.
        for (int j = 0; j < D; j++) for (int i = 0; i < W; i++) { var p = neck + side * (Low + i * Cell) + head * (Far + j * Cell); field[j * W + i] = Vector3.Dot(p with { Y = floor(p) } - neck, up); }
        yield return null; var bind = Wardrobe.Worlds(Wardrobe.Rest); var moves = new Matrix4x4[bones.Length]; for (int b = 0; b < moves.Length; b++) moves[b] = Matrix4x4.Invert(bind[b], out var back) ? back * bones[b] : bones[b];
        foreach (var part in Wardrobe.Man.Parts.Where(p => p.Name is "clothes" or "mittens" or "hood_down"))
        {
            var points = part.Mesh.Vertices; var at = new Vector3[points.Length]; for (int i = 0; i < at.Length; i++)
            {
                var w = part.Influences[i]; var from = points[i].Position; var p = Vector3.Transform(from, moves[part.Palette[w.A]]) * w.Weights.X + Vector3.Transform(from, moves[part.Palette[w.B]]) * w.Weights.Y + Vector3.Transform(from, moves[part.Palette[w.C]]) * w.Weights.Z + Vector3.Transform(from, moves[part.Palette[w.D]]) * w.Weights.W - neck;
                at[i] = new((Vector3.Dot(p, side) - Low) / Cell, Vector3.Dot(p, up), (Vector3.Dot(p, head) - Far) / Cell);
            }
            yield return null; var order = part.Mesh.Indices!; for (int t = 0; t < order.Length; t += 3)
            {
                Vector3 a = at[order[t]], b = at[order[t + 1]], c = at[order[t + 2]]; float area = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z); if (Abs(area) < 1e-6f) continue;
                int left = Math.Max(0, (int)Ceiling(Min(a.X, Min(b.X, c.X)))), right = Math.Min(W - 1, (int)Max(a.X, Max(b.X, c.X))), near = Math.Max(0, (int)Ceiling(Min(a.Z, Min(b.Z, c.Z)))), deep = Math.Min(D - 1, (int)Max(a.Z, Max(b.Z, c.Z)));
                for (int j = near; j <= deep; j++) for (int i = left; i <= right; i++) { float g = ((i - a.X) * (c.Z - a.Z) - (c.X - a.X) * (j - a.Z)) / area, w = ((b.X - a.X) * (j - a.Z) - (i - a.X) * (b.Z - a.Z)) / area; if (g >= 0 && w >= 0 && g + w <= 1) field[j * W + i] = Max(field[j * W + i], a.Y + g * (b.Y - a.Y) + w * (c.Y - a.Y)); }
            }
            yield return null;
        }
        float High(float x, float z)
        {
            float i = Math.Clamp((x - Low) / Cell, 0, W - 1.01f), j = Math.Clamp((z - Far) / Cell, 0, D - 1.01f); int a = (int)i, b = (int)j; i -= a; j -= b; float one = field[b * W + a], two = field[b * W + a + 1], three = field[(b + 1) * W + a], four = field[(b + 1) * W + a + 1];
            // At an edge nothing is halfway up.
            if (Max(Max(one, two), Max(three, four)) - Min(Min(one, two), Min(three, four)) > .07f) return (j < .5f ? i < .5f ? one : two : i < .5f ? three : four);
            return float.Lerp(float.Lerp(one, two, i), float.Lerp(three, four, i), j);
        }

        // The scarf as a net, in his own directions: X to the side, Y up, Z to his head. What goes around the neck is held.
        const int Loop = 26, Down = 27, Side = 41, Across = 8, Rows = Down + Loop + Side; const float Step = .0145f; var net = new Vector3[(Rows + 1) * (Across + 1)]; var held = new bool[net.Length]; int At(int k, int j) => k * (Across + 1) + j;
        void Row(int k, Vector3 middle, Vector3 way, Vector3 off, float share, bool hold) { var across = Vector3.Normalize(Vector3.Cross(off, way)); for (int j = 0; j <= Across; j++) { net[At(k, j)] = middle + across * ((j / (float)Across - .5f) * Broad * share); held[At(k, j)] = hold; } }
        const float rise = .150f; for (int k = 0; k <= Loop; k++)
        {
            float a = k / (float)Loop * PI; var (s, c) = SinCos(a); Vector3 Spot(float q) { var (e, f) = SinCos(q); return new(-over * (f * .068f + f * .040f * e), rise * (1 - Min(1, Max(0, e) * 1.4f)) - .085f * e, .030f * e - .035f * (1 - e)); }
            var way = Vector3.Normalize(Spot(a + .02f) - Spot(a - .02f)); var off = Vector3.Normalize(new Vector3(-over * c, -s, 0) + Vector3.UnitY * ((1 - s) * 1.6f)); Row(Down + k, Spot(a), way, off, 1 - .36f * s, k is > 1 and < Loop - 1);
        }
        for (int k = 1; k <= Down; k++) { float t = k * Step; var p = new Vector3(-over * (.068f + .05f * t), 0, -.035f - t); Row(Down - k, p with { Y = High(p.X, p.Z) + .05f }, new(0, 0, 1), Vector3.UnitY, 1, false); }
        { Vector3 p = new(over * .068f, 0, -.035f); float turn = 0; for (int k = 1; k <= Side; k++) { turn = Min(1.22f, turn + .115f); var way = new Vector3(over * Sin(turn), 0, -Cos(turn)); p += way * Step; Row(Down + Loop + k, p with { Y = High(Clamped(p.X), p.Z) + .05f }, way, Vector3.UnitY, 1, false); } float Clamped(float x) => Math.Clamp(x, -.30f, .30f); }
        yield return null; var was = (Vector3[])net.Clone(); var ties = new List<(int A, int B, float Long, float Stiff)>(); const float Wide = Broad / Across;
        for (int k = 0; k <= Rows; k++) for (int j = 0; j <= Across; j++)
        {
            if (k < Rows) ties.Add((At(k, j), At(k + 1, j), Step, 1)); if (j < Across) ties.Add((At(k, j), At(k, j + 1), Wide, 1)); if (k < Rows && j < Across) { float far = Sqrt(Step * Step + Wide * Wide); ties.Add((At(k, j), At(k + 1, j + 1), far, .35f)); ties.Add((At(k, j + 1), At(k + 1, j), far, .35f)); }
            if (k + 3 <= Rows) ties.Add((At(k, j), At(k + 3, j), Step * 3, .10f)); if (j + 4 <= Across) ties.Add((At(k, j), At(k, j + 4), Wide * 4, .16f));
        }
        for (int step = 0; step < 420; step++)
        {
            for (int i = 0; i < net.Length; i++) { if (held[i]) continue; var p = net[i]; net[i] = p + (p - was[i]) * .955f - new Vector3(0, .00055f, 0); was[i] = p; }
            for (int turn = 0; turn < 5; turn++) foreach (var (a, b, far, stiff) in ties) { var d = net[b] - net[a]; float now = d.Length(); if (now < 1e-6f || held[a] && held[b]) continue; d *= (now - far) / now * (now < far ? .5f * stiff : stiff); if (held[a]) net[b] -= d; else if (held[b]) net[a] += d; else { net[a] += d * .5f; net[b] -= d * .5f; } }
            for (int i = 0; i < net.Length; i++)
            {
                if (held[i]) continue; var p = net[i]; float on = High(p.X, p.Z) + .009f; if (p.Y >= on) continue;
                // Beside something high it is pushed out, on top of it it stays where it lies.
                if (on - p.Y > .05f) { net[i].X = was[i].X = p.X + Sign(p.X) * .004f; continue; } net[i].Y = on; was[i] = Vector3.Lerp(was[i], net[i], .75f) with { Y = on };
            }
            if (step % 30 == 29) yield return null;
        }

        // Wool of a finger's thickness on that net, twice as fine.
        var v = new List<Vertex>(); var ids = new List<uint>(); Vector3 World(Vector3 p) => neck + side * p.X + up * p.Y + head * p.Z;
        const int Fine = Across * 2, Long = Rows * 2; var net2 = new Vector3[Long + 1, Fine + 1]; float Curve(float a, float b, float c, float d, float t) => b + .5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));
        Vector3 Soft(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => new(Curve(a.X, b.X, c.X, d.X, t), Curve(a.Y, b.Y, c.Y, d.Y, t), Curve(a.Z, b.Z, c.Z, d.Z, t)); Vector3 Get(int k, int j) => net[At(Math.Clamp(k, 0, Rows), Math.Clamp(j, 0, Across))];
        Vector3 Line(int k, int j2) => (j2 & 1) == 0 ? Get(k, j2 / 2) : Soft(Get(k, j2 / 2 - 1), Get(k, j2 / 2), Get(k, j2 / 2 + 1), Get(k, j2 / 2 + 2), .5f);
        for (int k = 0; k <= Long; k++) for (int j = 0; j <= Fine; j++) net2[k, j] = World((k & 1) == 0 ? Line(k / 2, j) : Soft(Line(k / 2 - 1, j), Line(k / 2, j), Line(k / 2 + 1, j), Line(k / 2 + 2, j), .5f));
        Vector3 Out(int k, int j) => Vector3.Normalize(Vector3.Cross(net2[k, Math.Min(Fine, j + 1)] - net2[k, Math.Max(0, j - 1)], net2[Math.Min(Long, k + 1), j] - net2[Math.Max(0, k - 1), j]));
        float facing = Vector3.Dot(Out(Down, Fine / 2), up) < 0 ? -1 : 1;
        for (int k = 0; k <= Long; k++)
        {
            float along = k * Step / 2; for (int e = 0; e < 2 * (Fine + 1); e++)
            {
                bool below = e > Fine; int j = below ? 2 * Fine + 1 - e : e; float x = j / (float)Fine * 2 - 1, thick = Thick / 2 * Sqrt(Max(0, 1 - Pow(Abs(x), 6))) + .0006f; var o = Out(k, j) * facing; var rim = Vector3.Normalize(net2[k, Math.Min(Fine, j + 1)] - net2[k, Math.Max(0, j - 1)]); float round = Pow(Abs(x), 8);
                v.Add(new(net2[k, j] + o * (below ? -thick : thick), Vector3.Normalize(o * (below ? -1 : 1) + rim * (Sign(x) * round * 1.5f)), Vector4.One, new(x * Broad / 2 * (below ? -1 : 1), along)));
            }
        }
        uint wide = 2 * (Fine + 1); for (uint k = 0; k < Long; k++) for (uint e = 0; e < wide; e++) { uint a = k * wide + e, b = k * wide + (e + 1) % wide, c = a + wide, d = b + wide; if (facing > 0) ids.AddRange([a, b, c, b, d, c]); else ids.AddRange([a, c, b, b, c, d]); }
        // The fringe lies down in the same way.
        foreach (int k in (int[])[0, Long]) for (int j = 0; j < 14; j++)
        {
            float q = (j + .5f) / 14 * Fine; int a = (int)q; var root = Vector3.Lerp(net2[k, a], net2[k, a + 1], q - a); var way = Vector3.Normalize(root - Vector3.Lerp(net2[k == 0 ? 2 : k - 2, a], net2[k == 0 ? 2 : k - 2, a + 1], q - a)); var across = Vector3.Normalize(net2[k, a + 1] - net2[k, a]); float lean = Sheet.Noise(j * 1.7f, k * .3f + 2) - .5f, much = .042f + .010f * Sheet.Noise(j * 3.1f, k + 4f);
            var line = new Vector3[6]; for (int m = 0; m < 6; m++) { float t = m / 5f; var p = root + way * (much * t) + across * (lean * .022f * t * t) - Vector3.UnitY * (.014f * t * t); var own = p - neck; float on = High(Vector3.Dot(own, side), Vector3.Dot(own, head)) + .004f, high = Vector3.Dot(own, up); if (high < on && on - high < .05f) p += up * (on - high); line[m] = p; }
            var yarn = Keepsakes.Wire(null, null, line, t => .0021f + .0009f * t, false, 6); uint first = (uint)v.Count; foreach (var p in yarn.Vertices) v.Add(p); foreach (uint i in yarn.Indices!) ids.Add(first + i);
        }
        yield return Sewn(v, ids);
    }
}
