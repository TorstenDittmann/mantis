using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>The ground of the cove: hills with a river, a sandy beach, a cliff in the east and the sea floor.</summary>
public static class Cove
{
    public const float Half = 128;
    private static readonly TerrainNoise Hills = new(4117, 0, new(46, 3.2f, 3), new(9, .35f, 2));
    private static readonly TerrainNoise Sand = new(903, 0, new TerrainLayer(17, .35f, 2));

    // A quiet stretch, rapids between boulders, and a slow end in the cove.
    private static readonly Vector2[] Fall = [new(-104, 6.4f), new(-60, 4.9f), new(-50, 4.3f), new(-33, 2.1f), new(-10, 1), new(8, 0), new(30, -2.2f)];

    private static float Bank(float z)
    {
        int i = 0;
        while (i < Fall.Length - 2 && z > Fall[i + 1].X) i++;
        return Fall[i].Y + (Fall[i + 1].Y - Fall[i].Y) * Math.Clamp((z - Fall[i].X) / (Fall[i + 1].X - Fall[i].X), 0, 1);
    }

    public static readonly TerrainPath Bed = TerrainPath.Follow((_, z) => Bank(z), [new(-62, -104), new(-47, -82), new(-41, -60), new(-26, -41),
        new(-17, -24), new(-8, -8), new(-3, 8), new(0, 30)], width: 9, shoulder: 7, depth: 1.5f, smoothing: 10, downhill: true);

    /// <summary>Boulders in the rapids: X, Z and radius. They stand to the left and right of the middle.</summary>
    public static readonly Vector3[] Rocks = [.. new (int Point, float Side, float Radius)[]
        { (29, 3.7f, .8f), (33, -3.3f, .9f), (37, 3.1f, 1.1f), (40, -3.2f, .9f), (43, 3.1f, .7f), (46, -3, 1) }.Select(r =>
        {
            var (at, middle) = (Bed.At(r.Point), Bed.Points[r.Point]);
            return new Vector3(middle.X - at.Direction.Y * r.Side, middle.Z + at.Direction.X * r.Side, r.Radius);
        })];

    public static readonly River Stream = new(Bed, speed: 2.6f, freeboard: .35f, rocks: Rocks);

    public static float Height(float x, float z) => Bed.Shape(x, z, Shore(x, z));

    // Positive toward the sea.
    private static double Away(double x, double z) => z - 4 - .0035 * (x + 6) * (x + 6) + Sand.Height((float)x * .4f, 0) * 6;

    private static float Shore(float x, float z)
    {
        double d = Away(x, z);
        double sand = Sand.Height(x, z);
        if (d > 0) return Cliff(x, z, Math.Max(-.075 * d - .0009 * d * d, -9.5 + .02 * d) + sand * Math.Min(d / 12, 1) * .8);
        double inland = Math.Clamp((-d - 8) / 40, 0, 1);
        inland = inland * inland * (3 - 2 * inland);
        return Cliff(x, z, .075 * Math.Min(-d, 22) + inland * (6.5 + Hills.Height(x, z)) + sand * .3 * Math.Min(-d / 6, 1));
    }

    // A headland that falls steeply into the water.
    private static float Cliff(double x, double z, double ground)
    {
        double edge = Hills.Height(0, (float)z * 1.7f) * .8;
        double side = Math.Clamp((x - 40 - edge) / 5, 0, 1), end = Math.Clamp((44 - z + edge) / 6, 0, 1);
        double rise = side * side * (3 - 2 * side) * end * end * (3 - 2 * end);
        return (float)(ground + rise * (Math.Max(9 + Hills.Height((float)x, (float)z) * .8, ground) - ground));
    }
}
