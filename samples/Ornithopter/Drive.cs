using System.Numerics;
using static System.MathF;

namespace MantisProject;

// Each wheel carries two diametrically opposite crank pins. Mirror the rocker in X
// and its crank pin in XY, so the length constraint is identical on the two sides.
internal readonly record struct Drive(float Crank, float Fold, float Height, Vector3 Offset)
{
    public const float HingeX = .40f, HingeZ = .16f, Radius = .284f, RodLength = .765f;
    public Vector3 Hinge(int side) => new(side * HingeX, Height, HingeZ);
    public Vector3 Hub => new(0, Height, .57f);
    public Vector3 Pin(int side) => Hub + side * Offset;
    public Vector3 Link(int side) => Hinge(side) + Radius * new Vector3(side * Cos(Fold), 0, Sin(Fold));

    public static Drive From(float crank, float height, bool rear)
    {
        float pinAngle = crank + (rear ? PI / 2 : 0);
        var offset = new Vector3(.076f * Cos(pinAngle), .076f * Sin(pinAngle), 0);
        var d = offset + new Vector3(-HingeX, 0, .57f - HingeZ);
        // Solve |hinge + rotated arm - pin| = rod length in the XZ plane.
        float projection = (d.LengthSquared() + Radius * Radius - RodLength * RodLength) /
            (2 * Radius * Sqrt(d.X * d.X + d.Z * d.Z));
        float angle = Atan2(d.Z, d.X) - Acos(Math.Clamp(projection, -1, 1));
        return new(crank, angle, height, offset);
    }
}
