using System.Diagnostics;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Unfiltered results of earlier bakes. Keep it next to the build output and pass it to the next
/// <see cref="LightBaker.Bake"/>, which then traces only blocks whose rays cross a change.
/// The finished light is the same with or without it.
/// </summary>
public sealed class LightBakeCache
{
    internal sealed record Block(float[] Values, ulong[] Mask);
    internal UInt128 Settings;
    internal float VoxelSize;
    internal Vector3 Min, Max;
    internal List<LightTracer.Content> Contents = [];
    internal Dictionary<UInt128, Block> Blocks = [];

    private const uint Magic = 0x31434C4D;
    // Version one recorded only the center of an area lamp. It cannot tell a removed
    // area lamp from a point light. Files without local lights need no migration.
    private const uint LightBoundsMagic = 0x32434C4D;

    public void Save(Stream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        using var deflate = new DeflateStream(destination, CompressionLevel.Fastest, true);
        using var w = new BinaryWriter(deflate);
        uint magic = Contents.Any(c => c.Light) ? LightBoundsMagic : Magic;
        w.Write(magic);
        Write(w, Settings);
        w.Write(VoxelSize);
        Write(w, Min);
        Write(w, Max);
        w.Write(Contents.Count);
        foreach (var c in Contents) Write(w, c);
        w.Write(Blocks.Count);
        foreach (var (key, block) in Blocks)
        {
            Write(w, key);
            w.Write(block.Values.Length);
            w.Write(MemoryMarshal.AsBytes(block.Values.AsSpan()));
            w.Write(MemoryMarshal.AsBytes(block.Mask.AsSpan()));
        }
        w.Write(magic);
    }

    /// <summary>Read a cache. Returns an empty one when the file is damaged or from another version, so the next bake is full.</summary>
    public static LightBakeCache Load(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        try
        {
            using var deflate = new DeflateStream(source, CompressionMode.Decompress, true);
            using var r = new BinaryReader(deflate);
            uint magic = r.ReadUInt32();
            if (magic is not (Magic or LightBoundsMagic)) return new();
            var cache = new LightBakeCache
            {
                Settings = Read<UInt128>(r), VoxelSize = r.ReadSingle(), Min = Read<Vector3>(r), Max = Read<Vector3>(r)
            };
            for (int i = r.ReadInt32(); i > 0; i--) cache.Contents.Add(Read<LightTracer.Content>(r));
            if (magic == Magic && cache.Contents.Any(c => c.Light)) return new();
            for (int i = r.ReadInt32(); i > 0; i--)
            {
                var key = Read<UInt128>(r);
                int length = r.ReadInt32();
                if (length is < 0 or > 1 << 20) return new();
                var values = new float[length];
                var mask = new ulong[LightVoxels.Words];
                r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(values.AsSpan()));
                r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(mask.AsSpan()));
                cache.Blocks[key] = new(values, mask);
            }
            return r.ReadUInt32() == magic ? cache : new();
        }
        catch (Exception e) when (e is IOException or InvalidDataException) { return new(); }
    }

    private static void Write<T>(BinaryWriter w, T value) where T : unmanaged =>
        w.Write(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)));

    private static T Read<T>(BinaryReader r) where T : unmanaged
    {
        T value = default;
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(new Span<T>(ref value)));
        return value;
    }
}

/// <summary>Traces indirect light on the CPU. The same input gives the same bytes on one machine, for any thread count.</summary>
public static class LightBaker
{
    // Raise this when the traced values change, so old caches and files read as stale.
    private const int Algorithm = 1;
    internal const int BlockSize = 16;
    private const int Channels = 7;
    // Every probe stores its mean distance to surfaces over a small octahedral map with a border.
    internal const int DepthSize = 6, ProbeWidth = DepthSize + 2, ProbeHeight = ProbeWidth + 1;
    private const int ProbeValues = 13 + 2 * DepthSize * DepthSize;
    private const int MaxProbes = 1 << 16, MaxChart = 1024, MaxHeight = 3072;

    // All probes project onto the same octahedral texel centers.
    private static readonly Vector3[] DepthDirections = MakeDepthDirections();

    private static Vector3[] MakeDepthDirections()
    {
        var directions = new Vector3[DepthSize * DepthSize];
        for (int t = 0; t < directions.Length; t++)
            directions[t] = Octahedral((t % DepthSize + .5f) / DepthSize, (t / DepthSize + .5f) / DepthSize);
        return directions;
    }

    private readonly record struct Rectangle(int Item, int Chart, int Width, int Height, int Block)
    {
        public int Columns => (Width + BlockSize - 1) / BlockSize;
        public int Rows => (Height + BlockSize - 1) / BlockSize;
    }

    /// <summary>
    /// Bake lightmaps and probes. Pass the cache of an earlier bake to trace only what changed.
    /// The cache is updated in place.
    /// </summary>
    /// <param name="progress">Called with finished and total blocks, from worker threads.</param>
    public static (BakedLight Light, LightBakeReport Report) Bake(LightBake bake, LightBakeCache? cache = null, int threads = 0,
        Action<int, int>? progress = null, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(bake);
        long start = Stopwatch.GetTimestamp();
        bake.Validate();
        var tracer = new LightTracer(bake, token);
        var settings = Settings(bake);
        var options = new ParallelOptions { MaxDegreeOfParallelism = threads > 0 ? threads : -1, CancellationToken = token };

        // Lay out charts. Content order makes the result independent of the order batches were added in.
        var unwrapped = new Dictionary<Vertex[], List<(uint[] Indices, LightCharts Charts)>>(ReferenceEqualityComparer.Instance);
        var items = Enumerable.Range(0, tracer.Items.Count).Where(i => bake.Entries[tracer.Items[i].Entry].Lightmap)
            .OrderBy(i => tracer.Items[i].Content.Key).ToArray();
        var rectangles = new List<Rectangle>();
        var lit = new List<(int Item, LightCharts Charts, int First)>();
        int blocks = 0;
        foreach (int i in items)
        {
            token.ThrowIfCancellationRequested();
            var item = tracer.Items[i];
            var charts = Charts(item.Look.Mesh);
            int first = rectangles.Count;
            double texels = 0, area = 0;
            for (int c = 0; c < charts.Charts.Length; c++)
            {
                float u = Vector3.TransformNormal(charts.Charts[c].U, item.Model).Length() * bake.TexelsPerMeter;
                float v = Vector3.TransformNormal(charts.Charts[c].V, item.Model).Length() * bake.TexelsPerMeter;
                var r = new Rectangle(i, c, Extent(u), Extent(v), blocks);
                texels += Padded(r.Width) * Padded(r.Height);
                area += u * v;
                blocks += r.Columns * r.Rows;
                rectangles.Add(r);
            }
            // Detail finer than the lightmap would spend its texels on borders. Probes light it better.
            if (charts.Charts.Length == 0 || charts.Charts.Length > 6 && texels > 8 * area + 256)
            {
                if (rectangles.Count > first) blocks = rectangles[first].Block;
                rectangles.RemoveRange(first, rectangles.Count - first);
                continue;
            }
            lit.Add((i, charts, first));
        }

        var grid = Grid(bake);
        int probes = grid.Count.X * grid.Count.Y * grid.Count.Z;
        var input = InputHash(bake, tracer, settings, grid);
        ulong[]? dirty = cache == null ? null : PrepareCache(cache, tracer, settings);

        var rectangleOf = new int[blocks];
        for (int r = 0; r < rectangles.Count; r++)
            rectangleOf.AsSpan(rectangles[r].Block, rectangles[r].Columns * rectangles[r].Rows).Fill(r);
        var chartsOf = new LightCharts[rectangles.Count];
        foreach (var (_, charts, first) in lit) chartsOf.AsSpan(first, charts.Charts.Length).Fill(charts);

        int total = blocks + probes, done = 0;
        var keys = new UInt128[total];
        var results = new LightBakeCache.Block[total];
        var work = new List<int>();
        bool unchanged = dirty != null && !dirty.AsSpan().ContainsAnyExcept(0UL);
        // Finish resets the hash. Only this serial loop uses it.
        using (var hash = new LightTracer.Hasher())
        {
            for (int b = 0; b < total; b++)
            {
                if (b < blocks)
                {
                    ref readonly var r = ref CollectionsMarshal.AsSpan(rectangles)[rectangleOf[b]];
                    keys[b] = hash.Add(1).Add(tracer.Items[r.Item].Content.Key).Add(r.Chart).Add(b - r.Block).Add(bake.TexelsPerMeter).Finish();
                }
                else keys[b] = hash.Add(2).Add(grid.Position(b - blocks)).Add(grid.Reach).Finish();
                if (dirty != null && cache!.Blocks.TryGetValue(keys[b], out var old) && (unchanged || !Crosses(old.Mask, dirty)))
                    results[b] = old;
                else work.Add(b);
            }
        }
        progress?.Invoke(0, work.Count);
        Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(work, true), options, b =>
        {
            // Only incremental bakes need to remember which cells each ray crossed.
            var voxels = cache == null ? null : new LightVoxels(cache.VoxelSize, cache.Min, cache.Max);
            uint seed = (uint)keys[b];
            var values = b < blocks
                ? Texels(bake, tracer, rectangles[rectangleOf[b]], chartsOf[rectangleOf[b]], b - rectangles[rectangleOf[b]].Block, seed, voxels, token)
                : Probe(bake, tracer, grid, b - blocks, seed, voxels, token);
            results[b] = new(values, voxels?.Mask ?? []);
            progress?.Invoke(Interlocked.Increment(ref done), work.Count);
        });
        if (cache != null)
        {
            cache.Contents = [.. tracer.Contents];
            cache.Blocks = new(total);
            for (int b = 0; b < total; b++) cache.Blocks[keys[b]] = results[b];
        }

        var light = Assemble(bake, tracer, rectangles, lit, results, blocks, grid, input, options, out int invalid);
        return (light, new(bake.Id, tracer.TriangleCount, lit.Count, rectangles.Sum(r => r.Width * r.Height), probes, invalid,
            total, work.Count, Stopwatch.GetElapsedTime(start).TotalMilliseconds, input));

        LightCharts Charts(Mesh mesh)
        {
            if (!unwrapped.TryGetValue(mesh.Vertices, out var list)) unwrapped.Add(mesh.Vertices, list = []);
            foreach (var (indices, charts) in list) if (ReferenceEquals(indices, mesh.Indices)) return charts;
            var made = LightCharts.Unwrap(mesh.Vertices, mesh.Indices, token);
            list.Add((mesh.Indices, made));
            return made;
        }

        // Texel centers sit on both ends of a chart, so neighbors evaluate the same points along a shared edge.
        static int Extent(float texels) => Math.Clamp((int)MathF.Ceiling(MathF.Min(texels, MaxChart) - .01f) + 1, 2, MaxChart);
    }

    private static ulong[]? PrepareCache(LightBakeCache cache, LightTracer tracer, UInt128 settings)
    {
        // Processors can round differently, so traced blocks stay on one architecture. A finished file is current on all.
        using (var local = new LightTracer.Hasher()) settings = local.Add(settings).Add((int)RuntimeInformation.ProcessArchitecture).Finish();

        // Decide what earlier results still hold.
        bool usable = cache.Settings == settings && cache.VoxelSize > 0 && (tracer.TriangleCount == 0
            || Vector3.Min(cache.Min, tracer.Min) == cache.Min && Vector3.Max(cache.Max, tracer.Max) == cache.Max);
        if (usable)
        {
            // Everything added, removed or moved since then, with its old and new boxes.
            var counts = new Dictionary<LightTracer.Content, int>();
            foreach (var c in tracer.Contents) counts[c] = counts.GetValueOrDefault(c) + 1;
            foreach (var c in cache.Contents) counts[c] = counts.GetValueOrDefault(c) - 1;
            var voxels = new LightVoxels(cache.VoxelSize, cache.Min, cache.Max);
            foreach (var (c, n) in counts)
                if (n != 0) voxels.Mark(c.Min, c.Max);
            return voxels.Mask;
        }
        cache.Blocks.Clear();
        cache.Settings = settings;
        var size = tracer.TriangleCount == 0 ? Vector3.One : tracer.Max - tracer.Min;
        float voxel = MathF.Pow(2, MathF.Ceiling(MathF.Log2(MathF.Max(1e-3f, MathF.Max(size.X, MathF.Max(2 * size.Y, size.Z))) / 28)));
        // One spare cell on each side, so small moves past the edge stay incremental.
        cache.VoxelSize = voxel;
        cache.Min = tracer.TriangleCount == 0 ? Vector3.Zero : Floor(tracer.Min / voxel) * voxel - new Vector3(voxel);
        cache.Max = tracer.TriangleCount == 0 ? Vector3.One : (Floor(tracer.Max / voxel) + new Vector3(2)) * voxel;
        return null;
    }

    /// <summary>The hash a bake of this description would store, to find out whether a file is current without tracing.</summary>
    public static string InputHash(LightBake bake)
    {
        ArgumentNullException.ThrowIfNull(bake);
        bake.Validate();
        return InputHash(bake, new LightTracer(bake, default), Settings(bake), Grid(bake));
    }

    private static string InputHash(LightBake bake, LightTracer tracer, UInt128 settings, ProbeGrid grid)
    {
        using var hash = new LightTracer.Hasher();
        hash.Add(settings).Add(bake.TexelsPerMeter).Add(grid.Min).Add(grid.Spacing).Add(grid.Count.X).Add(grid.Count.Y).Add(grid.Count.Z);
        foreach (var key in tracer.Contents.Select(c => c.Key).Order()) hash.Add(key);
        foreach (var key in tracer.Items.Where(i => bake.Entries[i.Entry].Lightmap).Select(i => i.Content.Key).Order()) hash.Add(key);
        return hash.Finish().ToString("x32");
    }

    private static UInt128 Settings(LightBake bake)
    {
        using var hash = new LightTracer.Hasher();
        hash.Add(Algorithm).Add(bake.Samples).Add(bake.Bounces).Add(bake.Sun);
        // White sunlight keeps the hash of files baked before it had a color.
        if (bake.SunLight != Vector3.One) hash.Add(bake.SunLight);
        if (bake.Environment is { } env)
            hash.Add(env.Intensity).Add(env.Rotation).Add(env.Map.Size).Bytes(MemoryMarshal.AsBytes(env.Map.Pixels.AsSpan()));
        return hash.Finish();
    }

    private static Vector3 Floor(Vector3 v) => new(MathF.Floor(v.X), MathF.Floor(v.Y), MathF.Floor(v.Z));

    // A one-texel border at the end, then an even size that half floats can address.
    private static int Padded(int size) => (size + 2) / 2 * 2;

    private static bool Crosses(ulong[] a, ulong[] b)
    {
        for (int i = 0; i < a.Length; i++) if ((a[i] & b[i]) != 0) return true;
        return false;
    }

    internal readonly record struct ProbeGrid(Vector3 Min, Vector3 Spacing, (int X, int Y, int Z) Count, float Reach)
    {
        public long Probes => (long)Count.X * Count.Y * Count.Z;
        public Vector3 Position(int index) => Min + Spacing * new Vector3(index % Count.X, index / Count.X % Count.Y, index / (Count.X * Count.Y));
    }

    private static ProbeGrid Grid(LightBake bake)
    {
        if (bake.ProbeVolume is not { } box) return default;
        var grid = Grid(box, bake.ProbeSpacing);
        if (grid.Probes > MaxProbes)
            throw new ArgumentException($"Light bake '{bake.Id}': the probe volume needs {grid.Probes} probes, more than {MaxProbes}. Raise ProbeSpacing or shrink ProbeVolume.");
        return grid;
    }

    /// <summary>Probes over a box, no further apart than a spacing. The caller limits their number.</summary>
    internal static ProbeGrid Grid(BatchBounds box, float distance)
    {
        var size = box.Max - box.Min;
        int x = Count(size.X), y = Count(size.Y), z = Count(size.Z);
        var spacing = new Vector3(x > 1 ? size.X / (x - 1) : 1, y > 1 ? size.Y / (y - 1) : 1, z > 1 ? size.Z / (z - 1) : 1);
        return new(box.Min, spacing, (x, y, z), 1.5f * spacing.Length());

        int Count(float extent) => (int)Math.Min(MaxProbes, MathF.Ceiling(extent / distance - .001f)) + 1;
    }

    private static float RadicalInverse(uint i)
    {
        i = (i << 16) | (i >> 16);
        i = ((i & 0x55555555) << 1) | ((i & 0xAAAAAAAA) >> 1);
        i = ((i & 0x33333333) << 2) | ((i & 0xCCCCCCCC) >> 2);
        i = ((i & 0x0F0F0F0F) << 4) | ((i & 0xF0F0F0F0) >> 4);
        i = ((i & 0x00FF00FF) << 8) | ((i & 0xFF00FF00) >> 8);
        return (i >> 8) * (1f / (1 << 24));
    }

    // Light on the far side of a wall. A dark line under a wall's edge looks like contact shadow, a bright one like a leak.
    private static bool Beyond(float luminance, float darkest) => luminance > 2 * darkest + 1e-3f;

    private static float Luminance(Vector3 c) => Vector3.Dot(c, new(.2126f, .7152f, .0722f));

    // One block of a chart. Per texel: irradiance over pi, the direction it comes from, and the valid fraction.
    private static float[] Texels(LightBake bake, LightTracer tracer, in Rectangle rectangle, LightCharts charts, int block, uint seed,
        LightVoxels? voxels, CancellationToken token)
    {
        const int spots = 4;
        var item = tracer.Items[rectangle.Item];
        var mesh = item.Look.Mesh;
        var indices = charts.Shared ? mesh.Indices : charts.Indices;
        int x0 = block % rectangle.Columns * BlockSize, y0 = block / rectangle.Columns * BlockSize;
        int width = Math.Min(BlockSize, rectangle.Width - x0), height = Math.Min(BlockSize, rectangle.Height - y0);
        var values = new float[width * height * Channels];
        var scale = new Vector2(rectangle.Width - 1, rectangle.Height - 1);

        // Triangles near this block, in texels.
        var near = new List<(Vector2 A, Vector2 B, Vector2 C, int Index)>();
        Vector2 low = new(x0 - 2, y0 - 2), high = new(x0 + width + 1, y0 + height + 1);
        foreach (int t in charts.Charts[rectangle.Chart].Triangles)
        {
            Vector2 a = Point(t, 0), b = Point(t, 1), c = Point(t, 2);
            var min = Vector2.Min(a, Vector2.Min(b, c));
            var max = Vector2.Max(a, Vector2.Max(b, c));
            if (min.X <= high.X && min.Y <= high.Y && max.X >= low.X && max.Y >= low.Y) near.Add((a, b, c, t));
        }

        int samples = (bake.Samples + spots - 1) / spots;
        Span<(Vector3, Vector3, float)> found = stackalloc (Vector3, Vector3, float)[spots];
        for (int y = 0; y < height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < width; x++)
            {
                uint random = seed ^ (uint)(y * BlockSize + x) * 2654435769u;
                float turnA = LightTracer.Next(ref random), turnB = LightTracer.Next(ref random);
                Vector3 sum = default, direction = default;
                float weight = 0, luminance = 0, darkest = float.PositiveInfinity;
                int valid = 0, hidden = 0;
                for (int spot = 0; spot < spots; spot++)
                {
                    // Four points around the texel. Stay a little inside the chart, clear of walls that stand on its edge.
                    var at = new Vector2(x0 + x + ((spot & 1) - .5f) * .5f, y0 + y + ((spot >> 1) - .5f) * .5f);
                    at = Vector2.Clamp(at, new Vector2(.1f), scale - new Vector2(.1f));
                    if (!Locate(at, out var position, out var normal, out var face)) continue;
                    var origin = LightTracer.Offset(position, face);
                    var frame = LightTracer.Frame(normal);
                    int behind = 0;
                    Vector3 part = default, partDirection = default;
                    float partLuminance = 0;
                    for (int s = 0; s < samples; s++)
                    {
                        // Each spot covers the whole hemisphere by itself, since the others may be hidden.
                        float a = (s + (spot + .5f) / spots) / samples + turnA, b = RadicalInverse((uint)s) + turnB + spot * .618034f;
                        var d = LightTracer.Hemisphere(normal, frame, a - MathF.Floor(a), b - MathF.Floor(b));
                        // Smoothed normals can look below the flat face. Reflect such directions back out.
                        float below = Vector3.Dot(d, face);
                        if (below < 0) d = Vector3.Normalize(d - 2 * below * face);
                        var radiance = tracer.Path(origin, d, bake.Bounces, ref random, voxels, out _, out bool back);
                        if (back) behind++;
                        part += radiance;
                        // Cosine-weighted directions become a uniform mean by dividing the cosine out again.
                        float l = Luminance(radiance) / MathF.Max(.1f, Vector3.Dot(d, normal));
                        partDirection += d * l;
                        partLuminance += l;
                    }
                    // Mostly inside another object: nothing visible is lit from here.
                    if (behind > samples * .6f)
                    {
                        hidden++;
                        continue;
                    }
                    found[valid++] = (part, partDirection, partLuminance);
                    darkest = MathF.Min(darkest, Luminance(part) / samples);
                }
                foreach (var (part, partDirection, partLuminance) in found[..valid])
                {
                    // A wall runs through this texel. Do not mix the light of its two sides.
                    if (hidden > 0 && Beyond(Luminance(part) / samples, darkest)) continue;
                    sum += part;
                    direction += partDirection;
                    luminance += partLuminance;
                    weight += samples;
                }
                if (weight == 0) continue;
                sum /= weight;
                if (luminance > 0) direction *= 2 / luminance;
                var texel = values.AsSpan((y * width + x) * Channels, Channels);
                sum.CopyTo(texel);
                direction.CopyTo(texel[3..]);
                texel[6] = valid / (float)spots;
            }
        }
        return values;

        Vector2 Point(int t, int k)
        {
            var c = charts.Coordinates[indices[3 * t + k]];
            return new Vector2(c.X, c.Y) * scale;
        }

        // The surface point under a texel position, or the nearest one within a texel and a half.
        bool Locate(Vector2 p, out Vector3 position, out Vector3 normal, out Vector3 face)
        {
            float best = 1.5f * 1.5f;
            int found = -1;
            Vector3 weights = default;
            foreach (var (a, b, c, t) in near)
            {
                var w = Closest(p, a, b, c, out float distance);
                if (distance >= best) continue;
                (best, found, weights) = (distance, t, w);
                if (distance == 0) break;
            }
            if (found < 0)
            {
                position = normal = face = default;
                return false;
            }
            Vertex va = mesh.Vertices[mesh.Indices[3 * found]], vb = mesh.Vertices[mesh.Indices[3 * found + 1]], vc = mesh.Vertices[mesh.Indices[3 * found + 2]];
            // Pull points off the triangle's border, where the next surface starts.
            weights = weights * .998f + new Vector3(.002f / 3);
            position = Vector3.Transform(va.Position * weights.X + vb.Position * weights.Y + vc.Position * weights.Z, item.Model);
            var cross = Vector3.Cross(Vector3.TransformNormal(vb.Position - va.Position, item.Model), Vector3.TransformNormal(vc.Position - va.Position, item.Model));
            var shading = Vector3.TransformNormal(va.Normal * weights.X + vb.Normal * weights.Y + vc.Normal * weights.Z, item.NormalMatrix);
            face = cross.LengthSquared() > 0 ? Vector3.Normalize(cross) : Vector3.UnitY;
            if (Vector3.Dot(face, shading) < 0) face = -face;
            normal = shading.LengthSquared() > 1e-12f ? Vector3.Normalize(shading) : face;
            return true;
        }
    }

    // Barycentric weights of the point of a triangle nearest to p, and the squared distance.
    private static Vector3 Closest(Vector2 p, Vector2 a, Vector2 b, Vector2 c, out float distance)
    {
        float area = Cross(b - a, c - a);
        if (area != 0)
        {
            float u = Cross(p - a, c - a) / area, v = Cross(b - a, p - a) / area;
            if (u >= 0 && v >= 0 && u + v <= 1)
            {
                distance = 0;
                return new(1 - u - v, u, v);
            }
        }
        float ab = Along(a, b), bc = Along(b, c), ca = Along(c, a);
        float dab = Vector2.DistanceSquared(p, Vector2.Lerp(a, b, ab)), dbc = Vector2.DistanceSquared(p, Vector2.Lerp(b, c, bc)),
            dca = Vector2.DistanceSquared(p, Vector2.Lerp(c, a, ca));
        // Never report zero for an outside point, so a triangle that contains it still wins.
        distance = MathF.Max(1e-12f, MathF.Min(dab, MathF.Min(dbc, dca)));
        return dab <= dbc && dab <= dca ? new(1 - ab, ab, 0) : dbc <= dca ? new(0, 1 - bc, bc) : new(ca, 0, 1 - ca);

        float Along(Vector2 from, Vector2 to)
        {
            var d = to - from;
            float l = d.LengthSquared();
            return l > 0 ? Math.Clamp(Vector2.Dot(p - from, d) / l, 0, 1) : 0;
        }
        static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    }

    // Linear spherical harmonics of irradiance over pi, a valid flag, then distance moments.
    private static float[] Probe(LightBake bake, LightTracer tracer, ProbeGrid grid, int index, uint seed, LightVoxels? voxels, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var position = grid.Position(index);
        // Four times the texel's rays: a probe covers the whole sphere, and there are few of them.
        int samples = bake.Samples * 4;
        uint random = seed;
        float turnA = LightTracer.Next(ref random), turnB = LightTracer.Next(ref random);
        Vector3 c0 = default, x = default, y = default, z = default;
        Span<float> depth = stackalloc float[DepthSize * DepthSize * 3];
        depth.Clear();
        int behind = 0;
        for (int s = 0; s < samples; s++)
        {
            float a = (s + .5f) / samples + turnA, b = RadicalInverse((uint)s) + turnB;
            float h = 1 - 2 * (a - MathF.Floor(a)), r = MathF.Sqrt(MathF.Max(0, 1 - h * h));
            var (sin, cos) = MathF.SinCos(MathF.Tau * (b - MathF.Floor(b)));
            var d = new Vector3(r * cos, h, r * sin);
            var radiance = tracer.Path(position, d, bake.Bounces, ref random, voxels, out float distance, out bool back);
            if (back)
            {
                behind++;
                // Shorten rays into the back of a surface, so points behind it do not trust this probe.
                distance *= .2f;
            }
            c0 += radiance;
            x += radiance * d.X;
            y += radiance * d.Y;
            z += radiance * d.Z;
            distance = MathF.Min(distance, grid.Reach);
            for (int t = 0; t < DepthDirections.Length; t++)
            {
                float w = Vector3.Dot(d, DepthDirections[t]);
                if (w <= 0) continue;
                // The 32nd power keeps each texel to a narrow cone.
                w *= w; w *= w; w *= w; w *= w; w *= w;
                depth[3 * t] += w * distance;
                depth[3 * t + 1] += w * distance * distance;
                depth[3 * t + 2] += w;
            }
        }
        var values = new float[ProbeValues];
        bool valid = behind <= samples / 4;
        if (valid)
        {
            float f = 1f / samples;
            (c0 * f).CopyTo(values.AsSpan());
            (x * 2 * f).CopyTo(values.AsSpan(3));
            (y * 2 * f).CopyTo(values.AsSpan(6));
            (z * 2 * f).CopyTo(values.AsSpan(9));
            values[12] = 1;
            for (int t = 0; t < DepthSize * DepthSize; t++)
            {
                float w = MathF.Max(depth[3 * t + 2], 1e-12f);
                values[13 + 2 * t] = depth[3 * t] / w;
                values[14 + 2 * t] = depth[3 * t + 1] / w;
            }
        }
        return values;
    }

    /// <summary>The direction of a point on a unit square that unfolds an octahedron. lit.frag has the inverse.</summary>
    internal static Vector3 Octahedral(float u, float v)
    {
        float x = 2 * u - 1, y = 2 * v - 1, z = 1 - MathF.Abs(x) - MathF.Abs(y);
        if (z < 0) (x, y) = ((1 - MathF.Abs(y)) * (x >= 0 ? 1 : -1), (1 - MathF.Abs(x)) * (y >= 0 ? 1 : -1));
        return Vector3.Normalize(new(x, y, z));
    }

    private static BakedLight Assemble(LightBake bake, LightTracer tracer, List<Rectangle> rectangles, List<(int Item, LightCharts Charts, int First)> lit,
        LightBakeCache.Block[] results, int blocks, ProbeGrid grid, string input, ParallelOptions options, out int invalid)
    {
        // Tall charts first on shelves. The width doubles until the image is about square.
        var order = Enumerable.Range(0, rectangles.Count).OrderByDescending(r => rectangles[r].Height)
            .ThenByDescending(r => rectangles[r].Width).ThenBy(r => r).ToArray();
        var places = new (int X, int Y)[rectangles.Count];
        int width = 64, height;
        while (true)
        {
            int x = 0, y = 0, shelf = 0;
            bool fits = true;
            foreach (int r in order)
            {
                int w = Padded(rectangles[r].Width), h = Padded(rectangles[r].Height);
                if (w > width) { fits = false; break; }
                if (x + w > width) (x, y, shelf) = (0, y + shelf, 0);
                places[r] = (x, y);
                x += w;
                shelf = Math.Max(shelf, h);
            }
            height = y + shelf;
            if (fits && (height <= width / 2 || width == 2048)) break;
            width *= 2;
        }
        if (height > MaxHeight)
            throw new ArgumentException($"Light bake '{bake.Id}': the lightmap needs {width}x{height} texels, more than {width}x{MaxHeight}. Lower TexelsPerMeter or bake small props with lightmap: false.");

        int probes = grid.Count.X * grid.Count.Y * grid.Count.Z;
        int table = 2 * height, probeRow = table + (rectangles.Count + width - 1) / width;
        int rows = probeRow + (probes + width / ProbeWidth - 1) / (width / ProbeWidth) * ProbeHeight;
        var pixels = new Half[width * Math.Max(rows, 1) * 4];

        Parallel.For(0, rectangles.Count, options, r =>
        {
            var rect = rectangles[r];
            var (px, py) = places[r];
            var (color, direction) = Finish(rect, results);
            for (int y = 0; y <= rect.Height; y++)
                for (int x = 0; x <= rect.Width; x++)
                {
                    if (x >= Padded(rect.Width) || y >= Padded(rect.Height)) continue;
                    int from = Math.Min(y, rect.Height - 1) * rect.Width + Math.Min(x, rect.Width - 1);
                    Store(px + x, py + y, new(color[from], 1));
                    Store(px + x, py + y + height, new(direction[from], 0));
                }
            Store(r % width, table + r / width, new(px, py, rect.Width, rect.Height));
        });

        invalid = 0;
        if (probes > 0)
        {
            var values = new float[probes][];
            for (int p = 0; p < probes; p++) values[p] = results[blocks + p].Values;
            invalid = values.Count(v => v[12] == 0);
            if (invalid > 0 && invalid < probes) Spread(values, grid);
            for (int p = 0; p < probes; p++)
            {
                int px = p % (width / ProbeWidth) * ProbeWidth, py = probeRow + p / (width / ProbeWidth) * ProbeHeight;
                var v = values[p];
                for (int i = 0; i < 3; i++) Store(px + i, py, new(v[i], v[3 + i], v[6 + i], v[9 + i]));
                Store(px + 3, py, new(v[12], 0, 0, 0));
                for (int y = 0; y < ProbeWidth; y++)
                    for (int x = 0; x < ProbeWidth; x++)
                    {
                        var (sx, sy) = Fold(x - 1, y - 1);
                        int t = 13 + 2 * (sy * DepthSize + sx);
                        Store(px + x, py + 1 + y, new(v[t], v[t + 1], 0, 0));
                    }
            }
        }

        // One record per different geometry, in content order.
        var meshes = new List<BakedLight.MeshRecord>();
        var known = new Dictionary<LightCharts, int>(ReferenceEqualityComparer.Instance);
        var byKey = new Dictionary<UInt128, int>();
        var instances = new List<BakedLight.InstanceRecord>();
        foreach (var (i, charts, first) in lit)
        {
            var item = tracer.Items[i];
            if (!known.TryGetValue(charts, out int m))
            {
                var signature = BakedLight.Signature(item.Look.Mesh);
                var samples = BakedLight.Samples(item.Look.Mesh);
                var key = LightTracer.Hash(LightTracer.Hash(signature, MemoryMarshal.AsBytes(charts.Coordinates.AsSpan())),
                    MemoryMarshal.AsBytes(samples.AsSpan()));
                if (!byKey.TryGetValue(key, out m))
                {
                    byKey.Add(key, m = meshes.Count);
                    meshes.Add(new(signature, samples, charts.Remap, charts.Indices, charts.Coordinates));
                }
                known.Add(charts, m);
            }
            instances.Add(new(m, first, item.Model));
        }
        return new(bake.Id, input, pixels, width, Math.Max(rows, 1), height, table, probeRow, grid, [.. meshes], [.. instances]);

        void Store(int x, int y, Vector4 v)
        {
            int o = (y * width + x) * 4;
            v = Vector4.Clamp(v, new Vector4(-65504), new Vector4(65504));
            (pixels[o], pixels[o + 1], pixels[o + 2], pixels[o + 3]) = ((Half)v.X, (Half)v.Y, (Half)v.Z, (Half)v.W);
        }
    }

    // Where a border texel of an octahedral map continues on the other side.
    private static (int X, int Y) Fold(int x, int y)
    {
        const int last = DepthSize - 1;
        if (x is < 0 or > last && y is < 0 or > last) return (x < 0 ? last : 0, y < 0 ? last : 0);
        if (x is < 0 or > last) return (Math.Clamp(x, 0, last), last - y);
        if (y is < 0 or > last) return (last - x, Math.Clamp(y, 0, last));
        return (x, y);
    }

    // Smooth the remaining noise, then fill hidden texels from their visible neighbors.
    private static (Vector3[] Color, Vector3[] Direction) Finish(Rectangle r, LightBakeCache.Block[] results)
    {
        int w = r.Width, h = r.Height;
        var color = new Vector3[w * h];
        var direction = new Vector3[w * h];
        var valid = new bool[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int bx = x / BlockSize, by = y / BlockSize;
                int width = Math.Min(BlockSize, w - bx * BlockSize);
                var v = results[r.Block + by * r.Columns + bx].Values.AsSpan((y % BlockSize * width + x % BlockSize) * Channels, Channels);
                int i = y * w + x;
                (color[i], direction[i], valid[i]) = (new(v[..3]), new(v[3..6]), v[6] > 0);
            }
        // Each step reads only the previous step and overwrites every valid texel.
        var c = new Vector3[color.Length];
        var d = new Vector3[direction.Length];
        for (int step = 1; step <= 4; step *= 2)
        {
            (c, color) = (color, c);
            (d, direction) = (direction, d);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (!valid[i]) continue;
                    float center = Luminance(c[i]), total = 0;
                    Vector3 sum = default, sumDirection = default;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx * step, ny = y + dy * step;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h || !valid[ny * w + nx]) continue;
                            // Without its opposite, a neighbor would pull a gradient off course at the chart's edge.
                            int ox = x - dx * step, oy = y - dy * step;
                            if (ox < 0 || oy < 0 || ox >= w || oy >= h || !valid[oy * w + ox]) continue;
                            // A wall between two texels shows as a jump far above the noise. Do not smooth across it.
                            int j = ny * w + nx;
                            float l = Luminance(c[j]), jump = (l - center) / (.12f * (l + center) + 1e-4f);
                            float falloff = 1 + jump * jump;
                            float weight = (dx == 0 ? 2 : 1) * (dy == 0 ? 2 : 1) / (falloff * falloff);
                            sum += c[j] * weight;
                            sumDirection += d[j] * weight;
                            total += weight;
                        }
                    color[i] = sum / total;
                    direction[i] = sumDirection / total;
                }
        }
        var ring = new List<int>();
        while (true)
        {
            ring.Clear();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (valid[i]) continue;
                    Vector3 sum = default, sumDirection = default;
                    int n = 0;
                    float darkest = float.PositiveInfinity;
                    for (int ny = Math.Max(0, y - 1); ny <= Math.Min(h - 1, y + 1); ny++)
                        for (int nx = Math.Max(0, x - 1); nx <= Math.Min(w - 1, x + 1); nx++)
                            if (valid[ny * w + nx]) darkest = MathF.Min(darkest, Luminance(color[ny * w + nx]));
                    for (int ny = Math.Max(0, y - 1); ny <= Math.Min(h - 1, y + 1); ny++)
                        for (int nx = Math.Max(0, x - 1); nx <= Math.Min(w - 1, x + 1); nx++)
                            if (valid[ny * w + nx] && !Beyond(Luminance(color[ny * w + nx]), darkest))
                            {
                                sum += color[ny * w + nx];
                                sumDirection += direction[ny * w + nx];
                                n++;
                            }
                    if (n == 0) continue;
                    color[i] = sum / n;
                    direction[i] = sumDirection / n;
                    ring.Add(i);
                }
            if (ring.Count == 0) return (color, direction);
            foreach (int i in ring) valid[i] = true;
        }
    }

    // Give probes inside walls their neighbors' light. Their distances stay zero, so shaders use them last.
    private static void Spread(float[][] values, ProbeGrid grid)
    {
        var (nx, ny, nz) = grid.Count;
        var known = values.Select(v => v[12] > 0).ToArray();
        var ring = new List<(int Index, float[] Values)>();
        do
        {
            ring.Clear();
            for (int p = 0; p < values.Length; p++)
            {
                if (known[p]) continue;
                int x = p % nx, y = p / nx % ny, z = p / (nx * ny), n = 0;
                float[]? sum = null;
                Take(x - 1, y, z); Take(x + 1, y, z); Take(x, y - 1, z); Take(x, y + 1, z); Take(x, y, z - 1); Take(x, y, z + 1);
                if (sum == null) continue;
                for (int i = 0; i < 12; i++) sum[i] /= n;
                ring.Add((p, sum));

                void Take(int a, int b, int c)
                {
                    if (a < 0 || b < 0 || c < 0 || a >= nx || b >= ny || c >= nz) return;
                    int q = (c * ny + b) * nx + a;
                    if (!known[q]) return;
                    sum ??= new float[ProbeValues];
                    for (int i = 0; i < 12; i++) sum[i] += values[q][i];
                    n++;
                }
            }
            foreach (var (p, v) in ring) (values[p], known[p]) = (v, true);
        } while (ring.Count > 0);
    }
}
