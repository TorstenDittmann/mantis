using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a piece of the square is made of. Each kind becomes one merged mesh.</summary>
internal enum Stuff { Plaster, Limestone, Sett, Flagstone, Oak, Paint, Iron, Brass, Clay, Roof, Earth, Ivy, Cypress, Linen, Pane, Glass, Water, Soot }

/// <summary>
/// Builds static geometry in world units and merges it by material, so the whole square draws in a few
/// batches and every photographed surface keeps its true scale on walls, stones and timber alike.
/// </summary>
internal sealed class Mason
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

    public Mason(int seed) => _random = new Random(seed);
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
    /// along its longest side, and every box takes another part of the texture, as separate stones and boards do.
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

    /// <summary>
    /// A leaf or a branchlet cut out of a photograph, folded along its midrib. The region holds the left, top,
    /// right and bottom of the picture, whose foot is at the root.
    /// </summary>
    public void Leaf(Stuff stuff, Vector3 root, Vector3 tip, Vector3 normal, float width, Vector3 color, Vector4 region)
    {
        normal = Vector3.Normalize(normal);
        var side = Vector3.Normalize(Vector3.Cross(tip - root, normal)) * width * .5f;
        var fold = normal * width * .14f;
        var tint = new Vector4(Vector3.Clamp(color, Vector3.Zero, Vector3.One), 1);
        float middle = (region.X + region.Z) / 2;
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            var n = Vector3.Normalize(normal - s * .3f * Vector3.Normalize(side));
            float edge = s < 0 ? region.X : region.Z;
            Quad(stuff, new(root, n, tint, new(middle, region.W)), new(tip, n, tint, new(middle, region.Y)),
                new(tip + side * s + fold, n, tint, new(edge, region.Y)), new(root + side * s + fold, n, tint, new(edge, region.W)));
        }
    }

    /// <summary>
    /// A wall panel with rectangular openings. Colors vary with <paramref name="shade"/>, which receives the
    /// distance along the wall and the height, so damp at the foot and stains under sills need no texture.
    /// </summary>
    public void Wall(Stuff stuff, Vector3 origin, Vector3 along, Vector3 normal, float width, float height,
        ReadOnlySpan<Opening> openings, float reveal, Func<float, float, Vector3> shade)
    {
        List<float> us = [], vs = [];
        for (float u = 0; u < width - .2f; u += .5f) us.Add(u);
        for (float v = 0; v < height - .2f; v += .5f) vs.Add(v);
        us.Add(width);
        vs.Add(height);
        foreach (var o in openings)
        {
            us.AddRange([o.U0, o.U1]);
            vs.AddRange([o.V0, o.V1]);
        }
        us = Lines(us);
        vs = Lines(vs);
        Vertex At(float u, float v, Vector3 n, float depth = 0) =>
            new(origin + along * u + Vector3.UnitY * v - normal * depth, n, new(Vector3.Clamp(shade(u, v), Vector3.Zero, Vector3.One), 1), default);
        for (int i = 1; i < us.Count; i++)
        for (int j = 1; j < vs.Count; j++)
        {
            float cu = (us[i - 1] + us[i]) / 2, cv = (vs[j - 1] + vs[j]) / 2;
            bool hole = false;
            foreach (var o in openings) hole |= cu > o.U0 && cu < o.U1 && cv > o.V0 && cv < o.V1;
            if (!hole) Quad(stuff, At(us[i - 1], vs[j - 1], normal), At(us[i], vs[j - 1], normal), At(us[i], vs[j], normal), At(us[i - 1], vs[j], normal));
        }
        if (reveal <= 0) return;
        foreach (var o in openings)
        {
            void Side(float u0, float v0, float u1, float v1, Vector3 n) =>
                Quad(stuff, At(u0, v0, n), At(u1, v1, n), At(u1, v1, n, reveal), At(u0, v0, n, reveal));
            Side(o.U0, o.V0, o.U0, o.V1, along);
            Side(o.U1, o.V0, o.U1, o.V1, -along);
            Side(o.U0, o.V1, o.U1, o.V1, -Vector3.UnitY);
            if (o.V0 > 0) Side(o.U0, o.V0, o.U1, o.V0, Vector3.UnitY);
        }

        static List<float> Lines(List<float> raw)
        {
            raw.Sort();
            var kept = new List<float> { raw[0] };
            foreach (float x in raw)
                if (x - kept[^1] > .002f) kept.Add(x);
            return kept;
        }
    }

    /// <summary>Merge every heap into one batch per material and pass.</summary>
    public void Submit(List<Batch> batches)
    {
        foreach (var ((stuff, passes), heap) in _heaps)
            batches.Add(new(Finish(stuff, heap), [new(Matrix4x4.Identity, Vector4.One)])
                { Passes = stuff == Stuff.Glass ? RenderPass.Transparent : passes, Id = stuff.ToString().ToLowerInvariant() });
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
            Stuff.Iron or Stuff.Brass or Stuff.Linen => Finishes.Find(typeof(ProjectGame).Assembly, picture!),
            Stuff.Glass => new SurfaceMaps(Alpha: AlphaMode.Blend, DoubleSided: true),
            _ => picture == null ? null : Photo(picture)
        };
        var vertices = heap.Vertices.ToArray();
        foreach (ref var v in vertices.AsSpan()) v = v with { UV = v.UV / tile };
        return new(vertices, [.. heap.Indices]) { Material = material, Maps = maps, Uv1 = maps == null ? null : Array.ConvertAll(vertices, v => v.UV) };
    }

    private static readonly ModelScene Pictures = Scenes.Load("masonry");

    // The photographed surfaces of scenery.py. Brightness is relative, so they multiply the colors of the walls.
    private static SurfaceMaps Photo(string name)
    {
        var maps = (name == "ivy" ? Props.Leaves : Pictures.Primitives.Single(p => p.MaterialName == name).Mesh.Maps)!;
        static TextureMap? Fine(TextureMap? map) => map == null ? null : map with { Anisotropy = 8 };
        return maps with { BaseColor = Fine(maps.BaseColor), Normal = Fine(maps.Normal), MetallicRoughness = Fine(maps.MetallicRoughness), Occlusion = Fine(maps.Occlusion) };
    }

    /// <summary>Factors, picture and its width in meters.</summary>
    public static (PbrMaterial Material, string? Picture, float Tile) Look(Stuff stuff) => stuff switch
    {
        Stuff.Plaster => (new(Vector4.One, 0, .95f), "plaster", 3.1f),
        Stuff.Limestone => (new(Vector4.One, 0, .9f), "limestone", 1.3f),
        Stuff.Sett => (new(Vector4.One, 0, .8f), "granite", 1.4f),
        Stuff.Flagstone => (new(Vector4.One, 0, .66f), "flagstone", 1.5f),
        Stuff.Oak => (new(Vector4.One, 0, .8f), "timber", .8f),
        Stuff.Paint => (new(Vector4.One, 0, .6f), "grain", .5f),
        Stuff.Iron => (new(Vector4.One, .75f, .55f), "iron", .5f),
        Stuff.Brass => (new(Vector4.One, .95f, .28f), "iron", .35f),
        Stuff.Clay => (new(Vector4.One, 0, .85f), "flagstone", .9f),
        Stuff.Roof => (new(Vector4.One, 0, .95f), "roof", 3.4f),
        Stuff.Earth => (new(Vector4.One, 0, 1), "earth", 1.2f),
        Stuff.Ivy => (new(Vector4.One, 0, .95f), "ivy", 1),
        Stuff.Cypress => (new(Vector4.One, 0, .9f), "cypress", 1),
        Stuff.Linen => (new(Vector4.One, 0, .9f), "linen", .5f),
        Stuff.Pane => (new(Vector4.One, 0, .06f), null, 1),
        Stuff.Glass => (new(new(.05f, .06f, .055f, .16f), 0, .04f), null, 1),
        Stuff.Water => (new(Vector4.One, 0, .04f), null, 1),
        _ => (new(Vector4.One, 0, .97f), null, 1)
    };
}

/// <summary>A rectangular hole in a wall, in meters along it and up from its foot.</summary>
internal readonly record struct Opening(float U0, float V0, float U1, float V1);
