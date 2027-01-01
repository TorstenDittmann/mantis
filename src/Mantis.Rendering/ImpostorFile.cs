using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Mantis.Rendering;

/// <summary>
/// One impostor of a game, for <c>mantis bake</c> to draw ahead of time. A game that loads it then does not wait for
/// <see cref="Impostor.Bake"/>. See docs/impostors.md.
/// </summary>
public sealed class ImpostorBake
{
    /// <summary>Names the result: Assets/Baked/ID.impostor. Letters, digits, '-' and '_'.</summary>
    public string Id { get; }
    public IReadOnlyList<Mesh> Meshes { get; }
    public ImpostorOptions Options { get; }

    public ImpostorBake(string id, IReadOnlyList<Mesh> meshes, ImpostorOptions? options = null)
    {
        LightBake.CheckId(id);
        ArgumentNullException.ThrowIfNull(meshes);
        (Id, Meshes, Options) = (id, meshes, options ?? new());
    }
}

public sealed partial class Impostor
{
    // Raise it when Bake draws something else from the same inputs, so that check reports older files.
    private const int Algorithm = 1;
    private const int Version = 1;
    private const int MaxFile = 512 << 20;

    /// <summary>Where mantis bake stores a result, relative to Assets.</summary>
    public static string PathFor(string id) => $"Baked/{id}.impostor";

    /// <summary>Draw the views now, in the running game.</summary>
    public static Impostor Bake(ImpostorBake bake)
    {
        ArgumentNullException.ThrowIfNull(bake);
        return Bake(bake.Meshes, bake.Options);
    }

    /// <summary>
    /// Identifies the meshes, their images, the options and what <see cref="ImpostorOptions.Shade"/> makes of every
    /// vertex, to find out whether a file is current without drawing it.
    /// </summary>
    public static string InputHash(ImpostorBake bake)
    {
        ArgumentNullException.ThrowIfNull(bake);
        using var hash = new LightTracer.Hasher();
        hash.Add(Algorithm).Bytes(Describe(bake.Options)).Add(bake.Meshes.Count);
        foreach (var mesh in bake.Meshes)
        {
            if (mesh?.Material is not { } material) throw new ArgumentException("Expected meshes with a PBR material.", nameof(bake));
            var (vertices, indices) = (mesh.Vertices, mesh.Indices);
            hash.Add(vertices.Length).Bytes(MemoryMarshal.AsBytes(vertices.AsSpan())).Add(indices.Length).Bytes(MemoryMarshal.AsBytes(indices.AsSpan()));
            hash.Add(mesh.Uv1 != null ? 1 : 0).Bytes(MemoryMarshal.AsBytes((mesh.Uv1 ?? []).AsSpan()));
            hash.Add(material.BaseColor).Add(material.Metallic).Add(material.Roughness).Add(material.OcclusionStrength)
                .Add(material.Translucency).Add(material.TranslucencyDepth);
            hash.Add(mesh.Maps == null ? -1 : (int)mesh.Maps.Alpha).Add(mesh.Maps?.Cutoff ?? 0).Add(mesh.Maps is { DoubleSided: true } ? 1 : 0);
            Map(mesh.Maps?.BaseColor);
            Map(mesh.Maps?.Occlusion);
            if (bake.Options.Shade is not { } shade) continue;
            foreach (ref readonly var v in vertices.AsSpan())
            {
                var sample = new ImpostorSample
                {
                    Position = v.Position, UV = v.UV, VertexColor = v.Color, Normal = v.Normal, BaseColor = (material.BaseColor * v.Color).AsVector3(),
                    Occlusion = 1, Metallic = material.Metallic, Roughness = material.Roughness, Thinness = 1, Snow = 1, Covered = true,
                    Leaf = material.Translucency != Vector3.Zero
                };
                shade(mesh, ref sample);
                hash.Add(sample.Normal).Add(sample.BaseColor).Add(sample.Occlusion).Add(sample.Metallic).Add(sample.Roughness).Add(sample.Thinness)
                    .Add(sample.Covered ? 1 : 0).Add(sample.Leaf ? 1 : 0);
                // Files from before there was a share of the snow stay current.
                if (sample.Snow != 1) hash.Add(sample.Snow);
            }
        }
        return hash.Finish().ToString("x32");

        void Map(TextureMap? map)
        {
            if (map == null)
            {
                hash.Add(-1);
                return;
            }
            if (map.Image.Feed != null) throw new ArgumentException("A render texture has no pixels to bake.", nameof(bake));
            hash.Add(map.TexCoord).Add(map.WrapS).Add(map.WrapT).Add(map.Image.Width).Add(map.Image.Height)
                .Bytes(map.Image.Prepared?.Chains[0].Data ?? map.Image.Pixels);
        }
    }

    // Every option but Shade and Specular, which the images do not hold. A stored file belongs to exactly these.
    private static byte[] Describe(ImpostorOptions options)
    {
        using var bytes = new MemoryStream();
        using var w = new BinaryWriter(bytes);
        foreach (int n in new[] { options.Columns, options.Rows, options.Size, options.Samples }) w.Write(n);
        foreach (float f in new[] { options.Elevation, options.Sway.X, options.Sway.Y, options.Sway.Z }) w.Write(f);
        w.Write(options.Season != null);
        if (options.Season is { } season)
        {
            foreach (float f in new[] { season.Autumn.X, season.Autumn.Y, season.Autumn.Z }) w.Write(f);
            w.Write(season.Falls);
        }
        // Files from before it existed stay valid.
        if (options.Gleam != 0) w.Write(options.Gleam);
        return bytes.ToArray();
    }

    /// <summary>Write one versioned file with a checksum. The caller owns the stream.</summary>
    /// <param name="bake">What this impostor was drawn from.</param>
    public void Save(Stream destination, ImpostorBake bake)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(bake);
        var body = new MemoryStream();
        using (var deflate = new DeflateStream(body, CompressionLevel.SmallestSize, true))
        using (var w = new BinaryWriter(deflate))
        {
            w.Write(InputHash(bake));
            Array(w, Describe(bake.Options));
            w.Write(bake.Meshes.Count);
            foreach (var mesh in bake.Meshes)
            {
                w.Write(mesh.IndexCount);
                w.Write(mesh.VertexCount);
                Array(w, BakedLight.Samples(mesh));
            }
            foreach (float f in new[] { Center.X, Center.Y, Center.Z, Radius, Half, Layers }) w.Write(f);
            var look = Mesh.Material!.Value;
            foreach (float f in new[] { look.Translucency.X, look.Translucency.Y, look.Translucency.Z, look.TranslucencyDepth }) w.Write(f);
            foreach (var mesh in new[] { Mesh, Shadow })
            {
                Array(w, mesh.Vertices);
                Array(w, mesh.Indices);
            }
            foreach (var image in new[] { Color, Surface, Material })
            {
                w.Write(image.Width);
                w.Write(image.Height);
                w.Write(image.Prepared!.Fallback.Data);
            }
        }
        var payload = body.GetBuffer().AsSpan(0, (int)body.Length);
        Span<byte> header = stackalloc byte[12];
        "MIMP"u8.CopyTo(header);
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

    /// <summary>
    /// Read a file that <see cref="Save"/> wrote. Returns null when it was drawn with other options or from meshes of
    /// another shape. That comparison is quick and allows for rounding between machines, so it misses a changed image,
    /// material or Shade. <c>mantis bake --check</c> finds those.
    /// </summary>
    public static Impostor? Load(Stream source, ImpostorBake bake)
    {
        ArgumentNullException.ThrowIfNull(bake);
        try
        {
            using var r = Open(source);
            r.ReadString();
            if (!Array<byte>(r).AsSpan().SequenceEqual(Describe(bake.Options)) || r.ReadInt32() != bake.Meshes.Count) return null;
            foreach (var mesh in bake.Meshes)
                if (r.ReadInt32() != mesh.IndexCount || r.ReadInt32() != mesh.VertexCount || !BakedLight.Same(Array<Vector3>(r), BakedLight.Samples(mesh)))
                    return null;
            Vector3 center = Vector(r);
            float radius = r.ReadSingle(), half = r.ReadSingle(), layers = r.ReadSingle();
            if (!(radius > 0 && half > 0 && layers >= 1 && float.IsFinite(radius + half + layers))) throw new InvalidDataException("Invalid impostor size.");
            var impostor = new Impostor(bake.Options, center, radius, half) { Layers = layers };
            var look = new PbrMaterial(Vector4.One, 1, 1) { Translucency = Vector(r), TranslucencyDepth = r.ReadSingle() };
            impostor.Mesh = new(Array<Vertex>(r), Array<uint>(r)) { Material = look, Impostor = impostor };
            impostor.Shadow = new(Array<Vertex>(r), Array<uint>(r)) { Material = new PbrMaterial(Vector4.One, 0, 1) };
            impostor.SetImages(Picture(r, TextureRole.Color), Picture(r, TextureRole.Data), Picture(r, TextureRole.Data));
            return impostor;
        }
        catch (EndOfStreamException e) { throw new InvalidDataException("Truncated impostor.", e); }

        static Vector3 Vector(BinaryReader r) => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static T[] Array<T>(BinaryReader r) where T : unmanaged
        {
            int n = r.ReadInt32();
            if (n < 0 || (long)n * Unsafe.SizeOf<T>() > MaxFile) throw new InvalidDataException("Invalid impostor record.");
            var values = new T[n];
            r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(values.AsSpan()));
            return values;
        }
        static Atlas Picture(BinaryReader r, TextureRole role)
        {
            int width = r.ReadInt32(), height = r.ReadInt32();
            if (width is < 1 or > PreparedTexture.MaxSize || height is < 1 or > PreparedTexture.MaxSize) throw new InvalidDataException("Invalid impostor image.");
            var texels = new byte[PreparedTexture.ChainBytes(TextureFormat.Rgba8, width, height)];
            r.BaseStream.ReadExactly(texels);
            return Image(width, height, role, texels);
        }
    }

    /// <summary>The <see cref="InputHash"/> that a file was written with.</summary>
    public static string StoredHash(Stream source)
    {
        try
        {
            using var r = Open(source);
            return r.ReadString();
        }
        catch (EndOfStreamException e) { throw new InvalidDataException("Truncated impostor.", e); }
    }

    private static BinaryReader Open(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Span<byte> header = stackalloc byte[12];
        source.ReadExactly(header);
        if (!header[..4].SequenceEqual("MIMP"u8) || BinaryPrimitives.ReadInt32LittleEndian(header[4..]) != Version)
            throw new InvalidDataException("Unsupported impostor format or version. Run mantis bake with the current SDK.");
        int length = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
        if (length is < 0 or > MaxFile) throw new InvalidDataException("Invalid impostor length.");
        var payload = new byte[length];
        source.ReadExactly(payload);
        Span<byte> digest = stackalloc byte[32];
        source.ReadExactly(digest);
        if (!digest.SequenceEqual(SHA256.HashData(payload)) || source.ReadByte() != -1)
            throw new InvalidDataException("Impostor checksum or length mismatch.");
        return new(new DeflateStream(new MemoryStream(payload), CompressionMode.Decompress));
    }
}
