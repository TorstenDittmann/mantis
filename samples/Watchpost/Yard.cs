using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// Draws the yard from scaled cubes. The guard's view cone, its line of sight to the intruder, the last
/// sighting and the heard noise are drawn too, so a capture shows what the guard perceives on that tick.
/// </summary>
internal sealed class Yard
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(.35f, 1, .45f));
    private static readonly CameraPose Camera = new(new(0, 15.5f, 14.5f), new(0, 0, -.4f), 41 * PI / 180);
    private readonly Mesh _ground = Cube(new(.36f, .4f, .3f, 1), 1);
    private readonly Mesh _stone = Cube(new(.62f, .58f, .52f, 1), .85f);
    private readonly Mesh _timber = Cube(new(.42f, .28f, .17f, 1), .7f);
    private readonly Mesh _guard = Cube(new(.16f, .24f, .5f, 1), .6f);
    private readonly Mesh _intruder = Cube(new(.55f, .14f, .12f, 1), .6f);
    private readonly Mesh _brass = Cube(new(.85f, .66f, .28f, 1), .35f, .9f);
    private readonly Mesh _signal = Cube(new(1, 1, 1, 1), .5f);

    private static Mesh Cube(Vector4 color, float roughness, float metallic = 0) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(color, metallic, roughness) };

    public Scene Draw(ProjectGame game, ProjectGame.Look look, float aspect)
    {
        var scene = new Scene
        {
            ViewProjection = Camera.ViewProjection(aspect, .1f, 80),
            ClearColor = new(.5f, .66f, .82f, 1),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, Sun, 24), new(Camera.Eye, 0), new(Sun, 1), default, new(0, 0, 0, 0)),
            SunShadows = new SunShadows { Distance = 40, Softness = .03f },
        };
        Box(scene, _ground, new(0, -.05f, 0), new(22, .1f, 18), Vector4.One);
        for (int i = 0; i < ProjectGame.Walls.Length; i++)
        {
            var wall = ProjectGame.Walls[i];
            Box(scene, i == ProjectGame.Walls.Length - 1 ? _timber : _stone, wall.Center, wall.HalfSize * 2, Vector4.One);
        }
        foreach (var point in ProjectGame.Route)
            Box(scene, _brass, new(point.X, .02f, point.Y), new(.4f, .04f, .4f), Vector4.One);

        // Guard: body, head and a visor on the side it faces.
        var guard = look.Guard;
        var forward = new Vector3(Sin(look.Yaw), 0, Cos(look.Yaw));
        var turn = CreateRotationY(look.Yaw);
        Add(scene, _guard, CreateScale(.6f, 1.4f, .6f) * turn * CreateTranslation(guard + new Vector3(0, .7f, 0)), Vector4.One);
        Add(scene, _guard, CreateScale(.42f) * turn * CreateTranslation(guard + new Vector3(0, 1.62f, 0)), Vector4.One);
        Add(scene, _signal, CreateScale(.34f, .1f, .08f) * CreateTranslation(0, 0, .22f) * turn *
            CreateTranslation(guard + new Vector3(0, 1.66f, 0)), new(.95f, .9f, .6f, 1));

        var intruder = look.Intruder;
        Box(scene, _intruder, intruder + new Vector3(0, .8f, 0), new(.5f, 1.6f, .5f), Vector4.One);

        // View cone edges on the ground.
        foreach (float side in new[] { -1f, 1f })
        {
            float angle = look.Yaw + side * ProjectGame.Cone.HalfAngle;
            Line(scene, guard + new Vector3(0, .03f, 0), guard + new Vector3(Sin(angle), 0, Cos(angle)) * ProjectGame.Cone.Range
                + new Vector3(0, .03f, 0), .06f, new(.95f, .9f, .6f, 1));
        }
        Line(scene, guard + new Vector3(0, .03f, 0), guard + forward * 1.2f + new Vector3(0, .03f, 0), .06f, new(.95f, .9f, .6f, 1));

        // Line of sight: green when seen, red up to the blocking wall, nothing when outside the cone.
        var eye = guard + Vector3.UnitY * ProjectGame.EyeHeight;
        var chest = intruder + Vector3.UnitY * ProjectGame.ChestHeight;
        if (game.Sight.Result == SightResult.Seen) Line(scene, eye, chest, .08f, new(.2f, .95f, .3f, 1));
        else if (game.Sight.Result == SightResult.Occluded) Line(scene, eye, look.SightPoint, .08f, new(.95f, .2f, .15f, 1));

        if (game.Memory.Known)
            Box(scene, _signal, look.LastSeen + new Vector3(0, .6f, 0), new(.12f, 1.2f, .12f), new(1, .8f, .1f, 1));
        if (game.LastNoise is { } noise)
            for (int i = 0; i < 12; i++)
            {
                float a = i * PI / 6;
                Box(scene, _signal, noise.Position with { Y = .05f } + new Vector3(Sin(a), 0, Cos(a)) * .7f,
                    new(.14f, .1f, .14f), new(.3f, .7f, 1, 1));
            }
        return scene;
    }

    private static void Box(Scene scene, Mesh mesh, Vector3 center, Vector3 size, Vector4 color) =>
        Add(scene, mesh, CreateScale(size) * CreateTranslation(center), color);

    private void Line(Scene scene, Vector3 from, Vector3 to, float width, Vector4 color)
    {
        var span = to - from;
        float length = span.Length();
        if (length < 1e-3f) return;
        float yaw = Atan2(span.X, span.Z), pitch = -Asin(Math.Clamp(span.Y / length, -1, 1));
        Add(scene, _signal, CreateScale(width, width, length) * CreateRotationX(pitch) * CreateRotationY(yaw) * CreateTranslation((from + to) / 2), color);
    }

    private static void Add(Scene scene, Mesh mesh, Matrix4x4 model, Vector4 color) =>
        scene.Batches.Add(new(mesh, [new Instance(model, color)]));
}
