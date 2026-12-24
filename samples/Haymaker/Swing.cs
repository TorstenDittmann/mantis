using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Mannequin;

namespace MantisProject;

/// <summary>One two-handed cut from the right shoulder to the left hip, as poses at ticks of the fighter's own clock.</summary>
internal static class Swing
{
    public const int Strike = 30, Contact = 37, Follow = 46, Rest = 66, Lift = 82, Length = 104;
    public const float Blade = 1.02f;

    /// <summary>Hands in the chest's frame, the blade's direction in the rig's, and how the body stands behind them.</summary>
    private readonly record struct Pose(Vector3 Grip, Vector3 Blade, float Twist, float Bend, float Hip, float Step);

    private static readonly Pose
        Ready = new(new(-.08f, -.02f, .33f), new(.05f, .8f, .6f), -.1f, .04f, .84f, 0),
        Back = new(new(-.2f, .34f, .1f), new(-.45f, .75f, -.5f), -.75f, -.08f, .80f, -.05f),
        Hit = new(new(-.02f, .19f, .43f), new(.08f, .1f, 1), .12f, .16f, .76f, .3f),
        Down = new(new(.2f, -.2f, .3f), new(.93f, -.42f, .1f), .75f, .26f, .74f, .33f),
        // Up and over the straw on the way back.
        Over = new(new(.12f, .08f, .34f), new(.55f, .82f, .1f), .35f, .1f, .8f, .15f);

    /// <summary>
    /// The pose at a moment of the swing. A plain swing moves at one speed. An eased one gathers itself, lashes out and
    /// settles, and passes the straw on the same tick.
    /// </summary>
    public static void At(double at, bool eased, Bone[] bones, Bone[] local)
    {
        float t = (float)at;
        var pose = t <= 0 || t >= Length ? Ready
            : t < Strike ? Mix(Ready, Back, eased ? Easing.OutCubic(t / Strike) : t / Strike)
            : t < Contact ? Mix(Back, Hit, eased ? Easing.InCubic(Easing.Progress(Strike, Contact, t)) : Easing.Progress(Strike, Contact, t))
            : t < Follow ? Mix(Hit, Down, eased ? Easing.OutCubic(Easing.Progress(Contact, Follow, t)) : Easing.Progress(Contact, Follow, t))
            : t < Rest ? Down
            : t < Lift ? Mix(Down, Over, eased ? Easing.InQuad(Easing.Progress(Rest, Lift, t)) : Easing.Progress(Rest, Lift, t))
            : Mix(Over, Ready, eased ? Easing.OutQuad(Easing.Progress(Lift, Length, t)) : Easing.Progress(Lift, Length, t));
        var lean = Quaternion.CreateFromYawPitchRoll(pose.Twist, pose.Bend, 0);
        // The hands turn with the chest, and the blade keeps its direction in the world.
        var blade = Quaternion.Concatenate(Point(Vector3.Normalize(pose.Blade)), Quaternion.Conjugate(lean));
        var second = pose.Grip + Vector3.Transform(new(0, 0, -.13f), blade);
        Solve(bones, new(new(0, pose.Hip, pose.Step * .5f), lean, new(.14f, Ankle, .06f + pose.Step), new(-.13f, Ankle, -.12f),
            pose.Grip, blade, second, 0) { FootR = new(-.5f, 0) }, local);
    }

    private static Pose Mix(in Pose a, in Pose b, float t) => new(Vector3.Lerp(a.Grip, b.Grip, t), Vector3.Normalize(Vector3.Lerp(a.Blade, b.Blade, t)),
        float.Lerp(a.Twist, b.Twist, t), float.Lerp(a.Bend, b.Bend, t), float.Lerp(a.Hip, b.Hip, t), float.Lerp(a.Step, b.Step, t));

    // Turns +Z along the blade, with the edge in the plane of the cut.
    private static Quaternion Point(Vector3 way)
    {
        var x = Vector3.Normalize(Vector3.Cross(new(-.75f, .65f, 0), way));
        var y = Vector3.Cross(way, x);
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, way.X, way.Y, way.Z, 0, 0, 0, 0, 1)));
    }
}
