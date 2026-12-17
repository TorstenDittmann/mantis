using System.Numerics;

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

/// <summary>Continuous translation of axis-aligned boxes against static scenery. Y points up.</summary>
public static class Physics3D
{
    public const float TickSeconds = 1f / 60;

    /// <summary>
    /// Sweep a box along its velocity in metres per second. Resolve the first impact and slide or
    /// bounce through the remaining time. Add gravity to velocity separately for a walking character.
    /// Grounded records a supporting contact during this move, including a landing that bounced.
    /// </summary>
    public static PhysicsContact Move(ref Vector3 center, ref Vector3 velocity, Vector3 halfSize,
        ReadOnlySpan<PhysicsBox> solids, float seconds = TickSeconds, float restitution = 0, float friction = 0)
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

        bool grounded = false, blocked = false;
        float impact = 0, remaining = seconds;
        Vector3 normal = default;
        // Bound the work in narrow gaps. At the limit keep the last safe position.
        for (int iteration = 0; iteration < 8 && remaining > 0; iteration++)
        {
            var delta = velocity * remaining;
            var first = new Hit(2, 0, 0, Vector3.Zero);
            foreach (ref readonly var solid in solids)
            {
                // Expand the static box by the moving half extents, then sweep its center as a point.
                Vector3 min = solid.Min - halfSize, max = solid.Max + halfSize;
                if (Sweep(center, delta, min, max, out var hit) && hit.Time < first.Time)
                    first = hit;
            }
            if (first.Time > 1)
            {
                center += delta;
                break;
            }
            center += delta * first.Time;
            center[first.Axis] = first.Plane;
            remaining *= 1 - first.Time;
            normal = first.Normal;
            grounded |= normal.Y > 0;
            blocked |= normal.Y == 0;

            float inward = -Vector3.Dot(normal, velocity);
            if (inward <= 0)
                continue;
            impact = MathF.Max(impact, inward);
            // Suppress tiny bounces at rest. Friction cannot reverse the tangential velocity.
            float rebound = inward > .45f ? restitution * inward : 0;
            var tangent = velocity + normal * inward;
            float speed = tangent.Length();
            if (speed > 0 && friction > 0)
                tangent *= MathF.Max(0, 1 - friction * (inward + rebound) / speed);
            velocity = tangent + normal * rebound;
        }
        return new PhysicsContact(normal != Vector3.Zero, grounded, blocked, normal, impact);
    }

    internal static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);

    private readonly record struct Hit(float Time, int Axis, float Plane, Vector3 Normal);

    private static bool Sweep(Vector3 p, Vector3 delta, Vector3 min, Vector3 max, out Hit hit)
    {
        hit = default;
        float enter = float.NegativeInfinity, exit = 1;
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
            if (enter > exit || exit < 0) return false;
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
