using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.Math2D;

namespace Mantis.Core;

/// <summary>
/// Where a ray or a moving shape met a body. The point lies on that body, and the normal points away from it. For the tile
/// that was hit, ask <see cref="TileLayer.CellAt"/> for a point a little inside: <c>Point - Normal</c>.
/// </summary>
public readonly record struct RayHit2D(int Body, float Fraction, Vector2 Point, Vector2 Normal);

// Questions about the current poses, and areas that report who is inside.
public sealed partial class World2D
{
    private readonly List<int> _triggers = [];
    private List<ulong> _inside = [], _wasInside = [];
    private readonly List<RigidTriggerEvent> _triggerEvents = [];

    /// <summary>Who entered and left a trigger in the latest tick, ordered by trigger and then by body.</summary>
    public ReadOnlySpan<RigidTriggerEvent> TriggerEvents => CollectionsMarshal.AsSpan(_triggerEvents);

    /// <summary>Whether a body was inside a trigger after the latest tick.</summary>
    public bool IsInside(int trigger, int body) => _inside.BinarySearch(PairOf(trigger, body)) >= 0;

    private static ulong PairOf(int trigger, int body) => (ulong)(uint)trigger << 32 | (uint)body;

    private void FindTriggered()
    {
        _triggerEvents.Clear();
        (_inside, _wasInside) = (_wasInside, _inside);
        _inside.Clear();
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        foreach (int trigger in _triggers)
        {
            ref readonly var area = ref bodies[trigger];
            if (area.Disabled) continue;
            foreach (var part in _parts)
            {
                ref readonly var b = ref bodies[part.Body];
                if (b.Motion == RigidMotion.Static || b.Trigger || b.Disabled || !LayersMeet(area.Layer, b.Layer)) continue;
                ulong pair = PairOf(trigger, part.Body);
                // Add appends triggers in ID order and keeps each body's parts together. Only
                // _order is rearranged by the broad phase. A match covers the remaining parts.
                if (_inside.Count != 0 && _inside[^1] == pair) continue;
                bool inside = false, crossed = false;
                var way = b.Center - b.StartCenter;
                for (int i = area.First; i < area.First + area.Count && !inside; i++)
                {
                    var zone = _parts[i];
                    inside = Boxes(zone, part, 0) && Apart(zone, part) < -Slop;
                    // A fast body may pass all the way through within one tick.
                    if (!inside && !crossed) crossed = b.Solving && Length(way) > b.MinExtent
                        && Collision2D.Ray(zone.Points, zone.Normals, zone.Shape.Radius + .5f * b.MinExtent, b.StartCenter, way, out _, out _);
                }
                if (inside) _inside.Add(pair);
                else if (crossed && (_crossed.Count == 0 || _crossed[^1] != pair)) _crossed.Add(pair);
            }
        }
        // Both lists are sorted by trigger and then body. Merge them in event order.
        int old = 0;
        foreach (ulong pair in _inside)
        {
            while (old < _wasInside.Count && _wasInside[old] < pair) Report(_wasInside[old++], false);
            if (old < _wasInside.Count && _wasInside[old] == pair) old++;
            else Report(pair, true);
        }
        while (old < _wasInside.Count) Report(_wasInside[old++], false);
        if (_crossed.Count == 0) return;
        foreach (ulong pair in _crossed)
        {
            if (_inside.BinarySearch(pair) >= 0 || _wasInside.BinarySearch(pair) >= 0) continue;
            Report(pair, true);
            Report(pair, false);
        }
        _crossed.Clear();
        // Entering comes before leaving for the same pair.
        _triggerEvents.Sort((a, b) => (a.Trigger, a.Body, a.Entered ? 0 : 1).CompareTo((b.Trigger, b.Body, b.Entered ? 0 : 1)));
    }

    private readonly List<ulong> _crossed = [];

    private void Report(ulong pair, bool entered) => _triggerEvents.Add(new((int)(pair >> 32), (int)(uint)pair, entered));

    private static float Apart(Part a, Part b) =>
        Collision2D.Distance(a.Points, a.Normals, a.Shape.Radius, b.Points, b.Normals, b.Shape.Radius, out _, out _);

    private bool Sees(in RigidFilter filter, int id)
    {
        ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[id];
        if (b.Disabled || id == filter.Except || (filter.Layers & 1u << b.Layer) == 0) return false;
        if (b.Trigger) return filter.Triggers;
        return b.Motion switch { RigidMotion.Static => filter.Static, RigidMotion.Kinematic => filter.Kinematic, _ => filter.Dynamic };
    }

    /// <summary>
    /// Find the first body between two points. A shape that contains the start does not count, and tiles and ledges are hit from
    /// their front only.
    /// </summary>
    public bool CastRay(Vector2 from, Vector2 to, out RayHit2D hit, RigidFilter? filter = null)
    {
        if (!Finite(from) || !Finite(to)) throw new ArgumentException("Expected finite points.");
        var see = filter ?? new();
        var d = to - from;
        hit = new(-1, 1, to, default);
        Vector2 low = new(MathF.Min(from.X, to.X), MathF.Min(from.Y, to.Y)), high = new(MathF.Max(from.X, to.X), MathF.Max(from.Y, to.Y));
        foreach (var part in _parts)
        {
            if (!Candidate(part, low, high, see)) continue;
            float t;
            Vector2 normal;
            if (part.Shape.Kind == Shape2DKind.Ledge) (t, normal) = (Crossing(part.Points[0], part.Points[1], part.Normals[0], from, d), part.Normals[0]);
            else if (!Collision2D.Ray(part.Points, part.Normals, part.Shape.Radius, from, d, out t, out normal)) continue;
            if (t < hit.Fraction) hit = new(part.Body, t, from + Scale(d, t), normal);
        }
        foreach (int ground in _grounds)
        {
            if (!Sees(see, ground)) continue;
            var body = _bodies[ground];
            body.Tiles!.Near(low - body.Center, high - body.Center, _near);
            foreach (int index in _near)
            {
                var e = body.Tiles.Edges[index];
                float t = Crossing(body.Center + e.A, body.Center + e.B, e.Normal, from, d);
                if (t < hit.Fraction) hit = new(ground, t, from + Scale(d, t), e.Normal);
            }
        }
        return hit.Body >= 0;
    }

    private static float Crossing(Vector2 a, Vector2 b, Vector2 normal, Vector2 from, Vector2 d)
    {
        float speed = Dot(normal, d), gap = Dot(normal, from - a);
        if (speed >= 0 || gap < 0) return float.PositiveInfinity;
        float t = -gap / speed;
        if (t > 1) return float.PositiveInfinity;
        float x = Dot(from + Scale(d, t) - a, b - a);
        return x >= 0 && x <= Dot(b - a, b - a) ? t : float.PositiveInfinity;
    }

    /// <summary>
    /// Move a shape along a straight line without turning it and find the first body it touches. A body that it overlaps at the
    /// start is hit at fraction zero. One that it only touches is hit only if the shape moves into it.
    /// </summary>
    public bool CastShape(in Shape2D shape, Vector2 from, Vector2 to, out RayHit2D hit, Rotation2D? rotation = null, RigidFilter? filter = null)
    {
        if (!Finite(from) || !Finite(to)) throw new ArgumentException("Expected finite points.");
        var asked = new Query(shape, from, rotation, stackalloc Vector2[2 * Convex2D.MaxPoints]);
        var see = filter ?? new();
        var d = to - from;
        Vector2 min = new(asked.Min.X + MathF.Min(d.X, 0), asked.Min.Y + MathF.Min(d.Y, 0)), max = new(asked.Max.X + MathF.Max(d.X, 0), asked.Max.Y + MathF.Max(d.Y, 0));
        GatherTiles(min, max, see, _found);
        Span<Vector2> moved = stackalloc Vector2[asked.Points.Length];
        hit = new(-1, 1, to, default);
        foreach (ref readonly var solid in CollectionsMarshal.AsSpan(_found.Solids))
            if (Sweep(asked, moved, _found.PointsOf(solid), _found.NormalsOf(solid), solid.Radius, solid.Ledge,
                d, hit.Fraction, out float t, out var point, out var normal)) hit = new(solid.Body, t, point, normal);
        // Keep the same order as Gather, but read body points in place. Ties depend on this order.
        foreach (var part in CollectionsMarshal.AsSpan(_parts))
        {
            if (!Candidate(part, min, max, see)) continue;
            if (Sweep(asked, moved, part.Points, part.Normals, part.Shape.Radius, part.Shape.Kind == Shape2DKind.Ledge,
                d, hit.Fraction, out float t, out var point, out var normal)) hit = new(part.Body, t, point, normal);
        }
        return hit.Body >= 0;
    }

    /// <summary>List the bodies that a shape overlaps, in the order of their ids. A box that stands on a floor does not overlap it.</summary>
    public int Overlap(in Shape2D shape, Vector2 position, List<int> bodies, Rotation2D? rotation = null, RigidFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        bodies.Clear();
        return FindOverlaps(shape, position, rotation, filter ?? new(), bodies);
    }

    /// <summary>Whether a shape overlaps any body. See <see cref="Overlap"/>.</summary>
    public bool Overlaps(in Shape2D shape, Vector2 position, Rotation2D? rotation = null, RigidFilter? filter = null) =>
        FindOverlaps(shape, position, rotation, filter ?? new(), null) > 0;

    private readonly Solids2D _found = new();

    private int FindOverlaps(in Shape2D shape, Vector2 position, Rotation2D? rotation, in RigidFilter see, List<int>? bodies)
    {
        var asked = new Query(shape, position, rotation, stackalloc Vector2[2 * Convex2D.MaxPoints]);
        GatherTiles(asked.Min, asked.Max, see, _found);
        // Each tile body contributes a consecutive run of pieces, as does each body in _parts.
        int last = -1;
        foreach (ref readonly var solid in CollectionsMarshal.AsSpan(_found.Solids))
        {
            if (solid.Ledge || solid.Body == last) continue;
            if (Collision2D.Distance(asked.Points, asked.Normals, asked.Radius, _found.PointsOf(solid), _found.NormalsOf(solid), solid.Radius, out _, out _) < -Slop)
            {
                if (bodies == null) return 1;
                last = solid.Body;
                bodies.Add(last);
            }
        }
        bool tiles = last >= 0;
        foreach (var part in CollectionsMarshal.AsSpan(_parts))
        {
            if (!Candidate(part, asked.Min, asked.Max, see) || part.Body == last || part.Shape.Kind == Shape2DKind.Ledge) continue;
            if (Collision2D.Distance(asked.Points, asked.Normals, asked.Radius, part.Points, part.Normals, part.Shape.Radius, out _, out _) < -Slop)
            {
                if (bodies == null) return 1;
                last = part.Body;
                bodies.Add(last);
            }
        }
        // The tile list and the part list each follow ID order. Only their combination can be out of order.
        if (tiles) bodies?.Sort();
        return bodies?.Count ?? 0;
    }

    // Query shapes have at most eight points and eight normals. The caller supplies both on its stack.
    private readonly ref struct Query
    {
        public readonly ReadOnlySpan<Vector2> Points, Normals;
        public readonly Vector2 Min, Max;
        public readonly float Radius;

        public Query(in Shape2D shape, Vector2 position, Rotation2D? rotation, Span<Vector2> storage)
        {
            if (shape.Points == null || shape.Kind == Shape2DKind.Ledge) throw new ArgumentException("Expected a shape with an inside.", nameof(shape));
            if (!Finite(position)) throw new ArgumentException("Expected a finite position.", nameof(position));
            var turn = (rotation ?? Rotation2D.Identity).Normalized();
            var points = storage[..shape.Points.Length];
            var normals = storage.Slice(points.Length, shape.Normals.Length);
            for (int i = 0; i < points.Length; i++) points[i] = position + turn.Apply(shape.Points[i]);
            for (int i = 0; i < normals.Length; i++) normals[i] = turn.Apply(shape.Normals[i]);
            Points = points;
            Normals = normals;
            Radius = shape.Radius;
            (Min, Max) = BoxOf(Points, Radius);
        }
    }

    private bool Candidate(Part part, Vector2 min, Vector2 max, in RigidFilter see) =>
        !(part.Min.X > max.X || part.Max.X < min.X || part.Min.Y > max.Y || part.Max.Y < min.Y) && Sees(see, part.Body);

    private void GatherTiles(Vector2 min, Vector2 max, in RigidFilter see, Solids2D into)
    {
        into.Clear();
        foreach (int ground in _grounds)
        {
            if (!Sees(see, ground)) continue;
            var body = _bodies[ground];
            into.AddTiles(body.Tiles!, body.Center, ground, min, max);
        }
    }

    /// <summary>Collect convex pieces near a box: the shapes of bodies and the solid parts of tiles.</summary>
    internal void Gather(Vector2 min, Vector2 max, in RigidFilter see, Solids2D into)
    {
        GatherTiles(min, max, see, into);
        foreach (var part in _parts)
        {
            if (!Candidate(part, min, max, see)) continue;
            into.Add(part.Body, part.Points, part.Normals, part.Shape.Radius, part.Shape.Kind == Shape2DKind.Ledge);
        }
    }

    // Shapes are convex, so the gap along the current normal closes at a steady speed and no step goes too far.
    private bool Sweep(in Query asked, Span<Vector2> points, ReadOnlySpan<Vector2> other, ReadOnlySpan<Vector2> faces,
        float radius, bool ledge, Vector2 d, float limit, out float t, out Vector2 point, out Vector2 normal)
    {
        (t, point, normal) = (0, default, default);
        float close = 1e-3f;
        for (int i = 0; i < 32; i++)
        {
            for (int p = 0; p < points.Length; p++) points[p] = asked.Points[p] + Scale(d, t);
            float gap = Collision2D.Distance(other, faces, radius, points, asked.Normals, asked.Radius, out normal, out point);
            float speed = -Dot(normal, d);
            if (ledge && (i == 0 && Lowest(points, faces[0], other[0]) - asked.Radius < -Slop || Dot(normal, faces[0]) < .5f)) return false;
            if (i == 0 && gap < -Slop) return true;
            if (speed <= 1e-9f) return false;
            if (gap <= close) return true;
            t += (gap - .5f * close) / speed;
            if (t >= limit) return false;
        }
        return true;
    }

    private static float Lowest(ReadOnlySpan<Vector2> points, Vector2 normal, Vector2 on)
    {
        float least = float.PositiveInfinity;
        foreach (var p in points) least = MathF.Min(least, Dot(normal, p - on));
        return least;
    }
}

// Convex pieces in the world, in lists that are used again every tick.
internal sealed class Solids2D
{
    public readonly record struct Solid(int Body, int First, int Count, int Faces, float Radius, bool Ledge);

    public readonly List<Solid> Solids = [];
    private readonly List<Vector2> _points = [], _normals = [];
    private readonly Action<int, int, TileShape, Vector2[]> _visit;
    private TileCollider? _tiles;
    private Vector2 _origin;
    private int _body;

    public Solids2D() => _visit = Visit;

    public ReadOnlySpan<Vector2> PointsOf(in Solid solid) => CollectionsMarshal.AsSpan(_points).Slice(solid.First, solid.Count);
    public ReadOnlySpan<Vector2> NormalsOf(in Solid solid) =>
        solid.Count == 1 ? [] : CollectionsMarshal.AsSpan(_normals).Slice(solid.Faces, solid.Ledge ? 1 : solid.Count);

    public void Clear()
    {
        Solids.Clear();
        _points.Clear();
        _normals.Clear();
    }

    public void Add(int body, ReadOnlySpan<Vector2> points, ReadOnlySpan<Vector2> normals, float radius, bool ledge)
    {
        Solids.Add(new(body, _points.Count, points.Length, _normals.Count, radius, ledge));
        _points.AddRange(points);
        _normals.AddRange(normals);
    }

    public void AddTiles(TileCollider tiles, Vector2 origin, int body, Vector2 min, Vector2 max)
    {
        (_tiles, _origin, _body) = (tiles, origin, body);
        tiles.Pieces(min - origin, max - origin, _visit);
    }

    private void Visit(int x, int y, TileShape shape, Vector2[] part)
    {
        int first = _points.Count, faces = _normals.Count;
        foreach (var p in part) _points.Add(_origin + _tiles!.At(x, y, p));
        for (int i = 0; i < (shape.OneWay ? 1 : part.Length); i++) _normals.Add(Convex2D.Normal(_points[first + i], _points[first + (i + 1) % part.Length]));
        Solids.Add(new(_body, first, part.Length, faces, 0, shape.OneWay));
    }
}
