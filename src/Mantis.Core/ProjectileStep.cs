using System.Numerics;

namespace Mantis.Core;

/// <summary>One impact. Time is measured from the start of the whole step in seconds.</summary>
public readonly record struct ProjectileImpact(RigidRayHit Hit, Vector3 Velocity, float Time);

/// <summary>The final state and the time left when a response stops the shot or the impact limit is reached.</summary>
public readonly record struct ProjectileStep(Vector3 Position, Vector3 Velocity, float Remaining, int Impacts)
{
    /// <summary>
    /// Sweep a fixed-orientation projectile, continuing after each contact with the velocity returned by respond.
    /// Return zero to stop. The default response is an elastic reflection. A second consecutive zero-time
    /// contact stops the sweep to prevent an infinite loop in a corner.
    /// </summary>
    public static ProjectileStep Sweep(RigidWorld world, in RigidShape shape, Vector3 position, Vector3 velocity,
        float seconds = Physics3D.TickSeconds, int maxImpacts = 4, Func<ProjectileImpact, Vector3>? respond = null,
        RigidFilter? filter = null, Quaternion? orientation = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (!(seconds >= 0) || !float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!Physics3D.Finite(position) || !Physics3D.Finite(velocity)) throw new ArgumentException("Expected finite motion.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxImpacts);
        float remaining = seconds;
        int count = 0;
        bool stalled = false;
        while (remaining > 0 && velocity != Vector3.Zero && count < maxImpacts)
        {
            var move = RigidMath.Scale(velocity, remaining);
            if (!world.CastShape(shape, position, position + move, out var hit, orientation, filter))
                return new(position + move, velocity, 0, count);
            float used = hit.Fraction * remaining;
            if (remaining - used == remaining && stalled) return new(position, default, remaining, count);
            stalled = remaining - used == remaining;
            position += RigidMath.Scale(move, hit.Fraction);
            remaining -= used;
            count++;
            velocity = respond == null
                ? velocity - RigidMath.Scale(hit.Normal, 2 * RigidMath.Dot(velocity, hit.Normal))
                : respond(new(hit, velocity, seconds - remaining));
            if (!Physics3D.Finite(velocity)) throw new InvalidOperationException("Expected a finite impact velocity.");
        }
        return new(position, velocity, remaining, count);
    }
}
