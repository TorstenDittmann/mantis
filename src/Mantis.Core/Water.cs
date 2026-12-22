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
    public WaterWaves? Waves { get; }
    public WaterBed? Bed { get; }
    public IReadOnlyList<River> Rivers { get; }

    /// <summary>Ripples and wakes around their focus, or null for none.</summary>
    public WaterRipples? Ripples { get; init; }

    /// <summary>Rest height of the sea. Set it before <see cref="Step"/> to move the tide.</summary>
    public float Level
    {
        get;
        set => field = float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    public long Tick { get; private set; }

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
        TideVelocity = (Level - _settled) * 60;
        _previousLevel = _settled;
        _settled = Level;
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
        if (HasSea)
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
            if (!river.Sample(x, z, out float height, out var current, out float rough)) continue;
            river.Path.Find(x, z, out var at);
            if (found && height <= sample.Height)
            {
                // The sea has flooded the river. The same water still flows out, slower in the deeper bed, up to the river's end.
                float share = Math.Clamp((sample.Depth + height - sample.Height) / sample.Depth, 0, 1) * Math.Clamp((river.Path.Length - at.Along) / 10, 0, 1);
                sample = sample with { Current = sample.Current + new Vector3(current.X * share, 0, current.Y * share) };
                continue;
            }
            float slope = MathF.Max(at.Slope, 0), across = MathF.Abs(at.Side) / (river.Path.Width / 2);
            // The surface falls with the path, and the water follows it down.
            var normal = RigidMath.Normalize(new Vector3(at.Direction.X * slope, 1, at.Direction.Y * slope));
            float along = current.X * at.Direction.X + current.Y * at.Direction.Y;
            sample = new(height, normal, new(current.X, -along * slope, current.Y), default,
                river.Path.Depth * (1 - across * across) - river.Freeboard, rough);
            found = true;
        }
        return found;
    }

    // Nothing touches the sea above this height.
    internal float Highest => Rivers.Count > 0 ? float.PositiveInfinity
        : Level + (Waves?.Reach ?? 0) + (Ripples != null ? WaterRipples.Limit : 0);

    private const uint Magic = 0x3157574D; // "MWW1"

    /// <summary>Save the tick, the tide and the ripples. The rest comes from the constructor.</summary>
    public byte[] Save()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(Magic);
            writer.Write(Tick);
            writer.Write(Level);
            writer.Write(_settled);
            writer.Write(_previousLevel);
            writer.Write(TideVelocity);
            writer.Write(Ripples != null);
            Ripples?.Write(writer);
        }
        return stream.ToArray();
    }

    /// <summary>Continue from a save of water that was built the same way.</summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        using var reader = new BinaryReader(new MemoryStream(save.ToArray()));
        try
        {
            if (reader.ReadUInt32() != Magic) throw new InvalidDataException("This is not a water save.");
            long tick = reader.ReadInt64();
            float level = reader.ReadSingle(), settled = reader.ReadSingle(), previous = reader.ReadSingle(), tide = reader.ReadSingle();
            if (tick < 0 || !float.IsFinite(level) || !float.IsFinite(settled) || !float.IsFinite(previous) || !float.IsFinite(tide))
                throw new InvalidDataException("The water save is damaged.");
            if (reader.ReadBoolean() != (Ripples != null)) throw new InvalidDataException("The save belongs to water with other ripples.");
            Ripples?.Read(reader);
            (Tick, Level, _settled, _previousLevel, TideVelocity) = (tick, level, settled, previous, tide);
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("The water save is damaged.", e);
        }
    }

    /// <summary>FNV-1a over the tick, the tide and the ripples.</summary>
    public ulong Digest()
    {
        ulong hash = 14695981039346656037;
        foreach (byte b in Save()) hash = (hash ^ b) * 1099511628211;
        return hash;
    }
}
