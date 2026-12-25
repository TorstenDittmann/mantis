using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The storyteller: an old seafarer. Art/sitter/sitter.cs builds his head, its shapes and the pictures of his skin. The shapes
/// use the ARKit names, so <see cref="FaceRig"/> finds the expressions and mouth shapes without a table. Metres, Y up, facing
/// +Z, with his left toward +X.
/// </summary>
internal static class Storyteller
{
    public const int Chest = 1, Neck = 2, Head = 3, EyeL = 4, EyeR = 5;
    public const float EyeRadius = .0154f;
    /// <summary>The balls sit a little lower and further back than the bones that turn them.</summary>
    public static readonly Vector3 EyeShift = new(0, -.0018f, -.0040f);

    /// <summary>The head and the teeth. The game computes his face with these, also where nothing is drawn.</summary>
    public static SkinnedModel Load(Func<Bone[], MotionClip> clip)
    {
        using var file = Open("storyteller.glb");
        var rig = Assets.ReadRig(file);
        Bone[] bones = [.. rig.Bones];
        return new([.. rig.Parts], bones, [clip(bones)]);
    }

    public static Stream Open(string path) => Assets.Open(typeof(ProjectGame).Assembly, path) ?? throw new FileNotFoundException(path);

    public static TextureMap Picture(string path)
    {
        using var file = Open(path);
        return new(Assets.ReadJpeg(file), Anisotropy: 8);
    }

    /// <summary>Where a bone is while he sits still. No bone is turned then.</summary>
    public static Vector3 Rest(SkinnedModel rig, int bone)
    {
        var at = Vector3.Zero;
        for (int b = bone; b >= 0; b = rig.Bones[b].Parent) at += rig.Bones[b].Translation;
        return at;
    }

    /// <summary>A part that several bones hold by the given shares.</summary>
    public static SkinPart Part(SkinnedModel rig, string name, Mesh mesh, int[] bones, Func<int, Vector4> share, params MorphTarget[] shapes) => new(name, mesh, bones,
        [.. bones.Select(b => Matrix4x4.CreateTranslation(-Rest(rig, b)))],
        [.. Enumerable.Range(0, mesh.Vertices.Length).Select(i => new SkinWeights(0, Math.Min(1, bones.Length - 1), Math.Min(2, bones.Length - 1), Math.Min(3, bones.Length - 1), share(i)))], shapes);

    public static float Ease(float a, float b, float x)
    {
        x = Math.Clamp((x - a) / (b - a), 0, 1);
        return x * x * (3 - 2 * x);
    }

    // ---- Eyes

    /// <summary>A ball with the bulge of the cornea. The color of a point is its place on the ball, for eye.glsl.</summary>
    public static Mesh Eye(Vector3 center)
    {
        const int Rings = 64, Around = 72;
        // The cornea is a smaller ball that stands out of the larger one.
        const float Small = .62f, Ahead = .46f;
        float Reach(float angle)
        {
            const float Soft = 24;
            float s = Sin(angle) * Ahead, bulge = s < Small ? Ahead * Cos(angle) + Sqrt(Small * Small - s * s) : 0;
            // A soft step at its rim.
            // Behind the opening of the lids the ball draws back, or it would come through their outer corner.
            return Log(Exp(Soft) + Exp(Soft * Max(0, bulge))) / Soft - .11f * Ease(.75f, 1.35f, angle);
        }
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        Vector3 At(float angle, float turn) => Reach(angle) * new Vector3(Sin(angle) * Cos(turn), Sin(angle) * Sin(turn), Cos(angle));
        for (int r = 0; r <= Rings; r++)
        for (int k = 0; k <= Around; k++)
        {
            float t = (float)r / Rings, angle = 1.9f * (.35f * t + .65f * t * t), turn = Tau * k / Around;
            Vector3 p = At(angle, turn), da = At(angle + .004f, turn) - At(Max(.0005f, angle - .004f), turn), n = Vector3.Normalize(Vector3.Cross(Vector3.Cross(p, da), da));
            n = r == 0 ? Vector3.UnitZ : Vector3.Dot(n, p) < 0 ? -n : n;
            vertices.Add(new(center + EyeRadius * p, n, new(p * .45f + new Vector3(.5f), 1), new(p.X, p.Y)));
            if (r == Rings || k == Around) continue;
            uint a = (uint)(r * (Around + 1) + k), b = a + Around + 1;
            indices.AddRange([a, b, a + 1, a + 1, b, b + 1]);
        }
        return new([.. vertices], [.. indices]);
    }

    // ---- What he wears

    private delegate Vector3 Shape(float around, float along);

    private static Mesh Sheet(int columns, int rows, Shape shape, Func<float, Vector4>? tint = null)
    {
        var vertices = new Vertex[(columns + 1) * (rows + 1)];
        var indices = new List<uint>();
        for (int r = 0; r <= rows; r++)
        for (int k = 0; k <= columns; k++)
        {
            float u = (float)k / columns, v = (float)r / rows;
            const float E = .0004f;
            Vector3 along = shape(u, Min(1, v + E)) - shape(u, Max(0, v - E)), around = shape(u + E, v) - shape(u - E, v), n = Vector3.Cross(around, along);
            vertices[r * (columns + 1) + k] = new(shape(u, v), n.LengthSquared() > 1e-20f ? Vector3.Normalize(n) : Vector3.UnitY, tint?.Invoke(v) ?? Vector4.One, new(u, v));
            if (r == rows || k == columns) continue;
            uint a = (uint)(r * (columns + 1) + k), b = a + (uint)columns + 1;
            indices.AddRange([a, a + 1, b, a + 1, b + 1, b]);
        }
        return new(vertices, [.. indices]);
    }

    /// <summary>How far the head reaches from an upright line through its middle, by turn and height, without the ears.</summary>
    private sealed class Skull
    {
        private const int Sides = 48, Rows = 14;
        public const float Middle = .055f, Low = 1.68f, Step = .01f;
        private readonly float[] _reach = new float[Sides * Rows];

        public Skull(Mesh skin)
        {
            foreach (var v in skin.Vertices)
            {
                var p = v.Position - new Vector3(0, Low, Middle);
                if (p.Y < -Step || Abs(p.X) > .078f) continue;
                int i = (int)Round(Atan2(p.X, p.Z) / Tau * Sides), up = (int)Round(p.Y / Step);
                if (up < 0 || up >= Rows) continue;
                ref float r = ref _reach[up * Sides + (i + Sides) % Sides];
                r = Max(r, Sqrt(p.X * p.X + p.Z * p.Z));
            }
            // Places without a point take the mean of those next to them, and all of them become a little smoother.
            for (int pass = 0; pass < 6; pass++)
            {
                var old = _reach.ToArray();
                for (int j = 0; j < Rows; j++)
                    for (int i = 0; i < Sides; i++)
                    {
                        float sum = 0, all = 0;
                        foreach (var (k, l) in ((int, int)[])[(-1, 0), (1, 0), (0, -1), (0, 1), (0, 0), (0, 0)])
                            if (j + l is >= 0 and < Rows && old[(j + l) * Sides + (i + k + Sides) % Sides] is > 0 and var r) (sum, all) = (sum + r, all + 1);
                        if (all > 0 && (pass > 3 || old[j * Sides + i] == 0)) _reach[j * Sides + i] = sum / all;
                    }
            }
        }

        public float At(float turn, float y)
        {
            float a = turn / Tau * Sides, b = Math.Clamp((y - Low) / Step, 0, Rows - 1.001f);
            int i = (int)Floor(a), j = (int)b;
            (a, b) = (a - i, b - j);
            float R(int k, int l) => _reach[l * Sides + ((k % Sides) + Sides) % Sides];
            return float.Lerp(float.Lerp(R(i, j), R(i + 1, j), a), float.Lerp(R(i, j + 1), R(i + 1, j + 1), a), b);
        }
    }

    /// <summary>Where the edge of the cap runs: low at the back, higher over the brow.</summary>
    public static float Brim(float turn) => 1.708f + .036f * Cos(turn) + .006f * Cos(2 * turn) + .0025f * Sin(turn);

    /// <summary>A knitted watch cap with a folded edge.</summary>
    public static Mesh Cap(Mesh skin)
    {
        var skull = new Skull(skin);
        const float Cuff = .041f, Top = 1.832f;
        Vector3 At(float u, float v)
        {
            float turn = u * Tau, brim = Brim(turn), rib = .0009f * Cos(turn * 84);
            // From the inside of the edge around it, up the fold, over its upper rim and on to the crown.
            float y, out_;
            if (v < .10f) { float a = v / .10f * PI; (y, out_) = (brim + .004f - .0052f * Sin(a), .0035f + .0050f * (.5f - .5f * Cos(a))); if (v < .05f) rib = 0; }
            else if (v < .50f) { float a = (v - .10f) / .40f; (y, out_) = (brim + .004f + (Cuff - .008f) * a, .0085f + .0016f * Sin(a * PI)); }
            else if (v < .58f) { float a = (v - .50f) / .08f * PI; (y, out_) = (brim + Cuff - .004f + .0045f * Sin(a), .0062f + .0023f * Cos(a)); }
            else { float a = (v - .58f) / .42f; (y, out_) = (float.Lerp(brim + Cuff - .004f, Top, 1 - (1 - a) * (1 - a)), .0040f + .006f * Sin(a * PI)); rib *= .6f * (1 - a); }
            float rise = Math.Clamp((y - 1.735f) / (Top - 1.735f), 0, 1), dome = Sqrt(Max(0, 1 - Pow(rise, 2.3f)));
            var ball = new Vector2(.0800f * Sin(turn), .1030f * Cos(turn));
            float round = 1 / Sqrt(Sin(turn) * Sin(turn) / (.0800f * .0800f) + Cos(turn) * Cos(turn) / (.1030f * .1030f));
            float own = skull.At(turn, Math.Clamp(y, 1.70f, 1.765f)) + .0020f, low = float.Lerp(own, Max(own, round * .95f), Ease(1.755f, 1.79f, y)), r = low * dome + (out_ + rib) * Ease(0, .35f, dome);
            // The crown hangs back a little, in soft folds.
            float slack = Ease(.35f, 1, rise);
            r *= 1 + .02f * Sin(turn * 3 + 1) * slack;
            return new(r * Sin(turn), y + .003f * Sin(turn * 2 + .6f) * slack, Skull.Middle - .008f * slack + r * Cos(turn));
        }
        return Sheet(672, 90, At);
    }

    /// <summary>A thick jumper with a rolled neck, down to the chest.</summary>
    public static Mesh Jumper()
    {
        Vector3 At(float u, float v)
        {
            float turn = u * Tau, s = Sin(turn), c = Cos(turn), rib = .0011f * Cos(turn * 70);
            float y, wide, deep, z;
            if (v < .36f)
            {
                // Up the inside of the neck, over the roll and down its outside.
                float a = v / .36f, fold = a < .3f ? 0 : a < .5f ? (a - .3f) / .2f : 1;
                y = a < .3f ? float.Lerp(1.535f, 1.572f, a / .3f) : a < .5f ? 1.572f + .008f * Sin(fold * PI) : float.Lerp(1.572f, 1.508f, (a - .5f) / .5f);
                float o = a < .3f ? 0 : .017f * (.5f - .5f * Cos(fold * PI)) + (a > .5f ? .010f * Sin((a - .5f) * 2 * 2.4f) : 0);
                (wide, deep, z) = (.0660f + o + rib, .0690f + o + rib, .030f + .012f * (y - 1.54f) / .03f);
                y += .010f * -c + .003f * Sin(turn * 3 + 1);
            }
            else
            {
                float a = (v - .36f) / .64f, down = a * a * .25f + a * .75f;
                // Shoulders: out and down, then the arms and the chest.
                float b = Ease(0, .62f, a);
                (wide, deep) = (float.Lerp(.074f, .232f, b) + .012f * a, float.Lerp(.078f, .128f, b) + .02f * a);
                y = 1.516f - .012f * Sin(Min(1, a * 6) * PI * .5f) - .30f * Pow(down, 1.45f) - .05f * b * s * s * (1 - a);
                z = float.Lerp(.028f, .018f, a);
                float fold = .004f * Sin(turn * 5 + a * 9) * Ease(.05f, .5f, a) + .0025f * Sin(turn * 11 - a * 13);
                wide += fold + rib * .4f; deep += fold + rib * .4f;
                y -= .010f * c * (1 - a);
            }
            // Broader than a circle across the shoulders.
            float p = 2.25f, r = Pow(Pow(Abs(s) / wide, p) + Pow(Abs(c) / deep, p), -1 / p);
            return new(r * s, y, z + r * c);
        }
        return Sheet(560, 100, At);
    }
}
