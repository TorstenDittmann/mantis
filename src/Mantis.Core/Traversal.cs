using System.Numerics;

namespace Mantis.Core;

/// <summary>Finite, one-way walkable surface over an XZ rectangle. Gradient is rise per unit in X and Z.</summary>
public readonly record struct WalkRamp
{
    public Vector2 Min { get; }
    public Vector2 Max { get; }
    public float BaseHeight { get; }
    public Vector2 Gradient { get; }
    public Vector3 Normal { get; }

    public WalkRamp(Vector2 min, Vector2 max, float baseHeight, Vector2 gradient)
    {
        if (!(min.X < max.X && min.Y < max.Y) || !float.IsFinite((max - min).LengthSquared()) ||
            !float.IsFinite(baseHeight) || !(gradient.LengthSquared() <= 1))
            throw new ArgumentException("Expected finite XZ bounds and a walkable gradient of at most 45 degrees.");
        Min = min;
        Max = max;
        BaseHeight = baseHeight;
        Gradient = gradient;
        Normal = Vector3.Normalize(new Vector3(-gradient.X, 1, -gradient.Y));
    }

    internal bool Contains(Vector3 p)
    {
        const float tolerance = CharacterMotor.ContactTolerance;
        return p.X >= Min.X - tolerance && p.Z >= Min.Y - tolerance &&
               p.X <= Max.X + tolerance && p.Z <= Max.Y + tolerance;
    }

    internal float ExitTime(Vector3 p, Vector3 delta)
    {
        static float Boundary(float from, float distance, float min, float max) =>
            distance == 0 ? float.PositiveInfinity : ((distance > 0 ? max : min) - from) / distance;
        return MathF.Max(0, MathF.Min(Boundary(p.X, delta.X, Min.X, Max.X), Boundary(p.Z, delta.Z, Min.Y, Max.Y)));
    }
    internal float Height(Vector3 p) => BaseHeight + (p.X - Min.X) * Gradient.X + (p.Z - Min.Y) * Gradient.Y;
    internal float Rise(Vector3 velocity) => velocity.X * Gradient.X + velocity.Z * Gradient.Y;
}

public sealed partial class CharacterMotor
{
    public const float ContactTolerance = .0001f;
    private Vector3 _carrier;

    /// <summary>
    /// Walk relative to a supporting platform. Supply platform positions at the start of the tick.
    /// Steps require clearance at the actual ledge height. Ramps and terrain support the foot center.
    /// Terrain steeper than its walkable slope blocks the way up and lets the character slide down.
    /// </summary>
    public PhysicsContact Traverse(Vector2 targetVelocity, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms = default, ReadOnlySpan<WalkRamp> ramps = default,
        float stepHeight = 0, float jumpSpeed = 0, float acceleration = 16, float gravity = 9.81f,
        float seconds = Physics3D.TickSeconds, Terrain? terrain = null)
    {
        if (stepHeight < 0 || !float.IsFinite(stepHeight)) throw new ArgumentOutOfRangeException(nameof(stepHeight));
        var desired = Accelerate(targetVelocity, acceleration, gravity, jumpSpeed, seconds);
        Release();
        var offset = Vector3.UnitY * HalfSize.Y;
        var start = Feet + offset;
        var center = start;
        bool walking = Grounded && jumpSpeed == 0;
        if (Grounded)
        {
            if (walking)
            {
                desired.Y = -gravity * seconds;
                foreach (ref readonly var ramp in ramps)
                    if (ramp.Contains(Feet) && MathF.Abs(ramp.Height(Feet) - Feet.Y) <= ContactTolerance)
                        desired.Y = MathF.Min(desired.Y, ramp.Rise(desired) - gravity * seconds);
            }
            desired += CarrierAt(Feet, platforms, 0);
        }

        var velocity = desired;
        var hit = Physics3D.SweepWorld(ref center, ref velocity, HalfSize, solids, platforms, ramps, terrain, seconds,
            walking: walking);
        if (walking && hit.Blocked && stepHeight > 0 && TryStep(start, desired, solids, platforms, stepHeight,
            seconds, center, out var raised))
        {
            center = raised;
            velocity = desired with { Y = 0 };
            hit = new(true, true, false, Vector3.UnitY, 0);
        }
        Feet = center - offset;
        Velocity = velocity;
        Grounded = hit.Grounded;
        _carrier = Grounded ? CarrierAt(Feet, platforms, seconds) : default;
        return hit;
    }

    private Vector3 CarrierAt(Vector3 feet, ReadOnlySpan<MovingBox> platforms, float elapsed)
    {
        foreach (ref readonly var box in platforms)
        {
            var at = feet - box.Velocity * elapsed;
            var min = box.Bounds.Min;
            var max = box.Bounds.Max;
            if (MathF.Abs(at.Y - max.Y) <= ContactTolerance &&
                at.X > min.X - HalfSize.X && at.X < max.X + HalfSize.X &&
                at.Z > min.Z - HalfSize.Z && at.Z < max.Z + HalfSize.Z)
                return box.Velocity;
        }
        return default;
    }

    private bool TryStep(Vector3 start, Vector3 desired, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, float height, float seconds, Vector3 blocked, out Vector3 raised)
    {
        raised = start;
        var horizontal = desired with { Y = 0 };
        var goal = start + horizontal * seconds;
        // Lift only as high as the landing surface. The maximum allowed rise
        // may not fit under the overhang even though the actual riser does.
        float landingY = start.Y;
        foreach (ref readonly var solid in solids)
        {
            var min = solid.Min - HalfSize;
            var max = solid.Max + HalfSize;
            if (goal.X > min.X && goal.X < max.X && goal.Z > min.Z && goal.Z < max.Z &&
                max.Y > landingY && max.Y <= start.Y + height + ContactTolerance) landingY = max.Y;
        }
        if (landingY <= start.Y + ContactTolerance) return false;
        height = landingY - start.Y;

        // Avoid teleports through a platform during the extra vertical sweeps.
        foreach (ref readonly var box in platforms)
        {
            var delta = box.Velocity * seconds;
            var low = box.Bounds.Min + Vector3.Min(Vector3.Zero, delta) - HalfSize;
            var high = box.Bounds.Max + Vector3.Max(Vector3.Zero, delta) + HalfSize;
            if (low.Y <= start.Y + height && high.Y >= start.Y &&
                low.X <= MathF.Max(start.X, goal.X) && high.X >= MathF.Min(start.X, goal.X) &&
                low.Z <= MathF.Max(start.Z, goal.Z) && high.Z >= MathF.Min(start.Z, goal.Z)) return false;
        }

        var lift = new Vector3(0, height, 0);
        Physics3D.Move(ref raised, ref lift, HalfSize, solids, 1);
        if (raised.Y < landingY) return false;
        raised.Y = landingY;
        var across = Physics3D.Move(ref raised, ref horizontal, HalfSize, solids, seconds);
        if (across.Blocked || Vector3.DistanceSquared(raised with { Y = goal.Y }, goal) >=
            Vector3.DistanceSquared(blocked with { Y = goal.Y }, goal)) return false;
        var down = new Vector3(0, -height, 0);
        var landing = Physics3D.Move(ref raised, ref down, HalfSize, solids, 1);
        return landing.Grounded && raised.Y > start.Y + ContactTolerance && raised.Y <= start.Y + height + ContactTolerance;
    }
}
