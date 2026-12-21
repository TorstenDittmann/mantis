using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// An original jointed figure with only two clips, an idle and a walk on flat ground. Everything else it
/// does in the sample comes from IK. Rig space is Y up and faces +Z. The figure's left is +X.
/// </summary>
internal static class Climber
{
    public const int Hips = 1, Chest = 3, ThighL = 5, FootL = 7, ThighR = 8, FootR = 10, ArmL = 11, HandL = 13, ArmR = 14, HandR = 16;
    public const float Thigh = .42f, Shin = .40f, Ankle = .06f, UpperArm = .30f, Forearm = .28f, WalkSpeed = 1.2f;

    private static readonly (string Name, int Parent, Vector3 Offset)[] Skeleton =
    [
        ("root", -1, Vector3.Zero), ("hips", 0, new(0, Thigh + Shin + Ankle + .04f, 0)),
        ("spine", Hips, new(0, .12f, 0)), ("chest", 2, new(0, .22f, 0)), ("head", Chest, new(0, .3f, 0)),
        ("thigh.L", Hips, new(.1f, -.04f, 0)), ("shin.L", ThighL, new(0, -Thigh, 0)), ("foot.L", 6, new(0, -Shin, 0)),
        ("thigh.R", Hips, new(-.1f, -.04f, 0)), ("shin.R", ThighR, new(0, -Thigh, 0)), ("foot.R", 9, new(0, -Shin, 0)),
        ("arm.L", Chest, new(.2f, .18f, 0)), ("forearm.L", ArmL, new(0, -UpperArm, 0)), ("hand.L", 12, new(0, -Forearm, 0)),
        ("arm.R", Chest, new(-.2f, .18f, 0)), ("forearm.R", ArmR, new(0, -UpperArm, 0)), ("hand.R", 15, new(0, -Forearm, 0)),
    ];

    public static BodyIk Solver(SkinnedModel rig) => new(rig, "hips", ["spine", "chest"],
    [
        new("left foot", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ) { Contact = new(0, -Ankle, .05f) },
        new("right foot", "thigh.R", "shin.R", "foot.R", Vector3.UnitZ) { Contact = new(0, -Ankle, .05f) },
        new("left hand", "arm.L", "forearm.L", "hand.L", new(.5f, -.6f, -.6f)) { Contact = new(0, -.07f, 0) },
        new("right hand", "arm.R", "forearm.R", "hand.R", new(-.5f, -.6f, -.6f)) { Contact = new(0, -.07f, 0) },
    ]);

    public static SkinnedModel Build()
    {
        var bones = Skeleton.Select(b => new Bone(b.Name, b.Parent, b.Offset, Quaternion.Identity, Vector3.One)).ToArray();
        var bind = new Vector3[bones.Length];
        for (int i = 1; i < bones.Length; i++) bind[i] = bones[i].Translation + bind[bones[i].Parent];
        var shell = new Shape();
        var weights = new List<SkinWeights>();
        void Part(int bone, Vector3 min, Vector3 max, Vector4 color)
        {
            shell.Box(bind[bone] + min, bind[bone] + max, color);
            while (weights.Count < shell.Count) weights.Add(new(bone, 0, 0, 0, Vector4.UnitX));
        }
        Vector4 coat = new(.76f, .30f, .16f, 1), cloth = new(.20f, .25f, .30f, 1), skin = new(.72f, .52f, .40f, 1), dark = new(.10f, .10f, .11f, 1);
        Part(Hips, new(-.14f, -.1f, -.09f), new(.14f, .1f, .09f), cloth);
        Part(2, new(-.13f, 0, -.09f), new(.13f, .2f, .09f), coat);
        Part(Chest, new(-.18f, 0, -.11f), new(.18f, .27f, .11f), coat);
        Part(Chest, new(-.13f, -.08f, -.25f), new(.13f, .24f, -.11f), new(.36f, .40f, .24f, 1));
        Part(4, new(-.085f, .02f, -.1f), new(.085f, .16f, .1f), skin);
        Part(4, new(-.1f, .16f, -.115f), new(.1f, .25f, .125f), dark);
        foreach (int thigh in new[] { ThighL, ThighR })
        {
            Part(thigh, new(-.065f, -Thigh + .01f, -.065f), new(.065f, .01f, .065f), cloth);
            Part(thigh + 1, new(-.052f, -Shin + .01f, -.052f), new(.052f, .04f, .056f), cloth);
            Part(thigh + 2, new(-.055f, -Ankle, -.07f), new(.055f, .045f, .17f), dark);
        }
        foreach (int arm in new[] { ArmL, ArmR })
        {
            Part(arm, new(-.05f, -UpperArm + .01f, -.05f), new(.05f, .05f, .05f), coat);
            Part(arm + 1, new(-.041f, -Forearm + .01f, -.041f), new(.041f, .03f, .041f), coat);
            Part(arm + 2, new(-.036f, -.12f, -.03f), new(.036f, .01f, .03f), skin);
        }
        return new SkinnedModel(shell.Mesh(.75f), bones, [.. Enumerable.Range(0, bones.Length)],
            [.. bind.Select(p => Matrix4x4.CreateTranslation(-p))], [.. weights], [Idle(bones), Walk(bones)]);
    }

    private static MotionClip Idle(Bone[] bones) => Clip(bones, "idle", 3, u =>
        (new(0, .885f + .004f * Sin(Tau * u), 0), .02f, new(.11f, Ankle, -.03f), new(-.11f, Ankle, .03f), 0));

    // The stance foot moves backward at exactly the walk speed. Swing leaves and lands at that speed.
    private static MotionClip Walk(Bone[] bones)
    {
        const float cycle = 1, stance = .58f, stride = WalkSpeed * cycle * stance;
        static Vector3 Foot(float side, float p)
        {
            p -= Floor(p);
            if (p < stance) return new(side * .09f, Ankle, stride * (.5f - p / stance));
            float q = (p - stance) / (1 - stance), tangent = -stride * (1 - stance) / stance;
            float along = stride * (q * q * (3 - 2 * q) - .5f) + tangent * q * (1 - q) * (1 - 2 * q);
            return new(side * .09f, Ankle + .1f * Sin(PI * q) * Sin(PI * q), along);
        }
        return Clip(bones, "walk", cycle, u => (new(.015f * Sin(Tau * u), .85f - .018f * Cos(4 * PI * u), 0), .06f,
            Foot(1, u), Foot(-1, u + .5f), .42f * Cos(Tau * u)));
    }

    private static MotionClip Clip(Bone[] bones, string name, float seconds,
        Func<float, (Vector3 Hips, float Lean, Vector3 Left, Vector3 Right, float Swing)> pose)
    {
        int keys = (int)Ceiling(seconds * 40);
        var times = new float[keys + 1];
        var turns = bones.Select(_ => new Vector4[keys + 1]).ToArray();
        var hips = new Vector4[keys + 1];
        for (int k = 0; k <= keys; k++)
        {
            times[k] = k * seconds / keys;
            var f = pose(k == keys ? 0 : (float)k / keys);
            hips[k] = new(f.Hips, 0);
            for (int b = 0; b < bones.Length; b++) turns[b][k] = Quaternion.Identity.AsVector4();
            void Pitch(int bone, float angle) => turns[bone][k] = Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle).AsVector4();
            Pitch(2, f.Lean);
            foreach (var (thigh, ankle) in new[] { (ThighL, f.Left), (ThighR, f.Right) })
            {
                // Legs stay in the body's fore and aft plane, so pitch alone solves them.
                var hip = f.Hips + bones[thigh].Translation;
                var leg = TwoBonePose.Solve(hip, ankle with { X = hip.X }, Vector3.UnitZ, Thigh, Shin);
                static float Down(Vector3 d) => Atan2(-d.Z, -d.Y);
                float upper = Down(leg.Joint - hip), lower = Down(leg.End - leg.Joint);
                Pitch(thigh, upper);
                Pitch(thigh + 1, lower - upper);
                Pitch(thigh + 2, -lower);
            }
            Pitch(ArmL, f.Swing + .05f);
            Pitch(ArmR, -f.Swing + .05f);
            Pitch(ArmL + 1, -.25f - .25f * Abs(f.Swing));
            Pitch(ArmR + 1, -.25f - .25f * Abs(f.Swing));
        }
        return new MotionClip(name, [new(Hips, TrackPath.Translation, Interpolation.Linear, times, hips),
            .. Enumerable.Range(2, bones.Length - 2).Select(b => new BoneTrack(b, TrackPath.Rotation, Interpolation.Linear, times, turns[b]))]);
    }
}

/// <summary>A mesh of colored boxes.</summary>
internal sealed class Shape
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];
    public int Count => _vertices.Count;

    public void Box(Vector3 min, Vector3 max, Vector4 color)
    {
        Vector3 center = (min + max) * .5f, half = (max - min) * .5f;
        foreach (var n in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
        {
            var u = n.X != 0 ? new Vector3(0, 0, n.X) : n.Y != 0 ? new Vector3(n.Y, 0, 0) : new Vector3(-n.Z, 0, 0);
            var v = Vector3.Cross(n, u);
            // Two axes span the face, counterclockwise from outside.
            Quad(center + (n - u - v) * half, center + (n + u - v) * half, center + (n + u + v) * half, center + (n - u + v) * half, color);
        }
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 color)
    {
        var n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        uint k = (uint)_vertices.Count;
        foreach (var p in new[] { a, b, c, d }) _vertices.Add(new(p, n, color, default));
        _indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
    }

    public Mesh Mesh(float roughness) => new([.. _vertices], [.. _indices]) { Material = new(Vector4.One, 0, roughness) };
}
