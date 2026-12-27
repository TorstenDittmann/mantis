using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The body of a floe. Snow rolls over its edge like a quilt, the waves have eaten a notch at the waterline, and below it a shelf of clear ice reaches out
/// into the sea. Blocks that the pack pushed up lie half buried on top. One grid runs from the middle over the edge to the foot, so there is no seam.
/// </summary>
internal static class FloeShape
{
    /// <summary>The share of its thickness that a floe shows above the water.</summary>
    public const float Dry = .235f;
    /// <summary>Noise in several sizes, from 0 to 1.</summary>
    internal static float Murk(Vector2 p, int octaves, uint seed, float gain = .5f, int period = 0) => Math.Clamp(.5f + .75f * SeededNoise.Fractal(p, octaves, seed, gain, period), 0, 1);
    internal static float Murk(Vector3 p, int octaves, uint seed) => Math.Clamp(.5f + .75f * SeededNoise.Fractal(p, octaves, seed), 0, 1);
    /// <summary>What a floe adds to its own X and Z for its pictures, so that no two look the same.</summary>
    public static Vector2 Shift(uint seed) => new Vector2(seed % 977, seed % 613) * 1.37f;
    private static readonly float[] Levels = [.62f, .28f, .08f];

    /// <summary>A floe near the horizon: snow with an edge, and nothing below the water.</summary>
    public static void Speck(Shape shape, Vector2[] rim, float thick, uint seed)
    {
        const int n = 11; float top = thick / 2 + .15f, sea = thick / 2 - thick * Dry - .05f; var line = new Vector2[n]; for (int i = 0; i < n; i++) { var p = rim[i * rim.Length / n]; line[i] = p * (.94f + .1f * SeededNoise.At((int)(seed % 9973), i, 7, 501)); }
        uint middle = shape.Point(new(0, top + .12f, 0), Vector3.UnitY, default, new(1, .06f, 0, 1)); for (int i = 0; i < n; i++)
        {
            Vector2 a = line[i], b = line[(i + 1) % n]; Vector3 u = new(a.X, top, a.Y), v = new(b.X, top, b.Y), down = new(0, sea - top, 0); if (Vector3.Cross(u, v).Y > 0) (u, v) = (v, u); var o = Vector3.Normalize(new Vector3(u.X + v.X, 0, u.Z + v.Z));
            uint x = shape.Point(u, Vector3.Normalize(Vector3.UnitY * 2 + o), new(u.X, u.Z), new(1, .06f, 0, 1)), y = shape.Point(v, Vector3.Normalize(Vector3.UnitY * 2 + o), new(v.X, v.Z), new(1, .06f, 0, 1)); shape.Face(middle, y, x);
            uint c = shape.Point(u, o, new(u.X, u.Z), new(1, .3f, .3f, .9f)), d = shape.Point(v, o, new(v.X, v.Z), new(1, .3f, .3f, .9f)), e = shape.Point(u + down, o, new(u.X, u.Z), new(.3f, .5f, .5f, .6f)), f = shape.Point(v + down, o, new(v.X, v.Z), new(.3f, .5f, .5f, .6f)); shape.Face(c, d, f); shape.Face(c, f, e);
        }
    }

    /// <param name="fine">2 for what lies beside a boat, 1 for the middle distance, 0 for the horizon.</param>
    /// <param name="flat">For ice that somebody walks on: what is drawn stays close to what carries.</param>
    public static void Add(Shape shape, Vector2[] rim, float thick, uint seed, int fine, bool flat = false) { foreach (bool _ in Steps(shape, rim, thick, seed, fine, flat)) { } }
    /// <summary>The same in steps of a millisecond or two.</summary>
    public static IEnumerable<bool> Steps(Shape shape, Vector2[] rim, float thick, uint seed, int fine, bool flat = false)
    {
        var line = Outline(rim, Levels[fine]); int count = line.Length; float top = thick / 2, sea = top - thick * Dry, foot = -top; var far = Shift(seed); var middle = Vector2.Zero; foreach (var p in line) middle += p / count; float along = 0;
        float N(Vector2 p, float size, uint salt) => SeededNoise.Value(p / size + far, salt); float relief = flat ? .35f : 1, crisp = fine == 2 ? 1 : fine == 1 ? .55f : .1f;
        // Where blocks were pushed up. Snow lies against them in the lee.
        var heaps = new List<(Vector2 At, float Wide, float High)>(); float radius = rim.Max(p => p.Length()); int many = flat || radius < 4 ? 0 : (int)(SeededNoise.At((int)(seed % 9973), 1, 0, 501) * 4.4f);
        for (int h = 0; h < many; h++) { float a = SeededNoise.At((int)(seed % 9973), h, 2, 501) * MathF.Tau, r = radius * (.25f + .40f * SeededNoise.At((int)(seed % 9973), h, 3, 501)); heaps.Add((middle + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, .5f + .7f * SeededNoise.At((int)(seed % 9973), h, 4, 501), .16f + .22f * SeededNoise.At((int)(seed % 9973), h, 5, 501))); }
        float Snow(Vector2 p) => (.07f + .17f * N(p, 2.9f, 502)) * (flat ? .4f : 1);
        float High(Vector2 p, float inset)
        {
            float h = top + Snow(p), in_ = MathF.Min(1, inset / .7f); var w = new Vector2(p.X * .8f + p.Y * .6f, -p.X * .6f + p.Y * .8f); float ridge = 1 - MathF.Abs(2 * Murk(new Vector2(w.X / 2.1f, w.Y / .62f) + far, 3, 503) - 1);
            h += relief * in_ * (.085f * crisp * (ridge * ridge - .4f) + .10f * (Murk(p / 1.9f + far, 3, 504) - .5f)); foreach (var (at, wide, high) in heaps) { var d = p - at; float lee = Vector2.Dot(d, new(.8f, .6f)), side = Vector2.Dot(d, new(-.6f, .8f)); lee = lee > 0 ? lee * .42f : lee * 1.1f; h += high * MathF.Exp(-(lee * lee + side * side) / (wide * wide)) * in_; } return h;
        }
        int rings = fine == 2 ? 40 : fine == 1 ? 14 : 3, curl = fine == 2 ? 8 : fine == 1 ? 4 : 2; float[] ice = fine == 2 ? [.22f, .18f, .145f, .115f, .09f, .065f, .04f, .015f, -.01f, -.035f, -.06f, -.09f, -.12f, -.16f, -.20f, -.25f, -.31f, -.38f, -.46f, -.56f, -.68f, -.82f, -1] : fine == 1 ? [.2f, .11f, .03f, -.05f, -.13f, -.24f, -.42f, -.68f, -1] : [.06f, -.2f, -1];
        int rows = rings + curl + ice.Length, wide_ = count + 1; var at_ = new Vector3[wide_ * rows]; var tone = new Vector4[at_.Length]; var uv = new Vector2[at_.Length];
        for (int i = 0; i < count; i++)
        {
            var p = line[i]; var way = line[(i + 1) % count] - line[(i + count - 1) % count]; var o = Vector2.Normalize(new Vector2(-way.Y, way.X)); if (Vector2.Dot(o, p - middle) < 0) o = -o; if (i > 0) along += Vector2.Distance(p, line[i - 1]);
            // The line of the map is what boats touch. The shelf below the water reaches it, the snow stays behind it here and there.
            float bay = N(p, 2.3f, 505), back = flat ? .04f : .24f * bay * bay + .07f * Murk(p / .5f + far, 2, 506); if (!flat) { var c = SeededNoise.Cells(p / 1.15f + far, 514); back += .26f * c.Id * c.Id * Smooth(0, .22f, c.Second - c.Nearest); } var edge = p - o * back; float snow = Snow(edge), roll = Math.Clamp(snow * .55f + .02f, .035f, .13f), lip = (.01f + .11f * N(p, 1.05f, 507)) * relief;
            float notch = (.05f + .30f * MathF.Pow(N(p, 1.35f, 508), 1.6f)) * (fine == 0 ? .5f : 1), shelf = back + .06f + .36f * N(p, 1.9f, 509), crown = High(edge, 0); int n = 0;
            var start = edge + o * (lip - roll); float length = Vector2.Distance(start, middle);
            for (int k = 0; k < rings; k++) { float g = k == 0 ? .9995f : MathF.Pow(1 - k / (float)rings, 1.22f); var q = start + (middle - start) * g; Put(i, n++, new(q.X, High(q, length * g), q.Y), new(1, .06f, 0, 1)); }
            for (int k = 0; k < curl; k++) { float a = MathF.PI / 2 - (k + 0f) / (curl - 1) * 2.35f; var q = start + o * (roll * MathF.Cos(a)); float bulge = .022f * (SeededNoise.Value(new Vector3(q.X, a, q.Y) * 4.1f, 510) - .5f) * relief; Put(i, n++, new(q.X + o.X * bulge, crown - roll + roll * MathF.Sin(a), q.Y + o.Y * bulge), new(1, .1f + .25f * k / curl, .25f + .6f * k / curl, 1 - .35f * MathF.Max(0, k / (float)curl - .5f) * 2)); }
            float under = crown - roll * 1.75f; for (int k = 0; k < ice.Length; k++)
            {
                float y = ice[k] > 0 ? sea + (under - .03f - sea) * ice[k] / .22f : sea - (sea - foot) * MathF.Pow(-ice[k], 1.12f), h = y - sea; float eaten = notch * MathF.Exp(-(h - .02f) * (h - .02f) / (h > .02f ? .0085f : .07f)), reach = shelf * Smooth(.24f, .48f, -h) * (1 - .95f * Smooth(.55f, sea - foot, -h)), out_ = -.03f - eaten + reach; var q = edge + o * out_;
                if (fine > 0) { var r = new Vector3(q.X, y, q.Y); float d = .085f * (Murk(r * 2.6f + new Vector3(far.X, 0, far.Y), 3, 511) - .5f); if (h < .05f) { float cup = SeededNoise.Cells(new Vector3(r.X, r.Y * 1.3f, r.Z) * 2.7f + new Vector3(far.X, 0, far.Y), 512).Nearest; d += .085f * (cup - .45f) * Smooth(-.05f, .2f, -h); } else { float drip = N(new(along, seed % 71), .16f, 513); d += .035f * (drip - .5f) * Smooth(.05f, .15f, h); } q += o * d;
                    // It broke along planes, so it stands in steps and corners.
                    var piece = SeededNoise.Cells(new Vector3(r.X, r.Y * 1.5f, r.Z) * 1.55f + new Vector3(far.X, 0, far.Y), 515); var small = SeededNoise.Cells(r * 4.3f + new Vector3(far.X, 0, far.Y), 516); float gap = Smooth(0, .10f, piece.Second - piece.Nearest); q += o * (((piece.Id - .5f) * .20f - .05f * (1 - gap) + (small.Id - .5f) * .055f) * (fine == 2 ? 1 : .6f)); }
                float dim = h > .01f ? .45f + .4f * Smooth(.05f, .22f, h) : 1 - .55f * MathF.Exp(-(h + .02f) * (h + .02f) / .003f); Put(i, n++, new(q.X, y, q.Y), new(.5f * Smooth(.10f, .24f, h), .22f + .35f * MathF.Exp(-h * h / .03f) + .30f * Smooth(0, .06f, -h) + .40f * Smooth(.1f, .9f, -h), h > 0 ? .55f : Math.Clamp(1 - (-h) * 1.1f, 0, 1), dim));
            }
            if (i % 4 == 3) yield return true;
            void Put(int column, int row, Vector3 v, Vector4 t) { int id = row * wide_ + column; at_[id] = v; tone[id] = t; uv[id] = new Vector2(v.X, v.Z) + far; }
        }
        for (int r = 0; r < rows; r++) { at_[r * wide_ + count] = at_[r * wide_]; tone[r * wide_ + count] = tone[r * wide_]; uv[r * wide_ + count] = uv[r * wide_]; }
        // Normals from the neighbours, the side turned outward.
        bool clock = Vector3.Cross(at_[(rings - 2) * wide_ + 1] - at_[(rings - 2) * wide_], at_[(rings - 1) * wide_] - at_[(rings - 2) * wide_]).Y < 0; var ids = new uint[at_.Length];
        for (int r = 0; r < rows; r++) { if (r % 4 == 3) yield return true; for (int i = 0; i <= count; i++) { int id = r * wide_ + i; var across = at_[r * wide_ + (i + 1) % count] - at_[r * wide_ + (i % count + count - 1) % count]; var down = at_[Math.Min(rows - 1, r + 1) * wide_ + i] - at_[Math.Max(0, r - 1) * wide_ + i]; if (r == 0) down = at_[2 * wide_ + i] - at_[wide_ + i]; var n = Vector3.Cross(across, down); if (clock) n = -n; if (r < 2 || n.LengthSquared() < 1e-14f) n = Vector3.UnitY; ids[id] = shape.Point(at_[id], n, uv[id], tone[id]); } }
        yield return true; shape.Net(ids[0], count, rows - 1, clock); yield return true;
        if (fine > 0) foreach (var (at, wide, high) in heaps) for (int b = 0; b < 3; b++) { shape.Above = far; Block(shape, new(at.X, High(at, 9), at.Y), wide * (1 - .28f * b), seed + (uint)b * 7919, b, fine); shape.Above = null; yield return true; }
        static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    }

    /// <summary>A block of ice that was broken off, tilted and drifted in: flat on two sides, rough where it broke.</summary>
    private static void Block(Shape shape, Vector3 at, float size, uint seed, int turn, int fine)
    {
        float R(int k) => SeededNoise.At((int)(seed % 99991), k, 0, 520); var old = shape.Frame; var half = new Vector3(size * (.55f + .3f * R(1)), size * (.17f + .10f * R(2)), size * (.4f + .3f * R(3))); float spin = R(4) * MathF.Tau; var off = new Vector3(MathF.Cos(spin), 0, MathF.Sin(spin)) * size * .7f * turn;
        shape.Frame = Matrix4x4.CreateRotationX(.25f + .55f * R(5)) * Matrix4x4.CreateRotationY(spin) * Matrix4x4.CreateTranslation(at + off + new Vector3(0, size * (.10f - .06f * turn), 0)) * old; Chunk(shape, half, seed, fine == 2 ? 3 : 1, new(.5f, .12f, .3f, 1)); shape.Frame = old;
    }

    /// <summary>A broken piece of ice with faces, edges that melted round, and a coarse skin.</summary>
    public static void Chunk(Shape shape, Vector3 half, uint seed, int fine, Vector4 tone, float melt = .16f)
    {
        // Planes cut a round body, as breaking does. The distance to the nearest one gives the surface.
        Span<Vector4> cuts = stackalloc Vector4[13]; for (int i = 0; i < 6; i++) cuts[i] = new(i / 2 == 0 ? 1 - i % 2 * 2 : 0, i / 2 == 1 ? 1 - i % 2 * 2 : 0, i / 2 == 2 ? 1 - i % 2 * 2 : 0, .92f + .08f * SeededNoise.At(i, (int)(seed % 9973), 2, 521)); for (int i = 6; i < 13; i++) { float R(int k) => SeededNoise.At(i, (int)(seed % 9973), k, 522) * 2 - 1; var n = Vector3.Normalize(new Vector3(R(1), R(2) * .7f, R(3)) + new Vector3(.01f)); cuts[i] = new(n, .82f + .34f * MathF.Abs(R(4))); }
        var planes = cuts.ToArray(); int around = 10 + fine * 9, up = 6 + fine * 6; var far = new Vector3(seed % 97, seed % 89, seed % 83); shape.Sheet((u, v) =>
        {
            float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; var d = new Vector3(-MathF.Cos(a) * MathF.Cos(b), MathF.Sin(b), MathF.Sin(a) * MathF.Cos(b)); float sum = 0; foreach (var c in planes) { float t = Vector3.Dot(new(c.X, c.Y, c.Z), d) / c.W; if (t > 0) sum += MathF.Pow(t, 1.6f / melt); } float r = MathF.Pow(sum, -melt / 1.6f);
            r *= 1 + .16f * (Murk(d * 2.1f + far, 3, 523) - .5f) + (fine > 1 ? .05f * (Murk(d * 7 + far, 2, 524) - .5f) : 0); return d * r * half;
        }, around, up, (u, v) => new(u * (half.X + half.Z) * 3 + far.X, v * (half.Y + half.X) * 1.6f + far.Y), (_, _) => tone);
    }

    // The flat faces of a block: X, Y and Z of the way it looks, and how far it is from the middle.
    private static List<Vector4> Cuts(Vector3 half, uint seed)
    {
        int id = (int)(seed % 9973); float R(int i, int k) => SeededNoise.At(i, id, k, 525); var planes = new List<Vector4>();
        for (int i = 0; i < 14; i++)
        {
            var n = i < 6 ? new Vector3(i / 2 == 0 ? 1 - i % 2 * 2 : 0, i / 2 == 1 ? 1 - i % 2 * 2 : 0, i / 2 == 2 ? 1 - i % 2 * 2 : 0) + new Vector3(R(i, 1) - .5f, R(i, 2) - .5f, R(i, 3) - .5f) * .8f : new Vector3(R(i, 1) * 2 - 1, R(i, 2) * 2 - 1, R(i, 3) * 2 - 1); n = Vector3.Normalize(n + new Vector3(.001f));
            var reach = Vector3.Abs(n) * half; planes.Add(new(n, i < 6 ? reach.Length() * (.86f + .14f * R(i, 4)) : (reach.X + reach.Y + reach.Z) * (.50f + .26f * R(i, 4))));
        }
        return planes;
    }
    /// <summary>The corners of a <see cref="Block"/>, for its solid.</summary>
    public static Vector3[] Corners(Vector3 half, uint seed)
    {
        var planes = Cuts(half, seed); var list = new List<Vector3>();
        for (int a = 0; a < planes.Count; a++) for (int b = a + 1; b < planes.Count; b++) for (int c = b + 1; c < planes.Count; c++)
        {
            Vector3 p = new(planes[a].X, planes[a].Y, planes[a].Z), q = new(planes[b].X, planes[b].Y, planes[b].Z), r = new(planes[c].X, planes[c].Y, planes[c].Z), qr = Vector3.Cross(q, r); float d = Vector3.Dot(p, qr); if (MathF.Abs(d) < .02f) continue;
            var at = (qr * planes[a].W + Vector3.Cross(r, p) * planes[b].W + Vector3.Cross(p, q) * planes[c].W) / d; // No two close together and no four quite in one plane, which a solid does not like.
            if (planes.All(k => k.X * at.X + k.Y * at.Y + k.Z * at.Z < k.W + .001f) && list.All(o => Vector3.DistanceSquared(o, at) > .012f)) list.Add(at * (.95f + .04f * SeededNoise.At(list.Count, (int)(seed % 9973), 9, 525)));
        }
        return [.. list];
    }

    /// <summary>
    /// A block that broke out of a wall of ice: flat faces that meet in sharp, chipped edges. Each face shows how old the ice behind it is, and one or two still
    /// have the snow of the time when they looked up. For <see cref="Looks.Cliff"/>, with an instance that begins with 0.
    /// </summary>
    /// <param name="metre">Metres of picture for each metre of the shape, for blocks that are drawn larger than they are here.</param>
    public static void Block(Shape shape, Vector3 half, uint seed, int fine, float metre = 1)
    {
        int id = (int)(seed % 9973); float R(int i, int k) => SeededNoise.At(i, id, k, 525); var planes = Cuts(half, seed);
        float small = MathF.Min(half.X, MathF.Min(half.Y, half.Z)); var away = new Vector3(id % 97, id % 89, id % 83);
        for (int f = 0; f < planes.Count; f++)
        {
            Vector3 n = new(planes[f].X, planes[f].Y, planes[f].Z), t = Vector3.Normalize(Vector3.Cross(MathF.Abs(n.Y) < .8f ? Vector3.UnitY : Vector3.UnitX, n)), b = Vector3.Cross(n, t); float wide = half.Length() * 2; List<Vector3> rim = [n * planes[f].W - t * wide - b * wide, n * planes[f].W + t * wide - b * wide, n * planes[f].W + t * wide + b * wide, n * planes[f].W - t * wide + b * wide];
            for (int c = 0; c < planes.Count && rim.Count > 2; c++) { if (c == f) continue; Vector3 cut = new(planes[c].X, planes[c].Y, planes[c].Z); var next = new List<Vector3>(); for (int i = 0; i < rim.Count; i++) { Vector3 p = rim[i], q = rim[(i + 1) % rim.Count]; float dp = Vector3.Dot(p, cut) - planes[c].W, dq = Vector3.Dot(q, cut) - planes[c].W; if (dp <= 0) next.Add(p); if (dp < 0 != dq < 0) next.Add(Vector3.Lerp(p, q, dp / (dp - dq))); } rim = next; }
            if (rim.Count < 3) continue; int own = f; float old = .12f + .80f * R(f, 5) * R(f, 6) + (f >= 6 ? .16f : 0), snow = f == 2 ? .9f : f is 0 or 4 ? .35f * R(f, 7) : 0; var middle = Vector3.Zero; foreach (var p in rim) middle += p / rim.Count;
            // Edges are bitten off in shells, and the faces are not quite flat. Two faces tore, in steps that follow the layers of the ice.
            Vector3 Worn(Vector3 p) { float edge = 99; for (int c = 0; c < planes.Count; c++) if (c != own) edge = MathF.Min(edge, planes[c].W - Vector3.Dot(p, new(planes[c].X, planes[c].Y, planes[c].Z))); float bite = MathF.Max(0, Murk(p * (2.6f / small) + away, 3, 526) - .33f) * .85f * small, gone = MathF.Max(0, bite - edge); if (own is 1 or 3 or 5 or 8) { float step = (p.Y + .5f * p.X) / (.21f * small) + 2.2f * Murk(p * (1.1f / small) + away, 3, 529); gone += MathF.Min(1, edge / (.22f * small)) * small * .34f * ((MathF.Floor(step) % 2 == 0 ? step - MathF.Floor(step) : 1 - step + MathF.Floor(step)) * .5f + .5f * Murk(p * (2.2f / small) + away, 3, 530)); } return p * (1 - gone * .55f / MathF.Max(.1f, p.Length()) + .05f * (Murk(p * (1.4f / small) + away, 3, 527) - .5f) + .018f * (Murk(p * (6 / small) + away, 2, 528) - .5f)); }
            for (int k = 0; k < rim.Count; k++)
            {
                Vector3 p = rim[k], q = rim[(k + 1) % rim.Count]; if (Vector3.DistanceSquared(p, q) < 1e-6f) continue; int steps = Math.Max(1, fine); uint first = 0; float e = small * .02f;
                for (int j = 0; j <= steps; j++) for (int i = 0; i <= j; i++) { var at = j == 0 ? middle : Vector3.Lerp(Vector3.Lerp(middle, p, j / (float)steps), Vector3.Lerp(middle, q, j / (float)steps), i / (float)j); var on = Worn(at); var normal = Vector3.Normalize(Vector3.Cross(Worn(at + t * e) - Worn(at - t * e), Worn(at + b * e) - Worn(at - b * e))); uint put = shape.Point(on, normal, (MathF.Abs(n.Y) > .75f ? new Vector2(on.X, on.Z) : MathF.Abs(n.X) > MathF.Abs(n.Z) ? new Vector2(on.Z + 31, on.Y) : new Vector2(on.X, on.Y)) * metre + new Vector2(id % 41, id % 37), new(snow, old, 0, 1)); if (j == 0) first = put; }
                for (int j = 0; j < steps; j++) for (int i = 0; i <= j; i++) { uint a = first + (uint)(j * (j + 1) / 2 + i), c = first + (uint)((j + 1) * (j + 2) / 2 + i); shape.Face(a, c, c + 1); if (i < j) shape.Face(a, c + 1, a + 1); }
            }
        }
    }

    // The outline with rounded corners and points at even distances.
    private static Vector2[] Outline(Vector2[] rim, float step)
    {
        var line = rim.ToList(); for (int pass = 0; pass < 3; pass++) { var next = new List<Vector2>(line.Count * 2); float cut = pass == 0 ? .14f : .25f; for (int i = 0; i < line.Count; i++) { Vector2 a = line[i], b = line[(i + 1) % line.Count]; next.Add(Vector2.Lerp(a, b, cut)); next.Add(Vector2.Lerp(a, b, 1 - cut)); } line = next; }
        float all = 0; for (int i = 0; i < line.Count; i++) all += Vector2.Distance(line[i], line[(i + 1) % line.Count]); int count = Math.Max(12, (int)(all / step)); float each = all / count, want = 0, gone = 0; var even = new Vector2[count]; int k = 0;
        for (int i = 0; i < line.Count && k < count; i++) { Vector2 a = line[i], b = line[(i + 1) % line.Count]; float d = Vector2.Distance(a, b); while (k < count && want <= gone + d) { even[k++] = d > 1e-6f ? Vector2.Lerp(a, b, (want - gone) / d) : a; want += each; } gone += d; } while (k < count) even[k++] = line[^1]; return even;
    }

    /// <summary>
    /// What is inside the ice, as a picture that repeats: broken planes in R, clouds of air in G, the cups that melting leaves in B, and single bubbles in A.
    /// </summary>
    public static IEnumerable<float> Inside(byte[] pixels, int size)
    {
        // What changes slowly is worked out for every fourth pixel, clouds for every second, and only the cracks for all.
        int quarter = size / 4, half = size / 2; var slow = new Vector4[quarter * quarter]; var there = new Vector3[slow.Length]; var edges = new Vector4[slow.Length]; var cloud = new float[half * half]; const int Rows = 8;
        for (int start = 0; start < quarter; start += Rows)
        {
            int from = start; Parallel.For(from, Math.Min(quarter, from + Rows), y =>
            {
                for (int x = 0; x < quarter; x++)
                {
                    var p = new Vector2(x, y) / quarter; var warp = new Vector2(Murk(p * 6, 4, 531, .5f, 6), Murk(p * 6, 4, 532, .5f, 6)) - new Vector2(.5f); var c = SeededNoise.Cells(p * 9 + warp * .7f, 537, 1, 9); var d = SeededNoise.Cells(p * 23 + warp * 1.2f, 538, 1, 23);
                    slow[y * quarter + x] = new(warp, .72f * MathF.Min(1, c.Nearest * c.Nearest * 1.7f) + .28f * MathF.Min(1, d.Nearest * d.Nearest * 1.7f), 0); edges[y * quarter + x] = new(Edge(p, warp, 3, 533), Edge(p, warp, 7, 534), Edge(p, warp, 17, 535), 0); there[y * quarter + x] = Vector3.Clamp((new Vector3(Murk(p * 9, 2, 542, .5f, 9), Murk(p * 9, 2, 543, .5f, 9), Murk(p * 9, 2, 544, .5f, 9)) - new Vector3(.42f)) * 5, default, Vector3.One);
                }
            }); yield return .3f * start / quarter;
        }
        for (int start = 0; start < half; start += Rows * 2)
        {
            int from = start; Parallel.For(from, Math.Min(half, from + Rows * 2), y => { for (int x = 0; x < half; x++) { var warp = Between(slow, quarter, x * .5f, y * .5f); cloud[y * half + x] = Math.Clamp((Murk(new Vector2(x, y) / half * 5 + new Vector2(warp.X, warp.Y) * .8f, 6, 536, .55f, 5) - .28f) / .46f, 0, 1); } }); yield return .3f + .2f * start / half;
        }
        for (int start = 0; start < size; start += Rows * 2)
        {
            int from = start; Parallel.For(from, Math.Min(size, from + Rows * 2), y =>
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x, y) / size; var s = Between(slow, quarter, x * .25f, y * .25f); var warp = new Vector2(s.X, s.Y); int qx = x / 4, qy = y / 4, rx = (qx + 1) % quarter, ry = (qy + 1) % quarter; float fx = x % 4 * .25f, fy = y % 4 * .25f; var share = Vector3.Lerp(Vector3.Lerp(there[qy * quarter + qx], there[qy * quarter + rx], fx), Vector3.Lerp(there[ry * quarter + qx], there[ry * quarter + rx], fx), fy) * new Vector3(1, .75f, .5f);
                    var about = Between(edges, quarter, x * .25f, y * .25f); float crack = 0; Plane(3, .012f, 533, share.X, about.X); Plane(7, .016f, 534, share.Y, about.Y); Plane(17, .03f, 535, share.Z, about.Z);
                    void Plane(int cells, float wide, uint salt, float share, float edge) { if (share <= .004f || share * 1.22f <= crack || edge > wide * 26) return; if (edge < wide * 4) edge = Edge(p, warp, cells, salt); float soft = MathF.Exp(-edge / (wide * 6)), thin = soft * soft * soft; crack = MathF.Max(crack, share * (thin * thin + .22f * soft)); }
                    int hx = x / 2, hy = y / 2, gx = (hx + 1) % half, gy = (hy + 1) % half; float white = float.Lerp(float.Lerp(cloud[hy * half + hx], cloud[hy * half + gx], (x & 1) * .5f), float.Lerp(cloud[gy * half + hx], cloud[gy * half + gx], (x & 1) * .5f), (y & 1) * .5f);
                    int i = (y * size + x) * 4; pixels[i] = Pack(crack); pixels[i + 1] = Pack(white); pixels[i + 2] = Pack(s.Z);
                }
            }); yield return .5f + .5f * start / size;
        }
        // Bubbles are few and small, so each is drawn by itself.
        foreach (var (cells, salt) in ((int, uint)[])[(38, 539), (90, 540)])
            for (int j = 0; j < cells; j++) for (int i = 0; i < cells; i++)
            {
                uint h = SeededNoise.Hash(i, j, 0, salt); float id = (h * 3812015801u >> 8) / 16777216f; if (id <= .45f) continue; float r = .10f + .24f * id * id, cell = size / (float)cells; var middle = new Vector2(i + .5f + .9f * ((h >> 8) / 16777216f - .5f), j + .5f + .9f * ((h * 2654435761u >> 8) / 16777216f - .5f)) * cell; int reach = (int)(r * cell) + 1;
                for (int y = -reach; y <= reach + 1; y++) for (int x = -reach; x <= reach + 1; x++) { int px = (int)middle.X + x, py = (int)middle.Y + y; float far = Vector2.Distance(new(px, py), middle) / cell; if (far >= r) continue; int at = (((py % size + size) % size) * size + (px % size + size) % size) * 4 + 3; pixels[at] = Math.Max(pixels[at], Pack((r - far) / .08f)); }
            }
        yield return 1; static float Edge(Vector2 p, Vector2 warp, int cells, uint salt) { var c = SeededNoise.Cells(p * cells + warp * (cells * .11f), salt, 1, cells); return c.Second - c.Nearest; }
        static byte Pack(float x) => (byte)Math.Clamp(x * 255 + .5f, 0, 255);
        static Vector4 Between(Vector4[] of, int n, float x, float y) { int a = (int)x, b = (int)y, c = (a + 1) % n, d = (b + 1) % n; float fx = x - a, fy = y - b; return Vector4.Lerp(Vector4.Lerp(of[b * n + a], of[b * n + c], fx), Vector4.Lerp(of[d * n + a], of[d * n + c], fx), fy); }
    }
}
