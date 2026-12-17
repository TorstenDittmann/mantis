using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Library
{
    private sealed class Group(PbrMaterial material, Mesh? source = null)
    {
        public Mesh Mesh { get; } = new((source ?? Geometry.Cube).Vertices, (source ?? Geometry.Cube).Indices)
            { Material = material };
        public List<Instance> Items { get; } = [];
    }

    private static readonly PbrMaterial Stone = new(Vector4.One, .02f, .87f, new(.006f, .008f, .018f));
    private static readonly PbrMaterial Bronze = new(Vector4.One, .58f, .37f, new(.076f, .031f, .004f));
    private readonly Group _stone = new(Stone), _round = new(Stone, Cylinder());
    private readonly Group _brass = new(Bronze), _gilt = new(Bronze, Cylinder());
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

    private static Mesh Cylinder()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        void Vertex(Vector3 p, Vector3 n) => vertices.Add(new(p * .5f, n, Vector4.One, default));
        for (int i = 0; i < 16; i++)
        {
            Vector3 Side(int k) => X * Cos(Tau * k / 16) + Z * Sin(Tau * k / 16);
            var a = Side(i);
            var b = Side(i + 1);
            uint n = (uint)vertices.Count;
            Vertex(a - Y, a); Vertex(a + Y, a); Vertex(b + Y, b); Vertex(b - Y, b);
            indices.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]);
            foreach (int side in Signs)
            {
                var top = side * Y;
                uint k = (uint)vertices.Count;
                Vertex(top, top); Vertex(top + a, top); Vertex(top + b, top);
                indices.AddRange([k, k + 1, k + 2]);
            }
        }
        return new(vertices.ToArray(), indices.ToArray());
    }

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
            Arc(_stone, crown, X * 5.45f, Y * 3.77f, 36, .39f, Ivory, PI, .52f);
            Arc(_brass, crown, X * 5.22f, Y * 3.56f, 36, .056f, Gold, PI, .47f);
            foreach (int side in Signs)
            {
                var foot = new Vector3(side * 5.19f, 0, z);
                Block(_round, foot + 4 * Y, new(.74f, 8, .74f), 0x796973);
                Block(_stone, foot + .42f * Y, new(1, .84f, 1), Night);
                foreach (float y in new[] { .83f, 3.45f, 3.82f, 4.12f, 7.42f, 7.73f })
                    Block(_gilt, foot + y * Y, new(.89f, .089f, .89f), Gold);
                foreach (int j in Signs)
                    Block(_round, foot - side * X * .29f + .26f * j * Z + 4 * Y, new(.2f, 8, .2f), Ivory);
                Block(_stone, foot + 7.92f * Y, new(1.17f, .36f, 1.13f), Ivory);
                if (i == 2) continue;
                var center = new Vector3(side * HalfWidth, 0, z + Bay / 2);
                Block(_stone, center + Y * 2.04f, new(.43f, 4.08f, Bay), Night);
                Block(_stone, center + Y * 8.27f, new(.46f, .36f, Bay), Ivory);
                Block(_stone, center + 3.86f * Y - X * side * .36f, new(1.18f, .25f, Bay), Ivory);
                Block(_brass, center + 3.72f * Y - X * side * .97f, new(.082f, .093f, Bay), Gold);
                for (int k = 0; k < 17; k++)
                {
                    var p = center + (k - 8) * .211f * Z - X * side * .88f;
                    Block(_round, p + 4.28f * Y, new(.088f, .6f, .088f), Ivory);
                }
                Block(_wood, center + 4.58f * Y - X * side * .88f, new(.2f, .088f, Bay), Oak);
                SideLight(center, side);
                Shelf(center - .27f * side * X, Z, -side * X, 3.8f);
            }
        }
    }
}
