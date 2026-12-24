using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The calendar. One errand takes a year: the courier leaves as the leaves sprout and comes home through the snow. Season,
/// sun and weather all follow from the tick, so a seek shows the same day.
/// </summary>
internal static class Almanac
{
    public const int TicksPerYear = 2400;
    /// <summary>Years after the first day of spring at tick 0.</summary>
    private const double Start = .03;

    public static double Years(double tick) => Start + tick / TicksPerYear;
    public static Season Season(double tick) => Mantis.Core.Season.After(Years(tick));
    /// <summary>The tick of a time in years after the first day of spring.</summary>
    public static int TickOf(double years) => (int)Math.Round((years - Start) * TicksPerYear);
    /// <summary>Whole days since January 1st, so that the sun stands still for a few ticks and its shadows can be kept.</summary>
    public static double Day(double tick) => Math.Floor(80 + Years(tick) * 365.2422);

    public static string Name(double tick) => (int)(Years(tick) % 1 * 4) switch { 0 => "spring", 1 => "summer", 2 => "autumn", _ => "winter" };

    /// <summary>
    /// A shower in April, a still summer, wind in autumn and snow from the first days of winter until it thaws. Surfaces
    /// react within seconds, because a month lasts three.
    /// </summary>
    public static WeatherTimeline Weather { get; } = new(31,
        new WeatherRates { WetSeconds = 1.2f, DrySeconds = 9, PuddleSeconds = 6, DrainSeconds = 5, SnowSeconds = 3.2f, MeltSeconds = 4 },
        new WeatherKey(0) { Wind = new(6, 2), Gusts = 1, Temperature = 9 },
        On(.085) with { Wind = new(6, 2), Gusts = 1, Temperature = 9 },
        On(.105) with { Rain = .75f, Sun = .35f, Wind = new(8, 3), Gusts = 1, Temperature = 11 },
        On(.15) with { Rain = .75f, Sun = .35f, Wind = new(8, 3), Gusts = 1, Temperature = 12 },
        On(.175) with { Wind = new(5, 2), Gusts = .8f, Temperature = 15 },
        On(.27) with { Wind = new(4, 1.5f), Gusts = .7f, Temperature = 23 },
        On(.46) with { Wind = new(4, 1.5f), Gusts = .7f, Temperature = 20 },
        On(.58) with { Wind = new(8, 3), Gusts = 1, Temperature = 11 },
        On(.71) with { Sun = .85f, Wind = new(8, 3), Gusts = 1, Temperature = 6 },
        On(.755) with { Sun = .5f, Wind = new(4, 1.5f), Gusts = .6f, Temperature = -1 },
        On(.775) with { Snow = 1, Sun = .3f, Wind = new(4, 1.5f), Gusts = .6f, Temperature = -4 },
        On(.85) with { Snow = 1, Sun = .3f, Wind = new(4, 1.5f), Gusts = .6f, Temperature = -5 },
        On(.89) with { Wind = new(3, 1), Gusts = .6f, Temperature = -5 },
        On(.955) with { Wind = new(3, 1), Gusts = .6f, Temperature = -2 },
        On(.985) with { Wind = new(5, 2), Gusts = .8f, Temperature = 8 });
    /// <summary>The strongest gust of the year, in units per second. Plants leave their mesh by no more than it can bend them.</summary>
    public const float Gale = 1.5f * 8.6f;

    private static WeatherKey On(double years) => new(TickOf(years));
}
