using System.Numerics;
namespace Mantis.Rendering;

/// <summary>Opacity treatment for a textured world primitive.</summary>
public enum AlphaMode { Opaque, Mask, Blend }

/// <summary>
/// glTF and OpenGL sampler constants. The default is linear repeat with mip filtering.
/// Anisotropy from 1 to 16 applies to mip-filtered minification where the device supports it.
/// </summary>
public sealed record TextureMap(Atlas Image, int TexCoord = 0, int WrapS = 10497, int WrapT = 10497,
    int MinFilter = 9987, int MagFilter = 9729, int Anisotropy = 1);

/// <summary>Independent images and samplers for a PBR mesh. Base color and emissive RGB are sRGB.</summary>
public sealed record SurfaceMaps(TextureMap? BaseColor = null, TextureMap? Normal = null,
    TextureMap? MetallicRoughness = null, TextureMap? Occlusion = null, TextureMap? Emissive = null,
    AlphaMode Alpha = AlphaMode.Opaque, float Cutoff = .5f, bool DoubleSided = false)
{
    public const int ShaderId = 9;
    /// <summary>Material flag in Region.W: the normal map stores tangent X and Y and the shader rebuilds Z.</summary>
    public const int TwoChannelNormal = 16;
    /// <summary>Material flag in Region.W: a surface shader reads Instance.Color, so it does not tint.</summary>
    public const int ShadedInstance = 32;
    public TextureMap? this[int index] => index switch
    {
        0 => BaseColor, 1 => Normal, 2 => MetallicRoughness, 3 => Occlusion, 4 => Emissive,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    internal void Validate(Batch batch, Scene scene)
    {
        if (!scene.Lighting.HasValue || batch.Mesh.Material is not { Region: null })
            throw new ArgumentException("Surface maps require a lit PBR material without a packed atlas region.");
        if (batch.Mesh.Uv1?.Length != batch.Mesh.Vertices.Length)
            throw new ArgumentException("Mapped vertices require one secondary UV pair each.");
        if ((uint)Alpha > (uint)AlphaMode.Blend || !float.IsFinite(Cutoff) || Cutoff < 0)
            throw new ArgumentException("Invalid material alpha mode or cutoff.");
        if (batch.Passes != RenderPass.None && (Alpha == AlphaMode.Blend
                ? batch.Passes != RenderPass.Transparent
                : (batch.Passes & RenderPass.Transparent) != 0))
            throw new ArgumentException("Only blended mapped materials use the transparent pass and they cannot cast shadows.");
        for (int i = 0; i < 5; i++)
        {
            if (this[i] is not { } map) continue;
            if (map.TexCoord is not (0 or 1) || map.WrapS is not (33071 or 33648 or 10497)
                || map.WrapT is not (33071 or 33648 or 10497) || map.MagFilter is not (9728 or 9729)
                || map.MinFilter is not (9728 or 9729 or >= 9984 and <= 9987) || map.Anisotropy is < 1 or > 16)
                throw new ArgumentException($"Unsupported texture coordinate or sampler on map {i}.");
            if (map.Image is not { Width: > 0 and <= 8192, Height: > 0 and <= 8192 } image
                || image.Prepared == null && image.Pixels?.LongLength != image.Width * image.Height * 4L)
                throw new ArgumentException($"Expected a complete RGBA8 image on map {i}.");
            if (image.Prepared is { Role: TextureRole.Normal } && i != 1)
                throw new ArgumentException($"A prepared normal map can only be bound to the normal slot, not map {i}.");
        }
    }

    /// <param name="factors">The mesh's material factors.</param>
    /// <param name="shaded">True when a surface shader draws the mesh and receives the instance color.</param>
    public PbrUniforms Uniforms(PbrMaterial factors, bool shaded = false)
    {
        int mask = 0, secondary = 0;
        for (int i = 0; i < 5; i++)
        {
            if (this[i] is not { } map) continue;
            mask |= 1 << i;
            secondary |= map.TexCoord << i;
        }
        int flags = (int)Alpha + (DoubleSided ? 4 : 0)
            + (Normal?.Image.Prepared?.Role == TextureRole.Normal ? TwoChannelNormal : 0)
            + (shaded ? ShadedInstance : 0);
        return factors.Uniforms with { Region = new Vector4(mask, secondary, Cutoff, flags) };
    }
}
