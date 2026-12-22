using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Something that cloth cannot pass, in world space. Pass the same colliders in the same order each tick, so that the
/// cloth meets them along the way when they move.
/// </summary>
public readonly record struct ClothCollider
{
    internal enum Shape { Capsule, Plane, Box }

    internal Shape Kind { get; init; }
    internal Vector3 A { get; init; }
    internal Vector3 B { get; init; }
    internal float RadiusA { get; init; }
    internal float RadiusB { get; init; }
    internal Quaternion Turn { get; init; }

    public static ClothCollider Sphere(Vector3 center, float radius) => Capsule(center, center, radius);

    /// <summary>A limb between two points.</summary>
    public static ClothCollider Capsule(Vector3 from, Vector3 to, float radius) => Capsule(from, to, radius, radius);

    /// <summary>A limb that gets thinner. The radius changes evenly from one end to the other.</summary>
    public static ClothCollider Capsule(Vector3 from, Vector3 to, float fromRadius, float toRadius)
    {
        if (!(fromRadius >= 0 && toRadius >= 0 && float.IsFinite(fromRadius + toRadius))) throw new ArgumentException("Expected finite radii of at least zero.");
        return Checked(new() { Kind = Shape.Capsule, A = from, B = to, RadiusA = fromRadius, RadiusB = toRadius, Turn = Quaternion.Identity });
    }

    /// <summary>Flat ground or a wall. The cloth stays on the side that the normal points to.</summary>
    public static ClothCollider Plane(Vector3 point, Vector3 normal)
    {
        var unit = RigidMath.Normalize(normal);
        if (unit == default) throw new ArgumentException("Expected a normal with a length.", nameof(normal));
        return Checked(new() { Kind = Shape.Plane, A = point, B = unit, Turn = Quaternion.Identity });
    }

    public static ClothCollider Box(Vector3 center, Vector3 halfSize, Quaternion rotation)
    {
        if (!(halfSize.X > 0 && halfSize.Y > 0 && halfSize.Z > 0)) throw new ArgumentException("Expected a positive size.", nameof(halfSize));
        return Checked(new() { Kind = Shape.Box, A = center, B = halfSize, Turn = RigidMath.Normalize(rotation) });
    }

    private static ClothCollider Checked(ClothCollider c) => ClothDesign.Finite(c.A) && ClothDesign.Finite(c.B)
        && float.IsFinite(c.Turn.X + c.Turn.Y + c.Turn.Z + c.Turn.W) ? c : throw new ArgumentException("Expected finite positions.");

    internal static ClothCollider Between(in ClothCollider from, in ClothCollider to, float t)
    {
        if (from.Kind != to.Kind || from == to) return to;
        var a = from.A + RigidMath.Scale(to.A - from.A, t);
        var b = from.B + RigidMath.Scale(to.B - from.B, t);
        if (to.Kind == Shape.Plane) b = RigidMath.Normalize(b);
        var (p, q) = (from.Turn, to.Turn);
        float side = p.X * q.X + p.Y * q.Y + p.Z * q.Z + p.W * q.W < 0 ? -t : t;
        var turn = RigidMath.Normalize(new Quaternion(p.X * (1 - t) + q.X * side, p.Y * (1 - t) + q.Y * side, p.Z * (1 - t) + q.Z * side, p.W * (1 - t) + q.W * side));
        return to with { A = a, B = b, Turn = turn };
    }

    internal ClothCollider Moved(in Matrix4x4 move, Quaternion turn) => this with
    {
        A = ClothDesign.Transform(A, move),
        B = Kind switch { Shape.Capsule => ClothDesign.Transform(B, move), Shape.Plane => RigidMath.Rotate(turn, B), _ => B },
        Turn = RigidMath.Normalize(RigidMath.Multiply(turn, Turn)),
    };

    // How deep a point with some room around it lies inside, and the way out.
    internal float Depth(Vector3 p, float room, out Vector3 normal)
    {
        switch (Kind)
        {
            case Shape.Plane:
                normal = B;
                return room - RigidMath.Dot(p - A, B);
            case Shape.Capsule:
            {
                var along = B - A;
                float length = RigidMath.Dot(along, along);
                float t = length > 0 ? Math.Clamp(RigidMath.Dot(p - A, along) / length, 0, 1) : 0;
                float radius = RadiusA + (RadiusB - RadiusA) * t + room;
                var away = p - A - RigidMath.Scale(along, t);
                float square = RigidMath.Dot(away, away);
                if (square >= radius * radius) { normal = default; return 0; }
                float distance = MathF.Sqrt(square);
                normal = distance > 1e-6f ? RigidMath.Scale(away, 1 / distance) : Vector3.UnitY;
                return radius - distance;
            }
            default:
            {
                var local = RigidMath.Rotate(RigidMath.Conjugate(Turn), p - A);
                float x = B.X + room - MathF.Abs(local.X), y = B.Y + room - MathF.Abs(local.Y), z = B.Z + room - MathF.Abs(local.Z);
                if (!(x > 0 && y > 0 && z > 0)) { normal = default; return 0; }
                var (depth, axis) = x <= y && x <= z ? (x, new Vector3(local.X < 0 ? -1 : 1, 0, 0))
                    : y <= z ? (y, new Vector3(0, local.Y < 0 ? -1 : 1, 0)) : (z, new Vector3(0, 0, local.Z < 0 ? -1 : 1));
                normal = RigidMath.Rotate(Turn, axis);
                return depth;
            }
        }
    }
}
