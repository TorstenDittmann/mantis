using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>A body that broke through the surface in the latest tick. Speed is that of the impact, and Radius the size of the body.</summary>
public readonly record struct WaterSplash(int Body, Vector3 Position, float Speed, float Radius);

/// <summary>
/// Lets the bodies of a <see cref="RigidWorld"/> float in a <see cref="Water"/>. Each shape is cut by the surface, and
/// the part below it is pushed up by the weight of the water it replaces, so a body sinks, floats or rolls over as
/// its density and shape decide. The water also drags every wetted face: a pointed hull glides forward and resists
/// sliding sideways, and a current carries loose bodies along. Call <see cref="Step"/> once per tick, after
/// <see cref="Water.Step"/> and before <see cref="RigidWorld.Step"/>.
/// </summary>
public sealed class Buoyancy
{
    private readonly RigidWorld _world;
    private readonly HashSet<int> _ignored = [];
    private readonly List<WaterSplash> _splashes = [];
    private readonly List<FloodedHull> _hulls = [];

    public Buoyancy(RigidWorld world, Water water)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(water);
        (_world, Water) = (world, water);
    }

    public Water Water { get; }

    /// <summary>
    /// Mass of the water per cubic unit, next to the density of the shapes. At the default of 1, a shape of density
    /// 0.6 floats with 60% of its volume below the surface, and one above 1 sinks.
    /// </summary>
    public float Density { get; init => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = 1;

    /// <summary>Scales how strongly the water resists motion through it.</summary>
    public float Drag { get; init => field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = 1;

    /// <summary>Slower impacts than this make no <see cref="Splashes"/>.</summary>
    public float SplashSpeed { get; init; } = 1.2f;

    /// <summary>Bodies that hit the surface in the latest tick, in the order of their ids. Use them for spray and sound.</summary>
    public IReadOnlyList<WaterSplash> Splashes => _splashes;

    /// <summary>Leave a body out, such as a ghost or a character with its own swimming.</summary>
    public void Ignore(int id, bool ignore = true)
    {
        if (ignore) _ignored.Add(id);
        else _ignored.Remove(id);
    }

    /// <summary>
    /// Give a body a hollow inside that water can enter. The body still displaces the volume of its shapes, so its
    /// density has to stand for the whole hull with the air in it. Water that comes in adds its weight where it lies.
    /// </summary>
    /// <param name="body">A dynamic body, such as a boat.</param>
    /// <param name="compartments">Convex spaces inside the body, in its own frame. Bulkheads lie between them.</param>
    /// <param name="openings">Where water passes: the rim of an open boat, hatches and holes. Add more with <see cref="FloodedHull.Open"/>.</param>
    public FloodedHull AddHull(int body, ReadOnlySpan<ConvexHull> compartments, ReadOnlySpan<HullOpening> openings = default)
    {
        if (_world[body].Motion != RigidMotion.Dynamic) throw new ArgumentException("Only a dynamic body can take on water.", nameof(body));
        foreach (var other in _hulls)
            if (other.Body == body) throw new ArgumentException("The body has a hull already.", nameof(body));
        var hull = new FloodedHull(body, compartments, openings);
        _hulls.Add(hull);
        return hull;
    }

    /// <summary>Hulls that can flood, in the order they were added.</summary>
    public IReadOnlyList<FloodedHull> Hulls => _hulls;

    /// <summary>Forget a hull before you remove its body. The water in it is gone.</summary>
    public bool RemoveHull(FloodedHull hull)
    {
        if (!_hulls.Remove(hull)) return false;
        if (_world.Contains(hull.Body)) _world.Unload(hull.Body);
        return true;
    }

    private const uint Magic = 0x3148464D; // "MFH1"

    /// <summary>
    /// Save the water in every hull and its openings. Restore it after the <see cref="RigidWorld"/>, into hulls that were
    /// added the same way.
    /// </summary>
    public byte[] Save()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(Magic);
            writer.Write(_hulls.Count);
            foreach (var hull in _hulls) hull.Write(writer);
        }
        return stream.ToArray();
    }

    /// <summary>Continue from a save. Damaged data throws and changes nothing.</summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        using var reader = new BinaryReader(new MemoryStream(save.ToArray()));
        try
        {
            if (reader.ReadUInt32() != Magic) throw new InvalidDataException("This is not a save of flooded hulls.");
            if (reader.ReadInt32() != _hulls.Count) throw new InvalidDataException("The save belongs to other hulls.");
            var changes = new Action[_hulls.Count];
            for (int i = 0; i < changes.Length; i++) changes[i] = _hulls[i].Read(reader);
            foreach (var change in changes) change();
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("The save of flooded hulls is damaged.", e);
        }
        foreach (var hull in _hulls) _world.Load(hull, Density);
    }

    /// <summary>FNV-1a over the water in the hulls and their openings.</summary>
    public ulong Digest()
    {
        ulong hash = 14695981039346656037;
        foreach (byte b in Save()) hash = (hash ^ b) * 1099511628211;
        return hash;
    }

    /// <summary>The share of a body's volume below the surface, from 0 to 1.</summary>
    public float Submerged(int id) => _world.Submerged(id, this);

    /// <summary>Apply the forces of the water to the next step of the world.</summary>
    public void Step()
    {
        _splashes.Clear();
        Water.Ripples?.BeginBodies();
        foreach (var hull in _hulls) _world.Flood(hull, this);
        _world.Float(this, _ignored, _splashes);
    }
}

public sealed partial class RigidWorld
{
    // Pressure on faces that move into the water and suction behind the others, friction along them, and the part
    // that grows with the speed itself, which calms small motions.
    private const float Pressure = 1, Suction = .25f, Friction = .035f, Linear = .45f, SpinDrag = 1.1f;

    internal float Submerged(int id, Buoyancy buoyancy)
    {
        var b = Get(id);
        float wet = 0, all = 0;
        for (int i = b.FirstPart; i < b.FirstPart + b.PartCount; i++)
        {
            var part = _parts[i].Solid;
            all += VolumeOf(part);
            if (Surface(part, buoyancy.Water, out var normal, out float offset, out _)) wet += Below(part, normal, offset, out _);
        }
        return all > 0 ? wet / all : 0;
    }

    internal void Float(Buoyancy buoyancy, HashSet<int> ignored, List<WaterSplash> splashes)
    {
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        var water = buoyancy.Water;
        float highest = water.Highest, gravity = Length(Gravity);
        for (int id = 0; id < bodies.Length; id++)
        {
            ref var b = ref bodies[id];
            if (b.Removed || b.Disabled || b.Motion == RigidMotion.Static || b.Terrain is not null || ignored.Count > 0 && ignored.Contains(id)) continue;
            foreach (var fall in water.FallList)
                for (int i = b.FirstPart; b.Motion == RigidMotion.Dynamic && i < b.FirstPart + b.PartCount; i++)
                {
                    var push = fall.Push(_parts[i].Min, _parts[i].Max, b.Velocity, buoyancy.Density, b.InverseMass, out var struck);
                    if (push != Vector3.Zero) AddForce(id, ref b, push, Cross(struck - b.Center, push));
                }
            // Work on a copy of the motion. Each face slows it a little, so drag can never reverse it.
            Vector3 velocity = b.Velocity, spin = b.AngularVelocity, force = default, torque = default;
            var inertia = b.Motion == RigidMotion.Dynamic ? WorldInverseInertia(b) : Mat3.Zero;
            float wet = 0, all = 0, impact = 0;
            Vector3 entry = default;
            bool entered = false, touched = false;
            for (int i = b.FirstPart; i < b.FirstPart + b.PartCount; i++)
            {
                var part = _parts[i].Solid;
                float whole = VolumeOf(part);
                all += whole;
                if (part.Min.Y > highest || !Surface(part, water, out var normal, out float offset, out var sample)) continue;
                float volume = Below(part, normal, offset, out var center);
                if (volume <= 0) continue;
                if (water.Ripples is { } ripples && ripples.Covers(part.Min, part.Max)) ripples.AddBody(part, normal, offset);
                if (b.Motion != RigidMotion.Dynamic) continue;
                if (b.Sleeping)
                {
                    // Still water leaves it asleep.
                    bool moving = Dot(sample.Velocity, sample.Velocity) > .0016f || sample.Current.Y != 0 && volume < whole;
                    if (!moving) continue;
                    Wake(ref b);
                }
                // The water below circles less. One over 1 + kd + (kd)²/2 follows the exponential near the surface.
                float below = MathF.Max(0, offset - Dot(normal, center)), kd = water.Waves is { } waves ? 2 * MathF.PI * below / waves.Wavelength : 0;
                var flow = sample.Current + Scale(sample.Wave, 1 / (1 + kd + .5f * kd * kd));
                float fall = Dot(flow - b.Velocity - Cross(b.AngularVelocity, center - b.Center), normal);
                // The lowest point was above the surface one tick ago.
                float depth = offset - normal.X * part.Center.X - normal.Z * part.Center.Z - normal.Y * part.Min.Y;
                if (depth < fall * Physics3D.TickSeconds * 1.05f)
                {
                    if (!entered || fall > impact) (impact, entry) = (fall, center);
                    entered = true;
                }
                else touched = true;

                var lift = Scale(normal, buoyancy.Density * gravity * volume);
                force += lift;
                torque += Cross(center - b.Center, lift);
                wet += volume;
                DragPart(part, b, normal, offset, flow, buoyancy.Density * buoyancy.Drag, inertia, ref velocity, ref spin);
            }
            if (wet <= 0) continue;
            float share = wet / all;
            spin = Scale(spin, 1 / (1 + SpinDrag * buoyancy.Drag * share * Physics3D.TickSeconds));
            // Turn the lost motion back into a force that the sub-steps apply.
            force += Scale(velocity - b.Velocity, (b.Mass + b.Load) / Physics3D.TickSeconds);
            var lost = spin - b.AngularVelocity;
            var turning = Mat3.FromQuaternion(b.Rotation);
            torque += Scale(b.InverseInertia.Inverse().Rotated(turning).Transform(lost), 1 / Physics3D.TickSeconds);
            AddForce(id, ref b, force, torque);
            if (entered && !touched && impact >= buoyancy.SplashSpeed) splashes.Add(new(id, entry, impact, b.MaxExtent));
        }
    }

    private static float VolumeOf(RigidPart part) =>
        part.Shape.Hull?.Volume ?? 4f / 3 * MathF.PI * part.Shape.Radius * part.Shape.Radius * part.Shape.Radius;

    // A plane through the surface around a shape: points with dot(normal, p) below the offset are in the water. Four
    // samples across the shape leave out waves that are much shorter than it.
    private static bool Surface(RigidPart part, Water water, out Vector3 normal, out float offset, out WaterSample sample)
    {
        (normal, offset) = (default, 0);
        float x = .5f * (part.Min.X + part.Max.X), z = .5f * (part.Min.Z + part.Max.Z);
        float rx = .3f * (part.Max.X - part.Min.X), rz = .3f * (part.Max.Z - part.Min.Z);
        bool middle = water.Sample(x, z, out sample);
        if (middle && (part.Min.Y > sample.Height + 2 * WaterRipples.Limit + rx + rz)) return false;
        bool west = water.Sample(x - rx, z, out var a), east = water.Sample(x + rx, z, out var b);
        bool north = water.Sample(x, z - rz, out var c), south = water.Sample(x, z + rz, out var d);
        int count = (west ? 1 : 0) + (east ? 1 : 0) + (north ? 1 : 0) + (south ? 1 : 0);
        if (count == 0 && !middle) return false;
        if (!middle) sample = west ? a : east ? b : north ? c : d;
        float height;
        if (count == 4)
        {
            height = .25f * (a.Height + b.Height + c.Height + d.Height);
            normal = Normalize(new Vector3((a.Height - b.Height) / (2 * rx), 1, (c.Height - d.Height) / (2 * rz)));
        }
        else (height, normal) = (sample.Height, sample.Normal);
        offset = normal.X * x + normal.Y * height + normal.Z * z;
        return true;
    }

    // Volume of a shape below the plane and its center.
    private static float Below(RigidPart part, Vector3 normal, float offset, out Vector3 center)
    {
        center = part.Centroid;
        if (part.Shape.Hull is not { } hull)
        {
            float r = part.Shape.Radius, h = Math.Clamp(offset - Dot(normal, part.Center) + r, 0, 2 * r);
            if (h <= 0) return 0;
            center = part.Center - Scale(normal, h >= 2 * r ? 0 : .75f * (2 * r - h) * (2 * r - h) / (3 * r - h));
            return MathF.PI * h * h * (3 * r - h) / 3;
        }
        // The cut face lies in the plane, so it adds nothing to a sum of tetrahedra from a point in the plane.
        var origin = part.Centroid + Scale(normal, offset - Dot(normal, part.Centroid));
        Span<Vector3> loop = stackalloc Vector3[ConvexHull.MaxVertices + 2];
        float volume = 0;
        Vector3 moment = default;
        for (int f = 0; f < hull.Normals.Length; f++)
        {
            int count = Clip(part, hull, f, normal, offset, loop);
            if (count < 3) continue;
            var a = loop[0] - origin;
            for (int i = 1; i + 1 < count; i++)
            {
                Vector3 b = loop[i] - origin, c = loop[i + 1] - origin;
                float v = Dot(a, Cross(b, c)) / 6;
                volume += v;
                moment += Scale(a + b + c, v * .25f);
            }
        }
        if (volume <= 1e-9f) return 0;
        center = origin + Scale(moment, 1 / volume);
        return volume;
    }

    // The part of a face below the plane.
    private static int Clip(RigidPart part, ConvexHull hull, int face, Vector3 normal, float offset, Span<Vector3> loop)
    {
        int first = hull.FaceStart[face], end = hull.FaceStart[face + 1], count = 0;
        var before = part.Vertices[hull.FaceVertices[end - 1]];
        float was = Dot(normal, before) - offset;
        for (int i = first; i < end; i++)
        {
            var point = part.Vertices[hull.FaceVertices[i]];
            float now = Dot(normal, point) - offset;
            if (was < 0 != now < 0) loop[count++] = before + Scale(point - before, was / (was - now));
            if (now < 0) loop[count++] = point;
            (before, was) = (point, now);
        }
        return count;
    }

    private static void DragPart(RigidPart part, in Body body, Vector3 normal, float offset, Vector3 flow, float density, in Mat3 inertia,
        ref Vector3 velocity, ref Vector3 spin)
    {
        if (part.Shape.Hull is not { } hull)
        {
            float r = part.Shape.Radius, h = Math.Clamp(offset - Dot(normal, part.Center) + r, 0, 2 * r) / (2 * r);
            var arm = part.Center - body.Center;
            var through = flow - velocity - Cross(spin, arm);
            float speed = Length(through), k = density * h * MathF.PI * r * r * (.5f * .45f * speed + Linear * .5f);
            Slow(body, inertia, arm, through, k, ref velocity, ref spin);
            return;
        }
        Span<Vector3> loop = stackalloc Vector3[ConvexHull.MaxVertices + 2];
        for (int f = 0; f < hull.Normals.Length; f++)
        {
            int count = Clip(part, hull, f, normal, offset, loop);
            if (count < 3) continue;
            float area = 0;
            Vector3 sum = default, face = part.Normals[f];
            for (int i = 1; i + 1 < count; i++)
            {
                float a = .5f * Dot(face, Cross(loop[i] - loop[0], loop[i + 1] - loop[0]));
                area += a;
                sum += Scale(loop[0] + loop[i] + loop[i + 1], a / 3);
            }
            if (area <= 1e-7f) continue;
            var arm = Scale(sum, 1 / area) - body.Center;
            var through = flow - velocity - Cross(spin, arm);
            float into = -Dot(through, face);
            var across = Scale(face, -into);
            // Two faces see the same slow motion, so each takes half of the linear part.
            Slow(body, inertia, arm, across, density * area * (.5f * (into > 0 ? Pressure : Suction) * MathF.Abs(into) + Linear * .5f), ref velocity, ref spin);
            var along = through - across;
            Slow(body, inertia, arm, along, density * area * Friction * (.5f * Length(along) + .1f), ref velocity, ref spin);
        }
    }

    // Move the velocity at a point toward the water's by an implicit step, which stays stable for light bodies.
    private static void Slow(in Body body, in Mat3 inertia, Vector3 arm, Vector3 through, float strength, ref Vector3 velocity, ref Vector3 spin)
    {
        float speed = Length(through);
        if (!(speed > 1e-6f)) return;
        var axis = Scale(through, 1 / speed);
        var turn = Cross(arm, axis);
        float inverse = body.InverseMass + Dot(turn, inertia.Transform(turn));
        float step = strength * Physics3D.TickSeconds, impulse = step * speed / (1 + step * inverse);
        velocity += Scale(axis, impulse * body.InverseMass);
        spin += inertia.Transform(Scale(turn, impulse));
    }
}
