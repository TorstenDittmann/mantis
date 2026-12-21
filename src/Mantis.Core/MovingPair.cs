using System.Numerics;

namespace Mantis.Core;

public static partial class Physics3D
{
    internal static void Validate(in MovingBox box)
    {
        var half = box.Bounds.HalfSize;
        if (!Finite(box.Velocity) || !Finite(box.Bounds.Center) || !Finite(half) ||
            half.X <= 0 || half.Y <= 0 || half.Z <= 0)
            throw new ArgumentException("Expected a finite moving box with positive dimensions.");
    }

    /// <summary>
    /// Advance one isolated pair over a full tick. Use one continuous frictionless impact with
    /// a mass-weighted normal impulse. The returned normal points from B toward A.
    /// </summary>
    public static PhysicsContact MovePair(ref MovingBox a, float massA, ref MovingBox b, float massB,
        float seconds = TickSeconds, float restitution = 0)
    {
        Validate(a);
        Validate(b);
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!float.IsFinite(massA) || massA <= 0) throw new ArgumentOutOfRangeException(nameof(massA));
        if (!float.IsFinite(massB) || massB <= 0) throw new ArgumentOutOfRangeException(nameof(massB));
        if (!float.IsFinite(restitution) || restitution is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(restitution));

        var pa = a.Bounds.Center;
        var pb = b.Bounds.Center;
        var va = a.Velocity;
        var vb = b.Velocity;
        var extent = a.Bounds.HalfSize + b.Bounds.HalfSize;
        PhysicsContact contact = default;
        if (Sweep(pa - pb, (va - vb) * seconds, -extent, extent, out var hit))
        {
            float elapsed = seconds * hit.Time;
            pa += va * elapsed;
            pb += vb * elapsed;
            seconds -= elapsed;
            // Use double for the denominator to keep finite large masses usable.
            double total = (double)massA + massB;
            float shareA = (float)(massB / total), shareB = (float)(massA / total);
            float correction = hit.Plane - (pa[hit.Axis] - pb[hit.Axis]);
            pa[hit.Axis] += shareA * correction;
            pb[hit.Axis] -= shareB * correction;
            float inward = MathF.Max(0, -Vector3.Dot(va - vb, hit.Normal));
            var change = hit.Normal * ((1 + restitution) * inward);
            va += shareA * change;
            vb -= shareB * change;
            contact = new(true, hit.Normal.Y > 0, hit.Normal.Y == 0, hit.Normal, inward);
        }
        a = new(new(pa + va * seconds, a.Bounds.HalfSize), va);
        b = new(new(pb + vb * seconds, b.Bounds.HalfSize), vb);
        return contact;
    }
}
