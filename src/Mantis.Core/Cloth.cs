using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Mantis.Core;

/// <summary>What a cloth is made of and how carefully it is simulated.</summary>
public sealed record ClothSettings
{
    public static ClothSettings Default { get; } = new();

    /// <summary>Kilograms per square meter. A flag weighs about 0.12, a shirt 0.2, a wool coat 0.5 and a heavy tarp 0.7. Light cloth follows the wind more.</summary>
    public float Weight { get; init; } = .3f;
    /// <summary>How much it resists folding, from 0 for silk to 1 for leather.</summary>
    public float Stiffness { get; init; } = .1f;
    /// <summary>How much wind it catches. 1 is closely woven, and a camouflage net about 0.3.</summary>
    public float Drag { get; init; } = 1;
    /// <summary>Share of its speed that it loses in a second.</summary>
    public float Damping { get; init; } = .4f;
    /// <summary>
    /// How fast it stops swinging against what holds it, in shares per second. 0 swings freely, and about 4 hangs like
    /// thick wool. Unlike <see cref="Damping"/>, it does not hold the cloth back when its wearer runs.
    /// </summary>
    public float Settling { get; init; }
    /// <summary>
    /// How fast it stops rising against what holds it, in shares per second and on top of <see cref="Settling"/>. 0 flies
    /// up freely when its wearer drops or a leap ends, and about 20 keeps a heavy cloak down.
    /// </summary>
    public float Sinking { get; init; }
    /// <summary>Grip on colliders. 0 slides.</summary>
    public float Friction { get; init; } = .4f;
    /// <summary>The distance it keeps from colliders, in world units.</summary>
    public float Room { get; init; } = .02f;
    /// <summary>Downward acceleration in units per second squared.</summary>
    public float Gravity { get; init; } = 9.81f;
    /// <summary>Solver steps per tick, 1 to 16. More stretch less and cost more.</summary>
    public int Steps { get; init; } = 6;
    /// <summary>Ticks to change between the simulation and the targets when <see cref="Cloth.Simulate"/> changes.</summary>
    public int FadeTicks { get; init; } = 30;
    /// <summary>When the attached points move farther than this in one tick, the cloth is carried along instead of dragged.</summary>
    public float JumpDistance { get; init; } = 1;

    internal void Validate()
    {
        foreach (var (value, low, high, name) in new[] { (Weight, .001f, 1000f, nameof(Weight)), (Stiffness, 0, 1, nameof(Stiffness)), (Drag, 0, 10, nameof(Drag)),
            (Damping, 0, 1, nameof(Damping)), (Settling, 0, 60, nameof(Settling)), (Sinking, 0, 60, nameof(Sinking)), (Friction, 0, 10, nameof(Friction)), (Room, 0, 10, nameof(Room)), (Gravity, -1000, 1000, nameof(Gravity)),
            (Steps, 1, 16, nameof(Steps)), (FadeTicks, 1, 600, nameof(FadeTicks)), (JumpDistance, .001f, 1e6f, nameof(JumpDistance)) })
            if (!(value >= low && value <= high)) throw new ArgumentOutOfRangeException(name, $"Expected a value from {low} to {high}.");
    }
}

/// <summary>
/// One simulated piece of cloth, such as a flag, a coat or a net. It hangs from targets that the game gives each tick,
/// blows in a <see cref="WindField"/> and slides over <see cref="ClothCollider"/>s. It belongs to the simulation: call
/// <see cref="Step"/> once per tick and <see cref="Reset"/> in the game's reset. The same calls give the same cloth on
/// every platform, so a seek or a replay shows the same folds. Not calling <see cref="Step"/> pauses it.
/// See docs/cloth.md.
/// </summary>
public sealed class Cloth
{
    private const uint Magic = 0x31544c43; // "CLT1"
    private const float MaxSpeed = 100;

    private readonly ClothSettings _settings;
    private readonly float[] _slack;
    // One pass over all links from the attached points outward, then one back over those that are no folds.
    private readonly Pull[] _pulls;
    // For each free point the nearest attached one along the cloth, or -1, and the most it can be away from it.
    private readonly int[] _anchor;
    private readonly float[] _reach;
    private readonly bool _held;

    // State. Everything else can be worked out again.
    private readonly Vector3[] _at, _speed, _target, _shown, _before;
    private ClothCollider[] _colliders = [];
    private int _fade;
    private bool _placed;

    // Scratch.
    private readonly Vector3[] _start, _goal, _normal, _air;
    private ClothCollider[] _now = [], _last = [];
    // Which of the first 64 colliders a point can meet in this tick while it stays within a distance of where it was asked.
    private readonly ulong[] _near;
    private readonly Vector3[] _asked;
    private readonly Vector128<float>[] _solving;
    private readonly float[] _stray;
    private float[] _shift = [];

    /// <param name="design">The cut, which many cloths can share.</param>
    /// <param name="slack">
    /// How far a point may stray from its target, in world units, given its place at rest. 0 attaches it,
    /// and <see cref="float.PositiveInfinity"/> leaves it free.
    /// </param>
    public Cloth(ClothDesign design, Func<Vector3, float> slack, ClothSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(design);
        ArgumentNullException.ThrowIfNull(slack);
        _settings = settings ?? ClothSettings.Default;
        _settings.Validate();
        Design = design;
        var points = design.Points;
        int count = points.Length;
        _slack = new float[count];
        for (int i = 0; i < count; i++)
        {
            _slack[i] = slack(points[i]);
            if (!(_slack[i] >= 0)) throw new ArgumentException("Expected a slack of at least zero.", nameof(slack));
            _held |= float.IsFinite(_slack[i]);
        }
        (_at, _speed, _target, _shown, _before) = (new Vector3[count], new Vector3[count], new Vector3[count], new Vector3[count], new Vector3[count]);
        (_start, _goal, _normal, _air) = (new Vector3[count], new Vector3[count], new Vector3[count], new Vector3[count]);
        (_near, _asked, _stray) = (new ulong[count], new Vector3[count], new float[count]);

        // Distances along the cloth from the nearest attached point.
        _anchor = new int[count];
        _reach = new float[count];
        Array.Fill(_anchor, -1);
        Array.Fill(_reach, float.PositiveInfinity);
        var links = new List<(int To, float Length)>[count];
        for (int i = 0; i < count; i++) links[i] = [];
        foreach (var link in design.Links)
        {
            links[link.A].Add((link.B, link.Length));
            links[link.B].Add((link.A, link.Length));
        }
        var queue = new PriorityQueue<int, (float, int)>();
        for (int i = 0; i < count; i++)
            if (_slack[i] == 0)
            {
                (_anchor[i], _reach[i]) = (i, 0);
                queue.Enqueue(i, (0, i));
            }
        while (queue.TryDequeue(out int i, out var key))
        {
            if (key.Item1 > _reach[i]) continue;
            foreach (var (to, length) in links[i])
            {
                float reach = _reach[i] + length;
                if (reach >= _reach[to]) continue;
                (_anchor[to], _reach[to]) = (_anchor[i], reach);
                queue.Enqueue(to, (reach, to));
            }
        }
        // Solving from the attached points outward passes their pull on within one step.
        ClothDesign.Link[] outward = [.. design.Links.Where(l => _slack[l.A] > 0 || _slack[l.B] > 0)
            .OrderBy(l => MathF.Min(_reach[l.A], _reach[l.B])).ThenBy(l => l.A).ThenBy(l => l.B)];
        _pulls = [.. outward.Concat(outward.Where(l => !l.Fold).Reverse()).Select(l => new Pull(l.A, l.B, l.Length,
            (l.Fold ? _settings.Stiffness : 1) * (_slack[l.A] > 0 && _slack[l.B] > 0 ? .5f : 1), _slack[l.A] > 0, _slack[l.B] > 0))];
        _solving = new Vector128<float>[count];
    }

    // A link as the solver needs it. Each free end takes a share of what the link is off its length.
    private readonly record struct Pull(int A, int B, float Length, float Share, bool MovesA, bool MovesB);

    public ClothDesign Design { get; }

    /// <summary>
    /// Set to false for cloth that is far away. It fades to its targets over <see cref="ClothSettings.FadeTicks"/> and
    /// then costs next to nothing. Decide this in the tick from the state of the game, not from the camera, or a seek
    /// can show other folds.
    /// </summary>
    public bool Simulate { get; set; } = true;

    /// <summary>
    /// Whether the simulation still shows. When it is false the cloth lies exactly on its targets, so the game can draw
    /// a cheaper stand-in and stop calling <see cref="Step"/>.
    /// </summary>
    public bool Active => Simulate || _fade > 0;

    /// <summary>Lay the cloth on its targets, at rest. The first <see cref="Step"/> does it too.</summary>
    public void Reset(ReadOnlySpan<Vector3> targets)
    {
        Check(targets);
        targets.CopyTo(_target);
        Settle();
        _colliders = [];
        _fade = Simulate ? _settings.FadeTicks : 0;
        _placed = true;
    }

    /// <summary>
    /// Move the cloth as one with a body that teleports or turns at once, before the next <see cref="Step"/>. The folds
    /// and the motion stay as they are. <paramref name="move"/> takes the old placement to the new one:
    /// <c>inverse(old) * new</c>. It may turn and shift but not scale.
    /// </summary>
    public void Carry(in Matrix4x4 move)
    {
        if (!Matrix4x4.Decompose(move, out var scale, out var turn, out _) || Vector3.Distance(scale, Vector3.One) > .001f)
            throw new ArgumentException("Expected a rotation and a translation.", nameof(move));
        Carry(move, turn);
    }

    private void Carry(in Matrix4x4 move, Quaternion turn)
    {
        for (int i = 0; i < _at.Length; i++)
        {
            _at[i] = ClothDesign.Transform(_at[i], move);
            _target[i] = ClothDesign.Transform(_target[i], move);
            _shown[i] = ClothDesign.Transform(_shown[i], move);
            _before[i] = ClothDesign.Transform(_before[i], move);
            _speed[i] = RigidMath.Rotate(turn, _speed[i]);
        }
        for (int i = 0; i < _colliders.Length; i++) _colliders[i] = _colliders[i].Moved(move, turn);
    }

    /// <summary>Advance by one tick of 1/60 second.</summary>
    /// <param name="targets">
    /// Where each point belongs now, in world space: <see cref="ClothDesign.Place"/> for a flag, or the animated mesh
    /// for a coat. Free points only use theirs while the cloth fades.
    /// </param>
    /// <param name="wind">The wind of this tick, or null for still air.</param>
    /// <param name="colliders">What the cloth slides over.</param>
    public void Step(ReadOnlySpan<Vector3> targets, WindField? wind = null, ReadOnlySpan<ClothCollider> colliders = default)
    {
        Check(targets);
        wind?.Validate();
        if (!_placed) Reset(targets);
        else if (Simulate && _fade == 0)
        {
            // Back from far away, perhaps after many ticks without a step.
            targets.CopyTo(_target);
            Settle();
            _colliders = [];
        }
        else CarryAcrossJump(targets);
        _shown.CopyTo(_before, 0);

        if (_fade > 0 || Simulate) Solve(targets, wind, colliders);
        else targets.CopyTo(_at);
        targets.CopyTo(_target);
        if (_colliders.Length != colliders.Length) _colliders = colliders.ToArray();
        else colliders.CopyTo(_colliders);

        _fade = Math.Clamp(_fade + (Simulate ? 1 : -1), 0, _settings.FadeTicks);
        float share = _fade / (float)_settings.FadeTicks;
        share = share * share * (3 - 2 * share);
        if (_fade == 0)
        {
            _target.CopyTo(_at, 0);
            Array.Clear(_speed);
        }
        for (int i = 0; i < _shown.Length; i++) _shown[i] = share == 1 ? _at[i] : _target[i] + RigidMath.Scale(_at[i] - _target[i], share);
    }

    /// <summary>Where a point is between the previous tick (blend 0) and the current one (1).</summary>
    public Vector3 At(int point, float blend = 1) => blend >= 1 ? _shown[point] : _before[point] + RigidMath.Scale(_shown[point] - _before[point], blend);

    /// <summary>The state for a game's checkpoint.</summary>
    public byte[] Save()
    {
        int points = _at.Length * Unsafe.SizeOf<Vector3>(), colliders = _colliders.Length * Unsafe.SizeOf<ClothCollider>();
        var data = new byte[24 + 5 * points + colliders];
        var head = MemoryMarshal.Cast<byte, uint>(data.AsSpan(0, 24));
        head[0] = Magic;
        head[1] = (uint)_at.Length;
        head[2] = (uint)_colliders.Length;
        head[3] = (uint)_fade;
        head[4] = Simulate ? 1u : 0;
        head[5] = _placed ? 1u : 0;
        int at = 24;
        foreach (var state in new[] { _at, _speed, _target, _shown, _before })
        {
            MemoryMarshal.AsBytes(state.AsSpan()).CopyTo(data.AsSpan(at));
            at += points;
        }
        MemoryMarshal.AsBytes(_colliders.AsSpan()).CopyTo(data.AsSpan(at));
        return data;
    }

    /// <summary>Continue from <see cref="Save"/>, with a cloth of the same design.</summary>
    public void Load(ReadOnlySpan<byte> data)
    {
        int points = _at.Length * Unsafe.SizeOf<Vector3>();
        if (data.Length < 24 + 5 * points || (data.Length - 24 - 5 * points) % Unsafe.SizeOf<ClothCollider>() != 0) throw new ArgumentException("Expected a saved cloth of the same design.", nameof(data));
        var head = MemoryMarshal.Cast<byte, uint>(data[..24]);
        int colliders = (data.Length - 24 - 5 * points) / Unsafe.SizeOf<ClothCollider>();
        if (head[0] != Magic || head[1] != _at.Length || head[2] != colliders || head[3] > _settings.FadeTicks) throw new ArgumentException("Expected a saved cloth of the same design.", nameof(data));
        _fade = (int)head[3];
        Simulate = head[4] != 0;
        _placed = head[5] != 0;
        int at = 24;
        foreach (var state in new[] { _at, _speed, _target, _shown, _before })
        {
            data.Slice(at, points).CopyTo(MemoryMarshal.AsBytes(state.AsSpan()));
            at += points;
        }
        _colliders = new ClothCollider[colliders];
        data[at..].CopyTo(MemoryMarshal.AsBytes(_colliders.AsSpan()));
    }

    private void Settle()
    {
        _target.CopyTo(_at, 0);
        _target.CopyTo(_shown, 0);
        _target.CopyTo(_before, 0);
        // A perfectly flat sheet would stand on its edge forever. A few centimeters per second make it fold.
        for (int i = 0; i < _speed.Length; i++)
        {
            uint h = (uint)i * 0x9E3779B1u;
            _speed[i] = _slack[i] == 0 ? default : new(.05f * ((h >> 24) / 255f - .5f), 0, .05f * ((h >> 16 & 255) / 255f - .5f));
        }
    }

    private void Check(ReadOnlySpan<Vector3> targets)
    {
        if (targets.Length != _at.Length) throw new ArgumentException($"Expected one target for each of the {_at.Length} points.", nameof(targets));
        foreach (var target in targets)
            if (!ClothDesign.Finite(target)) throw new ArgumentException("Expected finite targets.", nameof(targets));
    }

    private void CarryAcrossJump(ReadOnlySpan<Vector3> targets)
    {
        if (!_held) return;
        var move = Carried(targets);
        if (RigidMath.Length(move) > _settings.JumpDistance) Carry(Matrix4x4.CreateTranslation(move), Quaternion.Identity);
    }

    // How far the attached points move in this tick, on average.
    private Vector3 Carried(ReadOnlySpan<Vector3> targets)
    {
        var sum = Vector3.Zero;
        int count = 0;
        for (int i = 0; i < targets.Length; i++)
        {
            if (!float.IsFinite(_slack[i])) continue;
            sum += targets[i] - _target[i];
            count++;
        }
        return RigidMath.Scale(sum, 1f / count);
    }

    private void Solve(ReadOnlySpan<Vector3> targets, WindField? wind, ReadOnlySpan<ClothCollider> colliders)
    {
        int steps = _settings.Steps;
        float h = 1f / (60 * steps), room = _settings.Room, keep = 1 - _settings.Damping * h;
        Blow(wind);
        if (_now.Length != colliders.Length) (_now, _last) = (new ClothCollider[colliders.Length], new ClothCollider[colliders.Length]);
        bool met = _colliders.Length == colliders.Length;
        for (int c = 0; c < colliders.Length; c++) _now[c] = met ? _colliders[c] : colliders[c];
        if (_shift.Length != colliders.Length) _shift = new float[colliders.Length];
        for (int c = 0; c < colliders.Length; c++)
        {
            _shift[c] = 0;
            if (!met || _colliders[c].Kind != colliders[c].Kind) continue;
            ref readonly var from = ref _colliders[c];
            ref readonly var to = ref colliders[c];
            _shift[c] = MathF.Max(RigidMath.Length(to.A - from.A), RigidMath.Length(to.B - from.B)) + MathF.Max(0, MathF.Max(from.RadiusA, from.RadiusB) - MathF.Max(to.RadiusA, to.RadiusB));
        }
        for (int i = 0; i < _at.Length; i++)
        {
            _stray[i] = room + RigidMath.Length(_speed[i]) / 40;
            Look(i, _at[i], colliders, room);
        }
        float catches = .6f * _settings.Drag * h / _settings.Weight, settles = _held ? _settings.Settling * h : 0, sinks = _held ? _settings.Sinking * h : 0;
        var carried = settles + sinks > 0 ? RigidMath.Scale(Carried(targets), 60) : default;

        for (int step = 1; step <= steps; step++)
        {
            float t = step / (float)steps;
            (_now, _last) = (_last, _now);
            for (int c = 0; c < colliders.Length; c++) _now[c] = met ? ClothCollider.Between(_colliders[c], colliders[c], t) : colliders[c];

            for (int i = 0; i < _at.Length; i++)
            {
                _start[i] = _at[i];
                _goal[i] = _target[i] + RigidMath.Scale(targets[i] - _target[i], t);
                if (_slack[i] == 0)
                {
                    _at[i] = _goal[i];
                    continue;
                }
                var speed = _speed[i];
                speed.Y -= _settings.Gravity * h;
                if (settles > 0) speed += RigidMath.Scale(carried - speed, settles);
                if (sinks > 0 && speed.Y > carried.Y) speed.Y += (carried.Y - speed.Y) * MathF.Min(1, sinks);
                // Air pushes on the face of the cloth and drags a little along it. Solving it implicitly keeps light
                // cloth stable in a storm.
                var past = _air[i] - speed;
                float across = RigidMath.Dot(past, _normal[i]);
                float face = catches * MathF.Abs(across), skin = .04f * catches * RigidMath.Length(past);
                face /= 1 + face;
                skin /= 1 + skin;
                var sideways = past - RigidMath.Scale(_normal[i], across);
                speed += RigidMath.Scale(_normal[i], across * face) + RigidMath.Scale(sideways, skin);
                _at[i] += RigidMath.Scale(speed, h);
            }

            // Out and back, so that both ends of a pull even out. Half of a cloth's time goes here.
            for (int i = 0; i < _at.Length; i++) _solving[i] = _at[i].AsVector128();
            ref var points = ref MemoryMarshal.GetArrayDataReference(_solving);
            foreach (ref readonly var pull in _pulls.AsSpan())
            {
                ref var a = ref Unsafe.Add(ref points, pull.A);
                ref var b = ref Unsafe.Add(ref points, pull.B);
                var between = b - a;
                var square = between * between;
                float length = MathF.Sqrt(square.ToScalar() + square.GetElement(1) + square.GetElement(2));
                if (!(length > 1e-9f)) continue;
                var move = between * ((length - pull.Length) / length * pull.Share);
                if (pull.MovesA) a += move;
                if (pull.MovesB) b -= move;
            }

            for (int i = 0; i < _at.Length; i++)
            {
                float slack = _slack[i];
                if (slack == 0) continue;
                var p = _solving[i].AsVector3();
                // Cloth cannot be farther from where it is attached than its own length.
                if (_anchor[i] >= 0) p = Within(p, _goal[_anchor[i]], 1.01f * _reach[i]);
                if (float.IsFinite(slack)) p = Within(p, _goal[i], slack);
                if (Strayed(i, p)) Look(i, p, colliders, room);
                ulong left = _near[i];
                for (int c = 0; c < colliders.Length; c++)
                {
                    if (c < 64)
                    {
                        if (left == 0) { c = 63; continue; }
                        c = BitOperations.TrailingZeroCount(left);
                        left &= left - 1;
                    }
                    float depth = _now[c].Depth(p, room, out var normal);
                    if (!(depth > 0)) continue;
                    p += RigidMath.Scale(normal, depth);
                    if (_settings.Friction > 0)
                    {
                        var slide = p - _start[i] - Drift(_last[c], _now[c], p);
                        slide -= RigidMath.Scale(normal, RigidMath.Dot(slide, normal));
                        float moved = RigidMath.Length(slide);
                        if (moved > 0) p -= RigidMath.Scale(slide, MathF.Min(1, _settings.Friction * depth / moved));
                    }
                    if (c >= 64 || !Strayed(i, p)) continue;
                    Look(i, p, colliders, room);
                    left = c == 63 ? 0 : _near[i] & ~0ul << c + 1;
                }
                _at[i] = p;
            }

            for (int i = 0; i < _at.Length; i++)
            {
                var speed = RigidMath.Scale(_at[i] - _start[i], keep / h);
                float fast = RigidMath.Dot(speed, speed);
                _speed[i] = fast > MaxSpeed * MaxSpeed ? RigidMath.Scale(speed, MaxSpeed / MathF.Sqrt(fast)) : speed;
            }
        }
    }

    private bool Strayed(int i, Vector3 p)
    {
        var way = p - _asked[i];
        return RigidMath.Dot(way, way) > _stray[i] * _stray[i];
    }

    // Leave out the limbs that are too far away to matter. The answer holds until the point strays, so it never changes
    // the result.
    private void Look(int i, Vector3 p, ReadOnlySpan<ClothCollider> colliders, float room)
    {
        ulong near = 0;
        for (int c = 0; c < Math.Min(64, colliders.Length); c++)
        {
            ref readonly var to = ref colliders[c];
            if (to.Kind == ClothCollider.Shape.Capsule)
            {
                var along = to.B - to.A;
                var past = p - to.A;
                float length = RigidMath.Dot(along, along);
                if (length > 0) past -= RigidMath.Scale(along, Math.Clamp(RigidMath.Dot(past, along) / length, 0, 1));
                float reach = 1.001f * (MathF.Max(to.RadiusA, to.RadiusB) + room + _stray[i] + _shift[c]);
                if (RigidMath.Dot(past, past) > reach * reach) continue;
            }
            near |= 1ul << c;
        }
        (_near[i], _asked[i]) = (near, p);
    }

    // How far a collider carried what touches it during one step.
    private static Vector3 Drift(in ClothCollider from, in ClothCollider to, Vector3 p)
    {
        if (from.Kind != to.Kind || from == to) return default;
        if (to.Kind == ClothCollider.Shape.Plane) return to.A - from.A;
        if (to.Kind == ClothCollider.Shape.Box)
            return p - from.A - RigidMath.Rotate(from.Turn, RigidMath.Rotate(RigidMath.Conjugate(to.Turn), p - to.A));
        var along = to.B - to.A;
        float length = RigidMath.Dot(along, along);
        float t = length > 0 ? Math.Clamp(RigidMath.Dot(p - to.A, along) / length, 0, 1) : 0;
        return RigidMath.Scale(to.A - from.A, 1 - t) + RigidMath.Scale(to.B - from.B, t);
    }

    private static Vector3 Within(Vector3 p, Vector3 center, float distance)
    {
        var away = p - center;
        float square = RigidMath.Dot(away, away);
        return square <= distance * distance ? p : center + RigidMath.Scale(away, distance / MathF.Sqrt(square));
    }

    // The normals of the cloth and the air around each point, once per tick.
    private void Blow(WindField? wind)
    {
        Array.Clear(_normal);
        var triangles = Design.Triangles;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            var normal = RigidMath.Cross(_at[b] - _at[a], _at[c] - _at[a]);
            _normal[a] += normal;
            _normal[b] += normal;
            _normal[c] += normal;
        }
        for (int i = 0; i < _normal.Length; i++) _normal[i] = RigidMath.Normalize(_normal[i]);
        if (wind is null || wind.Velocity == Vector2.Zero)
        {
            Array.Clear(_air);
            return;
        }
        // Small eddies travel with the gusts. They make the cloth flap, which a smooth wind would only stretch out.
        // A sixteenth of the gust size still repeats where the travelled distance wraps.
        var eddies = wind with { GustSize = wind.GustSize / 16 };
        for (int i = 0; i < _air.Length; i++)
        {
            var air = wind.At(_at[i]);
            if (_slack[i] > 0)
            {
                float side = .7f * (eddies.Gust(_at[i]) - .5f), up = .4f * (eddies.Gust(_at[i] + new Vector3(37.7f, 0, 11.3f)) - .5f);
                air += new Vector3(-air.Z * side, RigidMath.Length(air) * up, air.X * side);
            }
            _air[i] = air;
        }
    }
}
