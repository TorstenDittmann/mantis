using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Rain, snow, wet surfaces, puddles, snow cover and lightning for a lit scene. Assign to
/// <see cref="Scene.Weather"/>, usually from <see cref="WeatherTimeline.Render"/> for the current tick.
/// Surface terms change physical materials (PBR, surface maps and surface shaders). Falling rain and
/// snow draw in the atmosphere stage and need <see cref="Scene.Atmosphere"/>. See docs/weather.md.
/// </summary>
public sealed record Weather
{
    public const int MaxShelters = 8;

    /// <summary>Falling rain in [0, 1]. Drives haze, and streaks and ripples unless they are set themselves.</summary>
    public float Rain { get; init; }
    /// <summary>Falling snow in [0, 1]. Drives haze, and flakes unless they are set themselves.</summary>
    public float Snow { get; init; }
    /// <summary>Drawn rain streaks in [0, 1]. Null follows <see cref="Rain"/>. Zero lets a game draw its own drops.</summary>
    public float? Streaks { get; init; }
    /// <summary>Drawn snowflakes in [0, 1]. Null follows <see cref="Snow"/>. Zero lets a game draw its own flakes.</summary>
    public float? Flakes { get; init; }
    /// <summary>How heavy the streaks are in [0, 1]: more, longer and wider ones. Zero by default.</summary>
    public float StreakWeight { get; init; }
    /// <summary>How much streaks change with their distance in [0, 1]: few short clear ones before the eye, many faint ones far away, in curtains. Zero by default.</summary>
    public float StreakDepth { get; init; }
    /// <summary>How much flakes differ in [0, 1]: many small and few large ones, soft before the eyes, in eddies and further out. Zero by default.</summary>
    public float FlakeVariety { get; init; }
    /// <summary>How much rain and snow look painted in [0, 1]: broad strokes and dabs in groups, with open air between them. Zero by default.</summary>
    public float Strokes { get; init; }
    /// <summary>Raindrop rings in puddles in [0, 1]. Null follows <see cref="Rain"/>.</summary>
    public float? Ripples { get; init; }
    /// <summary>Linear color multiplied into the light of streaks and flakes. Above one brightens them.</summary>
    public Vector3 DropColor { get; init; } = Vector3.One;
    /// <summary>Surface water in open air in [0, 1]: darker porous bases and smoother, glossier surfaces.</summary>
    public float Wetness { get; init; }
    /// <summary>Standing water in open air in [0, 1]. Puddles cover flat ground and grow with the level.</summary>
    public float Puddles { get; init; }
    /// <summary>Snow lying on upward faces in open air in [0, 1].</summary>
    public float SnowCover { get; init; }
    /// <summary>Surface water under a shelter in [0, 1]. Wind blows some rain under cover.</summary>
    public float ShelteredWetness { get; init; }
    /// <summary>Snow lying on upward faces under a shelter in [0, 1].</summary>
    public float ShelteredSnow { get; init; }
    /// <summary>Horizontal wind in world units per second on X and Z. Precipitation slants with it.</summary>
    public Vector2 Wind { get; init; }
    /// <summary>
    /// The wind that tilts <see cref="Map"/>. Null follows <see cref="Wind"/>. Leave gusts out of it, because each new
    /// slant redraws the whole map. <see cref="WeatherTimeline.Render"/> sets the mean wind.
    /// </summary>
    public Vector2? SteadyWind { get; init; }
    /// <summary>Linear lightning flash added to every physical surface and to falling rain. Zero for none.</summary>
    public float Lightning { get; init; }
    /// <summary>Linear color of the lightning flash.</summary>
    public Vector3 LightningColor { get; init; } = new(.75f, .82f, 1);
    /// <summary>Width in world units of the puddle pattern's largest cells.</summary>
    public float PuddleSize { get; init; } = 2.5f;
    /// <summary>
    /// Boxes that keep precipitation off the space below them, such as roofs and arches. A point is
    /// sheltered when the slanted path rain takes to reach it passes through a box's footprint above it.
    /// </summary>
    public WeatherShelter[] Shelters { get; init; } = [];

    /// <summary>
    /// Shelter from the scene's own geometry, on top of <see cref="Shelters"/>. <see cref="RainMap.Update(Scene, bool)"/>
    /// sets it.
    /// </summary>
    public RainMap? Map { get; init; }

    /// <summary>Tracks of feet and wheels in the lying snow. <see cref="SnowTracks.Update(Scene, int)"/> sets them.</summary>
    public SnowTracks? Tracks { get; init; }

    // Which slants the picture needs. Wet ground stays dry under a roof after the rain has stopped.
    internal bool UsesRain => RainShown > 0;
    internal bool UsesSnow => SnowShown > 0;
    // The strongest thing in the picture that asks for shelter from rain or from snow.
    internal float RainShown => Strongest([Rain, Streaks ?? 0, Ripples ?? 0, Wetness, Puddles, ShelteredWetness, Lightning]);
    internal float SnowShown => Strongest([Snow, Flakes ?? 0, SnowCover, ShelteredSnow]);

    private static float Strongest(ReadOnlySpan<float> values)
    {
        float most = 0;
        foreach (float value in values) most = MathF.Max(most, value);
        return most;
    }

    /// <summary>Speed of falling rain and snow, in world units per second, which sets their slant in wind.</summary>
    public float FallSpeed => Rain + Snow <= 0 ? RainSpeed : (RainSpeed * Rain + SnowSpeed * Snow) / (Rain + Snow);
    public const float RainSpeed = 9, SnowSpeed = 1.4f;

    /// <summary>
    /// How sheltered a point is, from 0 in open air to 1 under cover, with the soft edge the shaders use.
    /// Gameplay can use it to decide whether a character stays dry.
    /// </summary>
    public float Cover(Vector3 point) => Cover(point, Vector3.UnitY);

    /// <summary>
    /// How sheltered a point on a surface with this normal is. The outside of a wall is as open as the ground in
    /// front of it. Where both rain and snow fall, <see cref="Map"/> weighs its two answers by how much of each falls.
    /// </summary>
    public float Cover(Vector3 point, Vector3 normal)
    {
        float cover = 0, fall = FallSpeed;
        foreach (var shelter in Shelters) cover = MathF.Max(cover, shelter.Cover(point, Wind / fall));
        if (Map is not { } map || !UsesRain && !UsesSnow) return cover;
        float rain = Rain, snow = Snow;
        if (rain + snow <= 0) (rain, snow) = UsesRain ? (1, 0) : (0, 1);
        float mapped = 0;
        if (rain > 0) mapped += rain * map.Cover(Precipitation.Rain, point, normal);
        if (snow > 0) mapped += snow * map.Cover(Precipitation.Snow, point, normal);
        return MathF.Max(cover, mapped / (rain + snow));
    }

    internal void Validate()
    {
        static bool Unit(float v) => v is >= 0 and <= 1;
        if (!Unit(Rain) || !Unit(Snow) || !Unit(Wetness) || !Unit(Puddles) || !Unit(SnowCover) ||
            !Unit(ShelteredWetness) || !Unit(ShelteredSnow))
            throw new ArgumentOutOfRangeException(nameof(Rain), "Expected rain, snow, wetness, puddles and snow cover in [0, 1].");
        if (!Unit(Streaks ?? 0) || !Unit(Flakes ?? 0) || !Unit(Ripples ?? 0) || !Unit(StreakWeight) || !Unit(StreakDepth) || !Unit(FlakeVariety) || !Unit(Strokes))
            throw new ArgumentOutOfRangeException(nameof(Streaks), "Expected streaks, flakes, ripples, streak weight, streak depth and flake variety in [0, 1].");
        var d = DropColor;
        if (!(d.X is >= 0 and <= 1000) || !(d.Y is >= 0 and <= 1000) || !(d.Z is >= 0 and <= 1000))
            throw new ArgumentOutOfRangeException(nameof(DropColor), "Expected a drop color in [0, 1000].");
        if (!float.IsFinite(Wind.X) || !float.IsFinite(Wind.Y) || Wind.Length() > 100)
            throw new ArgumentOutOfRangeException(nameof(Wind), "Expected a finite wind up to 100 units per second.");
        if (SteadyWind is { } steady && (!float.IsFinite(steady.X) || !float.IsFinite(steady.Y) || steady.Length() > 100))
            throw new ArgumentOutOfRangeException(nameof(SteadyWind), "Expected a finite wind up to 100 units per second.");
        if (!(Lightning is >= 0 and <= 1000))
            throw new ArgumentOutOfRangeException(nameof(Lightning), "Expected a lightning flash in [0, 1000].");
        var c = LightningColor;
        if (!float.IsFinite(c.X) || !float.IsFinite(c.Y) || !float.IsFinite(c.Z) || c.X < 0 || c.Y < 0 || c.Z < 0)
            throw new ArgumentOutOfRangeException(nameof(LightningColor), "Expected a finite nonnegative color.");
        if (!(PuddleSize is > 0 and <= 10000))
            throw new ArgumentOutOfRangeException(nameof(PuddleSize), "Expected a positive puddle size.");
        ArgumentNullException.ThrowIfNull(Shelters);
        if (Shelters.Length > MaxShelters)
            throw new ArgumentException($"Weather accepts at most {MaxShelters} shelters.", nameof(Shelters));
        foreach (var s in Shelters)
            if (!float.IsFinite(s.Min.X + s.Min.Y + s.Min.Z + s.Max.X + s.Max.Y + s.Max.Z) ||
                s.Max.X <= s.Min.X || s.Max.Y < s.Min.Y || s.Max.Z <= s.Min.Z)
                throw new ArgumentException("Expected finite shelters with positive width and depth.", nameof(Shelters));
    }
}

/// <summary>An axis-aligned box that keeps rain and snow off what lies below it.</summary>
public readonly record struct WeatherShelter(Vector3 Min, Vector3 Max)
{
    /// <summary>Soft edge in world units at the footprint, widening with the height above the point.</summary>
    public const float Edge = .08f, Spread = .03f;

    /// <summary>Cover in [0, 1]. Slant is the horizontal travel of a drop per unit it falls.</summary>
    public float Cover(Vector3 point, Vector2 slant)
    {
        float h = Min.Y - point.Y;
        if (h < 0) return 0;
        // Follow the drop back up to the underside of the box.
        float x = point.X - slant.X * h, z = point.Z - slant.Y * h;
        float inside = MathF.Min(MathF.Min(x - Min.X, Max.X - x), MathF.Min(z - Min.Z, Max.Z - z));
        float edge = Edge + Spread * h;
        return SmoothStep(-edge, edge, inside);
    }

    internal static float SmoothStep(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }
}

/// <summary>
/// Shared native and browser uniform data for weather, std140 like the lit and fog shaders: surface
/// terms in open air and rain, sheltered terms with the flash and shelter count, wind with snow and
/// the puddle size, the flash color with the fall speed, two vectors per shelter, then the drop color
/// with the ripples and the drawn streaks and flakes.
/// </summary>
public sealed class WeatherBuffer
{
    public const int Vectors = 4 + 2 * Weather.MaxShelters + 2;
    public const int Floats = 4 * Vectors;
    public float[] Data { get; } = new float[Floats];
    /// <summary>
    /// The first texel and slant of the rain and then of the snow heights of <see cref="Weather.Map"/>, followed by their
    /// spacing, texels per side and which of the two are drawn. Surface shaders of an older SDK do not read it.
    /// </summary>
    public float[] Heights { get; } = new float[HeightFloats];
    internal const int HeightFloats = 12;
    /// <summary>True when the last update found Scene.Weather on a lit scene.</summary>
    public bool Active { get; private set; }
    /// <summary>The heights that the last update described, if any are drawn.</summary>
    public RainMap? Map { get; private set; }
    /// <summary>
    /// The first texel of <see cref="Weather.Tracks"/>, their spacing and texels per side, then the snow renewed so far,
    /// the first column, which the host fills in, the thickness of a full cover and whether there are tracks.
    /// </summary>
    internal float[] Snow { get; } = new float[SnowFloats];
    internal const int SnowFloats = 8;
    /// <summary>The tracks that the last update described, if there is snow to show them.</summary>
    internal SnowTracks? Tracks { get; private set; }

    public void Update(Scene scene)
    {
        Array.Clear(Data);
        Array.Clear(Heights);
        Active = false;
        Array.Clear(Snow);
        Map = null;
        Tracks = null;
        if (scene.Weather is not { } w || scene.Lighting is null) return;
        Active = true;
        Write(0, new(w.Wetness, w.Puddles, w.SnowCover, w.Rain));
        Write(4, new(w.ShelteredWetness, w.ShelteredSnow, w.Lightning, w.Shelters.Length));
        Write(8, new(w.Wind.X, w.Wind.Y, w.Snow, w.PuddleSize));
        Write(12, new(w.LightningColor, w.FallSpeed));
        for (int i = 0; i < w.Shelters.Length; i++)
        {
            Write(16 + 8 * i, new(w.Shelters[i].Min, 0));
            Write(20 + 8 * i, new(w.Shelters[i].Max, 0));
        }
        Write(Floats - 8, new(w.DropColor, w.Ripples ?? w.Rain));
        // The depth of the streaks shares a number with their weight: whole sixteenths before the point, the weight behind it.
        Write(Floats - 4, new(w.Streaks ?? w.Rain, w.Flakes ?? w.Snow, w.StreakWeight * .999f + MathF.Round(w.StreakDepth * 16), w.FlakeVariety + 2 * MathF.Round(w.Strokes * 16)));
        // A surface function may draw them in snow of its own, so they do not need a cover.
        if (w.Tracks is { Version: > 0 } tracks)
        {
            Tracks = tracks;
            new Vector4(tracks.Corner.X, tracks.Corner.Z, tracks.Spacing, tracks.Texels).CopyTo(Snow, 0);
            new Vector4(tracks.Renewed, 0, tracks.Thickness, 1).CopyTo(Snow, 4);
        }
        if (w.Map is not { } map || !map.Layers[0].Valid && !map.Layers[1].Valid) return;
        Map = map;
        for (int i = 0; i < 2; i++)
            if (map.Layers[i] is { Valid: true } layer)
                new Vector4(layer.X, layer.Z, layer.Slant.X, layer.Slant.Y).CopyTo(Heights, 4 * i);
        new Vector4(map.Spacing, map.Texels, map.Layers[0].Valid ? 1 : 0, map.Layers[1].Valid ? 1 : 0).CopyTo(Heights, 8);
    }

    private void Write(int offset, Vector4 v) =>
        (Data[offset], Data[offset + 1], Data[offset + 2], Data[offset + 3]) = (v.X, v.Y, v.Z, v.W);
}
