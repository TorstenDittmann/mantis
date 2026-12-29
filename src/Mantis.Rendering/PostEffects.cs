using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Automatic exposure for the main camera. The host meters the geometric mean luminance of the
/// HDR world before bloom, picks the exposure that maps it to middle gray and moves toward it at
/// the adaptation rates. <see cref="Scene.HdrExposure"/> becomes a compensation in stops added on
/// top. Requires HdrExposure. See docs/post-effects.md#automatic-exposure.
/// </summary>
/// <param name="MinStops">The darkest automatic exposure, in stops. A dim room is never brightened past it.</param>
/// <param name="MaxStops">The brightest automatic exposure, in stops.</param>
/// <param name="LightAdaptation">Rate per second while the view gets brighter and exposure falls.</param>
/// <param name="DarkAdaptation">Rate per second while the view gets darker and exposure rises.</param>
public readonly record struct AutoExposure(float MinStops = -8, float MaxStops = 8, float LightAdaptation = 3,
    float DarkAdaptation = 1)
{
    /// <summary>The widest automatic range in either direction, in stops.</summary>
    public const float StopLimit = 12;
    /// <summary>The metered luminance that maps to exposure zero.</summary>
    public const float MiddleGray = .18f;
    /// <summary>Luminance is clamped to 2^-10 through 2^14 before averaging, so black pixels count as very dark, not as minus infinity.</summary>
    public const float MinLog = -10, MaxLog = 14;
    /// <summary>Edge length of the square pixel blocks the first metering pass averages.</summary>
    public const int Block = 16;
    /// <summary>The longest time step one frame adapts by, in seconds.</summary>
    public const float MaxStep = 1;

    /// <summary>Range minus eight to plus eight stops, light adaptation 3 and dark adaptation 1 per second.</summary>
    public AutoExposure() : this(-8, 8, 3, 1) { }

    internal void Validate()
    {
        if (!(MinStops is >= -StopLimit and <= StopLimit) || !(MaxStops is >= -StopLimit and <= StopLimit) || MinStops > MaxStops)
            throw new ArgumentOutOfRangeException(nameof(MinStops), $"Expected MinStops <= MaxStops in [-{StopLimit}, {StopLimit}].");
        if (!(LightAdaptation is >= 0 and <= 100) || !(DarkAdaptation is >= 0 and <= 100))
            throw new ArgumentOutOfRangeException(nameof(LightAdaptation), "Expected adaptation rates in [0, 100] per second.");
    }

    /// <summary>The exposure in stops that maps a mean log2 luminance to middle gray, within the range.</summary>
    public float Target(float meanLog2) => Math.Clamp(MathF.Log2(MiddleGray) - meanLog2, MinStops, MaxStops);

    /// <summary>
    /// Move from the previous exposure toward the target over a time step, as the hosts do. Zero
    /// rate or zero time keeps the previous value. Rates are exponential: after one second at rate
    /// r, 1 - e^-r of the gap is closed.
    /// </summary>
    public float Adapt(float previous, float target, float seconds)
    {
        float rate = target > previous ? DarkAdaptation : LightAdaptation;
        return previous + (target - previous) * (1 - MathF.Exp(-Math.Clamp(seconds, 0, MaxStep) * rate));
    }
}

/// <summary>
/// Color grading of the main camera, applied around the tone curve. White balance, contrast and
/// saturation act on exposed linear light. Lift, gamma and gain act on the tone-mapped result
/// before <see cref="Scene.PostTint"/>. Requires HdrExposure. See docs/post-effects.md#color-grading.
/// </summary>
/// <param name="Temperature">Warmth from -1 (cooler, blue) to 1 (warmer, amber).</param>
/// <param name="Tint">From -1 (green) to 1 (magenta).</param>
/// <param name="Contrast">Contrast around middle gray in log space. One keeps the image.</param>
/// <param name="Saturation">Zero is grayscale, one keeps the image, two doubles the chroma.</param>
public readonly record struct ColorGrading(float Temperature = 0, float Tint = 0, float Contrast = 1, float Saturation = 1)
{
    /// <summary>Added to the shadows: each channel moves black toward this value. Zero by default.</summary>
    public Vector3 Lift { get; init; }
    /// <summary>Midtone power per channel. Above one brightens the midtones. One by default.</summary>
    public Vector3 Gamma { get; init; } = Vector3.One;
    /// <summary>Multiplier on the highlights per channel. One by default.</summary>
    public Vector3 Gain { get; init; } = Vector3.One;

    /// <summary>
    /// How far dark colors keep their hue, from 0 to 1. The tone curve maps each channel on its own, and its toe makes dark
    /// warm colors almost pure red. Zero by default.
    /// </summary>
    public float DarkHue { get; init; }

    /// <summary>A neutral grade.</summary>
    public ColorGrading() : this(0, 0, 1, 1) { }

    internal void Validate()
    {
        if (!(Temperature is >= -1 and <= 1) || !(Tint is >= -1 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Temperature), "Expected temperature and tint in [-1, 1].");
        if (!(Contrast is >= 0 and <= 4) || !(Saturation is >= 0 and <= 4))
            throw new ArgumentOutOfRangeException(nameof(Contrast), "Expected contrast and saturation in [0, 4].");
        if (!(DarkHue is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(DarkHue), "Expected a dark hue in [0, 1].");
        if (!InRange(Lift, -1, 1)) throw new ArgumentOutOfRangeException(nameof(Lift), "Expected lift in [-1, 1].");
        if (!InRange(Gamma, .1f, 10)) throw new ArgumentOutOfRangeException(nameof(Gamma), "Expected gamma in [0.1, 10].");
        if (!InRange(Gain, 0, 4)) throw new ArgumentOutOfRangeException(nameof(Gain), "Expected gain in [0, 4].");
    }

    private static bool InRange(Vector3 v, float min, float max) =>
        v.X >= min && v.X <= max && v.Y >= min && v.Y <= max && v.Z >= min && v.Z <= max;

    /// <summary>
    /// Linear RGB multipliers for the white balance, with a luminance of one. Temperature moves
    /// the assumed illuminant along the daylight locus and tint across it. The image is divided by
    /// the illuminant's color relative to D65, so a bluer illuminant gives a warmer image.
    /// </summary>
    public Vector3 Balance
    {
        get
        {
            if (Temperature == 0 && Tint == 0) return Vector3.One;
            var neutral = Illuminant(0, 0);
            var light = Illuminant(Temperature, Tint);
            var gains = new Vector3((float)(neutral.R / light.R), (float)(neutral.G / light.G), (float)(neutral.B / light.B));
            return gains / Vector3.Dot(gains, Luma);
        }
    }

    /// <summary>Rec. 709 luminance weights, as the shaders use them.</summary>
    public static readonly Vector3 Luma = new(.2126f, .7152f, .0722f);

    // The illuminant's chromaticity on (or across) the CIE daylight locus, as linear sRGB.
    private static (double R, double G, double B) Illuminant(float temperature, float tint)
    {
        double t1 = temperature * 10 / 6.0, t2 = tint * 10 / 6.0;
        double x = .31271 - t1 * (t1 < 0 ? .1 : .05);
        double y = 2.87 * x - 3 * x * x - .27509507 + t2 * .05;
        double X = x / y, Z = (1 - x - y) / y;
        return (3.2404542 * X - 1.5371385 - .4985314 * Z,
            -.9692660 * X + 1.8760108 + .0415560 * Z,
            .0556434 * X - .2040259 + 1.0572252 * Z);
    }
}

/// <summary>
/// Depth of field for the main camera. Surfaces nearer or farther than the focus band blur in
/// proportion to their distance from it, up to <see cref="Radius"/>. Requires HdrExposure and a
/// perspective camera. See docs/post-effects.md#depth-of-field.
/// </summary>
/// <param name="FocusDistance">View depth of the sharpest plane, in world units.</param>
/// <param name="FocusRange">Depth on each side of the focus plane that stays sharp.</param>
/// <param name="Radius">The largest blur radius as a fraction of the output height. Capped at <see cref="MaxPixels"/>.</param>
public readonly record struct DepthOfField(float FocusDistance = 10, float FocusRange = 0, float Radius = .01f)
{
    /// <summary>The largest radius in pixels, whatever the output height.</summary>
    public const int MaxPixels = 32;
    /// <summary>Gather taps per pixel.</summary>
    public const int Taps = 48;

    /// <summary>Focus at ten units, no sharp band, and a radius of 1% of the height.</summary>
    public DepthOfField() : this(10, 0, .01f) { }

    internal void Validate()
    {
        if (!(FocusDistance is > 0 and < 1e6f))
            throw new ArgumentOutOfRangeException(nameof(FocusDistance), "Expected a positive finite focus distance.");
        if (!(FocusRange is >= 0 and < 1e6f))
            throw new ArgumentOutOfRangeException(nameof(FocusRange), "Expected a nonnegative finite focus range.");
        if (!(Radius is >= 0 and <= .1f))
            throw new ArgumentOutOfRangeException(nameof(Radius), "Expected a radius in [0, 0.1] of the output height.");
    }

    /// <summary>The blur radius in pixels on an output of this height.</summary>
    public float RadiusPixels(int height) => Math.Min(Radius * height, MaxPixels);

    /// <summary>Blur radius in pixels of a surface at a view depth, the circle of confusion the shader uses.</summary>
    public float Blur(float depth, int height)
    {
        float radius = RadiusPixels(height);
        if (!(depth < float.PositiveInfinity)) return radius;
        return radius * Math.Min(Math.Max(MathF.Abs(depth - FocusDistance) - FocusRange, 0) / Math.Max(depth, 1e-4f), 1);
    }

    // Scale the radius before applying the direction, as in the original disk construction.
    // Pre-multiplying them can change which way a half-pixel offset rounds.
    private static readonly (double Radius, double X, double Y)[] Disk = MakeDisk();

    private static (double, double, double)[] MakeDisk()
    {
        var disk = new (double, double, double)[Taps];
        for (int i = 0; i < disk.Length; i++)
        {
            double angle = i * 2.399963229728653;
            disk[i] = (Math.Sqrt((i + .5) / Taps), Math.Cos(angle), Math.Sin(angle));
        }
        return disk;
    }

    /// <summary>
    /// Integer pixel offsets and radii of the gather taps on a Vogel disk, (dx, dy, radius, 0)
    /// with Y down. Hosts upload them so both round each offset the same way.
    /// </summary>
    public static void FillTaps(Span<Vector4> taps, float radius)
    {
        if (taps.Length < Taps) throw new ArgumentException($"Expected room for {Taps} taps.", nameof(taps));
        for (int i = 0; i < Taps; i++)
        {
            var sample = Disk[i];
            double r = radius * sample.Radius;
            taps[i] = new((float)Math.Floor(sample.X * r + .5), (float)Math.Floor(sample.Y * r + .5), (float)r, 0);
        }
    }
}

/// <summary>
/// Motion blur for the main camera from the motion vectors of temporal anti-aliasing. Moving
/// objects and camera turns smear along their screen motion over the open shutter. Works with or
/// without <see cref="Scene.Temporal"/>. Requires HdrExposure. See docs/post-effects.md#motion-blur.
/// </summary>
/// <param name="Shutter">Fraction of the frame interval the shutter stays open, from 0 to 1. Half is a 180° shutter.</param>
public readonly record struct MotionBlur(float Shutter = .5f)
{
    /// <summary>The longest blur on either side of a pixel, in pixels. Also the tile size of the velocity search.</summary>
    public const int MaxPixels = 32;
    /// <summary>Taps along the dominant motion of each pixel.</summary>
    public const int Taps = 16;

    /// <summary>A 180° shutter.</summary>
    public MotionBlur() : this(.5f) { }

    internal void Validate()
    {
        if (!(Shutter is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Shutter), "Expected a shutter fraction in [0, 1].");
    }
}

/// <summary>
/// Frame-to-frame state of automatic exposure, shared by both hosts: the time step since the
/// previous frame and whether this frame starts over at the target instead of adapting.
/// </summary>
public sealed class ExposureHistory
{
    private bool _valid, _pending;
    private float _time;
    private int _shot;

    /// <summary>Seconds since the previous metered frame, from Lighting.EyeTime.W, clamped to [0, 1].</summary>
    public float Step { get; private set; }
    /// <summary>True when this frame jumps to the metered exposure.</summary>
    public bool Reset { get; private set; }

    /// <summary>Start over on the next frame, for example after a replay seek.</summary>
    public void Invalidate() => _pending = true;

    /// <summary>Begin a frame with automatic exposure. Camera cuts and requests start over.</summary>
    public void Begin(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        float time = scene.Lighting?.EyeTime.W ?? 0;
        Reset = !_valid || _pending || scene.CameraShot != _shot;
        Step = Reset ? 0 : Math.Clamp(time - _time, 0, AutoExposure.MaxStep);
        _time = time;
        _shot = scene.CameraShot;
        _valid = true;
        _pending = false;
    }

    /// <summary>Forget the adapted value when automatic exposure turns off or its targets are lost.</summary>
    public void Stop() => _valid = false;
}

/// <summary>
/// Uniform data for the post effects, in the order both hosts upload it. See effects.frag.
/// </summary>
public static class PostEffectData
{
    /// <summary>Floats in <see cref="FillGrade"/>: four vectors.</summary>
    public const int GradeFloats = 16;

    /// <summary>
    /// White balance and contrast, lift and saturation, gamma and an active flag, then gain. A
    /// missing grade writes a zero flag and the shader skips it.
    /// </summary>
    public static void FillGrade(Span<float> data, ColorGrading? grading)
    {
        if (data.Length < GradeFloats) throw new ArgumentException($"Expected {GradeFloats} floats.", nameof(data));
        var g = grading ?? new ColorGrading();
        var balance = g.Balance;
        Write(data, 0, balance, g.Contrast);
        Write(data, 4, g.Lift, g.Saturation);
        Write(data, 8, g.Gamma, grading.HasValue ? 1 : 0);
        Write(data, 12, g.Gain, g.DarkHue);
    }

    /// <summary>
    /// The coefficients that give the reciprocal of a pixel's view depth from its normalized device
    /// coordinates (Y up) and the depth the host stored, 1 at the near plane and 0 at the far one: depth = 1 / dot(row, (x, y, z, 1)). An orthographic
    /// camera puts every surface at depth one. A singular matrix gives zero, which reads as infinitely far.
    /// </summary>
    public static Vector4 DepthRow(Matrix4x4 viewProjection)
    {
        if (!ReversedDepth.Inverse(viewProjection, out var inverse)) return Vector4.Zero;
        return new(inverse.M14, inverse.M24, inverse.M34, inverse.M44);
    }

    private static void Write(Span<float> data, int offset, Vector3 v, float w)
    {
        data[offset] = v.X;
        data[offset + 1] = v.Y;
        data[offset + 2] = v.Z;
        data[offset + 3] = w;
    }
}

/// <summary>
/// Flow-based extended difference of Gaussians on the graded picture, before the lens and HUD.
/// Sigma and FlowSigma are in pixels across and along edges. Ratio widens the second kernel.
/// When PreserveColor is true, ink darkens the picture. Otherwise the result is black on white.
/// Adapted from https://vgpu.sh/primitives/flow-xdog-lines (MIT, see vgpu-LICENSE.txt).
/// </summary>
public readonly record struct FlowXdog(float Sigma = 1.4f, float Ratio = 1.6f, float Sharpen = 20, float FlowSigma = 3,
    float Threshold = .45f, float Sharpness = 8, float Strength = 1, bool PreserveColor = false)
{
    public FlowXdog() : this(Sigma: 1.4f) { }

    internal void Validate()
    {
        if (!(Sigma is >= .5f and <= 8)) throw new ArgumentOutOfRangeException(nameof(Sigma));
        if (!(Ratio is >= 1 and <= 3)) throw new ArgumentOutOfRangeException(nameof(Ratio));
        if (!(Sharpen is >= 0 and <= 200)) throw new ArgumentOutOfRangeException(nameof(Sharpen));
        if (!(FlowSigma is >= .5f and <= 20)) throw new ArgumentOutOfRangeException(nameof(FlowSigma));
        if (!(Threshold is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Threshold));
        if (!(Sharpness is >= 0 and <= 200)) throw new ArgumentOutOfRangeException(nameof(Sharpness));
        if (!(Strength is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Strength));
    }
}
