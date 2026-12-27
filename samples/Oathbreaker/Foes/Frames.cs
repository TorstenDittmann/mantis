using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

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

    public const int Jaw = Rig.Count, FingersL = Jaw + 1, TipsL = Jaw + 2, ThumbL = Jaw + 3, FingersR = Jaw + 4, TipsR = Jaw + 5, ThumbR = Jaw + 6, Extra = Jaw + 7, TailL = Extra, TailR = Extra + 1;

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
        // Ends of the wrappings hanging from the outside of each wrist.
        joints.Add(("tail.L", Rig.ForeL, joints[Rig.HandL].At + new Vector3(.030f, .010f, -.012f)));
        joints.Add(("tail.R", Rig.ForeR, joints[Rig.HandR].At + new Vector3(-.030f, .010f, -.012f)));
    });
    /// <summary>Everyone who can wear the knight's armour, with a jaw and fingers for those who show them.</summary>
    public static readonly Frame Man = Of(joints => { joints.Add(("jaw", Rig.Head, new(0, 1.690f, .012f))); Hands(joints, .923f, .085f, .040f, .195f); });

    /// <summary>The shared skeleton and nothing more.</summary>
    public static readonly Frame Plain = Of(_ => { });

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
