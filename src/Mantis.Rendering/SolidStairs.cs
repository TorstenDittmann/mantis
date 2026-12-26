using Mantis.Core;

namespace Mantis.Rendering;

public sealed partial class Solid
{
    /// <summary>
    /// A curved or spiral flight around Y. The first tread begins on +X and positive degrees turn
    /// toward -Z. Each tread is a closed wedge with an identical convex collider. A full turn can
    /// pass above an earlier one. Leave at least the character's height between flights.
    /// </summary>
    public static Solid SpiralStairs(int steps, float innerRadius, float width, float rise, float degrees, float? thickness = null)
    {
        ShapeMath.Count(steps, 1, nameof(steps));
        ShapeMath.Positive(innerRadius, nameof(innerRadius));
        ShapeMath.Positive(width, nameof(width));
        ShapeMath.Positive(rise, nameof(rise));
        double depth = thickness ?? rise;
        if (!(depth > 0 && depth <= rise)) throw new ArgumentOutOfRangeException(nameof(thickness));
        if (!(Math.Abs(degrees) > 0 && Math.Abs(degrees) <= steps * 90))
            throw new ArgumentOutOfRangeException(nameof(degrees), "Turn more than zero and at most 90 degrees per step.");
        double turn = degrees / (360d * steps), outer = innerRadius + (double)width;
        return new(_ => Build(), Parts, () => 0, Math.Max(outer, (double)steps * rise));

        void Tread(int step, Span<Double3> p)
        {
            double a = step * turn, b = (step + 1) * turn;
            if (turn < 0) (a, b) = (b, a);
            double top = (step + 1d) * rise;
            Double3 Corner(double t, double r) => new(ShapeMath.Cos(t) * r, top, -ShapeMath.Sin(t) * r);
            p[0] = Corner(a, innerRadius);
            p[1] = Corner(a, outer);
            p[2] = Corner(b, outer);
            p[3] = Corner(b, innerRadius);
            for (int i = 0; i < 4; i++) p[i + 4] = p[i] - new Double3(0, depth, 0);
        }

        RigidShape[] Parts()
        {
            var parts = new RigidShape[steps];
            Span<Double3> p = stackalloc Double3[8];
            for (int i = 0; i < steps; i++)
            {
                Tread(i, p);
                parts[i] = ShapeParts.Hull(p) ?? throw new ArgumentException("The tread is too thin for a collider.");
            }
            return parts;
        }

        MeshLevel Build()
        {
            var mesh = new SolidMesh();
            Span<Double3> p = stackalloc Double3[8];
            for (int i = 0; i < steps; i++)
            {
                Tread(i, p);
                Face(p[0], p[1], p[2], p[3]);
                Face(p[7], p[6], p[5], p[4]);
                for (int j = 0; j < 4; j++)
                {
                    int next = (j + 1) % 4;
                    Face(p[next], p[j], p[j + 4], p[next + 4]);
                }
            }
            return mesh.Finish();

            void Face(Double3 a, Double3 b, Double3 c, Double3 d)
            {
                var normal = Double3.Cross(b - a, d - a).Unit();
                var right = (d - a).Unit();
                var down = Double3.Cross(right, normal);
                mesh.Grid(2, 2, (x, y) =>
                {
                    var at = y == 0 ? (x == 0 ? a : d) : (x == 0 ? b : c);
                    return (at, normal, new(Double3.Dot(at - a, right), Double3.Dot(at - a, down)));
                });
            }
        }
    }
}
