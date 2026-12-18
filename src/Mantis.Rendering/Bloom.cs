using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Glow around HDR highlights. Light above <paramref name="Threshold"/> after exposure spreads into
/// neighboring pixels and adds to the world before tone mapping, so emissive strips, lamps and LEDs
/// bleed past their edges. Requires <see cref="Scene.HdrExposure"/>. See docs/hdr.md#bloom.
/// </summary>
/// <param name="Threshold">Exposed linear brightness where glow starts. One is the brightest a pixel can be before the tone curve saturates.</param>
/// <param name="Intensity">Multiplier on the added glow. Zero keeps the bloom pass but adds nothing.</param>
/// <param name="Scatter">How far the glow spreads, from zero (tight halo) to one (wide haze).</param>
/// <param name="Softness">Width of the transition below the threshold, as a fraction of it. Zero is a hard cut.</param>
public readonly record struct Bloom(float Threshold = 1, float Intensity = .8f, float Scatter = .7f, float Softness = .5f)
{
    /// <summary>The largest number of half-resolution steps. The smallest level stays at least two pixels tall.</summary>
    public const int MaxLevels = 7;
    public const float MaxIntensity = 16;

    /// <summary>The defaults: threshold one, intensity 0.8, scatter 0.7 and softness 0.5.</summary>
    public Bloom() : this(1, .8f, .7f, .5f) { }

    /// <summary>Threshold, soft knee, scatter and intensity, as both hosts read them.</summary>
    public Vector4 Uniforms => new(Threshold, Threshold * Softness, Scatter, Intensity);

    internal void Validate()
    {
        if (!(Threshold is >= 0 and <= 64))
            throw new ArgumentOutOfRangeException(nameof(Threshold), "Expected a bloom threshold in [0, 64].");
        if (!(Intensity is >= 0 and <= MaxIntensity))
            throw new ArgumentOutOfRangeException(nameof(Intensity), $"Expected a bloom intensity in [0, {MaxIntensity}].");
        if (!(Scatter is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Scatter), "Expected bloom scatter in [0, 1].");
        if (!(Softness is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Softness), "Expected bloom softness in [0, 1].");
    }

    /// <summary>Halving steps for a world of this size: one through <see cref="MaxLevels"/>.</summary>
    public static int Levels(int width, int height)
    {
        int levels = 1;
        while (levels < MaxLevels && Math.Min(width >> (levels + 1), height >> (levels + 1)) >= 2) levels++;
        return levels;
    }

    /// <summary>Pixel size of a level. Level zero is half the world size, rounded down.</summary>
    public static (int Width, int Height) LevelSize(int width, int height, int level) =>
        (Math.Max(1, width >> (level + 1)), Math.Max(1, height >> (level + 1)));
}
