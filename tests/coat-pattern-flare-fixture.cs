using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Lacquered balls, lamps with patterns on a floor and in fog, and lens flares. See coat-pattern-flare-smoke.cs, which
// repeats the numbers.
internal static partial class Program
{
    private const int Width = 240, Height = 160;
    private static readonly EnvironmentMap White = EnvironmentMap.Bake(64, 32, [.. Enumerable.Repeat(Vector3.One, 64 * 32)], 32);
    private static readonly Mesh Coal = Box(0), Stone = Box(.5f), Sphere = Ball(1, 192);
    private static readonly LampPattern Picture = LampPattern.FromPicture(Painted(static (u, v) => new(.5f + .45f * MathF.Sin(6 * MathF.PI * u), v, 1 - u * v)));
    private static readonly LampPattern Bars = LampPattern.FromPicture(Painted(static (u, _) => new(.5f + .5f * MathF.Cos(8 * MathF.PI * u))));
    private static readonly LampPattern Lobes = LampPattern.FromProfile(static (down, around) => MathF.Sin(down) * (1 + .8f * MathF.Cos(around)));
    private static readonly LampPattern Even = LampPattern.FromProfile(static (_, _) => 2);

    private static Atlas Painted(Func<float, float, Vector3> color)
    {
        const int Side = 256;
        var pixels = new byte[4 * Side * Side];
        for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
            {
                var c = color((x + .5f) / Side, (y + .5f) / Side);
                for (int i = 0; i < 3; i++) pixels[4 * (y * Side + x) + i] = (byte)MathF.Round(255 * c[i]);
                pixels[4 * (y * Side + x) + 3] = 255;
            }
        return new(Side, Side, pixels);
    }

    private static Mesh Box(float shade) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(shade, shade, shade, 1), 0, 1) };

    private static Mesh Ball(float radius, int around)
    {
        int down = around / 2;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = 0; j <= down; j++)
            for (int k = 0; k <= around; k++)
            {
                var (sinA, cosA) = MathF.SinCos(MathF.Tau * k / around);
                var (sinB, cosB) = MathF.SinCos(MathF.PI * j / down);
                var n = new Vector3(sinB * sinA, cosB, sinB * cosA);
                vertices.Add(new(n * radius, n, Vector4.One, default));
                if (j == down || k == around) continue;
                uint a = (uint)(j * (around + 1) + k), b = a + (uint)around + 1;
                indices.AddRange([a, b, b + 1, a, b + 1, a + 1]);
            }
        return new([.. vertices], [.. indices]);
    }

    private static Batch Block(Mesh mesh, Vector3 center, Vector3 size, RenderPass passes = RenderPass.Both) =>
        new(mesh, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), Vector4.One)]) { Passes = passes };

    private static Scene Build(string shot) => shot.Split('-')[0] switch
    {
        "coat" => Coat(shot),
        "floor" => Floor(shot),
        "fog" => Fog(shot),
        _ => Flare(shot)
    };

    // A ball seen along Z from far away, 80 pixels for each unit, so a pixel gives its normal.
    private static Scene Coat(string shot)
    {
        var eye = new Vector3(0, 0, 100000);
        var sun = Vector3.Normalize(new Vector3(.5f, .6f, .8f));
        bool light = shot.Contains("sun"), area = shot.Contains("area"), sky = !light && !area;
        // Lit by a white sky alone, paint and reflection never return more than .5.
        var paint = shot.Contains("black") ? Vector4.UnitW : shot.Contains("red") ? new(.6f, .05f, .03f, 1) : Vector4.One;
        var material = new PbrMaterial(paint, shot.Contains("metal") ? 1 : 0, shot.Contains("red") ? .5f : 1)
        {
            ClearCoat = shot.Contains("bare") ? 0 : shot.Contains("half") ? .5f : 1, ClearCoatRoughness = shot.Contains("dull") ? .8f : shot.Contains("soft") ? .5f : .3f
        };
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateOrthographic(3, 2, 99990, 100010),
            Lighting = new Lighting(Matrix4x4.CreateTranslation(4, 0, 0), new(eye, 0), new(light ? sun : Vector3.Zero, .5f), default, default),
            Environment = new EnvironmentLighting(White, 0, sky ? 1 : 0), ClearColor = new(0, 0, 0, 1), SunLight = new(.5f)
        };
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) * scene.ViewProjection;
        if (light) scene.LocalLights = [LocalLight.Point(new(-2, 1, 2), new(6), 12)];
        if (area) scene.LocalLights = [LocalLight.Area(new(0, 2.5f, 2.5f), new(20), 20, new(0, -1, -1), 2, 1)];
        scene.Batches.Add(new(new Mesh(Sphere.Vertices, Sphere.Indices) { Material = material }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        return scene;
    }

    // A floor seen from straight above, 40 pixels for each unit, with the lamp 2 units over it. The top of the picture is -Z.
    private static Scene Floor(string shot)
    {
        var eye = new Vector3(0, 50, 0);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, -Vector3.UnitZ) * Matrix4x4.CreateOrthographic(6, 4, 1, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 20, 512), new(eye, 0), new(0, 0, 0, 1), default, default),
            // No light but the lamp's.
            Environment = new EnvironmentLighting(White, 0, 0), ClearColor = new(0, 0, 0, 1)
        };
        scene.Batches.Add(Block(Stone, new(0, -.5f, 0), new(30, 1, 30)));
        var at = new Vector3(0, 2, 0);
        var spot = LocalLight.Spot(at, new(8), 20, -Vector3.UnitY, .2f, .7f) with { Up = -Vector3.UnitZ };
        var bulb = LocalLight.Point(at, new(8), 20);
        scene.LocalLights = shot switch
        {
            "floor-picture" => [spot with { Pattern = Picture }],
            "floor-wrapped" => [bulb with { Pattern = Picture, Direction = new(0, 0, -1), Up = Vector3.UnitX }],
            "floor-lobes" => [bulb with { Pattern = Lobes, Up = Vector3.UnitX }],
            "floor-even" => [spot with { Pattern = Even }],
            _ => [spot]
        };
        return scene;
    }

    // A black room in fog, seen from the side, where a lamp near the ceiling throws bars down.
    private static Scene Fog(string shot)
    {
        var eye = new Vector3(0, 1.5f, 7);
        bool dust = shot.Contains("dust");
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1.5f, 0), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)Width / Height, .1f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 20, 512), new(eye, 0), new(0, 0, 0, 1), default, default),
            ClearColor = new(0, 0, 0, 1), LocalShadowSize = 256,
            Atmosphere = new Atmosphere
            {
                Density = dust ? 0 : .08f, Falloff = 0, Albedo = new(.9f), Anisotropy = .4f, Ambient = Vector3.Zero, Distance = 14, Steps = 48,
                HalfResolution = shot.Contains("halved"),
                Volumes = dust ? [FogVolume.Box(new(0, 1.5f, 0), new(4, 1.5f, 3), .08f, new(.9f), 0)] : []
            }
        };
        scene.Batches.Add(Block(Coal, new(0, -.5f, 0), new(30, 1, 30)));
        // The bars run along Z, toward the eye, so they stay apart in the picture.
        var lamp = LocalLight.Spot(new(0, 3, 0), new(48), 7, -Vector3.UnitY, .5f, .7f, shadows: shot.Contains("shadow")) with { Up = -Vector3.UnitZ, Specular = 0 };
        scene.LocalLights = [shot.Contains("open") ? lamp : lamp with { Pattern = shot.Contains("even") ? Even : Bars }];
        if (shot.Contains("shadow")) scene.Batches.Add(Block(Coal, new(.9f, 2, 0), new(.8f, .1f, 3)));
        return scene;
    }

    // A lamp 6 units ahead in front of black, and an edge halfway there that covers it from the left.
    private static Scene Flare(string shot)
    {
        var eye = new Vector3(0, 0, 6);
        var parts = shot.Split('-');
        bool sun = parts[1] == "sun", moving = parts[1] == "taa", none = parts[1] == "none";
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .7f, 0), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)Width / Height, .1f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 20, 512), new(eye, 0), new(sun ? new(0, .1f, -1) : Vector3.Zero, 1), default, default),
            ClearColor = new(0, 0, 0, 1), HdrExposure = 0, SunLight = sun ? Vector3.One : Vector3.Zero,
            Bloom = parts[1] == "bloom" ? new Bloom(Threshold: 60, Intensity: .5f) : null,
            Temporal = moving ? new TemporalAntialiasing() : null,
            LensFlares = none ? null : new LensFlares
            {
                Sun = sun ? 1 : 0, SunRadius = .04f, Elements = shot.Contains("all") ? LensFlares.Spherical : [new(FlareShape.Glow, .5f, Vector3.One)]
            },
            LocalLights = sun ? [] : [LocalLight.Point(Vector3.Zero, new(60), 8) with { Flare = 1, FlareRadius = .25f }]
        };
        // Its own glass never covers it.
        if (!sun) scene.Batches.Add(new(new Mesh(Sphere.Vertices, Sphere.Indices) { Material = new PbrMaterial(Vector4.UnitW, 1, 1) },
            [new(Matrix4x4.CreateScale(.24f), Vector4.One)]) { Passes = RenderPass.Color });
        if (parts[^1] is ['e', .. var edge] && edge.Length > 0)
        {
            // Its right side stands this many thousandths of a unit from the line between the eye and the middle of the lamp.
            float x = int.Parse(edge.Replace('m', '-')) / 1000f;
            scene.Batches.Add(Block(Coal, new(x - 5, 0, 3), new(10, 10, .01f)));
        }
        // Wires thinner than a pixel.
        if (shot.Contains("wires"))
            for (int i = -20; i <= 20; i++) scene.Batches.Add(Block(Coal, new(i * .031f, 0, 3), new(.012f, 10, .01f)));
        return scene;
    }

    private static (int Draws, long Targets, int Upload, int Programs) _cost;

    // A scene without these features must cost the same before and after others used them.
    private static string Cost(GpuHost host, string shot)
    {
        if (!shot.Contains("none")) return "";
        var cost = (host.DrawCalls, host.TargetBytes, host.UploadedBytes, host.FlareElements);
        if (shot.EndsWith("first")) _cost = cost;
        return cost.Item4 == 0 && (shot.EndsWith("first") || (cost.DrawCalls, cost.TargetBytes) == (_cost.Draws, _cost.Targets)) ? "" : $"{shot} cost {cost} instead of {_cost}";
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string shot)
    {
        Renderer.Render(Build(Shape(shot)));
        return Cost(Renderer.Host, shot);
    }
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Coats, patterns and flares", "standard");
        foreach (var shot in args)
        {
            host.Draw(Build(Shape(shot)), $"{shot}.png");
            if (Cost(host, shot) is { Length: > 0 } wrong) throw new InvalidOperationException(wrong);
        }
    }
#endif

    // Names may end in a number after a tilde, for more frames of the same scene.
    private static string Shape(string shot) => shot.Split('~')[0];
}
