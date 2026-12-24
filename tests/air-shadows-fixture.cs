using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Lamps in the fog of two rooms, and smoke over a floor. See air-shadows-smoke.cs.
internal static partial class Program
{
    private const int Width = 240, Height = 160;
    private static readonly Mesh Coal = Box(0), Stone = Box(.25f);
    private static Mesh Box(float shade) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(shade, shade, shade, 1), 0, 1)
    };

    private static Batch Block(Mesh mesh, Vector3 center, Vector3 size, RenderPass passes = RenderPass.Both) =>
        new(mesh, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), Vector4.One)]) { Passes = passes };

    private static Scene Build(string shot) => shot.StartsWith("fog") ? Rooms(shot) : Smoke(shot);

    // Two black rooms in fog with a wall between them at X = 0, seen along that wall. The lamp hangs in the left one.
    private static Scene Rooms(string shot)
    {
        var eye = new Vector3(0, 1.5f, 7);
        bool dust = shot.Contains("dust");
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1.5f, 0), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)Width / Height, .1f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 20, 512), new(eye, 0), new(0, 0, 0, 1), default, default),
            ClearColor = new(0, 0, 0, 1),
            LocalShadowSize = 256,
            Atmosphere = shot.Contains("clear") ? null : new Atmosphere
            {
                Density = dust ? 0 : .08f, Falloff = 0, Albedo = new(.9f), Anisotropy = .4f, Ambient = Vector3.Zero, Distance = 14,
                Steps = shot.Contains("coarse") ? 12 : 48, HalfResolution = shot.Contains("half"),
                Volumes = dust ? [FogVolume.Box(new(0, 1.5f, 0), new(4, 1.5f, 3), .08f, new(.9f), 0)] : []
            }
        };
        scene.Batches.Add(Block(Coal, new(0, -.5f, 0), new(30, 1, 30)));
        if (shot.Contains("closed")) scene.Batches.Add(Block(Coal, new(0, 4, -2.75f), new(.2f, 8, 18.5f)));
        else
        {
            // A doorway from Z = -1 to 0.
            scene.Batches.Add(Block(Coal, new(0, 1.5f, -2), new(.2f, 3, 2)));
            scene.Batches.Add(Block(Coal, new(0, 1.5f, 1.5f), new(.2f, 3, 3)));
        }
        var at = new Vector3(-1.2f, 1.5f, -.5f);
        var lamp = LocalLight.Point(at, new(24), 6, shadows: !shot.Contains("open"));
        if (shot.Contains("spot")) lamp = LocalLight.Spot(at, new(48), 7, new(1, -.1f, 0), .5f, .7f, shadows: true);
        if (shot.Contains("area")) lamp = LocalLight.Area(at, new(48), 7, Vector3.UnitX, .1f, .1f, shadows: true);
        // Lights with a wide face and no shadow: a window seen from the side and from the front, and a long tube.
        if (shot is "fog-window") lamp = LocalLight.Area(at, new(16), 7, Vector3.UnitX, 1.4f, 1.8f) with { Specular = 0 };
        if (shot is "fog-front") lamp = LocalLight.Area(new(-1.5f, 1.5f, -1), new(16), 7, new(.4f, 0, 1), 1.4f, 1.8f) with { Specular = 0 };
        if (shot is "fog-tube") lamp = LocalLight.Area(new(-1.2f, 1.6f, 1), new(16), 7, new(.5f, -1, .5f), .06f, 2.4f, new(1, .2f, 0)) with { Specular = 0 };
        scene.LocalLights = shot.Contains("dark") ? [] : [lamp];
        return scene;
    }

    // Balls of black smoke 3 to 5 units above a floor, seen straight from above. The eye is far up, so the balls look the
    // same from there as from the sun behind it. A near plane below the smoke hides it and leaves its shadow.
    internal static Puff[] Cloud(string which)
    {
        // Two flat banks and a tall column.
        if (which == "wide") return [new(new(-3.5f, 3, 0), 4, Vector3.Zero, .8f, .3f, Height: 1), new(new(1, 3.5f, 2), 3, Vector3.Zero, .6f, .7f, Height: 1.2f), new(new(3, 3, -2), 1.2f, Vector3.Zero, .8f, .5f, Height: 3)];
        if (which == "one") return [new(new(1, 4, .5f), 3, Vector3.Zero, .8f, .3f)];
        var random = new Random(7);
        float Next(float a, float b) => a + (b - a) * random.NextSingle();
        return [.. Enumerable.Range(0, 160).Select(_ => new Puff(new(Next(-3.5f, 3.5f), Next(3, 5), Next(-2, 2)), Next(.8f, 1.8f),
            Vector3.Zero, Next(.1f, .4f), Next(0, 1), Wear: Next(0, .8f)))];
    }

    private static Scene Smoke(string shot)
    {
        bool lamp = shot.Contains("lamp"), side = shot.Contains("side"), seen = shot.Contains("seen");
        var eye = side ? new Vector3(0, 3, 14) : new Vector3(0, 1000, 0);
        var toSun = shot.Contains("slant") ? Vector3.Normalize(new(1, 1, .5f)) : Vector3.UnitY;
        var scene = new Scene
        {
            // Every 16 pixels span one unit.
            ViewProjection = side
                ? Matrix4x4.CreateLookAt(eye, new(0, 3, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 6, (float)Width / Height, .1f, 60)
                : Matrix4x4.CreateLookAt(eye, Vector3.Zero, -Vector3.UnitZ) * Matrix4x4.CreateOrthographic(Width / 16f, Height / 16f, seen ? 980 : 998, 1010),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, toSun, 24, 1024), new(eye, 5), new(lamp || seen || shot.Contains("dark") ? default : toSun, 1), default, default),
            ClearColor = new(0, 0, 0, 1),
            SmokeShadows = shot.Contains("bare") || seen ? null : new SmokeShadows { Distance = 5000 }
        };
        var floor = Stone;
        if (seen) floor = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(1)) };
        scene.Batches.Add(Block(floor, new(0, -.5f, 0), new(30, 1, 30)));
        if (lamp) scene.LocalLights = [LocalLight.Point(new(0, 7, 0), new(60), 16, shadows: true)];
        var puffs = side
            ? Enumerable.Range(0, 60).Select(i => new Puff(new(.3f * MathF.Sin(i * 2.4f), .6f + .08f * i, .3f * MathF.Cos(i * 2.4f)), 1.2f, new(.6f), .5f, i * .618f % 1)).ToArray()
            : Cloud(shot.Contains("wide") ? "wide" : shot.Contains("one") ? "one" : "all");
        var field = new PuffField(200, new PuffStyle { Translucency = 0, Erosion = .6f });
        foreach (var puff in puffs) field.Add(puff);
        field.Draw(scene);
        if (shot.Contains("shaft"))
            scene.Atmosphere = new Atmosphere { Density = .1f, Falloff = 0, Ambient = Vector3.Zero, Distance = 30, Steps = 48 };
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string shot) => Renderer.Render(Build(shot));
#else
    public static void Main(string[] args)
    {
        if (args is ["puffs", var which])
        {
            foreach (var p in Cloud(which))
                Console.WriteLine(FormattableString.Invariant($"[{p.Position.X},{p.Position.Y},{p.Position.Z},{p.Size},{p.Cover},{p.Wear * .6f},{(p.Height > 0 ? p.Height / p.Size : 1)}]"));
            return;
        }
        using var host = new NativeHost(Width, Height, true, "Air shadows", "standard");
        foreach (var shot in args)
        {
            host.Draw(Build(shot), $"{shot}.png");
            Console.WriteLine($"\"{shot}: {host.SmokeShadowPuffs} puffs, {host.SmokeShadowLamps} lamps, {host.SmokeShadowBuildMs:0.00} ms\"");
        }
    }
#endif
}
