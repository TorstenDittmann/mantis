using System.Globalization;
using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>Drawing variants for timing, from RIDGEWAY_VARIANT, such as "nograss,forest=3". The simulation never reads them.</summary>
internal static class Timing
{
    private static readonly Dictionary<string, float> Knobs = (Environment.GetEnvironmentVariable("RIDGEWAY_VARIANT") ?? "")
        .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(static p => p.Split('='))
        .ToDictionary(static p => p[0], static p => p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 1);

    public static bool Has(string name) => Knobs.ContainsKey(name);
    public static float Value(string name, float normal) => Knobs.GetValueOrDefault(name, normal);

    // An even wood on every slope below 45 degrees, with a lane along the courier's way from the cut to the depot.
    public static TerrainScatter Pines(TerrainScatter normal) => !Has("forest") ? normal :
        new(3, Value("forest", 3), static (p, slope) => slope < 1 && MathF.Abs(p.Z - (2.5f + (p.X + 2) * .033f)) > 3 ? 1 : 0)
        { Jitter = .6f, MinScale = .7f, MaxScale = 1.5f };
}
