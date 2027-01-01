using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The meshes that are made in code: crystals, mushrooms, boards, gloves.</summary>
internal static class Shapes
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Dictionary<string, (TextureMap A, TextureMap B)> Pictures = Files.Scene("surfaces").Primitives
        .ToDictionary(p => p.MaterialName, p => (p.Mesh.Maps!.BaseColor! with { Anisotropy = 8 }, p.Mesh.Maps!.MetallicRoughness! with { Anisotropy = 8 }));
    private static readonly MaterialState Opaque = new() { Blend = MaterialBlend.Opaque };

    public static ShaderMaterial CaveRock => field ??= Files.Surface("cave").CreateMaterial(new(Vector4.One, 0, 1), Opaque with { Cull = MaterialCull.Back })
        .With("rock", Pictures["rock"].A).With("rockdata", Pictures["rock"].B).With("ground", Pictures["floor"].A).With("grounddata", Pictures["floor"].B);
    public static ShaderMaterial Glow => field ??= Files.Surface("crystal").CreateMaterial(new(Vector4.One, 0, .1f), Opaque);
    public static ShaderMaterial Fungus => field ??= Files.Surface("cap").CreateMaterial(new(Vector4.One, 0, .6f), Opaque);
    public static ShaderMaterial Timber => field ??= Files.Surface("timber").CreateMaterial(new(Vector4.One, 0, 1), Opaque).With("grain", Pictures["timber"].A).With("graindata", Pictures["timber"].B);

    public static Mesh[] Model(string name) => [.. Files.Scene(name).Primitives.Select(p => p.Mesh)];

    /// <summary>Collects triangles.</summary>
    public sealed class Builder
    {
        private readonly List<Vertex> _vertices = [];
        private readonly List<uint> _indices = [];

        public void Flat(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector4 color)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared() < 1e-14f) return;
            n = Vector3.Normalize(n);
            uint k = (uint)_vertices.Count;
            _vertices.AddRange([new(a, n, color, ua), new(b, n, color, ub), new(c, n, color, uc)]);
            _indices.AddRange([k, k + 1, k + 2]);
        }

        public void Add(Mesh mesh, Matrix4x4 place, Func<Vertex, Vector4>? color = null)
        {
            uint k = (uint)_vertices.Count;
            foreach (var v in mesh.Vertices) _vertices.Add(new(Vector3.Transform(v.Position, place), Vector3.Normalize(Vector3.TransformNormal(v.Normal, place)), color?.Invoke(v) ?? v.Color, v.UV));
            foreach (uint i in mesh.Indices) _indices.Add(k + i);
        }

        /// <summary>A crystal with six sides. The tip leans, as grown ones do.</summary>
        public void Prism(Vector3 from, Vector3 along, float length, float radius, Random dice)
        {
            var up = Vector3.Normalize(along);
            var x = Vector3.Normalize(Vector3.Cross(up, Abs(up.Y) < .9f ? Vector3.UnitY : Vector3.UnitX));
            var z = Vector3.Cross(x, up);
            float turn = dice.NextSingle() * Tau, shoulder = .70f + .16f * dice.NextSingle();
            var tip = from + up * length + (x * (dice.NextSingle() - .5f) + z * (dice.NextSingle() - .5f)) * radius * .9f;
            var color = new Vector4(dice.NextSingle(), dice.NextSingle(), 0, 1);
            var low = new Vector3[6];
            var high = new Vector3[6];
            var edge = new float[6];
            for (int i = 0; i < 6; i++)
            {
                float a = turn + i * Tau / 6 + .22f * (dice.NextSingle() - .5f), r = radius * (.82f + .36f * dice.NextSingle());
                var side = x * Cos(a) + z * Sin(a);
                edge[i] = shoulder + .13f * (dice.NextSingle() - .5f);
                (low[i], high[i]) = (from + side * r * .82f, from + up * (length * edge[i]) + side * r);
            }
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                float u = i / 6f, w = (i + 1) / 6f;
                Flat(low[i], high[i], high[j], new(u, 0), new(u, edge[i]), new(w, edge[j]), color);
                Flat(low[i], high[j], low[j], new(u, 0), new(w, edge[j]), new(w, 0), color);
                Flat(high[i], tip, high[j], new(u, edge[i]), new(u, 1), new(w, edge[j]), color);
            }
        }

        public Mesh Build(ShaderMaterial shading) => new([.. _vertices], [.. _indices]) { Shading = shading };
        public Mesh Build(PbrMaterial material) => new([.. _vertices], [.. _indices]) { Material = material };
    }

    /// <summary>A cluster about one meter high that grows along +Y.</summary>
    public static Mesh Cluster(int seed)
    {
        var dice = new Random(seed);
        var b = new Builder();
        b.Prism(new(0, -.25f, 0), new(.10f * (dice.NextSingle() - .5f), 1, .10f * (dice.NextSingle() - .5f)), 1.25f, .17f, dice);
        int count = 9 + dice.Next(5);
        for (int i = 0; i < count; i++)
        {
            float a = i * 2.4f + dice.NextSingle() * .7f, away = .10f + .30f * i / count, lean = .25f + 1.0f * i / count + .2f * dice.NextSingle(), size = (.92f - .62f * i / count) * (.75f + .5f * dice.NextSingle());
            b.Prism(new(Cos(a) * away, -.2f, Sin(a) * away), new(Cos(a) * lean, 1, Sin(a) * lean), size + .2f, .045f + .10f * size * (.6f + .6f * dice.NextSingle()), dice);
        }
        return b.Build(Glow);
    }

    public static Mesh Shard(int seed)
    {
        var dice = new Random(seed);
        var b = new Builder();
        b.Prism(new(0, -1, 0), Vector3.UnitY, 2, .36f, dice);
        return b.Build(Glow);
    }

    /// <summary>A heart: many short crystals around one middle.</summary>
    public static Mesh Heart()
    {
        var dice = new Random(12);
        var b = new Builder();
        for (int i = 0; i < 22; i++)
        {
            float y = 1 - 2 * (i + .5f) / 22, r = Sqrt(1 - y * y), a = i * 2.39996f;
            var way = new Vector3(Cos(a) * r, y, Sin(a) * r);
            b.Prism(way * .04f, way, .24f + .16f * dice.NextSingle(), .055f + .035f * dice.NextSingle(), dice);
        }
        return b.Build(Glow);
    }

    public static Mesh Mushroom(int seed)
    {
        var dice = new Random(seed);
        var b = new Builder();
        float tall = .9f + .5f * dice.NextSingle(), dome = .22f + .22f * dice.NextSingle(), droop = .08f + .1f * dice.NextSingle();
        // The stem flares where it meets the ground and bows under the weight of
        // the cap. Its slope turns the normals as well as the silhouette.
        float bow = dice.NextSingle() * .27f - .135f;
        var stem = Solid.Turned([new(0, -.19f), new(.12f, -.19f), new(.125f, -.02f), new(.095f, .08f), new(.070f, tall * .28f),
            new(.056f, tall * .55f), new(.051f, tall * .78f), new(.064f, tall * .91f), new(.105f, tall)], 14, 60);
        foreach (ref var v in stem.Mesh.Vertices.AsSpan())
        {
            float t = v.Position.Y / tall;
            var n = v.Normal;
            v = v with
            {
                Position = v.Position + Vector3.UnitX * (bow * t * t),
                Normal = Vector3.Normalize(n - Vector3.UnitY * (2 * bow * t / tall * n.X))
            };
        }
        b.Add(stem.Mesh, Identity, v => new(0, 0, 0, 1));
        // From the middle of the gills around the rim to the top.
        var hat = Solid.Turned([new(.05f, tall - .02f), new(.24f, tall + .015f), new(.43f, tall - droop * .55f), new(.5f, tall - droop), new(.505f, tall - droop + .03f), new(.45f, tall + dome * .42f), new(.32f, tall + dome * .78f), new(.16f, tall + dome * .96f), new(0, tall + dome)], 26, 60);
        // A slightly scalloped lip, widest on the downhill side.
        foreach (ref var v in hat.Mesh.Vertices.AsSpan())
        {
            var p = v.Position;
            float r = Sqrt(p.X * p.X + p.Z * p.Z);
            if (r < .0001f) continue;
            float a = Atan2(p.Z, p.X), wave = .075f * Sin(3 * a + seed) + .026f * Cos(7 * a);
            float slope = .225f * Cos(3 * a + seed) - .182f * Sin(7 * a);
            var gradient = new Vector3(2 * p.X * wave - p.Z * slope, 0, 2 * p.Z * wave + p.X * slope);
            v = v with { Position = p + Vector3.UnitY * (wave * r * r), Normal = Vector3.Normalize(v.Normal - gradient * v.Normal.Y) };
        }
        var tilt = CreateTranslation(0, -tall, 0) * CreateRotationZ(-Atan(2 * bow / tall)) * CreateTranslation(bow, tall, 0);
        b.Add(hat.Mesh, tilt, v => new(1, Min(1, new Vector2(v.Position.X, v.Position.Z).Length() * 2), 0, 1));
        return b.Build(Fungus);
    }

    /// <summary>A piece of timber along X, with worn edges and coordinates in meters.</summary>
    public static void Board(Builder b, Vector3 at, Vector3 half, Quaternion turn, float tone = 1, int seed = 0)
    {
        // The grain runs along the longest side.
        int axis = half.X >= half.Y && half.X >= half.Z ? 0 : half.Y >= half.Z ? 1 : 2;
        var q = axis switch { 0 => Quaternion.Identity, 1 => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, PI / 2), _ => Quaternion.CreateFromAxisAngle(Vector3.UnitY, PI / 2) };
        var size = axis switch { 0 => half, 1 => new(half.Y, half.X, half.Z), _ => new(half.Z, half.Y, half.X) };
        float r = MathF.Min(.02f, MathF.Min(size.Y, size.Z) * .35f);
        var place = CreateFromQuaternion(q) * CreateFromQuaternion(turn) * CreateTranslation(at);
        float shift = seed * .377f;
        for (int side = 0; side < 4; side++)
        {
            // Four broad faces and four narrow ones between them.
            Vector2 P(float y, float z) => side switch { 0 => new(y, z), 1 => new(-z, y), 2 => new(-y, -z), _ => new(z, -y) };
            var (h, w) = side % 2 == 0 ? (size.Y, size.Z) : (size.Z, size.Y);
            Quad(P(h, -w + r), P(h, w - r), w - r);
            var (h2, w2) = (w, h);
            Vector2 next = side switch { 0 => new(h2, 0), _ => default };
            _ = next; _ = w2;
            Quad(P(h, w - r), P(h - r, w), r);
            void Quad(Vector2 p, Vector2 o, float wide)
            {
                Vector3 V(float x, Vector2 c) => Vector3.Transform(new(x, c.X, c.Y), place);
                var (a, c, d, e) = (V(-size.X, p), V(size.X, p), V(size.X, o), V(-size.X, o));
                float v0 = shift + side * .31f, v1 = v0 + 2 * wide;
                var color = new Vector4(new Vector3(tone), 1);
                Two(a, c, d, e, new(shift, v0), new(shift + 2 * size.X, v0), new(shift + 2 * size.X, v1), new(shift, v1), color);
            }
        }
        foreach (int end in (int[])[-1, 1])
        {
            Vector3 V(float y, float z) => Vector3.Transform(new(end * size.X, y, z), place);
            float y = size.Y - r * .5f, z = size.Z - r * .5f;
            var color = new Vector4(new Vector3(tone * .7f), 1);
            Two(V(-y, -z), V(y, -z), V(y, z), V(-y, z), new(shift, 0), new(shift + .06f, 0), new(shift + .06f, 2 * z), new(shift, 2 * z), color);
        }
        void Two(Vector3 a, Vector3 c, Vector3 d, Vector3 e, Vector2 ua, Vector2 uc, Vector2 ud, Vector2 ue, Vector4 color)
        {
            // Outward from the middle of the board.
            if (Vector3.Dot(Vector3.Cross(c - a, d - a), (a + d) / 2 - at) > 0) { b.Flat(a, c, d, ua, uc, ud, color); b.Flat(a, d, e, ua, ud, ue, color); }
            else { b.Flat(a, d, c, ua, ud, uc, color); b.Flat(a, e, d, ua, ue, ud, color); }
        }
    }

    /// <summary>The glove of the other hand.</summary>
    public static Mesh Glove(Mesh like)
    {
        var vertices = like.Vertices.Select(v => v with { Position = v.Position * new Vector3(-1, 1, 1), Normal = v.Normal * new Vector3(-1, 1, 1) }).ToArray();
        var indices = like.Indices.ToArray();
        for (int i = 0; i < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        return new(vertices, indices) { Material = like.Material };
    }


    public static Mesh Chip(int seed) => Solid.Sculpted(Sculpture.Box(new(1, .72f, .88f), .12f).Rough(.24f, .8f, 2, (uint)seed), 7, null, 1).With(new PbrMaterial(new(.27f, .25f, .23f, 1), 0, .95f));

    public static Mesh Stick()
    {
        var b = new Builder();
        // The rim of a cylinder belongs to both the paper tube and its end.
        // Use the cap normals to distinguish them.
        var tube = Solid.Cylinder(.021f, .24f, 16).Mesh;
        for (int i = 0; i < 3; i++)
        {
            float a = i * Tau / 3;
            b.Add(tube, CreateTranslation(.0235f * Cos(a), 0, .0235f * Sin(a)),
                v => Abs(v.Normal.Y) > .9f ? new(.35f, .27f, .17f, 1) : new(.38f, .023f, .012f, 1));
        }
        var tape = Solid.Turned([new(.045f, -.010f), new(.047f, -.008f), new(.047f, .008f), new(.045f, .010f)], 24);
        foreach (float y in (float[])[-.05f, .06f])
            b.Add(tape.Mesh, CreateTranslation(0, y, 0), _ => new(.038f, .032f, .026f, 1));
        b.Add(Solid.Tube(Curve.Through([new(0, .11f, 0), new(.01f, .15f, 0), new(.035f, .175f, .01f)]), .004f, sides: 6).Mesh, Identity, _ => new(.5f, .45f, .35f, 1));
        return b.Build(new PbrMaterial(Vector4.One, 0, .7f));
    }
}
