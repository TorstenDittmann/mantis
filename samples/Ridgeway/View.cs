using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the ground with its materials, the wall, the two places and the courier with its route.</summary>
internal sealed class View : IDisposable
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.35f, .75f, .6f));
    private static readonly Vector3 Sky = new(.52f, .68f, .84f);
    private readonly TerrainGeometry _ground;
    private readonly TerrainFoliage _plants;
    private readonly VoxelGeometry _wall;
    private readonly Terrain _land;
    private readonly Mesh _box = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .85f) };

    public View(ProjectGame game)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _land = game.Terrain;
        if (Timing.Has("wide"))
        {
            _land = new(ProjectGame.WideHeight, capacity: 1024);
            _land.Stream(new(30, 5), 330);
        }
        _plants = Plants.Create(game, assets, _land);
        _ground = new(_land)
        {
            Materials = game.Materials,
            Shading = Timing.Has("flatground") ? null : assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))
                .With("turf", GroundTextures.Turf).With("stone", GroundTextures.Stone).With("earth", GroundTextures.Earth),
        };
        _wall = new(game.Voxels, id => id == 1 ? new(.62f, .42f, .3f, 1) : new(.52f, .33f, .24f, 1));
    }

    public void Dispose()
    {
        _ground.Dispose();
        _plants.Dispose();
        _wall.Dispose();
    }

    public Scene Draw(ProjectGame game, float blend, float aspect, float seconds, WindField wind)
    {
        var feet = game.Feet(blend);
        var target = feet + new Vector3(7, 1, -2);
        var eye = target + new Vector3(-30, 32, 17);
        // Stay above the hills between the camera and the courier.
        if (Timing.Has("low"))
        {
            eye = feet + new Vector3(-7, 3, 1);
            target = feet + new Vector3(10, 1.8f, .4f);
        }
        eye.Y = Max(eye.Y, game.Terrain.Height(eye.X, eye.Z) + (Timing.Has("low") ? 1.7f : 6));
        var scene = new Scene
        {
            ViewProjection = new CameraPose(eye, target, 42 * PI / 180).ViewProjection(aspect, .5f, 260),
            ClearColor = new(Sky, 1),
            Lighting = new(Lighting.DirectionalShadow(target, Sun, 60), new(eye, seconds), new(Sun, 1), new(Sky, .016f), default),
            SunShadows = Timing.Has("noshadows") ? null : new SunShadows { Distance = Timing.Value("sundistance", 120) },
            Wind = Timing.Has("still") ? null : wind,
            PlantContacts = game.Pressed.At(feet, blend),
        };
        if (!Timing.Has("noground")) _ground.AppendVisible(scene, (int)(1080 * aspect), 1080);
        _plants.Append(scene);
        _wall.AppendVisible(scene);

        Hut(scene, game.Place(false), new(.75f, .3f, .2f, 1));
        Hut(scene, game.Place(true), new(.2f, .4f, .7f, 1));
        Box(scene, feet + new Vector3(0, .8f, 0), new(1, 1.6f, 1), new(.9f, .75f, .2f, 1));
        Box(scene, feet + new Vector3(0, 1.95f, 0), new(.6f), new(.85f, .66f, .5f, 1));
        if (game.Outbound) Box(scene, feet + new Vector3(-.65f, 1.1f, 0), new(.4f, .8f, .8f), new(.45f, .28f, .16f, 1));

        // The rest of the route as markers on the ground.
        if (game.Courier.Path is { } path)
        {
            float next = Travelled(path, feet) + 1.5f, passed = 0;
            for (int i = 1; i < path.Points.Count; i++)
            {
                Vector2 a = new(path.Points[i - 1].X, path.Points[i - 1].Z), b = new(path.Points[i].X, path.Points[i].Z);
                float length = Vector2.Distance(a, b);
                for (; next < passed + length; next += 1.5f)
                {
                    var p = Vector2.Lerp(a, b, (next - passed) / length);
                    if (game.Terrain.FindSurface(p.X, p.Y, out float height, out _))
                        Box(scene, new(p.X, height + .1f, p.Y), new(.35f, .12f, .35f), new(1, .93f, .7f, 1));
                }
                passed += length;
            }
        }
        return scene;
    }

    // How far along its route the courier is.
    private static float Travelled(NavPath path, Vector3 feet)
    {
        float best = float.PositiveInfinity, at = 0, passed = 0;
        for (int i = 1; i < path.Points.Count; i++)
        {
            Vector2 a = new(path.Points[i - 1].X, path.Points[i - 1].Z), b = new(path.Points[i].X, path.Points[i].Z), p = new(feet.X, feet.Z);
            float length = Vector2.Distance(a, b);
            float t = length == 0 ? 0 : Math.Clamp(Vector2.Dot(p - a, b - a) / (length * length), 0, 1);
            float distance = Vector2.Distance(Vector2.Lerp(a, b, t), p);
            if (distance < best) (best, at) = (distance, passed + t * length);
            passed += length;
        }
        return at;
    }

    private void Hut(Scene scene, Vector3 at, Vector4 roof)
    {
        // Beside the goal, so the courier can stand on it.
        at += new Vector3(-1, 0, -5);
        Box(scene, at + new Vector3(0, .8f, 0), new(4, 4, 3.4f), new(.75f, .7f, .6f, 1));
        Box(scene, at + new Vector3(0, 3.1f, 0), new(4.8f, .7f, 4.2f), roof);
    }

    private void Box(Scene scene, Vector3 center, Vector3 size, Vector4 color) =>
        scene.Batches.Add(new(_box, [new Instance(CreateScale(size) * CreateTranslation(center), color)]));
}
