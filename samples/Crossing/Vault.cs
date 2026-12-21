using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A one-handed vault over the sandbags, solved with full-body IK on top of the running clip. The right hand plants on
/// the top course and stays there while the hips pass beside it. The left leg leads over the bags and the right leg
/// follows, tucked. Every curve reads the distance the courier has travelled past the middle of the wall, so the hand
/// and the boots meet the same bags at any tick.
/// </summary>
internal sealed class Vault
{
    /// <summary>The middle of the wall, its top, and how far from it the vault starts and ends. Metres.</summary>
    public const float Wall = 6, Top = .8f, From = -1.95f, To = 1.95f;
    private static readonly AnimationCurve
        Hips = Curve((-1.95f, .92f), (-1.2f, 1), (-.55f, 1.17f), (0, 1.25f), (.5f, 1.19f), (1.1f, .98f), (1.95f, .9f)),
        Pitch = Curve((-1.95f, .1f), (-.8f, .4f), (0, .3f), (.7f, .14f), (1.95f, .1f)),
        Roll = Curve((-1.95f, 0), (-.9f, .16f), (0, .5f), (.6f, .3f), (1.3f, 0), (1.95f, 0));
    // Ankles in the frame of the courier: left, up and forward of the ground below the hips.
    private static readonly AnimationCurve[] Lead =
    [
        Curve((-1.95f, .1f), (-.9f, .24f), (-.2f, .42f), (.4f, .32f), (1.2f, .1f), (1.95f, .09f)),
        Curve((-1.95f, .2f), (-1.4f, .5f), (-.9f, .96f), (-.2f, 1.05f), (.3f, .93f), (.9f, .42f), (1.45f, .1f), (1.95f, .09f)),
        Curve((-1.95f, 0), (-1.3f, .32f), (-.9f, .38f), (-.2f, .52f), (.3f, .62f), (.9f, .5f), (1.45f, .3f), (1.95f, -.15f))
    ];
    private static readonly AnimationCurve[] Trail =
    [
        Curve((-1.95f, -.1f), (-.9f, .02f), (-.35f, .24f), (.2f, .34f), (.7f, .16f), (1.3f, -.06f), (1.95f, -.09f)),
        Curve((-1.95f, .1f), (-1.4f, .22f), (-.9f, .62f), (-.4f, .98f), (.2f, 1.05f), (.65f, .95f), (1.2f, .55f), (1.95f, .22f)),
        Curve((-1.95f, -.35f), (-1.4f, -.5f), (-.9f, -.42f), (-.4f, -.18f), (.2f, .1f), (.65f, .22f), (1.2f, .2f), (1.95f, .3f))
    ];

    private readonly BodyIk _ik;
    private readonly Bone[] _local;
    private readonly int _pelvis, _pelvisParent;
    private readonly Quaternion _palm, _parentRotation;
    private readonly Matrix4x4 _parentInverse;

    public Vault(SkinnedModel model, SkinPose bind)
    {
        _ik = new BodyIk(model, "pelvis", ["spine_01", "spine_02", "spine_03"],
        [
            new("left foot", "thigh_l", "calf_l", "foot_l", Vector3.UnitZ), new("right foot", "thigh_r", "calf_r", "foot_r", Vector3.UnitZ),
            new("left hand", "upperarm_l", "lowerarm_l", "hand_l", new(.6f, -.5f, -.6f)), new("right hand", "upperarm_r", "lowerarm_r", "hand_r", new(-.6f, -.5f, -.6f))
        ]) { MaxHipShift = .12f };
        _local = new Bone[model.Bones.Count];
        _pelvis = model.FindBone("pelvis");
        _pelvisParent = model.Bones[_pelvis].Parent;
        var parent = _pelvisParent < 0 ? Matrix4x4.Identity : bind.BoneWorld(_pelvisParent);
        Matrix4x4.Invert(parent, out _parentInverse);
        Matrix4x4.Decompose(parent, out _, out _parentRotation, out _);

        // Turn the right hand from the bind pose to a flat palm with the fingers forward and slightly out.
        Vector3 At(string bone) => bind.BoneWorld(model.FindBone(bone)).Translation;
        var fingers = Vector3.Normalize(At("middle_01_r") - At("hand_r"));
        var back = Vector3.Normalize(Vector3.Cross(fingers, At("index_01_r") - At("pinky_01_r")));
        Matrix4x4.Decompose(bind.BoneWorld(model.FindBone("hand_r")), out _, out var hand, out _);
        _palm = Quaternion.Normalize(Facing(new(-.35f, 0, 1), Vector3.UnitY) * Quaternion.Conjugate(Facing(fingers, back)) * hand);
    }

    /// <summary>How much of the pose is the vault. Outside its stretch of the street the run shows unchanged.</summary>
    public static float Weight(float past) => Ease((past - From) / .55f) * Ease((To - past) / .6f);

    public void Solve(Animator run, SkinPose pose, Vector3 feet, float yaw)
    {
        float past = Wall - feet.Z, weight = Weight(past);
        run.Evaluate(_local);
        // The motor's arc clears the bags. The figure itself is placed on the ground and lifted by the vault.
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw + PI);
        var ground = feet with { Y = 0 };
        var placement = Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(ground);

        var hips = _local[_pelvis];
        var parent = _pelvisParent < 0 ? Matrix4x4.Identity : Inverse(_parentInverse);
        var at = Vector3.Transform(hips.Translation, parent);
        var tilt = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Roll.Sample(past) * weight) *
            Quaternion.CreateFromAxisAngle(Vector3.UnitX, Pitch.Sample(past) * weight);
        at.Y = float.Lerp(at.Y, Hips.Sample(past), weight);
        _local[_pelvis] = hips with
        {
            Translation = Vector3.Transform(at, _parentInverse),
            Rotation = Quaternion.Normalize(Quaternion.Conjugate(_parentRotation) * tilt * _parentRotation * hips.Rotation)
        };

        Vector3 World(AnimationCurve[] path) => Vector3.Transform(new(path[0].Sample(past), path[1].Sample(past), path[2].Sample(past)), placement);
        float reach = Ease((past + 1.15f) / .5f), release = Ease((past + .2f) / .95f);
        // The planted hand is fixed to the wall instead of the courier. On release the target itself travels to the hip,
        // so the torso straightens with it instead of springing up.
        var plant = Vector3.Lerp(new(feet.X + .4f, Top + .075f, Wall - .12f), Vector3.Transform(new(-.4f, 1.02f, -.12f), placement), release);
        _ik.Solve(_local, pose, placement,
        [
            new(0, World(Lead)) { Weight = weight, Pole = Vector3.Transform(new(.35f, .35f, 1), turn) },
            new(1, World(Trail)) { Weight = weight, Pole = Vector3.Transform(new(.5f, .25f, 1), turn) },
            new(2, Vector3.Transform(new(.62f, 1.55f, .12f), placement)) { Weight = .75f * weight },
            new(3, plant) { Weight = reach * weight, Rotation = turn * _palm }
        ]);
    }

    private static Matrix4x4 Inverse(Matrix4x4 m) => Matrix4x4.Invert(m, out var inverse) ? inverse : Matrix4x4.Identity;

    private static Quaternion Facing(Vector3 forward, Vector3 up)
    {
        forward = Vector3.Normalize(forward);
        var side = Vector3.Normalize(Vector3.Cross(up, forward));
        up = Vector3.Cross(forward, side);
        return Quaternion.CreateFromRotationMatrix(new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, forward.X, forward.Y, forward.Z, 0, 0, 0, 0, 1));
    }

    private static AnimationCurve Curve(params (float At, float Value)[] keys)
    {
        // Smooth tangents through every key.
        return new([.. keys.Select((k, i) =>
        {
            var (a, b) = (keys[Math.Max(0, i - 1)], keys[Math.Min(keys.Length - 1, i + 1)]);
            return new CurveKey(k.At, k.Value, (b.Value - a.Value) / (b.At - a.At));
        })]);
    }

    private static float Ease(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
