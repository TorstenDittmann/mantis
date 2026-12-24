using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// The layout that the game plays on: a grid of streets with a shopping street and a scramble crossing in the middle, a
/// waterfront road, a ramp and an expressway that leaves the town over the bay. North is -Z. Traffic keeps to the right.
/// </summary>
public static class Town
{
    public const float LaneWidth = 3.2f, Pavement = 5, Notch = 2.4f, Limit = 11, KerbHeight = .12f, Street = 4 * LaneWidth + .8f, Pitch = 80, Block = Pitch - Street;
    /// <summary>Lanes end this far from the middle of a junction, where the kerb starts to bend.</summary>
    public const float Edge = Street / 2 + Notch;
    private const int Second = 60;
    // Junctions run from (West, North) to (East, South). The middle one, (0, 0), is the scramble.
    public const int West = -2, East = 2, North = -2, South = 1;

    /// <summary>The shopping street: no cars between the scramble and the next road south, and shop fronts close together.</summary>
    public const float ArcadeHalf = 5.6f;
    /// <summary>The expressway stands above the road at this X.</summary>
    public const float Highway = Pitch, Deck = 9.99f, DeckHalf = 8.6f, DeckSouth = 210, DeckNorth = -1250, Speedway = 19;
    /// <summary>The town ends at the quay. The elevated road becomes a bridge there.</summary>
    public const float Quay = North * Pitch - Street / 2 - Pavement;
    public const float RampX = Highway - 9 - 4.25f, RampHalf = 3.6f, RampFoot = Quay + 1.5f, RampLength = 150, RampTop = RampFoot - RampLength;
    /// <summary>A lay-by on the bridge with a view of the far shore.</summary>
    public static Vector3 Lookout { get; } = new(66.6f, Deck, -585);

    public static RoadMap Map { get; } = new();
    /// <summary>Where people walk: the pavement behind the kerbside furniture, and the crossings.</summary>
    public static List<PhysicsBox> Floors { get; } = [];
    /// <summary>The pavement as it is drawn, to the kerb.</summary>
    public static List<PhysicsBox> Paving { get; } = [];
    public static List<PhysicsBox> Buildings { get; } = [];
    /// <summary>Signal posts and railings, which people walk around.</summary>
    public static List<PhysicsBox> Posts { get; } = [];
    /// <summary>Ordinary lanes on the ground, for placing vehicles, and the lanes of the expressway.</summary>
    public static List<int> Roads { get; } = [];
    public static List<int> Express { get; } = [];
    /// <summary>The lamps for vehicles at the end of a lane, and those for people on both sides of a crossing.</summary>
    public static List<(Vector3 Foot, Vector3 Way, RoadSignal Signal)> VehicleSignals { get; } = [];
    public static List<(Vector3 Foot, Vector3 Way, RoadSignal Signal)> WalkSignals { get; } = [];

    public const int Cycle = 42 * Second, ScrambleCycle = 56 * Second;
    private static readonly RoadSignal AcrossTown = new(ScrambleCycle, 26 * Second, 10 * Second, 3 * Second), Avenue = new(ScrambleCycle, 42 * Second, 7 * Second, 3 * Second);
    /// <summary>Everyone on foot has the whole junction for 25 seconds, nine of them to start.</summary>
    public static RoadSignal Scramble { get; } = new(ScrambleCycle, 0, 9 * Second, 16 * Second);

    static Town()
    {
        Pave();
        Lay();
        foreach (var foot in VehicleSignals.Select(s => s.Foot).Concat(WalkSignals.Select(s => s.Foot + s.Way * .5f))) Posts.Add(PhysicsBox.FromBounds(foot + new Vector3(-.1f, -1, -.1f), foot + new Vector3(.1f, 4, .1f)));
        // The first traffic closes the map. From here on nothing changes it, so several towns can share it.
        _ = new Traffic(Map, 0);
    }

    public static Vector3 Junction(int x, int z) => new(x * Pitch, 0, z * Pitch);
    /// <summary>The four directions, each to the right of the one before: north (-Z), east, south and west.</summary>
    public static Vector3 Way(int d) => (d & 3) switch { 0 => new(0, 0, -1), 1 => new(1, 0, 0), 2 => new(0, 0, 1), _ => new(-1, 0, 0) };
    private static bool Inside(int x, int z) => x is >= West and <= East && z is >= North and <= South;
    /// <summary>Whether a road for cars leaves a junction in this direction.</summary>
    public static bool HasRoad(int x, int z, int d)
    {
        var way = Way(d);
        return Inside(x + (int)way.X, z + (int)way.Z) && !(x == 0 && (z == 0 && d == 2 || z == 1 && d == 0));
    }

    private static PhysicsBox Slab(float x0, float z0, float x1, float z1, float top) =>
        PhysicsBox.FromBounds(new(MathF.Min(x0, x1), -1, MathF.Min(z0, z1)), new(MathF.Max(x0, x1), top, MathF.Max(z0, z1)));

    /// <summary>The land between four junctions, from kerb to kerb.</summary>
    public static (float X0, float Z0, float X1, float Z1) Land(int x, int z) =>
        (x * Pitch + Street / 2, z * Pitch + Street / 2, (x + 1) * Pitch - Street / 2, (z + 1) * Pitch - Street / 2);

    /// <summary>Where they stand to the right of the middle. There are as many to the left.</summary>
    public static (Vector3 From, Vector3 To)[] Railings { get; } = [(new(0, KerbHeight, Street / 2 + .3f), new(4.4f, KerbHeight, Street / 2 + .3f)), (new(4.4f, KerbHeight, Street / 2 + .3f), new(6.2f, KerbHeight, 8.9f))];

    private static void Pave()
    {
        const float furniture = .95f;
        for (int x = West; x < East; x++)
            for (int z = North; z < South; z++)
            {
                var (x0, z0, x1, z1) = Land(x, z);
                Paving.Add(Slab(x0, z0, x1, z1, KerbHeight));
                Ring(x0, z0, x1, z1, furniture, Pavement - .95f);
                float inner = Pavement;
                bool east = x == -1 && z == 0, west = x == 0 && z == 0;
                Buildings.Add(PhysicsBox.FromBounds(new(west ? ArcadeHalf : x0 + inner, -1, z0 + inner), new(east ? -ArcadeHalf : x1 - inner, 40, z1 - inner)));
            }
        // The shopping street joins both roads.
        Paving.Add(Slab(-Street / 2, Street / 2, Street / 2, Pitch - Street / 2, KerbHeight));
        Floors.Add(Slab(-Street / 2 - .5f, Street / 2 + furniture, Street / 2 + .5f, Street / 2 + Pavement, KerbHeight));
        Floors.Add(Slab(-ArcadeHalf + .9f, Street / 2 + Pavement, ArcadeHalf - .9f, Pitch - Street / 2 - Pavement, KerbHeight));
        Floors.Add(Slab(-Street / 2 - .5f, Pitch - Street / 2 - Pavement, Street / 2 + .5f, Pitch - Street / 2 - furniture, KerbHeight));
        // The promenade along the water.
        Paving.Add(Slab(West * Pitch - Street / 2, Quay, East * Pitch + Street / 2, Quay + Pavement, KerbHeight));
        Floors.Add(Slab(West * Pitch, Quay + .8f, RampX - 7, Quay + Pavement - furniture, KerbHeight));

        // A diagonal crossing begins on a slant. Without these railings people from the shopping street would step onto it from
        // the side, where no light holds them back.
        foreach (int s in (int[])[-1, 1])
            foreach (var (from, to) in Railings)
            {
                int n = (int)MathF.Ceiling(Vector3.Distance(from, to) / .3f);
                for (int i = 0; i <= n; i++)
                {
                    var p = from + (to - from) * ((float)i / n);
                    p.X *= s;
                    Posts.Add(PhysicsBox.FromBounds(p - new Vector3(.16f, 1, .16f), p + new Vector3(.16f, 1.1f, .16f)));
                }
            }

        static void Ring(float x0, float z0, float x1, float z1, float outer, float inner)
        {
            Floors.Add(Slab(x0 + outer, z0 + outer, x1 - outer, z0 + inner, KerbHeight));
            Floors.Add(Slab(x0 + outer, z1 - inner, x1 - outer, z1 - outer, KerbHeight));
            Floors.Add(Slab(x0 + outer, z0 + inner, x0 + inner, z1 - inner, KerbHeight));
            Floors.Add(Slab(x1 - inner, z0 + inner, x1 - outer, z1 - inner, KerbHeight));
        }
    }

    // The lights turn green one after another towards the water, as fast as the traffic drives.
    private static int Offset(int x, int z, bool alongZ) => (((x - z + 4) * 7 * Second + (alongZ ? 0 : Cycle / 2)) % Cycle + Cycle) % Cycle;
    public static RoadSignal Light(int x, int z, bool alongZ) => x == 0 && z == 0 ? alongZ ? Avenue : AcrossTown : new(Cycle, Offset(x, z, alongZ), 16 * Second, 3 * Second);

    private static void Lay()
    {
        var arrive = new Dictionary<(int, int, int, int), int>();
        var leave = new Dictionary<(int, int, int, int), int>();
        for (int x = West; x <= East; x++)
            for (int z = North; z <= South; z++)
                for (int d = 0; d < 4; d++)
                {
                    if (!HasRoad(x, z, d)) continue;
                    var way = Way(d);
                    int nx = x + (int)way.X, nz = z + (int)way.Z;
                    // The piers of the expressway take the inner lanes below it.
                    for (int lane = x == 1 && way.Z != 0 ? 1 : 0; lane < 2; lane++)
                    {
                        var side = Way(d + 1) * ((lane + .5f) * LaneWidth);
                        int id = Map.AddLane([Junction(x, z) + way * Edge + side, Junction(nx, nz) - way * Edge + side], Limit);
                        leave[(x, z, d, lane)] = arrive[(nx, nz, d, lane)] = id;
                        Roads.Add(id);
                    }
                }
        foreach (var ((x, z, d, lane), from) in arrive.OrderBy(e => e.Value))
        {
            var light = Light(x, z, Way(d).Z != 0);
            int Out(int turn) => leave.TryGetValue((x, z, (d + turn) & 3, lane), out int id) || leave.TryGetValue((x, z, (d + turn) & 3, 1 - lane), out id) ? id : -1;
            int on = Out(0), left = Out(3), right = Out(1);
            bool inner = lane == 0 || !arrive.ContainsKey((x, z, d, 0));
            // The outer lane turns right, the inner one left, and both go straight on. At the edges they take what is left.
            if (on >= 0) Map.AddTurn(from, on, light, 1, weight: 3);
            if (right >= 0 && (lane == 1 || on < 0 && left < 0)) Map.AddTurn(from, right, light, 1);
            if (left >= 0 && (inner || on < 0 && right < 0)) Map.AddTurn(from, left, light);
            var way = Way(d);
            if (lane == 1) VehicleSignals.Add((Map.Lanes[from].At(Map.Lanes[from].Length) + Way(d + 1) * (LaneWidth / 2 + .75f), way, light));
        }

        for (int x = West; x <= East; x++)
            for (int z = North; z <= South; z++)
                for (int d = 0; d < 4; d++)
                {
                    if (!HasRoad(x, z, d)) continue;
                    var way = Way(d);
                    bool alongZ = way.Z != 0, middle = x == 0 && z == 0;
                    if (alongZ && x is West or East || !alongZ && z == South || !alongZ && x is West or East && z == South) continue; // Nothing on the other side.
                    float width = middle ? 8 : 3.6f, at = Edge + .3f + width / 2;
                    Vector3 c = Junction(x, z) + way * at, side = Way(d + 1) * (Street / 2);
                    var signal = middle ? Scramble : new RoadSignal(Cycle, Offset(x, z, !alongZ), 8 * Second, 8 * Second);
                    Cross(c - side, c + side, width, signal);
                }
        // Both diagonals of the scramble.
        // They begin exactly at the kerb. Were a piece of pavement on them, people there would count as walking already. Being
        // narrow, they stay clear of the nearest lane, whose drivers would else stop for everyone who waits.
        const float corner = Street / 2 + .7f;
        foreach (int s in (int[])[-1, 1]) Cross(new(-corner * s, 0, corner), new(corner * s, 0, -corner), 3.6f, Scramble);

        foreach (float side in (float[])[-6.3f, -2.7f, 2.7f, 6.3f])
            Express.Add(Map.AddLane([new(Highway + side, Deck, DeckSouth), new(Highway + side, Deck, DeckNorth)], Speedway));
    }

    private static void Cross(Vector3 from, Vector3 to, float width, RoadSignal signal)
    {
        Map.AddCrossing(from, to, width, signal);
        Vector3 axis = Vector3.Normalize(to - from), right = new(-axis.Z, 0, axis.X);
        foreach (var (end, way) in new[] { (from, axis), (to, -axis) })
            WalkSignals.Add((end - way * .5f + right * (width / 2 + .35f), -way, signal));
        // From the pavement behind the furniture to the other side, level with the road.
        const float reach = 1.4f;
        if (axis.X * axis.Z == 0)
        {
            Vector3 a = from - axis * reach - right * (width / 2 - .1f), b = to + axis * reach + right * (width / 2 - .1f);
            Floors.Add(Slab(a.X, a.Z, b.X, b.Z, 0));
            foreach (var (end, way) in new[] { (from, -axis), (to, axis) })
            {
                Vector3 p = end - right * (width / 2 - .1f), q = end + way * reach + right * (width / 2 - .1f);
                Floors.Add(Slab(p.X, p.Z, q.X, q.Z, KerbHeight));
            }
            return;
        }
        // Boxes cannot turn, so a diagonal is a staircase of them.
        float length = Vector3.Distance(from, to) + 1.6f;
        int steps = (int)MathF.Ceiling(length / .8f);
        for (int i = 0; i <= steps; i++)
        {
            var p = from - axis * .8f + axis * (length * i / steps);
            // Narrower where people wait, or those at the side would stand in the way of the outer lane.
            float half = width / 2 * (MathF.Min(i, steps - i) * length / steps < 2.6f ? .5f : .72f);
            bool kerb = MathF.Abs(p.X) > Street / 2 && MathF.Abs(p.Z) > Street / 2;
            // They keep a gap to the straight crossings, or people would change over in the gutter, where no light holds them back.
            const float gap = 9;
            float Keep(float v) => Math.Clamp(v, -gap, gap);
            Floors.Add(Slab(Keep(p.X - half), Keep(p.Z - half), Keep(p.X + half), Keep(p.Z + half), 0));
            if (kerb) Floors.Add(Slab(p.X - MathF.Sign(p.X) * .2f, p.Z - MathF.Sign(p.Z) * .2f, Keep(p.X + MathF.Sign(p.X) * 2.2f), Keep(p.Z + MathF.Sign(p.Z) * 2.2f), KerbHeight));
        }
    }

    /// <summary>How far the ramp has climbed at a Z between its foot and its top.</summary>
    public static float RampHeight(float z)
    {
        float along = Math.Clamp(RampFoot - z, 0, RampLength);
        return along < RampLength / 2 ? Rise(along) : Deck - Rise(RampLength - along);
        // Both ends are eased over 22.5 m into a slope of 7.8 percent.
        static float Rise(float d) => d < 22.5f ? d * d * (.0783f / 45) : .0783f * (d - 11.25f);
    }

    /// <summary>The height of the ground or of the road that carries someone who was at a height before.</summary>
    public static float Ground(float x, float z, float height)
    {
        if (z <= RampFoot + .5f && MathF.Abs(x - RampX) < 4.4f && z > RampTop) return RampHeight(z);
        if (height > Deck - 3) return Deck;
        foreach (var slab in Paving)
            if (x > slab.Min.X && x < slab.Max.X && z > slab.Min.Z && z < slab.Max.Z) return KerbHeight;
        return 0;
    }

    /// <summary>Keep a body of a radius on the streets, the ramp or the deck.</summary>
    public static Vector3 Confine(Vector3 to, float height, float radius)
    {
        if (height > .6f || to.Z < Quay + 1 && MathF.Abs(to.X - RampX) < RampHalf + .5f)
        {
            if (to.Z > RampTop) return to with { X = Math.Clamp(to.X, RampX - RampHalf + radius, RampX + RampHalf - radius) };
            bool wide = to.Z > Merge || to.Z < Lookout.Z + 45 && to.Z > Lookout.Z - 45;
            return new(Math.Clamp(to.X, (wide ? RampX - RampHalf : Highway - DeckHalf) + radius, Highway + DeckHalf - radius), to.Y, MathF.Max(to.Z, -1150));
        }
        to = Vector3.Clamp(to, new(West * Pitch, 0, Quay + .6f), new(East * Pitch, 40, South * Pitch));
        foreach (var wall in Buildings.Concat(Posts))
        {
            if (MathF.Abs(to.X - (wall.Min.X + wall.Max.X) / 2) > 60 || wall.Max.Z < to.Z - 2 || wall.Min.Z > to.Z + 2) continue;
            var near = Vector3.Clamp(to, wall.Min, wall.Max) with { Y = to.Y };
            var off = to - near;
            float distance = off.Length();
            if (distance is > 1e-4f && distance < radius) to = near + off * (radius / distance);
            else if (distance <= 1e-4f)
            {
                // Inside: leave by the nearest face.
                float w = to.X - wall.Min.X, e = wall.Max.X - to.X, n = to.Z - wall.Min.Z, s = wall.Max.Z - to.Z, least = MathF.Min(MathF.Min(w, e), MathF.Min(n, s));
                if (least == w) to.X = wall.Min.X - radius;
                else if (least == e) to.X = wall.Max.X + radius;
                else if (least == n) to.Z = wall.Min.Z - radius;
                else to.Z = wall.Max.Z + radius;
            }
        }
        return to;
    }
    /// <summary>The ramp's lane runs beside the others up to here.</summary>
    public const float Merge = RampTop - 70;
}
