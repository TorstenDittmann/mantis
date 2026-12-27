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

// A sunlit doorway in fog. Frame fields: variant, steps (zero picks the host tier), shadow mode
// (0 single map, 1 cascades), clouds, time in ticks, HDR, half resolution,
// frames of temporal anti-aliasing before the picture. The last two may be left out.
internal static partial class Program
{
    internal const int Clear = 0, Fog = 1, Smoke = 2, Dark = 3, SunlessClear = 4, Sunless = 5, SunlessLamp = 6;
    // The same lamp with half its scatter, with half the scale of all lights, with no scatter and with no scale.
    internal const int HalfScatter = 7, HalfLights = 8, NoScatter = 9, NoLights = 10;
    // A spotlight in fog that thins with height, the same without fog, and the lamp without fog.
    internal const int SpotFog = 11, SpotClear = 12, LampClear = 13;
    // The lamp inside a ball of even smoke, which is stepped, and the lamp in fog with a volume too thin to see.
    internal const int SteppedLamp = 14, FaintVolume = 15, DenseLamps = 16;
    internal const int DirectRow = 17, MaskedRow = 18;
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.3f, .3f, .3f, 1), 0, 1)
    };
    private static readonly Mesh Sky = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky };

    internal static readonly Vector3 ToSun = Vector3.Normalize(new(-.35f, .45f, -1));
    internal static readonly Vector3 Eye = new(1.2f, 1.7f, 7);

    // The wall spans x in [-6, 6], y in [0, 6] and z in [-0.2, 0.2], with a 2 x 3 doorway at x = 0.
    internal static readonly (Vector3 Center, Vector3 Size)[] Wall =
    [
        (new(-3.5f, 3, 0), new(5, 6, .4f)),
        (new(3.5f, 3, 0), new(5, 6, .4f)),
        (new(0, 4.5f, 0), new(2, 3, .4f)),
    ];

    internal static Scene Build(int width, int height, int[] f)
    {
        int variant = f[0], steps = f[1], cascades = f[2], clouds = f[3], ticks = f[4], hdr = f[5];
        float seconds = ticks / 60f;
        bool half = f.Length > 6 && f[6] != 0;
        var eye = variant >= DirectRow && ticks != 0 ? new Vector3(-4, 2, 5) : Eye;
        // An indoor scene has a zero sun direction. Its default-material wall also reads the cloud shadow.
        bool sunless = variant >= SunlessClear;
        var result = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1.4f, 0), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, .1f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(new(0, 0, 0), ToSun, 30, 2048),
                new(eye, seconds), new(sunless ? default : ToSun, 1), default, default),
            ClearColor = new(.2f, .25f, .3f, 1),
            HdrExposure = hdr != 0 ? 0 : null,
            Temporal = Warm(f) != 0 ? new TemporalAntialiasing() : null,
        };
        if (cascades != 0)
            result.SunShadows = new SunShadows { Cascades = 3, Distance = 40, Resolution = 1024, ContactLength = 0 };
        if (variant is not (Clear or SunlessClear or SpotClear or LampClear))
        {
            result.Atmosphere = new Atmosphere
            {
                Density = variant == Smoke ? .01f : variant == SteppedLamp ? 0 : .06f, Falloff = variant == SpotFog ? .25f : 0, Albedo = new(.9f, .9f, .9f), Anisotropy = .5f,
                SunIntensity = variant == Dark ? 0 : 1, Ambient = sunless ? new(.1f, .2f, .2f) : new(.02f, .02f, .025f), Distance = 40, Steps = steps, HalfResolution = half,
                LocalLights = variant is Smoke or SunlessLamp or HalfScatter or NoScatter or SpotFog or SteppedLamp or FaintVolume or >= DenseLamps ? 1 : variant == HalfLights ? .5f : 0,
                Volumes = variant == Smoke
                    ? [new FogVolume(new(-2, 1.2f, 3), 1.4f, 1.5f, new(.6f, .6f, .6f)) { Drift = new(0, .4f, .1f) }]
                    : variant == SteppedLamp ? [new FogVolume(new(2.5f, 1, 3), 3, .1f, new(.9f, .9f, .9f)) { Billows = 0 }]
                    : variant == FaintVolume ? [new FogVolume(new(0, 1, 3), 2, 1e-4f, Vector3.One)] : [],
                Clouds = clouds != 0
                    ? new CloudLayer { Coverage = .5f, Base = 40, Thickness = 20, Density = .05f, FeatureSize = 3,
                                       Wind = new(3, 1), Shadow = 1 }
                    : null
            };
        }
        if (variant is DirectRow or MaskedRow)
        {
            // Same row across the doorway, with a shadowed lamp behind the wall. Put the lamps on
            // both sides of channel and texel boundaries by interleaving lights on an unseen layer.
            int[] slots = [0, 23, 24, 47, 48, 71, 72, 95, 96];
            var row = Enumerable.Range(0, slots.Length).Select(i =>
                LocalLight.Point(new(i - 4, 2, i == 8 ? -1 : 2), new(2, 1, .5f), i == 8 ? 8 : 2, shadows: i == 8)).ToArray();
            result.LocalLights = row;
            if (variant == MaskedRow)
            {
                var other = LocalLight.Point(eye, Vector3.One, 2) with { Layers = 2 };
                var padded = Enumerable.Repeat(other, slots[^1] + 1).ToArray();
                for (int i = 0; i < row.Length; i++) padded[slots[i]] = row[i];
                result.LocalLights = padded;
            }
        }
        else if (variant == DenseLamps)
            result.LocalLights = Enumerable.Repeat(LocalLight.Point(new(2.5f, 1, 3), new Vector3(4, 2, .6f) / 80, 4, false), 80).ToArray();
        else if (variant is Smoke or >= SunlessLamp)
            result.LocalLights = variant is SpotFog or SpotClear
                ? [LocalLight.Spot(new(2.5f, 2.5f, 3), new(4, 2, .6f), 4, Vector3.Normalize(new(-.5f, -1, .2f)), .4f, .8f)]
                : [LocalLight.Point(new(2.5f, 1, 3), new(4, 2, .6f), 4, false) with
                { Scatter = variant == HalfScatter ? .5f : variant == NoScatter ? 0 : 1 }];
        // The sky dome stays out of the depth prepass, so the fog reaches its full distance there.
        // HDR needs physical materials, so HDR frames show the clear color instead.
        if (hdr == 0) result.Add(Sky, Matrix4x4.CreateScale(100), Vector4.One);
        var floor = Matrix4x4.CreateScale(80, 1, 80) * Matrix4x4.CreateTranslation(0, -.5f, 0);
        // A floor without shadows still stops the fog: the depth prepass draws it with an atmosphere.
        result.Batches.Add(new(Stone, [new(floor, Vector4.One)]) { Passes = RenderPass.Color });
        result.Add(sunless ? Geometry.Cube : Stone, Wall.Select(w => new Instance(
            Matrix4x4.CreateScale(w.Size) * Matrix4x4.CreateTranslation(w.Center), Vector4.One)).ToArray());
        return result;
    }

    private static int Warm(int[] f) => f.Length > 7 ? f[7] : 0;

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame)
    {
        for (int i = 1; i < Warm(frame); i++) Renderer.Render(Build(width, height, frame));
        Renderer.Render(Build(width, height, frame));
    }
#else
    // Usage: width height quality repeats frame... Each frame prints its plan, steps and the median
    // wall time over the repeats of the first four frames, measured to an idle GPU.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]), repeats = int.Parse(args[3]);
        using var host = new NativeHost(width, height, true, "Atmosphere", args[2]) { ProfileFrames = true };
        for (int i = 0; i < args.Length - 4; i++)
        {
            var frame = args[i + 4].Split(',').Select(int.Parse).ToArray();
            var scene = Build(width, height, frame);
            for (int w = 1; w < Warm(frame); w++) host.Draw(scene);
            host.Draw(scene, $"{i}.png");
            int timed = i < 4 ? repeats : 0;
            var times = new double[timed];
            for (int r = 0; r < timed; r++)
            {
                long start = Stopwatch.GetTimestamp();
                host.Draw(scene);
                times[r] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            Array.Sort(times);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                stages = host.LastPlan.Stages.ToArray().Select(s => s.ToString()).ToArray(),
                steps = host.AtmosphereSteps, format = host.WorldFormat, driver = host.Driver,
                ms = timed > 0 ? times[repeats / 2] : 0
            }));
        }
    }
#endif
}
