using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>How hair moves.</summary>
public sealed record HairSettings
{
    public static HairSettings Default { get; } = new();

    /// <summary>How much a hair resists bending out of its style, from 0 for long silky hair to 1 for bristles.</summary>
    public float Stiffness { get; init; } = .15f;
    /// <summary>How firmly the hair keeps its place on the head, from 0 for loose hair to 1 for hair full of spray. The tips are always looser than the roots.</summary>
    public float Hold { get; init; } = .1f;
    /// <summary>How much wind it catches. A thick ponytail catches less than single hairs.</summary>
    public float Drag { get; init; } = 1;
    /// <summary>How fast it stops swinging against the head, in shares per second.</summary>
    public float Settling { get; init; } = 3;
    /// <summary>Grip on colliders. 0 slides.</summary>
    public float Friction { get; init; } = .2f;
    /// <summary>The distance the guides keep from colliders, in world units. It should cover the hair around a guide.</summary>
    public float Room { get; init; } = .005f;
    /// <summary>Downward acceleration in units per second squared.</summary>
    public float Gravity { get; init; } = 9.81f;
    /// <summary>Solver steps per tick, 1 to 16.</summary>
    public int Steps { get; init; } = 4;
    /// <summary>Ticks to change between the simulation and the style when <see cref="Hair.Simulate"/> changes.</summary>
    public int FadeTicks { get; init; } = 30;
    /// <summary>When a root moves farther than this in one tick, or the head turns by more than a radian, the hair is carried along instead of dragged.</summary>
    public float JumpDistance { get; init; } = 1;

    internal void Validate()
    {
        foreach (var (value, low, high, name) in new[] { (Stiffness, 0f, 1f, nameof(Stiffness)), (Hold, 0, 1, nameof(Hold)), (Drag, 0, 10, nameof(Drag)),
            (Settling, 0, 60, nameof(Settling)), (Friction, 0, 10, nameof(Friction)), (Room, 0, 10, nameof(Room)), (Gravity, -1000, 1000, nameof(Gravity)),
            (Steps, 1, 16, nameof(Steps)), (FadeTicks, 1, 600, nameof(FadeTicks)), (JumpDistance, .001f, 1e6f, nameof(JumpDistance)) })
            if (!(value >= low && value <= high)) throw new ArgumentOutOfRangeException(name, $"Expected a value from {low} to {high}.");
    }
}

/// <summary>
/// The hair of one character: guide hairs that swing from the head, blow in a <see cref="WindField"/> and slide over
/// <see cref="ClothCollider"/>s. <c>HairMesh</c> draws all other hairs between them. It belongs to the simulation: call
/// <see cref="Step(in Matrix4x4, WindField?, ReadOnlySpan{ClothCollider})"/> once per tick and <see cref="Reset(in Matrix4x4)"/>
/// in the game's reset. The same calls give the same hair on every platform, so a seek or a replay shows the same picture.
/// Not calling it pauses the hair. See docs/hair-fur-skin.md.
/// </summary>
public sealed class Hair
{
    private const uint Magic = 0x31524148; // "HAR1"
    private const float MaxSpeed = 100;

    // Where the skin under a guide is.
    private readonly record struct Place(Quaternion Turn, Vector3 At)
    {
        public Vector3 Of(Vector3 p) => At + RigidMath.Rotate(Turn, p);
    }

    private readonly HairSettings _settings;
    private readonly float[] _hold;

    // State. Everything else can be worked out again.
    private readonly Vector3[] _at, _speed, _shown, _before;
    private readonly Place[] _place, _placeBefore;
    private ClothCollider[] _colliders = [];
    private int _fade;
    private bool _placed;

    // Scratch.
    private readonly Vector3[] _start, _air, _way;
    // The style where the head was and where it goes in this tick, and what holds it up there.
    private readonly Vector3[] _from, _to, _support;
    private readonly float[] _push, _left;
    private readonly Place[] _next;
    private readonly ClothContacts _contacts;

    /// <param name="design">The style, which many characters can share.</param>
    public Hair(HairDesign design, HairSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(design);
        _settings = settings ?? HairSettings.Default;
        _settings.Validate();
        Design = design;
        int count = design.Points.Length;
        (_at, _speed, _shown, _before) = (new Vector3[count], new Vector3[count], new Vector3[count], new Vector3[count]);
        (_start, _air, _way, _push, _left) = (new Vector3[count], new Vector3[count], new Vector3[count], new float[count], new float[count]);
        (_from, _to, _support) = (new Vector3[count], new Vector3[count], new Vector3[count]);
        (_place, _placeBefore, _next) = (new Place[design.Guides], new Place[design.Guides], new Place[design.Guides]);
        _contacts = new(count, _settings.Room, _settings.Friction);
        _hold = new float[count];
        float h = 1f / (60 * _settings.Steps);
        for (int g = 0; g < design.Guides; g++)
        {
            int length = design.Guide(g).Length;
            for (int k = 0; k < length; k++)
            {
                float loose = 1 - .75f * k / (length - 1);
                _hold[design.First(g) + k] = Share(6000 * _settings.Hold * _settings.Hold * loose * loose, h);
            }
        }
    }

    // The part of the way that a spring takes in a step, without ever going past.
    private static float Share(float spring, float h) => spring * h * h / (1 + spring * h * h);

    public HairDesign Design { get; }

    /// <summary>
    /// Set to false for a head that is far away. The hair fades to its style over <see cref="HairSettings.FadeTicks"/> and
    /// then costs next to nothing. Decide this in the tick from the state of the game, not from the camera, or a seek can
    /// show another picture.
    /// </summary>
    public bool Simulate { get; set; } = true;

    /// <summary>Whether the simulation still shows. When it is false the hair lies exactly in its style.</summary>
    public bool Active => Simulate || _fade > 0;

    /// <summary>Lay the hair in its style, at rest. The first step does it too.</summary>
    /// <param name="head">The head's placement. It may turn and shift but not scale.</param>
    public void Reset(in Matrix4x4 head)
    {
        Read(head);
        Reset();
    }

    /// <inheritdoc cref="Reset(in Matrix4x4)"/>
    /// <param name="skin">A placement for each guide, such as a mane along a bending neck.</param>
    public void Reset(ReadOnlySpan<Matrix4x4> skin)
    {
        Read(skin);
        Reset();
    }

    private void Reset()
    {
        _next.CopyTo(_place, 0);
        Settle();
        _colliders = [];
        _fade = Simulate ? _settings.FadeTicks : 0;
        _placed = true;
    }

    /// <summary>
    /// Move the hair as one with a body that teleports or turns at once, before the next step. Long jumps are noticed
    /// without it. <paramref name="move"/> takes the old placement to the new one: <c>inverse(old) * new</c>.
    /// </summary>
    public void Carry(in Matrix4x4 move)
    {
        var place = Read(move, nameof(move));
        for (int g = 0; g < _place.Length; g++)
        {
            Carry(g, place);
            _place[g] = Moved(_place[g], place);
        }
        for (int c = 0; c < _colliders.Length; c++) _colliders[c] = _colliders[c].Moved(move, place.Turn);
    }

    private static Place Moved(in Place p, in Place move) => new(RigidMath.Normalize(RigidMath.Multiply(move.Turn, p.Turn)), move.Of(p.At));

    private void Carry(int guide, in Place move)
    {
        int first = Design.First(guide), end = first + Design.Guide(guide).Length;
        for (int i = first; i < end; i++)
        {
            (_at[i], _shown[i], _before[i]) = (move.Of(_at[i]), move.Of(_shown[i]), move.Of(_before[i]));
            _speed[i] = RigidMath.Rotate(move.Turn, _speed[i]);
        }
        _placeBefore[guide] = Moved(_placeBefore[guide], move);
    }

    /// <summary>Advance by one tick of 1/60 second.</summary>
    /// <param name="head">The head's placement now. It may turn and shift but not scale.</param>
    /// <param name="wind">The wind of this tick, or null for still air.</param>
    /// <param name="colliders">What the hair slides over: the head, neck and shoulders. Pass the same ones in the same order each tick.</param>
    public void Step(in Matrix4x4 head, WindField? wind = null, ReadOnlySpan<ClothCollider> colliders = default)
    {
        Read(head);
        Step(wind, colliders);
    }

    /// <inheritdoc cref="Step(in Matrix4x4, WindField?, ReadOnlySpan{ClothCollider})"/>
    /// <param name="skin">A placement for each guide, such as a mane along a bending neck.</param>
    public void Step(ReadOnlySpan<Matrix4x4> skin, WindField? wind = null, ReadOnlySpan<ClothCollider> colliders = default)
    {
        Read(skin);
        Step(wind, colliders);
    }

    private void Step(WindField? wind, ReadOnlySpan<ClothCollider> colliders)
    {
        wind?.Validate();
        if (!_placed) Reset();
        else if (Simulate && _fade == 0)
        {
            // Back from far away, perhaps after many ticks without a step.
            _next.CopyTo(_place, 0);
            Settle();
            _colliders = [];
        }
        else CarryAcrossJump();
        _shown.CopyTo(_before, 0);
        _place.CopyTo(_placeBefore, 0);

        if (_fade > 0 || Simulate) Solve(wind, colliders);
        _next.CopyTo(_place, 0);
        if (_colliders.Length != colliders.Length) _colliders = colliders.ToArray();
        else colliders.CopyTo(_colliders);

        _fade = Math.Clamp(_fade + (Simulate ? 1 : -1), 0, _settings.FadeTicks);
        float share = _fade / (float)_settings.FadeTicks;
        share = share * share * (3 - 2 * share);
        if (share == 1)
        {
            _at.CopyTo(_shown, 0);
            return;
        }
        var points = Design.Points;
        for (int g = 0; g < _place.Length; g++)
            for (int i = Design.First(g), end = i + Design.Guide(g).Length; i < end; i++)
            {
                var style = _place[g].Of(points[i]);
                if (_fade == 0) (_at[i], _speed[i]) = (style, default);
                _shown[i] = style + RigidMath.Scale(_at[i] - style, share);
            }
    }

    /// <summary>Where a point of <see cref="HairDesign.Points"/> is between the previous tick (blend 0) and the current one (1).</summary>
    public Vector3 At(int point, float blend = 1) => blend >= 1 ? _shown[point] : _before[point] + RigidMath.Scale(_shown[point] - _before[point], blend);

    /// <summary>How the skin under a guide is turned between the previous tick (blend 0) and the current one (1).</summary>
    internal Quaternion Turn(int guide, float blend = 1) => blend >= 1 ? _place[guide].Turn : RigidMath.Between(_placeBefore[guide].Turn, _place[guide].Turn, blend);

    /// <summary>The state for a game's checkpoint.</summary>
    public byte[] Save()
    {
        int points = _at.Length * Unsafe.SizeOf<Vector3>(), places = _place.Length * Unsafe.SizeOf<Place>(), colliders = _colliders.Length * Unsafe.SizeOf<ClothCollider>();
        var data = new byte[28 + 4 * points + 2 * places + colliders];
        ReadOnlySpan<uint> head = [Magic, (uint)_at.Length, (uint)_place.Length, (uint)_colliders.Length, (uint)_fade, Simulate ? 1u : 0, _placed ? 1u : 0];
        MemoryMarshal.AsBytes(head).CopyTo(data);
        int at = 28;
        foreach (var state in new[] { _at, _speed, _shown, _before }) Write(MemoryMarshal.AsBytes(state.AsSpan()));
        Write(MemoryMarshal.AsBytes(_place.AsSpan()));
        Write(MemoryMarshal.AsBytes(_placeBefore.AsSpan()));
        Write(MemoryMarshal.AsBytes(_colliders.AsSpan()));
        return data;

        void Write(ReadOnlySpan<byte> bytes)
        {
            bytes.CopyTo(data.AsSpan(at));
            at += bytes.Length;
        }
    }

    /// <summary>Continue from <see cref="Save"/>, with hair of the same design.</summary>
    public void Load(ReadOnlySpan<byte> data)
    {
        int size = 28 + 4 * _at.Length * Unsafe.SizeOf<Vector3>() + 2 * _place.Length * Unsafe.SizeOf<Place>();
        if (data.Length < size) throw new ArgumentException("Expected saved hair of the same design.", nameof(data));
        var head = MemoryMarshal.Cast<byte, uint>(data[..28]);
        if (head[0] != Magic || head[1] != _at.Length || head[2] != _place.Length || data.Length != size + (long)head[3] * Unsafe.SizeOf<ClothCollider>() || head[4] > _settings.FadeTicks)
            throw new ArgumentException("Expected saved hair of the same design.", nameof(data));
        (_fade, Simulate, _placed) = ((int)head[4], head[5] != 0, head[6] != 0);
        _colliders = new ClothCollider[head[3]];
        data = data[28..];
        foreach (var state in new[] { _at, _speed, _shown, _before }) data = Fill(data, MemoryMarshal.AsBytes(state.AsSpan()));
        data = Fill(data, MemoryMarshal.AsBytes(_place.AsSpan()));
        data = Fill(data, MemoryMarshal.AsBytes(_placeBefore.AsSpan()));
        Fill(data, MemoryMarshal.AsBytes(_colliders.AsSpan()));

        static ReadOnlySpan<byte> Fill(ReadOnlySpan<byte> from, Span<byte> to)
        {
            from[..to.Length].CopyTo(to);
            return from[to.Length..];
        }
    }

    private void Settle()
    {
        var points = Design.Points;
        for (int g = 0; g < _place.Length; g++)
            for (int i = Design.First(g), end = i + Design.Guide(g).Length; i < end; i++) _at[i] = _place[g].Of(points[i]);
        _at.CopyTo(_shown, 0);
        _at.CopyTo(_before, 0);
        _place.CopyTo(_placeBefore, 0);
        Array.Clear(_speed);
    }

    private void Read(in Matrix4x4 head) => Array.Fill(_next, Read(head, nameof(head)));

    private void Read(ReadOnlySpan<Matrix4x4> skin)
    {
        if (skin.Length != _next.Length) throw new ArgumentException($"Expected one placement for each of the {_next.Length} guides.", nameof(skin));
        for (int g = 0; g < skin.Length; g++) _next[g] = Read(skin[g], nameof(skin));
    }

    private static Place Read(in Matrix4x4 m, string name)
    {
        Vector3 x = new(m.M11, m.M12, m.M13), y = new(m.M21, m.M22, m.M23), z = new(m.M31, m.M32, m.M33), at = new(m.M41, m.M42, m.M43);
        static bool Unit(Vector3 v) => MathF.Abs(RigidMath.Dot(v, v) - 1) < .002f;
        if (!(Unit(x) && Unit(y) && Unit(z) && RigidMath.Dot(RigidMath.Cross(x, y), z) > .99f && ClothDesign.Finite(at)))
            throw new ArgumentException("Expected a rotation and a translation.", name);
        return new(RigidMath.Rotation(m), at);
    }

    private void CarryAcrossJump()
    {
        for (int g = 0; g < _place.Length; g++)
        {
            var root = Design.Guide(g)[0];
            var (from, to) = (_place[g], _next[g]);
            float same = MathF.Abs(from.Turn.X * to.Turn.X + from.Turn.Y * to.Turn.Y + from.Turn.Z * to.Turn.Z + from.Turn.W * to.Turn.W);
            // The cosine of half a radian: a turn by one radian.
            if (RigidMath.Length(to.Of(root) - from.Of(root)) <= _settings.JumpDistance && same > .8776f) continue;
            var turn = RigidMath.Normalize(RigidMath.Multiply(to.Turn, RigidMath.Conjugate(from.Turn)));
            Carry(g, new(turn, to.At - RigidMath.Rotate(turn, from.At)));
            _place[g] = to;
            // The body jumped too. Colliders that swept all the way would drag the hair along.
            _colliders = [];
        }
    }

    private void Solve(WindField? wind, ReadOnlySpan<ClothCollider> colliders)
    {
        int steps = _settings.Steps;
        float h = 1f / (60 * steps), settles = MathF.Min(1, _settings.Settling * h), catches = .35f * _settings.Drag * h;
        float bend = MathF.Min(.5f, Share(6e4f * _settings.Stiffness * _settings.Stiffness, h));
        Blow(wind);
        _contacts.Begin(_colliders, colliders, _at, _speed);
        var points = Design.Points;
        for (int g = 0; g < _place.Length; g++)
            for (int i = Design.First(g), end = i + Design.Guide(g).Length; i < end; i++)
            {
                (_from[i], _to[i]) = (_place[g].Of(points[i]), _next[g].Of(points[i]));
                _support[i] = RigidMath.Scale(RigidMath.Rotate(_next[g].Turn, Design.Support[i]), _settings.Gravity * h);
            }
        for (int step = 1; step <= steps; step++)
        {
            float t = step / (float)steps;
            _contacts.Advance(_colliders, colliders, t);
            for (int g = 0; g < _place.Length; g++)
                Solve(g, RigidMath.Between(_place[g].Turn, _next[g].Turn, t), step == steps ? 1 : t, h, settles, catches, bend, colliders);
        }
    }

    private void Solve(int guide, Quaternion turn, float t, float h, float settles, float catches, float bend, ReadOnlySpan<ClothCollider> colliders)
    {
        int first = Design.First(guide), end = first + Design.Guide(guide).Length, free = first + 2;
        var (lengths, bends) = (Design.Lengths, Design.Bends);
        for (int i = first; i < end; i++) _start[i] = _at[i];
        for (int i = first; i < free; i++) _at[i] = Style(i);
        for (int i = free; i < end; i++)
        {
            var style = Style(i);
            var speed = _speed[i];
            speed.Y -= _settings.Gravity * h;
            speed += _support[i];
            speed += RigidMath.Scale(RigidMath.Scale(_to[i] - _from[i], 60) - speed, settles);
            // Air pushes across a hair and hardly along it. Solving it implicitly keeps light hair stable in a storm.
            var past = _air[i] - speed;
            var way = RigidMath.Normalize(_start[i] - _start[i - 1]);
            var along = RigidMath.Scale(way, RigidMath.Dot(past, way));
            var across = past - along;
            float push = catches * RigidMath.Length(across), drag = .05f * catches * RigidMath.Length(past);
            speed += RigidMath.Scale(across, push / (1 + push)) + RigidMath.Scale(along, drag / (1 + drag));
            var p = _at[i] + RigidMath.Scale(speed, h);
            _at[i] = p + RigidMath.Scale(style - p, _hold[i]);
        }

        // Each piece bends back toward its angle to the one before. The two points above it take the opposite push, so that
        // bending moves no hair as a whole and adds no swing.
        if (bend > 0)
        {
            var frame = turn;
            var before = RigidMath.Rotate(frame, bends[first + 1]);
            for (int i = free; i < end; i++)
            {
                var way = RigidMath.Normalize(_at[i] - _at[i - 1]);
                var off = _at[i - 1] + RigidMath.Scale(RigidMath.Rotate(frame, bends[i]), lengths[i]) - _at[i];
                int held = Math.Max(0, 2 - (i - free));
                off = RigidMath.Scale(off, bend * held switch { 2 => 1, 1 => .2f, _ => 1 / 6f });
                _at[i] += off;
                if (held < 2) _at[i - 1] -= RigidMath.Scale(off, 2);
                if (held < 1) _at[i - 2] += off;
                if (way == default) continue;
                frame = RigidMath.Normalize(RigidMath.Multiply(RigidMath.Arc(before, way), frame));
                before = way;
            }
        }

        for (int pass = 0; pass < 2; pass++)
        {
            Hang(free, end);
            for (int i = free; i < end; i++) _at[i] = _contacts.Clear(i, _start[i], _at[i], colliders, out _);
        }
        // What is still too long or short, from the root outward.
        for (int i = free; i < end; i++)
        {
            var way = RigidMath.Normalize(_at[i] - _at[i - 1]);
            if (way == default) way = RigidMath.Rotate(turn, bends[first + 1]);
            _at[i] = _contacts.Clear(i, _start[i], _at[i - 1] + RigidMath.Scale(way, lengths[i]), colliders, out _);
        }

        for (int i = first; i < end; i++)
        {
            var speed = RigidMath.Scale(_at[i] - _start[i], 1 / h);
            float fast = RigidMath.Dot(speed, speed);
            _speed[i] = fast > MaxSpeed * MaxSpeed ? RigidMath.Scale(speed, MaxSpeed / MathF.Sqrt(fast)) : speed;
        }

        Vector3 Style(int i) => t == 1 ? _to[i] : _from[i] + RigidMath.Scale(_to[i] - _from[i], t);
    }

    // Bring all pieces of a hair to their length at once. The pull in each depends only on its two neighbors, so one sweep
    // down and one up solve it exactly for small changes, however many pieces there are.
    private void Hang(int free, int end)
    {
        var lengths = Design.Lengths;
        float before = 0, link = 0;
        for (int i = free; i <= end; i++)
        {
            // Sums up the piece above, now that the one below it is known.
            var (way, length) = (Vector3.Zero, 0f);
            if (i < end)
            {
                way = _at[i] - _at[i - 1];
                length = RigidMath.Length(way);
                way = _way[i] = length > 1e-9f ? RigidMath.Scale(way, 1 / length) : default;
            }
            if (i > free)
            {
                int k = i - 1;
                // The point above a piece moves too, except the last fixed one.
                float next = i < end ? -RigidMath.Dot(_way[k], way) : 0, pivot = 1 / ((k == free ? 1 : 2 - link * _left[k - 1]) + 1e-6f);
                _push[k] = (before - (k == free ? 0 : link * _push[k - 1])) * pivot;
                _left[k] = next * pivot;
                link = next;
            }
            if (i < end) before = length - lengths[i];
        }
        for (int i = end - 2; i >= free; i--) _push[i] -= _left[i] * _push[i + 1];
        for (int i = free; i < end; i++)
        {
            _at[i] -= RigidMath.Scale(_way[i], _push[i]);
            if (i + 1 < end) _at[i] += RigidMath.Scale(_way[i + 1], _push[i + 1]);
        }
    }

    // The air around each point, once per tick. Small eddies let the hairs blow apart.
    private void Blow(WindField? wind)
    {
        if (wind is null || wind.Velocity == Vector2.Zero)
        {
            Array.Clear(_air);
            return;
        }
        var eddies = wind with { GustSize = wind.GustSize / 16 };
        for (int i = 0; i < _air.Length; i++)
        {
            var air = wind.At(_at[i]);
            float side = .7f * (eddies.Gust(_at[i]) - .5f), up = .4f * (eddies.Gust(_at[i] + new Vector3(37.7f, 0, 11.3f)) - .5f);
            _air[i] = air + new Vector3(-air.Z * side, RigidMath.Length(air) * up, air.X * side);
        }
    }
}
