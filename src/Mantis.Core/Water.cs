using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// The water at a point. Height is the surface and Normal its slope. Current is the drift of the water with the
/// change of the tide, and Wave the circling motion in passing waves, both at the surface. Depth reaches down to the
/// ground, and is infinite where the water does not know it. Rough is the share of broken, white water in a river.
/// </summary>
public readonly record struct WaterSample(float Height, Vector3 Normal, Vector3 Current, Vector3 Wave, float Depth, float Rough)
{
    public Vector3 Velocity => Current + Wave;
}

/// <summary>
/// The water of a level: a sea with waves and a tide, rivers, and ripples around an area of interest. Gameplay,
/// <see cref="Buoyancy"/> and the drawn surface all read this one description, so a boat floats on the wave that the
/// player sees. Advance it once per tick. The same inputs give the same bits on every runtime.
/// </summary>
public sealed class Water
{
    // The level at the end of the latest step and of the one before.
    private float _settled, _previousLevel;
    private readonly Func<double, double, double>? _depth;
    // Water that arrived or left and has not moved the level yet, as a height.
    private double _owed;
    private readonly List<Waterfall> _falls = [], _drains = [];

    /// <param name="level">Rest height of the sea, or null for rivers alone.</param>
    /// <param name="waves">Waves on the sea, or null for a lake.</param>
    /// <param name="bed">Ground under the sea. Waves become smaller over shallow ground and end at the shore.</param>
    /// <param name="rivers">Rivers. Where one meets the sea or another river, the higher surface counts, and the current goes on below.</param>
    public Water(float? level = null, WaterWaves? waves = null, WaterBed? bed = null, params ReadOnlySpan<River> rivers)
    {
        if (level is { } l && !float.IsFinite(l)) throw new ArgumentOutOfRangeException(nameof(level));
        if (level == null && (waves != null || bed != null)) throw new ArgumentException("Waves and a bed belong to a sea. Give it a level.");
        HasSea = level != null;
        (Waves, Bed, Rivers) = (waves, bed, Array.AsReadOnly(rivers.ToArray()));
        Level = _settled = _previousLevel = level ?? 0;
        if (bed != null) _depth = (x, z) => Level - bed.Exact(x, z);
    }

    public bool HasSea { get; }
    /// <summary>Waves on the sea, or null for a lake. Give it waves of the same length and direction to let them grow or fall without a jump.</summary>
    public WaterWaves? Waves { get; set; }
    public WaterBed? Bed { get; }
    public IReadOnlyList<River> Rivers { get; }

    /// <summary>Waterfalls that land in this water.</summary>
    public IReadOnlyList<Waterfall> Falls => _falls;
    // Without the allocation of an enumerator behind an interface.
    internal List<Waterfall> FallList => _falls;

    /// <summary>
    /// Surface area of a closed lake, pool or lock. Water that falls in or drains out then moves <see cref="Level"/>.
    /// It is infinite for a sea, whose level only you move.
    /// </summary>
    public float Area { get; init => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = float.PositiveInfinity;

    /// <summary>
    /// Let this water pour over a level lip into lower water, or into the sea below its own river. Step the upper water
    /// first. The lower one advances, saves and digests the fall.
    /// </summary>
    /// <param name="lower">Water under the lip.</param>
    /// <param name="left">End of the lip on the left of someone who looks downstream. For a river, end its path here.</param>
    /// <param name="right">The other end, at the same height.</param>
    /// <param name="gate">How far a sluice is open, from 0 to 1.</param>
    public Waterfall PourInto(Water lower, Vector3 left, Vector3 right, float gate = 1)
    {
        ArgumentNullException.ThrowIfNull(lower);
        var fall = new Waterfall(this, lower, left, right, gate);
        _drains.Add(fall);
        lower._falls.Add(fall);
        return fall;
    }

    // Volume that enters, or leaves when negative. It shows from the next step on.
    internal void Exchange(float volume)
    {
        if (HasSea && float.IsFinite(Area)) _owed += (double)volume / Area;
    }

    // The surface below a waterfall.
    internal bool Under(Waterfall fall, float x, float z, out float height)
    {
        height = float.NegativeInfinity;
        if (HasSea && (Bed is not { } bed || bed.Height(x, z) < _settled)) height = _settled;
        foreach (var river in Rivers)
            if (!fall.Drains(river, x, z) && river.Sample(x, z, out float at, out _, out _)) height = MathF.Max(height, at);
        return height > float.NegativeInfinity;
    }

    // A lake ends at the lip over which it pours. The sea under a waterfall of its own river does not.
    private bool Ended(float x, float z)
    {
        foreach (var fall in _drains)
            if (fall.OfLake && fall.Past(x, z)) return true;
        return false;
    }

    internal List<Waterfall> Drains => _drains;

    private bool Drained(River river, float x, float z)
    {
        foreach (var fall in _drains)
            if (fall.Drains(river, x, z)) return true;
        return false;
    }

    /// <summary>Ripples and wakes around their focus, or null for none.</summary>
    public WaterRipples? Ripples { get; init; }

    /// <summary>Rest height of the sea. Set it before <see cref="Step"/> to move the tide.</summary>
    public float Level
    {
        get;
        set => field = float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Ticks that the waves have run. Two waters with the same waves and the same tick have their crests at the same places.</summary>
    public long Tick { get; set; }

    /// <summary>Time that the waves have run.</summary>
    public double Seconds => Tick * (1.0 / 60);

    /// <summary>Speed of the tide in the latest tick, positive when it rises.</summary>
    public float TideVelocity { get; private set; }

    /// <summary>The level between the previous tick (0) and the current one (1).</summary>
    public float LevelAt(float blend) => _previousLevel + blend * (_settled - _previousLevel);

    /// <summary>Advance the waves, the tide and the ripples by one tick of 1/60 second.</summary>
    public void Step()
    {
        Tick++;
        if (_owed != 0)
        {
            // Keep what the level is too coarse to show.
            float before = Level;
            Level = (float)(Level + _owed);
            _owed -= (double)Level - before;
        }
        TideVelocity = (Level - _settled) * 60;
        _previousLevel = _settled;
        _settled = Level;
        foreach (var fall in _falls) fall.Step();
        Ripples?.Step(this);
    }

    /// <summary>The surface at a point, or false on dry ground.</summary>
    public bool Sample(float x, float z, out WaterSample sample)
    {
        bool found = Rest(x, z, waves: true, out sample);
        if (found && Ripples is { } ripples && ripples.Sample(x, z, out float height, out var slope, out float speed))
        {
            var n = sample.Normal;
            sample = sample with
            {
                Height = sample.Height + height,
                Normal = RigidMath.Normalize(new Vector3(n.X - slope.X * n.Y, n.Y, n.Z - slope.Y * n.Y)),
                Wave = sample.Wave with { Y = sample.Wave.Y + speed },
                Depth = sample.Depth + height
            };
        }
        return found;
    }

    // The surface without ripples, which are measured from it.
    internal bool Rest(float x, float z, bool waves, out WaterSample sample)
    {
        sample = default;
        bool found = false;
        if (HasSea && !Ended(x, z))
        {
            double offset = 0;
            Vector3 normal = Vector3.UnitY, velocity = default;
            float ground = Bed is { } bed ? bed.Height(x, z) : float.NegativeInfinity;
            if (waves && Waves is { } w) w.Sample(x, z, Seconds, _depth, out offset, out normal, out velocity);
            float height = (float)(Level + offset);
            if (height > ground)
            {
                sample = new(height, normal, new(0, TideVelocity, 0), velocity, height - ground, 0);
                found = true;
            }
        }
        foreach (var river in Rivers)
        {
            if (!river.Sample(x, z, out float height, out var current, out float rough) || Drained(river, x, z)) continue;
            river.Path.Find(x, z, out var at);
            if (found && height <= sample.Height)
            {
                // The sea has flooded the river. The same water still flows out, slower in the deeper bed, up to the river's end.
                float share = Math.Clamp((sample.Depth + height - sample.Height) / sample.Depth, 0, 1) * Math.Clamp((river.Path.Length - at.Along) / 10, 0, 1);
                sample = sample with { Current = sample.Current + new Vector3(current.X * share, 0, current.Y * share) };
                continue;
            }
            float slope = MathF.Max(at.Slope, 0), across = MathF.Abs(at.Side) / (at.Width / 2);
            // The surface falls with the path, and the water follows it down.
            var normal = RigidMath.Normalize(new Vector3(at.Direction.X * slope, 1, at.Direction.Y * slope));
            float along = current.X * at.Direction.X + current.Y * at.Direction.Y;
            sample = new(height, normal, new(current.X, -along * slope, current.Y), default,
                river.Path.Depth * (1 - across * across) - river.Freeboard, rough);
            found = true;
        }
        if (found)
            foreach (var fall in _falls) fall.Stir(x, z, ref sample);
        return found;
    }

    // Nothing touches the sea above this height.
    internal float Highest => Rivers.Count > 0 ? float.PositiveInfinity
        : Level + (Waves?.Reach ?? 0) + (Ripples != null ? WaterRipples.Limit : 0);

    // The second form adds waterfalls and what a closed lake is owed. Water without either keeps the first.
    private const uint Magic = 0x3157574D, FallsMagic = 0x3257574D; // "MWW1" and "MWW2"

    /// <summary>Save the tick, the tide, the ripples and the waterfalls that land here. The rest comes from the constructor.</summary>
    public byte[] Save()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
        {
            bool falls = _falls.Count > 0 || float.IsFinite(Area);
            writer.Write(falls ? FallsMagic : Magic);
            writer.Write(Tick);
            writer.Write(Level);
            writer.Write(_settled);
            writer.Write(_previousLevel);
            writer.Write(TideVelocity);
            writer.Write(Ripples != null);
            Ripples?.Write(writer);
            if (falls)
            {
                writer.Write(_owed);
                writer.Write(_falls.Count);
                foreach (var fall in _falls) fall.Write(writer);
            }
        }
        return stream.ToArray();
    }

    /// <summary>Continue from a save of water that was built the same way.</summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        using var reader = new BinaryReader(new MemoryStream(save.ToArray()));
        try
        {
            uint magic = reader.ReadUInt32();
            if (magic is not (Magic or FallsMagic)) throw new InvalidDataException("This is not a water save.");
            long tick = reader.ReadInt64();
            float level = reader.ReadSingle(), settled = reader.ReadSingle(), previous = reader.ReadSingle(), tide = reader.ReadSingle();
            if (tick < 0 || !float.IsFinite(level) || !float.IsFinite(settled) || !float.IsFinite(previous) || !float.IsFinite(tide))
                throw new InvalidDataException("The water save is damaged.");
            if (reader.ReadBoolean() != (Ripples != null)) throw new InvalidDataException("The save belongs to water with other ripples.");
            Ripples?.Read(reader);
            double owed = magic == FallsMagic ? reader.ReadDouble() : 0;
            if (!double.IsFinite(owed)) throw new InvalidDataException("The water save is damaged.");
            if ((magic == FallsMagic ? reader.ReadInt32() : 0) != _falls.Count) throw new InvalidDataException("The save belongs to water with other waterfalls.");
            var falls = new Action[_falls.Count];
            for (int i = 0; i < falls.Length; i++) falls[i] = _falls[i].Read(reader);
            (Tick, Level, _settled, _previousLevel, TideVelocity, _owed) = (tick, level, settled, previous, tide, owed);
            foreach (var apply in falls) apply();
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("The water save is damaged.", e);
        }
    }

    /// <summary>FNV-1a over everything that <see cref="Save"/> holds.</summary>
    public ulong Digest() => Fnv.Of(Save());
}
