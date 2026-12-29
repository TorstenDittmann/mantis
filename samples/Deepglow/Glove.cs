using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The grip stays on the shaft. The sleeve pivots at the wrist as the head of the pick comes down.</summary>
internal static class Glove
{
    // The heel of a closed hand sits below the knuckles, toward the butt of the pick.
    public static readonly Vector3 Wrist = new(.042f, -.054f, .079f);
    public const float Forearm = .31f, UpperArm = .35f;
    private static readonly Vector3 Hide = new(.255f, .112f, .042f), Binding = new(.071f, .030f, .014f);

    public static Mesh Hand()
    {
        var b = new Shapes.Builder();
        var palm = Sculpture.Box(new(.033f, .081f, .062f), .016f).Move(new(.035f, .001f, .010f))
            .Join(Sculpture.Capsule(new(.036f, -.008f, .032f), Wrist, .035f, .032f), .014f);
        // Shape each knuckle separately. The middle finger reaches farthest
        // around the wood and the little finger tucks inside the others.
        for (int i = 0; i < 4; i++)
        {
            var (y, r, reach, tip) = i switch
            {
                0 => (.033f, .0114f, .019f, .020f),
                1 => (.010f, .0121f, .023f, .026f),
                2 => (-.012f, .0113f, .018f, .021f),
                _ => (-.032f, .0096f, .010f, .011f)
            };
            var joint = new Vector3(.035f, y, -reach);
            palm = palm.Join(Sculpture.Capsule(joint, new(.044f, y * .68f - .005f, .031f), r * 1.38f, r), .005f);
            float curl = .002f * (i - 1);
            var end = new Vector3(-.033f + tip * .48f, y - .005f + curl, tip);
            var finger = Sculpture.Path([joint, new(.019f, y, -.032f), new(-.010f, y + curl, -.034f),
                new(-.028f, y + curl, -.022f), new(-.032f, y + curl - .002f, -.006f), end],
                [r * 1.22f, r, r * 1.12f, r * .93f, r * 1.05f, r * .78f], .003f);
            // Flatten the pad against the haft and broaden it at the nail.
            var pad = Sculpture.Sphere(r).Stretch(new(.77f, .94f, 1.15f))
                .Turn(Quaternion.CreateFromAxisAngle(Vector3.UnitY, .49f)).Move(end);
            Sew(finger.Join(pad, .004f), 40, true);
        }
        // Carry the heel of the thumb into the wrist. The last joint lies
        // diagonally over the pads of the first two fingers.
        var thumb = Sculpture.Path([new(.032f, -.012f, .055f), new(.017f, .016f, .045f), new(-.012f, .028f, .040f),
            new(-.035f, .018f, .030f), new(-.043f, -.003f, .012f)], [.028f, .022f, .016f, .015f, .0115f], .006f);
        palm = palm.Join(thumb, .008f);
        Sew(palm, 62, false);
        // Follow the two reinforcements over the knuckles and thumb.
        static float Guard(float y) => .004f + 12 * (y - .008f) * (y - .008f);
        static float Saddle(float x) => .62f * x - .012f + 5 * (x - .024f) * (x - .024f);
        var thread = Solid.Cylinder(.0008f, .0045f, 6).Mesh;
        Stitch(-.031f, 11, Vector3.UnitX, y => new(.068f, y, Guard(y) - .0025f));
        Stitch(.007f, 6, Vector3.UnitZ, x => new(x, Saddle(x) + .0025f, .089f));
        return b.Build(new PbrMaterial(Vector4.One, 0, .54f));

        void Stitch(float start, int count, Vector3 normal, Func<float, Vector3> edge)
        {
            Vector3 Surface(float u)
            {
                var p = edge(u);
                for (int i = 0; i < 8; i++) p -= normal * palm.Distance(p);
                return p;
            }
            for (int i = 0; i < count; i++)
            {
                float u = start + i * .006f;
                var a = Surface(u);
                var c = Surface(u + .0045f);
                var turn = ProjectGame.Between(Vector3.UnitY, Vector3.Normalize(c - a));
                b.Add(thread, CreateFromQuaternion(turn) * CreateTranslation((a + c) / 2), _ => new(Hide * 1.9f, 1));
            }
        }

        void Sew(Sculpture shape, int cells, bool finger)
        {
            b.Add(Solid.Sculpted(shape, cells, parts: 1).Mesh, Identity, v =>
            {
                var p = v.Position;
                float grain = Sin(p.X * 1640 + p.Z * 717) * Sin(p.Y * 1220 - p.Z * 560);
                float edge = Abs(v.Normal.Y);
                float wear = .94f + .13f * grain + .12f * v.Normal.Y;
                Vector3 dye;
                if (finger)
                {
                    // Dark gussets between the fingers and a crease at the end joint.
                    float fold = (p.Z + .008f - .19f * p.Y) * 480;
                    wear *= 1 - .48f * edge * edge * edge - .25f * Exp(-fold * fold);
                    dye = Vector3.Lerp(Hide, Binding, .46f * Easing.Smooth((p.Z + .011f) / .007f));
                }
                else
                {
                    // A curved saddle of tougher leather protects the web of the thumb.
                    float seam = p.Y - Saddle(p.X);
                    float patch = Easing.Smooth((p.Z - .015f) * 100) * Easing.Smooth((.054f - p.X) * 100);
                    dye = Vector3.Lerp(Hide, Binding, .67f * patch * Easing.Smooth(.5f + 350 * seam));
                    float guard = Easing.Smooth((p.X - .026f) * 80) * Easing.Smooth(.5f + (Guard(p.Y) - p.Z) * 380);
                    dye = Vector3.Lerp(dye, Binding, .79f * guard);
                }
                // Darken the inside of the grip where light cannot reach the leather.
                float contact = Math.Clamp((new Vector2(p.X, p.Z).Length() - .023f) * 60, 0, 1);
                return new(dye * (wear * (.55f + .45f * contact)), 1);
            });
        }
    }

    /// <summary>A cinched leather strap and a double welt. Local +Y runs to the elbow.</summary>
    public static Mesh Cuff()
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
        return b.Build(new PbrMaterial(Vector4.One, 0, .78f));
    }

    // Round the elbow over several rings of cloth. The tangent follows a
    // quadratic bend so there is no hinge seam or hole when the arm folds.
    public sealed class Sleeve
    {
        private static readonly Mesh Straight = Canvas();
        private readonly Mesh _cloth = new(Straight.Vertices.ToArray(), Straight.Indices) { Material = new(Vector4.One, 0, .78f) };
        private readonly DynamicInstances _place = new(1);

        public Batch Bend(Matrix4x4 cuff, Vector3 upper, Matrix4x4 world)
        {
            var direction = Vector3.TransformNormal(upper, Matrix4x4.Transpose(cuff));
            var source = Straight.Vertices;
            var posed = _cloth.Vertices;
            const float half = .18f;
            for (int ring = 0; ring < source.Length; ring += Around)
            {
                float y = source[ring].Position.Y, d = y - Forearm;
                float t = Math.Clamp(.5f + d / (2 * half), 0, 1);
                var tangent = Vector3.Normalize(Vector3.Lerp(Vector3.UnitY, direction, t));
                var turn = ProjectGame.Between(Vector3.UnitY, tangent);
                var center = Vector3.UnitY * y + (direction - Vector3.UnitY) * (d > half ? d : half * t * t);
                for (int i = ring; i < ring + Around; i++)
                {
                    var v = source[i];
                    posed[i] = v with
                    {
                        Position = center + Vector3.Transform(v.Position with { Y = 0 }, turn),
                        Normal = Vector3.Transform(v.Normal, turn)
                    };
                }
            }
            _cloth.MarkVerticesChanged();
            _place[0] = new(cuff * world, Vector4.One);
            return _place.Bind(_cloth, RenderPass.Color);
        }
    }

    // The cuff gathers the canvas into short folds. They open into longer
    // creases along the forearm. Take normals from the rumpled surface.
    internal const int Around = 32;
    private static Mesh Canvas()
    {
        const int length = 64;
        var vertices = new Vertex[Around * (length + 1)];
        var indices = new uint[Around * length * 6];
        static Vector3 Cloth(float a, float y)
        {
            float along = Sin(a * 5 + y * 13) + .55f * Sin(a * 8 - y * 9);
            float gather = Sin(y * 106 + 2 * Sin(a * 2 + y * 10)) + .7f * Sin(y * 168 + a * 3);
            float rise = Easing.Smooth((y - .068f) / .048f);
            float elbow = Exp(-240 * (y - Forearm) * (y - Forearm));
            float radius = .037f + .018f * rise + .019f * Easing.Smooth((y - .11f) / .31f);
            radius += rise * (.0035f * along + .0045f * gather * (Exp(-7 * (y - .11f)) + .65f * elbow));
            return new(radius * Cos(a), y, radius * Sin(a));
        }
        int index = 0;
        for (int j = 0; j <= length; j++)
        for (int i = 0; i < Around; i++)
        {
            float a = Tau * i / Around, t = j / (float)length, y = float.Lerp(.067f, Forearm + UpperArm, t);
            var at = Cloth(a, y);
            var n = Vector3.Normalize(Vector3.Cross(Cloth(a, y + .003f) - Cloth(a, y - .003f), Cloth(a + .07f, y) - Cloth(a - .07f, y)));
            float light = .89f - .22f * n.Y + .08f * Sin(a * 3 + y * 31) + .04f * Sin(i * 53 + j * 17);
            int k = j * Around + i;
            vertices[k] = new(at, n, new(new Vector3(.049f, .078f, .087f) * light, 1), default);
            if (j == length) continue;
            uint u = (uint)k, v = (uint)(j * Around + (i + 1) % Around);
            indices[index++] = u; indices[index++] = u + Around; indices[index++] = v;
            indices[index++] = v; indices[index++] = u + Around; indices[index++] = v + Around;
        }
        return new(vertices, indices);
    }
}
