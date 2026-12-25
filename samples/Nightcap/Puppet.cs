using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A clay head with a jumper and, if asked for, a woollen cap, modeled in code. Oda is one. Its shapes use the ARKit names, so
/// <see cref="FaceRig"/> finds the expressions and mouth shapes without a table. Skin, teeth, tongue, lids and brows
/// are separate parts that share those names. Metres, Y up, facing +Z, with the character's left toward +X.
/// </summary>
internal sealed class Puppet
{
    /// <summary>The colors and clothes that tell one puppet from another. Display colors, as a picker shows them.</summary>
    internal sealed record Look
    {
        public Vector4 Wool { get; init; } = Rgb(.62f, .2f, .12f);
        public Vector4 Trim { get; init; } = Rgb(.8f, .66f, .46f);
        public Vector4 Jumper { get; init; } = Rgb(.13f, .22f, .32f);
        public Vector4 Hair { get; init; } = Rgb(.36f, .26f, .2f);
        public Vector4 Iris { get; init; } = Rgb(.2f, .5f, .56f);
        /// <summary>Wear the cap. Without it, the hat or hair comes from the parts passed to <see cref="Build(Look, SkinPart[], Func{Bone[], MotionClip}[])"/>.</summary>
        public bool Cap { get; init; } = true;
    }


    public const int Root = 0, Chest = 1, Neck = 2, Head = 3, EyeL = 4, EyeR = 5;
    private const float Eye = .031f;
    private static readonly Vector3 Skull = new(0, .12f, 0), EyeAt = new(.037f, .148f, .062f), Hinge = new(0, .105f, -.02f);
    // The head is a grid of ellipses that grow from the line between the lips to the back of the head.
    private static readonly Vector3 Forward = Vector3.Normalize(new(0, -.46f, .9f)), Up = Vector3.Cross(Forward, Vector3.UnitX);
    private const float MouthHalf = .36f, Outer = 2.86f;
    private const int Around = 112, Rings = 60, Inside = 9;

    private static readonly Vector4 Skin = Rgb(.86f, .62f, .5f), Flush = Rgb(.83f, .43f, .36f), Lip = Rgb(.72f, .36f, .33f),
        Throat = Rgb(.2f, .05f, .06f), Tooth = Rgb(.93f, .89f, .8f), Tongue = Rgb(.72f, .3f, .31f);

    private readonly Vector4 Wool, Trim, Jumper, Hair, Iris;

    private Puppet(Look look) => (Wool, Trim, Jumper, Hair, Iris) = (look.Wool, look.Trim, look.Jumper, look.Hair, look.Iris);

    // Display colors, as a picker shows them. Vertex colors of a physical material are linear.
    internal static Vector4 Rgb(float r, float g, float b) => new(Pow(r, 2.2f), Pow(g, 2.2f), Pow(b, 2.2f), 1);
    private static float Bell(float x, float width) => Exp(-x * x / (width * width));
    private static float Ramp(float from, float to, float x)
    {
        x = Math.Clamp((x - from) / (to - from), 0, 1);
        return x * x * (3 - 2 * x);
    }

    public static SkinnedModel Build(params Func<Bone[], MotionClip>[] clips) => Build(new(), [], clips);

    public static SkinnedModel Build(Look look, SkinPart[] more, params Func<Bone[], MotionClip>[] clips) => new Puppet(look).Assemble(look.Cap, more, clips);

    private SkinnedModel Assemble(bool capped, SkinPart[] more, Func<Bone[], MotionClip>[] clips)
    {
        Bone B(string name, int parent, float x, float y, float z) => new(name, parent, new(x, y, z), Quaternion.Identity, Vector3.One);
        Bone[] bones = [B("root", -1, 0, 0, 0), B("chest", 0, 0, 1.12f, 0), B("neck", 1, 0, .16f, -.01f), B("head", 2, 0, .045f, .012f),
            B("eye.L", 3, EyeAt.X, EyeAt.Y, EyeAt.Z), B("eye.R", 3, -EyeAt.X, EyeAt.Y, EyeAt.Z)];
        List<SkinPart> parts = [Face()];
        foreach (int side in new[] { 1, -1 })
        {
            string name = side > 0 ? "left" : "right";
            parts.Add(SkinPart.Rigid($"{name} eye", Eyeball(), side > 0 ? EyeL : EyeR));
            parts.Add(Lid($"{name} upper lid", side, upper: true));
            parts.Add(Lid($"{name} lower lid", side, upper: false));
            parts.Add(Brow($"{name} brow", side));
            parts.Add(SkinPart.Rigid($"{name} ear", Ball(new(side * .09f, .125f, -.006f), new(.011f, .025f, .017f), Flush, .55f), Head));
        }
        parts.Add(Teeth("upper teeth", upper: true));
        parts.Add(Teeth("lower teeth", upper: false));
        var tongue = Ball(Skull + Forward * .058f - Up * .013f, new(.02f, .0065f, .026f), Tongue, .3f);
        parts.Add(SkinPart.Rigid("tongue", tongue, Head, Shape("jawOpen", tongue, p => Drop(p) * .9f),
            Shape("tongueOut", tongue, p => Forward * .03f * Ramp(.03f, .09f, Vector3.Dot(p - Skull, Forward)))));
        var cap = Cap();
        // Pulled down at the back.
        var tilt = Matrix4x4.CreateRotationX(-.2f, new(0, .22f, .06f));
        for (int i = 0; i < cap.Vertices.Length; i++)
            cap.Vertices[i] = cap.Vertices[i] with { Position = Vector3.Transform(cap.Vertices[i].Position, tilt), Normal = Vector3.TransformNormal(cap.Vertices[i].Normal, tilt) };
        if (capped) parts.Add(SkinPart.Rigid("cap", cap, Head));
        parts.Add(SkinPart.Rigid("jumper", Body(), Chest));
        parts.Add(SkinPart.Rigid("collar", Collar(), Neck));
        parts.Add(SkinPart.Rigid("throat", Ball(new(0, .06f, .004f), new(.046f, .1f, .046f), Skin, .5f), Neck));
        parts.AddRange(more);
        return new SkinnedModel([.. parts], bones, [.. clips.Select(c => c(bones))]);
    }

    private static MorphTarget Shape(string name, Mesh mesh, Func<Vector3, Vector3> move) => new(name, [.. mesh.Vertices.Select(v => move(v.Position))]);

    // A jaw turned open about the hinge below the ears.
    private static Vector3 Drop(Vector3 p)
    {
        var arm = p - Hinge;
        return Vector3.Transform(arm, Quaternion.CreateFromAxisAngle(Vector3.UnitX, .36f)) - arm;
    }

    private static Vector3 Direction(float x, float y)
    {
        float angle = Sqrt(x * x + y * y);
        if (angle < 1e-5f) return Forward;
        return Cos(angle) * Forward + Sin(angle) / angle * (x * Vector3.UnitX + y * Up);
    }

    // The distance from the middle of the skull to its skin.
    private static float Radius(Vector3 d)
    {
        float jaw = Ramp(.1f, -.8f, d.Y), side = Abs(d.X);
        var radii = new Vector3(.09f - .012f * jaw, .118f, .099f);
        float r = 1 / (d / radii).Length();
        float Bump(Vector3 at, float size, float width) => size * Bell(Acos(Math.Clamp(Vector3.Dot(d with { X = side }, Vector3.Normalize(at)), -1, 1)), width);
        r += Bump(new(0, -.1f, 1), .024f, .17f) + Bump(new(0, .1f, 1), .012f, .16f) + Bump(new(.13f, -.12f, 1), .008f, .1f); // Nose.
        r += Bump(new(0, -.95f, .72f), .012f, .3f); // Chin.
        r += Bump(new(.62f, -.2f, .8f), .009f, .32f); // Cheeks.
        r -= Bump(EyeAt - Skull, .015f, .3f); // Sockets.
        return r;
    }

    // A point on the skin near a place seen from the front.
    private static Vector3 Front(float x, float y)
    {
        float z = .09f;
        for (int i = 0; i < 8; i++)
        {
            var p = new Vector3(x, y, z) - Skull;
            z = Vector3.Normalize(p).Z * Radius(Vector3.Normalize(p));
        }
        return new(x, y, z);
    }

    private readonly record struct Spot(Vector3 Position, float U, float Angle, float Depth);

    private static SkinPart Face()
    {
        var spots = new List<Spot>();
        for (int ring = -Inside; ring <= Rings; ring++)
        for (int k = 0; k < Around; k++)
        {
            float angle = Tau * k / Around, u = Outer * Pow(Max(0, ring) / (float)Rings, 1.15f);
            float x = MouthHalf * Cosh(u) * Cos(angle), y = MouthHalf * Sinh(u) * Sin(angle);
            // The mouth bows a little at rest.
            y += .035f * Cos(angle) * Cos(angle) * Bell(u, .6f);
            var d = Direction(x, y);
            float corner = 1 - .75f * Pow(Abs(Cos(angle)), 6);
            float lips = corner * (.0085f * Bell(u - .2f, .15f) - .004f * Bell(u, .07f) - .0025f * Bell(u - .52f, .14f));
            var p = Skull + d * (Radius(d) + lips);
            float depth = ring < 0 ? -ring / (float)Inside : 0;
            if (depth > 0)
            {
                // The lips roll inward, then the skin lines the mouth.
                float open = Sin(PI * Min(1, .12f + .95f * depth));
                p = p - Forward * (.05f * depth * depth + .006f * depth) + Up * (Sin(angle) * .017f * open);
                p.X *= 1 - .25f * depth;
            }
            spots.Add(new(p, u, angle, depth));
        }
        var colors = spots.Select(s =>
        {
            var p = s.Position;
            float lip = Ramp(.4f, .3f, s.U) * (1 - .5f * Pow(Abs(Cos(s.Angle)), 10));
            float blush = .75f * Bell(new Vector2(Abs(p.X) - .052f, p.Y - .102f).Length(), .022f) * Ramp(.02f, .05f, p.Z) + .7f * Bell(new Vector3(p.X, p.Y - .11f, p.Z - .125f).Length(), .02f);
            var c = Vector4.Lerp(Vector4.Lerp(Skin, Flush, Math.Clamp(blush, 0, 1)), Lip, lip);
            return Vector4.Lerp(c, Throat, Ramp(.12f, .4f, s.Depth));
        }).ToArray();
        var indices = new List<uint>();
        int rows = Rings + Inside;
        for (int ring = 0; ring < rows; ring++)
        for (int k = 0; k < Around; k++)
        {
            uint a = (uint)(ring * Around + k), b = (uint)(ring * Around + (k + 1) % Around);
            indices.AddRange([a, a + Around, b, b, a + Around, b + Around]);
        }
        var mesh = Smooth([.. spots.Select(s => s.Position)], colors, indices, .5f);

        // How much a spot belongs to the lips, to one of them, or to a corner of the mouth.
        float Lips(Spot s, float width = .75f) => Bell(s.U, width);
        float Lower(Spot s) => Ramp(-.12f, .55f, -Sin(s.Angle));
        float Upper(Spot s) => Ramp(-.12f, .55f, Sin(s.Angle));
        var cornerAt = Skull + Direction(MouthHalf, .035f) * Radius(Direction(MouthHalf, .035f));
        float Corner(Spot s, int side, float width = .026f) => Bell(Vector3.Distance(s.Position, cornerAt with { X = side * cornerAt.X }), width);
        float Side(Spot s, int side) => Ramp(-.022f, .022f, side * s.Position.X);
        float Near(Spot s, int side, float x, float y, float width) => s.Position.Z < 0 ? 0 : Bell(new Vector2(side * s.Position.X - x, s.Position.Y - y).Length(), width);
        MorphTarget Move(string name, Func<Spot, Vector3> move) => new(name, [.. spots.Select(move)]);
        List<MorphTarget> shapes =
        [
            Move("jawOpen", s =>
            {
                float angle = Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(s.Position - Skull), Forward), -1, 1));
                float jaw = Ramp(-.4f, .5f, -Sin(s.Angle)) * Ramp(1.75f, .8f, angle) * (1 - .55f * s.Depth * s.Depth);
                // Cheeks and corners draw in as the mouth grows tall.
                return Drop(s.Position) * jaw - new Vector3(s.Position.X * .14f, 0, 0) * Lips(s, .9f);
            }),
            Move("mouthPucker", s => (new Vector3(-.5f * s.Position.X, 0, 0) + Forward * .014f + Up * Sin(s.Angle) * .002f) * Lips(s) * (1 - .6f * s.Depth)),
            Move("mouthFunnel", s => (new Vector3(-.34f * s.Position.X, 0, 0) + Forward * .012f + Up * (Upper(s) * .0065f - Lower(s) * .0075f)) * Lips(s) * (1 - .6f * s.Depth)),
            Move("mouthRollLower", s => (Up * .003f - Forward * .0035f) * Lower(s) * Lips(s, .45f)),
            Move("mouthRollUpper", s => (Up * -.0025f - Forward * .003f) * Upper(s) * Lips(s, .45f)),
            Move("mouthShrugLower", s => (Up * .005f + Forward * .003f) * Lower(s) * Lips(s, .8f)),
            Move("mouthLeft", s => new Vector3(.012f, 0, 0) * Lips(s, .8f))
        ];
        foreach (int side in new[] { 1, -1 })
        {
            string end = side > 0 ? "Left" : "Right";
            shapes.Add(Move($"mouthSmile{end}", s => (new Vector3(side * .013f, .015f, -.007f)) * Corner(s, side, .029f)
                + new Vector3(side * .003f, .004f, .006f) * Near(s, side, .05f, .1f, .02f)));
            shapes.Add(Move($"mouthFrown{end}", s => new Vector3(side * .003f, -.014f, -.001f) * Corner(s, side)));
            shapes.Add(Move($"mouthStretch{end}", s => new Vector3(side * .011f, -.001f, -.006f) * Corner(s, side, .024f)));
            shapes.Add(Move($"mouthDimple{end}", s => new Vector3(side * .004f, .002f, -.006f) * Corner(s, side, .014f)));
            shapes.Add(Move($"mouthPress{end}", s => (Up * -Sin(s.Angle) * .002f - Forward * .003f) * Lips(s, .4f) * Side(s, side)));
            shapes.Add(Move($"mouthLowerDown{end}", s => (Up * -.0105f + Forward * .0015f) * Lower(s) * Lips(s, .7f) * Side(s, side)));
            shapes.Add(Move($"mouthUpperUp{end}", s => (Up * .008f + Forward * .001f) * Upper(s) * Lips(s, .7f) * Side(s, side)));
            shapes.Add(Move($"cheekSquint{end}", s => new Vector3(0, .008f, .008f) * Near(s, side, .05f, .108f, .02f)));
            shapes.Add(Move($"noseSneer{end}", s => new Vector3(0, .007f, .001f) * Near(s, side, .016f, .108f, .014f)));
            shapes.Add(Move($"browDown{end}", s => new Vector3(-side * .003f, -.006f, .003f) * Near(s, side, .022f, .185f, .022f)));
            shapes.Add(Move($"browOuterUp{end}", s => new Vector3(0, .005f, 0) * Near(s, side, .055f, .185f, .022f)));
        }
        shapes.Add(Move("browInnerUp", s => new Vector3(0, .006f, 0) * Near(s, 1, 0, .185f, .026f)));
        return SkinPart.Rigid("face", mesh, Head, [.. shapes]);
    }

    // A patch of a sphere just outside the eyeball. Rows run from its hidden rim to the edge that meets the other lid.
    private SkinPart Lid(string name, int side, bool upper)
    {
        const int Columns = 28, Rows = 12;
        const float Degree = PI / 180;
        float rim = (upper ? 135 : -120) * Degree, rest = (upper ? 27 : -30) * Degree;
        Vector3 Place(int row, int column, float edge)
        {
            float across = (column / (float)Columns * 2 - 1) * 88 * Degree;
            // The last two rows fold inward and give the lid its thickness.
            float t = Min(1, row / (Rows - 2f)), radius = Eye * (row == Rows ? .99f : row == Rows - 1 ? 1.055f : 1.085f);
            float angle = float.Lerp(rim, edge, t) + (row == Rows - 1 ? (upper ? -2.5f : 2.5f) * Degree : 0);
            return EyeAt with { X = side * EyeAt.X } + radius * new Vector3(Sin(across), Cos(across) * Sin(angle), Cos(across) * Cos(angle));
        }
        // Inner is 1 at the nose and 0 at the temple.
        float Inner(int column) => .5f - side * (column / (float)Columns - .5f);
        Vector3[] At(Func<int, float> edge) => [.. from row in Enumerable.Range(0, Rows + 1) from column in Enumerable.Range(0, Columns + 1)
            select Place(row, column, edge(column))];
        var positions = At(_ => rest);
        var indices = new List<uint>();
        for (int row = 0; row < Rows; row++)
        for (int column = 0; column < Columns; column++)
        {
            uint a = (uint)(row * (Columns + 1) + column), b = a + 1, c = a + Columns + 1, d = c + 1;
            if (upper) indices.AddRange([a, c, b, b, c, d]);
            else indices.AddRange([a, b, c, b, d, c]);
        }
        var colors = Enumerable.Range(0, positions.Length).Select(i => i / (Columns + 1) >= Rows - 1 ? Vector4.Lerp(Skin, Hair, upper ? .75f : .3f)
            : Vector4.Lerp(Skin, Flush, .25f)).ToArray();
        MorphTarget Move(string shape, Func<int, float> degrees) =>
            new($"{shape}{(side > 0 ? "Left" : "Right")}", [.. At(c => rest + degrees(c) * Degree).Zip(positions, (to, from) => to - from)]);
        MorphTarget[] shapes = upper
            ? [Move("eyeBlink", _ => -40), Move("eyeWide", _ => 13), Move("eyeSquint", _ => -9), Move("eyeLookDown", _ => -14), Move("browDown", c => -4 - 14 * Inner(c)),
                Move("cheekSquint", _ => -3)]
            : [Move("eyeBlink", _ => 15), Move("eyeWide", _ => -5), Move("eyeSquint", _ => 13), Move("cheekSquint", _ => 11)];
        return SkinPart.Rigid(name, Smooth(positions, colors, indices, .5f), Head, shapes);
    }

    private SkinPart Brow(string name, int side)
    {
        const int Along = 18, Around = 10;
        var positions = new List<Vector3>();
        var along = new List<float>();
        var indices = new List<uint>();
        for (int i = 0; i <= Along; i++)
        for (int k = 0; k < Around; k++)
        {
            float t = i / (float)Along, x = .013f + .053f * t, y = .184f + .009f * Sin(PI * (.15f + .7f * t)) - .007f * t, angle = Tau * k / Around;
            float thick = .0065f * Sqrt(Max(0, 1 - Pow(2 * t - 1, 6))) * (1.15f - .4f * t);
            positions.Add(Front(x, y) * new Vector3(side, 1, 1) + new Vector3(0, Sin(angle) * thick, .001f + Cos(angle) * thick * .8f));
            along.Add(t);
            if (i == Along) continue;
            uint a = (uint)(i * Around + k), b = (uint)(i * Around + (k + 1) % Around);
            if (side > 0) indices.AddRange([a, a + Around, b, b, a + Around, b + Around]);
            else indices.AddRange([a, b, a + Around, b, b + Around, a + Around]);
        }
        string end = side > 0 ? "Left" : "Right";
        MorphTarget Move(string shape, Func<float, Vector3> move) => new(shape, [.. along.Select(move)]);
        return SkinPart.Rigid(name, Smooth([.. positions], [.. positions.Select(_ => Hair)], indices, .85f), Head,
            Move("browInnerUp", t => new(0, .014f * Ramp(.9f, 0, t), 0)),
            Move($"browOuterUp{end}", t => new(0, .013f * Ramp(0, .8f, t), -.001f)),
            Move($"browDown{end}", t => new(-side * .005f * (1 - t), -.013f * Ramp(1.2f, 0, t), .004f * (1 - t))),
            Move($"eyeWide{end}", _ => new(0, .003f, 0)));
    }

    private static SkinPart Teeth(string name, bool upper)
    {
        const int Count = 8, Fine = 6;
        float s = upper ? 1 : -1;
        var positions = new List<Vector3>();
        var indices = new List<uint>();
        // One rounded block per tooth, along the curve of the lips.
        for (int tooth = 0; tooth < Count; tooth++)
        {
            float middle = (tooth - (Count - 1) / 2f) * .0068f;
            uint start = (uint)positions.Count;
            for (int i = 0; i <= Fine; i++)
            for (int j = 0; j <= Fine; j++)
            {
                float a = i / (float)Fine * 2 - 1, b = j / (float)Fine * 2 - 1, round = Pow(Max(0, 1 - Pow(Abs(a), 4)), .5f) * Pow(Max(0, 1 - Pow(Abs(b), 4)), .5f);
                float x = middle + a * .0034f;
                var d = Direction(x / .1f, 0);
                positions.Add(Skull + d * (Radius(d) - (upper ? .0105f : .015f) + .0025f * round - 4 * x * x) + Up * (upper ? -.0012f + b * .0062f : -.006f - b * .0045f));
                if (i == Fine || j == Fine) continue;
                uint p = start + (uint)(i * (Fine + 1) + j), q = p + Fine + 1;
                if (upper) indices.AddRange([p, q, p + 1, p + 1, q, q + 1]);
                else indices.AddRange([p, p + 1, q, p + 1, q + 1, q]);
            }
        }
        var mesh = Smooth([.. positions], [.. positions.Select(_ => Tooth)], indices, .25f);
        return upper ? SkinPart.Rigid(name, mesh, Head) : SkinPart.Rigid(name, mesh, Head, Shape("jawOpen", mesh, Drop));
    }

    private Mesh Eyeball()
    {
        const int Rows = 40, Columns = 48;
        var positions = new List<Vector3>();
        var colors = new List<Vector4>();
        var indices = new List<uint>();
        for (int row = 0; row <= Rows; row++)
        for (int k = 0; k < Columns; k++)
        {
            // Rows crowd toward the front, where the pupil and the iris need clean edges.
            float angle = PI * Pow(row / (float)Rows, 1.6f), around = Tau * k / Columns;
            positions.Add(Eye * new Vector3(Sin(angle) * Cos(around), Sin(angle) * Sin(around), Cos(angle)));
            float streak = .85f + .15f * Sin(around * 12);
            colors.Add(angle < .2f ? Rgb(.02f, .02f, .025f) : angle < .4f ? Iris * new Vector4(new(streak), 1)
                : angle < .46f ? Rgb(.07f, .13f, .16f) : Rgb(.92f, .9f, .86f));
            if (row == Rows) continue;
            uint a = (uint)(row * Columns + k), b = (uint)(row * Columns + (k + 1) % Columns);
            indices.AddRange([a, a + Columns, b, b, a + Columns, b + Columns]);
        }
        var mesh = Smooth([.. positions], [.. colors], indices, .06f);
        for (int i = 0; i < mesh.Vertices.Length; i++) mesh.Vertices[i] = mesh.Vertices[i] with { Normal = Vector3.Normalize(mesh.Vertices[i].Position) };
        return mesh;
    }

    // A closed surface of turned rings: each has a height, two radii and a color.
    internal static Mesh Turned(IReadOnlyList<(Vector3 Center, float X, float Z, Vector4 Color)> rings, float rough, float ribs = 0, int count = 0)
    {
        const int Columns = 160;
        var positions = new List<Vector3>();
        var colors = new List<Vector4>();
        var indices = new List<uint>();
        for (int r = 0; r < rings.Count; r++)
        for (int k = 0; k < Columns; k++)
        {
            var (center, x, z, color) = rings[r];
            float around = Tau * k / Columns, rib = Cos(around * count), grow = 1 + ribs * rib;
            positions.Add(center + new Vector3(Sin(around) * x * grow, 0, Cos(around) * z * grow));
            colors.Add(color * new Vector4(new Vector3(count == 0 ? 1 : .9f + .1f * rib), 1));
            if (r + 1 == rings.Count) continue;
            uint a = (uint)(r * Columns + k), b = (uint)(r * Columns + (k + 1) % Columns);
            indices.AddRange([a, b, a + Columns, b, b + Columns, a + Columns]);
        }
        return Smooth([.. positions], [.. colors], indices, rough);
    }

    private Mesh Cap()
    {
        var rings = new List<(Vector3, float, float, Vector4)>();
        // The turned-up brim, then the crown.
        for (int i = 0; i <= 14; i++)
        {
            float t = i / 14f, bulge = Max(0, Sin(PI * t));
            rings.Add((new(0, .204f + .032f * t, -.008f), .083f + .0115f * Sqrt(bulge) - .004f * t, .089f + .0115f * Sqrt(bulge) - .004f * t, Trim));
        }
        for (int i = 0; i <= 26; i++)
        {
            float t = i / 26f * PI / 2;
            rings.Add((new(0, .229f + .056f * Sin(t), -.008f - .014f * Sin(t)), .086f * Cos(t) + .0005f, .092f * Cos(t) + .0005f, Wool));
        }
        return Turned(rings, .95f, .012f, 40);
    }

    private Mesh Collar()
    {
        var rings = new List<(Vector3, float, float, Vector4)> { (new(0, -.07f, 0), .05f, .05f, Jumper) };
        for (int fold = 0; fold < 3; fold++)
        for (int i = 0; i <= 10; i++)
            rings.Add((new(0, -.045f + .031f * fold + .031f * i / 10, .002f * fold), .064f - .002f * fold + .008f * Sin(PI * i / 10f), .064f - .002f * fold + .008f * Sin(PI * i / 10f), Jumper));
        rings.Add((new(0, .052f, .004f), .05f, .05f, Jumper));
        return Turned(rings, .95f, .014f, 32);
    }

    private Mesh Body()
    {
        var rings = new List<(Vector3, float, float, Vector4)>();
        for (int i = 0; i <= 40; i++)
        {
            float t = i / 40f, y = -.34f + .5f * t, shoulder = Sqrt(Max(0, 1 - Pow(Ramp(.45f, 1, t), 2.2f)));
            rings.Add((new(0, y, -.01f), .045f + (.15f + .03f * Sin(PI * t)) * shoulder, .045f + .075f * shoulder, Jumper));
        }
        return Turned(rings, .95f, .006f, 80);
    }

    internal static Mesh Ball(Vector3 center, Vector3 radii, Vector4 color, float rough)
    {
        var rings = new List<(Vector3, float, float, Vector4)>();
        for (int i = 0; i <= 20; i++)
        {
            float t = PI * i / 20 - PI / 2;
            rings.Add((center + new Vector3(0, radii.Y * Sin(t), 0), Max(1e-5f, radii.X * Cos(t)), Max(1e-5f, radii.Z * Cos(t)), color));
        }
        return Turned(rings, rough);
    }

    internal static Mesh Smooth(Vector3[] positions, Vector4[] colors, List<uint> indices, float rough)
    {
        // Rows that end in a point leave triangles without an area.
        indices = [.. indices.Chunk(3).Where(t => Vector3.Cross(positions[t[1]] - positions[t[0]], positions[t[2]] - positions[t[0]]) != Vector3.Zero).SelectMany(t => t)];
        var normals = new Vector3[positions.Length];
        for (int i = 0; i < indices.Count; i += 3)
        {
            int a = (int)indices[i], b = (int)indices[i + 1], c = (int)indices[i + 2];
            var face = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
            normals[a] += face;
            normals[b] += face;
            normals[c] += face;
        }
        return new([.. positions.Select((p, i) => new Vertex(p, normals[i].Length() > 1e-14f ? Vector3.Normalize(normals[i]) : Vector3.UnitY, colors[i], default))], [.. indices])
            { Material = new PbrMaterial(Vector4.One, 0, rough) };
    }
}
