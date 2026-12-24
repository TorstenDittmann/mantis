using System.Collections.Concurrent;
using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// Which tree or stone stands where. One grid of places covers the island, and every kind of tree takes its share of it. The picture and
/// the rules read the same places, so a drawn trunk is always one that stops you.
/// </summary>
internal static class Forest
{
    /// <summary>The kinds that share the grid: three cedars, thin to thick, and boulders in three shapes.</summary>
    public const int Kinds = 6, Boulders = 3;
    private const int Tile = 32;
    private static readonly TerrainScatter[] Places = [.. Enumerable.Range(0, Kinds).Select(kind => Of(kind, 1, 1))];
    private static readonly ConcurrentDictionary<(int, int), Pillar[]> Tiles = [];
    // Heights do not decide anything here, so the places are asked on flat ground.
    private static readonly float[] Flat = new float[TerrainTile.Stride * TerrainTile.Stride];

    /// <summary>The places of one kind, for a shape that is this wide and this tall. The last function may colour each.</summary>
    public static TerrainScatter Of(int kind, float radius, float height, Func<ScatterPoint, ScatterPoint>? more = null) => new(77, 5.2f, (p, _) => Kind(p.X, p.Z) == kind ? Thick(p.X, p.Z) : 0)
    {
        Jitter = .86f, Adjust = p => { var (r, h) = Size(p.Position.X, p.Position.Z); p = p with { Scale = r / radius, Stretch = h / height * radius / r }; return more?.Invoke(p) ?? p; }
    };

    /// <summary>One throw of the dice for a place.</summary>
    public static float Dice(float x, float z, int which) => SeededNoise.At((int)MathF.Floor(x * 32), (int)MathF.Floor(z * 32), which);
    private static bool Stone(float x, float z) => Dice(x, z, 4) > .93f;
    private static int Kind(float x, float z)
    {
        if (Stone(x, z)) return Boulders + (int)(Dice(x, z, 7) * 2.99f);
        float r = Size(x, z).Radius; return r < .30f ? 0 : r < .415f ? 1 : 2;
    }
    private static (float Radius, float Height) Size(float x, float z) => Stone(x, z) ? (.7f + Dice(x, z, 5) * .6f, .8f + Dice(x, z, 6))
        : (.2f + Dice(x, z, 5) * .32f, 15 + (Dice(x, z, 6) + Dice(x, z, 5)) * 4.5f);

    public static Pillar[] Plant(int x0, int z0, int size)
    {
        bool In(Vector3 p) => p.X >= x0 && p.X < x0 + size && p.Z >= z0 && p.Z < z0 + size;
        var all = new List<Pillar>();
        foreach (var p in Valley.Stones) if (In(p.Foot)) all.Add(p);
        foreach (var place in Isle.Places) foreach (var p in place.Plan.Pillars) if (In(p.Foot)) all.Add(p);
        for (int i = x0 >> 5; i <= (x0 + size - 1) >> 5; i++)
            for (int k = z0 >> 5; k <= (z0 + size - 1) >> 5; k++) all.AddRange(Wild(i, k).Where(p => In(p.Foot)));
        return [.. all];
    }

    private static Pillar[] Wild(int i, int k)
    {
        if (Tiles.TryGetValue((i, k), out var made)) return made;
        var found = new List<ScatterPoint>(); var all = new List<Pillar>();
        for (int kind = 0; kind < Kinds; kind++)
        {
            found.Clear(); Places[kind].Collect(Flat, new(i, k), 1, found);
            foreach (var p in found) all.Add(new(p.Position with { Y = Ground.Height(p.Position.X, p.Position.Z) }, p.Scale, p.Scale * p.Stretch, kind < Boulders ? Pillar.Trunk : Pillar.Boulder));
        }
        return Tiles[(i, k)] = [.. all];
    }

    /// <summary>How dense the wood is, from 0 to 1. Clearings let the view out.</summary>
    private static float Thick(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        if (Valley.Open(p) || Isle.RoadOff(x, z) < 3.4f || Isle.Places.Any(q => Far(p, q.At) < q.Radius)) return 0;
        float high = Isle.Shape(x, z); if (high < Isle.Sea + 1.5f) return 0;
        if (Valley.Near(p).Off < 60) return .9f;
        float grove = SeededNoise.Value(new Vector2(x / 95, z / 95), 31);
        return Isle.At(p) switch
        {
            Region.Red => Math.Clamp((grove - .30f) * 4, .06f, .9f), Region.Rain => Math.Clamp((grove - .55f) * 4, .03f, .7f), Region.White => Math.Clamp((grove - .5f) * 4, .06f, .7f),
            Region.Shut => Math.Clamp((grove - .42f) * 4, .03f, .7f), _ => high > 70 ? 0 : .35f
        };
    }
}
