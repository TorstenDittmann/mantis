using System.IO.Compression;
using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Clouds and haze over a <see cref="DaySky"/>. The default is clear.</summary>
/// <param name="Clouds">Cloud cover in [0, 1]. One hides the sun behind an even gray layer.</param>
/// <param name="Haze">Extra haze in [0, 1] on top of clear air. It whitens the sky and reddens a low sun.</param>
public readonly record struct SkyWeather(float Clouds = 0, float Haze = 0)
{
    /// <summary>Thunderstorm strength in [0, 1]. It makes the clouds of a <see cref="CloudLayer"/> taller and denser.</summary>
    public float Storm { get; init; }

    /// <summary>The sky over a <see cref="WeatherTimeline"/> at one tick: clouds hide the sun its conditions take away.</summary>
    public static SkyWeather From(WeatherConditions c) => new(
        Math.Clamp(MathF.Max(1 - c.Sun, MathF.Max(c.Storm, MathF.Max(c.Rain, c.Snow))), 0, 1),
        Math.Clamp(.3f * c.Rain + .5f * c.Snow, 0, 1)) { Storm = Math.Clamp(c.Storm, 0, 1) };
}

/// <summary>Where on Earth and when a <see cref="DaySky"/> starts, and how bright its lights are.</summary>
public sealed record DaySkySettings
{
    /// <summary>Degrees north of the equator in [-90, 90].</summary>
    public float Latitude { get; init; } = 45;
    /// <summary>Day of the year at hour zero. 80 and 266 are the equinoxes, 172 the June solstice.</summary>
    public float DayOfYear { get; init; } = 172;
    /// <summary>Radians that turn the compass about +Y. At zero, north is -Z and east is +X.</summary>
    public float North { get; init; }
    /// <summary>Days since new moon at hour zero, in a cycle of 29.53. The moon is full near 14.8.</summary>
    public float MoonAge { get; init; } = 14.8f;
    /// <summary>Sunlight above the air. The default gives a surface facing the noon sun a brightness near one.</summary>
    public float SunIntensity { get; init; } = 1.2f;
    /// <summary>Light of a full moon above the air. The real moon is 400,000 times fainter than the sun.</summary>
    public float MoonIntensity { get; init; } = .01f;
    /// <summary>Linear color of moonlight above the air.</summary>
    public Vector3 MoonColor { get; init; } = new(.72f, .84f, 1);
    /// <summary>Linear color of the land below the horizon. It lights the scene from below.</summary>
    public Vector3 Ground { get; init; } = new(.22f, .2f, .17f);
    /// <summary>Brightness of the stars. Zero hides them.</summary>
    public float Stars { get; init; } = 1;
    /// <summary>Brightness of the Milky Way. It turns with the stars and fades with them. Zero, the default, hides it.</summary>
    public float MilkyWay { get; init; }
    /// <summary>Sizes of the drawn discs relative to the real sun and moon, which are half a degree wide.</summary>
    public float SunSize { get; init; } = 1;
    /// <inheritdoc cref="SunSize"/>
    public float MoonSize { get; init; } = 1.6f;
    /// <summary>How far exposure follows the light in [0, 1]. Zero keeps one exposure all day. One makes night as bright as noon.</summary>
    public float Adaptation { get; init; } = .7f;
    /// <summary>Most stops that exposure opens at night, in [0, 12].</summary>
    public float MaxExposure { get; init; } = 6;
    /// <summary>
    /// Degrees that the sun or moon travels before the sky tables and the environment map are computed again.
    /// Directions, light and brightness are exact in between.
    /// </summary>
    public float Step { get; init; } = .25f;
    /// <summary>Face size of the environment map. Reflection probes in the scene need the same size.</summary>
    public int EnvironmentSize { get; init; } = 16;

    internal void Validate()
    {
        Check(Latitude is >= -90 and <= 90, nameof(Latitude), "a latitude in [-90, 90] degrees");
        Check(DayOfYear is >= 0 and <= 367, nameof(DayOfYear), "a day of the year in [0, 367]");
        Check(float.IsFinite(North), nameof(North), "a finite heading");
        Check(MoonAge is >= 0 and <= 30, nameof(MoonAge), "a moon age in [0, 30] days");
        Check(SunIntensity is >= 0 and <= 100, nameof(SunIntensity), "an intensity in [0, 100]");
        Check(MoonIntensity is >= 0 and <= 100, nameof(MoonIntensity), "an intensity in [0, 100]");
        Check(Unit(MoonColor), nameof(MoonColor), "a color in [0, 1]");
        Check(Unit(Ground), nameof(Ground), "a color in [0, 1]");
        Check(Stars is >= 0 and <= 100, nameof(Stars), "a brightness in [0, 100]");
        Check(MilkyWay is >= 0 and <= 100, nameof(MilkyWay), "a brightness in [0, 100]");
        Check(SunSize is > 0 and <= 50, nameof(SunSize), "a size in (0, 50]");
        Check(MoonSize is > 0 and <= 50, nameof(MoonSize), "a size in (0, 50]");
        Check(Adaptation is >= 0 and <= 1, nameof(Adaptation), "an adaptation in [0, 1]");
        Check(MaxExposure is >= 0 and <= 12, nameof(MaxExposure), "an exposure in [0, 12] stops");
        Check(Step is >= .01f and <= 5, nameof(Step), "a step in [0.01, 5] degrees");
        Check(EnvironmentSize is >= 4 and <= 64, nameof(EnvironmentSize), "a face size in [4, 64]");

        static bool Unit(Vector3 c) => c.X is >= 0 and <= 1 && c.Y is >= 0 and <= 1 && c.Z is >= 0 and <= 1;
        static void Check(bool valid, string name, string expected)
        {
            if (!valid) throw new ArgumentOutOfRangeException(name, $"Expected {expected}.");
        }
    }
}

/// <summary>
/// A physically based sky with a sun, a moon and stars for any time of day. <see cref="At"/> computes the light
/// from the hour and the weather alone, so a seek gives the same frame as an uninterrupted run. Keep one
/// instance for the life of a game: it reuses its tables while the sun moves less than
/// <see cref="DaySkySettings.Step"/>. See docs/day-night.md.
/// </summary>
public sealed class DaySky
{
    private const int Columns = SkyTables.Columns, Rows = SkyTables.Rows;
    private const float Darkest = SkyTables.Darkest, Degree = MathF.PI / 180;
    // Light of the night sky without a moon. sky.glsl repeats it.
    private static readonly Vector3 Airglow = new(.0002f, .00028f, .0005f);
    // The real disc is about 46,000 times brighter than the surfaces it lights, which no exposure here can show.
    private const float DiscBrightness = 100, MoonBrightness = 1.5f;

    private static readonly Lazy<SurfaceShader> Shader = new(Load);

    // One light's sky for a brightness of one. Level gives the brightness for one unit of light above the air.
    internal sealed record Table(int Step, float Haze, Vector3[] Air, Vector3[] Mist, Vector3 Irradiance, float Peak,
        (SkyTables.Node Node, float Share)[] Parts, float Level);
    internal readonly record struct Glow(Table Table, Vector3 Axis, Vector3 Color, float Strength, float Phase)
    {
        public Vector3 Irradiance => Table.Irradiance * Color * Strength;
    }
    internal readonly record struct Light(bool Moonlit, Vector3 Direct, Vector3 Covered, Vector3 Clear, Vector3 Sky,
        Vector3 Overcast, Vector3 Ground, float Cover);

    private AirModel? _air;
    private float _airHaze = -1;
    private readonly SkyTables _tables;
    private double _hours = -1;
    private Vector2 _heights;
    private float _haze, _thicker;
    private (bool Sun, bool Moon) _rising;
    private float _pace;
    private Table? _sun, _moon;
    private (Table Sun, Table Moon) _imageKey;
    private TextureMap? _high, _low;
    private (Table Sun, Table Moon, int Apart, float Phase, float Clouds, float Storm) _environmentKey;
    private Vector3[]? _reflection;
    private EnvironmentMap? _environment;
    private (int, (int Texel, float X, float Y)[]?) _turn;

    public DaySky(DaySkySettings? settings = null)
    {
        Settings = settings ?? new();
        Settings.Validate();
        _tables = new(Settings.Ground, Settings.EnvironmentSize);
    }

    public DaySkySettings Settings { get; }
    /// <summary>Tables that a frame had to wait for so far.</summary>
    internal int Waited => _tables.Waited;

    /// <summary>
    /// The season at a time in hours, for <see cref="Scene.Season"/>. It follows the day of the year and, south of the
    /// equator, runs half a year ahead.
    /// </summary>
    public Core.Season Season(double hours, float spread = .02f) => Core.Season.OnDay(Settings.DayOfYear + hours / 24, Settings.Latitude < 0, spread);

    /// <summary>
    /// The sky at a time in hours of local solar time: 12 is noon, when the sun is highest. Hours past 24 continue
    /// into the next days, which moves the moon and the season along.
    /// </summary>
    /// <param name="moonDays">
    /// Days that the moon runs ahead of <see cref="DaySkySettings.MoonAge"/>, for a month of another length than the real one. The
    /// season stays where it is.
    /// </param>
    public Frame At(double hours, SkyWeather weather = default, double moonDays = 0)
    {
        if (!(Math.Abs(moonDays) <= 1e7)) throw new ArgumentOutOfRangeException(nameof(moonDays), "Expected days in [-1e7, 1e7].");
        if (!(hours is >= 0 and <= 1e7)) throw new ArgumentOutOfRangeException(nameof(hours), "Expected hours in [0, 1e7].");
        if (!(weather.Clouds is >= 0 and <= 1) || !(weather.Haze is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(weather), "Expected clouds and haze in [0, 1].");
        if (!(weather.Storm is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(weather), "Expected a storm in [0, 1].");
        var (sun, moon, stars, lit) = Bodies(hours, moonDays);
        float haze = MathF.Round(weather.Haze * 32) / 32;
        if (_air == null || _airHaze != haze) (_air, _airHaze) = (new AirModel(haze, Settings.Ground), haze);

        var sunGlow = Solve(ref _sun, sun, Vector3.One, Settings.SunIntensity, 1);
        // A half moon sends far less than half the light of a full one.
        var moonGlow = Solve(ref _moon, moon, Settings.MoonColor, Settings.MoonIntensity, lit * lit, ByDay(sun));
        Ahead(hours, new(Elevation(sun), Elevation(moon)), haze, weather.Haze, ByDay(sun) > 0);
        var light = Balance(sunGlow, moonGlow, weather.Clouds, weather.Storm, out var beam);
        var axis = light.Moonlit ? moon : sun;

        float key = Brightness(light.Covered * MathF.Max(axis.Y, .1f) + light.Sky);
        // The eye does not make up for all of the gloom under a storm.
        float exposure = Math.Clamp(-MathF.Log2(MathF.Max(key, 1e-6f)) * Settings.Adaptation - .8f * weather.Storm, -2, Settings.MaxExposure);
        return new Frame(this, sunGlow, moonGlow)
        {
            Hours = hours, Weather = weather, SunDirection = sun, MoonDirection = moon, LightDirection = axis,
            Moonlit = light.Moonlit, MoonPhase = lit, ClearLight = light.Direct, SunLight = light.Covered, SkyLight = light.Sky,
            GroundLight = light.Ground, Overcast = light.Overcast, Cover = light.Cover, Exposure = exposure,
            Environment = Reflect(sunGlow, moonGlow, lit, weather, Brightness(light.Sky)),
            StarTurn = stars, StarLight = .03f * Settings.Stars * WeatherShelter.SmoothStep(4, 14, -Elevation(sun)),
            SunDisc = Vector3.Min(light.Moonlit ? _air.Through(AirModel.Eye, MathF.Max(sun.Y, Lowest)) : beam, Vector3.One)
        };
    }

    // The horizon seen from 200 meters up lies half a degree low.
    private const float Lowest = -.008f;

    private static float Elevation(Vector3 axis) => MathF.Asin(Math.Clamp(axis.Y, -1, 1)) / Degree;

    // Share the light between the direct beam, the sky, the clouds and the ground.
    private Light Balance(in Glow sun, in Glow moon, float clouds, float storm, out Vector3 beam)
    {
        // One directional light serves both bodies. The sun's light ends as its disc sets, and the moon's fades in after.
        bool moonlit = AirModel.Visible(AirModel.Eye, sun.Axis.Y) <= 0;
        var body = moonlit ? moon : sun;
        float height = MathF.Max(body.Axis.Y, 0);
        beam = _air!.Through(AirModel.Eye, MathF.Max(body.Axis.Y, Lowest));
        var direct = AirModel.Visible(AirModel.Eye, body.Axis.Y) * beam
            * (moonlit ? Settings.MoonColor * Settings.MoonIntensity : new(Settings.SunIntensity));
        if (moonlit) direct *= moon.Phase * WeatherShelter.SmoothStep(.8f, 6, -Elevation(sun.Axis));

        var clear = sun.Irradiance + moon.Irradiance + Airglow;
        var above = direct * height + clear;
        // Clouds pass about a third of the light that reaches them, almost without color. Their underside is three
        // times brighter overhead than at the horizon, which gives level ground 7/9 of the light of an even one.
        // The towers of a storm pass less than half as much.
        var overcast = Vector3.Lerp(above, new(Brightness(above)), .8f) * (.35f * 9 / 7 * (1 - .6f * storm));
        float cover = WeatherShelter.SmoothStep(0, 1, clouds);
        var covered = direct * (1 - .98f * cover);
        var sky = Vector3.Lerp(clear, overcast * (7f / 9), cover);
        return new(moonlit, direct, covered, clear, sky, overcast, Settings.Ground * (covered * height + sky), cover);
    }

    // Directions to the sun and moon, the turn of the stars and the lit share of the moon.
    private (Vector3 Sun, Vector3 Moon, Quaternion Stars, float Lit) Bodies(double hours, double moonDays)
    {
        double days = hours / 24;
        double year = (Settings.DayOfYear - 80 + days) / 365.2422 * Math.Tau;
        // The moon follows the sun's yearly path, one lap ahead per month. Its own tilt of five degrees is left out.
        double month = (Settings.MoonAge + moonDays + days) / 29.530588 * Math.Tau;
        var (sunAscension, sunDeclination) = Path(year);
        var (moonAscension, moonDeclination) = Path(year + month);
        double turn = (hours - 12) / 24 * Math.Tau + sunAscension;
        var pole = World(0, Math.PI / 2);
        var x = World(turn, 0);
        var y = World(turn - Math.PI / 2, 0);
        var rotation = new Matrix4x4(x.X, y.X, pole.X, 0, x.Y, y.Y, pole.Y, 0, x.Z, y.Z, pole.Z, 0, 0, 0, 0, 1);
        return (World(turn - sunAscension, sunDeclination), World(turn - moonAscension, moonDeclination),
            Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(rotation)), (float)((1 - Math.Cos(month)) / 2));

        static (double, double) Path(double longitude)
        {
            const double tilt = 23.4393 * Math.PI / 180;
            var (sin, cos) = Math.SinCos(longitude);
            return (Math.Atan2(Math.Cos(tilt) * sin, cos), Math.Asin(Math.Sin(tilt) * sin));
        }

        // From an hour angle west of the meridian and a declination to the world.
        Vector3 World(double angle, double declination)
        {
            var (sinLatitude, cosLatitude) = Math.SinCos(Settings.Latitude * Math.PI / 180);
            var (sinAngle, cosAngle) = Math.SinCos(angle);
            var (sin, cos) = Math.SinCos(declination);
            double east = -cos * sinAngle, north = sin * cosLatitude - cos * cosAngle * sinLatitude;
            double up = sin * sinLatitude + cos * cosAngle * cosLatitude;
            var (s, c) = Math.SinCos(Settings.North);
            // Turn (east, up, -north) about +Y.
            return Vector3.Normalize(new((float)(c * east - s * north), (float)up, (float)(-s * east - c * north)));
        }
    }

    // How much of the moon's glow to keep. Beside a high sun nobody can see it, and its tables would cost as much as the sun's.
    private float ByDay(Vector3 sun) => Settings.MoonIntensity * 50 > Settings.SunIntensity ? 1 : 1 - WeatherShelter.SmoothStep(4, 10, Elevation(sun));

    private Glow Solve(ref Table? table, Vector3 axis, Vector3 color, float intensity, float phase, float kept = 1)
    {
        float elevation = kept > 0 ? MathF.Max(Elevation(axis), Darkest) : Darkest;
        int step = (int)MathF.Round(elevation / Settings.Step);
        if (table is not { } current || current.Step != step || current.Haze != _airHaze) table = Fill(step);
        if (elevation <= Darkest) return new(table, axis, color, 0, phase);
        // Between steps, the colors wait and the brightness follows the light.
        return new(table, axis, color, kept * intensity * phase * _tables.LevelAt(elevation, _airHaze), phase);
    }

    private Table Fill(int step)
    {
        // A light that has gone needs a table too, but nothing of it shows, so any haze will do.
        bool dark = step * Settings.Step <= Darkest;
        var parts = _tables.Around(MathF.Max(step * Settings.Step, Darkest), dark ? 0 : _airHaze);
        var air = new Vector3[Columns * Rows];
        var mist = new Vector3[Columns * Rows];
        Vector3 irradiance = default, most = new(1e-12f);
        foreach (var (node, share) in parts)
        {
            irradiance += share * node.Irradiance;
            for (int i = 0; i < air.Length; i++)
            {
                air[i] += share * node.Air[i];
                mist[i] += share * node.Mist[i];
            }
        }
        for (int i = 0; i < air.Length; i++) most = Vector3.Max(most, Vector3.Max(air[i], mist[i]));
        return new(step, _airHaze, air, mist, irradiance, MathF.Max(most.X, MathF.Max(most.Y, most.Z)), parts, SkyTables.Level(parts));
    }

    // While time runs, build what the next elevations and amounts of haze need in small pieces. It never changes a result, only when
    // the work happens.
    private void Ahead(double hours, Vector2 heights, float haze, float exact, bool moon)
    {
        if (_hours >= 0)
        {
            var moved = Vector2.Abs(heights - _heights);
            float thicker = exact - _haze;
            // A table takes about a hundred pieces. A clock that runs fast needs more of them per frame, and so does haze
            // that comes fast. A clock that stands still, or that moves in jumps, goes on with what the last move needs.
            if (hours != _hours)
            {
                _rising = (heights.X > _heights.X, heights.Y > _heights.Y);
                _pace = 250 * MathF.Max(moved.X, moon ? moved.Y : 0);
            }
            if (hours != _hours || thicker != 0) _thicker = thicker;
            _tables.Prepare(heights.X, _rising.Sun, haze, _thicker);
            if (moon) _tables.Prepare(heights.Y, _rising.Moon, haze, _thicker);
            _tables.Work(2 + (int)MathF.Min(MathF.Max(_pace, 4000 * MathF.Abs(_thicker)), 22));
        }
        (_hours, _heights, _haze) = (hours, heights, exact);
    }

    private static Vector3 Scatter(in Glow glow, Vector3 d) => glow.Strength == 0 ? default
        : glow.Color * glow.Strength * SkyTables.Scatter(glow.Table.Air, glow.Table.Mist, glow.Axis, d);

    // Everything but the discs and stars, as in sky.glsl.
    private static Vector3 Radiance(in Glow sun, in Glow moon, Vector3 overcast, float cover, Vector3 ground, Vector3 d)
    {
        var seen = SkyTables.Seen(d);
        var c = Scatter(sun, seen) + Scatter(moon, seen) + Airglow * SkyTables.Airglow(seen.Y);
        c = Vector3.Lerp(c, overcast * SkyTables.Overcast(seen.Y), cover);
        return Vector3.Lerp(c, ground, SkyTables.Land(d.Y));
    }

    // The map holds the sky of the stored tables with the sun's azimuth at +X and a brightness of one. Everything in
    // it follows from the key, so the way a game reached a time does not show. Turn and scale it to the exact light.
    // Light adds up, so blend maps that were filtered before instead of filtering each new sky.
    private EnvironmentLighting Reflect(in Glow sun, in Glow moon, float lit, SkyWeather weather, float level)
    {
        float azimuth = MathF.Atan2(sun.Axis.Z, sun.Axis.X), grid = Degree * MathF.Max(2 * Settings.Step, .5f);
        int turns = (int)MathF.Round(MathF.Tau / grid);
        int apart = (int)MathF.Round((MathF.Atan2(moon.Axis.Z, moon.Axis.X) - azimuth) / grid);
        apart = (apart % turns + turns) % turns;
        var key = (sun.Table, moon.Table, apart, MathF.Round(lit * 128), MathF.Round(weather.Clouds * 64), MathF.Round(weather.Storm * 64));
        if (!key.Equals(_environmentKey))
        {
            float phase = key.Item4 / 128;
            phase *= phase;
            var here = Stored(sun.Table, 0, Vector3.One, Settings.SunIntensity, 1);
            var there = Stored(moon.Table, apart * grid, Settings.MoonColor, Settings.MoonIntensity, phase);
            var light = Balance(here, there, key.Item5 / 64, key.Item6 / 64, out _);
            float unit = 1 / Brightness(light.Sky);
            // Only filtered half-float pixels escape to the frame.
            var map = _reflection ??= new Vector3[_tables.Shapes.Length];
            Array.Clear(map);
            float open = 1 - light.Cover;
            // Leave out a light that adds less than one part in 500, such as the moon by day.
            float all = Brightness(light.Clear) / 500;
            if (Brightness(here.Irradiance) > all)
                foreach (var (node, share) in sun.Table.Parts)
                {
                    float scale = unit * open * here.Strength * share;
                    for (int i = 0; i < map.Length; i++) map[i] += scale * node.Reflection[i];
                }
            if (Brightness(there.Irradiance) > all)
            {
                if (_turn.Item1 != apart || _turn.Item2 == null) _turn = (apart, _tables.Filter.Turn(apart * grid));
                int across = Settings.EnvironmentSize + 2;
                foreach (var (node, share) in moon.Table.Parts)
                {
                    var scale = unit * open * there.Strength * share * there.Color;
                    for (int at = 0; at < map.Length; at += _tables.Filter.Texels)
                    {
                        var row = node.Reflection.AsSpan(at, _tables.Filter.Texels);
                        for (int i = 0; i < row.Length; i++)
                        {
                            var (texel, x, y) = _turn.Item2![i];
                            map[at + i] += scale * Vector3.Lerp(Vector3.Lerp(row[texel], row[texel + 1], x),
                                Vector3.Lerp(row[texel + across], row[texel + across + 1], x), y);
                        }
                    }
                }
            }
            Vector3 glow = unit * open * Airglow, gray = unit * light.Cover * light.Overcast, land = unit * light.Ground;
            for (int i = 0; i < map.Length; i++)
            {
                var shape = _tables.Shapes[i];
                map[i] += glow * shape.X + gray * shape.Y + land * shape.Z;
            }
            _environment = _tables.Filter.Map(map);
            _environmentKey = key;
        }
        return new EnvironmentLighting(_environment!, -azimuth, level);

        Glow Stored(Table table, float turn, Vector3 color, float intensity, float phase)
        {
            float elevation = table.Step * Settings.Step;
            var (s, c) = MathF.SinCos(elevation * Degree);
            return new(table, new(c * MathF.Cos(turn), s, c * MathF.Sin(turn)), color,
                elevation <= Darkest ? 0 : intensity * phase * table.Level, phase);
        }
    }

    private static float Brightness(Vector3 c) => SkyTables.Brightness(c);

    // Both tables as 16-bit values split over two images.
    private (TextureMap High, TextureMap Low) Images(Table sun, Table moon)
    {
        if (_high != null && ReferenceEquals(_imageKey.Sun, sun) && ReferenceEquals(_imageKey.Moon, moon)) return (_high, _low!);
        var high = new byte[Columns * Rows * 4 * 4];
        var low = new byte[high.Length];
        int at = 0;
        foreach (var (values, scale) in new[]
        {
            (sun.Air, new Vector3(1 / sun.Peak)), (sun.Mist, new(1 / sun.Peak)),
            (moon.Air, Settings.MoonColor / moon.Peak), (moon.Mist, Settings.MoonColor / moon.Peak)
        })
            foreach (var value in values)
            {
                for (int c = 0; c < 3; c++, at++)
                {
                    int v = (int)MathF.Round(Math.Clamp(value[c] * scale[c], 0, 1) * 65535);
                    (high[at], low[at]) = ((byte)(v >> 8), (byte)v);
                }
                (high[at], low[at++]) = (255, 255);
            }
        _imageKey = (sun, moon);
        return (_high = Map(high), _low = Map(low));

        static TextureMap Map(byte[] pixels) => new(new Atlas(Columns, Rows * 4, pixels), 0, 33071, 33071, 9728, 9728);
    }

    private static SurfaceShader Load()
    {
        using var stream = typeof(DaySky).Assembly.GetManifestResourceStream("Mantis.Rendering.sky.surface.gz")
            ?? throw new InvalidOperationException("Mantis.Rendering is missing its sky program.");
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        return SurfaceShader.Load(gzip);
    }

    /// <summary>The sky and its light at one time. Colors are linear, before exposure.</summary>
    public sealed class Frame
    {
        private readonly DaySky _sky;
        private readonly Glow _sun, _moon;

        internal Frame(DaySky sky, in Glow sun, in Glow moon) => (_sky, _sun, _moon) = (sky, sun, moon);

        public double Hours { get; internal init; }
        public SkyWeather Weather { get; internal init; }
        /// <summary>Unit direction to the sun, also when it is below the horizon.</summary>
        public Vector3 SunDirection { get; internal init; }
        /// <summary>Unit direction to the moon, also when it is below the horizon.</summary>
        public Vector3 MoonDirection { get; internal init; }
        /// <summary>
        /// The body that casts shadows: the sun until it has set, then the moon. Fit shadow maps to it. While neither
        /// is up, <see cref="SunLight"/> is zero and the direction has no effect.
        /// </summary>
        public Vector3 LightDirection { get; internal init; }
        /// <summary>True from sunset to sunrise, when direct light comes from the moon.</summary>
        public bool Moonlit { get; internal init; }
        /// <summary>Lit share of the moon's disc in [0, 1].</summary>
        public float MoonPhase { get; internal init; }
        /// <summary>Direct light of the sun or moon through the air and clouds, for <see cref="Scene.SunLight"/>.</summary>
        public Vector3 SunLight { get; internal init; }
        /// <summary>Direct light without clouds. Scenes with a <see cref="CloudLayer"/> use it, since the layer casts shadows.</summary>
        public Vector3 ClearLight { get; internal init; }
        /// <summary>Light of the whole sky on open, level ground, as the radiance of a white surface.</summary>
        public Vector3 SkyLight { get; internal init; }
        /// <summary>Radiance of the land below the horizon.</summary>
        public Vector3 GroundLight { get; internal init; }
        /// <summary>Exposure in stops that suits the light, for <see cref="Scene.HdrExposure"/>.</summary>
        public float Exposure { get; internal init; }
        /// <summary>Reflections and indirect light of this sky. The sun and moon discs are not part of it.</summary>
        public EnvironmentLighting Environment { get; internal init; }
        /// <summary>Average light from all directions, for <see cref="Atmosphere.Ambient"/>.</summary>
        public Vector3 Ambient => (SkyLight + GroundLight) / 2;

        internal Vector3 Overcast { get; init; }
        internal float Cover { get; init; }
        /// <summary>
        /// Turns a direction in the world to its fixed place among the stars: Z points to the celestial pole, X to right ascension 0
        /// and Y to 90 degrees. Its inverse places stars of your own, which then rise and set with those of the sky.
        /// </summary>
        public Quaternion StarTurn { get; internal init; }
        internal float StarLight { get; init; }
        /// <summary>Share of the stars that shows, for example less while a picture is exposed long for the last light.</summary>
        public float Stars { get; set; } = 1;
        internal Vector3 SunDisc { get; init; }
        /// <summary>Strength of a ring around the moon in [0, 1], which thin ice clouds draw 22 degrees away from it.</summary>
        public float Halo { get; set; }

        /// <summary>
        /// How much stronger than its own light <see cref="Dome"/> and <see cref="Apply"/> make the sky and all that it lights, 1 by
        /// default. <see cref="Apply"/> lowers the exposure by the same, so the land looks as before and lamps count for less.
        /// Long exposures burn out every flame and every hand in lamplight at dusk. A gain of 2^(stops - 5) keeps them at 5 stops.
        /// </summary>
        public float Gain
        {
            get => _gain;
            set => _gain = value is > 0 and <= 4096 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Expected a gain in (0, 4096].");
        }
        private float _gain = 1;

        /// <summary>The radiance that the sky shows in a direction, without the discs of the sun and moon and the stars.</summary>
        public Vector3 Radiance(Vector3 direction) =>
            DaySky.Radiance(_sun, _moon, Overcast, Cover, GroundLight, Vector3.Normalize(direction));

        /// <summary>
        /// Scale and tint for <see cref="Scene.BakedLightTint"/> when <paramref name="baked"/> is the sky that the light
        /// was baked with. It follows the brightness and color of the sky and of the sunlight that surfaces reflect. The
        /// places where the baked bounce starts stay as they were.
        /// </summary>
        /// <param name="baked">The frame that lit the bake.</param>
        /// <param name="bounce">
        /// Reflected sunlight in the baked light, as a share of the sunlight on level ground. Use zero for open land,
        /// which only the sky fills, and more for rooms and narrow streets with bright walls.
        /// </param>
        public Vector3 BakedTint(Frame baked, float bounce = .1f)
        {
            ArgumentNullException.ThrowIfNull(baked);
            if (!(bounce is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(bounce), "Expected a share in [0, 1].");
            return Fill(this) / Vector3.Max(Fill(baked), new(1e-6f));

            Vector3 Fill(Frame f) => f.SunLight * (bounce * MathF.Max(f.LightDirection.Y, 0)) + f.SkyLight;
        }

        /// <summary>The sky as a batch that follows the camera. <see cref="Apply"/> adds it.</summary>
        /// <param name="cover">Share of the gray overcast layer in [0, 1]. Null takes it from the weather.</param>
        public Batch Dome(float? cover = null)
        {
            var s = _sky.Settings;
            var (high, low) = _sky.Images(_sun.Table, _moon.Table);
            // The alpha of a sky means nothing, so it carries the ring around the moon.
            var factors = new PbrMaterial(new(SunDisc, Math.Clamp(.06f * s.MoonIntensity * MoonPhase * MoonPhase * Halo * Gain, 0, 1)), 0, 1);
            // The dome lies on the cleared far plane, so it has no depth to write. Without it the world can share one pass
            // for depth and motion.
            var material = Shader.Value.CreateMaterial(factors, new() { Blend = MaterialBlend.Opaque, Fog = false, DepthWrite = false })
                .With("sunAxis", new Vector4(SunDirection, _sun.Strength * _sun.Table.Peak * Gain))
                .With("moonAxis", new Vector4(MoonDirection, _moon.Strength * _moon.Table.Peak * Gain))
                .With("overcast", new Vector4(Overcast * Gain, cover ?? Cover))
                .With("discs", new Vector4(AirModel.DiscRadius * s.MoonSize, StarLight * Stars * Gain, AirModel.DiscRadius * s.SunSize,
                    s.SunIntensity * DiscBrightness * Gain))
                .With("skyHigh", high).With("skyLow", low);
            var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky, Shading = material };
            // Three numbers tell a turn if the fourth is not negative. Its place carries the Milky Way.
            var q = StarTurn.W < 0 ? -StarTurn : StarTurn;
            return new Batch(mesh, [new Instance(Matrix4x4.CreateScale(100), new(GroundLight * Gain, s.MoonIntensity * MoonBrightness * Gain))])
            {
                Passes = RenderPass.Color, Data = [new(q.X, q.Y, q.Z, s.MilkyWay)], Id = "sky"
            };
        }

        /// <summary>
        /// Light a scene with this sky. Sets the light direction in <see cref="Scene.Lighting"/>, the sunlight, the
        /// environment and the exposure, adds the sky, and gives an atmosphere its ambient light and its cloud cover.
        /// Set the camera, <see cref="Scene.Lighting"/> and <see cref="Scene.Atmosphere"/> first. Without
        /// <see cref="Scene.SunShadows"/>, fit Lighting.LightViewProjection to <see cref="LightDirection"/>.
        /// </summary>
        /// <param name="scene">A lit scene of physical materials.</param>
        /// <param name="stops">Added to <see cref="Exposure"/>.</param>
        public void Apply(Scene scene, float stops = 0)
        {
            ArgumentNullException.ThrowIfNull(scene);
            if (scene.Lighting is not { } lighting) throw new ArgumentException("A sky requires Scene.Lighting.", nameof(scene));
            scene.Lighting = lighting with { SunExposure = new(LightDirection, lighting.SunExposure.W) };
            scene.SunLight = SunLight * Gain;
            scene.Environment = Gain == 1 ? Environment : Environment with { Intensity = Environment.Intensity * Gain };
            scene.HdrExposure = Math.Clamp(Exposure + stops - MathF.Log2(Gain), -12, 12);
            float? cover = null;
            if (scene.Atmosphere is { } air)
            {
                var clouds = air.Clouds;
                if (clouds != null)
                {
                    // The layer draws and shades broken clouds itself. The even gray closes in behind it as they merge.
                    clouds = clouds.Under(Weather);
                    cover = WeatherShelter.SmoothStep(.6f, 1, Weather.Clouds);
                    scene.SunLight = ClearLight * Gain;
                }
                scene.Atmosphere = air with { Ambient = Ambient * Gain, Clouds = clouds };
            }
            scene.Batches.Add(Dome(cover));
        }
    }
}
