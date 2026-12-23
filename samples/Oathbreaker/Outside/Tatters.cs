using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>Cloth and leather as a sheet with two sides, torn where a test says so.</summary>
internal static class Tatters
{
    /// <summary>
    /// A sheet through points for u and v from 0 to 1. Cells for which <paramref name="torn"/> holds are missing, and the edge of a tear runs in threads.
    /// The UV carries metres, <paramref name="size"/> wide and tall. <paramref name="free"/> says how far the wind may move it, less than a half before a wall.
    /// </summary>
    public static void Sheet(Shape shape, int level, int across, int up, Func<float, float, Vector3> stand, Func<float, float, bool> torn, Vector2 size, int seed, float thick = .006f, float open = 1, float free = .5f)
    {
        int step = level == 0 ? 1 : level == 1 ? 2 : 4, nu = across / step, nv = up / step, w = nu + 1; var at = new Vector3[w * (nv + 1)]; var normal = new Vector3[at.Length]; var gone = new bool[nu * nv];
        for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) at[j * w + i] = stand(i / (float)nu, j / (float)nv);
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
        {
            gone[j * nu + i] = torn((i + .5f) / nu, (j + .5f) / nv); Vector3 a = at[j * w + i], b = at[j * w + i + 1], c = at[(j + 1) * w + i + 1], d = at[(j + 1) * w + i], n = Vector3.Cross(c - a, d - b); foreach (int k in (int[])[j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i]) normal[k] += n;
        }
        // Points on the edge of a hole wander, so that the tear is not a staircase.
        for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++)
        {
            int holes = 0, all = 0; Vector2 pull = default; for (int b = -1; b <= 0; b++) for (int a = -1; a <= 0; a++) { int x = i + a, y = j + b; if (x < 0 || y < 0 || x >= nu || y >= nv) continue; all++; if (gone[y * nu + x]) { holes++; pull += new Vector2(a + .5f, b + .5f); } }
            normal[j * w + i] = normal[j * w + i].LengthSquared() > 1e-14f ? Vector3.Normalize(normal[j * w + i]) : Vector3.UnitY; if (holes == 0 || holes == all) continue;
            var dice = new Dice(seed, i, j); float u = (i + pull.X * dice.Range(-.9f, .9f) + dice.Swing(.25f)) / nu, v = (j + pull.Y * dice.Range(-.9f, .9f) + dice.Swing(.25f)) / nv; at[j * w + i] = stand(Math.Clamp(u, 0, 1), Math.Clamp(v, 0, 1));
        }
        for (int face = 0; face < 2; face++)
        {
            int first = shape.Vertices.Count; float s = face == 0 ? 1 : -1;
            for (int k = 0; k < at.Length; k++) shape.Add(at[k] + normal[k] * thick * .5f * s, normal[k] * s, new Skin(open, free, .3f).Color, new(k % w / (float)nu * size.X, k / w / (float)nv * size.Y));
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
            {
                if (gone[j * nu + i]) continue; uint a = (uint)(first + j * w + i), b = a + 1, d = a + (uint)w, c = d + 1; if (face == 0) shape.Quad(a, b, c, d); else shape.Quad(b, a, d, c);
            }
        }
    }
}
