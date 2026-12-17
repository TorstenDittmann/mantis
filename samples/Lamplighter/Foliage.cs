using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

internal sealed partial class Square
{
    private void PlantVines()
    {
        List<Vertex> leaves = [];
        List<uint> indices = [];
        void Leaf(Vector3 p, Vector3 direction, float width, float lift, int color)
        {
            var across = Vector3.Normalize(Vector3.Cross(direction, Y)) * width;
            var end = p + direction;
            var mid = (p + end) * .5f + lift * Y;
            var shade = Ink(color, .34f);
            var lit = Ink(color, 1.36f);
            foreach (int s in Signs)
            {
                var n = Vector3.Normalize(Vector3.Cross(across, direction) + .27f * s * across);
                uint k = (uint)leaves.Count;
                leaves.Add(new(p, n, shade, default));
                leaves.Add(new(mid + s * across - width * .31f * Y, n, Ink(color), default));
                leaves.Add(new(end, n, lit, default));
                leaves.Add(new(mid, n, lit, default));
                indices.AddRange([k, k + 1, k + 3, k + 1, k + 2, k + 3]);
            }
        }

        int[] colors = [0x95a74f, 0x32745f, 0x446a37, 0x608447];
        foreach (var pos in new[] { new Vector3(1, 0, -2.61f), new(4.13f, 0, -2.31f), new(-2.35f, 0, -2.54f),
            new(-3.35f, 0, 1.11f), new(3.39f, 0, 1.27f), new(-4.21f, 0, -.75f) })
        {
            float size = Range(.59f, .83f);
            Box(_pot, pos + .5f * size * Y, size * new Vector3(1, 1.06f, 1), 0xbd6342);
            Arc(_metal, pos + .92f * size * Y, X * .5f * size, Z * .5f * size, .025f, Brass, 14);
            bool pink = pos.X < 0;
            var root = pos + size * Y;
            for (int j = 0; j < 76; j++)
            {
                var radial = Radial(j * 2.4f);
                float length = Range(.18f, .56f);
                Leaf(root + radial * .061f, radial * length + Y * (.85f - 1.56f * length),
                    Range(.051f, .12f), .18f, colors[j % 4]);
                if (j % 4 != 0) continue;
                var flower = root + Y * Range(.28f, .71f) + radial * Range(.11f, .49f);
                Bar(_timber, root, flower, .011f, 0x506e29);
                for (int k = 0; k < 7; k++)
                {
                    int tint = pink ? k < 4 ? 0xe62758 : 0xff7792 : k < 4 ? 0x7750b9 : 0xe9bfff;
                    Leaf(flower, Radial(k * 2.4f) * (.106f - .009f * k) + Y * (.046f + .011f * k), .048f, .008f, tint);
                }
                Box(_stud, flower + .056f * Y, new(.047f), Brass);
            }
        }
        for (int i = 0; i < 28; i++)
        {
            var p = new Vector3(Range(.53f, 4.78f), 4.29f, -3);
            int count = _random.Next(4, 15);
            for (int j = 0; j < count; j++)
            {
                var q = p - .091f * Y + .034f * Radial(j + i);
                Bar(_timber, p, q, .014f, 0x31412a);
                Leaf(q, .146f * Signs[j % 2] * X + .084f * Z - .145f * Y, .083f, .02f, colors[j % 4]);
                p = q;
            }
        }
        var mesh = new Mesh(leaves.ToArray(), indices.ToArray()) { Material = new(Vector4.One, 0, .82f) };
        _scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
    }
}
