using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Six stairs up to a wide landing. The character's boxes and the rigid bodies share one list.</summary>
public static class Course
{
    public const float FirstStair = 2, Tread = .32f, Rise = .17f, Radius = .16f, End = 8.6f;
    public const int Stairs = 6;
    public static readonly PhysicsBox[] Solids = Build();

    private static PhysicsBox[] Build()
    {
        var boxes = new List<PhysicsBox> { PhysicsBox.FromBounds(new(-20, -1, -20), new(20, 0, 24)) };
        for (int i = 0; i < Stairs; i++)
        {
            float z = FirstStair + Tread * i;
            bool landing = i == Stairs - 1;
            float half = landing ? 3.4f : 1.6f;
            boxes.Add(PhysicsBox.FromBounds(new(-half, 0, z), new(half, Rise * (i + 1), landing ? 12 : z + Tread)));
        }
        return [.. boxes];
    }

    public static bool Ground(Vector3 point, float up, float down, out GroundHit hit) =>
        Physics3D.FindGround(point, up, down, Solids, [], [], out hit);
}

internal sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new Vector3(.6f, .8f, -.25f));
    private readonly SkinPose _pose;
    private readonly Scene _scene = new() { ClearColor = new(.60f, .68f, .74f, 1) };
    private readonly Mesh _ball;
    private readonly int _fixed;

    public View(SkinnedModel rig)
    {
        _pose = rig.CreatePose();
        var land = new Shape();
        for (int i = 0; i < Course.Solids.Length; i++)
        {
            var b = Course.Solids[i];
            float tone = i == 0 ? .40f : .50f + .06f * (i % 2);
            land.Box(b.Min, b.Max, new(tone, tone * .95f, tone * .86f, 1));
        }
        _scene.Batches.Add(new(land.Mesh(.85f), [new(Matrix4x4.Identity, Vector4.One)]));
        var ball = new Shape();
        ball.Sphere(Course.Radius, new(.70f, .13f, .10f, 1), new(.86f, .80f, .68f, 1));
        _ball = ball.Mesh(.4f);
        _fixed = _scene.Batches.Count;
    }

    public Scene Draw(BodyIk ik, ReadOnlySpan<Bone> shown, Matrix4x4 placement, IEnumerable<JointPose> balls, Vector3 focus, float aspect)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        var eye = focus + new Vector3(3.9f, 1.1f, -1.5f);
        _scene.ViewProjection = new CameraPose(eye, focus, .72f).ViewProjection(aspect, .05f, 60);
        _scene.Lighting = new(Lighting.DirectionalShadow(focus, Sun, 5), new(eye, 0), new(Sun, 1), default, default);
        // The shown pose already includes the feet. A solve without goals only deforms it.
        ik.Solve(shown, _pose, placement, []);
        _pose.AddTo(_scene, placement, Vector4.One);
        Instance[] instances = [.. balls.Select(b => new Instance(b.Matrix, Vector4.One))];
        if (instances.Length > 0) _scene.Batches.Add(new(_ball, instances));
        return _scene;
    }
}
