using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// What a query looks at. By default it sees every enabled body and no triggers. Start from <c>new()</c>, because a
/// <c>default</c> filter sees nothing.
/// </summary>
public readonly record struct RigidFilter()
{
    /// <summary>One bit for each layer to look at. Make it with <see cref="Only"/>.</summary>
    public uint Layers { get; init; } = uint.MaxValue;

    /// <summary>Look at static bodies, terrain and sculpted ground.</summary>
    public bool Static { get; init; } = true;

    public bool Kinematic { get; init; } = true;

    public bool Dynamic { get; init; } = true;

    /// <summary>Look at triggers too, whatever their motion.</summary>
    public bool Triggers { get; init; }

    /// <summary>A body to look past, such as the one that asks. -1 for none.</summary>
    public int Except { get; init; } = -1;

    /// <summary>The bits for some layers.</summary>
    public static uint Only(params ReadOnlySpan<int> layers)
    {
        uint mask = 0;
        foreach (int layer in layers)
            mask |= (uint)layer < RigidWorld.LayerCount ? 1u << layer : throw new ArgumentOutOfRangeException(nameof(layers));
        return mask;
    }
}

// Questions about the current poses. They change nothing, and their answers come in the same order on every runtime.
public sealed partial class RigidWorld
{
    // The tree only narrows a search. It follows the bodies while they move and is built again once in a while.
    // Scenery has a tree of its own, so a character that moves and looks does not refit a whole level.
    private readonly PartTree _moving = new(), _scenery = new();
    private int[] _leaf = [];
    private Vector3[] _treeMin = [], _treeMax = [];
    private bool _treeBuilt;
    private int[] _near = new int[64];
    private RigidPart? _asked;

    /// <summary>Whether <see cref="CastRay"/> would hit anything. Stops at any hit, for example to check a line of sight.</summary>
    public bool TestRay(Vector3 from, Vector3 to, RigidFilter? filter = null) =>
        CastRayInto(from, to, out _, filter ?? new(), any: true);

    /// <summary>
    /// Find the first body between two points. A shape that contains the start does not count, and a triangle mesh is hit from
    /// its front only. Of bodies at the same distance the lowest id wins, and shapes win over terrain.
    /// </summary>
    public bool CastRay(Vector3 from, Vector3 to, out RigidRayHit hit, RigidFilter? filter = null) =>
        CastRayInto(from, to, out hit, filter ?? new(), any: false);

    private bool CastRayInto(Vector3 from, Vector3 to, out RigidRayHit hit, in RigidFilter see, bool any)
    {
        CheckPath(from, to);
        var d = to - from;
        hit = new(-1, 1, to, default);
        // Resolve ties by part index so nearest-hit rays need no sort. Parts follow body
        // order, even when a removed slot is reused. Keep the existing open endpoint.
        int bestPart = -1;
        foreach (int i in Along(BoxSweep.Ray(from, d), ordered: false))
            if (Sees(see, _parts[i].Body) && RayMeets(i, from, d, out float t, out var normal, hit.Fraction)
                && (t < hit.Fraction || t == hit.Fraction && i < bestPart))
            {
                if (any) return true;
                bestPart = i;
                hit = Hit(i, t, from + Scale(d, t), normal);
            }
        foreach (int ground in _grounds)
            if (GroundOf(ground) is { } terrain && Sees(see, ground) && terrain.Cast(from, d, out float t, out var normal) && t < hit.Fraction)
            {
                if (any) return true;
                hit = new(ground, t, from + Scale(d, t), normal);
            }
        foreach (int cave in _caves)
            if (Sees(see, cave) && RayIntoCaves(cave, from, d, out var found) && found.Fraction < hit.Fraction)
            {
                if (any) return true;
                hit = found;
            }
        return hit.Body >= 0;
    }

    /// <summary>
    /// List every body between two points where the ray first enters it, nearest first. Bodies at the same distance come in the
    /// order of their ids, and terrain after them.
    /// </summary>
    public int CastRayAll(Vector3 from, Vector3 to, List<RigidRayHit> hits, RigidFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(hits);
        CheckPath(from, to);
        var see = filter ?? new();
        var d = to - from;
        hits.Clear();
        foreach (int i in Along(BoxSweep.Ray(from, d)))
            if (Sees(see, _parts[i].Body) && RayMeets(i, from, d, out float t, out var normal)) Keep(hits, Hit(i, t, from + Scale(d, t), normal));
        foreach (int ground in _grounds)
            if (GroundOf(ground) is { } terrain && Sees(see, ground) && terrain.Cast(from, d, out float t, out var normal))
                hits.Add(new(ground, t, from + Scale(d, t), normal));
        foreach (int cave in _caves)
            if (Sees(see, cave) && RayIntoCaves(cave, from, d, out var found)) hits.Add(found);
        return Order(hits);
    }

    /// <summary>Whether <see cref="CastShape"/> would hit anything. Stops at any hit, for example to check clearance.</summary>
    public bool TestShape(in RigidShape shape, Vector3 from, Vector3 to, Quaternion? orientation = null, RigidFilter? filter = null) =>
        CastShapeInto(shape, from, to, orientation, filter ?? new(), null, any: true).Body >= 0;

    /// <summary>
    /// Move a shape along a straight line without turning it and find the first body it touches. The point lies on that body and
    /// the normal points toward the shape. A body that the shape overlaps at the start is hit at fraction zero. One that it only
    /// touches is hit only if the shape moves into it, so a box slides along the floor it stands on. The shape stops within 0.0001 units of
    /// the surface. It cannot be a triangle mesh.
    /// </summary>
    public bool CastShape(in RigidShape shape, Vector3 from, Vector3 to, out RigidRayHit hit, Quaternion? orientation = null, RigidFilter? filter = null)
    {
        hit = CastShapeInto(shape, from, to, orientation, filter ?? new(), null, any: false);
        return hit.Body >= 0;
    }

    /// <summary>List every body that a moving shape touches on its way, as if the others were not there. The order is that of <see cref="CastRayAll"/>.</summary>
    public int CastShapeAll(in RigidShape shape, Vector3 from, Vector3 to, List<RigidRayHit> hits, Quaternion? orientation = null, RigidFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(hits);
        CastShapeInto(shape, from, to, orientation, filter ?? new(), hits, any: false);
        return Order(hits);
    }

    /// <summary>
    /// List the bodies that a shape overlaps, in the order of their ids. The overlap must be deeper than <see cref="LinearSlop"/>, so a box
    /// that stands on a floor does not overlap it. Terrain and sculpted ground are solid throughout. A triangle mesh is a surface, so a shape
    /// entirely behind it does not overlap it.
    /// </summary>
    public int Overlap(in RigidShape shape, Vector3 position, List<int> bodies, Quaternion? orientation = null, RigidFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        bodies.Clear();
        OverlapInto(Ask(shape, position, orientation), filter ?? new(), bodies);
        return bodies.Count;
    }

    /// <summary>Whether a shape overlaps any body. See <see cref="Overlap"/>.</summary>
    public bool Overlaps(in RigidShape shape, Vector3 position, Quaternion? orientation = null, RigidFilter? filter = null) =>
        OverlapInto(Ask(shape, position, orientation), filter ?? new(), null);

    private static void CheckPath(Vector3 from, Vector3 to)
    {
        if (!Physics3D.Finite(from) || !Physics3D.Finite(to)) throw new ArgumentException("Expected finite points.");
    }

    private bool Sees(in RigidFilter filter, int id)
    {
        ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[id];
        if (b.Disabled || b.Removed || id == filter.Except || (filter.Layers & 1u << b.Layer) == 0) return false;
        if (b.Trigger) return filter.Triggers;
        return b.Motion switch { RigidMotion.Static => filter.Static, RigidMotion.Kinematic => filter.Kinematic, _ => filter.Dynamic };
    }

    private bool RayMeets(int index, Vector3 from, Vector3 d, out float t, out Vector3 normal, float limit = 1)
    {
        var part = _parts[index];
        var to = from + d;
        (t, normal) = (1, default);
        return !Apart(part, Vector3.Min(from, to), Vector3.Max(from, to)) && RayInto(part, from, d, limit, out t, out normal);
    }

    private RigidRayHit Hit(int part, float t, Vector3 point, Vector3 normal)
    {
        int body = _parts[part].Body;
        return new(body, t, point, normal) { Shape = part - _bodies[body].FirstPart };
    }

    // A body comes once, where its nearest shape is hit. The shapes of a body follow each other.
    private static void Keep(List<RigidRayHit> hits, in RigidRayHit hit)
    {
        if (hits.Count == 0 || hits[^1].Body != hit.Body) hits.Add(hit);
        else if (hit.Fraction < hits[^1].Fraction) hits[^1] = hit;
    }

    // Insertion sort keeps equal hits in order.
    private static int Order(List<RigidRayHit> hits)
    {
        var span = CollectionsMarshal.AsSpan(hits);
        for (int i = 1; i < span.Length; i++)
        {
            var hit = span[i];
            int j = i - 1;
            for (; j >= 0 && span[j].Fraction > hit.Fraction; j--) span[j + 1] = span[j];
            span[j + 1] = hit;
        }
        return hits.Count;
    }

    private RigidPart Ask(in RigidShape shape, Vector3 position, Quaternion? orientation)
    {
        if (shape.Mesh is not null) throw new ArgumentException("A triangle mesh cannot ask.", nameof(shape));
        if (shape.Hull is null && !(shape.Radius > 0)) throw new ArgumentException("Expected a shape.", nameof(shape));
        var rotation = orientation ?? Quaternion.Identity;
        if (!Physics3D.Finite(position) || !RigidMath.Finite(rotation) || !(rotation.LengthSquared() > 0)) throw new ArgumentException("Expected a finite pose.");
        if (_asked is null || _asked.Shape.Hull != shape.Hull || _asked.Shape.Kind != shape.Kind)
            _asked = new() { Shape = shape, Body = -1, LocalPosition = shape.Position, LocalRotation = shape.Rotation };
        (_asked.Shape, _asked.LocalPosition, _asked.LocalRotation) = (shape, shape.Position, shape.Rotation);
        _asked.Pose(position, RigidMath.Normalize(rotation));
        return _asked;
    }

    private bool OverlapInto(RigidPart asked, in RigidFilter see, List<int>? bodies)
    {
        foreach (int i in Near(asked.Min, asked.Max, ordered: bodies != null))
        {
            var part = _parts[i];
            if (Apart(part, asked.Min, asked.Max) || !Sees(see, part.Body) || bodies?.Count > 0 && bodies[^1] == part.Body) continue;
            if (!(RigidCollision.Separation(asked, part, 0) < -LinearSlop)) continue;
            if (bodies is null) return true;
            bodies.Add(part.Body);
        }
        foreach (int ground in _grounds)
        {
            if (GroundOf(ground) is not { } terrain || !Sees(see, ground) || !(GroundSeparation(terrain, asked, 0) < -LinearSlop)) continue;
            if (bodies is null) return true;
            bodies.Insert(~bodies.BinarySearch(ground), ground);
        }
        foreach (int cave in _caves)
        {
            if (CaveOf(cave) is not { } sculpted || !Sees(see, cave) || !(CaveSeparation(cave, sculpted, asked, 0) < -LinearSlop)) continue;
            if (bodies is null) return true;
            bodies.Insert(~bodies.BinarySearch(cave), cave);
        }
        return bodies?.Count > 0;
    }

    private RigidRayHit CastShapeInto(in RigidShape shape, Vector3 from, Vector3 to, Quaternion? orientation, in RigidFilter see,
        List<RigidRayHit>? hits, bool any)
    {
        CheckPath(from, to);
        var asked = Ask(shape, from, orientation);
        var d = to - from;
        var best = new RigidRayHit(-1, 1, to, default);
        hits?.Clear();
        var path = BoxSweep.Move(asked.Min, asked.Max, d, LinearSlop);
        foreach (int i in Along(path, ordered: !any))
        {
            var part = _parts[i];
            if (path.Misses(part.Min, part.Max) || !Sees(see, part.Body)) continue;
            if (part.Shape.Mesh is not null ? CastOntoMesh(asked, part, d, out var hit) : CastOnto(asked, part, d, best.Fraction, out hit))
                if (Record(Hit(i, hit.Fraction, hit.Point, hit.Normal))) return best;
        }
        foreach (int ground in _grounds)
            if (GroundOf(ground) is { } terrain && Sees(see, ground) && CastOntoGround(asked, terrain, d, out var hit))
                if (Record(hit with { Body = ground })) return best;
        foreach (int cave in _caves)
            if (CaveOf(cave) is { } sculpted && Sees(see, cave) && CastOntoCaves(asked, cave, sculpted, d, out var found))
                if (Record(found)) return best;
        return best;

        // Only the all-hits query needs a list. For a nearest hit, visit in id order and keep the first tie.
        bool Record(in RigidRayHit hit)
        {
            if (hits != null)
            {
                Keep(hits, hit);
                return false;
            }
            if (best.Body < 0 || hit.Fraction < best.Fraction) best = hit;
            return any || best.Fraction == 0;
        }
    }

    private static bool CastOnto(RigidPart asked, RigidPart part, Vector3 d, float limit, out RigidRayHit hit)
    {
        hit = default;
        Span<ManifoldPoint> points = stackalloc ManifoldPoint[4];
        // The normal of the shallowest way out tells whether a shape that touches already moves in or away.
        int count = RigidCollision.Collide(part, asked, RigidDistance.Touch, points, out var normal), deepest = 0;
        for (int i = 1; i < count; i++)
            if (points[i].Separation < points[deepest].Separation) deepest = i;
        if (count > 0 && points[deepest].Separation <= 0)
        {
            if (!StartsIn(points[deepest], normal, d)) return false;
            hit = new(0, 0, points[deepest].Position - Scale(normal, .5f * points[deepest].Separation), normal);
            return true;
        }
        if (!RigidDistance.Cast(part.Points, asked.Points, part.Shape.Radius + asked.Shape.Radius, d, limit, out float t, out var at)) return false;
        hit = new(0, t, at.OnA + Scale(at.Normal, part.Shape.Radius), at.Normal);
        return true;
    }

    private static bool StartsIn(in ManifoldPoint deepest, Vector3 normal, Vector3 d) =>
        deepest.Separation < -LinearSlop || Dot(normal, d) < -1e-4f * Length(d);

    // The deepest contact of a shape that already touches a surface of many triangles.
    private bool StartsOn(Vector3 d, out RigidRayHit hit)
    {
        hit = default;
        float least = float.PositiveInfinity;
        for (int m = 0; m < _touching.Count; m++)
            foreach (ref readonly var point in _touching.Manifold(m, out var normal))
            {
                if (point.Separation > 0 || point.Separation >= least || !StartsIn(point, normal, d)) continue;
                least = point.Separation;
                hit = new(0, 0, point.Position - Scale(normal, .5f * point.Separation), normal);
            }
        return !float.IsPositiveInfinity(least);
    }

    private bool CastOntoMesh(RigidPart asked, RigidPart part, Vector3 d, out RigidRayHit hit)
    {
        _touching.Clear();
        MeshCollision.Collide(asked, part, 0, _touching);
        if (StartsOn(d, out hit)) return true;
        float limit = 1;
        bool any = false;
        Span<Vector3> corners = stackalloc Vector3[3];
        foreach (int index in MeshCollision.Along(part, asked, d, ref _castNear))
        {
            var t = new MeshTriangle(part, index);
            if (Dot(t.Normal, asked.Centroid - t.A) < 0) continue;
            (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
            if (!RigidDistance.Cast(corners, asked.Points, asked.Shape.Radius, d, limit, out float time, out var at)) continue;
            // Another triangle is nearer than one that is touched on an inner seam.
            if (!MeshCollision.Protrudes(part, index, Feature(at, corners), at.Normal)) continue;
            (limit, any) = (time, true);
            hit = new(0, time, at.OnA, at.Normal);
        }
        return any;
    }

    private int[] _castNear = new int[32];

    // The corners that carry a point of a triangle, one bit each.
    private static int Feature(in RigidDistance.Result at, ReadOnlySpan<Vector3> t)
    {
        var normal = RigidMath.Normalize(Cross(t[1] - t[0], t[2] - t[0]));
        GroundCollision.Closest(t[0], t[1], t[2], normal, at.OnA, out int corners);
        // The nearest point rounds. Near a face its normal decides.
        return Dot(at.Normal, normal) > 1 - 1e-6f ? 7 : corners == 7 ? NearestEdge(at.OnA, t) : corners;
    }

    private static int NearestEdge(Vector3 p, ReadOnlySpan<Vector3> t)
    {
        int best = 7;
        float least = float.PositiveInfinity;
        for (int i = 0; i < 3; i++)
        {
            Vector3 a = t[i], along = t[(i + 1) % 3] - a, off = Cross(p - a, along);
            float distance = Dot(off, off) / Dot(along, along);
            if (distance < least) (least, best) = (distance, 1 << i | 1 << (i + 1) % 3);
        }
        return best;
    }

    private bool CastOntoGround(RigidPart asked, Terrain terrain, Vector3 d, out RigidRayHit hit)
    {
        hit = default;
        if (_patch.Read(terrain, asked.Min, asked.Max, LinearSlop) && asked.Min.Y <= _patch.Highest)
        {
            _touching.Clear();
            GroundCollision.Collide(asked, _patch, 0, _touching);
            if (StartsOn(d, out hit)) return true;
        }
        // A long path reads the ground in stretches, so a cast across a valley stays cheap.
        float flat = MathF.Sqrt(d.X * d.X + d.Z * d.Z), stretch = 16 * terrain.CellSize;
        int steps = Math.Max(1, (int)MathF.Min(MathF.Ceiling(flat / stretch), 1 << 20));
        Span<Vector3> corners = stackalloc Vector3[3];
        for (int step = 0; step < steps; step++)
        {
            float t0 = (float)step / steps, t1 = (float)(step + 1) / steps;
            Vector3 a = Scale(d, t0), b = Scale(d, t1);
            Vector3 min = asked.Min + Vector3.Min(a, b), max = asked.Max + Vector3.Max(a, b);
            if (!_patch.Read(terrain, min, max, LinearSlop) || min.Y > _patch.Highest) continue;
            float limit = MathF.Min(1, t1 + 1e-3f);
            bool any = false;
            for (int z = _patch.Z0; z < _patch.Z1; z++)
                for (int x = _patch.X0; x < _patch.X1; x++)
                    for (int side = 0; side < 2; side++)
                    {
                        var t = new GroundTriangle(_patch, x, z, side == 0);
                        if (min.Y > MathF.Max(t.A.Y, MathF.Max(t.B.Y, t.C.Y))) continue;
                        (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
                        if (!RigidDistance.Cast(corners, asked.Points, asked.Shape.Radius, d, limit, out float time, out var at)) continue;
                        bool protrudes = Feature(at, corners) switch
                        {
                            1 => _patch.Protrudes(t.CornerA, at.Normal),
                            2 => _patch.Protrudes(t.CornerB, at.Normal),
                            4 => _patch.Protrudes(t.CornerC, at.Normal),
                            3 => _patch.Protrudes(t.CornerA, t.CornerB, at.Normal),
                            5 => _patch.Protrudes(t.CornerA, t.CornerC, at.Normal),
                            6 => _patch.Protrudes(t.CornerB, t.CornerC, at.Normal),
                            _ => true
                        };
                        if (!protrudes) continue;
                        (limit, any) = (time, true);
                        hit = new(0, time, at.OnA, at.Normal);
                    }
            if (any) return true;
        }
        return false;
    }

    private ReadOnlySpan<int> Near(Vector3 min, Vector3 max, bool ordered = true)
    {
        FitTree();
        return Around(min, max, ordered);
    }

    private ReadOnlySpan<int> Along(in BoxSweep path, bool ordered = true)
    {
        FitTree();
        int found = _scenery.Tree.FindAlong(path, ref _near, _moving.Tree.FindAlong(path, ref _near, 0));
        return ordered ? BoxTree.Sorted(_near, found) : _near.AsSpan(0, found);
    }

    private ReadOnlySpan<int> Around(Vector3 min, Vector3 max, bool ordered = true)
    {
        int found = _scenery.Tree.Find(min, max, ref _near, _moving.Tree.Find(min, max, ref _near, 0));
        return ordered ? BoxTree.Sorted(_near, found) : _near.AsSpan(0, found);
    }

    private ReadOnlySpan<int> AroundOrMoving(Vector3 min, Vector3 max)
    {
        int found = _scenery.Tree.Find(min, max, ref _near, 0);
        int total = found + _moving.Parts.Count;
        if (_near.Length < total) Array.Resize(ref _near, total);
        _moving.Parts.CopyTo(_near, found);
        return BoxTree.Sorted(_near, total);
    }

    private void Unfit(in Body b)
    {
        if (_treeBuilt) (b.Motion == RigidMotion.Static ? _scenery : _moving).Moved(b);
    }

    private void FitTree()
    {
        if (!_treeBuilt)
        {
            if (_treeMin.Length < _parts.Count)
            {
                _treeMin = new Vector3[Math.Max(_parts.Count, _treeMin.Length * 2)];
                _treeMax = new Vector3[_treeMin.Length];
                _leaf = new int[_treeMin.Length];
            }
            _moving.Parts.Clear();
            _scenery.Parts.Clear();
            foreach (int part in _order)
                (_bodies[_parts[part].Body].Motion == RigidMotion.Static ? _scenery : _moving).Parts.Add(part);
        }
        _moving.Fit(this);
        _scenery.Fit(this);
        _treeBuilt = true;
    }

    private sealed class PartTree
    {
        public readonly BoxTree Tree = new();
        public readonly List<int> Parts = [];
        private readonly List<int> _changed = [];
        private int _fullAt;
        private long _updates;

        public void Moved(in Body body)
        {
            // Once a full refit is cheaper, stop recording individual parts.
            for (int i = 0; i < body.PartCount && _changed.Count < _fullAt; i++)
                _changed.Add(body.FirstPart + i);
        }

        public void Fit(RigidWorld world)
        {
            if (world._treeBuilt && _changed.Count == 0) return;
            var min = world._treeMin;
            var max = world._treeMax;
            bool full = _changed.Count >= _fullAt;
            // Rebuild after the equivalent of 60 complete refits. A single moving part
            // should not cause the whole tree to be sorted again every 60 queries.
            _updates += full ? Parts.Count : _changed.Count;
            bool rebuild = !world._treeBuilt || _updates >= 60L * Parts.Count;
            foreach (int i in rebuild || full ? Parts : _changed)
                (min[i], max[i]) = (world._parts[i].Min, world._parts[i].Max);
            if (rebuild)
            {
                Tree.Build(CollectionsMarshal.AsSpan(Parts), min, max);
                Tree.IndexLeaves(world._leaf);
                // A leaf update costs one path to the root.
                _fullAt = Math.Max(1, Parts.Count / (1 + BitOperations.Log2((uint)Parts.Count)));
                _updates = 0;
            }
            else if (full) Tree.Refit(min, max);
            else foreach (int i in _changed) Tree.RefitLeaf(world._leaf[i], min, max);
            _changed.Clear();
        }
    }
}
