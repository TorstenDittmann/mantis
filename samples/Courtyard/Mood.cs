using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Light and weather for one visit. The renderer's sun is white and always as bright as itself, so a
/// condition sets how much of it reaches the image with the white balance and the exposure. Every other
/// source is written down as it should look and divided by the same factor. See the README.
/// </summary>
public sealed class Mood
{
    public string Name { get; private set; } = "";
    public Vector3 Sun { get; private init; }
    /// <summary>Sunlight in the image, in stops, for a white surface that faces the sun.</summary>
    public float SunStops { get; private init; }
    public float Temperature { get; private init; }
    public float Tint { get; private init; }
    public Vector3 Zenith { get; private init; }
    public Vector3 Horizon { get; private init; }
    public Vector3 Glow { get; private init; }
    public Vector3 Bounce { get; private init; }
    public Vector3 Fog { get; private init; }
    public float FogDensity { get; private init; }
    public float FogSun { get; private init; }
    public float Lamps { get; private init; }
    /// <summary>Extra stops while the camera stands in the passage and in the hall.</summary>
    public float PassageStops { get; private init; }
    public float HallStops { get; private init; }
    public WeatherTimeline? Weather { get; private set; }
    public bool Wet => Weather != null;
    /// <summary>The rain's gray sky, with or without the rain.</summary>
    public bool Overcast => FogSun == 0;

    /// <summary>The rain has fallen this long before the visit starts, so the paving is already soaked.</summary>
    public const int Soak = 9000;

    private static readonly Mood[] Lights =
    [
        new()
        {
            Name = "daylight", Sun = Vector3.Normalize(new(-.58f, .66f, .42f)), SunStops = .55f, Temperature = .1f, Tint = 0,
            Zenith = new(.15f, .25f, .45f), Horizon = new(.46f, .53f, .62f), Glow = new(.9f, .8f, .6f), Bounce = new(.2f, .165f, .125f),
            Fog = new(.1f, .12f, .15f), FogDensity = .0025f, FogSun = .7f, Lamps = 0, PassageStops = .8f, HallStops = 1.2f
        },
        new()
        {
            Name = "sunset", Sun = Vector3.Normalize(new(-.88f, .3f, .3f)), SunStops = .75f, Temperature = .62f, Tint = .06f,
            Zenith = new(.07f, .1f, .21f), Horizon = new(.5f, .27f, .17f), Glow = new(2.4f, 1, .32f), Bounce = new(.1f, .066f, .05f),
            Fog = new(.075f, .05f, .05f), FogDensity = .006f, FogSun = .9f, Lamps = .8f, PassageStops = .8f, HallStops = 1.3f
        },
        new()
        {
            Name = "rain", Sun = Vector3.Normalize(new(-.3f, .9f, .3f)), SunStops = -4, Temperature = -.1f, Tint = 0,
            Zenith = new(.25f, .3f, .37f), Horizon = new(.35f, .39f, .45f), Glow = default, Bounce = new(.08f, .078f, .075f),
            Fog = new(.13f, .15f, .18f), FogDensity = .006f, FogSun = 0, Lamps = 2.5f, PassageStops = .7f, HallStops = 1.1f,
            Weather = new WeatherTimeline(311, new WeatherKey(0) { Rain = .75f, Wind = new(1.4f, -.9f), Gusts = .35f, Sun = 0, Temperature = 11 })
        }
    ];

    /// <summary>Daylight, sunset and rain, then the rain's light on dry stone as a reference for the wet surfaces.</summary>
    public static readonly Mood[] All = [.. Lights, Lights[2].Dried()];

    private Mood Dried()
    {
        var dry = (Mood)MemberwiseClone();
        dry.Name = "dry";
        dry.Weather = null;
        return dry;
    }

    public ColorGrading Grading => new(Temperature, Tint, 1.06f, 1.04f);
    /// <summary>What the exposure and white balance do to scene light before any local adaptation.</summary>
    public Vector3 Factor => Grading.Balance * Exp2(SunStops);
    /// <summary>Scene radiance that ends up as the given light in the image.</summary>
    public Vector3 Seen(Vector3 light) => light / Factor;

    private static float Exp2(float stops) => Pow(2, stops);

    public Vector3 Sky(Vector3 n)
    {
        if (n.Y < -.02f) return Bounce;
        float h = Pow(1 - Math.Clamp(n.Y, 0, 1), 3.2f);
        var light = Vector3.Lerp(Zenith, Horizon, h);
        float toward = MathF.Max(0, Vector3.Dot(n, Sun));
        light += Glow * (.5f * Pow(toward, 24) + .16f * Pow(toward, 4)) * (.3f + .7f * h);
        // Thin cloud: domain-warped noise on a high layer, bright toward the sun.
        float stretch = 1 / (n.Y + .18f);
        float x = n.X * stretch, z = n.Z * stretch;
        float warp = Fbm(x * 1.1f + 5, z * 1.1f);
        float cloud = Smooth((Fbm(x * 1.7f + warp * 1.3f, z * 2.6f + 3) - (Overcast ? .28f : .5f)) * (Overcast ? 1.6f : 2.6f)) * (Overcast ? .75f : .6f);
        var lit = Overcast ? Zenith * .62f : Vector3.Lerp(Horizon * 1.25f, new Vector3(.95f, .95f, .97f) * (Lamps > 0 ? .42f : .78f), .5f) + Glow * .2f * Pow(toward, 3);
        return Vector3.Lerp(light, lit, cloud * Math.Clamp(n.Y * 9 + .15f, 0, 1));
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static float Fbm(float x, float y) =>
        .5f * Architecture.Noise(x, y) + .27f * Architecture.Noise(x * 2.1f + 7, y * 2.1f) +
        .14f * Architecture.Noise(x * 4.3f, y * 4.3f + 11) + .09f * Architecture.Noise(x * 8.7f + 3, y * 8.7f);

    public EnvironmentMap Bake(Func<Vector3, Vector3> light)
    {
        const int width = 128, height = 64;
        var pixels = new Vector3[width * height];
        for (int v = 0; v < height; v++)
        for (int u = 0; u < width; u++) pixels[v * width + u] = Vector3.Max(Seen(light(Toward((u + .5f) / width, (v + .5f) / height))), Vector3.Zero);
        return EnvironmentMap.Bake(width, height, pixels, size: 32, samples: 64);
    }

    /// <summary>Direction of an equirectangular pixel: +X in the middle, +Z three quarters across.</summary>
    public static Vector3 Toward(float u, float v)
    {
        float a = (u - .5f) * Tau, b = (.5f - v) * PI;
        return new(Cos(b) * Cos(a), Sin(b), Cos(b) * Sin(a));
    }

    /// <summary>
    /// The square seen from its middle: sky above the eaves, sunlit or gray walls around it. Reflections
    /// and fill light then come from masonry at the sides instead of from an open horizon.
    /// </summary>
    public Vector3 Square(Vector3 n)
    {
        float rim = n.X < -.35f && n.X < -Abs(n.Z) * .8f ? .28f : .62f;
        float up = n.Y / MathF.Max(.05f, new Vector2(n.X, n.Z).Length());
        var sky = Sky(n);
        if (up > rim + .06f) return sky;
        var wall = new Vector3(.5f, .4f, .28f);
        float facing = MathF.Max(0, -Vector3.Dot(Vector3.Normalize(new(n.X, 0, n.Z)), Sun));
        var direct = Grading.Balance * Exp2(SunStops) * facing * .55f;
        var shaded = wall * (direct + (Zenith + Horizon) * .42f);
        if (n.Y < 0) shaded = Vector3.Lerp(shaded, Bounce, Math.Clamp(-n.Y * 4, 0, 1));
        return Vector3.Lerp(shaded, sky, Math.Clamp((up - rim) / .06f, 0, 1));
    }
}
