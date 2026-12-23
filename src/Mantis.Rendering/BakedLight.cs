using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Mantis.Rendering;

/// <summary>
/// The lightmap coordinates of one batch, made by <see cref="BakedLight.Apply"/>. Each vertex holds a position
/// in its chart and the chart number. Each instance holds the number of its first chart, or -1 for probe light.
/// </summary>
public sealed class BatchLightmap
{
    internal BatchLightmap(BakedLight source, Vector3[] coordinates, Vector4[] charts)
    {
        Source = source;
        Coordinates = coordinates;
        Charts = charts;
    }

    public BakedLight Source { get; }
    internal Vector3[] Coordinates { get; }
    /// <summary>X is the first chart. A vec4 per instance fits the attribute slot that GPU culling compacts.</summary>
    internal Vector4[] Charts { get; }

    internal void Validate(in Batch batch)
    {
        if (Coordinates.Length != batch.Mesh.VertexCount || Charts.Length != batch.Instances.Length)
            throw new ArgumentException("A batch's mesh or instances changed after BakedLight.Apply. Apply the changed batch instead.");
    }

    // For systems that regroup instances and keep the mesh.
    internal BatchLightmap With(Vector4[] charts) => new(Source, Coordinates, charts);
}

/// <summary>
/// Indirect light from an offline bake: lightmaps for static surfaces and a grid of irradiance probes for
/// movable objects. Assign it to <see cref="Scene.BakedLight"/> and pass the static batches through
/// <see cref="Apply"/>. Make one with <c>mantis bake</c> or <see cref="LightBaker"/>. See docs/baked-light.md.
/// </summary>
public sealed class BakedLight
{
    internal readonly record struct MeshRecord(UInt128 Signature, Vector3[] Samples, int[] Remap, uint[] Indices, Vector3[] Coordinates);
    internal readonly record struct InstanceRecord(int Mesh, int FirstChart, Matrix4x4 Model);

    private const ushort Version = 1;
    private const int MaxFile = 512 << 20;

    private readonly MeshRecord[] _meshes;
    private readonly InstanceRecord[] _instances;
    private readonly Dictionary<UInt128, List<int>> _bySignature = [];
    private readonly Dictionary<(int Mesh, int X, int Y, int Z), List<int>> _byPlace = [];
    private readonly ConditionalWeakTable<Mesh, Match> _matches = new();

    private sealed class Match { public int Record = -1; public Mesh? Mesh; public Vector3[]? Coordinates; }

    internal BakedLight(string id, string inputHash, Half[] pixels, int width, int height, int lightmapHeight, int tableRow, int probeRow,
        LightBaker.ProbeGrid grid, MeshRecord[] meshes, InstanceRecord[] instances)
    {
        (Id, InputHash, Pixels, Width, Height, LightmapHeight, TableRow, ProbeRow, Grid) =
            (id, inputHash, pixels, width, height, lightmapHeight, tableRow, probeRow, grid);
        (_meshes, _instances) = (meshes, instances);
        for (int i = 0; i < meshes.Length; i++)
        {
            if (!_bySignature.TryGetValue(meshes[i].Signature, out var list)) _bySignature.Add(meshes[i].Signature, list = []);
            list.Add(i);
        }
        for (int i = 0; i < instances.Length; i++)
        {
            var key = Place(instances[i].Mesh, instances[i].Model.Translation, 0);
            if (!_byPlace.TryGetValue(key, out var list)) _byPlace.Add(key, list = []);
            list.Add(i);
        }
    }

    public string Id { get; }
    /// <summary>Identifies the geometry, lights and settings of the bake. `mantis bake --check` compares it.</summary>
    public string InputHash { get; }
    /// <summary>Where mantis bake stores a result, relative to Assets.</summary>
    public static string PathFor(string id) => $"Baked/{id}.mlight";
    /// <summary>
    /// RGBA16F rows: irradiance over pi, its main direction, the chart table, then the probes. Treat as immutable.
    /// </summary>
    internal Half[] Pixels { get; }
    internal int Width { get; }
    internal int Height { get; }
    internal int LightmapHeight { get; }
    internal int TableRow { get; }
    internal int ProbeRow { get; }
    internal LightBaker.ProbeGrid Grid { get; }
    public int LightmapInstances => _instances.Length;
    public int Probes => Grid.Count.X * Grid.Count.Y * Grid.Count.Z;
    /// <summary>GPU memory of the baked images in bytes.</summary>
    public long Bytes => Pixels.LongLength * 2;

    /// <summary>The size of the block that <see cref="Write"/> fills.</summary>
    public const int Floats = 16;

    /// <summary>Four vectors for lit.frag, with the place of <see cref="Pixels"/> in the shared atlas.</summary>
    internal void Write(Span<float> data, EnvironmentAtlas atlas) => Write(data, atlas, Grid, Width, LightmapHeight, ProbeRow, TableRow);

    /// <summary>The same block for any probes in this layout.</summary>
    internal static void Write(Span<float> data, EnvironmentAtlas atlas, in LightBaker.ProbeGrid grid, int width,
        int lightmapHeight = 0, int probeRow = 0, int tableRow = 0)
    {
        var v = MemoryMarshal.Cast<float, Vector4>(data);
        var (x, y) = atlas.Baked;
        v[0] = new(x, y, width, lightmapHeight);
        v[1] = new(grid.Min, probeRow);
        v[2] = new(grid.Spacing, tableRow);
        v[3] = new(grid.Count.X, grid.Count.Y, grid.Count.Z, atlas.Pitch);
    }

    /// <summary>
    /// The same batches with lightmaps. Call it once for the static batches of the bake and keep the result,
    /// for example before building a <see cref="ResidentScene"/> or <see cref="StaticGeometry"/>. Instances that
    /// moved or are new since the bake keep drawing and read the probes.
    /// </summary>
    public Batch[] Apply(IEnumerable<Batch> batches) => Apply(batches, out _);

    /// <param name="missing">Lightmap candidates without baked light. Not zero means the bake is stale.</param>
    /// <inheritdoc cref="Apply(IEnumerable{Batch})"/>
    public Batch[] Apply(IEnumerable<Batch> batches, out int missing)
    {
        ArgumentNullException.ThrowIfNull(batches);
        var result = new List<Batch>();
        missing = 0;
        foreach (var batch in batches)
        {
            result.Add(batch);
            if (batch.Mesh == null || batch.Instances == null || !LightBake.Lightmappable(batch) || (batch.Passes & RenderPass.Color) == 0) continue;
            var match = _matches.GetValue(batch.Mesh, Find);
            if (match.Record < 0)
            {
                missing += batch.Instances.Length;
                continue;
            }
            var charts = new Vector4[batch.Instances.Length];
            int found = 0;
            for (int i = 0; i < charts.Length; i++)
            {
                int first = FirstChart(match.Record, batch.Instances[i].Model);
                charts[i] = new(first, 0, 0, 0);
                if (first >= 0) found++;
            }
            missing += charts.Length - found;
            if (found > 0)
                result[^1] = batch with { Mesh = match.Mesh!, Lightmap = new(this, match.Coordinates!, charts) };
        }
        return [.. result];
    }

    private Match Find(Mesh mesh)
    {
        if (!_bySignature.TryGetValue(Signature(mesh), out var list)) return new();
        foreach (int i in list)
        {
            ref readonly var record = ref _meshes[i];
            if (!Same(record.Samples, Samples(mesh))) continue;
            if (record.Remap.Length == 0)
                return new() { Record = i, Mesh = mesh, Coordinates = record.Coordinates };
            var source = mesh.Vertices;
            var vertices = new Vertex[record.Remap.Length];
            for (int v = 0; v < vertices.Length; v++) vertices[v] = source[record.Remap[v]];
            Vector2[]? uv = null;
            if (mesh.Uv1 != null)
            {
                uv = new Vector2[vertices.Length];
                for (int v = 0; v < uv.Length; v++) uv[v] = mesh.Uv1[record.Remap[v]];
            }
            var split = new Mesh(vertices, record.Indices)
            {
                Surface = mesh.Surface, Material = mesh.Shading == null ? mesh.Material : null, Shading = mesh.Shading, Maps = mesh.Maps, Uv1 = uv
            };
            if (mesh.Source is { } described) split.Describe(described);
            return new() { Record = i, Mesh = split, Coordinates = record.Coordinates };
        }
        return new();
    }

    private int FirstChart(int mesh, in Matrix4x4 model)
    {
        // Another machine can compute slightly different transforms. Look in the cells on both sides of the position.
        for (int corner = 0; corner < 8; corner++)
        {
            var key = Place(mesh, model.Translation, corner);
            if (_byPlace.TryGetValue(key, out var list))
                foreach (int i in list)
                    if (Close(_instances[i].Model, model)) return _instances[i].FirstChart;
        }
        return -1;
    }

    private const float Cell = .05f, Tolerance = 1e-3f;

    private static (int, int, int, int) Place(int mesh, Vector3 p, int corner)
    {
        // Corner zero is the exact position, which the records use.
        p += new Vector3((corner & 1) == 0 ? 0 : Side(p.X), (corner & 2) == 0 ? 0 : Side(p.Y), (corner & 4) == 0 ? 0 : Side(p.Z)) * Tolerance;
        return (mesh, (int)MathF.Floor(p.X / Cell), (int)MathF.Floor(p.Y / Cell), (int)MathF.Floor(p.Z / Cell));

        static float Side(float v) => v / Cell - MathF.Floor(v / Cell) < .5f ? -1 : 1;
    }

    private static bool Close(in Matrix4x4 a, in Matrix4x4 b)
    {
        float far = MathF.Max(MathF.Abs(a.M41), MathF.Max(MathF.Abs(a.M42), MathF.Abs(a.M43)));
        if (Vector3.Distance(a.Translation, b.Translation) > Tolerance + far * 1e-6f) return false;
        return Row(a.M11 - b.M11, a.M12 - b.M12, a.M13 - b.M13, new(a.M11, a.M12, a.M13))
            && Row(a.M21 - b.M21, a.M22 - b.M22, a.M23 - b.M23, new(a.M21, a.M22, a.M23))
            && Row(a.M31 - b.M31, a.M32 - b.M32, a.M33 - b.M33, new(a.M31, a.M32, a.M33));

        static bool Row(float x, float y, float z, Vector3 row) => new Vector3(x, y, z).Length() <= Tolerance * row.Length() + 1e-6f;
    }

    // Up to 16 positions that tell apart meshes with equal topology. Generated positions can differ in their
    // last bits between machines, so they are compared with a tolerance instead of hashed.
    internal static Vector3[] Samples(Mesh mesh)
    {
        var v = mesh.Vertices;
        var samples = new Vector3[Math.Min(16, v.Length)];
        for (int i = 0; i < samples.Length; i++) samples[i] = v[(int)((long)i * v.Length / samples.Length)].Position;
        return samples;
    }

    internal static bool Same(Vector3[] a, Vector3[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (Vector3.Distance(a[i], b[i]) > Tolerance * a[i].Length() + 1e-6f) return false;
        return true;
    }

    internal static UInt128 Signature(Mesh mesh)
    {
        using var hash = new LightTracer.Hasher();
        return hash.Add(mesh.VertexCount).Bytes(MemoryMarshal.AsBytes(mesh.Indices.AsSpan())).Finish();
    }

    /// <summary>Write one versioned file with a checksum. The caller owns the stream.</summary>
    public void Save(Stream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        var body = new MemoryStream();
        using (var deflate = new DeflateStream(body, CompressionLevel.SmallestSize, true))
        using (var w = new BinaryWriter(deflate))
        {
            w.Write(Id);
            w.Write(InputHash);
            foreach (int n in new[] { Width, Height, LightmapHeight, TableRow, ProbeRow, Grid.Count.X, Grid.Count.Y, Grid.Count.Z }) w.Write(n);
            foreach (float f in new[] { Grid.Min.X, Grid.Min.Y, Grid.Min.Z, Grid.Spacing.X, Grid.Spacing.Y, Grid.Spacing.Z, Grid.Reach }) w.Write(f);
            w.Write(_meshes.Length);
            foreach (var m in _meshes)
            {
                w.Write((ulong)(m.Signature >> 64));
                w.Write((ulong)m.Signature);
                Array(w, m.Samples);
                Array(w, m.Remap);
                Array(w, m.Indices);
                Array(w, m.Coordinates);
            }
            Array(w, _instances);
            // Separate high and low bytes. Neighboring texels share exponents, which then compress well.
            var bytes = MemoryMarshal.AsBytes(Pixels.AsSpan());
            var planes = new byte[bytes.Length];
            int half = bytes.Length / 2, count = Pixels.Length / 4;
            for (int c = 0; c < 4; c++)
                for (int i = 0; i < count; i++)
                {
                    int from = (i * 4 + c) * 2, to = c * count + i;
                    planes[to] = bytes[from + 1];
                    planes[half + to] = bytes[from];
                }
            w.Write(planes);
        }
        var payload = body.GetBuffer().AsSpan(0, (int)body.Length);
        Span<byte> header = stackalloc byte[12];
        "MLIT"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], Version);
        BinaryPrimitives.WriteInt32LittleEndian(header[8..], payload.Length);
        destination.Write(header);
        destination.Write(payload);
        destination.Write(SHA256.HashData(payload));

        static void Array<T>(BinaryWriter w, T[] values) where T : unmanaged
        {
            w.Write(values.Length);
            w.Write(MemoryMarshal.AsBytes(values.AsSpan()));
        }
    }

    /// <summary>Read one complete file, checking its version, lengths and SHA-256.</summary>
    public static BakedLight Load(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        try
        {
            Span<byte> header = stackalloc byte[12];
            source.ReadExactly(header);
            if (!header[..4].SequenceEqual("MLIT"u8) || BinaryPrimitives.ReadInt32LittleEndian(header[4..]) != Version)
                throw new InvalidDataException("Unsupported baked light format or version. Run mantis bake with the current SDK.");
            int length = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
            if (length is < 0 or > MaxFile) throw new InvalidDataException("Invalid baked light length.");
            var payload = new byte[length];
            source.ReadExactly(payload);
            Span<byte> digest = stackalloc byte[32];
            source.ReadExactly(digest);
            if (!digest.SequenceEqual(SHA256.HashData(payload)) || source.ReadByte() != -1)
                throw new InvalidDataException("Baked light checksum or length mismatch.");
            using var r = new BinaryReader(new DeflateStream(new MemoryStream(payload), CompressionMode.Decompress));
            string id = r.ReadString(), input = r.ReadString();
            int width = r.ReadInt32(), height = r.ReadInt32(), lightmap = r.ReadInt32(), table = r.ReadInt32(), probeRow = r.ReadInt32();
            var count = (r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
            Vector3 min = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), spacing = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            float reach = r.ReadSingle();
            if (width is < 1 or > 8192 || height is < 1 or > 8192) throw new InvalidDataException("Invalid baked light size.");
            var meshes = new MeshRecord[Length(r, 32)];
            for (int i = 0; i < meshes.Length; i++)
                meshes[i] = new(new UInt128(r.ReadUInt64(), r.ReadUInt64()), Array<Vector3>(r), Array<int>(r), Array<uint>(r), Array<Vector3>(r));
            var instances = Array<InstanceRecord>(r);
            var pixels = new Half[width * height * 4];
            var planes = r.ReadBytes(pixels.Length * 2);
            if (planes.Length != pixels.Length * 2) throw new InvalidDataException("Truncated baked light.");
            var bytes = MemoryMarshal.AsBytes(pixels.AsSpan());
            int half = bytes.Length / 2, texels = pixels.Length / 4;
            for (int c = 0; c < 4; c++)
                for (int i = 0; i < texels; i++)
                {
                    int to = (i * 4 + c) * 2, from = c * texels + i;
                    bytes[to + 1] = planes[from];
                    bytes[to] = planes[half + from];
                }
            return new(id, input, pixels, width, height, lightmap, table, probeRow, new(min, spacing, count, reach), meshes, instances);
        }
        catch (EndOfStreamException e) { throw new InvalidDataException("Truncated baked light.", e); }

        static int Length(BinaryReader r, int size)
        {
            int n = r.ReadInt32();
            return n >= 0 && (long)n * size <= MaxFile ? n : throw new InvalidDataException("Invalid baked light record.");
        }
        static T[] Array<T>(BinaryReader r) where T : unmanaged
        {
            var values = new T[Length(r, Unsafe.SizeOf<T>())];
            r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(values.AsSpan()));
            return values;
        }
    }
}
