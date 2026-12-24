using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>Which tree or stone stands where. It is decided square by square, always in the same way.</summary>
internal static class Forest
{
    private const float Gap = 5.2f;

    public static Pillar[] Plant(int x0, int z0, int size)
    {
        var all = new List<Pillar>();
        foreach (var p in Valley.Stones)
            if (p.Foot.X >= x0 && p.Foot.X < x0 + size && p.Foot.Z >= z0 && p.Foot.Z < z0 + size) all.Add(p);
        foreach (var place in Isle.Places)
            foreach (var p in place.Plan.Pillars)
                if (p.Foot.X >= x0 && p.Foot.X < x0 + size && p.Foot.Z >= z0 && p.Foot.Z < z0 + size) all.Add(p);
        for (int i = (int)MathF.Floor((x0 - Gap) / Gap); i * Gap < x0 + size; i++)
            for (int k = (int)MathF.Floor((z0 - Gap) / Gap); k * Gap < z0 + size; k++)
            {
                float x = (i + SeededNoise.At(i, k, 1) * .86f) * Gap, z = (k + SeededNoise.At(i, k, 2) * .86f) * Gap;
                if (x < x0 || x >= x0 + size || z < z0 || z >= z0 + size) continue;
                var p = new Vector3(x, 0, z);
                float high = Ground.Height(x, z);
                if (high < Isle.Sea + 1.5f || SeededNoise.At(i, k, 3) > Thick(p, high)) continue;
                if (Valley.Open(p) || Isle.RoadOff(x, z) < 3.4f || Isle.Places.Any(q => Far(p, q.At) < q.Radius)) continue;
                bool stone = SeededNoise.At(i, k, 4) > .93f;
                all.Add(stone ? new(p with { Y = high }, .7f + SeededNoise.At(i, k, 5) * .6f, .8f + SeededNoise.At(i, k, 6), Pillar.Boulder)
                    : new(p with { Y = high }, .2f + SeededNoise.At(i, k, 5) * .32f, 15 + SeededNoise.At(i, k, 6) * 9, Pillar.Trunk));
            }
        return [.. all];
    }

    /// <summary>How dense the wood is, from 0 to 1. Clearings let the view out.</summary>
    private static float Thick(Vector3 p, float high)
    {
        if (Valley.Near(p).Off < 60) return .9f;
        float grove = SeededNoise.Value(new Vector2(p.X / 95, p.Z / 95), 31);
        return Isle.At(p) switch
        {
            Region.Red => Math.Clamp((grove - .30f) * 4, .06f, .9f), Region.Rain => Math.Clamp((grove - .55f) * 4, .03f, .7f), Region.White => Math.Clamp((grove - .5f) * 4, .06f, .7f),
            Region.Shut => Math.Clamp((grove - .42f) * 4, .03f, .7f), _ => high > 70 ? 0 : .35f
        };
    }
}
