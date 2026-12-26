using System.Numerics;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

// Only what decides over the land and its plants stands here, because everything that is made ahead of the game is made again when this file changes.
internal sealed partial class Wary
{
    // ---------------------------------------------------------------- where they live

    /// <summary>One place beside a road where some of them can be met. From View one sees Spot, over a glade where no trees grow.</summary>
    internal sealed record Ground_(Wild Kind, Vector3 Road, Vector3 Side, int Seed, Vector3 View, Vector3 Spot);
    /// <summary>All over the island, always far from what somebody has built.</summary>
    internal static readonly Lazy<Ground_[]> Grounds = new(() =>
    {
        var all = new List<Ground_>(); int seed = 0;
        foreach (var bed in Isle.Beds)
        {
            float gone = 60 * SeededNoise.At(seed, 0, 0, 9310); for (int i = 1; i + 1 < bed.Count; i++)
            {
                gone += Far(bed[i], bed[i - 1]); if (gone < 74) continue; var p = bed[i]; var region = Isle.At(p); seed++; if (region is Region.Dark || Isle.Places.Any(q => Far(q.At, p) < q.Radius + 55)) continue; float dice = SeededNoise.At(seed, 1, 0, 9310), side = SeededNoise.At(seed, 2, 0, 9310) < .5f ? -1 : 1;
                var kind = dice < (region == Region.Red ? .50f : region == Region.White ? .34f : .26f) ? Wild.Deer : dice < .74f ? Wild.Crows : (Wild?)null; if (region == Region.Shut) kind = dice < .8f ? Wild.Hares : null; if (kind == Wild.Deer && all.Count(a => a.Kind == Wild.Deer) > 2 * all.Count(a => a.Kind == Wild.Boars)) kind = Wild.Boars; if (kind is not { } it || all.Any(a => a.Kind == it && Far(a.Road, p) < 175)) continue; var way = Scale(Right(Unit(Flat(bed[i + 1] - bed[i - 1]))), side); 
                if (Choose(it, p, way, seed) is { } one) all.Add(new(it, p, way, seed, one.View, one.Spot)); else if (Choose(it, p, -way, seed) is { } two) all.Add(new(it, p, -way, seed, two.View, two.Spot)); else continue; gone = 0;
            }
        }
        return [.. all, .. Banks.Waters()];
    });

    /// <summary>The best of many spots off the road, by the shape of the land alone, since the trees are planted round it afterwards: no hill lies between, it is dry and not steep, and nobody has built there.</summary>
    private static (Vector3 View, Vector3 Spot)? Choose(Wild kind, Vector3 road, Vector3 side, int seed)
    {
        float Dice(int k, int salt) => SeededNoise.At(seed * 64 + k, salt, 0, 9320); (Vector3, Vector3)? best = null; float worth = 0; var along = Right(side); bool deer = kind is not (Wild.Crows or Wild.Hares);
        for (int i = 0; i < 26; i++)
        {
            var from = Ground.On(road + Scale(along, (Dice(i, 3) - .5f) * 44)); if (Isle.RoadOff(from.X, from.Z) > 2.5f) continue; var way = Unit(side + Scale(along, (Dice(i, 1) - .5f) * (deer ? 1.7f : 3.2f))); var at = Ground.On(from + Scale(way, kind == Wild.Boars ? 12.5f + 5 * Dice(i, 2) : deer ? 19 + 11 * Dice(i, 2) : 11 + 6 * Dice(i, 2)));
            if (at.Y < Isle.Sea + 1.5f || Isle.RoadOff(at.X, at.Z) < (deer ? kind == Wild.Boars ? 10 : 12 : 5) || Isle.Places.Any(q => Far(q.At, at) < q.Radius + 25) || Sites.All.Each.Any(q => q.Reach > 0 && Far(q.At(), at) < 45)) continue;
            float steep = 0; for (int k = 0; k < 8; k++) { var (s, c) = SinCos(k * .7854); float x = at.X + 7 * (float)s, z = at.Z + 7 * (float)c; steep = MathF.Max(steep, MathF.Abs(Ground.Height(x, z) - at.Y) / 7); if (Valley.Water(x, z) < 1 || Lagoon.Edge(x, z) < 1 || Blade.Marsh.Edge(x, z) < 1 || Tarn.Outside(x, z) < 1 || Yokai.DryBed.Outside(x, z) < 1) steep = 9; }
            float seen = 0; for (int e = -2; e < 3; e++) seen += Clear(from + Scale(along, e * 5), at) ? 1 : 0; if (seen < 3 || steep > .55f) continue;
            float good = seen - MathF.Max(0, steep - .15f) * 6 + (deer ? Math.Clamp(at.Y - from.Y, -2, 6) * .5f : 2 * Fields.In(at.X, at.Z) - MathF.Abs(at.Y - from.Y) * .3f) + 9; if (good > worth) (worth, best) = (good, (from, at));
        }
        return best;
    }
    private static bool Clear(Vector3 from, Vector3 to)
    {
        Vector3 a = Ground.On(from, 1.6f), b = Ground.On(to, .15f); for (int k = 1; k < 10; k++) { var p = Mix(a, b, k / 10f); if (Ground.Height(p.X, p.Z) > p.Y - .02f) return false; } return true;
    }
    /// <summary>Where they are, no trees and no bushes grow, and none between them and the road, so that whoever goes along looks into a glade. From 0 outside to 1 in the middle, and its border is ragged.</summary>
    public static float Glade(Vector3 p)
    {
        float best = 0; foreach (var g in Grounds.Value)
        {
            if (g.Kind == Wild.Cranes) continue; float dx = p.X - g.Spot.X, dz = p.Z - g.Spot.Z; if (dx * dx + dz * dz > 3600) continue; Vector3 way = Flat(g.Spot - g.View); float t = Math.Clamp(((p.X - g.View.X) * way.X + (p.Z - g.View.Z) * way.Z) / (way.X * way.X + way.Z * way.Z), 0, 1); var on = g.View + way * t;
            float wide = g.Kind == Wild.Hares ? 3 + 3.5f * t : g.Kind != Wild.Crows ? 5 + 8 * t : 4.5f + 4 * t, rag = 1.6f * (SeededNoise.Value(new Vector2(p.X, p.Z) / 4, 9361) - .5f); best = MathF.Max(best, Grain.Smooth(wide + 1.5f, wide - 1.5f, MathF.Sqrt((p.X - on.X) * (p.X - on.X) + (p.Z - on.Z) * (p.Z - on.Z)) + rag * 2));
        }
        return best;
    }

    /// <summary>Dead pines beside the roads, every two hundred metres or so, where nobody has built. They stand free, so that one sees against the sky who sits on them.</summary>
    internal static readonly Lazy<Ground_[]> Snags = new(() =>
    {
        var all = new List<Ground_>(); int seed = 8000;
        // Where somebody always waits beside a road, a pine stands on the other side of it, some steps before one comes there.
        foreach (var (at, before) in ((Vector3, float)[])[(Blade.Still.Entry, 15), (new(-700, 0, 571), 24), (Yokai.WetWoman.Pool, 30), (Blade.Still.Entry, -17), (new(-700, 0, 571), -26), (Yokai.WetWoman.Pool, -32)])
        {
            var bed = Isle.Beds.MinBy(b => Onward.On(b, at).Off)!; float s = Onward.On(bed, at).S - before; Vector3 p = Onward.Point(bed, s), along = Unit(Flat(Onward.Point(bed, s + 1) - Onward.Point(bed, s - 1))); float side = Dot(Right(along), Flat(at - p)) > 0 ? -1 : 1;
            var foot = Ground.On(p + Scale(Right(along), side * 4.8f)); seed++; if (foot.Y > Isle.Sea + 1 && !Yokai.WetWoman.Tended(foot)) all.Add(new(Wild.Owl, Ground.On(p), Unit(Flat(foot - p)), seed, Ground.On(p - Scale(along, 9)), foot));
        }
        foreach (var bed in Isle.Beds)
        {
            float gone = 90; for (int i = 1; i + 1 < bed.Count; i++)
            {
                gone += Far(bed[i], bed[i - 1]); if (gone < 170) continue; var p = bed[i]; if (all.Any(a => Far(a.Spot, p) < 70) || Isle.Places.Any(q => Far(q.At, p) < q.Radius + 24) || Sites.All.Each.Any(q => q.Reach > 0 && Far(q.At(), p) < 40)) continue; var along = Unit(Flat(bed[i + 1] - bed[i - 1])); seed++; float first = SeededNoise.At(seed, 1, 0, 9310) < .5f ? -1 : 1;
                foreach (float side in (float[])[first, -first])
                {
                    var foot = Ground.On(p + Scale(Right(along), side * 5.2f)); if (foot.Y < Isle.Sea + 1.2f || Isle.RoadOff(foot.X, foot.Z) is < 3.6f or > 9 || MathF.Abs(foot.Y - p.Y) > 2.2f || Valley.Water(foot.X, foot.Z) < 2 || Lagoon.Edge(foot.X, foot.Z) < 2 || Blade.Marsh.Edge(foot.X, foot.Z) < 2 || Grounds.Value.Any(g => Far(g.Spot, foot) < 9)) continue;
                    all.Add(new(Wild.Owl, Ground.On(p), Unit(Flat(foot - p)), seed, Ground.On(p - Scale(along, 9)), foot)); gone = 0; break;
                }
            }
        }
        return [.. all];
    });
    /// <summary>In a grove one sees a dead pine from the road, whichever way one comes.</summary>
    public static bool Shown(Vector3 p)
    {
        foreach (var g in Snags.Value) { if (Far(p, g.Road) > 17) continue; var on = Scale(g.Road - g.View, 1.6f); if (Ground.SegmentFar(p, g.Spot, g.Road - on) < 1.5f || Ground.SegmentFar(p, g.Spot, g.Road + on) < 1.5f || Far(p, g.Spot) < 2.8f) return true; } return false;
    }
    /// <summary>Round a dead pine nothing grows higher than grass.</summary>
    public static bool Snagged(Vector3 p) { foreach (var g in Snags.Value) { float x = p.X - g.Spot.X, z = p.Z - g.Spot.Z; if (x * x + z * z < 7.8f) return true; } return false; }

    /// <summary>Where crows peck and where boars have dug the grass is gone, and one sees them.</summary>
    public static bool Tended(Vector3 p)
    {
        foreach (var g in Grounds.Value) if (g.Kind is Wild.Crows or Wild.Boars) { float dx = p.X - g.Spot.X, dz = p.Z - g.Spot.Z, r = 5.2f + 1.6f * (SeededNoise.Value(new Vector2(p.X, p.Z) / 2, 9362) - .5f); if (dx * dx + dz * dz < r * r) return true; } return false;
    }
}

/// <summary>Where the cranes stand in the water.</summary>
internal static class Banks
{
    /// <summary>Where they can stand: how deep the water is there, less than nothing on land, and how high it stands.</summary>
    internal static (float Deep, float Level) Water(Vector3 p)
    {
        if (Blade.Marsh.Edge(p.X, p.Z) < 0) return (Blade.Marsh.Level - Ground.Height(p.X, p.Z), Blade.Marsh.Level); if (Lagoon.Edge(p.X, p.Z) < 0) return (Lagoon.Level - Ground.Height(p.X, p.Z), Lagoon.Level);
        if (White.Brook.Edge(p.X, p.Z) < 0) { float level = White.Brook.Level(p.X, p.Z); return (level - Ground.Height(p.X, p.Z), level); } return (Isle.Sea - Ground.Height(p.X, p.Z), Isle.Sea);
    }
    internal static float Reeds(Vector3 p) => MathF.Max(Lagoon.Reeds(p.X, p.Z), Blade.Marsh.Reeds(p.X, p.Z));
    /// <summary>The banks of sand and mud where they live: each just under the water, bare when the sea is low, and open to a road. The marsh has such places of its own.</summary>
    private static readonly (Vector3 At, float Wide, float Level, Vector3 View)[] All =
    [
        (new(-559.5f, 0, -428), 8, Isle.Sea, new(-562.5f, 0, -409.6f)), (new(-252, 0, -574), 9, Isle.Sea, new(-250.2f, 0, -546.3f)), (new(-1539.5f, 0, 252), 4, .68f, new(-1560, 0, 260))
    ];
    /// <summary>The land with those banks. It only fills up: whatever is higher stays.</summary>
    public static float Dig(float x, float z, float land)
    {
        foreach (var b in All)
        {
            float dx = x - b.At.X, dz = z - b.At.Z, far = dx * dx + dz * dz; if (far > 400) continue; far = MathF.Sqrt(far) + 5 * (SeededNoise.Value(new Vector2(x, z) / 7, 9381) - .5f); float on = Easing.Smooth(Math.Clamp((b.Wide + 4 - far) / 5, 0, 1)); if (on <= 0) continue;
            float high = b.Level - (b.Wide < 5 ? .16f : .27f) + (b.Wide < 5 ? .12f : .16f) * (SeededNoise.Value(new Vector2(x, z) / 6.5f, 9382) - .5f); land = MathF.Max(land, Mix(MathF.Min(land, high), high, on));
        }
        return land;
    }
    /// <summary>No reed grows on the banks of the shore, nor between them and the place on the road from which one sees them.</summary>
    public static bool Lane(Vector3 p)
    {
        foreach (var b in All)
        {
            var way = Flat(b.At - b.View); var to = Flat(p - b.View); float long_ = Length(way); if (Length(to) > long_ + b.Wide + 6) continue; float t = Math.Clamp(Dot(to, way) / (long_ * long_), 0, 1);
            if (Length(to - Scale(way, t)) + 1.6f * (SeededNoise.Value(new Vector2(p.X, p.Z) / 4, 9383) - .5f) < 2.5f + (b.Wide - 1) * t) return true;
        }
        return false;
    }
    internal static IEnumerable<Wary.Ground_> Waters()
    {
        for (int i = 0; i < All.Length; i++) { var b = All[i]; yield return new(Wild.Cranes, Ground.On(b.View), Unit(Flat(b.At - b.View)), 7001 + i, Ground.On(b.View), Ground.On(b.At)); }
        Vector3 view = new(-232.6f, 0, 443.3f), marsh = new(-255.8f, 0, 435.8f); yield return new(Wild.Cranes, Ground.On(view), Unit(Flat(marsh - view)), 7009, Ground.On(view), Ground.On(marsh));
    }
}
