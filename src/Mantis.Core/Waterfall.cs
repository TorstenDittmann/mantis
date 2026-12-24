using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// Water that pours over a level lip into lower water. The flow follows from how high the upper water stands over the lip,
/// and every part of the sheet falls with the speed at which it left, so opening a <see cref="Gate"/> sends a front down
/// and closing it lets the last water fall. Water with an <see cref="Water.Area"/> sinks as it drains and rises as it
/// fills. Make one with <see cref="Water.PourInto"/>. The lower water advances and saves it.
/// </summary>
public sealed class Waterfall
{
    /// <summary>Water may fall this many ticks, which is about 80 units.</summary>
    internal const int Longest = History - 8;
    // The sheet is a row of columns. Each remembers how much water stood over the lip in the latest ticks.
    internal const int Columns = 9;
    private const int History = 256;
    private const float Tick = Physics3D.TickSeconds;

    private readonly float[] _heads = new float[History * Columns];
    // Speed that a river brings to the lip.
    private readonly float[] _approach = new float[Columns];
    private readonly River? _river;
    private long _tick, _landed;
    // Follow from the state above: middle of the splash, half its width, the current it drives and how far that reaches.
    private Vector2 _middle;
    private float _surface, _push, _reach;

    internal Waterfall(Water upper, Water lower, Vector3 left, Vector3 right, float gate)
    {
        if (!Physics3D.Finite(left) || !Physics3D.Finite(right)) throw new ArgumentException("Expected finite ends of the lip.");
        if (MathF.Abs(left.Y - right.Y) > .001f) throw new ArgumentException("The lip has to be level.", nameof(right));
        var along = new Vector3(right.X - left.X, 0, right.Z - left.Z);
        Width = Length(along);
        if (!(Width >= .05f)) throw new ArgumentException("Expected a lip at least 0.05 wide.", nameof(right));
        (Upper, Lower, Left, Right, Gate) = (upper, lower, left, right, gate);
        Across = Scale(along, 1 / Width);
        Outward = new(Across.Z, 0, -Across.X);
        var middle = Scale(left + right, .5f);
        foreach (var river in upper.Rivers)
        {
            var end = river.Path.Points[^1] - middle;
            if (end.X * end.X + end.Z * end.Z < river.HalfWidth * river.HalfWidth) _river = river;
        }
        for (int c = 0; c < Columns; c++)
        {
            var at = Upstream(c);
            if (upper.Rest(at.X, at.Z, waves: false, out var here)) _approach[c] = MathF.Max(0, Dot(here.Current, Outward));
        }
        if (!lower.Under(this, middle.X + Outward.X * .1f, middle.Z + Outward.Z * .1f, out _surface) || _surface > left.Y)
            throw new ArgumentException("There is no lower water under the lip.", nameof(lower));
        if (left.Y - _surface > .5f * 9.81f * Longest * Longest * Tick * Tick) throw new ArgumentException("The water falls too far.", nameof(left));
        // It has always been running.
        for (int row = 0; row < History; row++) Launch(row);
        Settle();
        _landed = _tick - FallTicks;
    }

    public Water Upper { get; }
    public Water Lower { get; }
    /// <summary>The ends of the lip, as someone sees them who looks downstream.</summary>
    public Vector3 Left { get; }
    public Vector3 Right { get; }
    public float Width { get; }
    /// <summary>Unit vector along the lip from left to right.</summary>
    public Vector3 Across { get; }
    /// <summary>Unit vector in which the water leaves.</summary>
    public Vector3 Outward { get; }

    /// <summary>How far a sluice at the lip is open, from 0 to 1. Set it before the lower water steps.</summary>
    public float Gate
    {
        get;
        set => field = value is >= 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Expected 0 to 1.");
    }

    /// <summary>Volume that leaves the lip per second.</summary>
    public float Flow => FlowOf(_tick);
    /// <summary>Volume that arrives below per second. It follows <see cref="Flow"/> later by the time of the fall.</summary>
    public float Landing => FlowOf(_landed);
    /// <summary>Height of the lower water where the sheet meets it.</summary>
    public float Surface => _surface;
    /// <summary>The middle of the line where the sheet meets the lower water.</summary>
    public Vector3 Foot => new(_middle.X, _surface, _middle.Y);
    /// <summary>Vertical speed of the water when it lands.</summary>
    public float ImpactSpeed => 9.81f * FallSeconds;

    internal float FallSeconds { get; private set; }
    internal int FallTicks => (int)(FallSeconds / Tick);
    /// <summary>How far from the foot the water churns.</summary>
    internal float Reach => _reach;
    /// <summary>From 0 to 1, how hard the pool boils.</summary>
    internal float Churn => Math.Clamp(_push * .5f, 0, 1);

    /// <summary>Whether a lake pours here, and not a river.</summary>
    internal bool OfLake => _river == null;

    internal bool Drains(River river, float x, float z) =>
        river == _river && (x - Left.X) * Outward.X + (z - Left.Z) * Outward.Z > 0;

    // Just beyond the lip, where a lake has ended and a coarse bed map may not know it.
    internal bool Past(float x, float z)
    {
        float over = (x - Left.X) * Outward.X + (z - Left.Z) * Outward.Z, along = (x - Left.X) * Across.X + (z - Left.Z) * Across.Z;
        return over > 0 && over < 6 && along > -PastSide && along < Width + PastSide;
    }

    internal const float PastSide = 2;

    private Vector3 Upstream(int column)
    {
        float s = (column + .5f) / Columns * Width;
        return Left + Scale(Across, s) - Scale(Outward, .5f);
    }

    // The speed of critical flow over a broad crest, two thirds of the head deep, or that of a faster river.
    private float Speed(int column, float head) => MathF.Max(MathF.Sqrt(2f / 3 * 9.81f * head), head > 0 ? _approach[column] : 0);

    private float FlowOf(long tick)
    {
        int row = (int)(tick & History - 1) * Columns;
        float sum = 0;
        for (int c = 0; c < Columns; c++)
        {
            float head = _heads[row + c];
            sum += 2f / 3 * head * Speed(c, head);
        }
        return sum * Width / Columns;
    }

    private void Launch(int row)
    {
        for (int c = 0; c < Columns; c++)
        {
            var at = Upstream(c);
            float head = 0;
            if (Upper.Rest(at.X, at.Z, waves: false, out var here))
            {
                // The banks of a river leave less water at its sides.
                head = MathF.Max(0, MathF.Min(here.Height - Left.Y, here.Depth)) * Gate;
                float back = _surface - Left.Y;
                // Lower water that stands over the lip holds the flow back.
                if (back > 0 && head > 0) head *= MathF.Sqrt(MathF.Max(0, 1 - back / head * (back / head)));
            }
            _heads[row * Columns + c] = head;
        }
    }

    internal void Step()
    {
        _tick++;
        int row = (int)(_tick & History - 1);
        Launch(row);
        float volume = FlowOf(_tick) * Tick;
        // A small pool cannot fall below its lip in one tick.
        float most = 0;
        for (int c = 0; c < Columns; c++) most = MathF.Max(most, _heads[row * Columns + c]);
        if (volume > .5f * most * Upper.Area)
        {
            float less = .5f * most * Upper.Area / volume;
            for (int c = 0; c < Columns; c++) _heads[row * Columns + c] *= less;
            volume = FlowOf(_tick) * Tick;
        }
        Upper.Exchange(-volume);
        // Falls that grow shorter let several ticks of water arrive at once, and longer ones none.
        while (_landed < _tick - FallTicks) Lower.Exchange(FlowOf(++_landed) * Tick);
        Settle();
        if (Lower.Ripples is not { } ripples || _push <= .02f) return;
        for (int i = 0; i < 6; i++)
        {
            // Lumps of water strike all along the foot. Pushing up as often as down keeps the level.
            float s = Hash(_tick * 6 + i, 0) - .5f, out1 = Hash(_tick * 6 + i, 1) - .3f, sign = (i & 1) == 0 ? 1 : -.8f;
            float x = _middle.X + Across.X * s * Width + Outward.X * out1 * .5f * _reach, z = _middle.Y + Across.Z * s * Width + Outward.Z * out1 * .5f * _reach;
            if (ripples.Holds(x, z)) ripples.Splash(new(x, z), .25f + .15f * _reach, sign * .05f * _push);
        }
    }

    private static float Hash(long n, uint lane)
    {
        uint h = (uint)n * 0x9E3779B1u + lane * 0x85EBCA77u;
        h = (h ^ h >> 15) * 0xC2B2AE3Du;
        h = (h ^ h >> 13) * 0x27D4EB2Fu;
        return ((h ^ h >> 16) >> 8) * (1f / 16777216);
    }

    // Everything that follows from the heads and the lower level.
    private void Settle()
    {
        int middle = Columns / 2;
        float head = Head(middle, _landed), speed = Speed(middle, head);
        var lip = Scale(Left + Right, .5f);
        FallSeconds = 0;
        // The surface of a river below depends on where the water lands, and that on how long it falls.
        for (int i = 0; i < 3; i++)
        {
            float far = speed * FallSeconds + .1f;
            _middle = new(lip.X + Outward.X * far, lip.Z + Outward.Z * far);
            if (Lower.Under(this, _middle.X, _middle.Y, out float surface)) _surface = surface;
            FallSeconds = MathF.Min(MathF.Sqrt(2 * MathF.Max(Left.Y - _surface, 0) / 9.81f), Longest * Tick);
        }
        float each = FlowOf(_landed) / Width;
        // Momentum of the sheet per width, which spreads over the pool.
        _push = MathF.Min(MathF.Sqrt(each * MathF.Max(ImpactSpeed, speed)) * .55f, 3);
        _reach = .5f + .6f * MathF.Sqrt(each * MathF.Max(ImpactSpeed, .1f));
    }

    // Head at the lip when the water of a tick left.
    private float Head(int column, long tick) => _heads[(int)(tick & History - 1) * Columns + column];

    /// <summary>
    /// The sheet at a place across the lip, from 0 at the left to 1, that left the lip some seconds ago. Thickness is zero
    /// where no water falls. Use it to place spray or sound.
    /// </summary>
    /// <param name="blend">Position between the previous tick (0) and the current one (1).</param>
    public void Sheet(float across, float seconds, float blend, out Vector3 position, out Vector3 velocity, out float thickness)
    {
        float ago = Math.Clamp(seconds / Tick + 1 - blend, 0, History - 2);
        int whole = (int)ago;
        float part = ago - whole, u = Math.Clamp(across * Columns - .5f, 0, Columns - 1);
        int c = Math.Min((int)u, Columns - 2);
        float side = u - c;
        float a = Mix(Head(c, _tick - whole), Head(c, _tick - whole - 1), part), b = Mix(Head(c + 1, _tick - whole), Head(c + 1, _tick - whole - 1), part);
        float head = Mix(a, b, side), speed = Mix(Speed(c, a), Speed(c + 1, b), side);
        velocity = Scale(Outward, speed) - new Vector3(0, 9.81f * seconds, 0);
        // It draws itself thin as it speeds up.
        thickness = head <= 0 ? 0 : 2f / 3 * head * speed / MathF.Max(Length(velocity), .01f);
        position = Left + Scale(Across, across * Width) + Scale(Outward, speed * seconds) + new Vector3(0, head / 3 - .5f * 9.81f * seconds * seconds, 0);

        static float Mix(float a, float b, float t) => a + t * (b - a);
    }

    /// <summary>The falling water at a point, or false outside the sheet.</summary>
    public bool Sample(Vector3 point, out Vector3 velocity, out float thickness) => Meets(point, 0, out velocity, out thickness);

    // The sheet within a distance of a point.
    internal bool Meets(Vector3 point, float distance, out Vector3 velocity, out float thickness)
    {
        (velocity, thickness) = (default, 0);
        var d = point - Left;
        float across = Dot(d, Across), below = Left.Y - point.Y;
        if (across < 0 || across > Width || below < 0 || point.Y < _surface - .1f) return false;
        Sheet(across / Width, MathF.Sqrt(2 * below / 9.81f), 1, out var at, out velocity, out thickness);
        return thickness > 0 && MathF.Abs(Dot(point - at, Outward)) <= .5f * thickness + distance;
    }

    /// <summary>The push of the sheet on a box: a force at a point, both zero when it misses.</summary>
    internal Vector3 Push(Vector3 min, Vector3 max, Vector3 velocity, float density, float inverseMass, out Vector3 point)
    {
        point = default;
        if (min.Y > Left.Y || max.Y < _surface) return default;
        var center = Scale(min + max, .5f);
        var half = Scale(max - min, .5f);
        float deep = MathF.Abs(Outward.X) * half.X + MathF.Abs(Outward.Z) * half.Z, wide = MathF.Abs(Across.X) * half.X + MathF.Abs(Across.Z) * half.Z;
        float s = Dot(center - Left, Across), low = MathF.Max(s - wide, 0), high = MathF.Min(s + wide, Width);
        if (low >= high) return default;
        var top = Left + Scale(Across, .5f * (low + high)) + Scale(Outward, Dot(center - Left, Outward));
        top.Y = MathF.Min(max.Y, Left.Y);
        if (!Meets(top, deep, out var falling, out float thickness)) return default;
        // The momentum that the caught water loses, solved for the speed that the body has afterwards.
        float mass = density * thickness * (high - low) * Length(falling);
        point = top;
        return Scale(falling - velocity, mass / (1 + mass * Tick * inverseMass));
    }

    /// <summary>The boil around the foot: the water rises in front of it, spreads and pulls down where the sheet dives.</summary>
    internal void Stir(float x, float z, ref WaterSample sample)
    {
        if (_push <= .001f || sample.Height > Left.Y) return;
        float dx = x - _middle.X, dz = z - _middle.Y;
        float s = dx * Across.X + dz * Across.Z, u = dx * Outward.X + dz * Outward.Z, side = s - Math.Clamp(s, -.5f * Width, .5f * Width);
        float square = (side * side + u * u) / (_reach * _reach);
        if (square >= 16) return;
        float fade = 1 - square / 16, near = 1 / (1 + square) * fade * fade;
        float spread = 2 * _push * near / _reach;
        var current = Scale(Across, side * spread) + Scale(Outward, u * spread);
        current.Y = -.6f * _push * near * near;
        sample = sample with { Current = sample.Current + current, Rough = MathF.Max(sample.Rough, Math.Clamp(_push * near * 1.5f, 0, 1)) };
    }

    internal void Write(BinaryWriter writer)
    {
        writer.Write(Gate);
        writer.Write(_tick);
        writer.Write(_landed);
        writer.Write(_surface);
        foreach (float head in _heads) writer.Write(head);
    }

    internal Action Read(BinaryReader reader)
    {
        float gate = reader.ReadSingle();
        long tick = reader.ReadInt64(), landed = reader.ReadInt64();
        float surface = reader.ReadSingle();
        var heads = new float[_heads.Length];
        for (int i = 0; i < heads.Length; i++) heads[i] = reader.ReadSingle();
        if (!(gate is >= 0 and <= 1) || tick < 0 || landed > tick || landed < tick - History || !float.IsFinite(surface) || !heads.All(h => h >= 0 && float.IsFinite(h)))
            throw new InvalidDataException("The water save is damaged.");
        return () =>
        {
            (Gate, _tick, _landed, _surface) = (gate, tick, landed, surface);
            heads.CopyTo(_heads, 0);
            Settle();
        };
    }
}
