using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Square
{
    private void PlantVines()
    {
        List<Vertex> leaves = [];
        List<uint> indices = [];
        void Leaf(Vector3 p, Vector3 direction, float width, float lift, int color)
        {
            // Lift the central vein and let the thinner blade curl toward
            // the tip. Share each root and tip so the end faces are triangles.
            var across = Vector3.Normalize(Vector3.Cross(direction, Y));
            float curl = .33f * Sin(p.X * 17 + p.Z * 31);
            const int steps = 6;
            uint first = (uint)leaves.Count;
            for (int j = 0; j <= steps; j++)
            {
                float t = j / (float)steps;
                float arc = 4 * t * (1 - t);
                var mid = p + t * direction + arc * (lift * Y + width * curl * across);
                var tangent = direction + 4 * (1 - 2 * t) * lift * Y;
                var n = Vector3.Normalize(Vector3.Cross(across, tangent));
                float sun = .45f + .68f * t;
                leaves.Add(new(mid, n, Ink(color, sun * 1.24f), default));
                if (j == 0 || j == steps) continue;
                float span = width * arc * (1.15f - .36f * t);
                foreach (int side in Signs)
                {
                    var edge = mid + span * (side * across - (.21f + .22f * t) * n);
                    var edgeNormal = Vector3.Normalize(n + (.34f * side + curl * t) * across);
                    leaves.Add(new(edge, edgeNormal, Ink(color, sun), default));
                }
            }
            foreach (int s in Signs)
            {
                void Face(uint a, uint b, uint c)
                {
                    indices.Add(a);
                    indices.Add(s > 0 ? b : c);
                    indices.Add(s > 0 ? c : b);
                }
                uint edge = s == Signs[0] ? 1u : 2u;
                uint center = first + 1;
                Face(first, center + edge, center);
                for (int j = 1; j < steps - 1; j++, center += 3)
                {
                    Face(center, center + edge, center + 3);
                    Face(center + edge, center + edge + 3, center + 3);
                }
                Face(center, center + edge, center + 3);
            }
        }

        var flowers = Fitting("anemone", 0, .77f);
        int[] colors = [0x95a74f, 0x32745f, 0x446a37, 0x608447];
        foreach (var pos in new[] { new Vector3(1, 0, -2.61f), new(4.13f, 0, -2.31f), new(-2.35f, 0, -2.54f),
            new(-3.35f, 0, 1.11f), new(3.39f, 0, 1.27f), new(-4.21f, 0, -.75f) })
        {
            float size = Range(.59f, .83f);
            Box(_pot, pos, new(size), 0xffffff);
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
                int tint = pink ? j % 3 == 0 ? 0xffafb2 : 0xf34568 : j % 3 == 0 ? 0xe7bdff : 0x945dff;
                var tilt = CreateRotationX(.58f + .41f * radial.X) * CreateRotationY(j * 2.4f);
                var model = CreateScale(.92f + .25f * radial.Z) * tilt * CreateTranslation(flower);
                flowers.Items.Add(new(model, Ink(tint)));
            }
        }
        for (int i = 0; i < 28; i++)
        {
            var p = new Vector3(Range(.53f, 4.78f), 4.29f, -3);
            int count = _random.Next(4, 15);
            for (int j = 0; j < count; j++)
            {
                float twist = .91f * j + i * 2.41f;
                var q = p - (.09f + .019f * Cos(twist)) * Y + .038f * Radial(twist);
                Bar(_timber, p, q, .014f, 0x31412a);
                float size = 1 - .36f * j / count + .13f * Sin(twist);
                var tip = Radial(Signs[j % 2] * 1.13f + .55f * Sin(twist)) - (.65f + .43f * Cos(twist)) * Y;
                Leaf(q, .18f * size * tip, .088f * size, .04f, colors[(j + i) % colors.Length]);
                p = q;
            }
        }
        var mesh = new Mesh(leaves.ToArray(), indices.ToArray()) { Material = new(Vector4.One, 0, .82f) };
        _scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
    }
}
