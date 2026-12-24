using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// A place where water passes into a hull, between two of its compartments or out again: a hole, a hatch, a door or a
/// stretch of the rim of an open boat.
/// </summary>
/// <param name="Place">Middle of the opening in the frame of the body.</param>
/// <param name="Area">Its area. Half a square decimeter is .005.</param>
/// <param name="Compartment">Index of the compartment it leads into.</param>
/// <param name="Other">Index of the compartment on its other side, or <see cref="Outside"/>.</param>
public readonly record struct HullOpening(Vector3 Place, float Area, int Compartment = 0, int Other = HullOpening.Outside)
{
    public const int Outside = -1;
}

/// <summary>
/// The water inside a floating body. It runs through openings from the higher side to the lower one, lies level however
/// the body turns, and weighs down the side where it gathers. A body that takes on more than it can carry sinks, and one
/// that is pumped dry rises. Made with <see cref="Buoyancy.AddHull"/>, whose step advances it.
/// </summary>
public sealed class FloodedHull
{
    private readonly RigidPart[] _parts;
    private readonly List<HullOpening> _openings = [];
    private float[] _volumes, _before;
    private readonly float[] _levels;

    internal FloodedHull(int body, ReadOnlySpan<ConvexHull> compartments, ReadOnlySpan<HullOpening> openings)
    {
        if (compartments.IsEmpty) throw new ArgumentException("A hull needs a compartment.", nameof(compartments));
        Body = body;
        _parts = new RigidPart[compartments.Length];
        for (int i = 0; i < _parts.Length; i++)
        {
            ArgumentNullException.ThrowIfNull(compartments[i]);
            _parts[i] = new() { Shape = RigidShape.Convex(compartments[i]), Body = body, LocalPosition = default, LocalRotation = Quaternion.Identity };
            Capacity += compartments[i].Volume;
        }
        (_volumes, _before, _levels) = (new float[_parts.Length], new float[_parts.Length], new float[_parts.Length]);
        foreach (var opening in openings) Open(opening);
    }

    public int Body { get; }
    public int Compartments => _parts.Length;
    public IReadOnlyList<HullOpening> Openings => _openings;

    /// <summary>Volume of all compartments.</summary>
    public float Capacity { get; }
    /// <summary>Volume of the water in all compartments.</summary>
    public float Volume
    {
        get
        {
            float sum = 0;
            foreach (float volume in _volumes) sum += volume;
            return sum;
        }
    }

    /// <summary>Volume that came in from outside per second in the latest tick, negative while the hull drains.</summary>
    public float Inflow { get; private set; }

    /// <summary>The space of a compartment in the frame of the body.</summary>
    public ConvexHull Space(int compartment) => _parts[compartment].Shape.Hull!;
    public float VolumeIn(int compartment) => _volumes[compartment];
    /// <summary>Height of the water in a compartment in the latest tick, or of its lowest point while it is dry.</summary>
    public float LevelIn(int compartment) => _levels[compartment];

    /// <summary>Add an opening, such as the hole that a rock tears. Returns its index.</summary>
    public int Open(HullOpening opening)
    {
        if (!Physics3D.Finite(opening.Place) || !(opening.Area > 0) || !float.IsFinite(opening.Area)) throw new ArgumentException("Expected a finite opening with a positive area.");
        if ((uint)opening.Compartment >= (uint)_parts.Length || opening.Other < HullOpening.Outside || opening.Other >= _parts.Length || opening.Other == opening.Compartment)
            throw new ArgumentException("The opening leads to a compartment that the hull does not have.");
        _openings.Add(opening);
        return _openings.Count - 1;
    }

    /// <summary>Close an opening. Those after it move up by one index.</summary>
    public void Close(int index) => _openings.RemoveAt(index);

    /// <summary>Add water to a compartment, or bail it out with a negative volume. Returns the volume that moved.</summary>
    public float Pour(int compartment, float volume)
    {
        if (!float.IsFinite(volume)) throw new ArgumentOutOfRangeException(nameof(volume));
        float before = _volumes[compartment];
        _volumes[compartment] = Math.Clamp(before + volume, 0, Space(compartment).Volume);
        return _volumes[compartment] - before;
    }

    internal RigidPart Part(int compartment) => _parts[compartment];

    internal void Place(Vector3 center, Quaternion rotation, Vector3 localCenter)
    {
        // Compartments are given around the origin of the body, and parts are posed around its center of mass.
        for (int i = 0; i < _parts.Length; i++)
        {
            _parts[i].Pose(center - Rotate(rotation, localCenter), rotation);
            _levels[i] = RigidWorld.LevelOf(_parts[i], _volumes[i], out _);
        }
    }

    // Move the water of one tick. Returns whether any did.
    internal bool Run(Water water, Vector3 origin, Quaternion rotation)
    {
        _volumes.CopyTo(_before, 0);
        float inflow = 0;
        bool moved = false;
        foreach (var opening in _openings)
        {
            var at = origin + Rotate(rotation, opening.Place);
            int a = opening.Compartment, b = opening.Other;
            float inside = Height(a), other = b >= 0 ? Height(b) : water.Sample(at.X, at.Z, out var sample) ? sample.Height : float.NegativeInfinity;
            // Positive into the compartment.
            float sign = other > inside ? 1 : -1, high = MathF.Max(inside, other), low = MathF.Min(inside, other);
            float radius = MathF.Sqrt(opening.Area / MathF.PI), sill = at.Y - radius;
            if (!(high > sill) || high == low) continue;
            float wet = MathF.Min((high - sill) / (2 * radius), 1);
            // Torricelli's law with the contraction of the jet behind a sharp edge.
            float volume = .6f * opening.Area * wet * MathF.Sqrt(2 * 9.81f * (high - MathF.Max(low, sill))) * Physics3D.TickSeconds;
            // Never pass the level on the other side, which would make it swing. Its area is about the volume by the height.
            float area = Area(a);
            if (b >= 0) area = area * Area(b) / (area + Area(b));
            if (float.IsFinite(low)) volume = MathF.Min(volume, .5f * area * (high - low));
            if (sign > 0) volume = MathF.Min(volume, Space(a).Volume - _volumes[a]);
            else volume = MathF.Min(volume, _volumes[a]);
            if (b >= 0) volume = MathF.Min(volume, sign > 0 ? _volumes[b] : Space(b).Volume - _volumes[b]);
            if (!(volume > 0)) continue;
            _volumes[a] += sign * volume;
            if (b >= 0) _volumes[b] -= sign * volume;
            else
            {
                inflow += sign * volume;
                water.Exchange(-sign * volume);
            }
            moved |= volume > 2e-6f * Space(a).Volume;
        }
        Inflow = inflow / Physics3D.TickSeconds;
        return moved;

        float Height(int i) => _volumes[i] > 0 ? _levels[i] : float.NegativeInfinity;
        float Area(int i) => Space(i).Volume / MathF.Max(_parts[i].Max.Y - _parts[i].Min.Y, .01f);
    }

    /// <summary>
    /// The outline of the water in a compartment for a pose of the body between two ticks, counter-clockwise from above.
    /// Empty while it is dry. The list is cleared first.
    /// </summary>
    internal float Outline(int compartment, Vector3 position, Quaternion rotation, float blend, List<Vector3> outline)
    {
        outline.Clear();
        float volume = _before[compartment] + blend * (_volumes[compartment] - _before[compartment]);
        var part = _parts[compartment].Probe;
        part.Pose(position, rotation);
        float level = RigidWorld.LevelOf(part, volume, out _);
        if (volume <= 1e-5f * Space(compartment).Volume) return level;
        // A full compartment ends at its highest point, which has no area.
        level = MathF.Min(level, part.Max.Y - .002f);
        var hull = Space(compartment);
        foreach (var (a, b, _, _) in hull.Edges)
        {
            Vector3 p = part.Vertices[a], q = part.Vertices[b];
            if (p.Y < level == q.Y < level) continue;
            outline.Add((p + Scale(q - p, (level - p.Y) / (q.Y - p.Y))) with { Y = level });
        }
        if (outline.Count < 3)
        {
            outline.Clear();
            return level;
        }
        Vector3 middle = default;
        foreach (var p in outline) middle += p;
        middle = Scale(middle, 1f / outline.Count);
        outline.Sort((p, q) => MathF.Atan2(q.Z - middle.Z, q.X - middle.X).CompareTo(MathF.Atan2(p.Z - middle.Z, p.X - middle.X)));
        return level;
    }

    internal void Write(BinaryWriter writer)
    {
        writer.Write(Body);
        writer.Write(_volumes.Length);
        foreach (float volume in _volumes) writer.Write(volume);
        foreach (float volume in _before) writer.Write(volume);
        writer.Write(Inflow);
        writer.Write(_openings.Count);
        foreach (var o in _openings)
        {
            writer.Write(o.Place.X);
            writer.Write(o.Place.Y);
            writer.Write(o.Place.Z);
            writer.Write(o.Area);
            writer.Write(o.Compartment);
            writer.Write(o.Other);
        }
    }

    internal Action Read(BinaryReader reader)
    {
        if (reader.ReadInt32() != Body || reader.ReadInt32() != _volumes.Length) throw new InvalidDataException("The save belongs to other hulls.");
        float[] volumes = Volumes(), before = Volumes();
        float inflow = reader.ReadSingle();
        int count = reader.ReadInt32();
        if (count < 0 || !float.IsFinite(inflow)) throw new InvalidDataException("The save of flooded hulls is damaged.");
        var openings = new List<HullOpening>();
        for (int i = 0; i < count; i++)
            openings.Add(new(new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()), reader.ReadSingle(), reader.ReadInt32(), reader.ReadInt32()));
        foreach (var o in openings)
            if (!Physics3D.Finite(o.Place) || !(o.Area > 0) || (uint)o.Compartment >= (uint)_parts.Length || o.Other < HullOpening.Outside || o.Other >= _parts.Length)
                throw new InvalidDataException("The save of flooded hulls is damaged.");
        return () =>
        {
            (_volumes, _before, Inflow) = (volumes, before, inflow);
            _openings.Clear();
            _openings.AddRange(openings);
        };

        float[] Volumes()
        {
            var read = new float[_parts.Length];
            for (int i = 0; i < read.Length; i++)
            {
                read[i] = reader.ReadSingle();
                if (!(read[i] >= 0) || read[i] > Space(i).Volume) throw new InvalidDataException("The save of flooded hulls is damaged.");
            }
            return read;
        }
    }
}

public sealed partial class RigidWorld
{
    internal void Flood(FloodedHull hull, Buoyancy buoyancy)
    {
        ref var b = ref Get(hull.Body);
        if (b.Disabled || b.Motion != RigidMotion.Dynamic) return;
        hull.Place(b.Center, b.Rotation, b.LocalCenter);
        bool moved = hull.Run(buoyancy.Water, b.Center - Rotate(b.Rotation, b.LocalCenter), b.Rotation);
        float before = b.Load;
        var turn = Load(hull, buoyancy.Density);
        // Pouring or bailing wakes it too.
        if (b.Sleeping && (moved || MathF.Abs(b.Load - before) > 1e-5f * b.Mass)) Wake(ref b);
        // A hull that sleeps lies on the ground or in balance with its water.
        if (!b.Sleeping) AddForce(hull.Body, ref b, Vector3.Zero, turn);
    }

    // Add the mass and inertia of the water inside. Gravity then pulls the whole mass down at the center of the body, and
    // the returned torque moves the weight to where the water lies.
    internal Vector3 Load(FloodedHull hull, float density)
    {
        ref var b = ref Get(hull.Body);
        if (b.Motion != RigidMotion.Dynamic) return default;
        hull.Place(b.Center, b.Rotation, b.LocalCenter);
        float load = 0;
        Vector3 torque = default;
        var inertia = Mat3.Zero;
        for (int i = 0; i < hull.Compartments; i++)
        {
            float volume = hull.VolumeIn(i), mass = volume * density;
            if (mass <= 0) continue;
            LevelOf(hull.Part(i), volume, out var center);
            var arm = center - b.Center;
            load += mass;
            torque += Cross(arm, Scale(Gravity, mass));
            var local = Rotate(Conjugate(b.Rotation), arm);
            var space = hull.Space(i);
            var own = Mat3.Identity * space.Covariance.Trace - space.Covariance;
            inertia += own * (mass / space.Volume) + (Mat3.Identity * Dot(local, local) - Mat3.Outer(local, local)) * mass;
        }
        if (load == 0)
        {
            if (b.Load != 0) SetMass(ref b, b.Motion);
            return default;
        }
        b.Load = load;
        b.InverseMass = 1 / (b.Mass + load);
        b.InverseInertia = (b.FreeInverseInertia.Inverse() + inertia).Inverse();
        return torque;
    }

    internal void Unload(int id)
    {
        ref var b = ref Get(id);
        SetMass(ref b, b.Motion);
        Wake(ref b);
    }

    // The height to which a volume fills a posed compartment, and the center of that water.
    internal static float LevelOf(RigidPart part, float volume, out Vector3 center)
    {
        float low = part.Min.Y, high = part.Max.Y;
        center = part.Centroid;
        if (volume <= 0) return low;
        if (volume >= part.Shape.Hull!.Volume) return high;
        // The volume grows steadily with the height. Halving is slower than Newton's method and cannot fail.
        for (int i = 0; i < 20; i++)
        {
            float middle = .5f * (low + high);
            if (Below(part, Vector3.UnitY, middle, out var at) < volume) low = middle;
            else (high, center) = (middle, at);
        }
        return high;
    }
}
