using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>
/// One member of a <see cref="NavCrowd"/>. Velocity is the motion of the last tick in units per second.
/// Arrived means it stands at its goal. A goal that cannot be reached leaves Path.Complete false.
/// </summary>
public readonly record struct NavAgent(Vector3 Position, Vector3 Velocity, Vector3? Goal, NavPath? Path, bool Arrived)
{
    /// <summary>The velocity it would have walked with alone, in units per second.</summary>
    public Vector3 Wanted { get; init; }

    /// <summary>The jump, climb or drop that it is on.</summary>
    public NavCrossing? Crossing { get; init; }
}

/// <summary>
/// Moves agents along shortest paths on a mesh while they avoid each other. Agents plan again when the mesh
/// changes and leave it only on its links, so they cannot cross geometry. Each agent assumes that the other takes half of
/// the evasion (ORCA, van den Berg et al. 2011). Agents are processed in the order they were added.
/// </summary>
public sealed partial class NavCrowd(NavMesh mesh)
{
    private const int MaxNeighbors = 10;
    private const float Skin = .001f;

    private struct Member
    {
        public bool Used, Arrived, Outside;
        public bool Stale; // The path needs a new plan, because it is blocked or a change of the mesh can affect it.
        public Vector3 Position, Velocity, Foot;
        public Vector3? Goal;
        public NavPath? Path;
        public int Next;
        public float Speed, Radius;
        public Vector2 Wanted, Chosen;
        public bool Fenced;
        public Vector2 FencePoint, FenceNormal;
        public NavLinkKind Links;
        public NavLeap? Leap; // The link that it is on, with the time since it left the ground.
        public float Seconds, FallSpeed;
        public Vector3 Offset;
        public int LeapVersion, Ticks;
        public bool Driven, Falling;
        public float Run; // The distance to the start of a link that it is about to take, else infinity.
    }

    /// <summary>The half plane of velocities to the left of a line.</summary>
    private readonly record struct HalfPlane(Vector2 Point, Vector2 Direction);

    private readonly List<Member> _members = [];
    private readonly (float Distance, int Index)[] _near = new (float, int)[MaxNeighbors]; // The closest first.
    private int _nearCount;
    // Store positions in grid order so a neighbor search reads a run instead of looking up each member.
    private int[] _starts = [];
    private (int Index, Vector3 Position)[] _cells = [];
    private int _columns, _rows;
    private float _cellSize, _left, _back;
    private readonly List<HalfPlane> _planes = [];
    private readonly List<NavMesh.Rect> _changes = []; // Changes of the mesh that the paths have not been checked against.
    private int _planner, _steps, _firm; // The first planes hold even in a crush.
    private int _version = mesh?.Version ?? 0; // The mesh that the paths have been checked against.

    public NavMesh Mesh { get; } = mesh ?? throw new ArgumentNullException(nameof(mesh));

    /// <summary>How far ahead agents look for collisions, in seconds. Larger values start evading earlier.</summary>
    public float Horizon { get; set; } = 1.5f;

    /// <summary>The distance to the goal at which an agent counts as arrived.</summary>
    public float ArriveDistance { get; set; } = .1f;

    /// <summary>The most paths to plan in one tick. The rest wait their turn and keep following their old path.</summary>
    public int PlansPerTick { get; set; } = 8;

    /// <summary>
    /// Ticks between two looks along the path, for a corner to skip or a line that is no longer free. One is the most
    /// precise. With larger values the agents take turns, which makes a crowd of thousands cheaper.
    /// </summary>
    public int LookInterval { get; set; } = 1;

    /// <summary>
    /// Add an agent and return its id. Two agents keep their radii apart. The default radius is the larger
    /// horizontal half size of the mesh's body.
    /// </summary>
    public int Add(Vector3 position, float speed, float? radius = null)
    {
        float r = radius ?? MathF.Max(Mesh.Body.HalfSize.X, Mesh.Body.HalfSize.Z);
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!(speed >= 0) || !float.IsFinite(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (!(r > 0) || !float.IsFinite(r)) throw new ArgumentOutOfRangeException(nameof(radius));
        _members.Add(new() { Used = true, Position = position, Speed = speed, Radius = r, Links = NavLinkKind.All });
        return _members.Count - 1;
    }

    /// <summary>One more than the highest id. Use <see cref="Contains"/> to skip removed agents.</summary>
    public int Capacity => _members.Count;

    public bool Contains(int id) => id >= 0 && id < _members.Count && _members[id].Used;

    public void Remove(int id) => At(id) = default;

    public NavAgent this[int id]
    {
        get
        {
            ref var m = ref At(id);
            return new(m.Position, m.Velocity, m.Goal, m.Path, m.Arrived)
            {
                Wanted = new(m.Wanted.X, 0, m.Wanted.Y),
                Crossing = m.Leap is { } leap ? new(leap.Link with { Cost = leap.Cost }, m.Seconds, leap.Duration) : null
            };
        }
    }

    /// <summary>Walk to a point. Setting the same goal again changes nothing, so an AI action can call this every tick.</summary>
    public void SetGoal(int id, Vector3 goal)
    {
        if (!Physics3D.Finite(goal)) throw new ArgumentOutOfRangeException(nameof(goal));
        ref var m = ref At(id);
        if (m.Goal == goal) return;
        m.Goal = goal;
        m.Path = null;
        m.Arrived = false;
    }

    /// <summary>Stand still, but keep making room for others.</summary>
    public void ClearGoal(int id)
    {
        ref var m = ref At(id);
        (m.Goal, m.Path, m.Arrived) = (null, null, false);
    }

    public void SetSpeed(int id, float speed)
    {
        if (!(speed >= 0) || !float.IsFinite(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
        At(id).Speed = speed;
    }

    /// <summary>The speed and radius that an agent was given.</summary>
    public float Speed(int id) => At(id).Speed;
    public float Radius(int id) => At(id).Radius;

    /// <summary>
    /// Keep an agent behind a line until <see cref="ClearFence"/>, for example at a kerb. It still walks up to the line and makes
    /// room for others, and nobody pushes it over. The line goes through the point, and Beyond points to the closed side.
    /// </summary>
    public void SetFence(int id, Vector3 point, Vector3 beyond)
    {
        if (!Physics3D.Finite(point)) throw new ArgumentOutOfRangeException(nameof(point));
        float length = Flat(beyond);
        if (!(length > 0) || !float.IsFinite(length)) throw new ArgumentOutOfRangeException(nameof(beyond));
        ref var m = ref At(id);
        (m.Fenced, m.FencePoint, m.FenceNormal) = (true, new(point.X, point.Z), new(beyond.X / length, beyond.Z / length));
    }

    public void ClearFence(int id) => At(id).Fenced = false;

    /// <summary>
    /// Set an agent's position. A game that moves a <see cref="CharacterMotor"/> with the agent's velocity calls
    /// this with the motor's feet after every tick. On a mesh with links, use <see cref="Follow"/> instead. Placing an agent
    /// that is on a link takes it off the link.
    /// </summary>
    public void Place(int id, Vector3 position)
    {
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        ref var m = ref At(id);
        m.Position = position;
        if (m.Leap is null && !m.Falling) return;
        (m.Leap, m.Falling, m.Path) = (null, false, null);
    }

    /// <summary>Advance every agent by one tick.</summary>
    public void Step(float seconds = Physics3D.TickSeconds)
    {
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        var members = CollectionsMarshal.AsSpan(_members);
        Plan(members);
        _steps = _steps == int.MaxValue ? 0 : _steps + 1;
        float widest = 0, fastest = 0;
        for (int i = 0; i < members.Length; i++)
        {
            ref var m = ref members[i];
            if (!m.Used) continue;
            if (OffMesh(ref m))
            {
                (m.Outside, m.Wanted, m.Run) = (false, default, float.PositiveInfinity);
                widest = MathF.Max(widest, m.Radius);
                fastest = MathF.Max(fastest, m.Speed);
                continue;
            }
            // An obstacle placed on an agent leaves it farther off the mesh than rounding does.
            m.Outside = !Mesh.Nearest(m.Position, NavMesh.StartDistance, out m.Foot) || Flat(m.Foot - m.Position) > NavMesh.EdgeDistance;
            if (!m.Outside) m.Position = m.Foot;
            m.Wanted = Steer(ref m, i, seconds);
            m.Run = float.PositiveInfinity;
            if (m.Path?.LeapAt(m.Next) is { } leap)
            {
                float left = Flat(leap.Link.From - m.Position);
                if (!m.Outside && left <= m.Radius) m.Run = left;
                if (Ready(m, leap)) Depart(members, i, leap);
            }
            widest = MathF.Max(widest, m.Radius);
            fastest = MathF.Max(fastest, m.Speed);
        }
        Arrange(members, widest, fastest);
        for (int i = 0; i < members.Length; i++)
        {
            ref var m = ref members[i];
            if (m.Used && !OffMesh(ref m)) m.Chosen = Avoid(members, i, m.Radius + widest + (m.Speed + fastest) * Horizon, seconds);
        }
        for (int i = 0; i < members.Length; i++)
        {
            ref var m = ref members[i];
            if (!m.Used) continue;
            if (OffMesh(ref m))
            {
                Cross(ref m, seconds);
                continue;
            }
            var before = m.Position;
            if (m.Outside)
            {
                // Walk out at its own speed.
                float distance = Flat(m.Foot - before), reach = m.Speed * seconds;
                m.Position = distance <= reach ? m.Foot : before + (m.Foot - before) * (reach / distance);
            }
            else m.Position = Mesh.Slide(before, m.Chosen * seconds);
            m.Velocity = (m.Position - before) / seconds;
            m.Arrived = m.Goal is not null && m.Path is { Complete: true } path &&
                Flat(path.Points[^1] - m.Position) <= ArriveDistance;
        }
    }

    private ref Member At(int id)
    {
        if (id < 0 || id >= _members.Count || !_members[id].Used) throw new ArgumentOutOfRangeException(nameof(id));
        return ref CollectionsMarshal.AsSpan(_members)[id];
    }

    // Keep the paths that the latest changes of the mesh cannot affect.
    private void Check(Span<Member> members)
    {
        int version = Mesh.Version;
        if (version == _version && _changes.Count == 0) return;
        bool known = Mesh.ChangesSince(_version, _changes);
        for (int i = 0; i < members.Length; i++)
        {
            ref var m = ref members[i];
            if (m.Path is { } path && !m.Stale)
                m.Stale = !known || m.Outside || OffMesh(ref m) || !NavMesh.StillShortest(path, m.Next, m.Position, _changes);
        }
        _changes.Clear();
        _version = version;
    }

    // Plan for agents without a path or with a stale one, taking turns when there are many.
    private void Plan(Span<Member> members)
    {
        Check(members);
        int left = Math.Max(1, PlansPerTick);
        for (int n = 0; n < members.Length && left > 0; n++)
        {
            int i = (_planner + n) % members.Length;
            ref var m = ref members[i];
            if (!m.Used || OffMesh(ref m) || m.Goal is not { } goal || (m.Path is not null && !m.Stale)) continue;
            m.Path = Mesh.FindPath(m.Position, goal, m.Links);
            (m.Next, m.Stale) = (1, false);
            if (--left == 0) _planner = i + 1;
        }
    }

    private Vector2 Steer(ref Member m, int index, float seconds)
    {
        if (m.Path is not { } path || path.Points.Count < 2) return default;
        // Go to the farthest corner in sight. Evasion can push an agent off its line or past a corner.
        bool looks = LookInterval <= 1 || (_steps + index) % LookInterval == 0;
        while (looks && m.Next + 1 < path.Points.Count && path.LeapAt(m.Next) is null && Mesh.Walkable(m.Position, path.Points[m.Next + 1])) m.Next++;
        var target = path.Points[m.Next];
        float dx = target.X - m.Position.X, dz = target.Z - m.Position.Z;
        float distance = MathF.Sqrt(dx * dx + dz * dz);
        if (m.Next + 1 < path.Points.Count && path.LeapAt(m.Next) is null && Passes(m, distance))
        {
            m.Next++;
            target = path.Points[m.Next];
            (dx, dz) = (target.X - m.Position.X, target.Z - m.Position.Z);
            distance = MathF.Sqrt(dx * dx + dz * dz);
        }
        if (distance <= Skin) return default;
        if (looks && !Sees(m, path, target)) m.Stale = true;
        float speed = MathF.Min(m.Speed, distance / seconds) / distance;
        // Two agents walking straight at each other need a reason to pick a side.
        float lean = distance > 1 ? .01f + .001f * (index % 7) : 0;
        return new((dx - dz * lean) * speed, (dz + dx * lean) * speed);
    }

    // Sort everyone into the cells of a grid.
    private void Arrange(ReadOnlySpan<Member> members, float widest, float fastest)
    {
        float left = float.PositiveInfinity, right = float.NegativeInfinity, back = left, front = right;
        int count = 0;
        foreach (ref readonly var m in members)
        {
            if (!m.Used) continue;
            count++;
            (left, right) = (MathF.Min(left, m.Position.X), MathF.Max(right, m.Position.X));
            (back, front) = (MathF.Min(back, m.Position.Z), MathF.Max(front, m.Position.Z));
        }
        if (count == 0) return;
        // A cell is a fraction of the range, so that a dense crowd looks at few people. A wide world gets larger cells.
        float size = MathF.Max(MathF.Max(widest, .05f) * 2, (widest + fastest * Horizon) / 4);
        while ((right - left) / size * ((front - back) / size) > 4 * count + 1024 || MathF.Max(right - left, front - back) / size > 1 << 20) size *= 2;
        (_cellSize, _left, _back) = (size, left, back);
        (_columns, _rows) = ((int)((right - left) / size) + 1, (int)((front - back) / size) + 1);
        int cells = _columns * _rows;
        if (_starts.Length < cells + 1) _starts = new int[cells + 1];
        if (_cells.Length < count) _cells = new (int, Vector3)[Math.Max(count, members.Length)];
        Array.Clear(_starts, 0, cells + 1);
        foreach (ref readonly var m in members) if (m.Used) _starts[Cell(m)]++;
        for (int i = 1; i <= cells; i++) _starts[i] += _starts[i - 1];
        for (int i = members.Length - 1; i >= 0; i--)
            if (members[i].Used) _cells[--_starts[Cell(members[i])]] = (i, members[i].Position);
    }

    private int Column(float x) => Math.Clamp((int)((x - _left) / _cellSize), 0, _columns - 1);
    private int Row(float z) => Math.Clamp((int)((z - _back) / _cellSize), 0, _rows - 1);
    private int Cell(in Member m) => Row(m.Position.Z) * _columns + Column(m.Position.X);

    // The closest neighbors within the range. Rings of cells around the agent, until nobody closer can follow.
    private void Look(Vector3 at, int self, float range)
    {
        _nearCount = 0;
        float limit = range * range, height = 2 * Mesh.Body.HalfSize.Y;
        int column = Column(at.X), row = Row(at.Z), last = (int)MathF.Min(range / _cellSize + 1, Math.Max(_columns, _rows));
        for (int ring = 0; ring <= last; ring++)
        {
            float reach = (ring - 1) * _cellSize * .999f; // Everyone in this ring is farther away than this.
            if (_nearCount == MaxNeighbors && reach > 0 && limit < reach * reach) return;
            int left = column - ring, right = column + ring;
            for (int r = Math.Max(0, row - ring); r <= Math.Min(_rows - 1, row + ring); r++)
            {
                int first = r * _columns;
                // The top and bottom of the ring are contiguous runs. Other rows add only the two ends.
                if (Math.Abs(r - row) == ring) Visit(first + Math.Max(0, left), first + Math.Min(_columns - 1, right));
                else
                {
                    if (left >= 0) Visit(first + left, first + left);
                    if (right < _columns) Visit(first + right, first + right);
                }
            }
        }

        void Visit(int first, int last)
        {
            for (int k = _starts[first]; k < _starts[last + 1]; k++)
            {
                var (index, position) = _cells[k];
                float dx = position.X - at.X, dz = position.Z - at.Z, distance = dx * dx + dz * dz;
                if (distance > limit || index == self || MathF.Abs(position.Y - at.Y) >= height) continue;
                Meet(index, distance);
                if (_nearCount == MaxNeighbors) limit = _near[^1].Distance;
            }
        }
    }

    private void Meet(int index, float distance)
    {
        if (_nearCount == MaxNeighbors && !Closer(distance, index, _near[^1])) return;
        int at = _nearCount < MaxNeighbors ? _nearCount++ : MaxNeighbors - 1;
        for (; at > 0 && Closer(distance, index, _near[at - 1]); at--) _near[at] = _near[at - 1];
        _near[at] = (distance, index);

        // Equal distances are decided by agent id, independent of the order of the grid cells.
        static bool Closer(float distance, int index, (float Distance, int Index) other) =>
            distance < other.Distance || distance == other.Distance && index < other.Index;
    }

    private Vector2 Avoid(ReadOnlySpan<Member> members, int self, float range, float seconds)
    {
        ref readonly var m = ref members[self];
        Look(m.Position, self, range);
        if (_nearCount == 0 && !m.Fenced) return m.Wanted;
        _planes.Clear();
        if (m.Fenced)
        {
            // Someone past the line walks back at half speed.
            float left = (m.FencePoint.X - m.Position.X) * m.FenceNormal.X + (m.FencePoint.Y - m.Position.Z) * m.FenceNormal.Y;
            float allowed = MathF.Max(left / seconds, -.5f * m.Speed);
            _planes.Add(new(m.FenceNormal * allowed, new(-m.FenceNormal.Y, m.FenceNormal.X)));
        }
        _firm = _planes.Count;
        for (int i = 0; i < _nearCount; i++)
        {
            int index = _near[i].Index;
            ref readonly var other = ref members[index];
            // An agent slows down to step onto the start of a link, and evasion would push it off that point again. So
            // the others make room for the one that is closest to its link.
            if (Goes(m, self, other, index) && other is { Leap: null, Falling: false }) continue;
            _planes.Add(Reciprocal(m, other, self < index, Goes(other, index, m, self) ? 1 : .5f, seconds));
        }

        if (Closest(m.Wanted, m.Speed, 0, out var velocity)) return velocity;
        // Too crowded to avoid everyone. Find the smallest violation that every neighbor shares.
        float low = 0, high = m.Speed;
        while (!Closest(m.Wanted, m.Speed, high, out velocity) && high < 1e6f) (low, high) = (high, high * 2 + 1);
        for (int i = 0; i < 12; i++)
        {
            float middle = (low + high) * .5f;
            if (Closest(m.Wanted, m.Speed, middle, out var tighter)) (high, velocity) = (middle, tighter);
            else low = middle;
        }
        return velocity;

        static bool Goes(in Member a, int i, in Member b, int j) => a.Run < b.Run || a.Run == b.Run && i < j && float.IsFinite(a.Run);
    }

    // The velocities that avoid one neighbor for the whole horizon, if it takes the rest of the change.
    private HalfPlane Reciprocal(in Member m, in Member other, bool first, float share, float seconds)
    {
        var offset = new Vector2(other.Position.X - m.Position.X, other.Position.Z - m.Position.Z);
        var relative = new Vector2(m.Velocity.X - other.Velocity.X, m.Velocity.Z - other.Velocity.Z);
        float radius = m.Radius + other.Radius, squared = Dot(offset, offset);
        Vector2 direction, change;
        bool touching = squared <= radius * radius;
        // The forbidden velocities form a cone cut off by a circle at offset / time.
        float time = touching ? seconds : MathF.Max(Horizon, seconds);
        var w = relative - offset / time;
        float along = Dot(w, offset), length = MathF.Sqrt(Dot(w, w));
        if (touching || (along < 0 && along * along > radius * radius * length * length))
        {
            var unit = length > 1e-6f ? w / length : new Vector2(first ? 1 : -1, 0);
            direction = new(unit.Y, -unit.X);
            change = unit * (radius / time - length);
        }
        else
        {
            float leg = MathF.Sqrt(squared - radius * radius);
            direction = Cross(offset, w) > 0
                ? new Vector2(offset.X * leg - offset.Y * radius, offset.X * radius + offset.Y * leg) / squared
                : new Vector2(-offset.X * leg - offset.Y * radius, offset.X * radius - offset.Y * leg) / squared;
            change = direction * Dot(relative, direction) - relative;
        }
        return new(new Vector2(m.Velocity.X, m.Velocity.Z) + change * share, direction);
    }

    // The velocity closest to the wanted one within the speed limit and every half plane, moved out by a slack.
    private bool Closest(Vector2 wanted, float speed, float slack, out Vector2 result)
    {
        float length = MathF.Sqrt(Dot(wanted, wanted));
        result = length > speed ? wanted * (speed / length) : wanted;
        for (int i = 0; i < _planes.Count; i++)
        {
            var (point, direction) = Shift(_planes[i], i < _firm ? 0 : slack);
            if (Cross(direction, result - point) >= -1e-5f) continue;
            // The best point now lies on this line, between the speed limit and the earlier planes.
            float middle = -Dot(point, direction), offset = Cross(direction, point);
            float half = speed * speed - offset * offset;
            if (half < 0) return false;
            half = MathF.Sqrt(half);
            float low = middle - half, high = middle + half;
            for (int j = 0; j < i; j++)
            {
                var (otherPoint, otherDirection) = Shift(_planes[j], j < _firm ? 0 : slack);
                float slope = Cross(otherDirection, direction), start = Cross(otherDirection, point - otherPoint);
                if (MathF.Abs(slope) < 1e-6f)
                {
                    if (start < -1e-5f) return false;
                    continue;
                }
                if (slope > 0) low = MathF.Max(low, -start / slope);
                else high = MathF.Min(high, -start / slope);
                if (low > high) return false;
            }
            result = point + direction * Math.Clamp(Dot(wanted - point, direction), low, high);
        }
        return true;

        static HalfPlane Shift(HalfPlane plane, float slack) =>
            plane with { Point = plane.Point + new Vector2(plane.Direction.Y, -plane.Direction.X) * slack };
    }

    // Written out so that every runtime adds in the same order.
    private static float Dot(Vector2 a, Vector2 b) => a.X * b.X + a.Y * b.Y;
    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    private static float Flat(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Z * v.Z);
}
