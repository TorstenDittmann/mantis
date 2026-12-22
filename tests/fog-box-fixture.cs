using System.Numerics;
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

// A room full of dust between a street and an open room next door. The sun shines through its window. The whole house
// is turned, so the box of dust is turned as well. Frame fields: camera, variant, steps, half resolution. Cameras from 10 walk from the
// street through the door. fog-box-smoke.cs computes the same pictures and must agree on every number here.
internal static partial class Program
{
    internal const int Clear = 0, Dust = 1, Dark = 2, Outdoors = 3, Crowded = 4;
    private const float Turn = .4f;
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.3f, .3f, .3f, 1), 0, 1)
    };

    // Low and high corners of each wall, in the axes of the house.
    private static readonly (Vector3 Low, Vector3 High)[] Walls =
    [
        // The front with a door from x = 1 to 2.2.
        (new(-3.2f, 0, 0), new(1, 3, .2f)), (new(2.2f, 0, 0), new(3.2f, 3, .2f)), (new(1, 2.2f, 0), new(2.2f, 3, .2f)),
        // The left side with a window from z = -4 to -2.
        (new(-3.2f, 0, -6), new(-3, 3, -4)), (new(-3.2f, 0, -2), new(-3, 3, 0)),
        (new(-3.2f, 0, -4), new(-3, 1, -2)), (new(-3.2f, 2.2f, -4), new(-3, 3, -2)),
        // The wall to the next room, the back and the roof of both.
        (new(3, 0, -6), new(3.2f, 3, 0)), (new(-3.2f, 0, -6.2f), new(8, 3, -6)), (new(-3.2f, 3, -6.2f), new(8, 3.2f, .2f)),
    ];

    private static (Vector3 Eye, Vector3 Target) Camera(int camera) => camera switch
    {
        0 => (new(2.2f, 1.6f, -5.4f), new(-2.5f, 1.2f, -2)),
        1 => (new(-1, 1.7f, 6), new(1.2f, 1.2f, 0)),
        2 => (new(6.5f, 1.6f, -1), new(3.2f, 1.4f, -3.5f)),
        _ => (new(1.6f, 1.6f, 2.5f - .1f * (camera - 10)), new(1.2f, 1.4f, -20)),
    };

    internal static Scene Build(int width, int height, int[] f)
    {
        var house = Matrix4x4.CreateRotationY(Turn);
        Vector3 World(Vector3 v) => Vector3.Transform(v, house);
        var (eye, target) = Camera(f[0]);
        (eye, target) = (World(eye), World(target));
        var toSun = World(Vector3.Normalize(new(-1, .8f, .25f)));
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, .05f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(World(new(1, 1.5f, -3)), toSun, 20, 2048),
                new(eye, 0), new(toSun, 1), default, default),
            ClearColor = new(.2f, .25f, .3f, 1),
        };
        if (f[1] != Clear)
        {
            var dust = FogVolume.Box(World(new(0, 1.5f, -3)), new(3, 1.5f, 3), .25f, new(.9f, .8f, .7f), .3f) with
                { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Turn) };
            // Twenty more behind the camera, more than one frame can draw.
            var more = Enumerable.Range(0, f[1] == Crowded ? 20 : 0).Select(i =>
                FogVolume.Box(eye + 30 * Vector3.Normalize(eye - target) + i * Vector3.UnitY, new(1, 1, 1), 1, Vector3.One));
            scene.Atmosphere = new Atmosphere
            {
                Density = f[1] == Outdoors ? .02f : 0, Falloff = 0, Albedo = new(.9f, .9f, .9f), Anisotropy = .5f,
                SunIntensity = f[1] == Dark ? 0 : 1, Ambient = new(.02f, .02f, .025f), Distance = 40, Steps = f[2], HalfResolution = f.Length > 3 && f[3] != 0,
                LocalLights = 0, Volumes = [.. more, dust]
            };
        }
        var floor = Matrix4x4.CreateScale(80, 1, 80) * Matrix4x4.CreateTranslation(0, -.5f, 0);
        scene.Batches.Add(new(Stone, [new(floor * house, Vector4.One)]) { Passes = RenderPass.Color });
        scene.Add(Stone, Walls.Select(w => new Instance(Matrix4x4.CreateScale(w.High - w.Low)
            * Matrix4x4.CreateTranslation((w.Low + w.High) / 2) * house, Vector4.One)).ToArray());
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame) => Renderer.Render(Build(width, height, frame));
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Fog box", "standard");
        for (int i = 2; i < args.Length; i++)
        {
            host.Draw(Build(width, height, [.. args[i].Split(',').Select(int.Parse)]), $"{i - 2}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { steps = host.AtmosphereSteps }));
        }
    }
#endif
}
