using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a piece of the workshop is made of. Each kind becomes one merged mesh.</summary>
internal enum Stuff { Floor, Brick, Timber, Bench, Ground, Plaster, Iron, Brass, Enamel, Cord, Shaving, Leaf, Grass, Paper }

/// <summary>
/// Builds static geometry in world units and merges it by material, so the whole room draws in a few
/// batches and every photographed surface keeps its true scale on walls, boards and beams alike.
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

    private Heap For(Stuff stuff)
    {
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
    }

    public void Quad(Stuff stuff, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector3 color)
    {
        var tint = new Vector4(Vector3.Clamp(color, Vector3.Zero, Vector3.One), 1);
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
        var tint = new Vector4(Vector3.Clamp(color, Vector3.Zero, Vector3.One), 1);
        int grain = size.Y >= size.X && size.Y >= size.Z ? 1 : size.X >= size.Z ? 0 : 2;
        var part = new Vector2(_part * .7548777f % 1, _part * .5698403f % 1) * 7;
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
    public void Tube(Stuff stuff, ReadOnlySpan<Vector3> points, ReadOnlySpan<float> radii, int sides, Vector3 color, float alpha = 1)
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
        var tint = new Vector4(color, 1);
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
            float before = run;
            run += new Vector2(b.R - a.R, b.H - a.H).Length();
            for (int j = 0; j < sides; j++)
            {
                Vertex At((float R, float H) p, int k, float up, Vector2 lean)
                {
                    float angle = k * Tau / sides, face = facets ? (j + .5f) * Tau / sides : angle;
                    var dir = new Vector3(Sin(face), 0, Cos(face));
                    var n = dir * lean.X + Vector3.UnitY * lean.Y;
                    return new(foot + new Vector3(Sin(angle) * p.R, p.H, Cos(angle) * p.R), n, tint, new(foot.X + angle * widest, -up - foot.Z));
                }
                Quad(stuff, At(a, j, before, low), At(a, j + 1, before, low), At(b, j + 1, run, high), At(b, j, run, high));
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
                { Passes = passes, Id = stuff.ToString().ToLowerInvariant() });
        _heaps.Clear();
    }

    /// <summary>Take what was built from one material as a mesh of its own, for parts that move.</summary>
    public Mesh Single(Stuff stuff)
    {
        var heap = For(stuff);
        _heaps.Remove((stuff, Passes));
        return Finish(stuff, heap);
    }

    private static Mesh Finish(Stuff stuff, Heap heap)
    {
        var (material, picture, tile) = Look(stuff);
        var maps = stuff switch
        {
            Stuff.Shaving => new SurfaceMaps(DoubleSided: true),
            Stuff.Leaf => Pictures.Leaves,
            Stuff.Paper => Pictures.Plan,
            _ => picture == null ? null : Photo(picture)
        };
        var vertices = heap.Vertices.ToArray();
        foreach (ref var v in vertices.AsSpan()) v = v with { UV = v.UV / tile };
        return new(vertices, [.. heap.Indices]) { Material = material, Maps = maps, Uv1 = maps == null ? null : Array.ConvertAll(vertices, v => v.UV) };
    }

    private static readonly ModelScene Photos = Scenes.Load("surfaces");

    // Brightness in the photographs is relative, so they multiply the colors given here.
    private static SurfaceMaps Photo(string name)
    {
        var maps = Photos.Primitives.Single(p => p.MaterialName == name).Mesh.Maps!;
        static TextureMap? Fine(TextureMap? map) => map == null ? null : map with { Anisotropy = 8 };
        return maps with { BaseColor = Fine(maps.BaseColor), Normal = Fine(maps.Normal), MetallicRoughness = Fine(maps.MetallicRoughness), Occlusion = Fine(maps.Occlusion) };
    }

    /// <summary>Factors, picture and its width in meters.</summary>
    private static (PbrMaterial Material, string? Picture, float Tile) Look(Stuff stuff) => stuff switch
    {
        Stuff.Floor => (new(Vector4.One, 0, .85f), "floor", 2),
        Stuff.Brick => (new(Vector4.One, 0, .95f), "brick", 1.8f),
        Stuff.Timber => (new(Vector4.One, 0, .9f), "timber", 1.4f),
        Stuff.Bench => (new(Vector4.One, 0, .75f), "bench", 1.6f),
        Stuff.Ground => (new(Vector4.One, 0, 1), "ground", 2.4f),
        Stuff.Plaster => (new(Vector4.One, 0, .95f), "plaster", 2),
        Stuff.Iron => (new(Vector4.One, .8f, .5f), null, 1),
        Stuff.Brass => (new(Vector4.One, .95f, .27f), null, 1),
        Stuff.Enamel => (new(Vector4.One, 0, .22f), null, 1),
        Stuff.Leaf => (new(Vector4.One, 0, .75f), null, 1),
        Stuff.Grass => (new(Vector4.One, 0, 1), null, 1),
        _ => (new(Vector4.One, 0, .9f), null, 1)
    };
}
