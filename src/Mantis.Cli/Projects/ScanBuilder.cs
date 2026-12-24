using System.Numerics;
using Mantis.Rendering;
using Point = Mantis.Rendering.ScanGeometry.Point;

namespace Mantis.Cli;

/// <summary>
/// Turns one dense textured surface into the parts and levels of a <see cref="ScanGeometry"/>. The surface is cut into
/// boxes of a similar number of triangles. Each part is then simplified on its own, while the vertices that it shares
/// with other parts stay where they are, so parts at different levels always meet.
/// </summary>
internal static class ScanBuilder
{
    /// <summary>One source mesh in place. Indices follow the mesh.</summary>
    internal readonly record struct Input(Mesh Mesh, Matrix4x4 World, int Material);
    internal sealed record Settings(int Triangles, float[] Lod, bool Collision)
    {
        // Left out while it is off, so that scans without clusters keep their recipe digest.
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public bool Clusters { get; init; }
    }

    internal sealed record Result(byte[] Bytes, int SourceTriangles, int SourceVertices, int Parts, int[] LevelTriangles,
        float[] LevelErrors, float Step, int CollisionTriangles, float CollisionError)
    {
        public ClusterBuilder.Cost? Clusters { get; init; }
    }

    public static Result Build(IReadOnlyList<Input> inputs, Settings settings, byte[] materials, CancellationToken token)
    {
        float step = StepFor(inputs);
        var (points, corners, owners, uvMin, uvSize) = Quantize(inputs, step, token);
        if (corners.Length == 0) throw new InvalidDataException("The scan has no triangles with an area.");
        var ids = Positions(points, out int positions);

        var groups = Split(points, corners, owners, settings.Triangles, token);
        if (groups.Count > ScanGeometry.MaxParts)
            throw new InvalidDataException($"The scan needs {groups.Count} parts, but the limit is {ScanGeometry.MaxParts}. Use more triangles per part.");
        // A position that two parts use must stay in every level of both.
        var first = new int[positions];
        var shared = new bool[positions];
        for (int g = 0; g < groups.Count; g++)
            foreach (int t in groups[g])
                for (int c = 0; c < 3; c++)
                {
                    int id = ids[corners[t * 3 + c]];
                    if (first[id] == 0) first[id] = g + 1;
                    else if (first[id] != g + 1) shared[id] = true;
                }

        var parts = new ScanGeometry.Part[groups.Count];
        try
        {
            Parallel.For(0, parts.Length, new ParallelOptions { CancellationToken = token }, g =>
            {
                var part = groups[g];
                var used = new int[part.Length * 3];
                for (int i = 0; i < used.Length; i++) used[i] = corners[part[i / 3] * 3 + i % 3];
                parts[g] = new(owners[part[0]], new ScanReducer(points, used, ids, shared, step, uvMin, uvSize).Levels(settings.Lod, token));
            });
        }
        catch (AggregateException e) when (e.InnerExceptions is [InvalidDataException inner, ..]) { throw inner; }

        // Every part counts with the level it has, also where it could not be simplified as far as others.
        int most = parts.Max(p => p.Levels.Length);
        ScanGeometry.Level At(ScanGeometry.Part p, int level) => p.Levels[Math.Min(level, p.Levels.Length - 1)];
        var triangles = new int[most];
        var errors = new float[most];
        for (int l = 0; l < most; l++)
            (triangles[l], errors[l]) = (parts.Sum(p => At(p, l).Indices.Length / 3), parts.Max(p => At(p, l).Error));

        MeshCollider? collider = null;
        float collisionError = 0;
        if (settings.Collision)
        {
            int level = Array.FindIndex(triangles, t => t <= MeshReducer.MaxTriangles);
            if (level < 0) throw new InvalidDataException($"Collision needs a level with at most {MeshReducer.MaxTriangles} triangles. The coarsest one has {triangles[^1]}. Add a smaller ratio to 'lod'.");
            collisionError = errors[level];
            var vertices = new List<Vertex>();
            var indices = new List<uint>(triangles[level] * 3);
            foreach (var part in parts)
            {
                uint start = (uint)vertices.Count;
                foreach (var p in At(part, level).Points) vertices.Add(new(new Vector3(p.X, p.Y, p.Z) * step, Vector3.UnitY, Vector4.One, default));
                foreach (int i in At(part, level).Indices) indices.Add(start + (uint)i);
            }
            collider = MeshCollider.Build(new Mesh([.. vertices], [.. indices]), token);
        }
        byte[]? clusters = null;
        ClusterBuilder.Cost? cost = null;
        if (settings.Clusters)
        {
            var built = ClusterBuilder.Build(points, corners, owners, ids, positions, step, uvMin, uvSize, token);
            clusters = ClusterGeometry.Encode(built);
            cost = ClusterBuilder.CostOf(built, clusters.Length);
        }
        return new(ScanGeometry.Encode(parts, step, uvMin, uvSize, collider, materials, clusters), corners.Length / 3, points.Length, parts.Length,
            triangles, errors, step, collider?.TriangleCount ?? 0, collisionError) { Clusters = cost };
    }

    // A power of two keeps every position exact in a float. A 256th of an edge is far below what the picture shows.
    private static float StepFor(IReadOnlyList<Input> inputs)
    {
        var edges = new List<float>();
        float far = 0;
        long total = inputs.Sum(static i => (long)i.Mesh.IndexCount);
        int stride = (int)Math.Max(1, total / 30_000);
        foreach (var (mesh, world, _) in inputs)
        {
            foreach (ref readonly var v in mesh.Vertices.AsSpan())
            {
                var p = Vector3.Abs(Vector3.Transform(v.Position, world));
                far = MathF.Max(far, MathF.Max(p.X, MathF.Max(p.Y, p.Z)));
            }
            for (int i = 0; i + 2 < mesh.IndexCount; i += 3 * stride)
            {
                float edge = Vector3.Distance(Vector3.Transform(mesh.Vertices[mesh.Indices[i]].Position, world),
                    Vector3.Transform(mesh.Vertices[mesh.Indices[i + 1]].Position, world));
                if (edge > 0) edges.Add(edge);
            }
        }
        if (edges.Count == 0) throw new InvalidDataException("The scan has no triangles with an area.");
        edges.Sort();
        float step = MathF.ScaleB(1, (int)MathF.Floor(MathF.Log2(edges[edges.Count / 2] / 256)));
        while (far / step > 1 << 23) step *= 2;
        return step;
    }

    private static (Point[] Points, int[] Corners, int[] Owners, Vector2 UvMin, Vector2 UvSize) Quantize(IReadOnlyList<Input> inputs,
        float step, CancellationToken token)
    {
        Vector2 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var (mesh, _, _) in inputs)
            foreach (ref readonly var v in mesh.Vertices.AsSpan()) (min, max) = (Vector2.Min(min, v.UV), Vector2.Max(max, v.UV));
        var size = max - min;
        var points = new List<Point>();
        var corners = new List<int>();
        var owners = new List<int>();
        var known = new Dictionary<Point, int>();
        foreach (var (mesh, world, material) in inputs)
        {
            token.ThrowIfCancellationRequested();
            Matrix4x4.Invert(world, out var inverse);
            var normals = Matrix4x4.Transpose(inverse);
            var map = new int[mesh.VertexCount];
            for (int i = 0; i < map.Length; i++)
            {
                ref readonly var v = ref mesh.Vertices[i];
                var p = Vector3.Transform(v.Position, world) / step;
                var n = Vector3.TransformNormal(v.Normal, normals);
                var uv = (v.UV - min) / Vector2.Max(size, new(1e-20f)) * 65535;
                static uint Unorm(float f) => (uint)MathF.Round(Math.Clamp(f, 0, 1) * 255);
                var point = new Point((int)MathF.Round(p.X), (int)MathF.Round(p.Y), (int)MathF.Round(p.Z),
                    ScanGeometry.PackNormal(n), (uint)MathF.Round(uv.X) | (uint)MathF.Round(uv.Y) << 16,
                    Unorm(v.Color.X) | Unorm(v.Color.Y) << 8 | Unorm(v.Color.Z) << 16 | Unorm(v.Color.W) << 24);
                if (!known.TryGetValue(point, out map[i]))
                {
                    known.Add(point, map[i] = points.Count);
                    points.Add(point);
                }
            }
            bool mirrored = world.GetDeterminant() < 0;
            for (int i = 0; i + 2 < mesh.IndexCount; i += 3)
            {
                int a = map[mesh.Indices[i]], b = map[mesh.Indices[i + 1]], c = map[mesh.Indices[i + 2]];
                if (mirrored) (b, c) = (c, b);
                if (Cross(points[a], points[b], points[c]) == default) continue;
                corners.Add(a);
                corners.Add(b);
                corners.Add(c);
                owners.Add(material);
            }
        }
        return ([.. points], [.. corners], [.. owners], min, size);

        static (long, long, long) Cross(Point a, Point b, Point c)
        {
            long x = b.X - a.X, y = b.Y - a.Y, z = b.Z - a.Z, u = c.X - a.X, v = c.Y - a.Y, w = c.Z - a.Z;
            return (y * w - z * v, z * u - x * w, x * v - y * u);
        }
    }

    private static int[] Positions(Point[] points, out int count)
    {
        var known = new Dictionary<(int, int, int), int>(points.Length);
        var ids = new int[points.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            var key = (points[i].X, points[i].Y, points[i].Z);
            if (!known.TryGetValue(key, out ids[i])) known.Add(key, ids[i] = known.Count);
        }
        count = known.Count;
        return ids;
    }

    private static List<int[]> Split(Point[] points, int[] corners, int[] owners, int limit, CancellationToken token)
    {
        var centers = new Vector3[owners.Length];
        for (int t = 0; t < centers.Length; t++)
            for (int c = 0; c < 3; c++) centers[t] += new Vector3(points[corners[t * 3 + c]].X, points[corners[t * 3 + c]].Y, points[corners[t * 3 + c]].Z) / 3;
        var result = new List<int[]>();
        foreach (var group in Enumerable.Range(0, owners.Length).GroupBy(t => owners[t]).OrderBy(static g => g.Key)) Cut([.. group]);
        return result;

        void Cut(int[] triangles)
        {
            token.ThrowIfCancellationRequested();
            if (triangles.Length <= limit)
            {
                result.Add(triangles);
                return;
            }
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (int t in triangles) (min, max) = (Vector3.Min(min, centers[t]), Vector3.Max(max, centers[t]));
            var size = max - min;
            int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
            var keys = Array.ConvertAll(triangles, t => (centers[t][axis], t));
            Array.Sort(keys, triangles);
            // Whole multiples of the limit fill the parts evenly.
            int pieces = (triangles.Length + limit - 1) / limit;
            int half = (int)((long)triangles.Length * (pieces / 2) / pieces);
            Cut(triangles[..half]);
            Cut(triangles[half..]);
        }
    }
}
