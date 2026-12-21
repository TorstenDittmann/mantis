using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace Mantis.Core;

/// <summary>Axis-aligned static collision volume, in world units.</summary>
public readonly record struct PhysicsBox(Vector3 Center, Vector3 HalfSize)
{
    public Vector3 Min => Center - HalfSize;
    public Vector3 Max => Center + HalfSize;

    public static PhysicsBox FromBounds(Vector3 min, Vector3 max)
    {
        if (min.X > max.X || min.Y > max.Y || min.Z > max.Z)
            throw new ArgumentException("Minimum bounds must be less than or equal to maximum bounds.");
        return new PhysicsBox((min + max) * .5f, (max - min) * .5f);
    }
}

/// <summary>Accumulated contacts for one move, with the last normal and greatest inward speed.</summary>
public readonly record struct PhysicsContact(bool Hit, bool Grounded, bool Blocked, Vector3 Normal, float ImpactSpeed);

/// <summary>A translating box. Bounds refer to the beginning of the current tick.</summary>
public readonly record struct MovingBox(PhysicsBox Bounds, Vector3 Velocity);

/// <summary>Continuous translation of axis-aligned boxes. Y points up.</summary>
public static partial class Physics3D
{
    public const float TickSeconds = 1f / 60;

    /// <summary>
    /// Sweep a box along its velocity in metres per second. Resolve the first impact and slide or
    /// bounce through the remaining time. Add gravity to velocity separately for a walking character.
    /// Grounded records a supporting contact during this move, including a landing that bounced.
    /// </summary>
    public static PhysicsContact Move(ref Vector3 center, ref Vector3 velocity, Vector3 halfSize,
        ReadOnlySpan<PhysicsBox> solids, float seconds = TickSeconds, float restitution = 0, float friction = 0) =>
        MoveWithPlatforms(ref center, ref velocity, halfSize, solids, [], seconds, restitution, friction);

    /// <summary>Sweep against fixed scenery and prescribed moving solids. The caller advances the solids once per tick.</summary>
    public static PhysicsContact MoveWithPlatforms(ref Vector3 center, ref Vector3 velocity, Vector3 halfSize,
        ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms,
        float seconds = TickSeconds, float restitution = 0, float friction = 0) =>
        SweepWorld(ref center, ref velocity, halfSize, solids, platforms, [], null, seconds, restitution, friction);

    internal static PhysicsContact SweepWorld(ref Vector3 center, ref Vector3 velocity, Vector3 halfSize,
        ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps,
        Terrain? terrain, float seconds, float restitution = 0, float friction = 0, bool walking = false)
    {
        if (!float.IsFinite(seconds) || seconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!float.IsFinite(restitution) || restitution is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(restitution));
        if (!float.IsFinite(friction) || friction < 0)
            throw new ArgumentOutOfRangeException(nameof(friction));
        if (!Finite(halfSize) || halfSize.X < 0 || halfSize.Y < 0 || halfSize.Z < 0)
            throw new ArgumentOutOfRangeException(nameof(halfSize));
        if (!Finite(center) || !Finite(velocity))
            throw new ArgumentException("Expected finite position and velocity.");

        foreach (ref readonly var platform in platforms) Validate(platform);
        foreach (ref readonly var ramp in ramps)
            if (ramp.Normal.Y <= 0) throw new ArgumentException("Initialize the walking plane.", nameof(ramps));
        int following = -1;
        bool grounded = false, blocked = false;
        float impact = 0, remaining = seconds;
        Vector3 normal = default;
        var ground = terrain is null ? default : new Footing(terrain, ref center, ref velocity, halfSize.Y, walking);
        if (ground.Following) (grounded, normal) = (true, ground.Normal);
        // Bound the work in narrow gaps. At the limit keep the last safe position.
        for (int iteration = 0; iteration < 8 && remaining > 0; iteration++)
        {
            if (terrain is not null) ground.Refresh(ref center, ref velocity);
            var delta = velocity * remaining;
            var first = new Hit(2, 0, 0, Vector3.Zero);
            var path = new Path(delta);
            foreach (ref readonly var solid in solids)
            {
                // Expand the static box by the moving half extents, then sweep its center as a point.
                Vector3 min = solid.Min - halfSize, max = solid.Max + halfSize;
                if (path.Misses(center, min, max)) continue;
                if (Sweep(center, delta, min, max, out var hit) && hit.Time < first.Time)
                    first = hit;
            }
            Vector3 surface = default;
            foreach (ref readonly var platform in platforms)
            {
                var displacement = platform.Velocity * (seconds - remaining);
                var min = platform.Bounds.Min + displacement - halfSize;
                var max = platform.Bounds.Max + displacement + halfSize;
                var relativeDelta = (velocity - platform.Velocity) * remaining;
                if (Sweep(center, relativeDelta, min, max, out var hit) && hit.Time < first.Time)
                {
                    surface = platform.Velocity;
                    // Sweep in the platform frame, then pin to its face at the actual impact time.
                    first = hit with { Plane = hit.Plane + surface[hit.Axis] * (remaining * hit.Time) };
                }
            }
            // One-sided planes support the foot center of a walking character.
            // Compare times against all box hits before changing the trajectory.
            int incline = -1;
            for (int i = 0; i < ramps.Length; i++)
            {
                ref readonly var ramp = ref ramps[i];
                float closing = ramp.Rise(velocity) - velocity.Y;
                if (closing <= 0) continue;
                float gap = (center.Y - halfSize.Y) - ramp.Height(center);
                if (gap < -CharacterMotor.ContactTolerance) continue;
                float t = MathF.Max(gap, 0) / (closing * remaining);
                if (t > 1 || !(t < first.Time)) continue;
                var at = center + delta * t;
                if (!ramp.Contains(at) || ramp.ExitTime(at, delta) <= 0) continue;
                first = new(t, 1, ramp.Height(at) + halfSize.Y, ramp.Normal);
                incline = i;
            }
            if (terrain is not null)
            {
                if (ground.Following)
                {
                    // Continue on the next triangle, uphill or downhill, unless something is in the way before it.
                    float exit = ground.ExitTime(remaining);
                    if (exit <= 1 && exit < first.Time)
                    {
                        center += delta * exit;
                        remaining *= 1 - exit;
                        ground.Cross(ref center, ref velocity);
                        iteration--;
                        continue;
                    }
                }
                else if (ground.Land(center, velocity, remaining, out float t, out float height, out var slope) && t < first.Time)
                {
                    center += delta * t;
                    center.Y = height;
                    remaining *= 1 - t;
                    normal = slope;
                    impact = MathF.Max(impact, -Vector3.Dot(normal, velocity));
                    bool stands = ground.Touch(center, ref velocity);
                    grounded |= stands;
                    blocked |= !stands;
                    following = -1;
                    continue;
                }
            }
            if (following >= 0)
            {
                // Stop following the plane at its outer edge, including within a fast tick.
                float exit = ramps[following].ExitTime(center, delta);
                if (exit <= 1 && exit < first.Time)
                {
                    center += delta * exit;
                    center.Y = ramps[following].Height(center) + halfSize.Y;
                    velocity.Y = 0;
                    remaining *= 1 - exit;
                    following = -1;
                    ground.Stale = true;
                    continue;
                }
            }
            if (first.Time > 1)
            {
                center += delta;
                if (ground.Following) center.Y = ground.Height(remaining);
                break;
            }
            center += delta * first.Time;
            center[first.Axis] = first.Plane;
            remaining *= 1 - first.Time;
            normal = first.Normal;
            grounded |= normal.Y > 0;
            blocked |= normal.Y == 0;
            ground.Stale = true;

            if (incline >= 0)
            {
                // Walk at the requested horizontal speed and follow the surface.
                impact = MathF.Max(impact, -Vector3.Dot(normal, velocity));
                following = incline;
                ground.Following = false;
                velocity.Y = ramps[incline].Rise(velocity);
                continue;
            }
            float inward = -Vector3.Dot(normal, velocity - surface);
            if (inward <= 0)
                continue;
            impact = MathF.Max(impact, inward);
            // Suppress tiny bounces at rest. Friction cannot reverse the tangential velocity.
            float rebound = inward > .45f ? restitution * inward : 0;
            var tangent = velocity - surface + normal * inward;
            float speed = tangent.Length();
            if (speed > 0 && friction > 0)
                tangent *= MathF.Max(0, 1 - friction * (inward + rebound) / speed);
            velocity = surface + tangent + normal * rebound;
            if (ground.Following) ground.Slide(normal, ref velocity);
            if (following >= 0)
            {
                // A wall can remove the horizontal speed that caused our ascent.
                var ramp = ramps[following];
                if (normal.Y > 0) following = -1;
                else if (normal.Y == 0) velocity.Y = ramp.Rise(velocity);
                else if (ramp.Rise(velocity) > 0)
                {
                    var gradient = new Vector3(ramp.Gradient.X, 0, ramp.Gradient.Y);
                    velocity -= gradient * (ramp.Rise(velocity) / gradient.LengthSquared());
                }
            }
        }
        return new PhysicsContact(normal != Vector3.Zero, grounded, blocked, normal, impact);
    }

    internal static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);

    /// <summary>
    /// Rejects boxes beside a segment in one comparison per side. It keeps every box within rounding of the
    /// segment, so the exact test decides those and results do not change.
    /// </summary>
    internal readonly struct Path(Vector3 delta)
    {
        // Four lanes, because reading back a spilled three-lane vector stalls on every box.
        private readonly Vector128<float> _low = Vector3.Min(delta, Vector3.Zero).AsVector128(),
            _high = Vector3.Max(delta, Vector3.Zero).AsVector128();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Misses(Vector3 start, Vector3 min, Vector3 max) =>
            Vector128.GreaterThanAny((min - start).AsVector128() * .9999f, _high)
            || Vector128.LessThanAny((max - start).AsVector128() * .9999f, _low);
    }

    private readonly record struct Hit(float Time, int Axis, float Plane, Vector3 Normal);

    private static bool Sweep(Vector3 p, Vector3 delta, Vector3 min, Vector3 max, out Hit hit)
    {
        hit = default;
        float enter = float.NegativeInfinity, exit = float.PositiveInfinity;
        int axis = 0;
        // A body can start inside a box after teleportation or rotation. Separate by
        // the shortest distance before integrating, even when it has no velocity.
        float nearest = float.PositiveInfinity;
        int pushAxis = 0;
        bool pushLow = false;
        for (int i = 0; i < 3; i++)
        {
            float low = min[i] - p[i], high = max[i] - p[i];
            float distance = MathF.Min(-low, high);
            if (distance < nearest)
            {
                nearest = distance;
                pushAxis = i;
                pushLow = -low <= high;
            }
            // Exact contact parallel to a face permits sliding along it.
            if (delta[i] == 0)
            {
                if (low >= 0 || high <= 0) return false;
                continue;
            }
            float a = low / delta[i], b = high / delta[i];
            if (a > b) (a, b) = (b, a);
            if (a > enter)
            {
                enter = a;
                axis = i;
            }
            exit = MathF.Min(exit, b);
            // A zero-duration touch between distinct faces is a graze.
            // Keep a genuine first contact at the end of the current tick.
            if (enter > 1 || enter > exit || exit < 0 || (enter == exit && min[axis] != max[axis])) return false;
        }

        bool fromLow = delta[axis] > 0;
        if (nearest > 0)
        {
            enter = 0;
            axis = pushAxis;
            fromLow = pushLow;
        }
        else if (enter < 0 || exit <= 0)
            return false;
        Vector3 normal = default;
        normal[axis] = fromLow ? -1 : 1;
        hit = new Hit(enter, axis, fromLow ? min[axis] : max[axis], normal);
        return true;
    }
}
