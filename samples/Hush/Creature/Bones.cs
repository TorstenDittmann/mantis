using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The skeleton that everyone in armour shares, 1.86 metres tall. Y is up, the body faces +Z and its left is +X.
/// The arms hang straight down in the bind pose, so every bind rotation is the identity.
/// </summary>
internal static class Rig
{
    public const int Root = 0, Hips = 1, Spine = 2, Belly = 3, Chest = 4, Neck = 5, Head = 6,
        ClavL = 7, ArmL = 8, ForeL = 9, HandL = 10, ClavR = 11, ArmR = 12, ForeR = 13, HandR = 14,
        ThighL = 15, ShinL = 16, FootL = 17, ToeL = 18, ThighR = 19, ShinR = 20, FootR = 21, ToeR = 22,
        // Plates that ride between two limbs, and what the hands carry.
        CopL = 23, CouterL = 24, CopR = 25, CouterR = 26, KneeL = 27, KneeR = 28, TassetL = 29, TassetR = 30, Sword = 31, Shield = 32,
        // The upper arm and the forearm without their twist, for the plates that slide over each other at a joint.
        LameL = 33, LameR = 34, CubitL = 35, CubitR = 36, Count = 37;

    public const float UpperArm = .300f, Forearm = .272f, Palm = .085f, Thigh = .440f, Shin = .425f, Ankle = .090f, Ball = .135f, HipHeight = .99f;

    public static readonly (string Name, int Parent, Vector3 At)[] Joints =
    [
        ("root", -1, default), ("hips", Root, new(0, HipHeight, 0)), ("spine", Hips, new(0, 1.08f, .005f)), ("belly", Spine, new(0, 1.20f, 0)),
        ("chest", Belly, new(0, 1.33f, -.01f)), ("neck", Chest, new(0, 1.545f, -.01f)), ("head", Neck, new(0, 1.637f, .005f)),
        ("clavicle.L", Chest, new(.03f, 1.50f, .01f)), ("arm.L", ClavL, new(.195f, 1.495f, -.01f)), ("forearm.L", ArmL, new(.195f, 1.195f, -.01f)), ("hand.L", ForeL, new(.195f, .923f, -.01f)),
        ("clavicle.R", Chest, new(-.03f, 1.50f, .01f)), ("arm.R", ClavR, new(-.195f, 1.495f, -.01f)), ("forearm.R", ArmR, new(-.195f, 1.195f, -.01f)), ("hand.R", ForeR, new(-.195f, .923f, -.01f)),
        ("thigh.L", Hips, new(.100f, .955f, 0)), ("shin.L", ThighL, new(.100f, .515f, 0)), ("foot.L", ShinL, new(.100f, Ankle, 0)), ("toe.L", FootL, new(.100f, .03f, Ball)),
        ("thigh.R", Hips, new(-.100f, .955f, 0)), ("shin.R", ThighR, new(-.100f, .515f, 0)), ("foot.R", ShinR, new(-.100f, Ankle, 0)), ("toe.R", FootR, new(-.100f, .03f, Ball)),
        ("cop.L", ClavL, new(.195f, 1.495f, -.01f)), ("couter.L", ArmL, new(.195f, 1.195f, -.01f)), ("cop.R", ClavR, new(-.195f, 1.495f, -.01f)), ("couter.R", ArmR, new(-.195f, 1.195f, -.01f)),
        ("knee.L", ThighL, new(.100f, .515f, 0)), ("knee.R", ThighR, new(-.100f, .515f, 0)), ("tasset.L", Hips, new(.110f, .965f, .02f)), ("tasset.R", Hips, new(-.110f, .965f, .02f)),
        ("sword", HandR, new(-.195f, .923f - Palm, -.01f)), ("shield", ForeL, new(.195f, 1.075f, -.01f)),
        ("lame.L", ClavL, new(.195f, 1.495f, -.01f)), ("lame.R", ClavR, new(-.195f, 1.495f, -.01f)), ("cubit.L", ArmL, new(.195f, 1.195f, -.01f)), ("cubit.R", ArmR, new(-.195f, 1.195f, -.01f)),
    ];

    public static readonly Bone[] Bind = [.. Joints.Select(j => new Bone(j.Name, j.Parent, j.At - (j.Parent < 0 ? default : Joints[j.Parent].At), Quaternion.Identity, Vector3.One))];
    public static Vector3 At(int bone) => Joints[bone].At;
}

/// <summary>Where one foot stands: the point under the ankle, its heading, and how far the heel is raised over the ball.</summary>
internal record struct Sole(Vector3 At, float Yaw, float Heel)
{
    /// <summary>One for a foot in the air, which follows its leg. A foot on the ground, at zero, holds the hips back instead.</summary>
    public float Loose { get; init; }
    public static Sole Lerp(Sole a, Sole b, float t) => new(Vector3.Lerp(a.At, b.At, t), a.Yaw + Turn.Wrap(b.Yaw - a.Yaw) * t, float.Lerp(a.Heel, b.Heel, t)) { Loose = float.Lerp(a.Loose, b.Loose, t) };
}

internal static class Turn
{
    public static float Wrap(float angle) => IEEERemainder(angle, Tau);
    public static Quaternion About(Vector3 yawPitchRoll) => Quaternion.CreateFromYawPitchRoll(yawPitchRoll.X, yawPitchRoll.Y, yawPitchRoll.Z);
    public static Quaternion Yaw(float angle) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle);
    public static Vector3 Heading(float yaw) => new(Sin(yaw), 0, Cos(yaw));
    public static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    public static float Smooth(float from, float to, float x) => Smooth((x - from) / (to - from));
    public static float Damp(float value, float goal, float halfLife, float seconds) => goal + (value - goal) * Pow(2, -seconds / halfLife);
    public static Vector3 Damp(Vector3 value, Vector3 goal, float halfLife, float seconds) => goal + (value - goal) * Pow(2, -seconds / halfLife);

    /// <summary>The frame whose Z axis is <paramref name="z"/> and whose Y axis leans toward <paramref name="y"/>.</summary>
    public static Quaternion FrameZY(Vector3 z, Vector3 y)
    {
        z = Vector3.Normalize(z); y -= z * Vector3.Dot(y, z);
        if (y.LengthSquared() < 1e-8f) y = Vector3.Cross(z, Abs(z.X) < .8f ? Vector3.UnitX : Vector3.UnitY);
        y = Vector3.Normalize(y); return Frame(Vector3.Cross(y, z), y, z);
    }
    /// <summary>The frame whose Y axis is <paramref name="y"/> and whose Z axis leans toward <paramref name="z"/>.</summary>
    public static Quaternion FrameYZ(Vector3 y, Vector3 z)
    {
        y = Vector3.Normalize(y); z -= y * Vector3.Dot(z, y);
        if (z.LengthSquared() < 1e-8f) z = Vector3.Cross(Abs(y.X) < .8f ? Vector3.UnitX : Vector3.UnitZ, y);
        z = Vector3.Normalize(z); return Frame(Vector3.Cross(y, z), y, z);
    }
    private static Quaternion Frame(Vector3 x, Vector3 y, Vector3 z) =>
        Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));

    /// <summary>The shortest turn that takes one direction to another.</summary>
    public static Quaternion Arc(Vector3 from, Vector3 to)
    {
        from = Vector3.Normalize(from); to = Vector3.Normalize(to); float d = Vector3.Dot(from, to);
        if (d < -.9999f) return Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(from, Abs(from.X) < .8f ? Vector3.UnitX : Vector3.UnitY)), PI);
        return Quaternion.Normalize(new Quaternion(Vector3.Cross(from, to), 1 + d));
    }
    /// <summary>How far a rotation turns about its own Y axis, from -pi to pi.</summary>
    public static float TwistY(Quaternion q) => Wrap(2 * Atan2(q.Y, q.W));
    public static Quaternion Between(Quaternion parent, Quaternion world) => Quaternion.Normalize(Quaternion.Conjugate(parent) * world);
}

/// <summary>
/// The proportions of one kind of body. The first bones are those of <see cref="Rig"/> in the same order, so every pose
/// fits every body. Bones that only one kind has come after them. The sculptures in Art/foes are skinned to these.
/// </summary>
internal sealed class Frame
{
    public required (string Name, int Parent, Vector3 At)[] Joints { get; init; }
    public Bone[] Bind { get; private init; } = [];
    public float UpperArm { get; private init; }
    public float Forearm { get; private init; }

    public const int Jaw = Rig.Count, FingersL = Jaw + 1, TipsL = Jaw + 2, ThumbL = Jaw + 3, FingersR = Jaw + 4, TipsR = Jaw + 5, ThumbR = Jaw + 6, Extra = Jaw + 7;

    /// <summary>Starved and stretched: arms a quarter longer than a man's, hands that end in claws.</summary>
    public static readonly Frame Strigoi = Of(joints =>
    {
        foreach (var (l, x) in ((bool, float)[])[(true, 1), (false, -1)])
        {
            int c = l ? Rig.ClavL : Rig.ClavR; Vector3 shoulder = new(.172f * x, 1.472f, -.014f), elbow = shoulder with { Y = 1.127f }, wrist = shoulder with { Y = .785f };
            Move(joints, c + 1, shoulder); Move(joints, c + 2, elbow); Move(joints, c + 3, wrist); Move(joints, l ? Rig.CopL : Rig.CopR, shoulder); Move(joints, l ? Rig.CouterL : Rig.CouterR, elbow);
            Move(joints, l ? Rig.Shield : Rig.Sword, wrist - new Vector3(0, .1f, 0));
        }
        joints.Add(("jaw", Rig.Head, new(0, 1.690f, .012f))); Hands(joints, .785f, .100f, .056f, .172f);
    });

    private static void Move(List<(string Name, int Parent, Vector3 At)> joints, int i, Vector3 at) => joints[i] = joints[i] with { At = at };
    private static void Hands(List<(string Name, int Parent, Vector3 At)> joints, float wrist, float palm, float bone, float x)
    {
        foreach (var (k, hand, side) in ((string, int, float)[])[("L", Rig.HandL, 1), ("R", Rig.HandR, -1)])
        {
            var at = new Vector3(x * side, wrist - palm, -.012f); int fingers = joints.Count;
            joints.Add(("fingers." + k, hand, at)); joints.Add(("tips." + k, fingers, at with { Y = at.Y - bone })); joints.Add(("thumb." + k, hand, at + new Vector3(-.004f * side, palm * .70f, .026f)));
        }
    }
    private static Frame Of(Action<List<(string Name, int Parent, Vector3 At)>> change)
    {
        var joints = Rig.Joints.ToList(); change(joints);
        return new()
        {
            Joints = [.. joints], Bind = [.. joints.Select(j => new Bone(j.Name, j.Parent, j.At - (j.Parent < 0 ? default : joints[j.Parent].At), Quaternion.Identity, Vector3.One))],
            UpperArm = joints[Rig.ArmL].At.Y - joints[Rig.ForeL].At.Y, Forearm = joints[Rig.ForeL].At.Y - joints[Rig.HandL].At.Y,
        };
    }
}

/// <summary>What the arms and legs share.</summary>
internal static class Skeleton
{
    internal static Vector3 Bend(Vector3 root, TwoBonePose solved, Vector3 pole)
    {
        var axis = Vector3.Normalize(solved.End - root); var offset = solved.Joint - root; var bend = offset - axis * Vector3.Dot(offset, axis);
        if (bend.LengthSquared() < 1e-7f) bend = pole - axis * Vector3.Dot(pole, axis);
        return Vector3.Normalize(bend);
    }
}
