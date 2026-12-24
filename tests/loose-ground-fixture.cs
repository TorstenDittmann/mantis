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

// A truck, a boulder, footprints, a hole with its spoil and a plough in sand, snow and mud. Ground covers the views from above, so a
// crack shows the red background. Frames run in order. See loose-ground-smoke.cs.
internal static partial class Program
{
    private const int Width = 640, Height = 360;
    private static readonly TerrainNoise Hills = new(558, 0, new(70, 6, 3), new(18, .6f, 2));
    private static readonly Terrain Ground = new(Hills.Height);
    private static readonly LooseGround Loose = new(Ground,
    [
        new("sand"),
        new("snow") { Repose = .8f, Cohesion = .25f, Firmness = 250_000, Packing = .6f, Grip = .4f, PackedGrip = .6f },
        new("mud") { Repose = .3f, Cohesion = .12f, Flow = .05f, Firmness = 400_000, Packing = .2f, Grip = .5f, Churn = .04f }
    ], (_, _) => 1.2f, (_, z) => z < 6 ? 0 : z < 18 ? 1 : 2);
    private static readonly TerrainGeometry Tiles = new(Ground, (p, _) => p.Z < 6 ? new(.03f, .4f, .12f, 1) : p.Z < 18 ? new(.05f, .6f, .5f, 1) : new(.02f, .2f, .1f, 1));
    private static readonly LooseGeometry Geometry = new(Loose, Tiles);
    private static readonly RigidWorld World = new();
    private static readonly Vehicle Truck = Fill();
    private static int Triangles;

    private static Vehicle Fill()
    {
        World.AddTerrain(Loose.Surface, 1);
        World.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.7f, density: 2600)], new(5, Hills.Height(5, 2) + 1.5f, 2));
        VehicleWheel Wheel(float x, float z) => new(new(x, -.3f, z), .5f, Steered: z > 0) { Width = .4f };
        return new(World, new()
        {
            Chassis = [RigidShape.Box(new(.8f, .3f, 2), density: 600)],
            Wheels = [Wheel(.9f, 1.4f), Wheel(-.9f, 1.4f), Wheel(.9f, -1.4f), Wheel(-.9f, -1.4f)],
            TopSpeed = 12
        }, new(0, Hills.Height(0, -12) + 1.4f, -12));
    }

    private static void Play()
    {
        for (int i = 0; i < 420; i++)
        {
            Loose.Stream(new(Truck.Body.Position.X, Truck.Body.Position.Z), 12, 2);
            Truck.Drive(new(i < 30 ? 0 : 1, MathF.Abs(i % 320 - 160) / 160f - .5f));
            if (i % 20 == 0) Loose.Press(new(-5 + i % 40 / 20 * .3f, 0, i * .04f - 4), new(-5 + i % 40 / 20 * .3f, 0, i * .04f - 3.8f), .12f, 800);
            if (i < 60) Loose.Pour(new(-8, 1), .5f, Loose.Dig(new(-8, -4), .8f, .05f));
            Loose.Plough(new(6, Hills.Height(7, 8 + i * .02f) - .25f, 8 + i * .02f), new(8, Hills.Height(7, 8 + i * .02f) - .25f, 8 + i * .02f), new(0, 0, .02f));
            World.Step();
            Loose.Step(World);
        }
        while (Loose.Settling) Loose.Step();
    }

    /// <summary>0 is untouched ground, 1 to 3 show it after the work from above, near and far, and 4 is view 1 after leaving and returning.</summary>
    private static Scene Frame(int mode)
    {
        Ground.Stream(default, 200);
        if (mode == 1) Play();
        if (mode == 4) Loose.Stream(new(4000, 0), 12);
        if (mode == 4) Loose.Stream(default, 12);
        var (eye, look) = mode switch
        {
            2 => (new Vector3(-9, 9, -7), new Vector3(1.2f, -1.7f, 1.5f)),
            3 => (new Vector3(-50, 60, -50), new Vector3(1.1f, -1.5f, 1.2f)),
            _ => (new Vector3(0, 26, 4), new Vector3(0, -1, .01f))
        };
        var scene = new Scene
        {
            ClearColor = new(1, 0, 0, 1), LodPixelError = 4,
            ViewProjection = Matrix4x4.CreateLookAt(eye, eye + look, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.8f, (float)Width / Height, .5f, 600)
        };
        var sun = Vector3.Normalize(new(.9f, .6f, .3f));
        scene.Lighting = new(Lighting.DirectionalShadow(new(0, 0, 4), sun, 40, 2048), new(eye, 0), new(sun, 2), new(.25f), default);
        Triangles = Geometry.AppendVisible(scene, Width, Height);
        return scene;
    }

    private static string Digest() => (Loose.Digest() * 31 ^ World.Digest()).ToString("x16");

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Frame(mode));
    [JSExport]
    public static int Count() => Triangles;
    [JSExport]
    public static string Hash() => Digest();
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Loose ground", "review");
        for (int i = 0; i < args.Length; i++)
        {
            host.Draw(Frame(int.Parse(args[i])), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { triangles = Triangles, digest = Digest() }));
        }
    }
#endif
}
