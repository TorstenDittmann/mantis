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

// A lake behind a dam pours through a gap into a lagoon with a sloping shore. A boat with a hole floats there, and a character
// walks in, swims, dives and comes back. Frame fields: view, tick, boat (0 whole, 1 holed) and options. Option 1 leaves out the
// water, and option 2 closes the sluice at the start.
internal static partial class Program
{
    private const float Lip = 3.4f, Crest = 4.6f;
    private static readonly Vector3 Left = new(-1.8f, Lip, 0), Right = new(1.8f, Lip, 0);
    private static readonly Vector3 Half = new(1.5f, .42f, .7f);
    private static readonly DaySky Sky = new(new DaySkySettings { Latitude = 30 });

    // The lake lies at positive Z behind the dam, and the lagoon at negative Z rises to a beach at positive X.
    private static float Lake(float x, float z) => MathF.Abs(x) < 9 && z < 16 ? 2.2f : 6;
    private static float Lagoon(float x, float z) => MathF.Max(-3.4f, MathF.Max((x - 11) * .3f, (-z - 26) * .3f));
    private static float Ground(float x, float z) => z > .8f ? Lake(x, z) : Lagoon(x, z);

    private static readonly Terrain Shore = Beach();

    private static Terrain Beach()
    {
        var terrain = new Terrain(Lagoon, 1);
        terrain.Stream(Vector2.Zero, 48);
        return terrain;
    }

    private sealed class World
    {
        public readonly RigidWorld Bodies = new();
        public readonly Water Upper, Lower;
        public readonly Waterfall Fall;
        public readonly Buoyancy Floats;
        public readonly WaterGeometry Above, Below;
        public readonly Swimmer Swimmer;
        public readonly int Boat;
        public readonly List<string> Events = [];

        public World(bool holed, bool closed)
        {
            Upper = new(4.05f, null, new WaterBed(new(-16, -1), 32, (x, z) => z < .8f && MathF.Abs(x) > 1.8f ? 6 : z < 0 ? -2 : Lake(x, z), 129).Basin(new(0, 6), 4.4f, (Left, Right))) { Area = 260 };
            Lower = new(0, new WaterWaves(new(.8f, .3f), 9, .1f), new WaterBed(new(-32, -48), 64, (x, z) => z > 0 ? -3 : Lagoon(x, z), 129))
            {
                Area = 900, Ripples = new(128) { Focus = new(1, -8) }
            };
            Fall = Upper.PourInto(Lower, Left, Right, closed ? 0 : 1);
            Bodies.AddTerrain(Shore);
            Bodies.Add(RigidMotion.Static, [RigidShape.Box(new(16, 4, .4f))], new(0, -.6f, .4f));
            Floats = new(Bodies, Lower);
            Boat = Bodies.Add(RigidMotion.Dynamic, [RigidShape.Box(Half, density: .3f), RigidShape.Box(new(1.2f, .04f, .4f), new(0, -.38f, 0), density: 4)],
                new(3.6f, .1f, -7.5f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, .5f));
            var hull = Floats.AddHull(Boat, [Space(-.72f), Space(.72f)],
                [new(new(-.72f, .42f, .7f), .25f, 0), new(new(-.72f, .42f, -.7f), .25f, 0), new(new(.72f, .42f, .7f), .25f, 1), new(new(.72f, .42f, -.7f), .25f, 1), new(new(0, 0, 0), .05f, 0, 1)]);
            if (holed) hull.Open(new(new(1.4f, -.25f, .3f), .05f, 1));
            Swimmer = new(new(new(14.5f, 1.1f, -9), new(.25f, .85f, .25f)), Lower);
            Above = new(Upper) { Sea = WaterLook.River };
            Below = new(Lower) { Sea = WaterLook.River };
        }

        // Half of the inside, seen from the body.
        private static ConvexHull Space(float x) => ConvexHull.FromPoints([.. ConvexHull.Box(new(.7f, .38f, .62f)).Points.ToArray().Select(p => p + new Vector3(x, .04f, 0))]);

        public void Step(int tick)
        {
            Upper.Step();
            Lower.Step();
            float walk = tick < 420 ? -2 : tick < 600 ? 0 : 2;
            var step = Swimmer.Step(new(new(walk, 0), tick is > 300 and < 480 ? -1 : tick is >= 480 and < 560 ? 1 : 0), terrain: Shore);
            if (step.Event != SwimEvent.None) Events.Add($"{tick}:{step.Event}");
            Floats.Step();
            Bodies.Step();
        }
    }

    private static Batch Land(Func<float, float, float> ground, float x0, float z0, float x1, float z1, PbrMaterial material)
    {
        const int side = 97;
        var vertices = new Vertex[side * side];
        var indices = new List<uint>();
        for (int z = 0, v = 0; z < side; z++)
            for (int x = 0; x < side; x++, v++)
            {
                float px = float.Lerp(x0, x1, x / (side - 1f)), pz = float.Lerp(z0, z1, z / (side - 1f));
                var normal = Vector3.Normalize(new(ground(px - .2f, pz) - ground(px + .2f, pz), .4f, ground(px, pz - .2f) - ground(px, pz + .2f)));
                vertices[v] = new(new(px, ground(px, pz), pz), normal, Vector4.One, default);
                if (x == side - 1 || z == side - 1) continue;
                uint a = (uint)v, b = a + 1, c = a + side, d = c + 1;
                indices.AddRange([a, c, b, b, c, d]);
            }
        return new(new(vertices, [.. indices]) { Material = material }, [new(Matrix4x4.Identity, Vector4.One)]);
    }

    private static readonly PbrMaterial Sand = new(new(.34f, .28f, .19f, 1), 0, .9f), Stone = new(new(.21f, .2f, .185f, 1), 0, .8f);
    private static readonly Batch[] Lands = [Land(Lagoon, -30, -46, 30, .4f, Sand), Land(Lake, -16, .4f, 16, 24, Stone)];
    private static readonly Mesh Block = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .75f) };

    private static Scene Build(World world, float aspect, int view, float blend, bool wet)
    {
        var state = world.Bodies[world.Boat];
        var (eye, target) = view switch
        {
            0 => (new Vector3(1.2f, 1.9f, -7.5f), new Vector3(0, 1.9f, 0)),              // The fall from the front.
            1 => (new Vector3(-6.4f, 3.2f, -4.6f), new Vector3(.4f, 1.6f, -.4f)),          // From the side.
            2 => (state.Position + new Vector3(-1.1f, 2.6f, -2.3f), state.Position),       // Into the boat.
            3 => (new Vector3(4.5f, 6.2f, 7), new Vector3(-.2f, 3.2f, -1)),                // Over the lip from the lake.
            _ => (world.Swimmer.Motor.Feet + new Vector3(1.6f, 2.6f, -3.4f), world.Swimmer.Motor.Feet + new Vector3(0, 1.2f, 0))
        };
        float seconds = (float)world.Below.SecondsAt(blend);
        var scene = new Scene
        {
            ViewProjection = new CameraPose(eye, target, .95f).ViewProjection(aspect, .05f, 600),
            Lighting = new(Matrix4x4.Identity, new(eye, seconds), new(0, 1, 0, 1), default, new(.7f, .77f, .85f, .002f)),
            SunShadows = new SunShadows { Distance = 60 },
        };
        Sky.At(10).Apply(scene);
        scene.Batches.AddRange(Lands);
        // The dam has a gap for the water.
        Box(Matrix4x4.Identity, new(-9.9f, .6f, .4f), new(16.2f, 2 * Crest - 1.2f, .8f), new(.24f, .23f, .21f, 1));
        Box(Matrix4x4.Identity, new(9.9f, .6f, .4f), new(16.2f, 2 * Crest - 1.2f, .8f), new(.24f, .23f, .21f, 1));
        Box(Matrix4x4.Identity, new(0, Lip - 4, .4f), new(3.6f, 8, .8f), new(.2f, .19f, .175f, 1));

        var boat = Matrix4x4.CreateFromQuaternion(state.Orientation) * Matrix4x4.CreateTranslation(state.Position);
        Vector4 wood = new(.4f, .22f, .1f, 1), light = new(.55f, .36f, .18f, 1);
        Box(boat, new(0, -.38f, 0), new(3, .08f, 1.4f), light);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1])
        {
            Box(boat, new(0, 0, s * .66f), new(3, .84f, .08f), wood);
            Box(boat, new(s * 1.46f, 0, 0), new(.08f, .84f, 1.4f), wood);
        }
        Box(boat, new(0, .2f, 0), new(.3f, .06f, 1.28f), light);
        var feet = world.Swimmer.Motor.Feet;
        Box(Matrix4x4.CreateTranslation(feet), new(0, .7f, 0), new(.42f, 1.4f, .3f), new(.5f, .1f, .06f, 1));
        Box(Matrix4x4.CreateTranslation(feet), new(0, 1.55f, 0), new(.24f, .28f, .24f), new(.6f, .38f, .26f, 1));
        if (wet)
        {
            world.Above.Append(scene, blend);
            world.Below.Append(scene, blend);
            world.Below.AppendHull(scene, world.Floats.Hulls[0], state.Position, state.Orientation, blend);
        }
        scene.SortTransparent(eye);
        return scene;

        void Box(Matrix4x4 at, Vector3 center, Vector3 size, Vector4 color) =>
            scene.Batches.Add(new(Block, [new Instance(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center) * at, color)]));
    }

    private static Scene Frame(int width, int height, int[] f)
    {
        var world = new World(f[2] == 1, (f[3] & 2) != 0);
        if ((f[3] & 2) != 0) world.Fall.Gate = 1;
        for (int i = 0; i < f[1]; i++) world.Step(i);
        return Build(world, (float)width / height, f[0], 1, (f[3] & 1) == 0);
    }

    // The boat, the swimmer and both waters over twenty seconds, while a display at this rate asks for frames. Zero draws nothing.
    private static string Track(int rate)
    {
        var world = new World(true, false);
        var lines = new List<string>();
        int drawn = 0;
        for (int tick = 1; tick <= 1200; tick++)
        {
            if (tick == 700) world.Fall.Gate = .3f;
            world.Step(tick);
            for (; rate > 0 && drawn < (long)tick * rate / 60; drawn++)
                Build(world, 1.6f, drawn % 5, Math.Clamp((float)((drawn + 1) * 60.0 / rate - (tick - 1)), 0, 1), true);
            if (tick % 100 != 0) continue;
            var hull = world.Floats.Hulls[0];
            lines.Add(FormattableString.Invariant($"{tick} {world.Bodies.Digest():x16} {world.Floats.Digest():x16} {world.Swimmer.Digest():x16} {world.Upper.Digest():x16} {world.Lower.Digest():x16} boat {world.Bodies[world.Boat].Position.Y:0.000} water {hull.Volume:0.000} swimmer {world.Swimmer.Motor.Feet.X:0.000} {world.Swimmer.Motor.Feet.Y:0.000} {world.Swimmer.Mode} level {world.Upper.Level:0.0000} {world.Lower.Level:0.0000}"));
        }
        lines.Add(string.Join(" ", world.Events));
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
        using var host = new NativeHost(width, height, true, "Flood", "review");
        for (int i = 2; i < args.Length; i++) host.Draw(Frame(width, height, [.. args[i].Split(',').Select(int.Parse)]), $"{i - 2}.png");
    }
#endif
}
