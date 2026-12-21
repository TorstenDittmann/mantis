using System.Numerics;

namespace Mantis.Core;

/// <summary>A Y-up, swept box character. Positions are at the feet. All speeds are in world units per second.</summary>
public sealed partial class CharacterMotor
{
    public Vector3 Feet { get; private set; }
    public Vector3 Velocity { get; private set; }
    public Vector3 HalfSize { get; }
    public bool Grounded { get; private set; }

    public CharacterMotor(Vector3 feet, Vector3 halfSize)
    {
        if (!Physics3D.Finite(halfSize) || halfSize.X <= 0 || halfSize.Y <= 0 || halfSize.Z <= 0)
            throw new ArgumentOutOfRangeException(nameof(halfSize));
        if (!Physics3D.Finite(feet)) throw new ArgumentOutOfRangeException(nameof(feet));
        Feet = feet;
        HalfSize = halfSize;
    }

    /// <summary>
    /// Approach the requested XZ velocity, apply gravity and slide against the world.
    /// A positive jump speed is honored only on a supporting contact from the previous step.
    /// </summary>
    public PhysicsContact Step(Vector2 targetVelocity, ReadOnlySpan<PhysicsBox> solids, float jumpSpeed = 0,
        float acceleration = 16, float gravity = 9.81f, float seconds = Physics3D.TickSeconds)
    {
        var velocity = Accelerate(targetVelocity, acceleration, gravity, jumpSpeed, seconds);
        Release();
        var offset = Vector3.UnitY * HalfSize.Y;
        var center = Feet + offset;
        var contact = Physics3D.Move(ref center, ref velocity, HalfSize, solids, seconds);
        Feet = center - offset;
        Velocity = velocity;
        Grounded = contact.Grounded;
        _carrier = default;
        return contact;
    }

    private Vector3 Accelerate(Vector2 targetVelocity, float acceleration, float gravity, float jumpSpeed, float seconds)
    {
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!float.IsFinite(acceleration) || acceleration < 0) throw new ArgumentOutOfRangeException(nameof(acceleration));
        if (!float.IsFinite(gravity) || gravity < 0) throw new ArgumentOutOfRangeException(nameof(gravity));
        if (!float.IsFinite(jumpSpeed) || jumpSpeed < 0) throw new ArgumentOutOfRangeException(nameof(jumpSpeed));
        var relative = Velocity - _carrier;
        var horizontal = new Vector2(relative.X, relative.Z);
        var change = targetVelocity - horizontal;
        float limit = acceleration * seconds;
        if (change.LengthSquared() > limit * limit)
            change = Vector2.Normalize(change) * limit;
        horizontal += change;
        float up = Grounded && jumpSpeed > 0 ? jumpSpeed : relative.Y;
        return new Vector3(horizontal.X, up - gravity * seconds, horizontal.Y);
    }
}
