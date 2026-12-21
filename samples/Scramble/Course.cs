using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Stairs, a ramp, rubble, a ladder against a wall and a valve wheel on a sliding bracket.</summary>
public static class Course
{
    public const float Wall = 12, Top = 3.8f, WheelZ = Wall + 2.55f, Rim = .2f;
    public static readonly Ladder Ladder = new(new(0, .3f, Wall - .12f), -Vector3.UnitZ, .28f, 13);
    public static readonly PhysicsBox[] Solids = Build();
    // Down from the landing at .72 to the ground.
    public static readonly WalkRamp[] Ramps = [new(new(-1, 4.6f), new(1, 6.8f), .72f, new(0, -.72f / 2.2f))];

    private static PhysicsBox[] Build()
    {
        var boxes = new List<PhysicsBox> { PhysicsBox.FromBounds(new(-6, -1, -4), new(6, 0, Wall)) };
        void Add(float x0, float x1, float top, float z0, float z1) => boxes.Add(PhysicsBox.FromBounds(new(x0, 0, z0), new(x1, top, z1)));
        for (int i = 0; i < 4; i++) Add(-1, 1, .18f * (i + 1), 2 + .34f * i, i == 3 ? 4.6f : 2.34f + .34f * i);
        // Rubble with different heights under the left and right foot.
        float[] left = [.07f, .15f, .05f, .18f, .1f, .04f], right = [.12f, .04f, .16f, .08f, .19f, .09f];
        for (int i = 0; i < 6; i++)
        {
            Add(0, .8f, left[i], 7.4f + .42f * i, 7.82f + .42f * i);
            Add(-.8f, 0, right[i], 7.3f + .42f * i, 7.72f + .42f * i);
        }
        boxes.Add(PhysicsBox.FromBounds(new(-6, 0, Wall), new(6, Top, Wall + 8)));
        return [.. boxes];
    }

    public static bool Ground(Vector3 point, float up, float down, out GroundHit hit) =>
        Physics3D.FindGround(point, up, down, Solids, [], Ramps, out hit);
}

internal sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new Vector3(.55f, .8f, -.5f));
    private readonly SkinPose _pose;
    private readonly Scene _scene = new() { ClearColor = new(.60f, .68f, .74f, 1) };
    private readonly Mesh _wheel;
    private readonly int _fixed;

    public View(SkinnedModel rig)
    {
        _pose = rig.CreatePose();
        var land = new Shape();
        for (int i = 0; i < Course.Solids.Length; i++)
        {
            var b = Course.Solids[i];
            float tone = i == 0 ? .40f : .50f + .05f * (i % 3);
            land.Box(b.Min, b.Max, new(tone, tone * .95f, tone * .86f, 1));
        }
        foreach (var r in Course.Ramps)
        {
            float end = r.BaseHeight + (r.Max.Y - r.Min.Y) * r.Gradient.Y;
            land.Quad(new(r.Min.X, r.BaseHeight, r.Min.Y), new(r.Min.X, end, r.Max.Y), new(r.Max.X, end, r.Max.Y),
                new(r.Max.X, r.BaseHeight, r.Min.Y), new(.46f, .42f, .34f, 1));
        }
        var iron = new Vector4(.17f, .19f, .21f, 1);
        var ladder = Course.Ladder;
        for (int i = 0; i < ladder.Rungs; i++)
        {
            var at = ladder.FirstRung + Vector3.UnitY * (ladder.Spacing * i);
            land.Box(at - new Vector3(.27f, .015f, .015f), at + new Vector3(.27f, .015f, .015f), new(.80f, .62f, .18f, 1));
        }
        foreach (float x in new[] { -.29f, .29f }) land.Box(new(x - .02f, 0, Course.Wall - .145f), new(x + .02f, Course.Top - .05f, Course.Wall - .095f), iron);
        _scene.Batches.Add(new(land.Mesh(.85f), [new(Matrix4x4.Identity, Vector4.One)]));
        var wheel = new Shape();
        for (int i = 0; i < 16; i++)
        {
            float a = Tau * i / 16;
            var p = new Vector3(Cos(a), Sin(a), 0) * Course.Rim;
            wheel.Box(p - new Vector3(.034f, .034f, .016f), p + new Vector3(.034f, .034f, .016f), new(.70f, .13f, .10f, 1));
        }
        wheel.Box(new(-Course.Rim, -.015f, -.012f), new(Course.Rim, .015f, .012f), iron);
        wheel.Box(new(-.015f, -Course.Rim, -.012f), new(.015f, Course.Rim, .012f), iron);
        wheel.Box(new(-.03f, -.03f, 0), new(.03f, .03f, 1.2f), iron);
        _wheel = wheel.Mesh(.5f);
        _fixed = _scene.Batches.Count;
    }

    public Scene Draw(ReadOnlySpan<Bone> animated, BodyIk ik, ReadOnlySpan<IkGoal> goals, Matrix4x4 placement, JointPose wheel, float aspect)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        var at = placement.Translation;
        var focus = at + new Vector3(0, .95f, .15f);
        var eye = focus + new Vector3(3.1f, .55f, -1.7f);
        _scene.ViewProjection = new CameraPose(eye, focus, .72f).ViewProjection(aspect, .05f, 60);
        _scene.Lighting = new(Lighting.DirectionalShadow(focus with { Y = at.Y + .5f }, Sun, 5), new(eye, 0), new(Sun, 1), default, default);
        ik.Solve(animated, _pose, placement, goals);
        _pose.AddTo(_scene, placement, Vector4.One);
        _scene.Batches.Add(new(_wheel, [new(wheel.Matrix, Vector4.One)]));
        return _scene;
    }
}
