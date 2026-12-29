using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The grip stays on the shaft. The sleeve pivots at the wrist as the head of the pick comes down.</summary>
internal static class Glove
{
    public static readonly Vector3 Wrist = new(.042f, -.038f, .079f);
    private static readonly Vector3 Hide = new(.255f, .112f, .042f), Binding = new(.071f, .030f, .014f);

    public static Mesh Hand()
    {
        var b = new Shapes.Builder();
        var palm = Sculpture.Box(new(.034f, .084f, .066f), .016f).Move(new(.034f, 0, .010f))
            .Join(Sculpture.Capsule(new(.034f, -.006f, .031f), Wrist, .039f, .032f), .012f)
            .Join(Sculpture.Capsule(new(.035f, -.011f, .052f), new(.015f, .018f, .044f), .030f, .022f), .009f);
        // The knuckle line slopes down to a shorter little finger. Leave the valleys
        // between the fingers sharp, including where the fingertips touch the palm.
        for (int i = 0; i < 4; i++)
        {
            float y = .033f - .022f * i, r = i switch { 1 => .0125f, 2 => .012f, 3 => .0103f, _ => .0117f };
            float tip = i switch { 1 => .027f, 2 => .023f, 3 => .013f, _ => .021f };
            float rise = (1.5f - i) * .0015f;
            var joint = new Vector3(.033f, y, -.020f + .002f * i);
            palm = palm.Join(Sculpture.Capsule(joint, new(.044f, y * .78f, .026f), r * 1.34f, r), .006f);
            var finger = Sculpture.Path([joint, new(.016f, y + rise, -.033f), new(-.012f, y + rise, -.035f),
                new(-.030f, y, -.020f), new(-.033f, y - .003f, .005f), new(-.023f, y - .005f, tip)],
                [r * 1.12f, r, r * 1.04f, r, r, r * .9f], .003f);
            Sew(finger, 34, Hide, .5f);
        }
        Sew(palm, 48, Hide, .16f);
        // The thumb crosses the top two fingertips on the near side of the haft.
        var thumb = Sculpture.Path([new(.028f, .009f, .046f), new(.013f, .021f, .042f), new(-.010f, .026f, .039f),
            new(-.034f, .017f, .030f), new(-.044f, .001f, .008f)], [.022f, .019f, .015f, .0145f, .0125f], .005f);
        Sew(thumb, 42, Hide * 1.09f, .10f);
        return b.Build(new PbrMaterial(Vector4.One, 0, .54f));

        void Sew(Sculpture shape, int cells, Vector3 dye, float crease)
        {
            b.Add(Solid.Sculpted(shape, cells, parts: 1).Mesh, Identity, v =>
            {
                var p = v.Position;
                float grain = Sin(p.X * 1640 + p.Z * 717) * Sin(p.Y * 1220 - p.Z * 560);
                float wear = .92f + .10f * grain + .14f * v.Normal.Y - crease * Pow(Abs(v.Normal.Y), 3);
                // Darken the inside of the grip where light cannot reach the leather.
                float contact = Math.Clamp((new Vector2(p.X, p.Z).Length() - .023f) * 60, 0, 1);
                return new(dye * (wear * (.55f + .45f * contact)), 1);
            });
        }
    }

    /// <summary>Rolled canvas, a cinched leather strap and a double welt. Local +Y runs to the elbow.</summary>
    public static Mesh Sleeve()
    {
        var b = new Shapes.Builder();
        var cuff = Solid.Turned([new(0, -.017f), new(.032f, -.017f), new(.039f, -.010f), new(.040f, .016f),
            new(.044f, .020f), new(.043f, .025f), new(.04f, .029f), new(.047f, .067f), new(.048f, .072f),
            new(.045f, .077f), new(0, .077f)], 28);
        b.Add(cuff.Mesh, Identity, v => new(v.Position.Y is > .017f and < .031f ? Binding : Hide * .68f, 1));
        var thread = Solid.Cylinder(.0008f, .005f, 5).Mesh;
        foreach (float y in (float[])[.037f, .064f])
        {
            float rim = .04f + (y - .029f) * .007f / .038f;
            b.Add(Solid.Torus(rim, .001f, 32, 6).Mesh, CreateTranslation(0, y, 0), _ => new(Binding, 1));
            for (int i = 0; i < 36; i++)
                b.Add(thread, CreateRotationZ(PI / 2) * CreateTranslation(0, y, rim + .001f) * CreateRotationY(i * Tau / 36), _ => new(Hide * 1.9f, 1));
        }
        b.Add(Canvas(), Identity);
        return b.Build(new PbrMaterial(Vector4.One, 0, .78f));
    }

    // The cuff gathers the canvas into short folds. They open into longer
    // creases along the forearm. Take normals from the rumpled surface.
    private static Mesh Canvas()
    {
        const int around = 32, length = 56;
        var vertices = new Vertex[around * (length + 1)];
        var indices = new uint[around * length * 6];
        static Vector3 Cloth(float a, float y)
        {
            float along = Sin(a * 5 + y * 13) + .55f * Sin(a * 8 - y * 9);
            float gather = Sin(y * 106 + 2 * Sin(a * 2 + y * 10)) + .7f * Sin(y * 168 + a * 3);
            float rise = Easing.Smooth((y - .068f) / .048f);
            float radius = .037f + .019f * rise + .012f * Easing.Smooth((y - .11f) / .22f);
            radius += rise * (.0035f * along + .004f * gather * Exp(-6 * (y - .11f)));
            return new(radius * Cos(a), y, radius * Sin(a));
        }
        int index = 0;
        for (int j = 0; j <= length; j++)
        for (int i = 0; i < around; i++)
        {
            float a = Tau * i / around, t = j / (float)length, y = .067f + t * (.27f + .50f * t);
            var at = Cloth(a, y);
            var n = Vector3.Normalize(Vector3.Cross(Cloth(a, y + .003f) - Cloth(a, y - .003f), Cloth(a + .07f, y) - Cloth(a - .07f, y)));
            float light = .89f - .22f * n.Y + .08f * Sin(a * 3 + y * 31) + .04f * Sin(i * 53 + j * 17);
            int k = j * around + i;
            vertices[k] = new(at, n, new(new Vector3(.049f, .078f, .087f) * light, 1), default);
            if (j == length) continue;
            uint u = (uint)k, v = (uint)(j * around + (i + 1) % around);
            indices[index++] = u; indices[index++] = u + around; indices[index++] = v;
            indices[index++] = v; indices[index++] = u + around; indices[index++] = v + around;
        }
        return new(vertices, indices);
    }
}
