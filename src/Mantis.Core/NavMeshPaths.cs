using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

public sealed partial class NavMesh
{
    /// <summary>How far a start may lie off the mesh, for example when an obstacle was placed on an agent.</summary>
    public const float StartDistance = 2;

    /// <summary>
    /// The mesh can be this much wider than the motor that walks it. Near the edge of a step the motor's feet are
    /// then still at the bottom where the mesh is already at the top.
    /// </summary>
    public const float EdgeDistance = .03f;

    // Round feet rest on the edge of a step beside the middle, so they are higher than the floor under it.
    private float RiseDistance => _world is null ? EdgeDistance : Body.StepHeight;

    private const double Slack = 1e-7;
    private const float Graze = 1e-4f, Landing = .02f;
    private readonly List<Cell> _flood = [];
    private int _mark;

    /// <summary>
    /// Find the shortest route between two points. Returns null if the start is farther than
    /// <see cref="StartDistance"/> from the mesh. The route takes links of the given kinds where they cost less than
    /// walking around.
    /// </summary>
    public NavPath? FindPath(Vector3 from, Vector3 to, NavLinkKind links = NavLinkKind.All)
    {
        Check(from);
        Check(to);
        Refresh();
        if (Stand(from, StartDistance, out from) is not { } start) return null;

        // Flood first. This decides cheaply whether the goal can be reached and where to go if it cannot.
        var goal = CellAt(to);
        bool complete = false;
        Cell closest = start;
        float best = float.PositiveInfinity;
        Vector3 end = from;
        bool linked = Linked && links != NavLinkKind.None;
        Begin(start);
        for (int i = 0, j = 0; !complete; i++)
        {
            // Walk everywhere first, because a link has to be tested before it can be used.
            while (linked && i == _flood.Count && j < _flood.Count)
                foreach (var leap in LeapsFrom(_flood[j++]))
                    if ((leap.Link.Kind & links) != 0 && Opens(leap)) Visit((Cell)leap.Floor!);
            if (i == _flood.Count) break;
            var cell = _flood[i];
            if (cell == goal) complete = true;
            var at = Clamp(cell, to);
            float distance = Squared(at - to);
            if (complete || distance < best) (closest, best, end) = (cell, distance, at);
            foreach (var link in cell.Links) Visit(link.To);
        }
        return Search(start, from, closest, end, complete, linked ? links : NavLinkKind.None);
    }

    // ---- Shortest path (Polyanya, Cui, Harabor and Grastien 2017). A search node is a root point and the part of
    // a portal that it sees. The path only turns at corners of blocked areas, so the result needs no smoothing.

    private sealed class Node
    {
        public Node? Parent;
        public Link Link = null!;
        public Root Root;
        public double G, Lo, Hi;
        public bool Final;
        // The node stands at the end of a link. Via is where the walk to the link last turned.
        public NavLeap? Leap;
        public Root Via;
    }

    private readonly record struct Root(float X, float Z, float Y);

    // The working memory of a search, kept for the next one. A search can open thousands of nodes.
    private readonly PriorityQueue<Node, (double, int)> _open = new();
    private readonly List<Node> _nodes = [];
    private readonly Dictionary<Root, double> _roots = [];
    private readonly Dictionary<(Root, Link), int> _seen = [];
    private readonly List<(double Lo, double Hi, double G, int Before)> _intervals = [];

    private NavPath Search(Cell start, Vector3 from, Cell goal, Vector3 to, bool complete, NavLinkKind links)
    {
        if (start == goal) return new([from, to], (float)Distance(from.X, from.Z, to.X, to.Z), complete);
        _open.Clear();
        _roots.Clear();
        _seen.Clear();
        _intervals.Clear();
        int order = 0;
        var origin = new Root(from.X, from.Z, from.Y);
        Leave(null, start, origin, 0);
        while (_open.TryDequeue(out var node, out _))
        {
            if (node.Final) return Trace(node);
            if (_roots[node.Root] < node.G - Slack) continue;
            if (node.Leap is { } arrived)
            {
                var floor = (Cell)arrived.Floor!;
                if (floor == goal)
                {
                    double total = node.G + Distance(node.Root.X, node.Root.Z, to.X, to.Z);
                    Open(node, null!, node.Root, total, 0, 0, true, total);
                }
                Leave(node, floor, node.Root, node.G);
                continue;
            }
            var (link, root) = (node.Link, node.Root);
            var cell = link.To;
            // Turning is possible only at a true corner, and only if this node still reaches it.
            Root? low = node.Lo == link.Lo && Corner(link, false) ? Turn(link, link.Lo) : null;
            Root? high = node.Hi == link.Hi && Corner(link, true) ? Turn(link, link.Hi) : null;
            double gLow = low is { } l ? node.G + Distance(root.X, root.Z, l.X, l.Z) : 0;
            double gHigh = high is { } h ? node.G + Distance(root.X, root.Z, h.X, h.Z) : 0;
            if (cell == goal)
            {
                var (below, above) = Sides(node, to.X, to.Z);
                if (below > Slack) { if (low is { } r) Finish(r, gLow); }
                else if (above > Slack) { if (high is { } r) Finish(r, gHigh); }
                else Finish(root, node.G);
            }
            foreach (var next in cell.Links)
            {
                if (next.To == link.From) continue;
                var (below0, above0) = next.AlongZ ? Sides(node, next.At, next.Lo) : Sides(node, next.Lo, next.At);
                var (below1, above1) = next.AlongZ ? Sides(node, next.At, next.Hi) : Sides(node, next.Hi, next.At);
                double lo = next.Lo, hi = next.Hi;
                if (Keep(ref lo, ref hi, next, -below0, -below1) && Keep(ref lo, ref hi, next, -above0, -above1))
                    Push(node, next, root, node.G, lo, hi);
                (lo, hi) = (next.Lo, next.Hi);
                if (low is { } a && Keep(ref lo, ref hi, next, below0, below1)) Push(node, next, a, gLow, lo, hi);
                (lo, hi) = (next.Lo, next.Hi);
                if (high is { } b && Keep(ref lo, ref hi, next, above0, above1)) Push(node, next, b, gHigh, lo, hi);
            }

            if (links != NavLinkKind.None)
                foreach (var leap in LeapsFrom(cell))
                {
                    var (below, above) = Sides(node, leap.Link.From.X, leap.Link.From.Z);
                    if (below > Slack) { if (low is { } r) Take(node, leap, r, gLow); }
                    else if (above > Slack) { if (high is { } r) Take(node, leap, r, gHigh); }
                    else Take(node, leap, root, node.G);
                }

            void Finish(Root r, double g)
            {
                double total = g + Distance(r.X, r.Z, to.X, to.Z);
                Open(node, link, r, total, node.Lo, node.Hi, true, total);
            }
        }
        // Rounding could only cause this at an opening as narrow as the smallest portal. Stay put.
        return new([from], 0, false);

        // Go on from a point that sees its whole cell.
        void Leave(Node? parent, Cell cell, Root root, double g)
        {
            foreach (var link in cell.Links) Push(parent, link, root, g, link.Lo, link.Hi);
            if (links == NavLinkKind.None) return;
            foreach (var leap in LeapsFrom(cell)) Take(parent, leap, root, g);
        }

        void Take(Node? parent, NavLeap leap, Root via, double g)
        {
            if ((leap.Link.Kind & links) == 0 || !Opens(leap)) return;
            var land = new Root(leap.Land.X, leap.Land.Z, leap.Land.Y);
            g += Distance(via.X, via.Z, leap.Link.From.X, leap.Link.From.Z) + leap.Cost;
            if (_roots.GetValueOrDefault(land, double.PositiveInfinity) <= g) return;
            _roots[land] = g;
            Open(parent, null!, land, g, 0, 0, false, g + Distance(land.X, land.Z, to.X, to.Z), leap, via);
        }

        void Push(Node? parent, Link link, Root root, double g, double lo, double hi)
        {
            // The slack at a cut can show the very end of a portal that leads back. A straight line cannot take it.
            if ((link.At - (link.AlongZ ? root.X : root.Z)) * link.Side < 0) return;
            double known = _roots.GetValueOrDefault(root, double.PositiveInfinity);
            if (known < g - Slack) return;
            _roots[root] = Math.Min(known, g);
            // Several equally long routes can reach one root. Expand each visible interval once.
            ref int last = ref CollectionsMarshal.GetValueRefOrAddDefault(_seen, (root, link), out bool met);
            for (int i = met ? last : -1; i >= 0; i = _intervals[i].Before)
                if (lo >= _intervals[i].Lo - Slack && hi <= _intervals[i].Hi + Slack && g >= _intervals[i].G - Slack) return;
            _intervals.Add((lo, hi, g, met ? last : -1));
            last = _intervals.Count - 1;
            Open(parent, link, root, g, lo, hi, false, g + Estimate(root, link, lo, hi));
        }

        void Open(Node? parent, Link link, Root root, double g, double lo, double hi, bool final, double estimate,
            NavLeap? leap = null, Root via = default)
        {
            if (order == _nodes.Count) _nodes.Add(new());
            var node = _nodes[order];
            (node.Parent, node.Link, node.Root, node.G, node.Lo, node.Hi, node.Final) = (parent, link, root, g, lo, hi, final);
            (node.Leap, node.Via) = (leap, via);
            _open.Enqueue(node, (estimate, order++));
        }

        double Estimate(Root root, Link link, double lo, double hi)
        {
            // Mirror the goal if it lies on the root's side of the portal, then bend at the closest visible point.
            var (rn, rt) = link.AlongZ ? (root.X, root.Z) : (root.Z, root.X);
            var (gn, gt) = link.AlongZ ? (to.X, to.Z) : (to.Z, to.X);
            double a = Math.Abs((double)rn - link.At), b = Math.Abs((double)gn - link.At);
            double t = Math.Clamp(a + b == 0 ? rt : rt + ((double)gt - rt) * (a / (a + b)), lo, hi);
            return Distance(rt, 0, t, a) + Distance(gt, 0, t, b);
        }

        NavPath Trace(Node last)
        {
            var points = new List<Vector3> { to };
            List<(int Back, NavLeap Leap)>? leaps = null;
            var corner = last.Root;
            for (Node? n = last; n is not null; n = n.Parent)
            {
                if (n.Root != corner) Bend(n);
                if (n.Leap is not { } leap) continue;
                points.Add(leap.Land);
                points.Add(leap.Link.From);
                (leaps ??= []).Add((points.Count - 1, leap));
                corner = n.Via;
            }
            points.Add(from);
            points.Reverse();
            var path = new NavPath(points, (float)last.G, complete);
            if (leaps is null) return path;
            leaps.Reverse();
            var at = new NavLeap?[points.Count];
            foreach (var (back, leap) in leaps) at[points.Count - 1 - back] = leap;
            return path with { Leaps = at, Links = [.. leaps.Select(l => (points.Count - 1 - l.Back, l.Leap.Link with { Cost = l.Leap.Cost }))] };

            void Bend(Node n)
            {
                // This node's portal is where the path turned. On the edge of a step or ramp the turn becomes two
                // points, one on each side, because a body that only touches the edge has not climbed it.
                if (n.Link.Climbs)
                {
                    points.Add(Beside(n.Link, n.Link.To, corner, n.Link.Side));
                    points.Add(Beside(n.Link, n.Link.From, corner, -n.Link.Side));
                }
                else points.Add(new(corner.X, corner.Y, corner.Z));
                corner = n.Root;
            }
        }
    }

    private static Vector3 Beside(Link link, Cell cell, Root corner, int side)
    {
        float depth = side * MathF.Min(Landing, (link.AlongZ ? cell.X1 - cell.X0 : cell.Z1 - cell.Z0) / 2);
        var (x, z) = link.AlongZ ? (link.At + depth, corner.Z) : (corner.X, link.At + depth);
        return new(x, cell.Height(x, z), z);
    }

    private static Root Turn(Link link, float t) => link.AlongZ
        ? new(link.At, t, link.From.Height(link.At, t))
        : new(t, link.At, link.From.Height(t, link.At));

    // How far a point lies outside the root's view through the node's interval, past its low and its high end.
    // Positive is outside. The values are scaled, and linear along any line.
    private static (double Below, double Above) Sides(Node node, double x, double z)
    {
        var link = node.Link;
        var (rn, rt) = link.AlongZ ? (node.Root.X, node.Root.Z) : (node.Root.Z, node.Root.X);
        var (n, t) = link.AlongZ ? (x, z) : (z, x);
        double reach = ((double)link.At - rn) * link.Side;
        if (reach <= 0)
        {
            // The root lies on the portal's line. It sees the whole next cell unless it is beside the interval.
            if (rt < node.Lo) return (1, -1);
            if (rt > node.Hi) return (-1, 1);
            return (-1, -1);
        }
        double depth = (n - rn) * link.Side / reach;
        return (rt + (node.Lo - rt) * depth - t, t - rt - (node.Hi - rt) * depth);
    }

    // Shorten an interval of a portal to where a linear function, given at the portal's ends, is positive. A cut
    // leaves a little slack and snaps to a nearby end, so a corner on the edge of the view stays usable.
    private static bool Keep(ref double lo, ref double hi, Link link, double f0, double f1)
    {
        if (f0 < 0 && f1 < 0) return false;
        if (f0 < 0 || f1 < 0)
        {
            double cut = link.Lo + ((double)link.Hi - link.Lo) * (f0 / (f0 - f1));
            if (f0 < 0) lo = Math.Max(lo, cut - Slack);
            else hi = Math.Min(hi, cut + Slack);
            if (lo - link.Lo < 2 * Slack) lo = link.Lo;
            if (link.Hi - hi < 2 * Slack) hi = link.Hi;
        }
        return hi > lo;
    }

    // A shortest path can turn at the end of a portal only if more than half of the surroundings are walkable and
    // the walkable part does not close around it. Counting a point too many only costs time, so count the quadrants
    // both by walking around the point and by probing near it, where edges can differ by a rounding error.
    private bool Corner(Link link, bool high)
    {
        // A change of the ground makes new links in its tile and in those around it, which is as far as a corner looks.
        if (!link.CornersKnown)
        {
            link.LoCorner = Test(link, false);
            link.HiCorner = Test(link, true);
            link.CornersKnown = true;
        }
        return high ? link.HiCorner : link.LoCorner;

        bool Test(Link link, bool high)
        {
            var (open, closed) = Walk(link, high);
            return !closed && (open >= 3 || Quadrants(link, high ? link.Hi : link.Lo) >= 3);
        }

        int Quadrants(Link link, float t)
        {
            var (x, z) = link.AlongZ ? (link.At, t) : (t, link.At);
            float y = link.From.Height(x, z), range = 2 * Body.StepHeight + 2 * MinPortal;
            int count = 0;
            for (int i = 0; i < 4; i++)
            {
                float px = x + (i % 2 == 0 ? -MinPortal : MinPortal), pz = z + (i < 2 ? -MinPortal : MinPortal);
                bool found = false;
                foreach (var key in Range(new(px, pz, px, pz)).Keys())
                    if (_tiles.TryGetValue(key, out var tile))
                        foreach (var c in tile.Cells) found |= c.Contains(px, pz) && MathF.Abs(c.Height(px, pz) - y) <= range;
                if (found) count++;
            }
            return count;
        }

        // A drop beside a ramp closes the circle in only one direction, which still leaves a corner.
        static (int Open, bool Closed) Walk(Link link, bool high)
        {
            float t = high ? link.Hi : link.Lo;
            int inward = high ? -1 : 1;
            var (x, z) = link.AlongZ ? (link.At, t) : (t, link.At);
            var (sx, sz) = link.AlongZ ? (-link.Side, inward) : (inward, -link.Side);
            int open = 1, closed = 0;
            for (int direction = 0; direction < 2; direction++)
            {
                var cell = link.From;
                var (qx, qz) = (sx, sz);
                bool flipX = direction == 0;
                for (int turn = 1; turn <= 4; turn++, flipX = !flipX)
                {
                    if (Across(cell, x, z, qx, qz, flipX) is not { } next) break;
                    cell = next;
                    if (turn < 4) open++;
                    else if (cell == link.From) closed++;
                    if (flipX) qx = -qx; else qz = -qz;
                }
            }
            return (open, closed == 2);
        }

        static Cell? Across(Cell cell, float x, float z, int qx, int qz, bool flipX)
        {
            if (flipX ? (qx > 0 ? x > cell.X0 : x < cell.X1) : (qz > 0 ? z > cell.Z0 : z < cell.Z1)) return cell;
            float at = flipX ? x : z, t = flipX ? z : x;
            int side = flipX ? -qx : -qz, along = flipX ? qz : qx;
            foreach (var link in cell.Links)
                if (link.AlongZ == flipX && link.At == at && link.Side == side &&
                    (along > 0 ? link.Lo <= t && t < link.Hi : link.Lo < t && t <= link.Hi)) return link.To;
            return null;
        }
    }

    // ---- Local queries.

    /// <summary>The cell under a point: the closest floor in height that the feet could belong to.</summary>
    private Cell? CellAt(Vector3 p)
    {
        Cell? best = null;
        float gap = float.PositiveInfinity;
        // A point on a tile border belongs to both sides.
        foreach (var key in Range(new Rect(p.X, p.Z, p.X, p.Z).Pad(Graze)).Keys())
            if (_tiles.TryGetValue(key, out var tile))
                foreach (var cell in tile.Cells)
                {
                    if (!cell.Contains(p.X, p.Z)) continue;
                    float rise = cell.Height(p.X, p.Z) - p.Y, d = MathF.Abs(rise);
                    if (d == 0) return cell;
                    if (d < gap && rise <= Body.StepHeight + Tolerance && -rise <= 2 * Body.HalfSize.Y) (best, gap) = (cell, d);
                }
        return best;
    }

    private Cell? Stand(Vector3 p, float maxDistance, out Vector3 at)
    {
        var cell = CellAt(p);
        at = cell is null ? p : Clamp(cell, p);
        if (cell is not null && MathF.Abs(at.Y - p.Y) <= RiseDistance) return cell;
        if (NearestCell(p, MathF.Min(EdgeDistance, maxDistance), out var edge) is { } beside) (cell, at) = (beside, edge);
        return cell ?? NearestCell(p, maxDistance, out at);
    }

    private Cell? NearestCell(Vector3 p, float maxDistance, out Vector3 nearest)
    {
        Cell? best = null;
        nearest = p;
        float limit = maxDistance * maxDistance;
        foreach (var key in Range(new(p.X - maxDistance, p.Z - maxDistance, p.X + maxDistance, p.Z + maxDistance)).Keys())
            if (_tiles.TryGetValue(key, out var tile))
                foreach (var cell in tile.Cells)
                {
                    var at = Clamp(cell, p);
                    float d = Squared(at - p);
                    if (d < limit || best is null && d == limit) (best, limit, nearest) = (cell, d, at);
                }
        return best;
    }

    // Follow the line through every portal it touches.
    private bool Sees(Cell start, Vector3 from, Vector3 to, Cell end)
    {
        Begin(start);
        for (int i = 0; i < _flood.Count; i++)
        {
            if (_flood[i] == end) return true;
            foreach (var link in _flood[i].Links)
                if (link.To.Mark != _mark && Crosses(link)) Visit(link.To);
        }
        return false;

        bool Crosses(Link link)
        {
            // A line that ends on the edge of a step or ramp does not climb it.
            if (link.Climbs && ((link.AlongZ ? to.X : to.Z) - link.At) * link.Side < Landing / 4) return false;
            var r = link.AlongZ ? new Rect(link.At, link.Lo, link.At, link.Hi) : new Rect(link.Lo, link.At, link.Hi, link.At);
            r = r.Pad(Graze);
            float t0 = 0, t1 = 1;
            return Slab(from.X, to.X - from.X, r.X0, r.X1, ref t0, ref t1) && Slab(from.Z, to.Z - from.Z, r.Z0, r.Z1, ref t0, ref t1);
        }

        static bool Slab(float p, float d, float min, float max, ref float t0, ref float t1)
        {
            if (d == 0) return p >= min && p <= max;
            float a = (min - p) / d, b = (max - p) / d;
            if (a > b) (a, b) = (b, a);
            t0 = MathF.Max(t0, a);
            t1 = MathF.Min(t1, b);
            return t0 <= t1;
        }
    }

    // Take the point closest to the target among the cells connected within the reach of this step.
    private Vector3 SlideFrom(Cell start, Vector3 from, Vector2 displacement)
    {
        float tx = from.X + displacement.X, tz = from.Z + displacement.Y;
        if (start.Contains(tx, tz)) return new(tx, start.Height(tx, tz), tz);
        float mx = from.X + displacement.X * .5f, mz = from.Z + displacement.Y * .5f;
        float reach = MathF.Sqrt(displacement.X * displacement.X + displacement.Y * displacement.Y) * .5f + Graze;
        var best = new Vector3(from.X, start.Height(from.X, from.Z), from.Z);
        float closest = float.PositiveInfinity;
        Begin(start);
        for (int i = 0; i < _flood.Count; i++)
        {
            var cell = _flood[i];
            float x = Math.Clamp(tx, cell.X0, cell.X1), z = Math.Clamp(tz, cell.Z0, cell.Z1);
            float d = (x - tx) * (x - tx) + (z - tz) * (z - tz);
            if (d < closest) (closest, best) = (d, new(x, cell.Height(x, z), z));
            if (d == 0) break;
            foreach (var link in cell.Links)
            {
                float n = (link.AlongZ ? mx : mz) - link.At, t = link.AlongZ ? mz : mx;
                t -= Math.Clamp(t, link.Lo, link.Hi);
                if (n * n + t * t <= reach * reach) Visit(link.To);
            }
        }
        return best;
    }

    private void Begin(Cell cell)
    {
        _mark++;
        _flood.Clear();
        Visit(cell);
    }

    private void Visit(Cell cell)
    {
        if (cell.Mark == _mark) return;
        cell.Mark = _mark;
        _flood.Add(cell);
    }

    private static Vector3 Clamp(Cell cell, Vector3 p)
    {
        float x = Math.Clamp(p.X, cell.X0, cell.X1), z = Math.Clamp(p.Z, cell.Z0, cell.Z1);
        return new(x, cell.Height(x, z), z);
    }

    // Written out so that every runtime adds in the same order.
    private static float Squared(Vector3 v) => v.X * v.X + v.Y * v.Y + v.Z * v.Z;
    private static double Distance(double x0, double z0, double x1, double z1) =>
        Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
}
