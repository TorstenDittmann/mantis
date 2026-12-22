using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Weather and fog for one walk, and the light that reaches the street without a lamp of its own: the sky, and
/// the lamplit walls that a reflection finds when the picture itself has no answer.
/// </summary>
internal sealed class Night
{
    /// <summary>The rain has fallen this long before the walk starts, so the street is soaked.</summary>
    public const int Soak = 9000;

    public string Name { get; private init; } = "";
    public WeatherTimeline? Weather { get; private init; }
    public float Fog { get; private init; }

    private static readonly WeatherKey Shower = new(0) { Rain = .8f, Wind = new(.8f, -.5f), Gusts = .3f, Sun = 0, Temperature = 9 };

    public static readonly Night[] All =
    [
        // The last drops fall in the first seconds. The water stays.
        new()
        {
            Name = "after", Fog = .012f,
            Weather = new(312, Shower, new WeatherKey(Soak) { Rain = .5f, Wind = new(.8f, -.5f), Gusts = .3f, Sun = 0, Temperature = 9 },
                new WeatherKey(Soak + 420) { Rain = 0, Wind = new(.5f, -.3f), Gusts = .3f, Sun = 0, Temperature = 9 })
        },
        new() { Name = "rain", Fog = .012f, Weather = new(312, Shower) },
        new()
        {
            Name = "mist", Fog = .06f,
            Weather = new(312, Shower, new WeatherKey(Soak - 600) { Rain = .8f, Sun = 0, Temperature = 9 }, new WeatherKey(Soak - 60) { Rain = 0, Sun = 0, Temperature = 9 })
        },
        // The same night on dry stone, the reference for every wet surface.
        new() { Name = "dry", Fog = .012f }
    ];

    /// <summary>A night sky over a town: torn cloud, lit a little from below, with the moon behind it.</summary>
    public static Vector3 Sky(Vector3 n)
    {
        float up = Math.Clamp(n.Y, 0, 1);
        var light = Vector3.Lerp(new(.03f, .04f, .07f), new(.010f, .017f, .04f), Pow(up, .5f));
        float toward = MathF.Max(0, Vector3.Dot(n, Moon));
        float stretch = 1 / (up + .2f), x = n.X * stretch, z = n.Z * stretch, warp = Fbm(x * .9f + 5, z * .9f);
        float cloud = Smooth((Fbm(x * 1.3f + warp * 1.4f, z * 1.9f + 3) - .36f) * 2.4f);
        light += new Vector3(.5f, .62f, .8f) * (Smooth((toward - .9994f) / .0003f) * 1.6f * (1 - cloud * .8f) + .10f * Pow(toward, 90) + .025f * Pow(toward, 10));
        var lit = new Vector3(.03f, .034f, .045f) + new Vector3(.16f, .2f, .27f) * Pow(toward, 14);
        return Vector3.Lerp(light, lit, cloud * .8f);
    }

    public static readonly Vector3 Moon = Vector3.Normalize(new(-.34f, .52f, -.78f));

    private static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);
    private static float Fbm(float x, float y) => .5f * Houses.Noise(x, y) + .27f * Houses.Noise(x * 2.1f + 7, y * 2.1f) +
        .14f * Houses.Noise(x * 4.3f, y * 4.3f + 11) + .09f * Houses.Noise(x * 8.7f + 3, y * 8.7f);

    /// <summary>Direction of an equirectangular pixel: +X in the middle, +Z three quarters across.</summary>
    public static Vector3 Toward(float u, float v)
    {
        float a = (u - .5f) * Tau, b = (.5f - v) * PI;
        return new(Cos(b) * Cos(a), Sin(b), Cos(b) * Sin(a));
    }

    /// <summary>
    /// The lamplit street as seen from a point in it, for the reflection probes. Each ray walks to a wall, the
    /// paving or the sky and adds up the lamps there, with the globes of the lanterns as soft bright spots.
    /// </summary>
    public static EnvironmentMap Look(Vector3 from)
    {
        const int width = 128, height = 64;
        var pixels = new Vector3[width * height];
        Parallel.For(0, height, v =>
        {
            for (int u = 0; u < width; u++) pixels[v * width + u] = Ray(from, Toward((u + .5f) / width, (v + .5f) / height));
        });
        return EnvironmentMap.Bake(width, height, pixels, size: 32, samples: 64);
    }

    private static Vector3 Ray(Vector3 from, Vector3 way)
    {
        const float step = .2f, eaves = 7.8f;
        var light = Vector3.Zero;
        var p = from;
        var n = Vector3.Zero;
        for (int i = 0; i < 400 && n == default; i++)
        {
            p += way * step;
            if (p.Y > eaves + 1.5f) break;
            float across = p.X - Street.Middle(p.Z);
            if (p.Y < 0) n = Vector3.UnitY;
            else if (p.Y < eaves && Abs(across) > Street.HalfWidth) n = new(-Sign(across), 0, 0);
            else if (p.Z < Street.GateFront) n = Vector3.UnitZ;
            else if (p.Z > Street.South && p.Y < eaves) n = -Vector3.UnitZ;
        }
        if (n == default) light = Sky(way);
        else
        {
            var albedo = n.Y > 0 ? new Vector3(.05f, .048f, .045f) : new Vector3(.26f, .2f, .14f);
            for (int i = 0; i < Street.Posts; i++) light += albedo * Falls(Street.Flame(i));
            for (int i = 0; i < Street.RopeZ.Length; i++) light += albedo * Falls(Street.At(0, Street.RopeZ[i], Street.RopeHeight - Street.RopeDrop)) * .7f;
            light += albedo * .02f;
        }
        for (int i = 0; i < Street.Posts; i++) Spot(Street.Flame(i), 1);
        for (int i = 0; i < Street.RopeZ.Length; i++) Spot(Street.At(0, Street.RopeZ[i], Street.RopeHeight - Street.RopeDrop), .8f);
        return light;

        Vector3 Falls(Vector3 lamp)
        {
            var to = lamp - p;
            float d2 = to.LengthSquared() + .3f, d = Sqrt(d2);
            return d > View.LampRange ? default : View.Flame * View.LampPower * .22f * MathF.Max(0, Vector3.Dot(n, to) / d) / d2;
        }
        // A pixel of the map is wider than a distant globe, so a spot keeps its light and not its size.
        void Spot(Vector3 lamp, float power)
        {
            var to = lamp - from;
            float d = to.Length(), hit = Vector3.Distance(from, p), cos = Vector3.Dot(to / d, way);
            if (d > hit + .6f || cos < .9f) return;
            float size = MathF.Max(.05f, .16f / d), angle = Acos(MathF.Min(1, cos));
            light += View.Flame * power * 5 * Exp(-angle * angle / (size * size)) * MathF.Min(1, .0256f / (d * d) / (size * size));
        }
    }
}
