using System.Numerics;

namespace Mantis.Core;

public enum SignalLight : byte { Red, Amber, Green }

/// <summary>
/// One light of a repeating signal plan, in ticks. It turns green at Start in every cycle, stays green for Green
/// ticks and amber for Amber ticks, and is red for the rest.
/// </summary>
public readonly record struct RoadSignal
{
    public int Cycle { get; }
    public int Start { get; }
    public int Green { get; }
    public int Amber { get; }

    public RoadSignal(int cycle, int start, int green, int amber)
    {
        if (cycle <= 0) throw new ArgumentOutOfRangeException(nameof(cycle));
        if (green <= 0) throw new ArgumentOutOfRangeException(nameof(green));
        if (amber < 0 || (long)green + amber > cycle) throw new ArgumentOutOfRangeException(nameof(amber), "Green and amber must fit in the cycle.");
        (Cycle, Start, Green, Amber) = (cycle, (int)Mod(start, cycle), green, amber);
    }

    public SignalLight At(int tick)
    {
        long phase = Mod((long)tick - Start, Cycle);
        return phase < Green ? SignalLight.Green : phase < Green + Amber ? SignalLight.Amber : SignalLight.Red;
    }

    /// <summary>Ticks until the light is red. Zero while it is red.</summary>
    public int UntilRed(int tick) => (int)Math.Max(0, Green + Amber - Mod((long)tick - Start, Cycle));

    private static long Mod(long a, long b) => (a % b + b) % b;
}

/// <summary>
/// One direction of travel along a line. A turn is the lane through a junction, from the end of one lane to the
/// start of another. Speeds are in units per second.
/// </summary>
public sealed class RoadLane
{
    private readonly Vector3[] _points;
    private readonly float[] _marks; // The distance along the lane at every point.

    public int Id { get; }
    public float SpeedLimit { get; }
    /// <summary>The lanes a turn joins. Both are -1 for an ordinary lane.</summary>
    public int From { get; }
    public int To { get; }
    public bool IsTurn => From >= 0;
    public RoadSignal? Signal { get; }
    /// <summary>At a conflict, vehicles in a turn of lower priority wait for those of a higher one.</summary>
    public int Priority { get; }
    /// <summary>How likely a vehicle without a destination takes this turn, relative to the others from the same lane.</summary>
    public float Weight { get; }
    public float Length => _marks[^1];
    public IReadOnlyList<Vector3> Points => _points;
    /// <summary>The turns that start at the end of this lane.</summary>
    public IReadOnlyList<int> Turns => Exits;
    /// <summary>Where vehicles wait to enter the junction: the end, or before a crossing in front of it.</summary>
    public float StopLine { get; internal set; }
    /// <summary>Which way a turn bends over the XZ plane, seen from above with Z toward you: -1 is left, 1 is right and 0 is straight on.</summary>
    public int Bend { get; }

    internal readonly List<int> Exits = [];
    internal readonly List<LaneCrossing> Crossings = [];
    internal readonly List<LaneConflict> Conflicts = [];
    internal Vector3 Min, Max;

    internal RoadLane(int id, Vector3[] points, float limit, int from, int to, RoadSignal? signal, int priority, float weight)
    {
        (Id, _points, SpeedLimit, From, To, Signal, Priority, Weight) = (id, points, limit, from, to, signal, priority, weight);
        _marks = new float[points.Length];
        (Min, Max) = (points[0], points[0]);
        for (int i = 1; i < points.Length; i++)
        {
            _marks[i] = _marks[i - 1] + RoadMath.Length(points[i] - points[i - 1]);
            (Min, Max) = (Vector3.Min(Min, points[i]), Vector3.Max(Max, points[i]));
        }
        StopLine = Length;
        Vector3 a = Direction(0), b = Direction(Length);
        float side = a.X * b.Z - a.Z * b.X;
        Bend = side > .3f ? 1 : side < -.3f ? -1 : 0;
    }

    internal float Mark(int point) => _marks[point];

    private int Segment(float distance)
    {
        int low = 0, high = _marks.Length - 2;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (_marks[middle] <= distance) low = middle; else high = middle - 1;
        }
        return low;
    }

    /// <summary>The point at a distance along the lane. Distances outside the lane continue its first or last segment.</summary>
    public Vector3 At(float distance)
    {
        int i = Segment(distance);
        return _points[i] + (_points[i + 1] - _points[i]) * ((distance - _marks[i]) / (_marks[i + 1] - _marks[i]));
    }

    /// <summary>The unit direction of travel at a distance along the lane.</summary>
    public Vector3 Direction(float distance)
    {
        int i = Segment(distance);
        return (_points[i + 1] - _points[i]) / (_marks[i + 1] - _marks[i]);
    }
}

/// <summary>A strip where people cross the road, from one kerb to the other.</summary>
public sealed class RoadCrossing
{
    public int Id { get; }
    public Vector3 From { get; }
    public Vector3 To { get; }
    public float Width { get; }
    /// <summary>The light for people. Without one, vehicles give way to anyone who waits.</summary>
    public RoadSignal? Signal { get; }
    public float Length { get; }
    /// <summary>The unit direction from one kerb to the other over the XZ plane.</summary>
    public Vector2 Axis { get; }

    internal RoadCrossing(int id, Vector3 from, Vector3 to, float width, RoadSignal? signal)
    {
        (Id, From, To, Width, Signal) = (id, from, to, width, signal);
        float x = to.X - from.X, z = to.Z - from.Z;
        Length = MathF.Sqrt(x * x + z * z);
        Axis = new(x / Length, z / Length);
    }

    /// <summary>A position as distance from the first kerb and distance to the side of the middle line.</summary>
    public Vector2 Local(Vector3 point)
    {
        float x = point.X - From.X, z = point.Z - From.Z;
        return new(x * Axis.X + z * Axis.Y, z * Axis.X - x * Axis.Y);
    }

    internal bool SameLevel(Vector3 point) =>
        point.Y > MathF.Min(From.Y, To.Y) - RoadMap.Headroom && point.Y < MathF.Max(From.Y, To.Y) + RoadMap.Headroom;
}

/// <summary>
/// The part of a lane inside a crossing and a little around it. Low and High are the lane's distances from the first kerb there. Enter and Leave are
/// its distances to the side of the crossing's middle line at both ends.
/// </summary>
internal readonly record struct LaneCrossing(int Crossing, float Start, float End, float Low, float High, float Enter, float Leave)
{
    public float Side(float distance) => Enter + (Leave - Enter) * Math.Clamp((distance - Start) / (End - Start), 0, 1);
}

/// <summary>The part of this lane that a vehicle in another lane comes too close to, and the same for the other lane.</summary>
internal readonly record struct LaneConflict(int Other, float Start, float End, float OtherStart, float OtherEnd, bool SameStart);

/// <summary>
/// Lanes, the turns between them and the crossings over them. Lanes meet only at their ends, in turns.
/// Add everything before creating a <see cref="Traffic"/>, which closes the map.
/// </summary>
public sealed class RoadMap
{
    internal const float Headroom = 2.5f; // Lanes farther apart in height pass over each other.
    private const float Cell = 4;
    private readonly List<RoadLane> _lanes = [];
    private readonly List<RoadCrossing> _crossings = [];
    private readonly Dictionary<(int, int), List<(int Lane, int Segment)>> _segments = [];
    private readonly Dictionary<(int, int), List<int>> _strips = [];
    private bool _closed;

    /// <summary>Two vehicles in different lanes need this much space between their middle lines.</summary>
    public float Clearance { get; }
    public IReadOnlyList<RoadLane> Lanes => _lanes;
    public IReadOnlyList<RoadCrossing> Crossings => _crossings;

    public RoadMap(float clearance = 2.3f)
    {
        if (!(clearance > 0) || !float.IsFinite(clearance)) throw new ArgumentOutOfRangeException(nameof(clearance));
        Clearance = clearance;
    }

    /// <summary>Add a lane along a line of points and return its id. Vehicles drive from the first point to the last.</summary>
    public int AddLane(ReadOnlySpan<Vector3> points, float speedLimit)
    {
        if (points.Length < 2) throw new ArgumentException("A lane needs two points.", nameof(points));
        for (int i = 0; i < points.Length; i++)
        {
            if (!Physics3D.Finite(points[i])) throw new ArgumentOutOfRangeException(nameof(points));
            if (i > 0 && RoadMath.Flat(points[i] - points[i - 1]) < .01f) throw new ArgumentException("Two points of a lane are in the same place.", nameof(points));
        }
        return Add(points.ToArray(), Speed(speedLimit), -1, -1, null, 0, 1);
    }

    /// <summary>
    /// Add a curve from the end of one lane to the start of another and return its id. By default its speed is
    /// limited by the lanes it joins and by how tight it is.
    /// </summary>
    public int AddTurn(int from, int to, RoadSignal? signal = null, int priority = 0, float? speedLimit = null, float weight = 1)
    {
        RoadLane a = Lane(from, nameof(from)), b = Lane(to, nameof(to));
        if (a.IsTurn || b.IsTurn) throw new ArgumentException("A turn joins two lanes.");
        if (!(weight >= 0) || !float.IsFinite(weight)) throw new ArgumentOutOfRangeException(nameof(weight));
        if (signal is { Cycle: 0 }) throw new ArgumentException("Initialize the signal.", nameof(signal));
        Vector3 start = a.At(a.Length), end = b.At(0);
        float span = RoadMath.Length(end - start);
        if (span < .5f) throw new ArgumentException("Leave room for the turn between the two lanes.");
        // A cubic curve that is close to a quarter circle for a right angle.
        const int steps = 16;
        Vector3 c1 = start + a.Direction(a.Length) * (span * .39f), c2 = end - b.Direction(0) * (span * .39f);
        var points = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, u = 1 - t;
            points[i] = start * (u * u * u) + c1 * (3 * u * u * t) + c2 * (3 * u * t * t) + end * (t * t * t);
        }
        float limit = speedLimit is { } given ? Speed(given) : MathF.Min(a.SpeedLimit, b.SpeedLimit);
        for (int i = 1; i < steps && speedLimit is null; i++)
        {
            Vector3 before = points[i] - points[i - 1], after = points[i + 1] - points[i];
            float l0 = RoadMath.Length(before), l1 = RoadMath.Length(after), bend = RoadMath.Length(after / l1 - before / l0);
            // Corner at no more than 2.5 units/s² to the side.
            if (bend > 1e-4f) limit = MathF.Min(limit, MathF.Max(1.5f, MathF.Sqrt(2.5f * (l0 + l1) / 2 / bend)));
        }
        int id = Add(points, limit, from, to, signal, priority, weight);
        a.Exits.Add(id);
        return id;
    }

    /// <summary>
    /// Add a crossing between two kerbs and return its id. With a signal people walk when it is green, and vehicles that
    /// turn across it still give way to them.
    /// </summary>
    public int AddCrossing(Vector3 from, Vector3 to, float width, RoadSignal? signal = null)
    {
        Open();
        if (!Physics3D.Finite(from)) throw new ArgumentOutOfRangeException(nameof(from));
        if (!Physics3D.Finite(to) || RoadMath.Flat(to - from) < .1f) throw new ArgumentOutOfRangeException(nameof(to));
        if (!(width > 0) || !float.IsFinite(width)) throw new ArgumentOutOfRangeException(nameof(width));
        if (signal is { Cycle: 0 }) throw new ArgumentException("Initialize the signal.", nameof(signal));
        _crossings.Add(new(_crossings.Count, from, to, width, signal));
        return _crossings.Count - 1;
    }

    /// <summary>The lane point closest to a position, for example to start a vehicle there. Turns are not considered.</summary>
    public (int Lane, float Distance) Nearest(Vector3 position)
    {
        (int Lane, float Distance) best = (-1, 0);
        float closest = float.PositiveInfinity;
        foreach (var lane in _lanes)
        {
            if (lane.IsTurn) continue;
            for (int i = 0; i < lane.Points.Count - 1; i++)
            {
                float t = RoadMath.Along(position, lane.Points[i], lane.Points[i + 1], out float distance);
                if (distance >= closest) continue;
                closest = distance;
                best = (lane.Id, lane.Mark(i) + t * (lane.Mark(i + 1) - lane.Mark(i)));
            }
        }
        return best;
    }

    private int Add(Vector3[] points, float limit, int from, int to, RoadSignal? signal, int priority, float weight)
    {
        Open();
        _lanes.Add(new(_lanes.Count, points, limit, from, to, signal, priority, weight));
        return _lanes.Count - 1;
    }

    private void Open()
    {
        if (_closed) throw new InvalidOperationException("The map is in use. Add lanes and crossings before creating traffic.");
    }

    private RoadLane Lane(int id, string name) => id >= 0 && id < _lanes.Count ? _lanes[id] : throw new ArgumentOutOfRangeException(name);
    private static float Speed(float limit) => limit > 0 && float.IsFinite(limit) ? limit : throw new ArgumentOutOfRangeException(nameof(limit));

    /// <summary>A hash of the lanes, crossings and signals, which tells whether a save belongs to this map.</summary>
    internal ulong Content => _content ??= Hash();
    private ulong? _content;

    private ulong Hash()
    {
        var hash = new Fnv();
        hash.Add(Clearance);
        foreach (var lane in _lanes)
        {
            foreach (var point in lane.Points) Point(ref hash, point);
            hash.Add(lane.SpeedLimit);
            hash.Add(lane.Weight);
            foreach (int value in (ReadOnlySpan<int>)[lane.Id, lane.From, lane.To, lane.Priority]) hash.Add((uint)value);
            Signal(ref hash, lane.Signal);
        }
        foreach (var crossing in _crossings)
        {
            Point(ref hash, crossing.From);
            Point(ref hash, crossing.To);
            hash.Add(crossing.Width);
            Signal(ref hash, crossing.Signal);
        }
        return hash.Value;

        static void Point(ref Fnv hash, Vector3 p)
        {
            hash.Add(p.X);
            hash.Add(p.Y);
            hash.Add(p.Z);
        }

        static void Signal(ref Fnv hash, RoadSignal? signal)
        {
            var s = signal.GetValueOrDefault();
            foreach (int value in (ReadOnlySpan<int>)[s.Cycle, s.Start, s.Green, s.Amber]) hash.Add((uint)value);
        }
    }

    internal void Close()
    {
        if (_closed) return;
        foreach (var crossing in _crossings)
            foreach (var lane in _lanes) Cross(lane, crossing);
        foreach (var lane in _lanes)
        {
            lane.Crossings.Sort((a, b) => a.Start.CompareTo(b.Start));
            if (lane.Exits.Count == 0) continue;
            // Wait before the crossings that leave no room for a car in front of the junction.
            for (int i = lane.Crossings.Count - 1; i >= 0 && lane.Crossings[i].End > lane.StopLine - 6; i--)
                lane.StopLine = MathF.Max(0, lane.Crossings[i].Start - .7f);
        }
        for (int i = 0; i < _lanes.Count; i++)
            for (int j = i + 1; j < _lanes.Count; j++) Conflict(_lanes[i], _lanes[j]);
        foreach (var lane in _lanes)
            for (int i = 0; i < lane.Points.Count - 1; i++)
                Spread(_segments, lane.Points[i], lane.Points[i + 1], 3, (lane.Id, i));
        foreach (var crossing in _crossings) Spread(_strips, crossing.From, crossing.To, crossing.Width / 2 + 2.5f, crossing.Id);
        _closed = true;
    }

    /// <summary>Lane segments within three units of a position, and maybe some farther ones.</summary>
    internal List<(int Lane, int Segment)>? SegmentsNear(Vector3 p) => _segments.GetValueOrDefault(Key(p.X, p.Z));

    /// <summary>Crossings within two and a half units of a position, and maybe some farther ones.</summary>
    internal List<int>? CrossingsNear(Vector3 p) => _strips.GetValueOrDefault(Key(p.X, p.Z));

    private static (int, int) Key(float x, float z) => ((int)MathF.Floor(x / Cell), (int)MathF.Floor(z / Cell));

    private static void Spread<T>(Dictionary<(int, int), List<T>> cells, Vector3 a, Vector3 b, float pad, T item)
    {
        var (x0, z0) = Key(MathF.Min(a.X, b.X) - pad, MathF.Min(a.Z, b.Z) - pad);
        var (x1, z1) = Key(MathF.Max(a.X, b.X) + pad, MathF.Max(a.Z, b.Z) + pad);
        float reach = pad + Cell * .7072f;
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                // Leave out the cells that a diagonal line does not come near.
                RoadMath.Along(new((x + .5f) * Cell, 0, (z + .5f) * Cell), a with { Y = 0 }, b with { Y = 0 }, out float distance);
                if (distance > reach) continue;
                if (!cells.TryGetValue((x, z), out var list)) cells[(x, z)] = list = [];
                list.Add(item);
            }
    }

    private static void Cross(RoadLane lane, RoadCrossing crossing)
    {
        // People stand with their body half over the edge of the strip.
        float half = crossing.Width / 2 + .3f;
        float start = float.PositiveInfinity, end = float.NegativeInfinity, low = start, high = end, enter = 0, leave = 0;
        for (int i = 0; i < lane.Points.Count - 1; i++)
        {
            Vector3 p = lane.Points[i], q = lane.Points[i + 1];
            if (!crossing.SameLevel(p) && !crossing.SameLevel(q)) continue;
            Vector2 a = crossing.Local(p), b = crossing.Local(q);
            float t0 = 0, t1 = 1;
            if (!Clip(a.X, b.X, 0, crossing.Length, ref t0, ref t1) || !Clip(a.Y, b.Y, -half, half, ref t0, ref t1)) continue;
            float from = lane.Mark(i), span = lane.Mark(i + 1) - from;
            if (from + t0 * span < start) (start, enter) = (from + t0 * span, a.Y + (b.Y - a.Y) * t0);
            if (from + t1 * span > end) (end, leave) = (from + t1 * span, a.Y + (b.Y - a.Y) * t1);
            float u0 = a.X + (b.X - a.X) * t0, u1 = a.X + (b.X - a.X) * t1;
            (low, high) = (MathF.Min(low, MathF.Min(u0, u1)), MathF.Max(high, MathF.Max(u0, u1)));
        }
        if (end > start) lane.Crossings.Add(new(crossing.Id, start, end, low, high, enter, leave));
    }

    private static bool Clip(float a, float b, float min, float max, ref float t0, ref float t1)
    {
        float d = b - a;
        if (MathF.Abs(d) < 1e-6f) return a >= min && a <= max;
        float enter = (min - a) / d, leave = (max - a) / d;
        if (enter > leave) (enter, leave) = (leave, enter);
        (t0, t1) = (MathF.Max(t0, enter), MathF.Min(t1, leave));
        return t0 < t1;
    }

    private void Conflict(RoadLane a, RoadLane b)
    {
        if (a.Min.X > b.Max.X + Clearance || b.Min.X > a.Max.X + Clearance || a.Min.Z > b.Max.Z + Clearance ||
            b.Min.Z > a.Max.Z + Clearance || a.Min.Y > b.Max.Y + Headroom || b.Min.Y > a.Max.Y + Headroom) return;
        // A turn continues the lanes that it joins.
        if (a.From == b.Id || a.To == b.Id || b.From == a.Id || b.To == a.Id) return;
        if (Overlap(a, b) is not { } mine || Overlap(b, a) is not { } other) return;
        if (!a.IsTurn || !b.IsTurn)
            throw new InvalidOperationException($"Lanes {a.Id} and {b.Id} come closer than {Clearance} units near {a.At(mine.Start)}. Only turns can cross or merge. End the lanes before the junction and join them with turns.");
        bool same = a.From == b.From;
        a.Conflicts.Add(new(b.Id, mine.Start, mine.End, other.Start, other.End, same));
        b.Conflicts.Add(new(a.Id, other.Start, other.End, mine.Start, mine.End, same));
    }

    private (float Start, float End)? Overlap(RoadLane lane, RoadLane other)
    {
        float start = float.PositiveInfinity, end = float.NegativeInfinity;
        int steps = Math.Max(1, (int)MathF.Ceiling(lane.Length / .5f));
        float step = lane.Length / steps;
        for (int i = 0; i <= steps; i++)
        {
            var p = lane.At(i * step);
            if (p.X < other.Min.X - Clearance || p.X > other.Max.X + Clearance || p.Z < other.Min.Z - Clearance || p.Z > other.Max.Z + Clearance) continue;
            for (int s = 0; s < other.Points.Count - 1; s++)
            {
                Vector3 a = other.Points[s], b = other.Points[s + 1];
                float t = RoadMath.Along(p, a, b, out float distance);
                if (distance >= Clearance || MathF.Abs(a.Y + (b.Y - a.Y) * t - p.Y) >= Headroom) continue;
                (start, end) = (MathF.Min(start, i * step), MathF.Max(end, i * step));
                break;
            }
        }
        return end < start ? null : (MathF.Max(0, start - step), MathF.Min(lane.Length, end + step));
    }
}

// Written out so that every runtime adds in the same order.
internal static class RoadMath
{
    public static float Length(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
    public static float Flat(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Z * v.Z);

    /// <summary>The closest point of a segment over the XZ plane, as a share of it.</summary>
    public static float Along(Vector3 p, Vector3 a, Vector3 b, out float distance)
    {
        float dx = b.X - a.X, dz = b.Z - a.Z, length = dx * dx + dz * dz;
        float t = length > 0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / length, 0, 1) : 0;
        float x = a.X + dx * t - p.X, z = a.Z + dz * t - p.Z;
        distance = MathF.Sqrt(x * x + z * z);
        return t;
    }
}
