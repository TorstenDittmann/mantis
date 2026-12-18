using System.Numerics;
using Mantis.Rendering;
using Mantis.Game;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Square
{
    private const int Brass = 0xffba61, Iron = 0x25394a, Slate = 0x72849e, Chalk = 0xc8c0b5, Oak = 0x874630;
    private static readonly int[] Signs = [-1, 1];
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Mesh Brick = BoxMesh();
    private readonly List<Group> _groups = [];
    private Group _slab = null!, _paver = null!, _timber = null!, _wall = null!, _metal = null!, _iron = null!;
    private Group _window = null!, _pot = null!, _casement = null!, _keystone = null!;
    private Vector4 _bloom, _chimney;

    // Resolve assemblies at scene construction and batch repeated fittings by finish.
    // A build that ran `mantis finishes` adds a seeded 4K detail finish per model; see Art/finishes.json.
    private static readonly Dictionary<string, (string Finish, float Tile)> Dressing = new()
    {
        ["anemone"] = ("leaf", .15f), ["jardiniere"] = ("glaze", .5f), ["casement"] = ("grain", .6f),
        ["vesper"] = ("brass", .4f), ["basin"] = ("stone", .9f), ["gallery"] = ("cast", .6f),
        ["spring"] = ("stone", .6f), ["bridge"] = ("stone", 1.2f), ["bench"] = ("grain", .6f), ["portal"] = ("grain", .9f)
    };

    private static Mesh Model(string name, float metal, float roughness)
    {
        var assembly = typeof(ProjectGame).Assembly;
        var mesh = Assets.Load(assembly).Mesh(name);
        var plain = new Mesh(mesh.Vertices, mesh.Indices) { Material = new(Vector4.One, metal, roughness) };
        return Dressing.TryGetValue(name, out var d) ? Finishes.Apply(plain, Finishes.Find(assembly, d.Finish), d.Tile) : plain;
    }

    private Group Fitting(string name, float metal, float roughness, RenderPass passes = RenderPass.Color)
    {
        var group = new Group(Model(name, metal, roughness), passes);
        _groups.Add(group);
        return group;
    }

    private sealed class Group(Mesh mesh, RenderPass passes)
    {
        public Mesh Mesh { get; } = mesh;
        public List<Instance> Items { get; } = [];
        public RenderPass Passes { get; } = passes;
    }

    private static Group Surface(Mesh source, PbrMaterial material, RenderPass passes = RenderPass.Color) =>
        new(new(source.Vertices, source.Indices) { Material = material }, passes);

    private void CreateSurfaces(PbrAtlas atlas)
    {
        Group Register(Mesh mesh, PbrMaterial material, RenderPass pass = RenderPass.Color)
        {
            var group = Surface(mesh, material, pass);
            _groups.Add(group);
            return group;
        }

        PbrMaterial Mineral(int index) => new(Vector4.One, 0, 1, Region: atlas.Regions[index]);
        _slab = Register(Brick, Mineral(0));
        _paver = Register(Brick, Mineral(1));
        _timber = Register(Brick, Mineral(2));
        _wall = Register(Brick, Mineral(3));
        _metal = Register(Brick, new(Vector4.One, .67f, 1, new(.009f, .004f, .001f), Region: atlas.Regions[4]));
        _iron = Register(Brick, new(Vector4.One, .56f, .48f));
        _window = Register(Brick, new(new(0, 0, 0, 1), 0, 1, new(.868f, .329f, .063f), Region: atlas.Regions[6]));
        _pot = Fitting("jardiniere", .12f, .39f, RenderPass.Both);
        _casement = Fitting("casement", .23f, .45f);
        _keystone = Register(Brick, Mineral(0), RenderPass.Both);
        _bloom = atlas.Regions[5];
        _chimney = atlas.Regions[7];
    }

    private static Vector4 Ink(int color, float strength = 1)
    {
        var c = new Vector3(color >> 16, color >> 8 & 255, color & 255) / 255;
        return new(c * c * strength, 1);
    }

    private static Mesh BoxMesh()
    {
        var face = Geometry.Cube.Vertices.Select(v =>
        {
            float u = v.Normal.X == 0 ? v.Position.X : v.Position.Z;
            float t = v.Normal.Y == 0 ? -v.Position.Y : v.Position.Z;
            return v with { UV = new(.5f + u, .5f + t) };
        });
        return new(face.ToArray(), Geometry.Cube.Indices);
    }

    private static void Box(Group group, Vector3 p, Vector3 size, int color, float yaw = 0, float strength = 1) =>
        group.Items.Add(new(CreateScale(size) * CreateRotationY(yaw) * CreateTranslation(p), Ink(color, strength)));

    private static void Bar(Group group, Vector3 a, Vector3 b, float width, int color, float depth = 0)
    {
        var y = b - a;
        var x = Vector3.Normalize(Vector3.Cross(y, Abs(y.Z) < .89f * y.Length() ? Z : X));
        var z = Vector3.Normalize(Vector3.Cross(x, y)) * (depth == 0 ? width : depth);
        var p = (a + b) * .5f;
        x *= width;
        group.Items.Add(new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1), Ink(color)));
    }

    private static void Arc(Group group, Vector3 origin, Vector3 u, Vector3 v, float width, int color,
        int count = 24, float start = 0, float end = Tau, float depth = 0)
    {
        Vector3 Point(float angle) => origin + u * Cos(angle) + v * Sin(angle);
        var previous = Point(start);
        for (int j = 1; j <= count; j++)
        {
            var next = Point(float.Lerp(start, end, j / (float)count));
            Bar(group, previous, next, width, color, depth);
            previous = next;
        }
    }

    private static Vector3 Radial(float angle) => X * Sin(angle) + Z * Cos(angle);

    // Revolve a profile from bottom to top, preserving a hard edge at each rim.
    private static Mesh Turn(int sides, params (float R, float H)[] profile)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int j = 1; j < profile.Length; j++)
        {
            var a = profile[j - 1];
            var b = profile[j];
            for (int i = 0; i <= sides; i++)
            {
                float u = i / (float)sides;
                var dir = Radial(u * Tau);
                var n = Vector3.Normalize(dir * (b.H - a.H) + Y * (a.R - b.R));
                uint k = (uint)vertices.Count;
                float span = Math.Clamp(Abs(b.H - a.H) * sides / (Tau * Max(.1f, Max(a.R, b.R))), .17f, 1);
                vertices.Add(new(dir * a.R + a.H * Y, n, Vector4.One, new(i % 2, .5f + .5f * span)));
                vertices.Add(new(dir * b.R + b.H * Y, n, Vector4.One, new(i % 2, .5f - .5f * span)));
                if (i == 0) continue;
                // End caps and pointed studs need just one triangle per sector.
                if (a.R != 0) indices.AddRange([k - 2, k, k + 1]);
                if (b.R != 0) indices.AddRange([k - 2, k + 1, k - 1]);
            }
        }
        return new(vertices.ToArray(), indices.ToArray());
    }

    private void Paving()
    {
        Box(_wall, new(0, -.093f, -1), new(15, .091f, 19), 0x232635);
        int[] stone = [0x70839d, 0x807c96, 0xb7b5aa, 0x8994ae, 0x87818a, 0x667793];
        for (int row = -23; row <= 19; row++)
        {
            float x = -6.48f + Range(-.31f, .23f);
            while (x < 6.5f)
            {
                float w = Range(.341f, .506f);
                float z = row * .288f;
                var p = new Vector3(x + w * .5f, Range(-.047f, -.041f), z);
                float ao = .44f + .56f * Math.Clamp((Vector3.Distance(p, Well) - 1) * 3, 0, 1);
                Box(_random.Next(2) == 0 ? _slab : _paver, p, new(w - .012f, .088f, .275f),
                    stone[_random.Next(stone.Length)], Range(-.016f, .016f), ao);
                x += w;
            }
        }
    }
}
