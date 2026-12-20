using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Proves that opaque geometry hides every line of sight to a world-space box.</summary>
public interface IOccluder
{
    /// <summary>
    /// True only if the box is certainly hidden from the scene's camera. Uncertain cases
    /// must return false, which keeps the draw.
    /// </summary>
    bool Occludes(Scene scene, Vector3 eye, Vector3 min, Vector3 max);
}

/// <summary>Combines occluders. A box is hidden when any one of them hides it entirely.</summary>
public sealed class Occluders(params IOccluder[] parts) : IOccluder
{
    private readonly IOccluder[] _parts = parts ?? throw new ArgumentNullException(nameof(parts));

    public bool Occludes(Scene scene, Vector3 eye, Vector3 min, Vector3 max)
    {
        foreach (var part in _parts)
            if (part.Occludes(scene, eye, min, max)) return true;
        return false;
    }
}

/// <summary>Camera occlusion counts since the depth was last rasterized.</summary>
public readonly record struct OcclusionStats(int Polygons, int Pixels, int Tests, int Occluded);

/// <summary>
/// Static boxes and simple meshes that hide camera draws behind them. Each new camera matrix
/// is rasterized on the CPU into a small depth buffer with inner-conservative coverage: a
/// pixel only takes an occluder's depth when the occluder covers the whole pixel, and it
/// stores the farthest depth of the occluder within that pixel. A box is hidden only if every
/// pixel its projection touches holds an occluder nearer than the box's nearest corner.
/// Only faces turned toward the camera occlude, using counterclockwise outward winding like
/// <see cref="Geometry.Cube"/>. Gaps narrower than a pixel, near-plane crossings and uncertain
/// cases keep the draw.
/// </summary>
public sealed class MeshOccluders : IOccluder
{
    private const int Tile = 8;
    // A depth slack for rounding in double precision. It only ever keeps a draw.
    private const double DepthSlack = 1e-9, EdgeSlack = 1e-7, MinW = 1e-6;

    private readonly List<Vector3> _points = [];
    private readonly List<(int Start, int Count)> _polygons = [];
    private readonly float[] _depth;
    private readonly float[] _tiles;
    private readonly int _tilesX, _tilesY;
    private Matrix4x4 _prepared;
    private bool _valid;
    private int _rasterized, _filled, _tests, _occluded;
    private double _front;

    public MeshOccluders(int width = 256, int height = 144)
    {
        if (width is < 8 or > 4096 || height is < 8 or > 4096)
            throw new ArgumentOutOfRangeException(nameof(width), "Expected a depth buffer between 8 and 4096 pixels per side.");
        Width = width;
        Height = height;
        _depth = new float[width * height];
        _tilesX = (width + Tile - 1) / Tile;
        _tilesY = (height + Tile - 1) / Tile;
        _tiles = new float[_tilesX * _tilesY];
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>Convex planar polygons registered so far, after merging mesh triangles into quads.</summary>
    public int PolygonCount => _polygons.Count;

    public OcclusionStats Stats => new(_rasterized, _filled, _tests, _occluded);

    /// <summary>Forget every occluder.</summary>
    public void Clear()
    {
        _points.Clear();
        _polygons.Clear();
        _valid = false;
    }

    /// <summary>Add an axis-aligned world box. It must lie inside opaque geometry drawn in the scene.</summary>
    public void AddBox(Vector3 min, Vector3 max)
    {
        if (!Finite(min) || !Finite(max) || !Vector3.LessThanOrEqualAll(min, max))
            throw new ArgumentException("Expected finite, ordered bounds.");
        AddBox(Matrix4x4.CreateScale(max - min) * Matrix4x4.CreateTranslation((min + max) * .5f));
    }

    /// <summary>Add the centered unit cube transformed by an affine matrix, like <see cref="Geometry.Cube"/>.</summary>
    public void AddBox(Matrix4x4 transform)
    {
        CheckAffine(transform);
        Span<Vector3> c = stackalloc Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            c[i] = Vector3.Transform(new((i & 1) - .5f, ((i >> 1) & 1) - .5f, ((i >> 2) & 1) - .5f), transform);
            if (!Finite(c[i])) throw new ArgumentException("Expected finite occluder corners.", nameof(transform));
        }
        ReadOnlySpan<byte> faces = [0, 2, 3, 1, 4, 5, 7, 6, 0, 1, 5, 4, 2, 6, 7, 3, 0, 4, 6, 2, 1, 3, 7, 5];
        bool mirrored = transform.GetDeterminant() < 0;
        for (int f = 0; f < 24; f += 4)
            Add([c[faces[f]], c[faces[f + 1]], c[faces[f + 2]], c[faces[f + 3]]], mirrored);
    }

    /// <summary>
    /// Add a closed or open triangle mesh, such as a simplified building shell. Pairs of
    /// coplanar triangles that share an edge become quads, so a wall split into two triangles
    /// leaves no hole along its diagonal. The mesh must lie inside opaque geometry drawn in the scene.
    /// </summary>
    public void AddMesh(Mesh mesh, Matrix4x4 transform)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        CheckAffine(transform);
        var indices = mesh.Indices;
        if (indices.Length % 3 != 0) throw new ArgumentException("Expected three indices per triangle.", nameof(mesh));
        var world = new Vector3[mesh.Vertices.Length];
        for (int i = 0; i < world.Length; i++)
        {
            world[i] = Vector3.Transform(mesh.Vertices[i].Position, transform);
            if (!Finite(world[i])) throw new ArgumentException("Expected finite occluder vertices.", nameof(mesh));
        }
        bool mirrored = transform.GetDeterminant() < 0;
        int count = indices.Length / 3;
        var used = new bool[count];
        // Flat-shaded meshes split vertices per face, so match edges by position.
        var edges = new Dictionary<(Vector3, Vector3), int>();
        for (int t = 0; t < count; t++)
        {
            if (Degenerate(t)) { used[t] = true; continue; }
            for (int e = 0; e < 3; e++)
                edges.TryAdd((P(t, e), P(t, (e + 1) % 3)), t);
        }
        for (int t = 0; t < count; t++)
        {
            if (used[t]) continue;
            used[t] = true;
            bool merged = false;
            for (int e = 0; e < 3 && !merged; e++)
            {
                Vector3 a = P(t, e), b = P(t, (e + 1) % 3), c = P(t, (e + 2) % 3);
                if (!edges.TryGetValue((b, a), out int other) || used[other]) continue;
                int k = 0;
                while (k < 3 && P(other, k) != b) k++;
                if (k == 3 || P(other, (k + 1) % 3) != a) continue;
                var d = P(other, (k + 2) % 3);
                Vector3[] quad = [c, a, d, b];
                if (!PlanarConvex(quad)) continue;
                used[other] = merged = true;
                Add(quad, mirrored);
            }
            if (!merged) Add([P(t, 0), P(t, 1), P(t, 2)], mirrored);
        }

        Vector3 P(int t, int corner) => world[indices[t * 3 + corner]];
        bool Degenerate(int t) => Vector3.Cross(P(t, 1) - P(t, 0), P(t, 2) - P(t, 0)).LengthSquared() == 0;
    }

    private static bool PlanarConvex(ReadOnlySpan<Vector3> quad)
    {
        var normal = Vector3.Zero;
        for (int i = 0; i < 4; i++) normal += Vector3.Cross(quad[i], quad[(i + 1) % 4]);
        float length = normal.Length(), size = 0;
        if (!(length > 0)) return false;
        normal /= length;
        for (int i = 0; i < 4; i++) size = MathF.Max(size, Vector3.Distance(quad[i], quad[(i + 1) % 4]));
        float offset = Vector3.Dot(normal, quad[0]);
        for (int i = 1; i < 4; i++)
            if (MathF.Abs(Vector3.Dot(normal, quad[i]) - offset) > size * 1e-4f) return false;
        for (int i = 0; i < 4; i++)
        {
            var turn = Vector3.Cross(quad[(i + 1) % 4] - quad[i], quad[(i + 2) % 4] - quad[(i + 1) % 4]);
            if (!(Vector3.Dot(turn, normal) > 0)) return false;
        }
        return true;
    }

    private void Add(ReadOnlySpan<Vector3> polygon, bool reverse)
    {
        _polygons.Add((_points.Count, polygon.Length));
        for (int i = 0; i < polygon.Length; i++) _points.Add(polygon[reverse ? polygon.Length - 1 - i : i]);
        _valid = false;
    }

    private static void CheckAffine(in Matrix4x4 m)
    {
        if (m.M14 != 0 || m.M24 != 0 || m.M34 != 0 || m.M44 != 1)
            throw new ArgumentException("Expected an affine transform.");
    }

    private static bool Finite(Vector3 p) => Vector3.AllWhereAllBitsSet(Vector3.IsFinite(p));

    public bool Occludes(Scene scene, Vector3 eye, Vector3 min, Vector3 max)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (!Finite(min) || !Finite(max) || !Vector3.LessThanOrEqualAll(min, max))
            throw new ArgumentException("Expected ordered, finite world bounds.");
        if (_polygons.Count == 0) return false;
        var matrix = scene.ViewProjection;
        // Never reuse depth from another camera: a turn or teleport rasterizes again.
        if (!_valid || matrix != _prepared) Rasterize(matrix);
        _tests++;

        double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity, near = double.PositiveInfinity;
        double x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            var clip = Transform(matrix, (i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y,
                (i & 4) == 0 ? min.Z : max.Z);
            // A box touching the near plane or the eye has no bounded projection.
            if (!(clip.W > MinW) || !(clip.Z >= 0)) return false;
            double x = (clip.X / clip.W + 1) * .5 * Width, y = (clip.Y / clip.W + 1) * .5 * Height;
            x0 = Math.Min(x0, x); x1 = Math.Max(x1, x);
            y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
            near = Math.Min(near, clip.Z / clip.W);
        }
        // Every pixel the rectangle touches, rounded outward. Off-screen parts cannot be seen.
        int px0 = (int)Math.Max(0, Math.Floor(x0 - EdgeSlack)), py0 = (int)Math.Max(0, Math.Floor(y0 - EdgeSlack));
        int px1 = (int)Math.Min(Width - 1, Math.Floor(x1 + EdgeSlack)), py1 = (int)Math.Min(Height - 1, Math.Floor(y1 + EdgeSlack));
        if (px0 > px1 || py0 > py1) return false;
        float limit = (float)(near - DepthSlack);
        if ((double)limit >= near - DepthSlack) limit = MathF.BitDecrement(limit);

        for (int ty = py0 / Tile; ty <= py1 / Tile; ty++)
            for (int tx = px0 / Tile; tx <= px1 / Tile; tx++)
            {
                if (_tiles[ty * _tilesX + tx] < limit) continue;
                int ya = Math.Max(py0, ty * Tile), yb = Math.Min(py1, ty * Tile + Tile - 1);
                int xa = Math.Max(px0, tx * Tile), xb = Math.Min(px1, tx * Tile + Tile - 1);
                for (int y = ya; y <= yb; y++)
                    for (int x = xa; x <= xb; x++)
                        if (!(_depth[y * Width + x] < limit)) return false;
            }
        _occluded++;
        return true;
    }

    private static (double X, double Y, double Z, double W) Transform(in Matrix4x4 m, double x, double y, double z) => (
        x * m.M11 + y * m.M21 + z * m.M31 + m.M41,
        x * m.M12 + y * m.M22 + z * m.M32 + m.M42,
        x * m.M13 + y * m.M23 + z * m.M33 + m.M43,
        x * m.M14 + y * m.M24 + z * m.M34 + m.M44);

    private void Rasterize(in Matrix4x4 matrix)
    {
        _prepared = matrix;
        _valid = true;
        _rasterized = _filled = _tests = _occluded = 0;
        // Right-handed perspective and parallel projections have a negative determinant and
        // keep counterclockwise outward faces counterclockwise on screen. A mirror flips both.
        _front = -Math.Sign(matrix.GetDeterminant());
        Array.Fill(_depth, float.PositiveInfinity);
        var points = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_points);
        Span<(double X, double Y, double Z, double W)> clip = stackalloc (double, double, double, double)[4];
        foreach (var (start, count) in _polygons)
        {
            bool clipped = false;
            for (int i = 0; i < count; i++)
            {
                var p = points[start + i];
                clip[i] = Transform(matrix, p.X, p.Y, p.Z);
                clipped |= !(clip[i].W > MinW) || !(clip[i].Z >= 0);
            }
            if (count == 3 || !clipped) Draw(clip[..count]);
            else
            {
                // A float quad is only nearly planar. Near-clip its two exactly planar halves.
                Draw([clip[0], clip[1], clip[2]]);
                Draw([clip[0], clip[2], clip[3]]);
            }
        }
        for (int i = 0; i < _depth.Length; i++)
            if (_depth[i] != float.PositiveInfinity) _filled++;
        for (int ty = 0; ty < _tilesY; ty++)
            for (int tx = 0; tx < _tilesX; tx++)
            {
                float far = float.NegativeInfinity;
                for (int y = ty * Tile; y < Math.Min(Height, ty * Tile + Tile); y++)
                    for (int x = tx * Tile; x < Math.Min(Width, tx * Tile + Tile); x++)
                        far = MathF.Max(far, _depth[y * Width + x]);
                _tiles[ty * _tilesX + tx] = far;
            }
    }

    private void Draw(ReadOnlySpan<(double X, double Y, double Z, double W)> source)
    {
        // Clip to the near plane (z >= 0) and to positive w. Perspective and parallel
        // projections both keep clip depth in [0, w].
        Span<(double X, double Y, double Z, double W)> a = stackalloc (double, double, double, double)[8];
        Span<(double X, double Y, double Z, double W)> b = stackalloc (double, double, double, double)[8];
        source.CopyTo(a);
        int n = ClipPlane(a[..source.Length], b, static p => p.Z);
        n = ClipPlane(b[..n], a, static p => p.W - MinW);
        if (n < 3) return;

        Span<double> x = stackalloc double[n], y = stackalloc double[n], z = stackalloc double[n];
        double area = 0;
        for (int i = 0; i < n; i++)
        {
            x[i] = (a[i].X / a[i].W + 1) * .5 * Width;
            y[i] = (a[i].Y / a[i].W + 1) * .5 * Height;
            z[i] = a[i].Z / a[i].W;
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            area += x[i] * y[j] - x[j] * y[i];
        }
        // Like the renderer, skip faces turned away from the camera. A near-clipped wall then
        // opens the same hole the camera sees instead of being patched by the far side of its box.
        if (!(area * _front > 1e-9) || !double.IsFinite(area)) return;
        double sign = Math.Sign(area);

        // Each edge as e(x, y) = ex * x + ey * y + ec, positive inside. Reject nonconvex outlines.
        Span<double> ex = stackalloc double[n], ey = stackalloc double[n], ec = stackalloc double[n];
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n, k = (i + 2) % n;
            ex[i] = -(y[j] - y[i]) * sign;
            ey[i] = (x[j] - x[i]) * sign;
            double length = Math.Sqrt(ex[i] * ex[i] + ey[i] * ey[i]);
            if (!(length > 0)) return;
            ex[i] /= length; ey[i] /= length;
            ec[i] = -(ex[i] * x[i] + ey[i] * y[i]);
            if (ex[i] * x[k] + ey[i] * y[k] + ec[i] < -1e-9) return;
        }

        // Depth plane fitted by Newell's method. Slack covers a slightly nonplanar quad, whose two
        // triangles each stay within the largest vertex residual of the plane.
        double nx = 0, ny = 0, nz = 0, cx = 0, cy = 0, cz = 0;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            nx += (y[i] - y[j]) * (z[i] + z[j]);
            ny += (z[i] - z[j]) * (x[i] + x[j]);
            nz += (x[i] - x[j]) * (y[i] + y[j]);
            cx += x[i]; cy += y[i]; cz += z[i];
        }
        if (!(Math.Abs(nz) > 1e-12)) return;
        double da = -nx / nz, db = -ny / nz, dc = cz / n - da * cx / n - db * cy / n, residual = 0;
        for (int i = 0; i < n; i++)
            residual = Math.Max(residual, Math.Abs(z[i] - (da * x[i] + db * y[i] + dc)));
        double slack = residual + DepthSlack;

        double minX = double.PositiveInfinity, maxX = double.NegativeInfinity, minY = minX, maxY = maxX;
        for (int i = 0; i < n; i++)
        {
            minX = Math.Min(minX, x[i]); maxX = Math.Max(maxX, x[i]);
            minY = Math.Min(minY, y[i]); maxY = Math.Max(maxY, y[i]);
        }
        int x0 = (int)Math.Max(0, Math.Floor(minX)), x1 = (int)Math.Min(Width - 1, Math.Ceiling(maxX) - 1);
        int y0 = (int)Math.Max(0, Math.Floor(minY)), y1 = (int)Math.Min(Height - 1, Math.Ceiling(maxY) - 1);
        if (x0 > x1 || y0 > y1) return;
        _rasterized++;
        for (int py = y0; py <= y1; py++)
            for (int px = x0; px <= x1; px++)
            {
                bool inside = true;
                // The corner of the pixel square farthest outside each edge decides coverage.
                for (int i = 0; i < n && inside; i++)
                    inside = ex[i] * (ex[i] > 0 ? px : px + 1) + ey[i] * (ey[i] > 0 ? py : py + 1) + ec[i] >= EdgeSlack;
                if (!inside) continue;
                // The farthest depth of the occluder within the pixel, rounded away from the eye.
                double far = da * (da > 0 ? px + 1 : px) + db * (db > 0 ? py + 1 : py) + dc + slack;
                float depth = (float)far;
                if (depth < far) depth = MathF.BitIncrement(depth);
                ref float stored = ref _depth[py * Width + px];
                if (depth < stored) stored = depth;
            }
    }

    private static int ClipPlane(ReadOnlySpan<(double X, double Y, double Z, double W)> input,
        Span<(double X, double Y, double Z, double W)> output,
        Func<(double X, double Y, double Z, double W), double> distance)
    {
        int count = 0;
        for (int i = 0; i < input.Length; i++)
        {
            var p = input[i];
            var q = input[(i + 1) % input.Length];
            double dp = distance(p), dq = distance(q);
            if (dp >= 0) output[count++] = p;
            if ((dp >= 0) != (dq >= 0))
            {
                double t = dp / (dp - dq);
                output[count++] = (p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t,
                    p.Z + (q.Z - p.Z) * t, p.W + (q.W - p.W) * t);
            }
        }
        return count;
    }
}
