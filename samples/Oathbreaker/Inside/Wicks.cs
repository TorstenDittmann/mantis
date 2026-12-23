using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>Where the wicks of the candle holders stand, for the carver and for the flames.</summary>
internal static class Wicks
{
    private static float Any(int i, int seed) { float s = Sin(i * 127.1f + seed * 311.7f) * 43758.547f; return s - Floor(s); }

    /// <summary>A standing holder of seven, as tall as a man: the foot of each candle and its height.</summary>
    public static readonly (Vector3 Foot, float Tall)[] Tree = [.. Enumerable.Range(-3, 7).Select(i => (new Vector3(i * .155f, 1.56f - .012f * i * i * 1.6f, 0), .09f + .15f * Any(i, 1)))];
    /// <summary>A ring of twelve that hangs from the vault. The origin is the middle of the ring.</summary>
    public static readonly (Vector3 Foot, float Tall)[] Crown = [.. Enumerable.Range(0, 12).Select(i => (new Vector3(1.25f * Cos(i * Tau / 12), .085f, 1.25f * Sin(i * Tau / 12)), .08f + .13f * Any(i, 2)))];
    /// <summary>A holder of three that stands on a table.</summary>
    public static readonly (Vector3 Foot, float Tall)[] Table = [(new(-.130f, .350f, 0), .11f), (new(0, .425f, 0), .15f), (new(.130f, .350f, 0), .07f)];
    /// <summary>Hills of wax on the ground, where candles have burned on top of older candles for years.</summary>
    public static readonly (Vector3 Foot, float Tall, float Thick)[][] Hills = [Hill(9, .24f, 3), Hill(15, .36f, 4), Hill(6, .15f, 5)];
    private static (Vector3, float, float)[] Hill(int count, float reach, int seed) =>
        [.. Enumerable.Range(0, count).Select(i => { float r = reach * Sqrt((i + .3f) / count), a = i * 2.39996f + seed, tall = (.09f + .26f * Any(i, seed)) * (1.15f - .6f * r / reach); return (new Vector3(r * Cos(a), 0, r * Sin(a)), tall, .019f + .017f * Any(i, seed + 9)); })];
    /// <summary>The height of the ground of wax under a hill.</summary>
    public static float Mound(float r, float reach) => .11f * Exp(-r * r / (reach * reach * .7f));
}
