using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a piece of the workshop is made of. Each kind becomes one merged mesh.</summary>
internal enum Stuff { Floor, Brick, Yard, Timber, Bench, Fine, Painted, Ground, Iron, Brass, Enamel, Glass, Cord, Shaving, Leaf, Grass, Paper, Web }

/// <summary>
/// Builds static geometry in world units and merges it by material, so the whole room draws in a few
/// batches and every photographed surface keeps its true scale on walls, boards and beams alike. The alpha of a
/// vertex color says how exposed the place is: 1 on an edge, where paint chips and hands polish.
/// </summary>
internal sealed class Carpenter
{
    private sealed class Heap
    {
        public readonly List<Vertex> Vertices = [];
        public readonly List<uint> Indices = [];

        // Vertices carry their distance along the surface in meters. A face without one is laid out along its main axis.
        public void Lay(int first)
        {
            var span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Vertices)[first..];
            foreach (var v in span)
                if (v.UV != default) return;
            var n = Vector3.Cross(span[1].Position - span[0].Position, span[2].Position - span[0].Position);
            if (n.LengthSquared() < 1e-14f && span.Length > 3) n = Vector3.Cross(span[2].Position - span[0].Position, span[3].Position - span[0].Position);
            foreach (ref var v in span) v = v with { UV = Flat(v.Position, n) };
        }
    }

    private static Vector2 Flat(Vector3 p, Vector3 n)
    {
        var m = Vector3.Abs(n);
        return m.X >= m.Y && m.X >= m.Z ? new(p.Z, -p.Y) : m.Y >= m.Z ? new(p.X, -p.Z) : new(p.X, -p.Y);
    }

    private readonly Dictionary<(Stuff, RenderPass), Heap> _heaps = [];
    // The same shapes without their relief. The live light traces these.
    private readonly Heap _plain = new();
    private bool _simple;
    private readonly Random _random;
    private int _part;
    /// <summary>Passes for the pieces added from now on. Ground receives shadows without casting them.</summary>
    public RenderPass Passes { get; set; } = RenderPass.Both;

    public Carpenter(int seed) => _random = new Random(seed);
    public float Range(float low, float high) => float.Lerp(low, high, _random.NextSingle());

    /// <summary>A display color as linear reflectance.</summary>
    public static Vector3 Tone(int rgb)
    {
        static float Linear(int c) => Pow(c / 255f, 2.2f);
        return new(Linear(rgb >> 16 & 255), Linear(rgb >> 8 & 255), Linear(rgb & 255));
    }

    private static bool Large(Stuff stuff) => stuff is Stuff.Floor or Stuff.Brick or Stuff.Yard or Stuff.Timber or Stuff.Bench or Stuff.Painted;

    private Heap For(Stuff stuff)
    {
        if (_simple) return _plain;
        if (!_heaps.TryGetValue((stuff, Passes), out var heap)) _heaps[(stuff, Passes)] = heap = new();
        return heap;
    }

    /// <summary>Four corners in order around the face. The winding follows the normals.</summary>
    public void Quad(Stuff stuff, Vertex a, Vertex b, Vertex c, Vertex d)
    {
        var heap = For(stuff);
        uint k = (uint)heap.Vertices.Count;
        heap.Vertices.AddRange([a, b, c, d]);
        heap.Lay((int)k);
        bool forward = Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position) +
            Vector3.Cross(c.Position - a.Position, d.Position - a.Position), a.Normal + b.Normal + c.Normal + d.Normal) > 0;
        heap.Indices.AddRange(forward ? [k, k + 1, k + 2, k, k + 2, k + 3] : [k, k + 2, k + 1, k, k + 3, k + 2]);
        if (_simple || !Large(stuff)) return;
        _simple = true;
        Quad(stuff, a, b, c, d);
        _simple = false;
    }

    public void Quad(Stuff stuff, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector3 color)
    {
        var tint = new Vector4(Vector3.Clamp(color, Vector3.Zero, Vector3.One), .4f);
        Quad(stuff, new(a, normal, tint, default), new(b, normal, tint, default), new(c, normal, tint, default), new(d, normal, tint, default));
    }

    public void Triangle(Stuff stuff, Vertex a, Vertex b, Vertex c)
    {
        var heap = For(stuff);
        uint k = (uint)heap.Vertices.Count;
        heap.Vertices.AddRange([a, b, c]);
        heap.Lay((int)k);
        bool forward = Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position), a.Normal + b.Normal + c.Normal) > 0;
        heap.Indices.AddRange(forward ? [k, k + 1, k + 2] : [k, k + 2, k + 1]);
    }

    /// <summary>
    /// A box of the given full size, placed by a rotation and translation. A bevel rounds its edges. Grain runs
    /// along its longest side, and every box takes another part of the texture, as separate boards do.
    /// </summary>
    public void Block(Stuff stuff, Matrix4x4 place, Vector3 size, Vector3 color, float bevel = 0)
    {
        var half = size * .5f;
        bevel = MathF.Min(bevel, .45f * MathF.Min(size.X, MathF.Min(size.Y, size.Z)));
        var tint = new Vector4(Vector3.Clamp(color, Vector3.Zero, Vector3.One), .4f);
        int grain = size.Y >= size.X && size.Y >= size.Z ? 1 : size.X >= size.Z ? 0 : 2;
        var part = new Vector2(_part * .7548777f % 1, _part * .5698403f % 1) * 7;
        if (!_simple && bevel > 0 && size[grain] > .16f && stuff is Stuff.Floor or Stuff.Timber or Stuff.Bench or Stuff.Fine or Stuff.Painted)
        {
            Sawn(stuff, place, half, grain, bevel, tint, part);
            if (!Large(stuff)) return;
            _simple = true;
            Block(stuff, place, size, color);
            _simple = false;
            return;
        }
        _part++;
        Vertex At(int axis, int corner)
        {
            Span<float> sign = [(corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1];
            Vector3 p = default, n = default;
            for (int i = 0; i < 3; i++) p[i] = sign[i] * (half[i] - (i == axis ? 0 : bevel));
            n[axis] = sign[axis];
            int v = axis == grain ? (axis + 1) % 3 : grain;
            return new(Vector3.Transform(p, place), Vector3.TransformNormal(n, place), tint, part + new Vector2(p[3 - axis - v], -p[v]));
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int u = 1 << (axis + 1) % 3, v = 1 << (axis + 2) % 3;
            foreach (int side in (ReadOnlySpan<int>)[0, 1 << axis])
                Quad(stuff, At(axis, side), At(axis, side | u), At(axis, side | u | v), At(axis, side | v));
            if (bevel <= 0) continue;
            // The four edges parallel to this axis join the two neighboring faces.
            int a = (axis + 1) % 3, b = (axis + 2) % 3, along = 1 << axis;
            for (int i = 0; i < 4; i++)
            {
                int corner = ((i & 1) != 0 ? u : 0) | ((i & 2) != 0 ? v : 0);
                Quad(stuff, At(a, corner), At(a, corner | along), At(b, corner | along), At(b, corner));
            }
        }
        if (bevel > 0)
            for (int corner = 0; corner < 8; corner++) Triangle(stuff, At(0, corner), At(1, corner), At(2, corner));
    }

    /// <summary>
    /// A board as a saw and forty years leave it. Its edges are round and chipped, its faces cup and wander by a
    /// millimeter or two, always inward, so it never leaves the box.
    /// </summary>
    private void Sawn(Stuff stuff, Matrix4x4 place, Vector3 half, int grain, float bevel, Vector4 tint, Vector2 part)
    {
        _part++;
        var heap = For(stuff);
        int a = (grain + 1) % 3, b = (grain + 2) % 3, steps = Math.Clamp((int)(half[grain] * 2 / .07f), 2, 48);
        float thin = MathF.Min(half[a], half[b]), inset = MathF.Min(.016f, thin * .6f), chip = MathF.Min(bevel * 1.6f, thin * .35f), wander = MathF.Min(.0016f, thin * .08f);
        float seed = _random.NextSingle() * 90;
        // Four sides, each with two points on both edges and the start of the round edge behind it.
        const int ring = 24;
        Span<(Vector2 At, Vector2 Normal, float U, float Wear)> points = stackalloc (Vector2, Vector2, float, float)[ring];
        Span<float> loss = stackalloc float[4];
        uint first = (uint)heap.Vertices.Count;
        for (int j = 0; j <= steps; j++)
        {
            float t = j / (float)steps, g = (2 * t - 1) * half[grain], along = g + seed * 3;
            // The ends are chipped too.
            float end = MathF.Min(j, steps - j) == 0 ? bevel : 0;
            for (int c = 0; c < 4; c++)
            {
                float n = Wave(along * 13 + c * 17.3f + seed) * .6f + Wave(along * 37 + c * 5.1f) * .4f;
                loss[c] = bevel * (.85f + .3f * n) + chip * Math.Clamp((n - .62f) * 5, 0, 1);
            }
            for (int side = 0; side < 4; side++)
            {
                // Outward direction, direction along the side, and the corners at its start and end.
                var o = side switch { 0 => Vector2.UnitX, 1 => Vector2.UnitY, 2 => -Vector2.UnitX, _ => -Vector2.UnitY };
                var w = new Vector2(-o.Y, o.X);
                float deep = side % 2 == 0 ? half[a] : half[b], wide = side % 2 == 0 ? half[b] : half[a];
                float l0 = MathF.Min(loss[side], wide * .5f), l1 = MathF.Min(loss[(side + 1) % 4], wide * .5f), i0 = MathF.Min(l0 + inset, wide * .7f), i1 = MathF.Min(l1 + inset, wide * .7f);
                float dent = wander * (Wave(along * 2.3f + side * 9.7f + seed) + .4f * Wave(along * 9 + side * 3.3f)) + end * .4f, u = side * .31f;
                var soft = Vector2.Normalize(o - w * .45f);
                var next = Vector2.Normalize(o + w * .45f);
                int k = side * 6;
                points[k] = (o * (deep - dent) + w * (l0 - wide), soft, u + l0 - wide, 1);
                points[k + 1] = (o * (deep - dent) + w * (i0 - wide), o, u + i0 - wide, .15f);
                points[k + 2] = (o * (deep - dent) + w * (wide - i1), o, u + wide - i1, .15f);
                points[k + 3] = (o * (deep - dent) + w * (wide - l1), next, u + wide - l1, 1);
                // The round edge ends where the next side begins.
                float deep2 = side % 2 == 0 ? half[b] : half[a], dent2 = wander * (Wave(along * 2.3f + (side + 1) % 4 * 9.7f + seed) + .4f * Wave(along * 9 + (side + 1) % 4 * 3.3f)) + end * .4f;
                points[k + 4] = (points[k + 3].At, next, u + wide - l1, 1);
                points[k + 5] = (w * (deep2 - dent2) + o * (deep - l1), Vector2.Normalize(w + o * .45f), u + wide - l1 + l1 * 1.4f, 1);
            }
            foreach (var (at, normal, u, wear) in points)
            {
                Vector3 q = default, n = default;
                (q[a], q[b], q[grain]) = (at.X, at.Y, g);
                (n[a], n[b]) = (normal.X, normal.Y);
                heap.Vertices.Add(new(Vector3.Transform(q, place), Vector3.Normalize(Vector3.TransformNormal(n, place)), tint with { W = wear }, part + new Vector2(u, -g)));
            }
            if (j == 0) continue;
            for (int k = 0; k < ring; k++)
            {
                // Points 3 and 5 close a strip.
                if (k % 6 is 3 or 5) continue;
                uint now = first + (uint)(j * ring + k), last = now - ring;
                heap.Indices.AddRange([last, last + 1, now + 1, last, now + 1, now]);
            }
        }
        // The sawn ends, darker than the sides.
        for (int e = 0; e < 2; e++)
        {
            uint start = first + (uint)(e * steps * ring), middle = (uint)heap.Vertices.Count;
            Vector3 n = default, q = default;
            (n[grain], q[grain]) = (e == 0 ? -1 : 1, (e == 0 ? -1 : 1) * half[grain]);
            var normal = Vector3.TransformNormal(n, place);
            var dark = new Vector4(tint.X * .62f, tint.Y * .58f, tint.Z * .55f, .3f);
            heap.Vertices.Add(new(Vector3.Transform(q, place), normal, dark, part));
            for (int k = 0; k <= ring; k++)
            {
                var v = heap.Vertices[(int)start + k % ring];
                Matrix4x4.Invert(place, out var back);
                var at = Vector3.Transform(v.Position, back);
                heap.Vertices.Add(new(v.Position, normal, dark with { W = .8f }, part + new Vector2(at[a], at[b])));
                if (k > 0) heap.Indices.AddRange(e == 0 ? [middle, middle + (uint)k + 1, middle + (uint)k] : [middle, middle + (uint)k, middle + (uint)k + 1]);
            }
        }
    }

    // Smooth noise from 0 to 1.
    private static float Wave(float x)
    {
        static float Hash(int i)
        {
            uint h = (uint)i * 2654435761u;
            h = (h ^ h >> 15) * 2246822519u;
            return ((h ^ h >> 13) & 0xffff) / 65535f;
        }
        int k = (int)Floor(x);
        float f = x - k;
        return float.Lerp(Hash(k), Hash(k + 1), f * f * (3 - 2 * f));
    }

    public void Box(Stuff stuff, Vector3 min, Vector3 max, Vector3 color, float bevel = 0) =>
        Block(stuff, Matrix4x4.CreateTranslation((min + max) * .5f), max - min, color, bevel);

    /// <summary>A box that keeps the picture level on every side, for masonry.</summary>
    public void Masonry(Stuff stuff, Vector3 min, Vector3 max, Vector3 color)
    {
        for (int axis = 0; axis < 3; axis++)
        for (int side = 0; side < 2; side++)
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            Vector3 P(bool a, bool b)
            {
                Vector3 p = default;
                p[axis] = side == 0 ? min[axis] : max[axis];
                (p[u], p[v]) = (a ? max[u] : min[u], b ? max[v] : min[v]);
                return p;
            }
            Vector3 n = default;
            n[axis] = side == 0 ? -1 : 1;
            Quad(stuff, P(false, false), P(true, false), P(true, true), P(false, true), n, color);
        }
    }

    /// <summary>A beam of a square or flat section between two points.</summary>
    public void Beam(Stuff stuff, Vector3 a, Vector3 b, float width, float depth, Vector3 color, float bevel = 0, Vector3? hint = null)
    {
        var y = Vector3.Normalize(b - a);
        var guide = hint ?? (Abs(y.Y) < .9f ? Vector3.UnitY : Vector3.UnitZ);
        var x = Vector3.Normalize(Vector3.Cross(y, guide));
        var z = Vector3.Cross(x, y);
        var m = (a + b) * .5f;
        Block(stuff, new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, m.X, m.Y, m.Z, 1),
            new(width, Vector3.Distance(a, b), depth), color, bevel);
    }

    /// <summary>A smooth tube through points with a radius at each.</summary>
    public void Tube(Stuff stuff, ReadOnlySpan<Vector3> points, ReadOnlySpan<float> radii, int sides, Vector3 color, float alpha = .3f)
    {
        var tint = new Vector4(color, alpha);
        var rings = new Vertex[points.Length, sides + 1];
        var u = Vector3.UnitX;
        float length = 0;
        for (int i = 0; i < points.Length; i++)
        {
            if (i > 0) length += Vector3.Distance(points[i], points[i - 1]);
            var along = Vector3.Normalize(points[Math.Min(i + 1, points.Length - 1)] - points[Math.Max(i - 1, 0)]);
            u -= along * Vector3.Dot(u, along);
            u = u.LengthSquared() < 1e-4f ? Vector3.Normalize(Vector3.Cross(along, Vector3.UnitZ)) : Vector3.Normalize(u);
            var v = Vector3.Cross(along, u);
            for (int j = 0; j <= sides; j++)
            {
                float angle = j * Tau / sides;
                var n = u * Cos(angle) + v * Sin(angle);
                rings[i, j] = new(points[i] + n * radii[i], n, tint, new(angle * radii[0], -length));
            }
        }
        for (int i = 1; i < points.Length; i++)
        for (int j = 1; j <= sides; j++)
            Quad(stuff, rings[i - 1, j - 1], rings[i - 1, j], rings[i, j], rings[i, j - 1]);
    }

    /// <summary>A turned profile around a vertical axis, from bottom to top. Radii must stay above zero.</summary>
    public void Turn(Stuff stuff, Vector3 foot, int sides, Vector3 color, bool facets, params ReadOnlySpan<(float R, float H)> profile)
    {
        float widest = 0, run = 0;
        foreach (var (r, _) in profile) widest = MathF.Max(widest, r);
        var points = profile.ToArray();
        for (int i = 1; i < profile.Length; i++)
        {
            var (a, b) = (profile[i - 1], profile[i]);
            // Round over shallow angles between two parts of the profile, and keep sharp ones.
            Vector2 Side(int k)
            {
                var own = Vector2.Normalize(new(b.H - a.H, a.R - b.R));
                int j = k == i ? i + 1 : i - 1;
                if (facets || j < 1 || j >= points.Length) return own;
                var next = Vector2.Normalize(new(points[j].H - points[j - 1].H, points[j - 1].R - points[j].R));
                return Vector2.Dot(own, next) > .45f ? Vector2.Normalize(own + next) : own;
            }
            var (low, high) = (Side(i - 1), Side(i));
            // Rims and sharp turns of the profile lose their coat first.
            float Bare(int k) => k == 0 || k == points.Length - 1 || Vector2.Dot(Vector2.Normalize(new(points[k].H - points[k - 1].H, points[k - 1].R - points[k].R)),
                Vector2.Normalize(new(points[k + 1].H - points[k].H, points[k].R - points[k + 1].R))) < .8f ? 1 : .35f;
            var (from, to) = (new Vector4(color, Bare(i - 1)), new Vector4(color, Bare(i)));
            float before = run;
            run += new Vector2(b.R - a.R, b.H - a.H).Length();
            for (int j = 0; j < sides; j++)
            {
                Vertex At((float R, float H) p, int k, float up, Vector2 lean, Vector4 tint)
                {
                    float angle = k * Tau / sides, face = facets ? (j + .5f) * Tau / sides : angle;
                    var dir = new Vector3(Sin(face), 0, Cos(face));
                    var n = dir * lean.X + Vector3.UnitY * lean.Y;
                    return new(foot + new Vector3(Sin(angle) * p.R, p.H, Cos(angle) * p.R), n, tint, new(foot.X + angle * widest, -up - foot.Z));
                }
                Quad(stuff, At(a, j, before, low, from), At(a, j + 1, before, low, from), At(b, j + 1, run, high, to), At(b, j, run, high, to));
            }
        }
    }

    /// <summary>A horizontal disc facing up.</summary>
    public void Disc(Stuff stuff, Vector3 center, float radius, int sides, Vector3 color)
    {
        var tint = new Vector4(color, 1);
        Vertex Rim(int j) => new(center + new Vector3(Sin(j * Tau / sides), 0, Cos(j * Tau / sides)) * radius, Vector3.UnitY, tint, default);
        for (int j = 0; j < sides; j++) Triangle(stuff, new(center, Vector3.UnitY, tint, default), Rim(j), Rim(j + 1));
    }

    /// <summary>A double-sided card with its whole picture on it, lit as if it faced along <paramref name="normal"/>.</summary>
    public void Card(Stuff stuff, Vector3 center, Vector3 right, Vector3 up, Vector3 normal, Vector3 color)
    {
        var tint = new Vector4(Vector3.Clamp(color, Vector3.Zero, Vector3.One), 1);
        Quad(stuff, new(center - right - up, normal, tint, new(.001f, 1)), new(center + right - up, normal, tint, new(1, 1)),
            new(center + right + up, normal, tint, new(1, .001f)), new(center - right + up, normal, tint, new(.001f, .001f)));
    }

    /// <summary>A strip of wood that a plane rolled up.</summary>
    public void Shaving(Vector3 at, float turn, float radius, float width, float turns, Vector3 color)
    {
        const int steps = 14;
        var side = new Vector3(Cos(turn), 0, Sin(turn));
        var ahead = new Vector3(-side.Z, 0, side.X);
        Vector3 P(int i)
        {
            float t = i / (float)steps, a = t * turns * Tau, r = radius * (1 - .55f * t);
            return at + ahead * (Sin(a) * r) + new Vector3(0, radius - Cos(a) * r, 0) + side * (t * width * .5f);
        }
        for (int i = 0; i < steps; i++)
        {
            var (a, b) = (P(i), P(i + 1));
            var n = Vector3.Normalize(Vector3.Cross(b - a, side));
            Quad(Stuff.Shaving, a, a + side * width, b + side * width, b, n, color * Range(.85f, 1.1f));
        }
    }

    /// <summary>Merge every heap into one batch per material and pass.</summary>
    public void Submit(List<Batch> batches)
    {
        foreach (var ((stuff, passes), heap) in _heaps)
            batches.Add(new(Finish(stuff, heap), [new(Matrix4x4.Identity, Vector4.One)])
                { Passes = stuff == Stuff.Web ? RenderPass.Transparent : passes, Id = stuff.ToString().ToLowerInvariant() });
        _heaps.Clear();
    }

    /// <summary>Take what was built from one material as a mesh of its own, for parts that move.</summary>
    public Mesh Single(Stuff stuff)
    {
        var heap = For(stuff);
        _heaps.Remove((stuff, Passes));
        return Finish(stuff, heap);
    }

    /// <summary>Everything large that was built so far, as plain shapes in its average colors.</summary>
    public Batch Plain()
    {
        var mesh = new Mesh([.. _plain.Vertices], [.. _plain.Indices]) { Material = new(new(.62f, .62f, .62f, 1), 0, .9f) };
        _plain.Vertices.Clear();
        _plain.Indices.Clear();
        return new(mesh, [new(Matrix4x4.Identity, Vector4.One)]);
    }

    private static Mesh Finish(Stuff stuff, Heap heap)
    {
        var maps = stuff switch
        {
            Stuff.Shaving => new SurfaceMaps(DoubleSided: true),
            Stuff.Leaf => Pictures.Leaves,
            Stuff.Paper => Pictures.Plan,
            Stuff.Web => Pictures.Web,
            _ => null
        };
        var vertices = heap.Vertices.ToArray();
        if (Finishes.Of(stuff) is { } shading) return Geometry.RemoveDegenerateTriangles(new(vertices, [.. heap.Indices]) { Shading = shading });
        // Only the surface functions read the wear.
        if (stuff != Stuff.Web) foreach (ref var v in vertices.AsSpan()) v = v with { Color = v.Color with { W = 1 } };
        return new(vertices, [.. heap.Indices]) { Material = Look(stuff), Maps = maps, Uv1 = maps == null ? null : Array.ConvertAll(vertices, v => v.UV) };
    }

    private static PbrMaterial Look(Stuff stuff) => stuff switch
    {
        Stuff.Glass => new(Vector4.One, 0, .22f),
        Stuff.Leaf => new(Vector4.One, 0, .85f) { Translucency = new(.4f, .5f, .2f), TranslucencyDepth = .3f },
        Stuff.Grass => new(Vector4.One, 0, .8f),
        _ => new(Vector4.One, 0, .9f)
    };
}
