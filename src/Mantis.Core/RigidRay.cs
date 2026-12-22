using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>Where a ray meets a body. The fraction runs from zero at its start to one at its end.</summary>
public readonly record struct RigidRayHit(int Body, float Fraction, Vector3 Point, Vector3 Normal);

public sealed partial class RigidWorld
{
    /// <summary>
    /// Find the first static body or terrain between two points. Shapes that contain the start do not count, and neither do
    /// kinematic, dynamic or disabled bodies.
    /// </summary>
    public bool CastStatic(Vector3 from, Vector3 to, out RigidRayHit hit)
    {
        if (!Physics3D.Finite(from) || !Physics3D.Finite(to)) throw new ArgumentException("Expected finite points.");
        var d = to - from;
        Vector3 min = Vector3.Min(from, to), max = Vector3.Max(from, to);
        hit = new(-1, 1, to, default);
        foreach (var part in _parts)
        {
            if (part.Min.X > max.X || part.Max.X < min.X || part.Min.Y > max.Y || part.Max.Y < min.Y || part.Min.Z > max.Z || part.Max.Z < min.Z ||
                _bodies[part.Body] is not { Motion: RigidMotion.Static, Disabled: false }) continue;
            float enter = -1, exit = 1;
            var normal = Vector3.Zero;
            if (part.Shape.Hull is null)
            {
                var m = from - part.Center;
                float a = Dot(d, d), b = Dot(m, d), c = Dot(m, m) - part.Shape.Radius * part.Shape.Radius, root = b * b - a * c;
                if (c <= 0 || b >= 0 || root < 0) continue;
                enter = (-b - MathF.Sqrt(root)) / a;
                normal = RigidMath.Normalize(m + Scale(d, enter));
            }
            else
                for (int f = 0; f < part.Normals.Length; f++)
                {
                    float gap = Dot(part.Normals[f], from) - part.Offsets[f], speed = Dot(part.Normals[f], d);
                    if (speed == 0)
                    {
                        if (gap > 0) exit = -1;
                    }
                    else if (speed < 0)
                    {
                        if (-gap / speed > enter) (enter, normal) = (-gap / speed, part.Normals[f]);
                    }
                    else exit = MathF.Min(exit, -gap / speed);
                }
            if (enter >= 0 && enter <= exit && enter < hit.Fraction) hit = new(part.Body, enter, from + Scale(d, enter), normal);
        }
        CastGround(from, to, ref hit);
        return hit.Body >= 0;
    }
}
