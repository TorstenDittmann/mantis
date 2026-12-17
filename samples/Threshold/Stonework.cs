using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Garden
{
    private const int Honey = 0xe3bf92, Ivory = 0xffe3be, Stone = 0xd5b595, Red = 0xb95a35,
        Azure = 0x286b80, Copper = 0xcc8c42, Wood = 0x703d24, Iron = 0x27323c;
    private static readonly int[] Signs = [-1, 1];
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Instance[] Unit = [new(Identity, Vector4.One)];
    private class Part(Mesh mesh, RenderPass pass)
    {
        public Mesh Mesh { get; } = mesh;
        public RenderPass Passes { get; } = pass;
        public List<Instance> Items { get; } = [];
    }

    private readonly List<Part> _parts = [];
    private Part _ashlar = null!, _slab = null!, _trim = null!, _brass = null!, _pot = null!, _contact = null!;
    private PbrMaterial _limestone;

    private Part Register(Mesh source, PbrMaterial material, RenderPass pass = RenderPass.Color)
    {
        var part = new Part(new(source.Vertices, source.Indices) { Material = material }, pass);
        _parts.Add(part);
        return part;
    }

    private void Surfaces()
    {
        var maps = PbrAtlas.Pack(Daylight.Stone(true), Daylight.Stone(false));
        _scene.Texture = maps.Texture;
        var block = new Mesh(Geometry.Cube.Vertices.Select(v => v with
        {
            UV = new(.5f + (v.Normal.X == 0 ? v.Position.X : v.Position.Z),
                .5f + (v.Normal.Y == 0 ? -v.Position.Y : v.Position.Z))
        }).ToArray(), Geometry.Cube.Indices);
        _limestone = new(Vector4.One, 0, .74f, Region: maps.Regions[1]);
        _ashlar = Register(block, _limestone, RenderPass.Both);
        _slab = Register(block, new(Vector4.One, 0, .51f, Region: maps.Regions[0]));
        _trim = Register(block, _limestone);
        _brass = Register(block, new(Vector4.One, .75f, .316f));
        _contact = Register(Contact(), new(new(0, 0, 0, 1), 0, 1), RenderPass.Transparent);
        _pot = Register(Lathe(16, (.27f, 0), (.29f, .076f), (.263f, .13f), (.441f, .49f),
            (.457f, .62f), (.407f, .75f), (.38f, .78f), (.38f, .88f), (.467f, .903f), (.466f, .987f),
            (.38f, 1), (.36f, .85f), (0, .85f)), _limestone, RenderPass.Both);
    }

    private static Vector4 Pigment(int color, float shade = 1)
    {
        var c = new Vector3(color >> 16, color >> 8 & 255, color & 255) / 255;
        return new(c * c * shade, 1);
    }

    private static Vector3 Around(float a) => X * Sin(a) + Z * Cos(a);
    private static void Place(Part part, Vector3 p, Vector3 size, int color, float angle = 0, float shade = 1) =>
        part.Items.Add(new(CreateScale(size) * CreateRotationY(angle) * CreateTranslation(p), Pigment(color, shade)));

    private static void Bar(Part part, Vector3 a, Vector3 b, float width, int color, float depth = 0)
    {
        var y = b - a;
        var x = Vector3.Normalize(Vector3.Cross(y, Abs(y.Z) < .91f * y.Length() ? Z : X));
        var z = Vector3.Normalize(Vector3.Cross(x, y)) * (depth == 0 ? width : depth);
        var p = .5f * (a + b);
        x *= width;
        part.Items.Add(new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0,
            p.X, p.Y, p.Z, 1), Pigment(color)));
    }

    private static void Arc(Part part, Vector3 p, Vector3 u, Vector3 v, float width, int color,
        int steps = 24, float end = Tau, float depth = 0)
    {
        var a = p + u;
        for (int i = 1; i <= steps; i++)
        {
            float t = end * i / steps;
            var b = p + u * Cos(t) + v * Sin(t);
            Bar(part, a, b, width, color, depth);
            a = b;
        }
    }

    private static Mesh Lathe(int sides, params (float R, float H)[] profile)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 1; i < profile.Length; i++)
        {
            var a = profile[i - 1];
            var b = profile[i];
            for (int j = 0; j <= sides; j++)
            {
                var dir = Around(j * Tau / sides);
                var normal = Vector3.Normalize(dir * (b.H - a.H) + Y * (a.R - b.R));
                uint k = (uint)vertices.Count;
                vertices.Add(new(dir * a.R + a.H * Y, normal, Vector4.One, new(j % 2, 1)));
                vertices.Add(new(dir * b.R + b.H * Y, normal, Vector4.One, new(j % 2, 0)));
                if (j == 0) continue;
                if (a.R > 0) indices.AddRange([k - 2, k, k + 1]);
                if (b.R > 0) indices.AddRange([k - 2, k + 1, k - 1]);
            }
        }
        return new(vertices.ToArray(), indices.ToArray());
    }

    // Bake contact darkening into the ledge of each pot and the fountain base.
    private static Mesh Contact()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (uint j = 0; j <= 40; j++)
        {
            var dir = Around(j * Tau / 40);
            foreach (var (radius, alpha) in new[] { (.82f, .94f), (.99f, .84f), (1.08f, .281f), (1.24f, 0f) })
            {
                uint k = (uint)vertices.Count;
                vertices.Add(new(dir * radius, Y, new(1, 1, 1, alpha), default));
                if (j > 0 && k % 4 > 0) indices.AddRange([k - 5, k - 4, k, k - 5, k, k - 1]);
            }
        }
        return new(vertices.ToArray(), indices.ToArray());
    }

    private void Paving()
    {
        Place(_trim, new(0, -.061f, -3), new(26, .094f, 25), 0x695044);
        int[] colors = [0xcaa791, 0xb79382, 0xe1c3a1, 0xcda485, 0xdcb38e, 0xb8a397];
        for (int j = -24; j <= 12; j++)
        for (int i = -9; i <= 9; i++)
        {
            float z = .356f * j, x = .51f * (i + .5f * (j & 1));
            var p = new Vector3(x, -.034f + Range(-.003f, .003f), z);
            float ao = Math.Clamp((Vector3.Distance(p, Well) - 1.13f) * 2.6f, .36f, 1);
            if (Abs(x) > .6f) ao *= Math.Clamp(.44f + 1.05f * Abs(z), .33f, 1);
            Place(_slab, p, new(.504f, .071f, .35f), colors[_rng.Next(colors.Length)], Range(-.011f, .011f), ao);
        }
        foreach (int s in Signs)
        {
            Place(_ashlar, new(s * 1.1f, .052f, -2.32f), new(.15f, .13f, 3.5f), Stone);
            for (int j = 0; j < 30; j++)
                Place(_trim, new(s * .942f, -.018f, -.588f - .116f * j), new(.11f, .061f, .114f),
                    j % 2 == 0 ? Azure : Ivory);
        }
    }

    private void Facade()
    {
        var cap = Register(Lathe(8, (.151f, .151f), (.154f, .168f), (.067f, .222f), (.032f, .233f),
            (.033f, .25f), (.014f, .279f), (0, .284f)), new(Vector4.One, .68f, .315f));
        foreach (int s in Signs)
        {
            Place(_ashlar, new(s * 3.75f, 1.84f, -.125f), new(4, 3.68f, .326f), 0xd59865);
            Place(_ashlar, new(s * 1.8f, 1.84f, .062f), new(.25f, 3.68f, .21f), Honey);
            for (int j = 0; j < 9; j++)
                Place(_trim, new(s * 1.8f, .207f + .406f * j, .17f), new(.268f, .395f, .03f), Ivory);
            Place(_trim, new(s * 3.75f, .125f, .08f), new(4, .25f, .13f), Stone);
            Place(_trim, new(s * 3.75f, 3.61f, .08f), new(4, .142f, .22f), Ivory);
            Window(new(s * 2.691f, 1.021f, .055f), 1.08f);
            // A scrolled iron wall bracket, with a brass and glass coach lamp.
            var lamp = new Vector3(s * 1.34f, 2.027f, .393f);
            Place(_brass, lamp + .234f * Y - .177f * Z, new(.031f, .038f, .392f), Iron);
            Arc(_brass, lamp + .234f * Y - .34f * Z, .25f * Z, -.27f * Y, .019f, Iron, 13, PI / 2);
            Place(_ashlar, lamp, new(.165f, .247f, .165f), 0xffcd84);
            Place(cap, lamp, Vector3.One, Iron, PI / 8);
            Place(_brass, lamp + .097f * Y - .332f * Z, new(.098f, .394f, .047f), Iron);
            foreach (int t in Signs)
                Bar(_brass, lamp + new Vector3(.077f * t, .117f, .088f),
                    lamp + new Vector3(-.077f * t, -.117f, .088f), .008f, Copper);
            for (int i = 0; i < 4; i++)
                Place(_brass, lamp + Around((i + .5f) * PI / 2) * .119f, new(.021f, .261f, .021f), Iron);
            foreach (int t in Signs)
                Place(_brass, lamp + .146f * Y * t, new(.227f, .047f, .227f), Copper);
            Place(_brass, lamp - .192f * Y, new(.067f), Iron, PI / 4);
            Place(_brass, lamp - .238f * Y, new(.041f), Copper, PI / 4);
        }
        Place(_ashlar, new(0, 3.773f, -.16f), new(11.5f, .2f, .59f), Wood);
        var tile = Register(Lathe(10, (.114f, -.52f), (.097f, .52f)), _limestone);
        for (int i = -26; i <= 26; i++)
            tile.Items.Add(new(CreateRotationX(1.99f) * CreateTranslation(.21f * i, 3.905f, -.156f),
                Pigment(i % 3 == 0 ? 0xd27843 : Red)));
    }

    private void Window(Vector3 p, float w)
    {
        Place(_trim, p + .744f * Y, new(w, 1.473f, .059f), 0x22232c);
        Place(_ashlar, p, new(w + .24f, .121f, .427f), Ivory);
        Place(_ashlar, p + 1.527f * Y, new(w + .288f, .164f, .325f), Honey);
        for (int j = 0; j <= 6; j++)
            Place(_brass, p + .099f * Z + (.173f + j * .197f) * Y, new(w, .015f, .016f), Iron);
        foreach (int s in Signs)
        {
            Place(_trim, p + s * w * .377f * X + .75f * Y + .091f * Z, new(.25f * w, 1.435f, .093f), Azure);
            for (int j = 0; j < 16; j++)
                Place(_trim, p + s * w * .377f * X + (.123f + .083f * j) * Y + .157f * Z,
                    new(.215f * w, .055f, .05f), 0x4f9291);
            Place(_brass, p + s * .11f * X + .75f * Y + .088f * Z, new(.019f, 1.4f, .016f), Iron);
        }
    }
}
