using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A straight beach with the sea at positive X, a river that runs into it between rocks, a floating crate, a boat under
// power and a stone that falls into the water at tick 60. Frame fields: view, tick, tide in hundredths and options.
// Option 1 leaves out the water. View 6 has a river of its own that widens from 3 to 12 units.
internal static partial class Program
{
    private const float Shore = -20;
    private static readonly ConvexHull Hull = ConvexHull.FromPoints(
    [
        new(1.6f, .3f, 0), new(1, .3f, .5f), new(1, .3f, -.5f), new(-1.4f, .3f, .55f), new(-1.4f, .3f, -.55f),
        new(1, -.25f, 0), new(-1.4f, -.25f, .35f), new(-1.4f, -.25f, -.35f)
    ]);
    private static readonly TerrainPath Path = new([new(-60, 4, Shore), new(-34, 2.2f, Shore), new(-24, .6f, Shore), new(20, -2.4f, Shore)], 8, 5, 1.4f);
    private static readonly WaterBed Bed = new(new(-64, -64), 128, Ground, 257);
    private static readonly DaySky Sky = new(new DaySkySettings { Latitude = 30 });
    private static readonly Batch Land = Mesh(Ground);
    private static readonly TerrainPath Widening = new([new(-30, 2, 0), new(-12, 1.6f, 0), new(12, 1, 0), new(30, .6f, 0)], [3, 3, 12, 12], 4, 1.2f);
    private static readonly River Wide = new(Widening, 1.5f);

    private static float Ground(float x, float z) => Path.Shape(x, z, x < 0 ? MathF.Min(-.12f * x, 3.4f) : MathF.Max(-.16f * x, -4.5f));

    private static float Meadow(float x, float z) => Widening.Shape(x, z, 1.6f - x / 40);

    private sealed class World
    {
        public readonly RigidWorld Bodies = new();
        public readonly Water Water;
        public readonly Buoyancy Floats;
        public readonly WaterGeometry Drawn;
        public readonly int Crate, Boat, Stone;
        public readonly float Tide;

        public World(float tide)
        {
            Tide = tide;
            Water = new(tide, new WaterWaves(new(-1, .3f), 13, .45f), Bed, new River(Path, 2.2f, .3f, [new(-28, Shore + 1.4f, .7f)])) { Ripples = new(128) { Focus = new(14, 0) } };
            Floats = new(Bodies, Water);
            Crate = Bodies.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f), density: .4f)], new(12, tide + .3f, -3));
            Boat = Bodies.Add(RigidMotion.Dynamic, [RigidShape.Convex(Hull, density: .35f)], new(10, tide + .1f, 3));
            Stone = Bodies.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f, density: 2.5f)], new(17, tide + 6, 0));
            Bodies.AddTerrain(new Terrain(Ground, 1));
            Drawn = new(Water);
        }

        public void Step()
        {
            Water.Step();
            Floats.Step();
            var boat = Bodies[Boat];
            var bow = Vector3.Transform(Vector3.UnitX, boat.Orientation);
            Bodies.ApplyForce(Boat, new Vector3(bow.X, 0, bow.Z) * 1.1f, boat.Position - bow * 1.4f - new Vector3(0, .2f, 0));
            Bodies.Step();
        }
    }

    private static Batch Mesh(Func<float, float, float> ground)
    {
        const int side = 257;
        var vertices = new Vertex[side * side];
        var indices = new uint[(side - 1) * (side - 1) * 6];
        for (int z = 0, v = 0, i = 0; z < side; z++)
            for (int x = 0; x < side; x++, v++)
            {
                float px = -64 + x * .5f, pz = -64 + z * .5f;
                var normal = Vector3.Normalize(new(ground(px - .5f, pz) - ground(px + .5f, pz), 1, ground(px, pz - .5f) - ground(px, pz + .5f)));
                vertices[v] = new(new(px, ground(px, pz), pz), normal, Vector4.One, default);
                if (x == side - 1 || z == side - 1) continue;
                uint a = (uint)v, b = a + 1, c = a + side, d = c + 1;
                foreach (uint index in (ReadOnlySpan<uint>)[a, c, b, b, c, d]) indices[i++] = index;
            }
        return new(new(vertices, indices) { Material = new PbrMaterial(new(.36f, .29f, .19f, 1), 0, .9f) }, [new(Matrix4x4.Identity, Vector4.One)]);
    }

    private static Scene Build(World world, float aspect, int view, float blend, bool wet)
    {
        float level = world.Water.LevelAt(blend);
        var (eye, target) = view switch
        {
            0 => (new Vector3(3, 14, 9), new Vector3(3, 0, 0)),                     // The shore from above.
            1 => (new Vector3(22, level - 2.6f, 6), new Vector3(22.2f, level + 4, 6)), // Straight up from under water.
            2 => (new Vector3(14, Surface(world, 14, 9, blend), 9), new Vector3(14, level, 0)),  // At the waterline.
            3 => (new Vector3(-19, 4.6f, Shore + 6), new Vector3(-27, 1.2f, Shore)),  // The rapids.
            4 => (new Vector3(8, level + 2.2f, 12), new Vector3(16, level - .4f, -2)), // The floating things.
            _ => (new Vector3(20, level - 1.2f, 7), new Vector3(12, level - .8f, 0))  // The same under water.
        };
        float seconds = (float)world.Drawn.SecondsAt(blend);
        var scene = new Scene
        {
            ViewProjection = new CameraPose(eye, target, (view == 1 ? 1.75f : .95f)).ViewProjection(aspect, .05f, 600),
            Lighting = new(Matrix4x4.Identity, new(eye, seconds), new(0, 1, 0, 1), default, new(.7f, .77f, .85f, .002f)),
            SunShadows = new SunShadows { Distance = 60 },
        };
        Sky.At(11).Apply(scene);
        scene.Batches.Add(Land);
        Body(world.Crate, Geometry.Cube, new(.55f, .3f, .12f, 1));
        Body(world.Boat, Geometry.Hull(Hull), new(.65f, .06f, .04f, 1));
        Body(world.Stone, Geometry.Hull(ConvexHull.Box(new(.4f))), new(.3f, .3f, .32f, 1));
        if (wet) world.Drawn.Append(scene, blend);
        scene.SortTransparent(eye);
        return scene;

        void Body(int id, Mesh mesh, Vector4 color) => scene.Add(new(mesh.Vertices, mesh.Indices) { Material = new PbrMaterial(color, 0, .6f) },
            Matrix4x4.CreateFromQuaternion(world.Bodies[id].Orientation) * Matrix4x4.CreateTranslation(world.Bodies[id].Position), Vector4.One);
    }

    private static Scene Meander(int width, int height, int ticks, bool wet)
    {
        var water = new Water(rivers: Wide);
        for (int i = 0; i < ticks; i++) water.Step();
        var eye = new Vector3(0, 27, 1);
        var scene = new Scene
        {
            ViewProjection = new CameraPose(eye, new(0, 1, 0), .95f).ViewProjection((float)width / height, .05f, 600),
            Lighting = new(Matrix4x4.Identity, new(eye, ticks / 60f), new(0, 1, 0, 1), default, new(.7f, .77f, .85f, .002f)),
            SunShadows = new SunShadows { Distance = 60 },
        };
        Sky.At(11).Apply(scene);
        scene.Batches.Add(Mesh(Meadow));
        if (wet) new WaterGeometry(water).Append(scene);
        scene.SortTransparent(eye);
        return scene;
    }

    private static float Surface(World world, float x, float z, float blend) => world.Water.Sample(x, z, out var s) ? s.Height : 0;

    private static Scene Frame(int width, int height, int[] f)
    {
        if (f[0] == 6) return Meander(width, height, f[1], (f[3] & 1) == 0);
        var world = new World(f[2] / 100f);
        for (int i = 0; i < f[1]; i++) world.Step();
        return Build(world, (float)width / height, f[0], 1, (f[3] & 1) == 0);
    }

    // The tracks of the crate, the boat and the stone over four seconds, while a display at this rate asks for frames.
    // Zero draws nothing at all.
    private static string Track(int rate)
    {
        var world = new World(.2f);
        var lines = new List<string>();
        int drawn = 0;
        for (int tick = 1; tick <= 240; tick++)
        {
            world.Step();
            for (; rate > 0 && drawn < (long)tick * rate / 60; drawn++)
                Build(world, 1.6f, 4, Math.Clamp((float)((drawn + 1) * 60.0 / rate - (tick - 1)), 0, 1), true);
            if (tick % 30 != 0) continue;
            string at = string.Join(" ", new[] { world.Crate, world.Boat, world.Stone }.Select(id => FormattableString.Invariant($"{world.Bodies[id].Position:0.0000}")));
            lines.Add($"{tick} {world.Bodies.Digest():x16} {world.Water.Digest():x16} {at}");
        }
        return string.Join("\n", lines);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame) => Renderer.Render(Frame(width, height, frame));

    [JSExport]
    public static string Tracks(int rate) => Track(rate);
#else
    // Usage: width height frame... The first line of the output has the tracks at each display rate.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        Console.WriteLine(JsonSerializer.Serialize(new[] { 0, 30, 60, 144 }.Select(Track)));
        using var host = new NativeHost(width, height, true, "Water", "review");
        for (int i = 2; i < args.Length; i++) host.Draw(Frame(width, height, [.. args[i].Split(',').Select(int.Parse)]), $"{i - 2}.png");
    }
#endif
}
