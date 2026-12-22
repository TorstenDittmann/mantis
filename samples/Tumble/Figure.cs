using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// An original jointed figure with an idle, a walk and two ways to get up: from its back and from its front.
/// Rig space is Y up and faces +Z. The figure's left is +X.
/// </summary>
internal static class Figure
{
    public const int Hips = 1, Spine = 2, Chest = 3, Head = 4, ThighL = 5, ThighR = 8, ArmL = 11, ArmR = 14;
    public const float Thigh = .42f, Shin = .40f, Ankle = .06f, UpperArm = .30f, Forearm = .28f, WalkSpeed = 1.2f;
    /// <summary>Where the hips lie at the start of both clips, behind the place where the figure ends up standing.</summary>
    public const float LieBehind = .32f;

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

    /// <summary>Fourteen parts in rig space. Knees and elbows are hinges, the rest are ball joints.</summary>
    public static RagdollPart[] Parts()
    {
        const float hip = Thigh + Shin + Ankle, neck = hip + .04f + .34f + .3f, shoulder = hip + .04f + .34f + .18f;
        var parts = new List<RagdollPart>
        {
            new("hips", RigidShape.Box(new(.14f, .09f, .09f), new(0, hip + .04f, 0))),
            new("spine", RigidShape.Box(new(.13f, .09f, .09f), new(0, hip + .26f, 0))) { Swing = .5f, Twist = .4f },
            new("chest", RigidShape.Box(new(.18f, .13f, .11f), new(0, hip + .52f, 0))) { Swing = .5f, Twist = .4f },
            new("head", RigidShape.Sphere(.115f, new(0, neck + .13f, .005f))) { Swing = .7f, Twist = .9f },
        };
        foreach (var (side, x) in new[] { ("L", 1f), ("R", -1f) })
        {
            float leg = .1f * x, arm = .2f * x;
            parts.Add(RagdollPart.Limb($"thigh.{side}", new(leg, hip, 0), new(leg, hip - Thigh + .02f, 0), .062f, .062f) with
                { Swing = 1.1f, Twist = .4f, Cone = new(.25f * x, -.7f, .7f) });
            parts.Add(RagdollPart.Limb($"shin.{side}", new(leg, hip - Thigh, 0), new(leg, Ankle + .02f, 0), .05f, .052f) with
                { Axis = Vector3.UnitX, Lower = 0, Upper = 2.4f });
            parts.Add(new($"foot.{side}", RigidShape.Box(new(.052f, .045f, .12f), new(leg, .045f, .05f)))
                { Swing = .5f, Twist = .25f, Along = -Vector3.UnitY });
            parts.Add(RagdollPart.Limb($"arm.{side}", new(arm, shoulder + .03f, 0), new(arm, shoulder - UpperArm + .02f, 0), .045f, .045f) with
                { Swing = 1.6f, Twist = .9f, Along = -Vector3.UnitY, Cone = new(.8f * x, -.35f, .6f) });
            // The hand belongs to the forearm.
            parts.Add(RagdollPart.Limb($"forearm.{side}", new(arm, shoulder - UpperArm, 0), new(arm, shoulder - UpperArm - Forearm - .11f, 0), .04f, .036f) with
                { Axis = Vector3.UnitX, Lower = -2.4f, Upper = 0 });
        }
        return [.. parts];
    }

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
            [.. bind.Select(p => Matrix4x4.CreateTranslation(-p))], [.. weights], [Idle(bones), Walk(bones), Back(bones), Front(bones)]);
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

    // One moment of getting up. Pitch leans the torso, which is upright at zero, face down at a right angle and
    // on its back at minus one. The feet are ankles, given with their own pitch. Every target is in rig space.
    private readonly record struct Key(float Time, Vector3 Hips, float Pitch, float Bend,
        Vector3 FootL, float ToeL, Vector3 FootR, float ToeR, Vector3 HandL, Vector3 HandR);

    private static Vector3 Mirror(Vector3 v) => v with { X = -v.X };

    private static MotionClip Back(Bone[] bones)
    {
        const float z = -LieBehind;
        Vector3 rest = new(.3f, .06f, z - .1f), prop = new(.3f, .06f, z - .3f), ahead = new(.22f, .5f, .4f);
        return GetUp(bones, "back",
        [
            new(0, new(0, .1f, z), -PI / 2, 0, new(.11f, .08f, z + .8f), -1.2f, new(-.11f, .08f, z + .8f), -1.2f, rest, Mirror(rest)),
            new(.5f, new(0, .11f, z), -.55f, .5f, new(.12f, .07f, z + .55f), -.2f, new(-.12f, .07f, z + .5f), -.2f, prop, Mirror(prop)),
            new(.95f, new(0, .2f, z + .06f), .1f, .8f, new(.12f, Ankle, .02f), 0, new(-.12f, Ankle, .04f), 0, prop + new Vector3(0, .05f, 0), ahead),
            new(1.35f, new(0, .4f, -.1f), .75f, .5f, new(.12f, Ankle, -.02f), 0, new(-.12f, Ankle, .03f), 0, ahead, Mirror(ahead)),
            new(1.8f, new(0, .72f, -.03f), .4f, .2f, new(.11f, Ankle, -.03f), 0, new(-.11f, Ankle, .03f), 0, new(.24f, .6f, .16f), new(-.24f, .6f, .16f)),
        ]);
    }

    private static MotionClip Front(Bone[] bones)
    {
        const float z = -LieBehind;
        Vector3 push = new(.27f, .06f, z + .5f), plant = new(.2f, .07f, .28f);
        return GetUp(bones, "front",
        [
            new(0, new(0, .1f, z), PI / 2, 0, new(.11f, .09f, z - .82f), 1.4f, new(-.11f, .09f, z - .82f), 1.4f, push, Mirror(push)),
            new(.6f, new(0, .47f, z - .02f), 1.2f, .1f, new(.11f, .08f, z - .42f), 1.3f, new(-.11f, .08f, z - .42f), 1.3f, plant, Mirror(plant)),
            new(1.05f, new(0, .5f, z + .1f), .95f, .25f, new(.12f, .12f, -.12f), .2f, new(-.11f, .1f, z - .3f), 1, plant, Mirror(plant)),
            new(1.35f, new(0, .52f, -.12f), .8f, .3f, new(.11f, Ankle, -.03f), 0, new(-.11f, .15f, -.25f), .6f, new(.22f, .4f, .32f), new(-.2f, .2f, .32f)),
            new(1.8f, new(0, .74f, -.03f), .4f, .2f, new(.11f, Ankle, -.03f), 0, new(-.11f, Ankle, .03f), 0, new(.24f, .6f, .16f), new(-.24f, .6f, .16f)),
        ]);
    }

    // Ease between the moments, then solve arms and legs at every key. The clip ends in a stance close to the idle, which the animator blends into.
    private static MotionClip GetUp(Bone[] bones, string name, Key[] moments)
    {
        const float end = 2.3f;
        var at = new Bone[bones.Length];
        // The idle starts with straight legs under level hips, so solving its targets gives the same pose.
        var stand = new Bone[bones.Length];
        var still = new Key(end, new(0, .885f, 0), .02f, 0, new(.11f, Ankle, -.03f), 0, new(-.11f, Ankle, .03f), 0,
            new(.2f, .72f, .1f), new(-.2f, .72f, .1f));
        Solve(bones, stand, still, still, 0);
        int keys = (int)Ceiling(end * 40);
        var times = new float[keys + 1];
        var turns = bones.Select(_ => new Vector4[keys + 1]).ToArray();
        var hips = new Vector4[keys + 1];
        for (int k = 0; k <= keys; k++)
        {
            float t = times[k] = k * end / keys;
            int next = Array.FindIndex(moments, m => m.Time > t);
            if (next < 0) next = moments.Length;
            var a = moments[Max(next - 1, 0)];
            var b = moments[Min(next, moments.Length - 1)];
            float u = a.Time == b.Time ? 0 : (t - a.Time) / (b.Time - a.Time);
            Solve(bones, at, a, b, u * u * (3 - 2 * u));
            float last = Math.Clamp((t - moments[^1].Time) / (end - moments[^1].Time), 0, 1);
            last = last * last * (3 - 2 * last);
            hips[k] = new(Vector3.Lerp(at[Hips].Translation, stand[Hips].Translation, last), 0);
            for (int i = 0; i < bones.Length; i++)
            {
                var q = Quaternion.Slerp(at[i].Rotation, stand[i].Rotation, last).AsVector4();
                turns[i][k] = k > 0 && Vector4.Dot(q, turns[i][k - 1]) < 0 ? -q : q;
            }
        }
        return new MotionClip(name, [new(Hips, TrackPath.Translation, Interpolation.Linear, times, hips),
            .. Enumerable.Range(1, bones.Length - 1).Select(i => new BoneTrack(i, TrackPath.Rotation, Interpolation.Linear, times, turns[i]))]);

        static int Max(int a, int b) => Math.Max(a, b);
        static int Min(int a, int b) => Math.Min(a, b);
    }

    private static void Solve(Bone[] bones, Bone[] at, in Key a, in Key b, float t)
    {
        bones.CopyTo(at, 0);
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        static Quaternion Pitch(float angle) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle);
        float bend = Mix(a.Bend, b.Bend, t), pitch = Mix(a.Pitch, b.Pitch, t);
        var world = new JointPose[bones.Length];
        world[0] = new(Vector3.Zero, Quaternion.Identity);
        at[Hips] = at[Hips] with { Translation = Vector3.Lerp(a.Hips, b.Hips, t), Rotation = Pitch(pitch - .5f * bend) };
        at[Spine] = at[Spine] with { Rotation = Pitch(.5f * bend) };
        at[Chest] = at[Chest] with { Rotation = Pitch(.5f * bend) };
        // Look ahead rather than at the floor.
        at[Head] = at[Head] with { Rotation = Pitch(-.45f * Math.Clamp(pitch + .5f * bend, -.6f, 1.6f)) };
        for (int i = 1; i <= Head; i++) Extend(i);
        Limb(ThighL, Vector3.Lerp(a.FootL, b.FootL, t), Thigh, Shin, new(.12f, .6f, .8f), 1, Pitch(Mix(a.ToeL, b.ToeL, t)));
        Limb(ThighR, Vector3.Lerp(a.FootR, b.FootR, t), Thigh, Shin, new(-.12f, .6f, .8f), 1, Pitch(Mix(a.ToeR, b.ToeR, t)));
        Limb(ArmL, Vector3.Lerp(a.HandL, b.HandL, t), UpperArm, Forearm, new(.7f, .2f, -.7f), -1, null);
        Limb(ArmR, Vector3.Lerp(a.HandR, b.HandR, t), UpperArm, Forearm, new(-.7f, .2f, -.7f), -1, null);

        void Extend(int i)
        {
            var up = world[bones[i].Parent];
            world[i] = new(up.Position + Vector3.Transform(at[i].Translation, up.Rotation), Quaternion.Normalize(up.Rotation * at[i].Rotation));
        }
        // The knee points along its bone's +Z and the elbow along -Z.
        void Limb(int upper, Vector3 target, float first, float second, Vector3 pole, float face, Quaternion? end)
        {
            Extend(upper);
            var root = world[upper].Position;
            var bent = TwoBonePose.Solve(root, target, pole, first, second);
            var across = Vector3.Cross(bent.End - root, bent.Joint - root);
            if (across.LengthSquared() < 1e-8f) across = Vector3.Cross(bent.End - root, pole);
            // The same hinge axis for both bones, so the joint only ever bends.
            across = Vector3.Normalize(across) * -face;
            Turn(upper, Facing(bent.Joint - root, across));
            Turn(upper + 1, Facing(bent.End - bent.Joint, across));
            Turn(upper + 2, end ?? world[upper + 1].Rotation);
        }
        void Turn(int i, Quaternion rotation)
        {
            at[i] = at[i] with { Rotation = Quaternion.Normalize(Quaternion.Conjugate(world[bones[i].Parent].Rotation) * rotation) };
            Extend(i);
        }
        static Quaternion Facing(Vector3 down, Vector3 x)
        {
            var y = -Vector3.Normalize(down);
            var z = Vector3.Cross(x, y);
            return Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1));
        }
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

    public void Sphere(float radius, Vector4 color, Vector4 stripe)
    {
        const int rows = 12, columns = 20;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                var tone = c % 10 < 2 ? stripe : color;
                Quad(At(r + 1, c), At(r + 1, c + 1), At(r, c + 1), At(r, c), tone);
            }
        Vector3 At(int r, int c)
        {
            float a = PI * r / rows, b = Tau * c / columns;
            // Never quite at the pole, so every quad has a normal.
            float ring = MathF.Max(Sin(a), .01f);
            return new Vector3(ring * Sin(b), Cos(a), ring * Cos(b)) * radius;
        }
    }

    public Mesh Mesh(float roughness) => new([.. _vertices], [.. _indices]) { Material = new(Vector4.One, 0, roughness) };
}
