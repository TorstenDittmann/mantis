using System.Diagnostics;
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

// A stone yard with a back wall and a roof that shelters its left side. Frame fields: variant,
// time in ticks, wind along X in units per second and how far the eye is lifted.
internal static partial class Program
{
    internal const int Dry = 0, Wet = 1, Puddles = 2, Snow = 3, Flash = 4, Rain = 5, Clear = 6, Snowfall = 7,
        Driven = 8, Timeline = 9, Porch = 10, PorchClear = 11, Ripples = 12, OwnDrops = 13,
        BlackDrops = 14, BrightDrops = 15, RingsOnly = 16, OwnFlakes = 17, Downpour = 18, Flurry = 19, Deep = 20, Painted = 21, PaintedSnow = 22;
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.42f, .4f, .37f, 1), 0, .85f)
    };
    private static readonly Mesh Plaster = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.6f, .55f, .48f, 1), 0, .9f)
    };
    private static readonly Mesh Sky = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky };

    internal static readonly Vector3 ToSun = Vector3.Normalize(new(.4f, .7f, .6f));
    internal static readonly Vector3 Eye = new(0, 1.7f, 7), Target = new(0, .6f, 0);
    // The roof slab is also the shelter.
    internal static readonly WeatherShelter Roof = new(new(-4, 2.6f, -3.3f), new(-.5f, 2.8f, 1));
    internal static readonly WeatherShelter Canopy = new(new(-50, 20, -50), new(50, 21, 50));
    internal static readonly (Vector3 Center, Vector3 Size) Wall = (new(0, 2, -3.5f), new(12, 4, .4f));

    // A storm that starts dry, rains hard for twenty seconds with lightning, then clears.
    internal static readonly WeatherTimeline Storm = new(7, new WeatherRates { WetSeconds = 4, PuddleSeconds = 10, DrySeconds = 15, DrainSeconds = 30 },
        new WeatherKey(0) { Sun = 1, Wind = new(1, 0) },
        new WeatherKey(300) { Rain = 1, Storm = 1, Sun = 0, Wind = new(5, 0), Gusts = .6f },
        new WeatherKey(1500) { Rain = 1, Storm = 1, Sun = 0, Wind = new(5, 0), Gusts = .6f },
        new WeatherKey(1800) { Sun = 1, Wind = new(1, 0) });

    private static EnvironmentMap? _sky;

    // An overcast dome that is brighter overhead, with a pale glow toward the sun.
    private static EnvironmentMap Bake()
    {
        const int width = 128, height = 64;
        var radiance = new Vector3[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                double latitude = (.5 - (y + .5) / height) * Math.PI;
                double longitude = ((x + .5) / width - .5) * Math.Tau;
                var d = new Vector3((float)(Math.Cos(latitude) * Math.Sin(longitude)), (float)Math.Sin(latitude),
                    (float)(Math.Cos(latitude) * Math.Cos(longitude)));
                float up = MathF.Max(d.Y, 0), glow = MathF.Pow(MathF.Max(Vector3.Dot(d, ToSun), 0), 16);
                radiance[y * width + x] = new Vector3(.16f, .18f, .22f) * (.35f + up) + new Vector3(.9f, .85f, .75f) * glow
                    + (d.Y < 0 ? new Vector3(.05f, .045f, .04f) : Vector3.Zero);
            }
        return EnvironmentMap.Bake(width, height, radiance, size: 24, samples: 64);
    }

    internal static Scene Build(int width, int height, int[] f)
    {
        int variant = f[0], ticks = f[1];
        float wind = f.Length > 2 ? f[2] : 0;
        var lift = new Vector3(0, f.Length > 3 ? f[3] : 0, 0);
        var result = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(Eye + lift, Target + lift, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, .1f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(new(0, 0, 0), ToSun, 24, 2048),
                new(Eye + lift, ticks / 60f), new(ToSun, 1), default, default),
            ClearColor = new(.2f, .25f, .3f, 1),
            Environment = new EnvironmentLighting(_sky ??= Bake()),
        };
        var shelters = new[] { Roof };
        var windVector = new Vector2(wind, 0);
        result.Weather = variant switch
        {
            Wet => new Weather { Wetness = 1, Wind = windVector, Shelters = shelters },
            Puddles => new Weather { Wetness = 1, Puddles = .55f, Shelters = shelters },
            Snow => new Weather { SnowCover = .9f, Shelters = shelters },
            Flash => new Weather { Lightning = .6f, Shelters = shelters },
            Rain => new Weather { Rain = 1, Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            Clear => new Weather { Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            Snowfall => new Weather { Snow = 1, SnowCover = .9f, Wind = windVector, Shelters = shelters },
            Driven => new Weather { Wetness = 1, ShelteredWetness = .7f, Shelters = shelters },
            Timeline => Storm.Render(ticks, shelters),
            // A canopy over the whole yard: no drops fall, no haze, and the ground stays dry.
            Porch => new Weather { Rain = 1, Snow = .5f, Wetness = 1, Puddles = .55f, Shelters = [Canopy] },
            PorchClear => new Weather { Wetness = 1, Puddles = .55f, Shelters = [Canopy] },
            // Rain on puddles without the atmosphere: ripples but no streaks.
            Ripples => new Weather { Rain = 1, Wetness = 1, Puddles = .55f, Shelters = shelters },
            // The rain of a game that draws its own drops: haze and rings without streaks.
            OwnDrops => new Weather { Rain = 1, Streaks = 0, Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            BlackDrops => new Weather { Rain = 1, DropColor = default, Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            BrightDrops => new Weather { Rain = 1, DropColor = new(3), Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            RingsOnly => new Weather { Ripples = 1, Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            Downpour => new Weather { Rain = 1, StreakWeight = 1, Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            Deep => new Weather { Rain = 1, StreakDepth = 1, Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            Flurry => new Weather { Snow = 1, FlakeVariety = 1, SnowCover = .9f, Wind = windVector, Shelters = shelters },
            Painted => new Weather { Rain = 1, StreakDepth = 1, Strokes = 1, Wetness = 1, Puddles = .55f, Wind = windVector, Shelters = shelters },
            PaintedSnow => new Weather { Snow = 1, FlakeVariety = 1, Strokes = 1, SnowCover = .9f, Wind = windVector, Shelters = shelters },
            OwnFlakes => new Weather { Snow = 1, Flakes = 0, SnowCover = .9f, Wind = windVector, Shelters = shelters },
            _ => null
        };
        // Falling rain and snow draw in the atmosphere stage. A clear atmosphere adds no fog.
        if (variant is Rain or Clear or Snowfall or Timeline or Porch or PorchClear or >= OwnDrops)
            result.Atmosphere = new Atmosphere { Density = 0, Ambient = new(.05f, .055f, .065f), Steps = 4, LocalLights = 0 };
        result.Add(Sky, Matrix4x4.CreateScale(100), Vector4.One);
        result.Add(Stone, Matrix4x4.CreateScale(40, 1, 40) * Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One);
        result.Add(Plaster, Matrix4x4.CreateScale(Wall.Size) * Matrix4x4.CreateTranslation(Wall.Center), Vector4.One);
        var roof = (Roof.Min + Roof.Max) / 2;
        result.Add(Plaster, Matrix4x4.CreateScale(Roof.Max - Roof.Min) * Matrix4x4.CreateTranslation(roof), Vector4.One);
        return result;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame) => Renderer.Render(Build(width, height, frame));
#else
    // Usage: width height quality repeats frame... Each frame prints its plan and the median wall time.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]), repeats = int.Parse(args[3]);
        using var host = new NativeHost(width, height, true, "Weather", args[2]) { ProfileFrames = true };
        for (int i = 0; i < args.Length - 4; i++)
        {
            var frame = args[i + 4].Split(',').Select(int.Parse).ToArray();
            var scene = Build(width, height, frame);
            host.Draw(scene, $"{i}.png");
            var times = new double[repeats];
            for (int r = 0; r < repeats; r++)
            {
                long start = Stopwatch.GetTimestamp();
                host.Draw(scene);
                times[r] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            Array.Sort(times);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                stages = host.LastPlan.Stages.ToArray().Select(s => s.ToString()).ToArray(),
                format = host.WorldFormat, ms = repeats > 0 ? times[repeats / 2] : 0
            }));
        }
    }
#endif
}
