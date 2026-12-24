using System.Numerics;

namespace Mantis.Core;

public sealed partial class NavMesh
{
    private const float LinkLevel = .05f; // How far a link may start above or below the floor.
    private readonly SortedDictionary<int, NavLeap> _placed = [];
    private readonly bool _finds;
    private int _nextLink;

    /// <summary>The limits for links. The mesh looks for links by itself only if the constructor got them.</summary>
    public NavMoves Moves { get; }

    private bool Linked => _finds || _placed.Count > 0;

    /// <summary>
    /// Add a link by hand, such as a jump through a window that the mesh does not find. Returns its id. The link is open
    /// while a <see cref="CharacterMotor"/> can take it, so it closes when its ledge breaks and opens again when the ledge returns.
    /// </summary>
    public int AddLink(NavLink link)
    {
        if (_world is not null) throw new InvalidOperationException("A mesh over a world has no links.");
        Check(link.From);
        Check(link.To);
        if (link.Kind is not (NavLinkKind.Jump or NavLinkKind.Climb or NavLinkKind.Drop)) throw new ArgumentException("A link has one kind.", nameof(link));
        if (!(link.Cost >= 0) || !float.IsFinite(link.Cost)) throw new ArgumentException("Expected a finite cost.", nameof(link));
        if (Flat(link.To - link.From) > MaxLink) throw new ArgumentException($"A link spans at most {MaxLink} units.", nameof(link));
        Refresh();
        _placed.Add(_nextLink, new(link));
        ForgetLinks(link.From);
        return _nextLink++;
    }

    /// <summary>The longest link over the XZ plane.</summary>
    public const float MaxLink = 32;

    public void RemoveLink(int id)
    {
        Refresh();
        if (!_placed.TryGetValue(id, out var leap)) throw new ArgumentOutOfRangeException(nameof(id));
        _placed.Remove(id);
        ForgetLinks(leap.Link.From);
    }

    /// <summary>Whether a character can take a link that was added by hand, in the level as it is now.</summary>
    public bool IsOpen(int id)
    {
        Refresh();
        if (!_placed.TryGetValue(id, out var leap)) throw new ArgumentOutOfRangeException(nameof(id));
        return Opens(leap);
    }

    /// <summary>Every open link, ordered by tile. This tests all of them, so use it to draw or check a level and not every tick.</summary>
    public IReadOnlyList<NavLink> Links
    {
        get
        {
            Refresh();
            if (!Linked) return [];
            return [.. _tiles.OrderBy(t => t.Key.Z).ThenBy(t => t.Key.X).SelectMany(t => t.Value.Cells)
                .SelectMany(LeapsFrom).Where(Opens).Select(l => l.Link with { Cost = l.Cost }).Distinct()];
        }
    }

    private void ForgetLinks(Vector3 at)
    {
        foreach (var key in Range(new Rect(at.X, at.Z, at.X, at.Z).Pad(Graze)).Keys())
            if (_tiles.TryGetValue(key, out var tile))
                foreach (var cell in tile.Cells) cell.Leaps = null;
        _version++;
        Remember(new Rect(at.X, at.Z, at.X, at.Z));
    }

    // How many tiles a found link reaches from its start. Characters on it look one unit farther.
    private int LinkReach => (int)MathF.Ceiling((MathF.Max(Moves.JumpDistance, 1) + 2 * MathF.Max(Body.HalfSize.X, Body.HalfSize.Z) + 1) / TileSize);

    // Any solid can carry a link or stand in its way, also one that leaves the walkable surfaces as they are.
    private void ForgetLinksAround(IEnumerable<(int X, int Z)> changed)
    {
        // An agent can still be on the old link, so put a new one in its place.
        foreach (int id in _placed.Keys.ToArray()) _placed[id] = new(_placed[id].Link);
        // Links start in the tiles around a change.
        int reach = LinkReach;
        var near = new HashSet<(int X, int Z)>();
        foreach (var (x, z) in changed)
            for (int dz = -reach; dz <= reach; dz++)
                for (int dx = -reach; dx <= reach; dx++) near.Add((x + dx, z + dz));
        // A link that was added by hand can start farther away than that.
        foreach (var leap in _placed.Values)
            foreach (var key in Range(new Rect(leap.Link.From.X, leap.Link.From.Z, leap.Link.From.X, leap.Link.From.Z).Pad(Graze)).Keys()) near.Add(key);
        foreach (var key in near)
            if (_tiles.TryGetValue(key, out var tile))
                foreach (var cell in tile.Cells) cell.Leaps = null;
    }

    private NavLeap[] LeapsFrom(Cell cell)
    {
        if (cell.Leaps is { } known) return known;
        var found = new List<NavLeap>();
        foreach (var leap in _placed.Values)
            if (cell.Contains(leap.Link.From.X, leap.Link.From.Z) &&
                MathF.Abs(cell.Height(leap.Link.From.X, leap.Link.From.Z) - leap.Link.From.Y) <= LinkLevel) found.Add(leap);
        if (_finds)
        {
            float pad = MathF.Max(Moves.JumpDistance, Graze);
            foreach (var key in Range(new Rect(cell.X0, cell.Z0, cell.X1, cell.Z1).Pad(pad)).Keys())
                if (_tiles.TryGetValue(key, out var tile))
                    foreach (var other in tile.Cells)
                        if (other != cell)
                            for (int i = 0; i < 4; i++) Find(cell, other, i < 2, i % 2 == 0 ? 1 : -1, found);
        }
        return cell.Leaps = [.. found];
    }

    // Look for links from one side of a cell to another cell. The mesh of a ledge reaches past it by half a body, so
    // the mesh of a floor below ends exactly under it, where a climb touches the wall.
    private void Find(Cell a, Cell b, bool alongZ, int side, List<NavLeap> found)
    {
        float lo = alongZ ? MathF.Max(a.Z0, b.Z0) : MathF.Max(a.X0, b.X0);
        float hi = alongZ ? MathF.Min(a.Z1, b.Z1) : MathF.Min(a.X1, b.X1);
        if (hi - lo < MinPortal) return;
        float half = alongZ ? Body.HalfSize.X : Body.HalfSize.Z, across = alongZ ? Body.HalfSize.Z : Body.HalfSize.X;
        // Distances along the direction of travel.
        var (a0, a1) = Along(a);
        var (b0, b1) = Along(b);
        float gap = b0 - a1;
        if (gap > Moves.JumpDistance - 2 * half || b1 <= a1 + MinPortal) return;
        bool beside = MathF.Abs(gap) <= Graze;
        // A corner of the wall leaves no room for the hands or feet, so stay clear of it.
        if (hi - lo > 2 * across) (lo, hi) = (lo + across, hi - across);
        else lo = hi = (lo + hi) / 2;
        float first = MathF.Ceiling(lo / Moves.Spacing);
        int count = (int)MathF.Max(0, MathF.Floor(hi / Moves.Spacing) - first + 1);
        for (int i = 0; i < Math.Max(count, 1); i++)
        {
            float t = count == 0 ? (lo + hi) / 2 : Math.Clamp((first + i) * Moves.Spacing, lo, hi);
            float rise = Y(b, MathF.Max(a1, b0), t) - Y(a, a1, t);
            if (beside && rise > Body.StepHeight + Tolerance)
            {
                if (rise <= Moves.ClimbHeight)
                    Add(NavLinkKind.Climb, a1 - MathF.Min(.02f, (a1 - a0) / 2), b0 + MathF.Min(2 * half + StepMargin, (b1 - b0) * .9f), t);
            }
            else if (gap <= Graze)
            {
                if (rise < -Body.StepHeight - Tolerance && rise >= -Moves.DropHeight && !Continues(t))
                    Add(NavLinkKind.Drop, a1 - MathF.Min(.1f, (a1 - a0) / 2), MathF.Min(a1 + .35f, (a1 + b1) / 2), t);
            }
            else if (rise >= -Moves.DropHeight && !Continues(t))
                Add(NavLinkKind.Jump, a1 - MathF.Min(half, (a1 - a0) / 2), b0 + MathF.Min(half + .15f, (b1 - b0) / 2), t);
        }

        (float, float) Along(Cell c)
        {
            var (n0, n1) = alongZ ? (c.X0, c.X1) : (c.Z0, c.Z1);
            return side > 0 ? (n0, n1) : (-n1, -n0);
        }

        Vector2 Point(float n, float t) => alongZ ? new(side * n, t) : new(t, side * n);

        float Y(Cell c, float n, float t)
        {
            var p = Point(n, t);
            return c.Height(p.X, p.Y);
        }

        // Whether the floor goes on past the side of the cell.
        bool Continues(float t)
        {
            float y = Y(a, a1, t);
            foreach (var link in a.Links)
                if (link.AlongZ == alongZ && link.Side == side && t >= link.Lo - StepMargin && t <= link.Hi + StepMargin && MathF.Abs(Y(link.To, a1, t) - y) <= Body.StepHeight + Tolerance)
                    return true;
            return false;
        }

        void Add(NavLinkKind kind, float n0, float n1, float t)
        {
            var (from, to) = (Point(n0, t), Point(n1, t));
            var link = new NavLink(kind, new(from.X, Y(a, n0, t), from.Y), new(to.X, Y(b, n1, t), to.Y));
            if (kind != NavLinkKind.Jump || NavLeap.TakeOff(link, Moves) is not null) found.Add(new(link));
        }
    }

    /// <summary>How a character moves on a link. A jump sets its own speed.</summary>
    internal ClimbSettings LinkSettings => Moves.Climb with { StepHeight = Body.StepHeight, Acceleration = MathF.Max(60, Moves.Climb.Acceleration) };

    private bool Opens(NavLeap leap)
    {
        if (leap.Tested) return leap.Open;
        leap.Tested = true;
        leap.Track = [];
        leap.Floor = null;
        var link = leap.Link;
        if (Level(link.From) is null || Level(link.To) is null) return false;
        var (solids, ramps) = Nearby(link);
        var settings = LinkSettings;
        if (link.Kind != NavLinkKind.Jump) return Try(settings);
        // Take the lowest jump that gets there. Something in the way can need the highest one.
        return NavLeap.TakeOff(link, Moves) is { } speed &&
            (Try(settings with { JumpSpeed = speed }) || speed < settings.JumpSpeed && Try(settings));

        bool Try(ClimbSettings with)
        {
            leap.Settings = with;
            var motor = new CharacterMotor(link.From, Body.HalfSize);
            motor.Move(default, solids, [], ramps, with, terrain: _terrain);
            if (!motor.Grounded || Flat(motor.Feet - link.From) > LinkLevel) return false;
            var track = new List<Vector3>();
            int still = 0, limit = Limit(leap);
            for (int tick = 0; tick < limit && still < 10; tick++)
            {
                var before = motor.Feet;
                motor.Move(leap.Control(motor, Moves, tick, Physics3D.TickSeconds), solids, [], ramps, with, terrain: _terrain);
                track.Add(motor.Feet);
                still = motor.Feet == before ? still + 1 : 0;
                var (arrived, failed) = leap.Check(motor, tick);
                if (failed) return false;
                if (!arrived) continue;
                if (CellAt(motor.Feet) is not { } floor) return false;
                leap.Track = [.. track];
                leap.Floor = floor;
                float cost = link.Cost > 0 ? link.Cost : leap.Duration * Moves.Pace + Moves.Effort;
                // The search relies on a link never being cheaper than the straight line.
                leap.Cost = MathF.Max(cost, Flat(leap.Land - link.From));
                return true;
            }
            return false;
        }
    }

    /// <summary>The most ticks that a character may spend on a link.</summary>
    internal int Limit(NavLeap leap)
    {
        var way = leap.Link.To - leap.Link.From;
        return (int)((2 + 2 * Flat(way) / Moves.Pace + 2 * MathF.Abs(way.Y) / MathF.Min(Moves.Climb.ClimbSpeed, Moves.Climb.MantleSpeed)) * 60);
    }

    /// <summary>Whether a link that an agent is on can still be taken. The mesh may have replaced it since.</summary>
    internal bool Holds(NavLeap leap)
    {
        Refresh();
        return Opens(new(leap.Link));
    }

    /// <summary>The highest floor below a point, for an agent that lost its hold.</summary>
    internal bool FloorBelow(Vector3 p, out float height)
    {
        Refresh();
        height = float.NegativeInfinity;
        foreach (var key in Range(new Rect(p.X, p.Z, p.X, p.Z).Pad(Graze)).Keys())
            if (_tiles.TryGetValue(key, out var tile))
                foreach (var cell in tile.Cells)
                    if (cell.Contains(p.X, p.Z) && cell.Height(p.X, p.Z) is var y && y <= p.Y + LinkLevel) height = MathF.Max(height, y);
        return height > float.NegativeInfinity;
    }

    private Cell? Level(Vector3 p)
    {
        var cell = CellAt(p);
        return cell is not null && MathF.Abs(cell.Height(p.X, p.Z) - p.Y) <= LinkLevel ? cell : null;
    }

    // The solids that a character on a link can touch, in an order that does not depend on how the level was built.
    private (PhysicsBox[] Solids, WalkRamp[] Ramps) Nearby(NavLink link)
    {
        var margin = new Vector3(1 + Body.HalfSize.X, 0, 1 + Body.HalfSize.Z);
        Vector3 min = Vector3.Min(link.From, link.To) - margin, max = Vector3.Max(link.From, link.To) + margin;
        var area = new Rect(min.X, min.Z, max.X, max.Z);
        var solids = new HashSet<PhysicsBox>();
        var ramps = new HashSet<WalkRamp>();
        foreach (var key in Range(area).Keys())
            if (_tiles.TryGetValue(key, out var tile))
            {
                solids.UnionWith(tile.Solids);
                ramps.UnionWith(tile.Ramps);
            }
        solids.UnionWith(_obstacles.Values);
        return ([.. solids.Where(s => !new Rect(s.Min.X, s.Min.Z, s.Max.X, s.Max.Z).Clip(area).Empty)
                .OrderBy(s => s.Min.X).ThenBy(s => s.Min.Z).ThenBy(s => s.Min.Y).ThenBy(s => s.Max.X).ThenBy(s => s.Max.Z).ThenBy(s => s.Max.Y)],
            [.. ramps.Where(r => !Footprint(r).Clip(area).Empty).OrderBy(r => r.Min.X).ThenBy(r => r.Min.Y).ThenBy(r => r.BaseHeight)
                .ThenBy(r => r.Max.X).ThenBy(r => r.Max.Y).ThenBy(r => r.Gradient.X).ThenBy(r => r.Gradient.Y)]);
    }

    private static float Flat(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Z * v.Z);
}
