using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Opt-in participating media for a lit scene: height fog lit by the shadowed sun, which forms light
/// shafts, by local lights with their shadows and by an ambient term, plus local smoke volumes and a moving
/// cloud layer that also shadows the sun. Assign to <see cref="Scene.Atmosphere"/>. Distances are in
/// world units and densities are extinction per world unit. Colors are linear.
/// </summary>
public sealed record Atmosphere
{
    /// <summary>Fog volumes drawn in one frame. Of a longer list, those that matter most on screen.</summary>
    public const int MaxVolumes = 8;
    /// <summary>Fog volumes a scene may list.</summary>
    public const int VolumeLimit = 1024;

    /// <summary>Extinction per unit at <see cref="Height"/>. Zero leaves only the volumes and clouds.</summary>
    public float Density { get; init; } = .02f;
    /// <summary>Height where the fog has its full density.</summary>
    public float Height { get; init; }
    /// <summary>Exponential density falloff per unit above Height. Zero gives uniform fog.</summary>
    public float Falloff { get; init; } = .12f;
    /// <summary>Single-scattering albedo of the fog in [0, 1] per channel.</summary>
    public Vector3 Albedo { get; init; } = new(.9f, .92f, .95f);
    /// <summary>Henyey-Greenstein asymmetry in [-0.9, 0.9]. Positive values brighten shafts toward the sun.</summary>
    public float Anisotropy { get; init; } = .55f;
    /// <summary>Scale for sunlight scattered by the fog. Zero removes light shafts.</summary>
    public float SunIntensity { get; init; } = 1;
    /// <summary>Unshadowed linear sky radiance scattered by the fog, independent of the sun.</summary>
    public Vector3 Ambient { get; init; } = new(.05f, .06f, .075f);
    /// <summary>Scale for scattered local lights, times each light's <see cref="LocalLight.Scatter"/>. Lights with a shadow leave the air behind walls dark.</summary>
    public float LocalLights { get; init; } = 1;
    /// <summary>Longest marched path from the eye. Surfaces and sky beyond it get the fog of this distance.</summary>
    public float Distance { get; init; } = 80;
    /// <summary>Samples per pixel along the view ray. Zero selects the host's quality tier: 12, 24 or 48.</summary>
    public int Steps { get; init; }
    /// <summary>
    /// March one ray for each 2 x 2 pixels and blend the pixels from the four rays around them, about a quarter
    /// of the samples. Pixels where all four rays end behind or in front of too much fog are marched on their own.
    /// Edges of light shafts and lamp beams get about a pixel softer. Clouds, rain and snow keep full resolution.
    /// </summary>
    public bool HalfResolution { get; init; }
    /// <summary>
    /// Spheres and boxes of fog or smoke, at most <see cref="VolumeLimit"/>. Each frame draws up to
    /// <see cref="MaxVolumes"/> of them and fades the ones near that limit.
    /// </summary>
    public FogVolume[] Volumes { get; init; } = [];
    /// <summary>Optional moving cloud layer. It shadows lit surfaces and the fog.</summary>
    public CloudLayer? Clouds { get; init; }
    /// <summary>Optional mist that follows the land. It adds to the height fog and takes its color and asymmetry.</summary>
    public MistLayer? Mist { get; init; }

    /// <summary>Step count for a host quality preset when <see cref="Steps"/> is zero.</summary>
    public static int StepsFor(string quality) => quality switch
    {
        "review" => 12,
        "cinematic" => 48,
        _ => 24
    };

    internal void Validate()
    {
        static bool Unit(float v) => v is >= 0 and <= 1;
        static bool Color(Vector3 c) => float.IsFinite(c.X) && float.IsFinite(c.Y) && float.IsFinite(c.Z)
            && c.X >= 0 && c.Y >= 0 && c.Z >= 0;
        if (!(Density is >= 0 and <= 10))
            throw new ArgumentOutOfRangeException(nameof(Density), "Expected a fog density in [0, 10] per unit.");
        if (!float.IsFinite(Height))
            throw new ArgumentOutOfRangeException(nameof(Height), "Expected a finite fog height.");
        if (!(Falloff is >= 0 and <= 10))
            throw new ArgumentOutOfRangeException(nameof(Falloff), "Expected a falloff in [0, 10] per unit.");
        if (!Unit(Albedo.X) || !Unit(Albedo.Y) || !Unit(Albedo.Z))
            throw new ArgumentOutOfRangeException(nameof(Albedo), "Expected an albedo in [0, 1] per channel.");
        if (!(Anisotropy is >= -.9f and <= .9f))
            throw new ArgumentOutOfRangeException(nameof(Anisotropy), "Expected an anisotropy in [-0.9, 0.9].");
        if (!(SunIntensity is >= 0 and <= 1000))
            throw new ArgumentOutOfRangeException(nameof(SunIntensity), "Expected a sun intensity in [0, 1000].");
        if (!Color(Ambient))
            throw new ArgumentOutOfRangeException(nameof(Ambient), "Expected a finite nonnegative ambient color.");
        if (!(LocalLights is >= 0 and <= 1000))
            throw new ArgumentOutOfRangeException(nameof(LocalLights), "Expected a local light scale in [0, 1000].");
        if (!(Distance is > 0 and <= 100000))
            throw new ArgumentOutOfRangeException(nameof(Distance), "Expected a march distance in (0, 100000].");
        if (Steps is < 0 or > 256)
            throw new ArgumentOutOfRangeException(nameof(Steps), "Expected zero or up to 256 steps.");
        ArgumentNullException.ThrowIfNull(Volumes);
        if (Volumes.Length > VolumeLimit)
            throw new ArgumentException($"An atmosphere accepts at most {VolumeLimit} volumes.", nameof(Volumes));
        foreach (var volume in Volumes)
        {
            var c = volume.Center;
            if (!float.IsFinite(c.X) || !float.IsFinite(c.Y) || !float.IsFinite(c.Z) ||
                !(volume.Radius is > 0 and <= 100000) || !(volume.Density is >= 0 and <= 100) ||
                !Unit(volume.Albedo.X) || !Unit(volume.Albedo.Y) || !Unit(volume.Albedo.Z))
                throw new ArgumentException("Expected a finite volume center, positive radius, density in [0, 100] " +
                    "and albedo in [0, 1].", nameof(Volumes));
            if (!float.IsFinite(volume.Drift.X) || !float.IsFinite(volume.Drift.Y) || !float.IsFinite(volume.Drift.Z) ||
                !Unit(volume.Billows))
                throw new ArgumentException("Expected a finite volume drift and billows in [0, 1].", nameof(Volumes));
            if (!volume.IsBox) continue;
            var half = volume.HalfExtents;
            if (!(half.X > 0) || !(half.Y > 0) || !(half.Z > 0) || !(volume.Softness is >= 0 and <= 100000) ||
                !(MathF.Abs(volume.Rotation.LengthSquared() - 1) < 1e-3f))
                throw new ArgumentException("Expected a box volume with positive half extents, a unit rotation and a " +
                    "nonnegative softness.", nameof(Volumes));
        }
        Clouds?.Validate();
        Mist?.Validate();
    }
}

/// <summary>
/// A sphere of smoke whose density fades to zero at its radius, or a box from <see cref="Box"/> for the air of a room.
/// Billows drift with <see cref="Drift"/> in units per second, so a seeked frame shows the same shape.
/// </summary>
public readonly record struct FogVolume(Vector3 Center, float Radius, float Density, Vector3 Albedo)
{
    public Vector3 Drift { get; init; } = new(0, .3f, 0);
    /// <summary>How uneven the density is, from 0 for even air to 1 for smoke.</summary>
    public float Billows { get; init; } = 1;
    /// <summary>Half the size of a box along its own axes. Zero for a sphere.</summary>
    public Vector3 HalfExtents { get; private init; }
    /// <summary>Turns a box around its center.</summary>
    public Quaternion Rotation { get; init; } = Quaternion.Identity;
    /// <summary>Distance inside each face of a box over which its density rises from zero.</summary>
    public float Softness { get; init; }
    public bool IsBox => HalfExtents != Vector3.Zero;

    /// <summary>
    /// A box of even fog, such as the dust in a room. Nothing lies outside its faces. The density rises to its full
    /// value over <paramref name="softness"/> units inside them.
    /// </summary>
    public static FogVolume Box(Vector3 center, Vector3 halfExtents, float density, Vector3 albedo, float softness = .25f) =>
        new(center, halfExtents.Length(), density, albedo) { HalfExtents = halfExtents, Softness = softness, Billows = 0 };
}

/// <summary>
/// Clouds between Base and Base + Thickness. They have a shape in all three dimensions: sunlight passes through them,
/// their shadows match them, and mountains and cameras can reach into them. Everything follows from these settings and
/// the time, so a seek shows the same sky. See docs/atmosphere.md.
/// </summary>
public sealed record CloudLayer
{
    /// <summary>Fraction of the sky covered, in [0, 1].</summary>
    public float Coverage { get; init; } = .5f;
    /// <summary>World height of the flat undersides.</summary>
    public float Base { get; init; } = 600;
    /// <summary>Height of the layer, which the tallest clouds fill when <see cref="Towers"/> is one.</summary>
    public float Thickness { get; init; } = 600;
    /// <summary>Extinction per unit inside a cloud.</summary>
    public float Density { get; init; } = .03f;
    /// <summary>Width of the largest clouds.</summary>
    public float FeatureSize { get; init; } = 800;
    /// <summary>How high clouds grow, from 0 for a low, flat sheet to 1 for storm clouds that rise through the whole layer.</summary>
    public float Towers { get; init; } = .4f;
    /// <summary>Movement on X and Z in units per second.</summary>
    public Vector2 Wind { get; init; } = new(12, 4);
    /// <summary>
    /// How far the clouds have moved on X and Z. Null moves them by <see cref="Wind"/> since time zero. Set it when the
    /// wind changes, because a new wind would otherwise move the whole sky at once. <see cref="WeatherTimeline.Clouds"/> does.
    /// </summary>
    public Vector2? Travel { get; init; }
    /// <summary>How strongly clouds dim direct sunlight on surfaces and in fog, in [0, 1].</summary>
    public float Shadow { get; init; } = 1;

    /// <summary>
    /// Width in radians of the brush strokes that the clouds are painted with, up to .2. Zero draws them as they are. A stroke
    /// stays where it is in the sky and takes one color from the cloud behind it.
    /// </summary>
    public float Strokes { get; init; }

    /// <summary>This layer under a kind of weather: its cover, and taller, denser clouds as a storm builds.</summary>
    public CloudLayer Under(SkyWeather weather) => this with
    {
        Coverage = weather.Clouds, Towers = Towers + (1 - Towers) * weather.Storm, Density = Density * (1 + weather.Storm),
        Thickness = Thickness * (1 + weather.Storm)
    };

    internal Vector2 TravelAt(float time) => Travel ?? Wind * time;

    internal void Validate()
    {
        if (!(Coverage is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Coverage), "Expected a cloud coverage in [0, 1].");
        if (!float.IsFinite(Base))
            throw new ArgumentOutOfRangeException(nameof(Base), "Expected a finite cloud base.");
        if (!(Thickness is > 0 and <= 100000))
            throw new ArgumentOutOfRangeException(nameof(Thickness), "Expected a positive cloud thickness.");
        if (!(Density is >= 0 and <= 10))
            throw new ArgumentOutOfRangeException(nameof(Density), "Expected a cloud density in [0, 10] per unit.");
        if (!(FeatureSize is > 0 and <= 1000000))
            throw new ArgumentOutOfRangeException(nameof(FeatureSize), "Expected a positive feature size.");
        if (!float.IsFinite(Wind.X) || !float.IsFinite(Wind.Y))
            throw new ArgumentOutOfRangeException(nameof(Wind), "Expected a finite wind.");
        if (!(Towers is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Towers), "Expected cloud towers in [0, 1].");
        if (Strokes is not 0 and not (>= .001f and <= .2f))
            throw new ArgumentOutOfRangeException(nameof(Strokes), "Expected no cloud strokes or a width in [0.001, 0.2].");
        if (Travel is { } moved && !(float.IsFinite(moved.X) && float.IsFinite(moved.Y)))
            throw new ArgumentOutOfRangeException(nameof(Travel), "Expected a finite cloud travel.");
        if (!(Shadow is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Shadow), "Expected a cloud shadow strength in [0, 1].");
    }
}

/// <summary>
/// Shared native and browser uniform data for the atmosphere pass, std140 like fog.frag: the inverse
/// camera, the single sun map, eye and time, sun and exposure, fog color and density, fog shape,
/// lighting, ambient with the volume count, the cloud layer and its travel, then <see cref="VolumeFloats"/> numbers per
/// volume, the color of sunlight, the shape of the clouds, where they stand, the corner of their shadow map,
/// lightning with the pass, and the <see cref="MistLayer"/> with its wakes.
/// <see cref="CloudShadow"/> follows the cascades in the lit block, so surfaces and fog get the same cloud shadows.
/// </summary>
public sealed class AtmosphereBuffer
{
    /// <summary>Center and bounding radius, albedo and density, drift and billows, inverse rotation, half extents and softness.</summary>
    public const int VolumeFloats = 20;
    public const int Floats = 64 + VolumeFloats * Atmosphere.MaxVolumes + 20 + MistFloats;
    private const int MistFloats = 12 + 8 * MistLayer.MaxWakes;
    /// <summary>Offset of the two cloud vectors.</summary>
    public const int CloudOffset = 56;
    /// <summary>Offset of the color of sunlight.</summary>
    public const int SunOffset = 64 + VolumeFloats * Atmosphere.MaxVolumes;
    /// <summary>Offset of the growth, travel and reach of the clouds and whether the half-size picture of them exists.</summary>
    public const int CloudShapeOffset = SunOffset + 4;
    // The last component beside the cloud density curve and the brush is free in both fog programs.
    internal const int DirectLightsOffset = CloudShapeOffset + 7;
    private const int CloudMapOffset = CloudShapeOffset + 8, FlashOffset = CloudMapOffset + 4;
    /// <summary>Texels per side of the map of cloud shadows, and how many of them the largest clouds span.</summary>
    public const int CloudMapSide = 256;
    private const float CloudMapDetail = 14;
    /// <summary>Offset of the step count, filled in by a host when the scene leaves it at zero.</summary>
    public const int StepsOffset = 50;
    /// <summary>Offset of the output flag: one when the world stores linear HDR color.</summary>
    public const int LinearOffset = 51;
    /// <summary>
    /// Offset of the pass: 0 marches and blends every pixel, 1 marches one ray for each 2 x 2 pixels
    /// and 2 blends those over the world. <see cref="Update"/> writes 0. The fraction moves the first sample of
    /// every ray, see <see cref="PhaseOf"/>.
    /// </summary>
    public const int PassOffset = MistOffset - 1;
    /// <summary>
    /// Offset of the mist: the corner of its grid, points per unit and the first column that the host adds, then rise,
    /// softness, density and billows, then travel, billows per unit and churn. Two vectors for each wake follow: where
    /// the body is and was, and radius, strength, the points along one side of the grid and the number of wakes.
    /// </summary>
    public const int MistOffset = SunOffset + 20;
    /// <summary>Offset of the channels of <see cref="ResolveEffect.AtDistance"/>, zero to blend the effect before the fog.</summary>
    public const int SmokeOffset = SunOffset + 3;
    public float[] Data { get; } = new float[Floats];
    private readonly FogVolumeSlots _volumes = new();
    /// <summary>True when the last update found Scene.Atmosphere.</summary>
    public bool Active { get; private set; }
    /// <summary>The map of the mist in the last update, which hosts copy beside the light records.</summary>
    public GroundMist? Mist { get; private set; }
    /// <summary>True when it has a layer of clouds to draw.</summary>
    public bool HasClouds => Data[CloudOffset + 1] > 0;
    /// <summary>True when it has mist on the ground.</summary>
    public bool HasMist => Data[MistOffset + 6] > 0;

    /// <summary>Fill the buffer for a scene. Hosts then set the steps for their quality and the output flag.</summary>
    public void Update(Scene scene)
    {
        Array.Clear(Data);
        Active = false;
        Mist = null;
        Array.Clear(CloudShadow);
        if (scene.Atmosphere is not { } fog || scene.Lighting is not { } sun) return;
        Active = true;
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan());
        ReversedDepth.Inverse(scene.ViewProjection, out var inverse);
        matrices[0] = inverse;
        matrices[1] = sun.LightViewProjection;
        Write(32, sun.EyeTime);
        Write(36, sun.SunExposure);
        Write(40, new Vector4(fog.Albedo, fog.Density));
        Write(44, new Vector4(fog.Height, fog.Falloff, fog.Anisotropy, fog.Distance));
        Write(48, new Vector4(fog.SunIntensity, fog.LocalLights, fog.Steps, 0));
        _volumes.Update(scene, fog);
        Write(52, new Vector4(fog.Ambient, _volumes.Count));
        Write(SunOffset, new Vector4(scene.SunLight, scene.Resolve?.DistanceLayer ?? 0));
        if (fog.Clouds is { Coverage: > 0, Density: > 0 } c) UpdateClouds(scene, c, sun, fog.Height);
        if (fog.Mist is { Density: > 0 } mist)
        {
            Mist = mist.Ground;
            float unit = 1 / mist.FeatureSize;
            Write(MistOffset, new Vector4(mist.Ground.Corner, 1 / mist.Ground.Spacing, 0));
            Write(MistOffset + 4, new Vector4(mist.Rise, MathF.Max(mist.Softness, 1e-3f), mist.Density, mist.Billows));
            Write(MistOffset + 8, new Vector4(mist.Travel * unit, unit, mist.Churn));
            for (int i = 0; i < MistLayer.MaxWakes; i++)
            {
                var wake = i < mist.Wakes.Length ? mist.Wakes[i] : default;
                Write(MistOffset + 12 + 8 * i, new Vector4(wake.Now, wake.Before.X, wake.Before.Y));
                Write(MistOffset + 16 + 8 * i, new Vector4(wake.Radius, wake.Strength, mist.Ground.Side, mist.Wakes.Length));
            }
        }
        for (int i = 0; i < _volumes.Count; i++)
        {
            var v = fog.Volumes[_volumes.Drawn[i]];
            int at = 64 + VolumeFloats * i;
            Write(at, new Vector4(v.Center, v.Radius));
            Write(at + 4, new Vector4(v.Albedo, v.Density * _volumes.Strength[i]));
            Write(at + 8, new Vector4(v.Drift, v.Billows));
            if (!v.IsBox) continue;
            var turn = Quaternion.Conjugate(Quaternion.Normalize(v.Rotation));
            Write(at + 12, new Vector4(turn.X, turn.Y, turn.Z, turn.W));
            Write(at + 16, new Vector4(v.HalfExtents, v.Softness));
        }
    }

    private void UpdateClouds(Scene scene, CloudLayer c, in Lighting sun, float ground)
    {
        var travel = c.TravelAt(sun.EyeTime.W);
        Write(CloudOffset, new Vector4(c.Base, c.Thickness, c.Coverage, c.Density));
        Write(CloudOffset + 4, new Vector4(travel, c.FeatureSize, c.Shadow));
        // Clouds end where haze hides them, which lies further away for a layer of larger clouds.
        Write(CloudShapeOffset, new Vector4(c.Towers, travel.Length() / c.FeatureSize, 24 * (c.Thickness + c.FeatureSize), 0));
        Write(CloudShapeOffset + 4, new Vector4(CloudLevel(c.Coverage), CloudSlope, c.Strokes, 0));
        if (scene.Weather is { Lightning: > 0 } weather) Write(FlashOffset, new Vector4(weather.LightningColor * weather.Lightning, 0));
        var l = new Vector3(sun.SunExposure.X, sun.SunExposure.Y, sun.SunExposure.Z);
        l = l.LengthSquared() > 1e-12f ? Vector3.Normalize(l) : default;
        if (c.Shadow <= 0 || l.Y <= .01f || scene.SunLight == Vector3.Zero) return;
        // The map lies on the base of the layer around the point that shades the ground below the eye.
        // It moves with the clouds in whole texels, so shadows do not swim.
        float texel = c.FeatureSize / CloudMapDetail;
        var eye = new Vector3(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z);
        var middle = new Vector2(eye.X, eye.Z) + new Vector2(l.X, l.Z) * (MathF.Max(c.Base - MathF.Min(eye.Y, ground), 0) / l.Y);
        var corner = Snap(middle - travel) * texel + travel;
        // Shadows end before the sun does, when its light grazes the layer.
        float strength = c.Shadow * WeatherShelter.SmoothStep(.01f, .06f, l.Y);
        // Beyond the map the light is even: what passes between the clouds, whose sides also stand in its way.
        float mean = MathF.Pow(1 - c.Coverage, 1.3f);
        Write(CloudMapOffset, new Vector4(corner, 1 / texel, 0));
        new Vector4(c.Base, c.Thickness, corner.X, corner.Y).CopyTo(CloudShadow, 0);
        new Vector4(1 / texel, 0, mean, strength).CopyTo(CloudShadow, 4);

        Vector2 Snap(Vector2 v) => new(MathF.Floor(v.X / texel) - CloudMapSide / 2, MathF.Floor(v.Y / texel) - CloudMapSide / 2);
    }

    private const float CloudSlope = 4;

    // The value of the noise above which clouds stand, for the share of the sky that they should cover.
    // Fitted to the share of vertical lines through the layer that lose half of their light.
    private static float CloudLevel(float coverage)
    {
        coverage = Math.Clamp(coverage, .003f, .997f);
        return .438f - .08f * MathF.Log(coverage / (1 - coverage));
    }

    /// <summary>
    /// The map of cloud shadows for the lit and fog programs: base, thickness and corner, then texels per unit, the
    /// column that the host adds, the light beyond the map and the strength. All zero without cloud shadows.
    /// </summary>
    public float[] CloudShadow { get; } = new float[8];

    /// <summary>Set the steps for a host quality preset unless the scene chose them, and the output flag.</summary>
    public void Configure(string quality, bool linear)
    {
        if (!Active) return;
        if (Data[StepsOffset] == 0) Data[StepsOffset] = Atmosphere.StepsFor(quality);
        Data[LinearOffset] = linear ? 1 : 0;
    }

    /// <summary>
    /// Share of a step by which a frame of temporal anti-aliasing moves the first sample. Eight frames, one round
    /// of the camera's jitter, cover the step evenly, and each frame lands far from the one before.
    /// </summary>
    public static float PhaseOf(int frame) => ((frame & 1) << 2 | frame & 2 | (frame & 4) >> 2) / 8f;

    private void Write(int offset, Vector4 v) =>
        (Data[offset], Data[offset + 1], Data[offset + 2], Data[offset + 3]) = (v.X, v.Y, v.Z, v.W);
}
