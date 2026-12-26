using System.Numerics;
using static System.MathF;

// Whoever changes the shape here has it made ahead again by prepare.sh, which looks for the words "float Stands(". See Pass/RootsAhead.cs.
namespace MantisProject.Homes;

/// <summary>
/// The skin of a shape that is known only by its distances: less than nothing inside, more outside. For what has grown, where one thing goes over into the next: roots, caves, wax.
/// It walks through cubes of sixteen cells, leaves out those that lie far from the skin, and works on all of them at once where the machine can.
/// </summary>
internal static class Grown
{
    private const int N = 16;
    /// <summary>The shape near one cube. It is asked for each cube once, so that it can leave out what is far away from it.</summary>
    /// <param name="Far">The distance at a point.</param>
    /// <param name="Whose">Which part the skin belongs to there: less than 0 for the ground, which gives way where a triangle touches both.</param>
    /// <param name="Bare">Whatever else is asked for a point of the skin, from 0 to 1.</param>
    public readonly record struct Near(Func<Vector3, float> Far, Func<Vector3, int> Whose, Func<Vector3, float>? Bare = null);

    /// <param name="near">Gives the shape around a middle for a cube with this half diagonal, or nothing if the skin does not come near it.</param>
    /// <param name="keep">Whether a triangle around this point is ever seen.</param>
    public static (Vector3[] Points, Vector3[] Normals, float[] Bare, (int A, int B, int C, int Part)[] Faces) Skin(Vector3 low, Vector3 high, float cell, Func<Vector3, float, Near?> near, Func<Vector3, bool>? keep = null)
    {
        float wide = N * cell; int nx = (int)Ceiling((high.X - low.X) / wide), ny = (int)Ceiling((high.Y - low.Y) / wide), nz = (int)Ceiling((high.Z - low.Z) / wide); var made = new (List<Vector3> P, List<Vector3> N, List<float> B, List<(int, int, int, int)> F)?[nx * ny * nz];
        void Cube(int which)
        {
            int cx = which % nx, cy = which / nx % ny, cz = which / nx / ny; var from = low + new Vector3(cx, cy, cz) * wide; if (near(from + new Vector3(wide / 2), wide * .87f + cell * 2) is not { } shape) return;
            const int S = N + 2; var d = new float[S * S * S]; bool some = false, none = false;
            // The first corner lies one cell before the cube, so that the faces on its border find the cells beside them.
            Vector3 At(int i, int j, int k) => from + new Vector3(i - 1, j - 1, k - 1) * cell; for (int k = 0; k < S; k++) for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { float v = d[(k * S + j) * S + i] = shape.Far(At(i, j, k)); if (v < 0) some = true; else none = true; }
            if (!some || !none) return; var points = new List<Vector3>(); var normals = new List<Vector3>(); var bare = new List<float>(); var faces = new List<(int, int, int, int)>(); var parts = new List<int>(); var of = new int[(N + 1) * (N + 1) * (N + 1)]; Array.Fill(of, -1); Span<float> c = stackalloc float[8];
            for (int k = 0; k <= N; k++) for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++)
            {
                int inside = 0; for (int q = 0; q < 8; q++) { c[q] = d[((k + (q >> 2)) * S + j + (q >> 1 & 1)) * S + i + (q & 1)]; if (c[q] < 0) inside++; } if (inside is 0 or 8) continue;
                var sum = Vector3.Zero; int cut = 0; for (int q = 0; q < 8; q++) for (int bit = 1; bit < 8; bit <<= 1) { if ((q & bit) != 0) continue; float a = c[q], b = c[q | bit]; if (a < 0 == b < 0) continue; float t = a / (a - b); var p = new Vector3(q & 1, q >> 1 & 1, q >> 2); if (bit == 1) p.X = t; else if (bit == 2) p.Y = t; else p.Z = t; sum += p; cut++; }
                var at = At(i, j, k) + sum / cut * cell; float e = cell * .35f; Vector3 Slope(Vector3 p) => new(shape.Far(p + new Vector3(e, 0, 0)) - shape.Far(p - new Vector3(e, 0, 0)), shape.Far(p + new Vector3(0, e, 0)) - shape.Far(p - new Vector3(0, e, 0)), shape.Far(p + new Vector3(0, 0, e)) - shape.Far(p - new Vector3(0, 0, e)));
                // The middle of the cuts lies a little beside the skin. One step along the slope brings it there.
                var g = Slope(at); float l = g.Length(); if (l > 1e-6f) { var step = -shape.Far(at) * 2 * e / l * (g / l); float s = step.Length(); if (s > cell * .5f) step *= cell * .5f / s; at += step; g = Slope(at); l = g.Length(); }
                of[(k * (N + 1) + j) * (N + 1) + i] = points.Count; points.Add(at); normals.Add(l > 1e-6f ? g / l : Vector3.UnitY); parts.Add(shape.Whose(at)); bare.Add(shape.Bare?.Invoke(at) ?? 1);
            }
            int Of(int i, int j, int k) => of[(k * (N + 1) + j) * (N + 1) + i];
            void Face(int a, int b, int e, int f, bool turn)
            {
                if (a < 0 || b < 0 || e < 0 || f < 0) return; if (keep != null && !keep((points[a] + points[e]) / 2)) return; void Three(int x, int y, int z) { int p = parts[x], q = parts[y], r = parts[z], own = q == r ? q : p; if (own < 0) own = Math.Max(p, Math.Max(q, r)); faces.Add(turn ? (x, z, y, own) : (x, y, z, own)); }
                // Along the shorter one of its diagonals, so that ridges stay ridges.
                if (Vector3.DistanceSquared(points[a], points[e]) <= Vector3.DistanceSquared(points[b], points[f])) { Three(a, b, e); Three(a, e, f); } else { Three(a, b, f); Three(b, e, f); }
            }
            for (int k = 1; k <= N; k++) for (int j = 1; j <= N; j++) for (int i = 1; i <= N; i++)
            {
                float v = d[(k * S + j) * S + i]; bool here = v < 0;
                if (here != d[(k * S + j) * S + i + 1] < 0) Face(Of(i, j - 1, k - 1), Of(i, j, k - 1), Of(i, j, k), Of(i, j - 1, k), !here);
                if (here != d[(k * S + j + 1) * S + i] < 0) Face(Of(i - 1, j, k - 1), Of(i - 1, j, k), Of(i, j, k), Of(i, j, k - 1), !here);
                if (here != d[((k + 1) * S + j) * S + i] < 0) Face(Of(i - 1, j - 1, k), Of(i, j - 1, k), Of(i, j, k), Of(i - 1, j, k), !here);
            }
            made[which] = (points, normals, bare, faces);
        }
        if (OperatingSystem.IsBrowser()) for (int i = 0; i < made.Length; i++) Cube(i); else Backstage.For(0, made.Length, Cube);
        var all = new List<Vector3>(); var ways = new List<Vector3>(); var bares = new List<float>(); var skin = new List<(int, int, int, int)>(); foreach (var one in made) if (one is var (p, n, b0, f)) { int at = all.Count; all.AddRange(p); ways.AddRange(n); bares.AddRange(b0); foreach (var (a, b, c, part) in f) skin.Add((a + at, b + at, c + at, part)); } return ([.. all], [.. ways], [.. bares], [.. skin]);
    }

    // ---------------------------------------------------------------- numbers for shapes

    private static float Dot_(int x, int y, int z, uint seed) { uint h = (uint)x * 0x8da6b343u ^ (uint)y * 0xd8163841u ^ (uint)z * 0xcb1ab31fu ^ seed * 0x9e3779b9u; h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; return (h & 0xffffff) / 8388607.5f - 1; }
    /// <summary>Smooth noise from -1 to 1 in space.</summary>
    public static float Noise(Vector3 p, uint seed)
    {
        float fx = Floor(p.X), fy = Floor(p.Y), fz = Floor(p.Z); int x = (int)fx, y = (int)fy, z = (int)fz; float u = p.X - fx, v = p.Y - fy, w = p.Z - fz; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w); float L(float a, float b, float t) => a + (b - a) * t;
        return L(L(L(Dot_(x, y, z, seed), Dot_(x + 1, y, z, seed), u), L(Dot_(x, y + 1, z, seed), Dot_(x + 1, y + 1, z, seed), u), v), L(L(Dot_(x, y, z + 1, seed), Dot_(x + 1, y, z + 1, seed), u), L(Dot_(x, y + 1, z + 1, seed), Dot_(x + 1, y + 1, z + 1, seed), u), v), w);
    }
    /// <summary>The smaller of two distances, with a soft fold between them that is <paramref name="k"/> metres wide.</summary>
    public static float Both(float a, float b, float k) { float h = Max(k - Abs(a - b), 0) / k; return Min(a, b) - h * h * k * .25f; }
    /// <summary>The larger of two distances, with a soft edge.</summary>
    public static float Only(float a, float b, float k) => -Both(-a, -b, k);
}
