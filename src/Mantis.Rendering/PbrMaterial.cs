using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Linear material factors for a lit metallic-roughness draw. A null Region uses factors and optional Mesh.Maps.
/// Otherwise XY is the UV origin and ZW the size of all four packed maps in the scene atlas.
/// </summary>
public readonly record struct PbrMaterial(Vector4 BaseColor, float Metallic, float Roughness,
    Vector3 Emissive = default, float NormalScale = 1, float OcclusionStrength = 1, Vector4? Region = null)
{
    // Separate from Surface, so legacy batches cannot opt in without valid factors.
    public const int ShaderId = 8;

    /// <summary>
    /// How much light passes through a thin surface, as a linear color in [0, 1] that multiplies the base color. One
    /// lights the far side as much as the near side. Leaves, grass and cloth then brighten when a light stands behind
    /// them. Zero blocks all light. A bright base color dims, so that both sides never return more than arrived.
    /// </summary>
    public Vector3 Translucency { get; init; }

    /// <summary>
    /// World units of leaves or cloth that light from the sun still passes behind a translucent surface, before its
    /// shadow counts. Zero lets the front of a crown shade its whole back. Contact shadows skip this distance on both sides.
    /// </summary>
    public float TranslucencyDepth { get; init; }

    /// <summary>
    /// The share of red, green and blue light that travels below the surface before it leaves again, from 0 to 1. Human
    /// skin is near (.5, .2, .1). Light then wraps around the edge of the lit side, shadows end in a warm rim and red
    /// light ignores the finest bumps. Zero is a hard surface. Set <see cref="ScatterDepth"/> too.
    /// </summary>
    public Vector3 Scatter { get; init; }

    /// <summary>World units that <see cref="Scatter"/> reaches below the surface: about .006 for a face in metres.</summary>
    public float ScatterDepth { get; init; }

    /// <summary>Shade the mesh as hair or fur instead of a solid surface. BaseColor is the color of a strand.</summary>
    public HairShading? Hair { get; init; }

    /// <summary>
    /// How much of the surface a layer of clear lacquer covers, from 0 to 1: car paint, varnished wood, a waxed apple. It
    /// reflects on top of the paint, follows the shape of the mesh instead of the normal map, and dims the paint by the
    /// light that it returns. Zero, the default, adds no layer and no cost. Hair takes none.
    /// </summary>
    public float ClearCoat { get; init; }

    /// <summary>Roughness of <see cref="ClearCoat"/> from 0 to 1, apart from the paint's. Fresh lacquer is near zero.</summary>
    public float ClearCoatRoughness { get; init; }

    // Hosts compare the materials of neighbouring draws. The equality that a record gets asks a comparer for each field, and a
    // browser interprets those.
    public bool Equals(PbrMaterial other) => BaseColor.Equals(other.BaseColor) && Metallic == other.Metallic && Roughness == other.Roughness
        && Emissive.Equals(other.Emissive) && NormalScale == other.NormalScale && OcclusionStrength == other.OcclusionStrength
        && Translucency.Equals(other.Translucency) && TranslucencyDepth == other.TranslucencyDepth
        && Scatter.Equals(other.Scatter) && ScatterDepth == other.ScatterDepth
        && ClearCoat == other.ClearCoat && ClearCoatRoughness == other.ClearCoatRoughness
        && Region.HasValue == other.Region.HasValue && Region.GetValueOrDefault().Equals(other.Region.GetValueOrDefault())
        && Hair.HasValue == other.Hair.HasValue && (!Hair.HasValue || Hair.GetValueOrDefault().Equals(other.Hair.GetValueOrDefault()));

    public override int GetHashCode() => HashCode.Combine(BaseColor, Metallic, Roughness, Emissive, NormalScale, Region.HasValue, HashCode.Combine(Scatter, ClearCoat));

    internal Vector4 ScatterUniform => new(Scatter, ScatterDepth);
    // Only one of hair and a clear coat can use the four values, and the last one tells which.
    internal Vector4 LayerUniform => Hair is { } h ? new(h.Backlight, h.Lean, h.Depth, h.Upright ? 2 : 1)
        : ClearCoat > 0 ? new(ClearCoat, ClearCoatRoughness, 0, -1) : default;

    public PbrUniforms Uniforms => new(BaseColor, new(Emissive, NormalScale),
        new(Metallic, Roughness, OcclusionStrength, Region.HasValue ? 1 : 0), Region.GetValueOrDefault());

    /// <summary>Check material factors for a mesh using independent surface maps.</summary>
    public void ValidateMapped()
    {
        if (Region.HasValue)
            throw new ArgumentException("Mapped materials cannot use a packed atlas region.", nameof(Region));
        Validate(Atlas.White, mapped: true);
    }

    internal void Validate(Atlas atlas, bool mapped = false)
    {
        static bool Unit(float n) => n is >= 0 and <= 1;
        static bool PositiveOrZero(float n) => float.IsFinite(n) && n >= 0;

        if (!Unit(BaseColor.X) || !Unit(BaseColor.Y) || !Unit(BaseColor.Z) || !Unit(BaseColor.W))
            throw new ArgumentOutOfRangeException(nameof(BaseColor), "Expected finite linear RGBA in [0, 1].");
        if (!Unit(Metallic)) throw new ArgumentOutOfRangeException(nameof(Metallic));
        if (!Unit(Roughness)) throw new ArgumentOutOfRangeException(nameof(Roughness));
        if (!Unit(OcclusionStrength)) throw new ArgumentOutOfRangeException(nameof(OcclusionStrength));
        if (!float.IsFinite(NormalScale) || !mapped && NormalScale < 0)
            throw new ArgumentOutOfRangeException(nameof(NormalScale));
        if (!Unit(Translucency.X) || !Unit(Translucency.Y) || !Unit(Translucency.Z))
            throw new ArgumentOutOfRangeException(nameof(Translucency), "Expected finite linear RGB in [0, 1].");
        if (!PositiveOrZero(TranslucencyDepth)) throw new ArgumentOutOfRangeException(nameof(TranslucencyDepth));
        if (!Unit(Scatter.X) || !Unit(Scatter.Y) || !Unit(Scatter.Z))
            throw new ArgumentOutOfRangeException(nameof(Scatter), "Expected finite linear RGB in [0, 1].");
        if (!PositiveOrZero(ScatterDepth) || Scatter != default && ScatterDepth == 0)
            throw new ArgumentOutOfRangeException(nameof(ScatterDepth), "Expected a positive distance in world units for Scatter.");
        if (!Unit(ClearCoat)) throw new ArgumentOutOfRangeException(nameof(ClearCoat), "Expected a clear coat in [0, 1].");
        if (!Unit(ClearCoatRoughness)) throw new ArgumentOutOfRangeException(nameof(ClearCoatRoughness), "Expected a roughness in [0, 1].");
        if (Hair is { } hair)
        {
            if (!(hair.Depth > 0 && float.IsFinite(hair.Depth)))
                throw new ArgumentOutOfRangeException(nameof(Hair), "Expected hair with a positive depth in world units.");
            if (!PositiveOrZero(hair.Backlight) || !(MathF.Abs(hair.Lean) <= .3f))
                throw new ArgumentOutOfRangeException(nameof(Hair), "Expected a backlight of at least 0 and a lean in [-.3, .3].");
            if (Scatter != default || Metallic != 0)
                throw new ArgumentException("Hair takes neither Scatter nor Metallic.", nameof(Hair));
            if (ClearCoat != 0) throw new ArgumentException("Hair takes no ClearCoat.", nameof(Hair));
        }
        if (!PositiveOrZero(Emissive.X) || !PositiveOrZero(Emissive.Y) || !PositiveOrZero(Emissive.Z))
            throw new ArgumentOutOfRangeException(nameof(Emissive));
        if (Region is not Vector4 rect) return;

        // Test the projected boundaries in texels. Rounding allows the normalized
        // representation of non-power-of-two atlas sizes to round-trip.
        static bool Fits(float start, float extent, int length)
        {
            if (!Unit(start) || !Unit(extent) || length < 2) return false;
            float x = start * length, size = extent * length;
            float origin = MathF.Round(x), width = MathF.Round(size);
            return MathF.Abs(x - origin) < .002f && MathF.Abs(size - width) < .002f &&
                width >= 2 && width % 2 == 0 && origin + width <= length;
        }
        if (!Fits(rect.X, rect.Z, atlas.Width) || !Fits(rect.Y, rect.W, atlas.Height))
            throw new ArgumentOutOfRangeException(nameof(Region),
                "Expected four equal, texel-aligned maps within the scene atlas.");
    }
}

/// <summary>
/// How a mesh of strands or a fur shell takes light. PbrMaterial.Roughness sets the width of the highlights: .2 is sleek
/// and .5 dull. Build the mesh with <see cref="HairStrands"/> or <see cref="FurShells"/>. See docs/hair-fur-skin.md.
/// </summary>
/// <param name="Depth">World units of hair that let about a third of the light through: .02 to .05 for a head in metres.</param>
/// <param name="Backlight">Strength of the glow when a light stands behind the hair. 1 is measured hair.</param>
/// <param name="Lean">Tilt of the scales in radians. It pulls the white and the colored highlight apart.</param>
/// <param name="Upright">Strands stand along the normal, as in a fur shell, instead of along V.</param>
public readonly record struct HairShading(float Depth = .03f, float Backlight = 1, float Lean = .035f, bool Upright = false)
{
    /// <summary>Measured human hair.</summary>
    // Without this constructor new() would leave every value at zero.
    public HairShading() : this(.03f) { }
}

/// <summary>Five vec4 values in the std140 draw layout.</summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct PbrUniforms(Vector4 BaseColor, Vector4 EmissionNormal, Vector4 Factors, Vector4 Region)
{
    /// <summary>Mapped transmission: fraction, index of refraction and thickness. Zero for other materials.</summary>
    public Vector4 Transmission { get; init; }
}
