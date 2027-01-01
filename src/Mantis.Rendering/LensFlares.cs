using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>What one part of a lens flare looks like.</summary>
public enum FlareShape
{
    /// <summary>A soft round glow.</summary>
    Glow,
    /// <summary>A horizontal line, as an anamorphic film lens makes.</summary>
    Streak,
    /// <summary>Rays from the middle, <see cref="FlareElement.Rays"/> in number.</summary>
    Star,
    /// <summary>The bright image of the lens opening with six blades.</summary>
    Ghost,
    /// <summary>A thin round halo that splits into colors.</summary>
    Ring
}

/// <summary>One part of the flare that each light makes in the lens.</summary>
/// <param name="Shape">What it looks like.</param>
/// <param name="Size">From its middle to its edge, as a share of the picture's height.</param>
/// <param name="Color">Linear color for light that arrives with a strength of one.</param>
/// <param name="Place">
/// Where it stands on the line from the light through the middle of the picture: 0 on the light, 1 in the middle and 2 as
/// far on the other side.
/// </param>
public readonly record struct FlareElement(FlareShape Shape, float Size, Vector3 Color, float Place = 0)
{
    /// <summary>Rays of a star. A lens with an even number of blades makes as many, one with an odd number twice as many.</summary>
    public int Rays { get; init; } = 6;
    /// <summary>Height of a streak over its length.</summary>
    public float Thickness { get; init; } = .025f;

    internal void Validate()
    {
        static bool Positive(float v) => float.IsFinite(v) && v >= 0;
        if (!Enum.IsDefined(Shape)) throw new ArgumentOutOfRangeException(nameof(Shape));
        if (!(Size is > 0 and <= 4)) throw new ArgumentOutOfRangeException(nameof(Size), "Expected a flare size in (0, 4] picture heights.");
        if (!Positive(Color.X) || !Positive(Color.Y) || !Positive(Color.Z))
            throw new ArgumentOutOfRangeException(nameof(Color), "Expected a finite nonnegative linear color.");
        if (!(Place is >= -4 and <= 4)) throw new ArgumentOutOfRangeException(nameof(Place), "Expected a place in [-4, 4].");
        if (Rays is < 2 or > 32) throw new ArgumentOutOfRangeException(nameof(Rays), "Expected 2 to 32 rays.");
        if (!(Thickness is > 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Thickness), "Expected a thickness in (0, 1].");
    }
}

/// <summary>
/// The glare that bright lights make inside a camera lens. Assign to <see cref="Scene.LensFlares"/> and give the lamps that
/// shine into the camera a <see cref="LocalLight.Flare"/>. A flare fades as something covers its light. Requires
/// <see cref="Scene.HdrExposure"/>. See docs/post-effects.md#lens-flares.
/// </summary>
public sealed record LensFlares
{
    /// <summary>Flares drawn in one frame. Of more lights, those that arrive strongest.</summary>
    public const int Limit = 32;
    /// <summary>Parts that one flare can have.</summary>
    public const int ElementLimit = 16;

    /// <summary>Scale for all flares.</summary>
    public float Strength { get; init; } = 1;
    /// <summary>Scale for the flare of the sun. Zero, the default, makes none.</summary>
    public float Sun { get; init; }
    /// <summary>Radius of the sun in the sky, in radians, for what covers it.</summary>
    public float SunRadius { get; init; } = .01f;
    /// <summary>The parts of each flare.</summary>
    public IReadOnlyList<FlareElement> Elements { get; init; } = Spherical;

    /// <summary>A common round lens: a glow, a star, a halo and a few images of the opening.</summary>
    public static IReadOnlyList<FlareElement> Spherical { get; } = Array.AsReadOnly<FlareElement>(
    [
        new(FlareShape.Glow, .32f, new(.16f, .14f, .12f)),
        new(FlareShape.Star, .22f, new(.35f, .33f, .3f)),
        new(FlareShape.Ring, .42f, new(.007f)),
        new(FlareShape.Ghost, .035f, new(.02f, .035f, .025f), .55f),
        new(FlareShape.Ghost, .075f, new(.008f, .014f, .022f), 1.3f),
        new(FlareShape.Ghost, .024f, new(.04f, .024f, .012f), 1.55f),
        new(FlareShape.Ghost, .13f, new(.011f, .006f, .012f), 2.1f)
    ]);

    /// <summary>A wide film lens: long blue streaks with a small glow.</summary>
    public static IReadOnlyList<FlareElement> Anamorphic { get; } = Array.AsReadOnly<FlareElement>(
    [
        new(FlareShape.Glow, .2f, new(.14f, .14f, .15f)),
        new(FlareShape.Streak, 1.1f, new(.1f, .18f, .42f)) { Thickness = .012f },
        new(FlareShape.Streak, .35f, new(.3f, .36f, .5f)) { Thickness = .02f },
        new(FlareShape.Ghost, .05f, new(.008f, .016f, .035f), 1.4f),
        new(FlareShape.Ghost, .09f, new(.006f, .01f, .022f), 2)
    ]);

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Elements);
        if (!(Strength is >= 0 and <= 1000)) throw new ArgumentOutOfRangeException(nameof(Strength), "Expected a flare strength in [0, 1000].");
        if (!(Sun is >= 0 and <= 1000)) throw new ArgumentOutOfRangeException(nameof(Sun), "Expected a flare strength in [0, 1000].");
        if (!(SunRadius is > 0 and <= .5f)) throw new ArgumentOutOfRangeException(nameof(SunRadius), "Expected a radius in (0, 0.5] radians.");
        if (Elements.Count > ElementLimit) throw new ArgumentException($"A flare has at most {ElementLimit} parts.");
        foreach (var element in Elements) element.Validate();
    }

    /// <summary>
    /// Write one instance for each part of each flare in front of the camera, and return their number. The list takes
    /// <see cref="Limit"/> times <see cref="ElementLimit"/>. Sources gets the position and radius of each light.
    /// </summary>
    internal int Collect(Scene scene, Span<FlareInstance> instances, Span<Vector4> sources, out int lights)
    {
        lights = 0;
        if (scene.Lighting is not { } lighting || Strength <= 0 || Elements.Count == 0) return 0;
        Span<(Vector4 Source, Vector3 Light, float Strongest)> found = stackalloc (Vector4, Vector3, float)[Limit];
        int count = 0;
        var eye = new Vector3(lighting.EyeTime.X, lighting.EyeTime.Y, lighting.EyeTime.Z);
        var camera = scene.ViewProjection;
        float exposure = lighting.SunExposure.W;
        var sun = new Vector3(lighting.SunExposure.X, lighting.SunExposure.Y, lighting.SunExposure.Z);
        if (Sun > 0 && sun != Vector3.Zero)
        {
            sun = Vector3.Normalize(sun);
            Add(found, ref count, camera, new(sun, 0), new(sun, -MathF.Tan(SunRadius)), scene.SunLight * (Sun * Strength * exposure));
        }
        foreach (ref readonly var lamp in scene.LocalLights.AsSpan())
        {
            if (lamp.Flare <= 0) continue;
            var light = lamp.Intensity * (lamp.Flare * Strength * exposure);
            var ray = eye - lamp.Position;
            float distance = ray.Length();
            if (light == Vector3.Zero || distance < 1e-3f) continue;
            ray /= distance;
            if (lamp.IsArea) light *= MathF.Max(0, Vector3.Dot(ray, Vector3.Normalize(lamp.Direction)));
            else if (lamp.IsSpot)
            {
                float angle = Vector3.Dot(ray, Vector3.Normalize(lamp.Direction));
                float s = Math.Clamp((angle - lamp.OuterCosine) / MathF.Max(lamp.InnerCosine - lamp.OuterCosine, 1e-6f), 0, 1);
                light *= s * s * (3 - 2 * s);
            }
            if (light == Vector3.Zero) continue;
            if (lamp.Pattern is { } pattern) light *= pattern.Toward(lamp, ray);
            light *= Clearness(scene, eye, lamp.Position) / MathF.Max(distance * distance, .25f);
            Add(found, ref count, camera, new(lamp.Position, 1), new(lamp.Position, MathF.Min(lamp.FlareRadius, .9f * distance)), light);
        }
        int at = 0;
        for (; lights < count; lights++)
        {
            ref readonly var flare = ref found[lights];
            sources[lights] = flare.Source;
            foreach (var element in Elements)
                instances[at++] = new(flare.Source, new(flare.Light * element.Color, element.Place),
                    new(element.Size, element.Shape == FlareShape.Streak ? element.Size * element.Thickness : element.Size, (int)element.Shape + 8 * lights, element.Rays));
        }
        return at;
    }

    /// <summary>
    /// Find the same lights in the last frame, the nearest one for each. Gives the place in the last list, or -1.
    /// </summary>
    internal static void Match(ReadOnlySpan<Vector4> sources, ReadOnlySpan<Vector4> last, Vector3 eye, Span<int> places)
    {
        Span<bool> taken = stackalloc bool[Limit];
        for (int i = 0; i < sources.Length; i++)
        {
            places[i] = -1;
            bool sun = sources[i].W < 0;
            var place = new Vector3(sources[i].X, sources[i].Y, sources[i].Z);
            // Fast lights move about half a unit a frame. A light that takes over the value of another only fades in.
            float nearest = sun ? float.MaxValue : .5f + .05f * Vector3.Distance(place, eye);
            for (int k = 0; k < last.Length; k++)
            {
                float distance = Vector3.Distance(place, new(last[k].X, last[k].Y, last[k].Z));
                if (taken[k] || last[k].W < 0 != sun || distance > nearest) continue;
                (nearest, places[i]) = (distance, k);
            }
            if (places[i] >= 0) taken[places[i]] = true;
        }
    }

    private static void Add(Span<(Vector4 Source, Vector3 Light, float Strongest)> found, ref int count, in Matrix4x4 camera,
        Vector4 place, Vector4 source, Vector3 light)
    {
        float strongest = MathF.Max(light.X, MathF.Max(light.Y, light.Z));
        // Fainter than the darkest step of a display.
        if (!(strongest > 1e-3f)) return;
        var clip = Vector4.Transform(place, camera);
        if (!(clip.W > 1e-4f) || MathF.Abs(clip.X) >= clip.W || MathF.Abs(clip.Y) >= clip.W) return;
        int at = count < found.Length ? count++ : 0;
        if (count == found.Length && at == 0)
            for (int i = 1; i < count; i++)
                if (found[i].Strongest < found[at].Strongest) at = i;
        if (found[at].Strongest < strongest) found[at] = (source, light, strongest);
    }

    // The part of the light that passes the scene's fog, as fogDepth in fog.frag and applyHaze in lit.frag find it.
    private static float Clearness(Scene scene, Vector3 eye, Vector3 lamp)
    {
        float distance = Vector3.Distance(eye, lamp), depth = 0;
        if (scene.Atmosphere is { Density: > 0 } fog)
        {
            float from = eye.Y - fog.Height, rise = lamp.Y - eye.Y, to = from + rise, k = fog.Falloff, length = MathF.Min(distance, fog.Distance);
            float Below(float h) => h > 0 ? (1 - MathF.Exp(-k * h)) / k : h;
            depth = MathF.Abs(rise) * k < .01f ? fog.Density * MathF.Exp(-k * MathF.Max(from + .5f * rise, 0)) * length
                : fog.Density * (Below(to) - Below(from)) / rise * length;
        }
        float haze = scene.Lighting!.Value.Haze.W;
        if (haze > 0) depth += haze * MathF.Max(0, distance - 3) * (.86f + .14f * Math.Clamp(1 - lamp.Y * .05f, 0, 1));
        return MathF.Exp(-MathF.Max(depth, 0));
    }
}

/// <summary>One part of one flare as flare.vert.wgsl reads it.</summary>
/// <param name="Source">The light's position and radius. For the sun its direction and the radius, negated, at a distance of one.</param>
/// <param name="ColorPlace">Exposed color and the place on the line through the middle.</param>
/// <param name="Shape">Half the width and height in picture heights, the <see cref="FlareShape"/> plus eight times the number of the light, and the rays of a star.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct FlareInstance(Vector4 Source, Vector4 ColorPlace, Vector4 Shape);
