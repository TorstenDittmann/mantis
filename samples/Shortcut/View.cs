using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the yard from scaled cubes, with the walkable surfaces on the ground and each porter's remaining route.</summary>
internal sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(.35f, 1, .45f));
    private static readonly CameraPose Camera = new(new(0, 17.5f, 14), new(0, 0, .2f), 41 * PI / 180);
    private readonly Mesh _ground = Cube(new(.36f, .4f, .3f, 1), 1);
    private readonly Mesh _stone = Cube(new(.62f, .58f, .52f, 1), .85f);
    private readonly Mesh _brick = Cube(new(.6f, .3f, .2f, 1), .9f);
    private readonly Mesh _timber = Cube(new(.42f, .28f, .17f, 1), .7f);
    private readonly Mesh _paint = Cube(Vector4.One, .8f);

    private static Mesh Cube(Vector4 color, float roughness) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(color, 0, roughness) };

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        var scene = new Scene
        {
            ViewProjection = Camera.ViewProjection(aspect, .1f, 80),
            ClearColor = new(.5f, .66f, .82f, 1),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, Sun, 26), new(Camera.Eye, 0), new(Sun, 1), default, new(0, 0, 0, 0)),
            SunShadows = new SunShadows { Distance = 40, Softness = .03f },
        };
        Box(scene, _ground, new(0, -.05f, 0), new(26, .1f, 20), Vector4.One);
        for (int i = 1; i < ProjectGame.Yard.Length; i++)
        {
            var solid = ProjectGame.Yard[i];
            Box(scene, i >= 8 ? _timber : _stone, solid.Center, solid.HalfSize * 2, Vector4.One);
        }
        if (!game.Breached) Box(scene, _brick, ProjectGame.Panel.Center, ProjectGame.Panel.HalfSize * 2, Vector4.One);
        else
            for (int i = 0; i < 14; i++) // Flat rubble that nobody has to step over.
                Add(scene, _brick, CreateScale(.28f, .05f, .16f) * CreateRotationY(i * 2.4f) *
                    CreateTranslation(Sin(i * 1.7f) * 1.1f, .03f, -3.8f + Cos(i * 2.9f) * 1.1f), Vector4.One);
        // The gate slides along the wall, so the opening is visible in both states.
        var gate = ProjectGame.Gate;
        Box(scene, _timber, gate.Center - new Vector3(.25f, 0, game.GateClosed ? 0 : 2.4f), gate.HalfSize * 2, Vector4.One);

        // The mesh: every surface that a porter can reach, as a tile with a gap around it.
        foreach (var s in game.Mesh.Surfaces)
        {
            if (s.Height > ProjectGame.DockHeight) continue;
            var size = s.Max - s.Min;
            var center = (s.Min + s.Max) / 2;
            Box(scene, _paint, new(center.X, s.Height + .012f, center.Y), new(Max(size.X - .06f, .02f), .01f, Max(size.Y - .06f, .02f)),
                new(.38f, .56f, .52f, 1));
        }

        foreach (var porter in game.Crew)
        {
            var agent = porter.Agent;
            var at = Vector3.Lerp(porter.Before, agent.Position, blend);
            var color = Hue(porter.Id);
            Box(scene, _paint, at + new Vector3(0, .65f, 0), new(.5f, 1.3f, .4f), color);
            Box(scene, _paint, at + new Vector3(0, 1.5f, 0), new(.34f), new(.85f, .66f, .5f, 1));
            if (porter.Carrying) Box(scene, _paint, at + new Vector3(0, 1.85f, 0), new(.7f, .34f, .5f), new(.86f, .78f, .58f, 1));
            if (agent.Path is not { } path) continue;
            // Draw from the agent to the end, through the corners that are still ahead.
            var from = at;
            foreach (var to in path.Points.Skip(Ahead(path, at)))
            {
                Line(scene, from + new Vector3(0, .05f, 0), to + new Vector3(0, .05f, 0), color);
                from = to;
            }
        }
        return scene;
    }

    // The first point after the segment closest to the agent.
    private static int Ahead(NavPath path, Vector3 at)
    {
        int best = 1;
        float closest = float.PositiveInfinity;
        for (int i = 1; i < path.Points.Count; i++)
        {
            Vector3 a = path.Points[i - 1], span = path.Points[i] - a;
            float t = span == Vector3.Zero ? 0 : Math.Clamp(Vector3.Dot(at - a, span) / span.LengthSquared(), 0, 1);
            float distance = Vector3.DistanceSquared(a + span * t, at);
            if (distance < closest) (closest, best) = (distance, i);
        }
        return best;
    }

    private static Vector4 Hue(int id) => (id % 6) switch
    {
        0 => new(.85f, .3f, .2f, 1), 1 => new(.95f, .7f, .15f, 1), 2 => new(.25f, .45f, .85f, 1),
        3 => new(.6f, .3f, .7f, 1), 4 => new(.2f, .65f, .35f, 1), _ => new(.95f, .95f, .9f, 1),
    };

    private static void Box(Scene scene, Mesh mesh, Vector3 center, Vector3 size, Vector4 color) =>
        Add(scene, mesh, CreateScale(size) * CreateTranslation(center), color);

    private void Line(Scene scene, Vector3 from, Vector3 to, Vector4 color)
    {
        var span = to - from;
        float length = span.Length();
        if (length < 1e-3f) return;
        float yaw = Atan2(span.X, span.Z), pitch = -Asin(Math.Clamp(span.Y / length, -1, 1));
        Add(scene, _paint, CreateScale(.07f, .03f, length) * CreateRotationX(pitch) * CreateRotationY(yaw) * CreateTranslation((from + to) / 2), color);
    }

    private static void Add(Scene scene, Mesh mesh, Matrix4x4 model, Vector4 color) =>
        scene.Batches.Add(new(mesh, [new Instance(model, color)]));
}
