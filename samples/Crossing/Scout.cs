using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A distance-driven gait. Poses are sampled directly, even after a seek or camera cut.</summary>
internal sealed partial class Scout(Assets models)
{
    private const float Stride = 2.80f;

    // From heel strike to toe-off, the sole moves back exactly as fast as the ground.
    private static readonly AnimationCurve Travel = new(
        new(0, -.318f, Stride), new(.275f, .452f, Stride), new(.401f, .62f),
        new(.59f, .403f, -2.25f), new(.77f, -.146f, -3.4f), new(.915f, -.42f), new(1, -.318f, Stride));
    private static readonly AnimationCurve Lift = new(
        new(0, 0), new(.268f, 0), new(.475f, .32f), new(.64f, .194f, -.98f),
        new(.79f, .117f, -.38f), new(.91f, .066f, -1.1f), new(1, 0));
    private static readonly AnimationCurve Pitch = new(
        new(0, .162f, -4), new(.051f, 0), new(.166f, 0), new(.269f, -.55f, -9),
        new(.464f, -1.88f), new(.632f, -1.37f, 5), new(.824f, -.11f, 6),
        new(.935f, .28f), new(1, .162f, -4));

    public void Draw(Shapes s, Vector3 feet, float yaw, float speed, float distance, float seconds, float airborne, float duck)
    {
        var parent = s.Transform;
        var root = Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(feet) * parent;
        float run = Math.Clamp(speed / 4.1f, 0, 1);
        float phase = distance / Stride;
        float cycle = phase * MathF.Tau;
        float breath = MathF.Sin(seconds * 3.46f);
        float swing = MathF.Cos(cycle + .33f) * run;
        float impact = MathF.Sin(cycle * 2) * run;
        float height = .926f - run * .052f - .033f * impact - .278f * duck + .004f * breath;
        var pelvis = new JointPose(
            new(.029f * run * MathF.Cos(cycle - .6f), height, .070f * duck),
            Quaternion.CreateFromYawPitchRoll(.151f * swing, -.066f * run, -.045f * swing));
        var spine = pelvis.Child(new(0, .085f, 0),
            -.316f * swing + .11f * duck, -.156f * run - .037f * impact - .56f * duck - .13f * airborne,
            .097f * swing - .055f * duck);
        var neck = spine.Child(new(0, .515f + .004f * breath, 0));
        var gaze = neck.Child(new(0, .019f, -.017f),
            .145f * swing + .20f * MathF.Sin(2.7f * seconds) + .34f * duck,
            .130f * run + .27f * duck + .037f * breath + .065f * airborne,
            -.041f * swing - .111f * duck);

        s.Transform = spine.Matrix * root;
        s.Add(models.Mesh("jacket"), Matrix4x4.Identity);
        s.Transform = pelvis.Matrix * root;
        s.Add(models.Mesh("webbing"), Matrix4x4.Identity);
        s.Transform = gaze.Matrix * root;
        Portrait(s, seconds);
        for (int side = -1; side <= 1; side += 2)
        {
            float step = phase + (side == 1 ? 0 : .5f);
            Leg(s, root, pelvis, side, step - MathF.Floor(step), run, airborne, duck);
            Arm(s, root, spine, side, run, swing, airborne, duck, breath);
        }

        float jostle = MathF.Sin(2 * cycle - .78f) * run;
        var pack = spine.Child(new(0, .264f - .015f * jostle, .217f),
            .044f * swing, .046f * jostle, .043f * swing);
        s.Transform = pack.Matrix * root;
        s.Add(models.Mesh("rucksack"), Matrix4x4.Identity);
        s.Transform = pack.Child(new(.035f, .045f, .17f), -.06f, .059f * jostle, -.48f + .02f * swing).Matrix * root;
        s.Add(models.Mesh("sling"), Matrix4x4.Identity);
        Scarf(s, root, neck, run, seconds, swing, airborne);
        s.Transform = parent;
    }

    // Each joint owns one flattened mesh, mirrored in local X on the left side.
    private void Leg(Shapes s, Matrix4x4 root, JointPose pelvis, int side,
        float t, float run, float jump, float duck)
    {
        var hip = pelvis.Child(new(.091f * side, 0, 0)).Position;
        float angle = float.Lerp(Pitch.Sample(t) * run, side > 0 ? -.59f : -1.47f, jump);
        float pivot = angle > 0 ? .073f : -.198f;
        float x = side * float.Lerp(.145f + .061f * duck, .075f, run);
        float y = .084f * MathF.Cos(angle) + pivot * MathF.Sin(angle) + Lift.Sample(t) * run;
        float z = float.Lerp(-side * (.073f + .109f * duck), Travel.Sample(t), run)
            + pivot * (1 - MathF.Cos(angle)) + .084f * MathF.Sin(angle);
        var goal = Vector3.Lerp(new(x, y, z), side > 0 ? new(.159f, .599f, -.344f) : new(-.136f, .436f, .513f), jump);
        var ik = TwoBonePose.Solve(hip, goal, new(side * (.10f + duck * .37f), 0, -1), .433f, .428f);
        s.Transform = Limb(hip, ik.Joint) * root;
        s.Add(models.Mesh("thigh"), Matrix4x4.CreateScale(side, 1, 1));
        s.Transform = Limb(ik.Joint, ik.End) * root;
        s.Add(models.Mesh("gaiter"), Matrix4x4.CreateScale(side, 1, 1));
        s.Transform = Matrix4x4.CreateFromYawPitchRoll(-.075f * side, angle, 0)
            * Matrix4x4.CreateTranslation(ik.End) * root;
        s.Add(models.Mesh("boot"), Matrix4x4.Identity);
    }

    private static Matrix4x4 Limb(Vector3 start, Vector3 end)
    {
        var up = Vector3.Normalize(start - end);
        return Matrix4x4.CreateWorld(start, Vector3.Cross(up, Vector3.UnitX), up);
    }

    private void Arm(Shapes s, Matrix4x4 root, JointPose spine, int side,
        float run, float swing, float jump, float duck, float breath)
    {
        float stride = -side * swing;
        float lift = -.087f - .092f * run + stride * .9f + .044f * breath;
        lift = float.Lerp(lift, side > 0 ? -1.24f : .56f, jump);
        lift = float.Lerp(lift, side > 0 ? .56f : 1.65f, duck);
        var shoulder = spine.Child(new(.205f * side, .441f, -.003f),
            side * .16f, lift, side * (.167f + .184f * run - .068f * stride + .4f * jump + .21f * duck));
        float flex = .345f + 1.36f * run + .071f * stride + .046f * breath;
        var elbow = shoulder.Child(new(0, -.331f, 0), side * .241f,
            float.Lerp(flex, side > 0 ? 1.31f : 1.97f, duck), -.13f * side);
        var hand = elbow.Child(new(0, -.263f, 0), -.094f * side, -.117f);
        s.Transform = shoulder.Matrix * root;
        s.Add(models.Mesh("sleeve"), Matrix4x4.CreateScale(side, 1, 1));
        s.Transform = elbow.Matrix * root;
        s.Add(models.Mesh("forearm"), Matrix4x4.CreateScale(side, 1, 1));
        s.Transform = hand.Matrix * root;
        s.Add(models.Mesh("glove"), Matrix4x4.CreateScale(side, 1, 1));
    }
}
