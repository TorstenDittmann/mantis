using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Island;

internal enum Region { Red, Rain, White, Shut, Dark }

/// <summary>
/// The whole island. North is -Z, and the litter of the first hunt stands at the origin. The shape of the land is one
/// function of X and Z, and everything on it comes from the list of places.
/// </summary>
internal static class Isle
{
    public static readonly Vector3 Middle = new(-774, 0, 99);
    /// <summary>The height of the sea, and how steep a slope one can climb.</summary>
    public const float Sea = -12, Steepest = 1.05f;

    /// <summary>The roads. Names on the way are places.</summary>
    private static readonly Vector2[][] Lines =
    [
        // Out of the den, over the ridge, and down to the town.
        [new(-10, -247), new(-24, -268), new(-60, -292), new(-118, -302), new(-190, -286), new(-262, -300), new(-352, -282)],
        // Red forest: from the town to the monastery, to the mill, to the northern shore, and west to the pass.
        [new(-352, -282), new(-398, -232), new(-446, -196), new(-507, -127)],
        [new(-352, -282), new(-330, -352), new(-268, -410), new(-240, -486), new(-264, -520), new(-246, -552)],
        [new(-352, -282), new(-300, -200), new(-236, -120), new(-210, -20), new(-196, 90), new(-160, 200), new(-180, 330), new(-240, 460), new(-282, 577)],
        [new(-352, -282), new(-450, -360), new(-590, -420), new(-740, -470), new(-900, -480), new(-1060, -440), new(-1220, -370), new(-1360, -330), new(-1478, -282)],
        // Rain coast.
        [new(-282, 577), new(-380, 640), new(-480, 690), new(-542, 721)],
        [new(-282, 577), new(-430, 540), new(-600, 560), new(-780, 600), new(-960, 610), new(-1120, 590), new(-1300, 600), new(-1478, 577)],
        // White valley and the shut pass.
        [new(-1478, 577), new(-1380, 660), new(-1211, 718)],
        [new(-1478, 577), new(-1530, 420), new(-1560, 260), new(-1540, 90), new(-1570, -80), new(-1478, -282)],
        [new(-1478, -282), new(-1370, -210), new(-1338, -168), new(-1331, -132), new(-1317, -111)],
        // The way up the dark mountain, from the south.
        [new(-780, 600), new(-800, 480), new(-732, 434), new(-812, 392), new(-728, 350), new(-820, 300), new(-734, 264), new(-814, 226), new(-774, 150)]
    ];

    public static readonly Place[] Places =
    [
        // Red forest, autumn.
        new("litter", "The bride's stone", Region.Red, 0, 0, 14, "hunt"),
        new("den", "The den", Region.Red, -2, -230, 18, "hunt"),
        new("ridge", "The ridge of a hundred lights", Region.Red, -80, -295, 14, "view"),
        new("momiji", "Momiji", Region.Red, -352, -282, 62, "town"),
        new("mill", "The mill pond", Region.Red, -262, -416, 24, "mill"),
        new("teahouse", "The Maple Rest", Region.Red, -311, -385, 10, "hunt"),
        new("monastery", "Monastery of the long wind", Region.Red, -507, -127, 40, "great"),
        new("foxgate", "The fox gates", Region.Red, -236, -120, 18, "gates"),
        new("charcoal", "The charcoal burner", Region.Red, -108, 150, 12, "hut"),
        new("bell", "The bell that rings by itself", Region.Red, -446, -196, 12, "bell"),
        new("northshore", "Driftwood shore", Region.Red, -246, -552, 14, "camp"),
        new("lanterns", "The road of lanterns", Region.Red, -190, -286, 12, "stones"),
        new("smithy", "The cold smithy", Region.Red, -590, -420, 14, "hut"),
        // Rain coast, summer.
        new("amagaura", "Amagaura", Region.Rain, -282, 577, 52, "village"),
        new("temple", "The drowned temple", Region.Rain, -538, 722, 13, "great"),
        new("salt", "The salt pans", Region.Rain, -226, 566, 16, "hut"),
        new("reeds", "The reed ferry", Region.Rain, -180, 330, 14, "hut"),
        new("umbrellas", "The umbrella maker", Region.Rain, -430, 530, 15, "hut"),
        new("whale", "The whale shrine", Region.Rain, -380, 640, 14, "shrine"),
        new("fireflies", "Firefly marsh", Region.Rain, -281, 440, 40, "view"),
        new("wreck", "The guest from far away", Region.Rain, -420, 760, 14, "camp"),
        new("ropeway", "The two roofs", Region.Rain, -600, 560, 14, "hut"),
        new("nozuchi", "The broken spout", Region.Rain, -704, 570, 6, "stones"),
        // White valley, spring.
        new("tokowa", "Tokowa", Region.White, -1478, 577, 52, "village"),
        new("roots", "The hall of roots", Region.White, -1211, 718, 40, "great"),
        new("terraces", "The thousand steps", Region.White, -1300, 600, 18, "field"),
        new("bamboo", "The bamboo that listens", Region.White, -1120, 590, 16, "stones"),
        new("silk", "The silk house", Region.White, -960, 610, 14, "hut"),
        new("orchard", "The orchard without fruit", Region.White, -1380, 660, 16, "shrine"),
        new("graves", "The empty graves", Region.White, -1530, 420, 16, "stones"),
        new("dolls", "The doll bridge", Region.White, -1560, 260, 14, "bridge"),
        new("tea", "The tea hut", Region.White, -780, 600, 12, "hut"),
        // Shut pass, winter.
        new("yunomori", "Yunomori", Region.Shut, -1478, -282, 48, "village"),
        new("castle", "The castle in the ice", Region.Shut, -1267, -127, 44, "great"),
        new("gatehouse", "The shut gate", Region.Shut, -900, -480, 16, "gates"),
        new("snowmen", "Forty men in the snow", Region.Shut, -1060, -440, 16, "stones"),
        new("bathhouse", "The bathhouse for nobody", Region.Shut, -1370, -210, 14, "hut"),
        new("wolves", "The wolf shrine", Region.Shut, -1220, -370, 14, "shrine"),
        new("icefall", "The harp of ice", Region.Shut, -1360, -330, 14, "camp"),
        new("watch", "The last watchman", Region.Shut, -1570, -80, 14, "hut"),
        new("tunnel", "The tunnel to spring", Region.Shut, -1540, 90, 14, "gates"),
        // The dark mountain.
        new("firstgate", "The first gate", Region.Dark, -800, 480, 14, "gates"),
        new("hermit", "Your teacher's hut", Region.Dark, -820, 300, 14, "hut"),
        new("hall", "The hall where the gods met", Region.Dark, -774, 150, 26, "great")
    ];

    private static readonly Dictionary<string, Place> Names = Places.ToDictionary(p => p.Id);
    public static Place Of(string id) => Names[id];

    /// <summary>Where the wood of the dark mountain begins.</summary>
    public static readonly Vector3 Foot = new(-797, 0, 462);
    /// <summary>The season that a point belongs to. The regions meet like slices around the mountain.</summary>
    public static Region At(Vector3 p)
    {
        // It reaches down to the first gate.
        if (Far(p, Middle) < 300 || Far(p, Foot) < 105) return Region.Dark;
        return p.X > Middle.X ? p.Z < Middle.Z ? Region.Red : Region.Rain : p.Z < Middle.Z ? Region.Shut : Region.White;
    }

    // ---------------------------------------------------------------- the land

    private static float Smooth(float a, float b, float at) => Easing.Smooth((at - a) / (b - a));
    private static float Noise(float x, float z, float wave, uint seed) => SeededNoise.Value(new Vector2(x / wave, z / wave), seed) - .5f;

    /// <summary>What is above zero, without a corner where it begins.</summary>
    private static float Soft(float v) => v <= 0 ? 0 : v * v / (v + 8);

    /// <summary>How far the plan of the next road is. The road itself follows the land, so the land cannot ask for it.</summary>
    private static float Planned(Vector3 p)
    {
        float best = 99;
        foreach (var line in Lines) for (int i = 0; i + 1 < line.Length; i++) best = MathF.Min(best, Ground.SegmentFar(p, new(line[i].X, 0, line[i].Y), new(line[i + 1].X, 0, line[i + 1].Y)));
        return best;
    }

    /// <summary>Round knolls on the slopes, and torn edges round the crater.</summary>
    private static float Crags(float x, float z, float r) { float n = MathF.Abs(Noise(x, z, 33, 29)), torn = Smooth(165, 120, r); return torn <= 0 ? n : Mix(n, .52f * MathF.Max(0, 1 - 3.4f * n) + .16f * MathF.Max(0, 1 - 3.0f * MathF.Abs(Noise(x, z, 14, 33))), torn); }

    /// <summary>The land before anybody built on it.</summary>
    private static float Raw(float x, float z) => Cove.Dig(x, z, Coast.Bay.Dig(x, z, Slopes.Break(x, z, Smoothed(x, z), Smoothed, Planned)));
    private static float Smoothed(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        var out_ = Flat(p - Middle);
        float r = Length(out_);
        var way = r > 1 ? Scale(out_, 1 / r) : new Vector3(1, 0, 0);
        // The coast: bays and capes at the ends of the wind rose.
        float coast = 1010 + (SeededNoise.Value(new Vector2(way.X * 2.3f + 9, way.Z * 2.3f), 21) - .5f) * 300 + Noise(x, z, 70, 22) * 60;
        float inland = coast - r;
        float west = Smooth(120, -120, x - Middle.X), north = Smooth(120, -120, z - Middle.Z);
        // Red hills, a flat wet coast, a gentle white valley, a high pass.
        float hills = Mix(Mix(Mix(8, 34, 1 - west), 11, (1 - west) * (1 - north)), 46, west * north), floor = Mix(Mix(9, 5, 1 - north), 34, west * north);
        float h = floor + Noise(x, z, 210, 23) * hills * 1.5f + Noise(x, z, 74, 24) * hills * .5f + Noise(x, z, 27, 25) * 4 + Noise(x, z, 9, 26);
        // The dark mountain climbs faster the higher it gets. Spurs run down from it, with gullies between them, and its top has fallen in.
        if (r < 520)
        {
            float t = Math.Clamp((480 - r) / 410, 0, 1), spur = MathF.Abs(SeededNoise.Value(new Vector2(way.X * 4.2f + 30 + r * .004f, way.Z * 4.2f), 28) - .5f) * 2, jag = 1 - 2 * MathF.Abs(Noise(x, z, 95, 27)), wild = Smooth(24, 80, Planned(p));
            // In the middle every direction meets, so spurs begin some way out.
            spur = Mix(.4f, spur, Smooth(30, 130, r));
            h += 262 * MathF.Sqrt(t) * t * (.90f + .28f * (spur - .4f) * wild) - Smooth(74, 24, r) * 58 + wild * (74 * jag * t * (1 - t) * 2.2f + Crags(x, z, r) * 34 * t * Smooth(40, 150, r));
        }
        // The ridge of a hundred lights stands over the woods, or nobody would see the town from it. To the west it falls away at once.
        float rx = x + 60, rz = z + 292, near = rx * rx / (rx < 0 ? 95 * 95 : 60 * 60) + rz * rz / (80 * 80);
        if (near < 1) h = Mix(h, 34.5f - (rx < 0 ? .34f : .5f) * Soft(MathF.Abs(rx) - 20) - .10f * Soft(MathF.Abs(rz) - 11) + 2 * Noise(x, z, 17, 30), Smooth(1, .35f, near));
        h = Mix(Sea - 16, h, Smooth(-60, 130, inland));
        // The valley of the first hunt has walls of its own.
        if (x is > -140 and < 170 && z is > -380 and < 140)
        {
            float off = Valley.Near(p).Off;
            if (off < 105) h = Mix(Valley.Shape(x, z), h, Smooth(52, 105, off));
        }
        // What stood in the view from the ridge to the mountain and the town has slid down.
        if (rx is > -190 and < 6 && MathF.Abs(rz) < 220)
        {
            float down = MathF.Max(0, -rx), aside = Soft(MathF.Abs(rz - 14 - .4f * down) - 22 - .6f * down), most = 32.6f - .34f * Soft(down - 21) + .9f * aside + 1 * Noise(x, z, 13, 30), over = h - most;
            if (over > 0) h = Mix(most + 1.6f * over / (over + 1.6f), h, Smooth(130, 190, down));
        }
        return h;
    }

    /// <summary>A road: a line with a bed that follows the smoothed land.</summary>
    private sealed class Road
    {
        private readonly List<Vector3> _bed = [];
        public IReadOnlyList<Vector3> Bed => _bed;
        private readonly Vector2 _low, _high;
        public Road(Vector2[] line)
        {
            for (int i = 0; i + 1 < line.Length; i++)
            {
                // A curve through the points.
                Vector2 a = line[Math.Max(0, i - 1)], b = line[i], c = line[i + 1], d = line[Math.Min(line.Length - 1, i + 2)];
                int steps = Math.Max(1, (int)(Far(new(b.X, 0, b.Y), new(c.X, 0, c.Y)) / 9));
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps, t2 = t * t, t3 = t2 * t;
                    float C(float pa, float pb, float pc, float pd) => .5f * (2 * pb + (pc - pa) * t + (2 * pa - 5 * pb + 4 * pc - pd) * t2 + (3 * pb - pa - 3 * pc + pd) * t3);
                    float x = C(a.X, b.X, c.X, d.X), z = C(a.Y, b.Y, c.Y, d.Y);
                    _bed.Add(new(x, MathF.Max(Sea + 1.2f, Flatted(x, z)), z));
                }
            }
            _bed.Add(new(line[^1].X, MathF.Max(Sea + 1.2f, Flatted(line[^1].X, line[^1].Y)), line[^1].Y));
            // On the dark mountain the road stays level where something stands. The slopes begin behind it.
            void Hold() { foreach (var (at, radius, _) in Flats.Value) if (Far(at, Middle) < 420) for (int i = 0; i < _bed.Count; i++) if (Far(at, _bed[i]) < radius * .62f) _bed[i] = _bed[i] with { Y = at.Y }; }
            for (int round = 0; round < 14; round++)
            {
                for (int i = 1; i + 1 < _bed.Count; i++) _bed[i] = _bed[i] with { Y = (_bed[i - 1].Y + _bed[i].Y * 2 + _bed[i + 1].Y) / 4 };
                Hold();
            }
            // Up there it climbs evenly from one of those places to the next, bends included, whatever the land does.
            if (_bed.Any(p => Far(p, Middle) < 300)) for (int round = 0; round < 600; round++)
            {
                for (int i = 1; i + 1 < _bed.Count; i++) if (Far(_bed[i], Middle) < 330) { float before = Far(_bed[i - 1], _bed[i]), after = Far(_bed[i], _bed[i + 1]); _bed[i] = _bed[i] with { Y = Mix(_bed[i - 1].Y, _bed[i + 1].Y, before / MathF.Max(.01f, before + after)) }; }
                Hold();
            }
            // No road is steeper than a body with a load can walk.
            for (int round = 0; round < 40; round++)
                for (int i = 0; i + 1 < _bed.Count; i++)
                {
                    float most = .5f * Far(_bed[i], _bed[i + 1]), rise = _bed[i + 1].Y - _bed[i].Y, over = MathF.Abs(rise) - most;
                    if (over <= 0) continue;
                    float half = (rise > 0 ? over : -over) / 2;
                    _bed[i] = _bed[i] with { Y = _bed[i].Y + half }; _bed[i + 1] = _bed[i + 1] with { Y = _bed[i + 1].Y - half };
                }
            Hold();
            _low = new(_bed.Min(p => p.X) - 24, _bed.Min(p => p.Z) - 24); _high = new(_bed.Max(p => p.X) + 24, _bed.Max(p => p.Z) + 24);
        }
        public (float Off, float Height) Near(float x, float z)
        {
            if (x < _low.X || z < _low.Y || x > _high.X || z > _high.Y) return (99, 0);
            float best = 99 * 99, high = 0;
            for (int i = 0; i + 1 < _bed.Count; i++)
            {
                Vector3 a = _bed[i], b = _bed[i + 1];
                if (MathF.Abs(a.X - x) > 34 || MathF.Abs(a.Z - z) > 34) continue;
                float dx = b.X - a.X, dz = b.Z - a.Z, t = Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / MathF.Max(1e-4f, dx * dx + dz * dz), 0, 1);
                float ox = a.X + dx * t - x, oz = a.Z + dz * t - z, off = ox * ox + oz * oz;
                if (off < best) (best, high) = (off, a.Y + (b.Y - a.Y) * t);
            }
            return (MathF.Sqrt(best), high);
        }
    }

    private static readonly Lazy<Road[]> Roads = new(() => [.. Lines.Select(l => new Road(l))]);

    /// <summary>The middle of every road, a point for each nine metres.</summary>
    public static IEnumerable<IReadOnlyList<Vector3>> Beds => Roads.Value.Select(r => r.Bed);

    /// <summary>How far the next road is, up to 99 metres.</summary>
    public static float RoadOff(float x, float z) { float best = 99; foreach (var road in Roads.Value) best = MathF.Min(best, road.Near(x, z).Off); return best; }

    // A place is as high as the land in its middle, but never under water.
    private static readonly Lazy<(Vector3 At, float Radius, bool Great)[]> Flats = new(() =>
        [.. Places.Where(p => p.Kind is not ("hunt" or "view")).Select(p => (p.At with { Y = MathF.Max(Sea + 2.2f, Raw(p.At.X, p.At.Z)) }, p.Radius, p.Kind == "great"))]);

    private static float Flatted(float x, float z)
    {
        float h = Raw(x, z);
        foreach (var (at, radius, _) in Flats.Value)
        {
            float far = Far(at, new(x, 0, z));
            if (far < radius * 2) h = Mix(at.Y, h, Smooth(radius * .85f, radius * 2, far));
        }
        // The flat ground of the village ends where the beach begins.
        return Cove.Dig(x, z, Coast.Bay.Dig(x, z, h));
    }

    /// <summary>The land before there were fields and roads.</summary>
    public static float Before(float x, float z) => Flatted(x, z);

    /// <summary>How high the land is. Ground keeps what this returns, so call that one.</summary>
    public static float Shape(float x, float z) => Stranger.Dig(x, z, Graves.Dig(x, z, Great.Shrine.Level(x, z, Whole(x, z))));
    /// <summary>The same before anybody dug graves into it.</summary>
    internal static float Whole(float x, float z) => Sites.All.Dig(x, z, Pass.Castle.Dig(x, z, Hounds.Coldfire.Level(x, z, Hounds.Tarn.Dig(x, z, Homes.Ruin.Level(x, z, Yokai.MillPond.Dig(x, z, Blade.Marsh.Dig(x, z, Lagoon.Dig(x, z, White.Brook.Dig(x, z, Terraces.Raise(x, z, Built(x, z)))))))))));
    private static float Built(float x, float z)
    {
        float h = Fields.Shape(x, z, Flatted(x, z)), sum = 0, all = 0;
        foreach (var road in Roads.Value)
        {
            var (off, high) = road.Near(x, z);
            float w = 1 - Smooth(2.2f, 15, off);
            if (w <= 0) continue;
            sum += w * high; all += w;
        }
        if (all <= 0) return h;
        h = Mix(h, sum / all, MathF.Min(1, all));
        // Where a great one waits the floor is flat, road or not.
        foreach (var (at, radius, great) in Flats.Value)
        {
            float far = Far(at, new(x, 0, z));
            if (great && far < radius * 1.7f) h = Mix(at.Y, h, Smooth(radius * .66f, radius * 1.7f, far));
        }
        return h;
    }
}
