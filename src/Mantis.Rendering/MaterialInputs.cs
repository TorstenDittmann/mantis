using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>How a surface or unlit function samples one of its declared textures.</summary>
public enum MaterialTextureKind
{
    /// <summary>A 2D texture sampled as stored: data such as noise, flow or masks.</summary>
    Data,
    /// <summary>A 2D texture whose RGB is sRGB color. Samples arrive in linear light.</summary>
    Color,
    /// <summary>A 3D texture sampled as stored, with a <see cref="VolumeTexture"/>.</summary>
    Volume
}

/// <summary>A named texture a prepared function declares, in binding order.</summary>
public readonly record struct MaterialTextureSlot(string Name, MaterialTextureKind Kind);

/// <summary>
/// An RGBA8 3D texture for a surface or unlit function, sampled with sampler3D. Pixels run along X, then Y,
/// then Z: slice z starts at byte 4 × Width × Height × z. Values are data, not sRGB color. See
/// docs/surface-shaders.md#bind-textures.
/// </summary>
public sealed class VolumeTexture
{
    /// <summary>Maximum edge length on every backend.</summary>
    public const int MaxSize = 256;

    public VolumeTexture(int width, int height, int depth, byte[] pixels)
    {
        if (width is < 1 or > MaxSize || height is < 1 or > MaxSize || depth is < 1 or > MaxSize)
            throw new ArgumentOutOfRangeException(nameof(width), $"Expected each edge in [1, {MaxSize}].");
        ArgumentNullException.ThrowIfNull(pixels);
        if (pixels.Length != checked(width * height * depth * 4))
            throw new ArgumentException("Expected four bytes per texel.", nameof(pixels));
        (Width, Height, Depth, Pixels) = (width, height, depth, pixels);
    }

    /// <summary>
    /// Stack slices stored top to bottom in one image, for example a PNG prepared as an asset texture: the image
    /// is Width wide and Height × depth tall, and slice z occupies rows z × Height to (z + 1) × Height.
    /// </summary>
    public static VolumeTexture FromSlices(Atlas image, int depth)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(depth);
        if (image.Height % depth != 0) throw new ArgumentException("Expected the image height to be a multiple of depth.");
        return new VolumeTexture(image.Width, image.Height / depth, depth, image.Pixels);
    }

    public int Width { get; }
    public int Height { get; }
    public int Depth { get; }
    public byte[] Pixels { get; }
    /// <summary>Trilinear filtering. False samples the nearest texel.</summary>
    public bool Linear { get; init; } = true;
    /// <summary>Wrap on every axis: 10497 repeat (default), 33071 clamp to edge, 33648 mirrored repeat.</summary>
    public int Wrap { get; init; } = 10497;

    /// <summary>The texture an unbound volume slot samples: one white texel.</summary>
    public static VolumeTexture White { get; } = new(1, 1, 1, [255, 255, 255, 255]);
}

/// <summary>
/// Values and textures a game sets once per frame and every surface, unlit and vertex function can read through
/// the names the project declares under "globals" in Art/prepare.json. Assign one to <see cref="Scene.Globals"/>.
/// Values start at their declared defaults. See docs/surface-shaders.md#share-global-values.
/// </summary>
public sealed class MaterialGlobals
{
    /// <summary>Most named vec4 values.</summary>
    public const int ValueLimit = 16;
    /// <summary>Most named textures.</summary>
    public const int TextureLimit = 2;

    private readonly string[] _names, _textureNames;
    private readonly Vector4[] _values = new Vector4[ValueLimit];
    private readonly TextureMap?[] _textures = new TextureMap?[TextureLimit];
    private readonly MaterialTextureKind[] _kinds;

    /// <param name="names">Value names in uniform order.</param>
    /// <param name="defaults">One starting value per name.</param>
    /// <param name="textures">Texture names in binding order, each Data or Color.</param>
    public MaterialGlobals(IReadOnlyList<string> names, IReadOnlyList<Vector4> defaults,
        IReadOnlyList<MaterialTextureSlot>? textures = null)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(defaults);
        textures ??= [];
        if (names.Count > ValueLimit || defaults.Count != names.Count)
            throw new ArgumentException($"Expected at most {ValueLimit} globals, each with one default.");
        if (textures.Count > TextureLimit)
            throw new ArgumentException($"Expected at most {TextureLimit} global textures.");
        var all = names.Concat(textures.Select(t => t.Name)).ToArray();
        for (int i = 0; i < all.Length; i++)
        {
            if (!SurfaceShader.IsName(all[i])) throw new ArgumentException($"Invalid global name '{all[i]}'.");
            if (Array.IndexOf(all, all[i]) != i) throw new ArgumentException($"Duplicate global '{all[i]}'.");
        }
        foreach (var texture in textures)
            if (texture.Kind == MaterialTextureKind.Volume)
                throw new ArgumentException($"Global texture '{texture.Name}' must be 2D.");
        for (int i = 0; i < defaults.Count; i++)
        {
            SurfaceShader.Finite(defaults[i], nameof(defaults));
            _values[i] = defaults[i];
        }
        _names = [.. names];
        _textureNames = [.. textures.Select(t => t.Name)];
        _kinds = [.. textures.Select(t => t.Kind)];
        Names = Array.AsReadOnly(_names);
        Textures = Array.AsReadOnly(textures.ToArray());
    }

    public IReadOnlyList<string> Names { get; }
    public IReadOnlyList<MaterialTextureSlot> Textures { get; }

    /// <summary>Read or set a named value. Takes effect in the next drawn frame.</summary>
    public Vector4 this[string name]
    {
        get => _values[IndexOf(name)];
        set
        {
            SurfaceShader.Finite(value, nameof(value));
            _values[IndexOf(name)] = value;
        }
    }

    /// <summary>Set a named texture, or null for one white texel.</summary>
    public void SetTexture(string name, TextureMap? texture)
    {
        int index = Array.IndexOf(_textureNames, name);
        if (index < 0) throw new KeyNotFoundException($"No global texture '{name}'. Declared: {string.Join(", ", _textureNames)}.");
        _textures[index] = texture;
    }

    public TextureMap? Texture(string name)
    {
        int index = Array.IndexOf(_textureNames, name);
        return index >= 0 ? _textures[index] : throw new KeyNotFoundException($"No global texture '{name}'.");
    }

    /// <summary>Sixteen vec4 values in uniform order. Unused entries are zero.</summary>
    public ReadOnlySpan<Vector4> Values => _values;

    /// <summary>The texture in binding order, or null.</summary>
    public TextureMap? TextureAt(int index) => _textures[index];
    /// <summary>Whether the texture in binding order is sRGB color.</summary>
    public bool IsColor(int index) => index < _kinds.Length && _kinds[index] == MaterialTextureKind.Color;

    private int IndexOf(string name)
    {
        int index = Array.IndexOf(_names, name);
        return index >= 0 ? index : throw new KeyNotFoundException(
            $"No global '{name}'. Declared: {string.Join(", ", _names)}.");
    }
}

/// <summary>
/// Revisions of <see cref="Batch.Data"/> arrays. Call <see cref="MarkChanged"/> after writing into an array that
/// a batch already drew, so hosts upload it again. Arrays that never change need nothing.
/// </summary>
public static class InstanceData
{
    private sealed class Version { public ulong Value; }
    private static readonly ConditionalWeakTable<Vector4[], Version> Versions = new();

    public static void MarkChanged(Vector4[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        Versions.GetValue(data, static _ => new Version()).Value++;
    }

    /// <summary>Zero for arrays never marked changed.</summary>
    public static ulong RevisionOf(Vector4[] data) => Versions.TryGetValue(data, out var version) ? version.Value : 0;
}

/// <summary>
/// Instances with <see cref="Batch.Data"/> in the last row of each transform, which an affine one leaves free. A vertex
/// function reads it there in the color, shadow, depth and motion passes, and the last frame's copy tells the motion pass
/// what the data was. See mantisData in lit.vert.
/// </summary>
internal static class DataInstances
{
    private sealed class Copy
    {
        public Instance[] Instances = [];
        public ulong InstanceRevision, DataRevision, Revision;
    }

    // Weak in both arrays, so a copy goes with either.
    private static readonly ConditionalWeakTable<Instance[], ConditionalWeakTable<Vector4[], Copy>> Copies = new();

    /// <summary>Whether hosts draw a copy: the mesh has a vertex function that reads the batch's data.</summary>
    public static bool Reads(in Batch batch) =>
        batch.Data != null && batch.Mesh.Shading is { Shader.Vertex.ReadsData: true };

    /// <summary>What the surface programs draw: the copy, or the batch's own array when none is needed.</summary>
    public static Instance[] Of(in Batch batch) => Of(batch, out _);

    /// <summary>The same with a revision that follows both arrays.</summary>
    public static Instance[] Of(in Batch batch, out ulong revision)
    {
        revision = batch.InstanceRevision;
        if (!Reads(batch) || batch.Instances.Length == 0) return batch.Instances;
        var (instances, data) = (batch.Instances, batch.Data!);
        if (data.Length != instances.Length)
            throw new ArgumentException($"Batch.Data has {data.Length} entries for {instances.Length} instances.");
        var copies = Copies.GetValue(instances, static _ => []);
        ulong moved = batch.InstanceRevision, changed = InstanceData.RevisionOf(data);
        lock (copies)
        {
            var copy = copies.GetValue(data, static _ => new Copy());
            revision = copy.Revision;
            if (copy.Instances.Length != 0 && copy.InstanceRevision == moved && copy.DataRevision == changed) return copy.Instances;
            if (copy.Instances.Length == 0) copy.Instances = new Instance[instances.Length];
            else revision = ++copy.Revision;
            for (int i = 0; i < instances.Length; i++)
            {
                var item = instances[i];
                var model = item.Model;
                (model.M14, model.M24, model.M34, model.M44) = (data[i].X, data[i].Y, data[i].Z, data[i].W);
                copy.Instances[i] = item with { Model = model };
            }
            (copy.InstanceRevision, copy.DataRevision) = (moved, changed);
            return copy.Instances;
        }
    }
}
