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
    /// <summary>The kinds that share the grid: cedars from thin to giant, two maples, an oak, a cherry, two pines of the coast, and boulders in three shapes.</summary>
    public const int Giant = 3, Maple = 4, Oak = 6, Cherry = 7, Pine = 8, Boulders = 10, Kinds = 13;
    /// <summary>The very old maple in the middle of Momiji.</summary>
    public static readonly Lazy<Pillar> Old = new(() => new(Ground.On(Isle.Of("momiji").At), .8f, 14, Pillar.Trunk));
    private const int Tile = 32;
    private static readonly TerrainScatter[] Places = [.. Enumerable.Range(0, Kinds).Select(kind => Of(kind, 1, 1))];
    private static readonly ConcurrentDictionary<(int, int), Pillar[]> Tiles = [];
    // Heights do not decide anything here, so the places are asked on flat ground.
    private static readonly float[] Level = new float[TerrainTile.Stride * TerrainTile.Stride];

    /// <summary>The places of one kind, for a shape that is this wide and this tall. The last function may colour each.</summary>
    public static TerrainScatter Of(int kind, float radius, float height, Func<ScatterPoint, ScatterPoint>? more = null) => new(77, 5.2f, (p, _) => Kind(p.X, p.Z) == kind ? Thick(p.X, p.Z) : 0)
    {
        Jitter = .86f, Adjust = p => { var (r, h) = Size(p.Position.X, p.Position.Z); p = p with { Scale = r / radius, Stretch = h / height * radius / r }; /* The wind from the sea has bent all pines the same way. */ if (kind is Pine or Pine + 1) p = p with { Turn = (Lee + .10f * (Dice(p.Position.X, p.Position.Z, 13) - .5f) + 1) % 1 }; return more?.Invoke(p) ?? p; }
    };

    /// <summary>How a pine is turned so that it leans inland, in turns.</summary>
    private const float Lee = .25f;
    /// <summary>How much salt is in the wind, from 0 to 1: only pines stand that. It reaches a hundred metres from the water of the bay and from the open sea.</summary>
    private static float Salt(float x, float z) => MathF.Max(Smooth(170, 80, Coast.Bay.Off(x, z)), Smooth(640, 760, z));

    /// <summary>One throw of the dice for a place.</summary>
    public static float Dice(float x, float z, int which) => SeededNoise.At((int)MathF.Floor(x * 32), (int)MathF.Floor(z * 32), which);
    private static bool Stone(float x, float z) => Dice(x, z, 4) > .93f;
    private static float Smooth(float a, float b, float at) => Easing.Smooth((at - a) / (b - a));
    private static int Kind(float x, float z)
    {
        if (Stone(x, z)) return Boulders + (int)(Dice(x, z, 7) * 2.99f);
        float r = Full(x, z).Radius, dice = Dice(x, z, 9), broad = Broad(x, z); if (r > .6f) return Giant;
        // Small maples stand better than small cedars, where the view needs room.
        if (Outlook(x, z) < 12) return Maple;
        if (dice < broad) return Isle.At(new(x, 0, z)) switch { Region.Rain => Salt(x, z) > dice / broad ? r < .33f ? Pine : Pine + 1 : Oak, Region.White => dice < broad * .12f ? Oak : Cherry, _ => r < .36f ? Maple : Maple + 1 };
        return r < .30f ? 0 : r < .415f ? 1 : 2;
    }

    /// <summary>The share of trees with broad leaves. They stand in groves of their own, and in the first valley they follow the light: the water and the edges of clearings.</summary>
    public static float Broad(float x, float z)
    {
        var p = new Vector3(x, 0, z); float grove = SeededNoise.Value(new Vector2(x / 52, z / 52), 61), valley = Smooth(75, 45, Valley.Near(p).Off);
        float wild = Isle.At(p) switch { Region.Red => .08f + .88f * Smooth(.36f, .56f, grove), Region.Rain => MathF.Max(.15f + .7f * Smooth(.35f, .6f, grove), .62f * Salt(p.X, p.Z)), Region.White => MathF.Max(.3f + .65f * Smooth(.3f, .55f, grove), .96f * Pass.Tunnel.Blossom(p.X, p.Z)), _ => 0 };
        float light = .75f * Smooth(16, 5, Valley.Water(x, z)) + .5f * Smooth(26, 14, Far(p, Valley.Litter)) + .6f * Smooth(30, 20, Far(p, Valley.Den)) + .8f * Smooth(.62f, .74f, grove);
        return Mix(wild, MathF.Min(light, .85f), valley);
    }

    /// <summary>How thick and how tall. What would stand in the view from the ridge stays small.</summary>
    private static (float Radius, float Height) Size(float x, float z)
    {
        var (r, h) = Full(x, z); float most = Stone(x, z) ? 99 : Outlook(x, z); if (h <= most) return (r, h);
        float part = MathF.Max(most * (.72f + .4f * Dice(x, z, 11)), 6) / h; if (part > 1) part = 1; return (r * part, h * part);
    }

    private static (float Radius, float Height) Full(float x, float z)
    {
        float a = Dice(x, z, 5), b = Dice(x, z, 6); if (Stone(x, z)) return (.7f + a * .6f, .8f + b);
        // Here a thicket of thin ones, there old ones far apart, and now and then a giant.
        float age = SeededNoise.Value(new Vector2(x / 31, z / 31), 71), giant = Dice(x, z, 10);
        // Nobody has ever cut a tree beside a shrine.
        if (Holy(x, z) > giant) return (1.05f + .50f * a * a, 34 + 7 * b);
        if (giant > .982f && age > .35f) return (.80f + .35f * a, 27 + 6 * b);
        float r = Math.Clamp(.2f + .32f * (.55f * a + .9f * (age - .28f)), .17f, .52f); if (Dice(x, z, 9) < Broad(x, z)) return (r, 7.5f + 11 * r + 3 * b);
        return (r, 12 + 20 * r + 3.5f * b);
    }

    private static readonly Vector3[] Shrines = [.. Isle.Places.Where(p => p.Kind == "shrine").Select(p => p.At with { Y = p.Radius })];
    /// <summary>The share of trees that are as old as the shrine beside them.</summary>
    private static float Holy(float x, float z)
    {
        float most = 0; foreach (var s in Shrines) { float dx = x - s.X, dz = z - s.Z, far = dx * dx + dz * dz; if (far < (s.Y + 42) * (s.Y + 42)) most = MathF.Max(most, .75f * Smooth(s.Y + 42, s.Y + 16, MathF.Sqrt(far))); }
        return most;
    }

    public static Pillar[] Plant(int x0, int z0, int size)
    {
        bool In(Vector3 p) => p.X >= x0 && p.X < x0 + size && p.Z >= z0 && p.Z < z0 + size;
        var all = new List<Pillar>();
        foreach (var p in Valley.Stones) if (In(p.Foot)) all.Add(p);
        foreach (var place in Isle.Places) foreach (var p in place.Plan.Pillars) if (In(p.Foot)) all.Add(p);
        if (In(Isle.Of("momiji").At)) all.Add(Old.Value);
        foreach (var p in Wayside.Solids.Value) if (In(p.Foot)) all.Add(p);
        foreach (var p in Fields.Solids.Value) if (In(p.Foot)) all.Add(p);
        for (int i = x0 >> 5; i <= (x0 + size - 1) >> 5; i++)
            for (int k = z0 >> 5; k <= (z0 + size - 1) >> 5; k++) all.AddRange(Wild(i, k).Where(p => In(p.Foot)));
        return [.. all];
    }

    /// <summary>The number that a fallen trunk of one of the three shapes is made from.</summary>
    internal static uint Felled(int shape) => 11 + 6 * (uint)shape;
    /// <summary>Where the fallen trunks of one shape lie, for the picture and for whoever walks there.</summary>
    internal static TerrainScatter Fallen(int shape) => new(120 + (ulong)shape, 17, static (p, _) => Woods.Lies(p)) { MinScale = .8f, MaxScale = 1.25f };
    private static readonly TerrainScatter[] Trunks = [.. Enumerable.Range(0, 3).Select(Fallen)];
    private static readonly ConcurrentDictionary<(int, int), Block[]> Lying = [];

    /// <summary>What one steps on or bumps into where a trunk lies: five short boxes, so that they follow the slope. None is higher than a step, also from below, because nobody should be stopped by a thing that one would simply climb over.</summary>
    public static IEnumerable<Block> Logs(int x0, int z0, int size)
    {
        for (int i = (x0 - 5) >> 5; i <= (x0 + size + 5) >> 5; i++)
            for (int k = (z0 - 5) >> 5; k <= (z0 + size + 5) >> 5; k++)
                foreach (var b in Lying.GetOrAdd((i, k), static at => Lay(at.Item1, at.Item2)))
                    if (b.Middle.X > x0 - 1 && b.Middle.X < x0 + size + 1 && b.Middle.Z > z0 - 1 && b.Middle.Z < z0 + size + 1) yield return b;
    }
    private static Block[] Lay(int i, int k)
    {
        const int Parts = 5; var found = new List<ScatterPoint>(); var all = new List<Block>();
        for (int shape = 0; shape < 3; shape++)
        {
            var dice = new Dice(Felled(shape)); var (l, r, bend) = Undergrowth.Felled(ref dice); found.Clear(); Trunks[shape].Collect(Level, new(i, k), 1, found);
            foreach (var p in found)
            {
                var (sin, cos) = SinCos(p.Turn * Math.Tau); Vector3 along = new(cos, 0, -sin), aside = new(sin, 0, cos);
                for (int j = 0; j < Parts; j++)
                {
                    float t = (j + .5f) / Parts, thick = r * (1 - .45f * t); var at = p.Position + Scale(along, (t - .5f) * l * p.Scale) + Scale(aside, bend * 4 * t * (1 - t) * p.Scale);
                    var beside = Scale(aside, thick * p.Scale + .4f); float here = Ground.Height(at.X, at.Z), low = MathF.Min(here, MathF.Min(Ground.On(at + beside).Y, Ground.On(at - beside).Y));
                    at.Y = MathF.Min(here + (r * .25f + thick) * p.Scale, low + Ground.Step - .02f) - .4f; all.Add(new(at, new(thick * .85f * p.Scale, .4f, l * p.Scale / Parts / 2), along, default));
                }
            }
        }
        return [.. all];
    }

    private static Pillar[] Wild(int i, int k)
    {
        if (Tiles.TryGetValue((i, k), out var made)) return made;
        var found = new List<ScatterPoint>(); var all = new List<Pillar>();
        for (int kind = 0; kind < Kinds; kind++)
        {
            found.Clear(); Places[kind].Collect(Level, new(i, k), 1, found);
            foreach (var p in found) all.Add(new(p.Position with { Y = Ground.Height(p.Position.X, p.Position.Z) }, p.Scale, p.Scale * p.Stretch, kind < Boulders ? Pillar.Trunk : Pillar.Boulder));
        }
        return Tiles[(i, k)] = [.. all];
    }

    /// <summary>How dense the wood is, from 0 to 1. Clearings let the view out.</summary>
    internal static float Thick(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        if (Valley.Open(p) || Wayside.Open(p) || Isle.RoadOff(x, z) < 3.4f || Isle.Places.Any(q => Far(p, q.At) < q.Radius)) return 0;
        if (Mountain.Hermit.Tended(p)) return 0;
        if (Sites.All.Open(p) || Great.Charcoal.Tended(p) || Hounds.Astray.Follows(p, 2.1f)) return 0;
        if (Fields.Taken(x, z) || Yokai.DryBed.Outside(x, z) < 4 || Tale.Bed.Outside(x, z) < 1.2f || Hounds.Tarn.Outside(x, z) < 1.3f || Lagoon.Edge(x, z) < 2.5f || Blade.Marsh.Edge(x, z) < 3.5f || Pass.Forty.Stands(x, z, 1.6f) || Pass.Wolves.Tended(p) || Yokai.SilkHouse.Stands(x, z, 1.8f) || Pass.Tunnel.Tended(p) || Hounds.Coldfire.Outside(x, z) < 4.8f) return 0;
        if (Crested(x, z)) return 0;
        float high = Isle.Shape(x, z); if (high < Isle.Sea + 1.5f) return 0;
        if (Outlook(x, z) < 7 || Moonlit(p, high)) return 0;
        // Old trees keep the young ones away, so a thicket is dense and an old wood is open.
        float age = SeededNoise.Value(new Vector2(x / 31, z / 31), 71), room = Mix(1, .52f, Smooth(.35f, .75f, age));
        if (Valley.Near(p).Off < 60) return .97f * room;
        // A boulder does not stay on a wall of rock.
        if (Stone(x, z)) { float dx = Isle.Shape(x + 2, z) - high, dz = Isle.Shape(x, z + 2) - high; if (dx * dx + dz * dz > 2.2f) return 0; }
        if (Holy(x, z) is > .2f and var holy) return MathF.Max(.62f, .9f * holy);
        // Beyond the first valley the trunks stand close together in dark groups, and between those the sun reaches the ground.
        float group = SeededNoise.Value(new Vector2(x / 37, z / 37), 83) * .7f + SeededNoise.Value(new Vector2(x / 15, z / 15), 84) * .3f, dense = Smooth(.50f, .62f, group), bare = Smooth(.46f, .36f, group); room = Mix(room, 1, .85f * dense) * (1 - .88f * bare);
        float grove = SeededNoise.Value(new Vector2(x / 95, z / 95), 31);
        return Isle.At(p) switch
        {
            Region.Red => MathF.Max(Math.Clamp((grove - .30f) * 4, .06f, .95f), Outlook(x, z) < 99 ? .9f : Far(p, Isle.Middle) < 520 ? .8f : 0) * room, Region.Rain => Math.Clamp((grove - .55f) * 4, .03f, .7f), Region.White => Math.Clamp((grove - .5f) * 4, .06f, .7f),
            Region.Shut => Math.Clamp((grove - .42f) * 4, .03f, .7f), _ => high > 182 ? 0 : Math.Clamp((grove - .2f) * 4, .30f, .95f) * Smooth(182, 140, high)
        };
    }

    // Where the moon stands during the first hunt, along the ground, and how far its light climbs for each metre. It comes from Skies/Heaven.cs at 22.2.
    private static readonly Vector3 Moon = new(.367f, 0, -.930f); private const float Climbs = .960f;
    /// <summary>The way of the hunt has a spot of moonlight every eight metres or so.</summary>
    private static readonly Lazy<Vector3[]> Spots = new(() => [.. Enumerable.Range(0, 34).Select(i => Valley.At(6 + i * 7.6f) + new Vector3(SeededNoise.At(i, 1, 91) - .5f, 0, SeededNoise.At(i, 2, 91) - .5f) * 2.4f)]);

    /// <summary>No tree holds its crown between the moon and one of those spots. Close to the way trunks stay, since the light comes in under the branches.</summary>
    private static bool Moonlit(Vector3 p, float high)
    {
        if (Valley.Near(p).Off > 40) return false; float tall = Size(p.X, p.Z).Height; bool broad = Dice(p.X, p.Z, 9) < Broad(p.X, p.Z) && !Stone(p.X, p.Z);
        foreach (var spot in Spots.Value)
        {
            var to = Flat(p - spot); float ahead = Dot(to, Moon); if (ahead < 0 || ahead > 40) continue;
            // How high the light passes here, as a part of the tree, and how wide the tree is there.
            float at = (ahead * Climbs + Isle.Shape(spot.X, spot.Z) - high) / tall, bare = broad ? .25f : .36f; if (at < bare - .05f || at > 1) continue;
            float wide = (broad ? 3.6f : 2.7f) * (1 - .8f * (at - bare)); if (MathF.Abs(to.X * Moon.Z - to.Z * Moon.X) < wide + .7f) return true;
        }
        return false;
    }

    /// <summary>From the crest of the pass road one sees over the woods to the hills behind Momiji, where Tale.Parting.Sign stands. The wood leaves a window for it.</summary>
    private static bool Crested(float x, float z)
    {
        const float X = -1190.2f, Z = -382.2f, Dx = .9758f, Dz = .2188f; float far = (x - X) * Dx + (z - Z) * Dz, off = MathF.Abs((x - X) * Dz - (z - Z) * Dx); return far is > -3 and < 190 && off < 7 + far * .045f;
    }

    /// <summary>From the ridge one sees the whole island: over the tops of the wood, and in one gap down to the streets of Momiji. How tall a tree may be here.</summary>
    private static float Outlook(float x, float z)
    {
        var p = new Vector3(x, 0, z); var eye = Isle.Of("ridge").At; float far = Far(p, eye); if (far > 420 || far < 1) return 99; var to = Scale(Flat(p - eye), 1 / far);
        if (Dot(to, Unit(Flat(Isle.Middle - eye))) < .55f) return 99;
        if (far < 70) return 0; float gap = Smooth(.965f, .985f, Dot(to, Unit(Flat(Isle.Of("momiji").At - eye)))); float most = Isle.Shape(eye.X, eye.Z) + 1 - far * Mix(.035f, .115f, gap) - Isle.Shape(x, z);
        // Behind the valley the land itself climbs into the view, and there the wood hides nothing.
        return most < 9 && far > 190 && gap < .5f ? 99 : most;
    }
}
