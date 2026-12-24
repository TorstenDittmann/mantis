using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>How one of the four planes looks: ready, stripped for the pass, seen from inside in the air, broken by the storm on its left side or on its nose, or under snow.</summary>
internal enum PlaneLook { Whole, Light, Flown, WreckLeft, WreckNose, Buried }

/// <summary>
/// The planes as things that stand, lie or fly. In a plane's own frame the origin is the middle of its weight, forward is -Z and up is Y, in metres. The skis
/// stand 2.35 below. The cabin is 2 wide (X -1 to 1), 1.95 high (floor -.95) and 6.5 long (Z -2.9 to 3.6), with its door on the left at Z 1.6 to 2.8.
/// </summary>
internal static class Planes
{
    // Grey boxes from corner to corner, until the metal is there.
    private static readonly (Vector3 Low, Vector3 High, float Shade)[] Hull =
    [
        (new(-1.1f, -1.05f, -2.9f), new(1.1f, -.95f, 3.6f), .30f), (new(-1.1f, 1.0f, -3.2f), new(1.1f, 1.1f, 3.6f), .36f), // Floor and roof.
        (new(-1.1f, -.95f, -2.9f), new(-1.0f, 0, 1.6f), .36f), (new(-1.1f, .62f, -2.9f), new(-1.0f, 1, 1.6f), .36f), (new(-1.1f, -.95f, 2.8f), new(-1.0f, 1, 3.6f), .36f), (new(1.0f, -.95f, -2.9f), new(1.1f, 0, 3.6f), .36f), (new(1.0f, .62f, -2.9f), new(1.1f, 1, 3.6f), .36f), // Walls with a band of windows.
        (new(-.7f, -.6f, 3.6f), new(.7f, .95f, 7.2f), .36f), (new(-.35f, 0, 7.2f), new(.35f, .8f, 9.6f), .36f), (new(-.06f, .6f, 7.6f), new(.06f, 2.9f, 9.8f), .4f), (new(-4.2f, .55f, 7.9f), new(4.2f, .66f, 9.7f), .4f), // Tail.
        (new(-13.5f, 1.1f, -3.1f), new(13.5f, 1.45f, .7f), .4f), // The wing.
        (new(-1.05f, -1.05f, -5.4f), new(1.05f, -.6f, -2.9f), .3f), (new(-1.05f, -.6f, -5.4f), new(-1.0f, .25f, -2.9f), .34f), (new(1.0f, -.6f, -5.4f), new(1.05f, .25f, -2.9f), .34f), (new(-.8f, -.75f, -6.6f), new(.8f, .12f, -5.3f), .34f), // Cockpit and nose.
        (new(-1.04f, .25f, -5.32f), new(-.98f, 1.05f, -5.24f), .2f), (new(.98f, .25f, -5.32f), new(1.04f, 1.05f, -5.24f), .2f), (new(-.03f, .15f, -5.36f), new(.03f, 1.05f, -5.28f), .2f), (new(-1.05f, .25f, -4.0f), new(-1.0f, 1.05f, -3.9f), .2f), (new(1.0f, .25f, -4.0f), new(1.05f, 1.05f, -3.9f), .2f), (new(-1, -.2f, -5.2f), new(1, .2f, -5.05f), .12f), // Window posts and the board.
        (new(-.55f, -.55f, -7.5f), new(.55f, .55f, -6.6f), .2f), (new(-4.7f, -.5f, -4.0f), new(-3.7f, .5f, -1.4f), .24f), (new(3.7f, -.5f, -4.0f), new(4.7f, .5f, -1.4f), .24f), // Engines.
        (new(-4.3f, .5f, -2.6f), new(-4.1f, 1.1f, -1.6f), .3f), (new(4.1f, .5f, -2.6f), new(4.3f, 1.1f, -1.6f), .3f),
        (new(-2.45f, -2.35f, -2.8f), new(-1.75f, -2.25f, .7f), .3f), (new(1.75f, -2.35f, -2.8f), new(2.45f, -2.25f, .7f), .3f), (new(-2.15f, -2.25f, -1.2f), new(-2.05f, 1.1f, -1.0f), .2f), (new(2.05f, -2.25f, -1.2f), new(2.15f, 1.1f, -1.0f), .2f), (new(-.1f, -1.25f, 7.2f), new(.1f, 0, 8.0f), .2f), // Skis.
    ];
    /// <summary>The middle of each propeller: nose, left, right.</summary>
    public static readonly Vector3[] Propellers = [new(0, 0, -7.62f), new(-4.2f, 0, -4.12f), new(4.2f, 0, -4.12f)];
    private static readonly Mesh Block = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, .4f, .5f) };

    /// <summary>Draw one at a transform.</summary>
    /// <param name="turns">How often each propeller has turned, or null for a plane that stands.</param>
    public static void Draw(Scene scene, Matrix4x4 at, PlaneLook look, double[]? turns = null)
    {
        var parts = new List<Instance>(); foreach (var (low, high, shade) in Hull) { if (look == PlaneLook.WreckLeft && high.X < -1.7f || look == PlaneLook.WreckNose && high.Z < -5.4f) continue; parts.Add(new(Matrix4x4.CreateScale(high - low) * Matrix4x4.CreateTranslation((low + high) / 2) * at, new(shade, shade * 1.02f, shade * 1.06f, 1))); }
        for (int i = 0; i < 3; i++) if (look != PlaneLook.WreckNose || i > 0) for (int b = 0; b < 2; b++) parts.Add(new(Matrix4x4.CreateScale(2.9f, .22f, .05f) * Matrix4x4.CreateRotationZ((float)((turns?[i] ?? .1 + i * .13) * Math.Tau % Math.Tau)) * Matrix4x4.CreateTranslation(Propellers[i]) * at, new(.12f, .10f, .08f, 1)));
        scene.Batches.Add(new(Block, [.. parts]) { Id = "plane" });
    }

    /// <summary>A transform for a plane that stands on snow at a point between its skis, its nose to a side.</summary>
    /// <param name="yaw">Radians to the right of north.</param>
    public static Matrix4x4 Standing(Vector3 snow, float yaw) => Matrix4x4.CreateRotationX(Plane.Standing) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(snow + new Vector3(0, 2.35f, 0));

    /// <summary>The solids of a plane that stands or lies on the snow, for bodies to bump into. Inside it is open.</summary>
    public static void Lay(Level level, Vector3 snow, float yaw, PlaneLook look)
    {
        var turn = Exact.Mul(Exact.Turn(Vector3.UnitY, -yaw), Exact.Turn(Vector3.UnitX, Plane.Standing)); var middle = snow + new Vector3(0, 2.35f, 0);
        foreach (var (low, high, _) in Hull) { if (look == PlaneLook.WreckLeft && high.X < -1.7f || look == PlaneLook.WreckNose && high.Z < -5.4f) continue; var half = Exact.Scale(high - low, .5f); level.Solid([RigidShape.Box(half)], middle + Exact.Rotate(Exact.Scale(low + high, .5f), turn), turn, Stuff.Metal); }
    }
}
