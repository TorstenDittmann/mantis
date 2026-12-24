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
    /// <summary>
    /// Fraction of the dielectric diffuse light replaced by the opaque scene behind the surface, tinted by the
    /// base color, as in glTF KHR_materials_transmission. Zero keeps ordinary shading. A positive value
    /// requires <see cref="RenderPass.Transparent"/>.
    /// </summary>
    public float Transmission { get; init; }
    /// <summary>Index of refraction in [1, 3]. Bends the transmitted view ray when <see cref="Thickness"/> is positive.</summary>
    public float Ior { get; init; } = 1.5f;
    /// <summary>
    /// Distance in world units that a refracted ray travels inside the material before the shader samples the
    /// scene behind it. Zero describes a thin wall: transmitted light passes straight through.
    /// </summary>
    public float Thickness { get; init; }
    /// <summary>True when the material samples the opaque scene behind it.</summary>
    public bool Transmits => Transmission > 0;
    /// <summary>True when the material draws in the transparent pass: blended or transmissive.</summary>
    public bool Translucent => Alpha == AlphaMode.Blend || Transmission > 0;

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
        if (batch.Mesh.Uv1 is not { } uv1 || uv1.Length < batch.Mesh.VertexCount)
            throw new ArgumentException("Mapped vertices require one secondary UV pair each.");
        if ((uint)Alpha > (uint)AlphaMode.Blend || !float.IsFinite(Cutoff) || Cutoff < 0)
            throw new ArgumentException("Invalid material alpha mode or cutoff.");
        if (!(Transmission is >= 0 and <= 1) || !(Ior is >= 1 and <= 3) || !float.IsFinite(Thickness) || Thickness < 0)
            throw new ArgumentException("Expected transmission in [0, 1], an index of refraction in [1, 3] and a finite nonnegative thickness.");
        if (batch.Passes != RenderPass.None && (Translucent
                ? batch.Passes != RenderPass.Transparent
                : (batch.Passes & RenderPass.Transparent) != 0))
            throw new ArgumentException("Only blended or transmissive mapped materials use the transparent pass and they cannot cast shadows.");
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
        return factors.Uniforms with
        {
            Region = new Vector4(mask, secondary, Cutoff, flags),
            Transmission = Transmits ? new Vector4(Transmission, Ior, Thickness, 0) : default
        };
    }
}
