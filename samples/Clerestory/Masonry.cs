using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Library
{
    private sealed class Group(PbrMaterial material, Mesh? source = null, string? finish = null, float tile = .5f)
    {
        // A build that ran `mantis finishes` adds a seeded 4K detail finish to the carved and cast models.
        public Mesh Mesh { get; } = Finishes.Apply(
            new((source ?? Geometry.Cube).Vertices, (source ?? Geometry.Cube).Indices) { Material = material },
            finish == null ? null : Finishes.Find(typeof(ProjectGame).Assembly, finish), tile);
        public List<Instance> Items { get; } = [];

        // Like Ink, convert the flat mesh's display colors to linear pigment.
        // The model is shared by every placement across every frame.
        public Group(Mesh source, float metal, float roughness, string? finish = null, float tile = .5f) :
            this(new PbrMaterial(Vector4.One, metal, roughness),
                new Mesh(source.Vertices.Select(v => v with { Color = v.Color * v.Color }).ToArray(), source.Indices), finish, tile)
        {
        }
    }

    private static readonly PbrMaterial Stone = new(Vector4.One, .02f, .87f, new(.006f, .008f, .018f));
    private static readonly PbrMaterial Bronze = new(Vector4.One, .58f, .37f, new(.076f, .031f, .004f));
    private readonly Group _stone = new(Stone), _brass = new(Bronze);
    private readonly Group _lantern, _pier, _balcony, _vault, _lancet, _tracery, _pilaster, _desk, _binding, _stand, _dais, _lectern;
    private readonly Group _iron = new(new(Vector4.One, .4f, .57f));
    private readonly Group _wood = new(new(Vector4.One, .045f, .65f, new(.006f, .002f, .001f)));
    private const int Lead = 0x101221, Gold = 0xf8b561, Oak = 0x703728, Night = 0x253450, Ivory = 0xbaa787;

    private static Vector4 Ink(int rgb, float strength = 1)
    {
        var c = new Vector3(rgb >> 16, (rgb >> 8) & 255, rgb & 255) / 255;
        return new(c * c * strength, 1);
    }

    private static void Block(Group set, Vector3 center, Vector3 size, int rgb, float strength = 1, float turn = 0) =>
        set.Items.Add(new(CreateScale(size) * CreateRotationY(turn) * CreateTranslation(center), Ink(rgb, strength)));

    private static void Beam(Group set, Vector3 a, Vector3 b, float width, int rgb, float depth = 0)
    {
        var v = b - a;
        var x = Vector3.Normalize(Vector3.Cross(v, Abs(v.Z) < .92f * v.Length() ? Z : X));
        var z = Vector3.Normalize(Vector3.Cross(x, v)) * (depth == 0 ? width : depth);
        var t = (a + b) * .5f;
        x *= width;
        set.Items.Add(new(new(x.X, x.Y, x.Z, 0, v.X, v.Y, v.Z, 0, z.X, z.Y, z.Z, 0, t.X, t.Y, t.Z, 1), Ink(rgb)));
    }

    private static void Arc(Group set, Vector3 center, Vector3 x, Vector3 y, int count, float width, int rgb,
        float sweep = Tau, float depth = 0)
    {
        var prev = center + x;
        for (int i = 1; i <= count; i++)
        {
            float a = sweep * i / count;
            var p = center + x * Cos(a) + y * Sin(a);
            Beam(set, prev, p, width, rgb, depth);
            prev = p;
        }
    }

    private static void Place(Group group, Vector3 p, float angle = 0, float scale = 1, float light = 1) =>
        Block(group, p, new(scale), 0xffffff, light, angle);

    private void Nave()
    {
        Block(_stone, new(0, 6, Back - .31f), new(12, 12, .46f), 0x59536a);
        Block(_stone, new(0, 6, -Back + .34f), new(12, 12, .46f), Night);
        for (int i = 0; i < 24; i++)
        {
            Vector3 Roof(int k) => Y * 7.88f + X * (5.68f * Cos(k * PI / 24)) + Y * (3.99f * Sin(k * PI / 24));
            Beam(_stone, Roof(i), Roof(i + 1), .18f, i % 3 == 0 ? 0x34465e : Night, 19.5f);
            if (i % 3 == 0) Beam(_brass, Roof(i) + Back * Z - Y * .12f, Roof(i) - Back * Z - Y * .12f, .044f, Gold);
        }
        for (int i = -2; i <= 2; i++)
        {
            float z = i * Bay;
            var crown = new Vector3(0, 7.88f, z);
            Place(_vault, crown, light: 1.93f);
            foreach (int side in Signs)
            {
                var foot = new Vector3(side * 5.19f, 0, z);
                Place(_pier, foot, light: 1.56f);
                if (i == 2) continue;
                var center = new Vector3(side * HalfWidth, 0, z + Bay / 2);
                Block(_stone, center + Y * 2.04f, new(.43f, 4.08f, Bay), Night);
                Block(_stone, center + Y * 8.27f, new(.46f, .36f, Bay), Ivory);
                Place(_balcony, center - side * X * .88f, -side * PI / 2, light: 1.88f);
                SideLight(center, side);
                Shelf(center - .27f * side * X, Z, -side * X, 3.8f);
            }
        }
    }
}
