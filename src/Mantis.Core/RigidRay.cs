using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>Where a ray or a moving shape meets a body. The fraction runs from zero at its start to one at its end.</summary>
public readonly record struct RigidRayHit(int Body, float Fraction, Vector3 Point, Vector3 Normal)
{
    /// <summary>Which of the body's shapes was hit, in the order they were added.</summary>
    public int Shape { get; init; }
}

public sealed partial class RigidWorld
{
    /// <summary>
    /// Find the first static body or terrain between two points. Shapes that contain the start do not count, and neither do
    /// kinematic, dynamic or disabled bodies.
    /// </summary>
    public bool CastStatic(Vector3 from, Vector3 to, out RigidRayHit hit) =>
        CastRay(from, to, out hit, new() { Kinematic = false, Dynamic = false });

    // Where a ray enters a shape. A shape around the start does not count.
    private static bool RayInto(RigidPart part, Vector3 from, Vector3 d, float limit, out float enter, out Vector3 normal)
    {
        enter = -1;
        float exit = limit;
        normal = Vector3.Zero;
        switch (part.Shape.Kind)
        {
            case RigidShapeKind.Sphere:
                return RayIntoBall(part.Center, part.Shape.Radius, from, d, out enter, out normal) && enter <= 1;
            case RigidShapeKind.Capsule:
                return RayIntoCapsule(part.Points[0], part.Points[1], part.Shape.Radius, from, d, out enter, out normal) && enter <= 1;
            case RigidShapeKind.Mesh:
                return MeshCollision.Ray(part, from, d, out enter, out normal);
        }
        for (int f = 0; f < part.Normals.Length; f++)
        {
            float gap = Dot(part.Normals[f], from) - part.Offsets[f], speed = Dot(part.Normals[f], d);
            if (speed == 0)
            {
                if (gap > 0) return false;
            }
            else if (speed < 0)
            {
                float t = -gap / speed;
                if (t > exit) return false;
                if (t > enter) (enter, normal) = (t, part.Normals[f]);
            }
            else
            {
                exit = MathF.Min(exit, -gap / speed);
                if (exit < enter || exit < 0) return false;
            }
        }
        return enter >= 0 && enter <= exit;
    }

    private static bool RayIntoBall(Vector3 center, float radius, Vector3 from, Vector3 d, out float enter, out Vector3 normal)
    {
        (enter, normal) = (-1, default);
        var m = from - center;
        float a = Dot(d, d), b = Dot(m, d), c = Dot(m, m) - radius * radius, root = b * b - a * c;
        if (c <= 0 || b >= 0 || root < 0) return false;
        enter = (-b - MathF.Sqrt(root)) / a;
        normal = RigidMath.Normalize(m + Scale(d, enter));
        return enter >= 0;
    }

    private static bool RayIntoCapsule(Vector3 p, Vector3 q, float radius, Vector3 from, Vector3 d, out float enter, out Vector3 normal)
    {
        (enter, normal) = (float.PositiveInfinity, default);
        Vector3 along = q - p, m = from - p;
        float square = Dot(along, along);
        var aside = m - Scale(along, Math.Clamp(Dot(m, along) / square, 0, 1));
        if (Dot(aside, aside) <= radius * radius) return false;
        // The way in leads through the round side or through one of the end balls. Any later one lies inside.
        Vector3 across = d - Scale(along, Dot(d, along) / square), start = m - Scale(along, Dot(m, along) / square);
        float a = Dot(across, across), b = Dot(start, across), c = Dot(start, start) - radius * radius, root = b * b - a * c;
        if (a > 0 && b < 0 && c > 0 && root >= 0)
        {
            float t = (-b - MathF.Sqrt(root)) / a, height = Dot(m + Scale(d, t), along);
            if (t >= 0 && height >= 0 && height <= square) (enter, normal) = (t, RigidMath.Normalize(start + Scale(across, t)));
        }
        if (RayIntoBall(p, radius, from, d, out float end, out var n) && end < enter) (enter, normal) = (end, n);
        if (RayIntoBall(q, radius, from, d, out end, out n) && end < enter) (enter, normal) = (end, n);
        return !float.IsPositiveInfinity(enter);
    }
}
