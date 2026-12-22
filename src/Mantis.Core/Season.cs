using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// The time of the year for every plant of a scene. Leaves sprout, turn, fall and sprout again with it, and each plant
/// keeps its own date. Vertex functions read it with seasonAt and seasonLeaf. See docs/seasons.md.
/// </summary>
/// <remarks>
/// A season is a value for one moment. Derive it from the tick, never from a wall clock, and a seek shows the same plants
/// as playing up to that tick. It uses only basic arithmetic and an integer hash, so gameplay can read it in a tick.
/// </remarks>
public sealed record Season
{
    /// <summary>Colors of young leaves relative to those of summer.</summary>
    public static readonly Vector3 Young = new(1.45f, 1.3f, .7f);

    /// <summary>
    /// Part of the year that has passed since the first day of spring, in [0, 1). Summer begins at .25, autumn at .5 and
    /// winter at .75.
    /// </summary>
    public float Year { get; init; }
    /// <summary>Most that one plant is early or late, as a part of the year from 0 to .1. The default is a week.</summary>
    public float Spread { get; init; } = .02f;

    /// <summary>The season after any number of years, counted from the first day of spring.</summary>
    public static Season After(double years, float spread = .02f)
    {
        if (!double.IsFinite(years)) throw new ArgumentOutOfRangeException(nameof(years), "Expected a finite time.");
        float year = (float)(years - Math.Floor(years));
        // Rounding can reach a whole year.
        return new() { Year = year >= 1 ? 0 : year, Spread = spread };
    }

    /// <summary>The season on a day of the calendar year. 80 is the first day of spring in the north, and of autumn in the south.</summary>
    public static Season OnDay(double dayOfYear, bool south = false, float spread = .02f) =>
        After((dayOfYear - 80) / 365.2422 + (south ? .5 : 0), spread);

    /// <summary>What this season does to the plant that stands at a place.</summary>
    public PlantSeason At(Vector3 root)
    {
        // Matches seasonAt in src/Mantis.Graphics/Shaders/season.glsl.
        float y = Year + Spread * (2 * Hash((int)MathF.Floor(root.X * 4), (int)MathF.Floor(root.Z * 4)) - 1);
        y -= MathF.Floor(y);
        float leaves = y < .3f ? Smooth(.03f, .13f, y) : 1 - Smooth(.6f, .73f, y);
        float turned = y < .3f ? 1 - Smooth(.95f, 1.03f, y + 1) : y < .8f ? Smooth(.47f, .62f, y) : 1 - Smooth(.95f, 1.03f, y);
        float young = y < .3f ? 1 - Smooth(.08f, .27f, y) : y < .9f ? 0 : 1;
        return new(leaves, turned, young, y);
    }

    public void Validate()
    {
        if (!(Year is >= 0 and < 1)) throw new ArgumentOutOfRangeException(nameof(Year), "Expected a part of the year in [0, 1).");
        if (!(Spread is >= 0 and <= .1f)) throw new ArgumentOutOfRangeException(nameof(Spread), "Expected a spread in [0, 0.1].");
    }

    private static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static float Hash(int x, int z)
    {
        // Matches mantisWindHash in wind.glsl with this seed.
        const uint Seed = 0xE75386AB; // 283 * 0x9E3779B1
        uint h = Seed ^ (uint)x * 0x85EBCA77u ^ (uint)z * 0xC2B2AE3Du;
        h ^= h >> 16;
        h *= 0x7FEB352Du;
        h ^= h >> 15;
        h *= 0x846CA68Bu;
        h ^= h >> 16;
        return (h >> 8) / 16777216f;
    }
}

/// <summary>One plant in a <see cref="Season"/>.</summary>
/// <param name="Leaves">Share of its leaves that a plant which sheds them has, from 0 in winter to 1 in summer.</param>
/// <param name="Turned">How far its leaves have taken their autumn color. Grass keeps it until spring.</param>
/// <param name="Young">How bright and yellow its leaves still are after spring.</param>
/// <param name="Year">The plant's own part of the year since the first day of spring, for example to let it bloom.</param>
public readonly record struct PlantSeason(float Leaves, float Turned, float Young, float Year)
{
    /// <summary>True while the leaf with this place in the order of falling, from 0 to 1, hangs on the plant. A negative one never falls.</summary>
    public bool Keeps(float order) => order < 0 || order * .998f + .001f < Leaves;

    /// <summary>Linear RGB to multiply a summer leaf by. Leaves that fall first also turn first.</summary>
    public Vector3 Tint(float order, Vector3 autumn)
    {
        float turned = Math.Clamp(Turned * 1.6f - .6f * Math.Clamp(1 - order, 0, 1), 0, 1);
        return Vector3.Lerp(Vector3.Lerp(Vector3.One, Season.Young, Young), autumn, turned);
    }
}
