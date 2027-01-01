using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Round meshes with a color for each place. They only change the picture.</summary>
internal static class Shells
{
    /// <summary>
    /// A closed surface around the Y axis. Rows run from the top (0) to the bottom (1) and sides once around. The
    /// normals follow from the shape.
    /// </summary>
    private static Mesh Make(int sides, int rows, Func<float, float, Vector3> at, Func<Vector3, Vector3>? color = null)
    {
        var vertices = new Vertex[(rows + 1) * (sides + 1)];
        var indices = new List<uint>();
        for (int r = 0; r <= rows; r++)
            for (int s = 0; s <= sides; s++)
            {
                float v = (float)r / rows, a = Tau * (s % sides) / sides;
                var p = r == 0 || r == rows ? at(v, 0) : at(v, a);
                const float step = .004f;
                float mid = Math.Clamp(v, step, 1 - step);
                var n = Vector3.Cross(at(mid, a + step) - at(mid, a - step), at(mid + step / 2, a) - at(mid - step / 2, a));
                n = r == 0 ? Vector3.UnitY : r == rows ? -Vector3.UnitY : Vector3.Normalize(n);
                vertices[r * (sides + 1) + s] = new(p, n, new(color?.Invoke(p) ?? Vector3.One, 1), new((float)s / sides * 2, v));
                if (r == rows || s == sides) continue;
                uint i = (uint)(r * (sides + 1) + s), below = i + (uint)sides + 1;
                if (r > 0) indices.AddRange([i, i + 1, below]);
                if (r + 1 < rows) indices.AddRange([i + 1, below + 1, below]);
            }
        return new(vertices, [.. indices]);
    }

    private static Vector3 Ball(float v, float a) => new(Sin(PI * v) * Cos(a), Cos(PI * v), Sin(PI * v) * Sin(a));

    public static Mesh Egg(Vector3 radii) => Make(32, 16, (v, a) => Ball(v, a) * radii);

    /// <summary>A column with 20 grooves, slightly slimmer at the top.</summary>
    public static Mesh Fluted(float radius, float height)
    {
        const int rows = 26;
        return Make(120, rows, (v, a) =>
        {
            // The first and the last row lie in the middle of the flat ends.
            float along = Math.Clamp((v * rows - 1) / (rows - 2), 0, 1);
            float r = v * rows < .5f || v * rows > rows - .5f ? 0 : radius * (.9f + .1f * along) * (1 - .055f * Abs(Sin(10 * a)));
            return new(r * Cos(a), height * (.5f - along), r * Sin(a));
        });
    }

    public static Mesh Fruit(Vector3 radii, Func<Vector3, Vector3> color, float dimple = 0, float bumps = 0) => Make(56, 30, (v, a) =>
    {
        var n = Ball(v, a);
        // An apple sinks in around its stem.
        float r = 1 - dimple * (Exp(-26 * v * v) + .55f * Exp(-26 * (1 - v) * (1 - v)));
        if (bumps > 0) r += bumps * (SeededNoise.Value(n * 13, 5) - .5f);
        return n * radii * r;
    }, color);

    /// <summary>A bush or a crown, with leaves as noise.</summary>
    public static Mesh Crown(Func<float, float> width, float height, uint seed, int sides, int rows) => Make(sides, rows, (v, a) =>
    {
        float y = height * (1 - v), r = width(1 - v);
        var p = new Vector3(Cos(a) * r, y, Sin(a) * r);
        // Broad upward sprays give a readable silhouette. Reserve the small detail for color.
        float leaves = .22f * SeededNoise.Fractal(p * new Vector3(2.4f, 1.8f, 2.4f), 3, seed, .42f);
        return p * new Vector3(1 + leaves, 1, 1 + leaves);
    }, p =>
    {
        float tone = SeededNoise.Fractal(p * 9, 3, seed + 1) * .6f + .24f + .43f * p.Y / height;
        return Vector3.Lerp(new(.007f, .026f, .023f), new(.069f, .135f, .056f), Math.Clamp(tone, 0, 1));
    });
}
