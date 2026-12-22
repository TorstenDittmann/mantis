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
    /// shadow counts. Zero lets the front of a crown shade its whole back.
    /// </summary>
    public float TranslucencyDepth { get; init; }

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

/// <summary>Five vec4 values in the shared SDL std140 and WebGL draw layout.</summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct PbrUniforms(Vector4 BaseColor, Vector4 EmissionNormal, Vector4 Factors, Vector4 Region)
{
    /// <summary>Mapped transmission: fraction, index of refraction and thickness. Zero for other materials.</summary>
    public Vector4 Transmission { get; init; }
}
