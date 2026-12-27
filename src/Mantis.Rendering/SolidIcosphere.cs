using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

public sealed partial class Solid
{
    /// <summary>
    /// An icosahedron centered at the origin, with its corners on a sphere of the given radius. Each subdivision
    /// (0 to 6) splits every face into four flat triangles. The collider is the hull up to one subdivision, then a sphere.
    /// </summary>
    public static Solid Icosphere(float radius, int subdivisions = 0)
    {
        ShapeMath.Positive(radius, nameof(radius));
        if (subdivisions is < 0 or > 6) throw new ArgumentOutOfRangeException(nameof(subdivisions));
        int steps = 1 << subdivisions;
        return new(detail => IcosphereMesh(radius, ShapeMath.Steps(steps, detail, 1)), Parts, Error, 2.0 * radius);

        RigidShape[] Parts()
        {
            // Only the first two levels fit in a hull (12 and 42 corners).
            if (subdivisions > 1) return [RigidShape.Sphere(radius)];
            var points = new List<Double3>();
            IcosphereFaces(steps, (a, b, c) => points.AddRange([a * radius, b * radius, c * radius]));
            return ShapeParts.Solid([ShapeParts.Hull(points.ToArray())]);
        }

        double Error()
        {
            if (subdivisions <= 1) return 0;
            // The widest triangle is the middle one at every split. Its three unit corners have equal pairwise
            // dot products. After the split the new corners are the normalized sums of pairs of old ones.
            double dot = 1 / Math.Sqrt(5);
            for (int i = 0; i < subdivisions; i++) dot = (1 + 3 * dot) / (2 + 2 * dot);
            return radius * (1 - Math.Sqrt((1 + 2 * dot) / 3));
        }
    }

    private static MeshLevel IcosphereMesh(double radius, int steps)
    {
        // Each triangle has its own frame and three private corners. Write the final buffers in one pass.
        var vertices = new Vertex[60 * steps * steps];
        var tangents = new Vector4[vertices.Length];
        var indices = new uint[vertices.Length];
        int next = 0;
        IcosphereFaces(steps, (a, b, c) =>
        {
            var normal = Double3.Cross(b - a, c - a).Unit();
            var up = Math.Abs(normal.Y) > .9 ? new Double3(0, 0, 1) : new Double3(0, 1, 0);
            var right = Double3.Cross(up, normal).Unit();
            var down = Double3.Cross(right, normal);
            Add(a * radius);
            Add(b * radius);
            Add(c * radius);

            void Add(Double3 p)
            {
                var uv = new Vector2((float)Double3.Dot(p, right), (float)Double3.Dot(p, down));
                vertices[next] = new(p.Single, normal.Single, Vector4.One, uv);
                tangents[next] = new(right.Single, -1);
                indices[next] = (uint)next;
                next++;
            }
        });
        return new(new Mesh(vertices, indices), tangents);
    }

    private static void IcosphereFaces(int steps, Action<Double3, Double3, Double3> emit)
    {
        // A pole and a ring of five corners. The other six corners lie directly opposite.
        var pole = new Double3(0, 1, 0);
        Span<Double3> ring = stackalloc Double3[5];
        for (int i = 0; i < 5; i++) ring[i] = new Double3(2 * ShapeMath.Sin(i / 5.0), 1, 2 * ShapeMath.Cos(i / 5.0)).Unit();
        for (int i = 0; i < 5; i++)
        {
            var a = ring[i];
            var b = ring[(i + 1) % 5];
            var below = ring[(i + 3) % 5] * -1;
            Split(pole, a, b, steps);
            Split(a, below, b, steps);
            Split(pole * -1, b * -1, a * -1, steps);
            Split(a * -1, b * -1, below * -1, steps);
        }

        void Split(Double3 a, Double3 b, Double3 c, int count)
        {
            if (count == 1)
            {
                emit(a, b, c);
                return;
            }
            Double3 ab = (a + b).Unit(), bc = (b + c).Unit(), ca = (c + a).Unit();
            Split(a, ab, ca, count / 2);
            Split(ab, b, bc, count / 2);
            Split(ca, bc, c, count / 2);
            Split(ab, bc, ca, count / 2);
        }
    }
}
