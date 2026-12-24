using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Everything beyond the ground that is resident for drawing: hills with woods that are only a color, and mountains around
/// them. One mesh with fine cells in the middle and wide ones at the horizon.
/// </summary>
internal static class Country
{
    /// <summary>Halfway between the village and the depot.</summary>
    private static readonly Vector2 Middle = new(35, 0);
    private static readonly TerrainNoise Peaks = new(19, 0, new TerrainLayer(780, 118, 6, Ridged: true)), Foothills = new(23, 0, new TerrainLayer(260, 26, 3)),
        Woods = new(29, 0, new TerrainLayer(90, 1, 3)), Evergreens = new(37, 0, new TerrainLayer(140, 1, 2));

    private static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    private static float Height(float x, float z)
    {
        float away = Vector2.Distance(new(x, z), Middle), far = Smooth((away - 520) / 900);
        // It dives below the ground that is always there, and just below the rest.
        float height = ProjectGame.Height(x, z) - 1.2f - 14 * (1 - Smooth((away - 105) / 40));
        return height + 6 * Smooth((away - 210) / 80) + far * MathF.Max(0, Peaks.Height(x, z) - 45) + Smooth((away - 260) / 300) * MathF.Max(0, 10 + Foothills.Height(x, z));
    }

    public static Mesh Create(ShaderMaterial shading)
    {
        const int half = 84;
        var at = new float[2 * half + 1];
        float step = 8;
        for (int i = 1; i <= half; i++)
        {
            if (i > 40) step *= 1.06f;
            (at[half + i], at[half - i]) = (at[half + i - 1] + step, at[half - i + 1] - step);
        }
        int n = at.Length;
        var points = new Vector3[n * n];
        Parallel.For(0, n, j =>
        {
            for (int i = 0; i < n; i++) points[j * n + i] = new(at[i] + Middle.X, Height(at[i] + Middle.X, at[j]), at[j]);
        });
        var vertices = new Vertex[n * n];
        var indices = new List<uint>();
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                Vector3 a = points[j * n + Math.Max(i - 1, 0)], b = points[j * n + Math.Min(i + 1, n - 1)], c = points[Math.Max(j - 1, 0) * n + i], d = points[Math.Min(j + 1, n - 1) * n + i];
                var p = points[j * n + i];
                var normal = Vector3.Normalize(Vector3.Cross(d - c, b - a));
                float away = Vector2.Distance(new(p.X, p.Z), Middle);
                // Rock where it is steep or high, and snow that lasts all year on the highest slopes.
                float rock = Math.Clamp((p.Y - 80) / 60 + (1 - normal.Y) * 1.4f - .1f, 0, 1), snow = Math.Clamp((p.Y - 125) / 50 - (1 - normal.Y) * .8f, 0, 1);
                float wood = Math.Clamp(.62f + Woods.Height(p.X, p.Z) * .7f + .3f * Smooth((away - 200) / 100), 0, 1);
                float evergreen = Math.Clamp(.36f + Evergreens.Height(p.X, p.Z) * .6f + MathF.Max(0, p.Y - 35) / 60, 0, 1);
                vertices[j * n + i] = new(p, normal, new(wood, evergreen, rock, snow), default);
                if (i == 0 || j == 0) continue;
                uint k = (uint)(j * n + i), up = k - (uint)n;
                indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
            }
        return new(vertices, [.. indices]) { Shading = shading };
    }
}
