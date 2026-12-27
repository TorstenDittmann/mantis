using System.Numerics;

namespace Mantis.Rendering;

/// <summary>What water looks like. The defaults suit a clear coastal sea.</summary>
/// <param name="Absorption">Share of light that a unit of water takes away, per color. Red goes first in clear water.</param>
/// <param name="Scatter">Linear color of the light that deep water sends back.</param>
/// <param name="Turbidity">Extra loss of view per unit for all colors, from mud or plankton.</param>
/// <param name="Foam">Strength of foam from 0 to 1.</param>
/// <param name="Caustics">Strength of the web of sunlight on the ground and of the shafts under water, from 0 to 1.</param>
/// <param name="Ripple">Strength of the small ripples that gusts draw on the sea near the eye, from 0 to 1.</param>
/// <param name="Painted">Lay the surface on in broad dabs of two tones, with hard edges to the foam, instead of real water. Water without waves also shows strokes of light all over, and mirrors what stands around it, while the sun or moon is low.</param>
public readonly record struct WaterLook(Vector3 Absorption, Vector3 Scatter, float Turbidity = .02f, float Foam = 1, float Caustics = 1, float Ripple = 0, bool Painted = false)
{
    public static WaterLook Sea { get; } = new(new(.36f, .075f, .055f), new(.012f, .065f, .088f));
    /// <summary>Clear water over stones, a little greener than the sea.</summary>
    public static WaterLook River { get; } = new(new(.42f, .13f, .16f), new(.03f, .07f, .05f), .05f, 1, .7f);

    internal void Validate()
    {
        if (!Good(Absorption, 100) || !Good(Scatter, 1)) throw new ArgumentOutOfRangeException(nameof(WaterLook), "Expected an absorption of zero or more and a color in [0, 1].");
        if (!(Turbidity >= 0) || !float.IsFinite(Turbidity)) throw new ArgumentOutOfRangeException(nameof(Turbidity));
        if (Foam is not (>= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Foam));
        if (Caustics is not (>= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Caustics));
        if (Ripple is not (>= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Ripple));

        static bool Good(Vector3 v, float most) => v.X >= 0 && v.X <= most && v.Y >= 0 && v.Y <= most && v.Z >= 0 && v.Z <= most;
    }
}
