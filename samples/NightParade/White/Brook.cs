using System.Numerics;
using Mantis.Core;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.White;

/// <summary>
/// The stream below the doll bridge. It comes out of the meadows of the white valley, runs under the road in a small ravine and falls over stones to the western sea.
/// The land asks <see cref="Dig"/> after it has made its roads, so the road ends at both sides of the water and the bridge closes the gap.
/// </summary>
internal static class Brook
{
    /// <summary>The line of the water from its spring to the sea: east, height, south, and half the width of the water.</summary>
    private static readonly (float X, float Y, float Z, float Half)[] Way =
    [
        (-1392, 4.5f, 216, .7f), (-1416, 4.2f, 205, 1.1f), (-1440, 3.8f, 201, 1.4f), (-1462, 2.3f, 206, 1.6f), (-1482, 1.75f, 216, 1.7f), (-1502, 1.2f, 228, 1.9f), (-1522, .85f, 241, 2.1f), (-1541, .62f, 253, 2.4f), (-1560, .45f, 260, 2.5f),
        (-1579, .25f, 264, 2.4f), (-1598, .0f, 260, 2.7f), (-1617, -.4f, 253, 2.3f), (-1636, -1.3f, 247, 2.0f), (-1654, -3.0f, 245, 1.9f), (-1671, -5.2f, 248, 2.1f), (-1688, -7.9f, 252, 2.6f), (-1704, -10.6f, 255, 3.4f), (-1722, -12.6f, 257, 4.5f)
    ];
    private static readonly Lazy<(Vector3 At, float Half)[]> Line = new(() =>
    {
        // A smooth line through all of them, a point for each two metres.
        var all = new List<(Vector3, float)>(); Vector4 Of(int i) { var w = Way[Math.Clamp(i, 0, Way.Length - 1)]; return new(w.X, w.Y, w.Z, w.Half); }
        for (int i = 0; i + 1 < Way.Length; i++) for (int k = 0; k < 10; k++) { float t = k / 10f, t2 = t * t, t3 = t2 * t; Vector4 a = Of(i - 1), b = Of(i), c = Of(i + 1), d = Of(i + 2), p = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3); float y = float.Lerp(b.Y, c.Y, t); all.Add((new(p.X, y, p.Z), p.W + .35f * (SeededNoise.Value(new Vector2(p.X / 5, 3), 1351) - .5f))); }
        var end = Of(Way.Length - 1); all.Add((new(end.X, end.Y, end.Z), end.W)); return [.. all];
    });

    private static bool Near(float x, float z) => x is > -1745 and < -1372 && z is > 175 and < 295;
    /// <summary>Metres to the edge of the water, less than nothing in it, and how high the water stands there.</summary>
    private static (float Edge, float Level, float Half) At(float x, float z)
    {
        if (!Near(x, z)) return (99, 0, 1); var line = Line.Value; float best = float.MaxValue, level = 0, half = 1; for (int i = 0; i + 1 < line.Length; i++)
        {
            var (a, wa) = line[i]; var (b, wb) = line[i + 1]; float dx = b.X - a.X, dz = b.Z - a.Z, t = Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / (dx * dx + dz * dz), 0, 1), ox = a.X + dx * t - x, oz = a.Z + dz * t - z, off = ox * ox + oz * oz; if (off < best) (best, level, half) = (off, a.Y + (b.Y - a.Y) * t, wa + (wb - wa) * t);
        }
        return (MathF.Sqrt(best) - half, level, half);
    }
    public static float Edge(float x, float z) => At(x, z).Edge;
    /// <summary>The place in the water that is nearest to somebody. One hears it from there.</summary>
    public static Vector3 Nearest(Vector3 from) => Line.Value.MinBy(p => Exact.Far(p.At, from)).At;
    public static float Level(float x, float z) => At(x, z).Level;

    /// <summary>The land with the water in it.</summary>
    public static float Dig(float x, float z, float land)
    {
        var (edge, level, half) = At(x, z); if (edge > 26) return land; float rough = SeededNoise.Value(new Vector2(x / 2.6f, z / 2.6f), 1352) - .5f;
        if (edge < 0) { float in_ = MathF.Min(1, -edge / half); return level + .06f - (.62f + .22f * rough) * (1 - (1 - in_) * (1 - in_)); }
        // Where the land lies lower than the water, a bank holds it. Where it lies higher, it falls to the water in a slope that one can climb.
        float bank = level + .06f + .34f * Easing.Smooth(edge / .9f), up = bank + MathF.Max(0, edge - .7f) * (.80f + .35f * rough), low = Exact.Mix(bank, land, Easing.Smooth((edge - 3) / 14)); return land > bank ? MathF.Min(land, up) : low;
    }

    /// <summary>The same as the water that one sees. The bed of its path is the bank, and the water stands half a metre below it.</summary>
    public static River Water() => new(new TerrainPath(Line.Value.Select(p => p.At + new Vector3(0, .5f, 0)).ToArray(), Line.Value.Select(p => MathF.Max(.8f, p.Half) * 3f).ToArray(), 1.5f, .9f), 1.1f, .5f, [.. Stones.Select(s => new Vector3(s.At.X, s.At.Z, s.Radius))]) { Margin = .5f };

    /// <summary>A place in the water: metres from the bridge, down the stream above zero, and which way it runs there.</summary>
    public static (Vector3 At, Vector3 Ahead) Run(float down)
    {
        var line = Line.Value; int i = Bridge; while (down > 0 && i < line.Length - 2) { float long_ = Exact.Far(line[i].At, line[i + 1].At); if (down < long_) break; down -= long_; i++; } while (down < 0 && i > 0) { i--; down += Exact.Far(line[i].At, line[i + 1].At); }
        var way = line[i + 1].At - line[i].At; float all = Exact.Length(way with { Y = 0 }); return (line[i].At + way * (down / all), Vector3.Normalize(way with { Y = 0 }));
    }
    private static int Bridge => 80;

    /// <summary>Stones that stand out of the water, more of them where it falls.</summary>
    public static readonly (Vector3 At, float Radius)[] Stones = [.. Enumerable.Range(0, 74).Select(i =>
    {
        float d = -150 + i * 4.1f + 3 * SeededNoise.At(i, 1, 1353); var (at, ahead) = Run(d); float half = Way.MinBy(w => Abs(w.X - at.X)).Half, side = (SeededNoise.At(i, 2, 1353) * 2 - 1) * (half + .7f), r = .20f + .55f * SeededNoise.At(i, 3, 1353) * SeededNoise.At(i, 4, 1353) + (d > 70 ? .18f : 0); return (at + new Vector3(ahead.Z, 0, -ahead.X) * side, r);
    }).Where(s => Abs(s.Item1.X + 1560) > 5)];
    public static IEnumerable<Pillar> Boulders => Stones.Select(s => { float bed = Ground.Height(s.At.X, s.At.Z), level = Level(s.At.X, s.At.Z); return new Pillar(s.At with { Y = bed }, s.Radius, MathF.Max(.25f, level - bed + .10f + s.Radius * .7f), Pillar.Boulder); });
}
