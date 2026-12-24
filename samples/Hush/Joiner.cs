using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a piece of the house is made of.</summary>
internal enum Stuff { Paper, Plaster, Walnut, Oak, Parquet, Boards, Tiles, Marble, Slab, Velvet, Iron, Brass, Pane, Bark, Soil, Leather, Wax, Soot, Book }

/// <summary>
/// Builds static geometry in world units and merges it by room and material, so a room draws in a few batches and a
/// room that nobody sees draws nothing. The alpha of a vertex color says how exposed the place is: 1 on an edge.
/// </summary>
internal sealed class Joiner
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

    private readonly Dictionary<(Stuff, Zone), Heap> _heaps = [];
    // The same shapes without their relief. The live light traces these.
    private readonly Heap _plain = new();
    private bool _simple;
    private readonly Random _random;
    private int _part;
    /// <summary>The room that gets what is built from now on.</summary>
    public Zone Zone { get; set; }

    public Joiner(int seed) => _random = new Random(seed);
    public float Range(float low, float high) => float.Lerp(low, high, _random.NextSingle());

    /// <summary>A display color as linear reflectance.</summary>
    public static Vector3 Tone(int rgb)
    {
        static float Linear(int c) => Pow(c / 255f, 2.2f);
        return new(Linear(rgb >> 16 & 255), Linear(rgb >> 8 & 255), Linear(rgb & 255));
    }

    private static bool Large(Stuff stuff) => stuff is Stuff.Paper or Stuff.Plaster or Stuff.Parquet or Stuff.Boards or Stuff.Tiles or Stuff.Marble;

    private Heap For(Stuff stuff)
    {
        if (_simple) return _plain;
        if (!_heaps.TryGetValue((stuff, Zone), out var heap)) _heaps[(stuff, Zone)] = heap = new();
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
        _part++;
        Vertex At(int axis, int corner, float wear = .15f)
        {
            Span<float> sign = [(corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1];
            Vector3 p = default, n = default;
            for (int i = 0; i < 3; i++) p[i] = sign[i] * (half[i] - (i == axis ? 0 : bevel));
            n[axis] = sign[axis];
            int v = axis == grain ? (axis + 1) % 3 : grain;
            return new(Vector3.Transform(p, place), Vector3.TransformNormal(n, place), tint with { W = wear }, part + new Vector2(p[3 - axis - v], -p[v]));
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
                Quad(stuff, At(a, corner, 1), At(a, corner | along, 1), At(b, corner | along, 1), At(b, corner, 1));
            }
        }
        if (bevel > 0)
            for (int corner = 0; corner < 8; corner++) Triangle(stuff, At(0, corner, 1), At(1, corner, 1), At(2, corner, 1));
    }

    public void Box(Stuff stuff, Vector3 min, Vector3 max, Vector3 color, float bevel = 0) =>
        Block(stuff, Matrix4x4.CreateTranslation((min + max) * .5f), max - min, color, bevel);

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

    /// <summary>Merge every heap into one mesh for each room and material.</summary>
    public IEnumerable<(Zone Zone, Stuff Stuff, Mesh Mesh)> Finish()
    {
        foreach (var ((stuff, zone), heap) in _heaps) yield return (zone, stuff, Finish(stuff, zone, heap));
        _heaps.Clear();
    }

    /// <summary>Take what was built from one material as a mesh of its own, for parts that move.</summary>
    public Mesh Single(Stuff stuff)
    {
        var heap = For(stuff);
        _heaps.Remove((stuff, Zone));
        return Finish(stuff, Zone, heap);
    }

    /// <summary>Everything large that was built so far, as plain shapes in its average colors.</summary>
    public Batch Plain()
    {
        var mesh = new Mesh([.. _plain.Vertices.Select(v => v with { Color = v.Color with { W = 1 } })], [.. _plain.Indices]) { Material = new(new(.62f, .62f, .62f, 1), 0, .9f) };
        _plain.Vertices.Clear();
        _plain.Indices.Clear();
        return new(mesh, [new(Matrix4x4.Identity, Vector4.One)]);
    }

    private static Mesh Finish(Stuff stuff, Zone zone, Heap heap)
    {
        var vertices = heap.Vertices.ToArray();
        if (Finishes.Of(stuff, zone) is { } shading) return Geometry.RemoveDegenerateTriangles(new(vertices, [.. heap.Indices]) { Shading = shading });
        foreach (ref var v in vertices.AsSpan()) v = v with { Color = v.Color with { W = 1 } };
        return new(vertices, [.. heap.Indices]) { Material = stuff switch
        {
            Stuff.Wax => new(Vector4.One, 0, .45f) { Translucency = new(.5f, .32f, .16f), TranslucencyDepth = .02f }, Stuff.Book => new(Vector4.One, 0, .55f), Stuff.Leather => new(Vector4.One, 0, .42f), _ => new(Vector4.One, 0, .95f)
        } };
    }
}
