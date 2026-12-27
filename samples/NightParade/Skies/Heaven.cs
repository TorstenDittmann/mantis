using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Skies;

/// <summary>What the sky has to know about a picture.</summary>
/// <param name="Hour">0 to 24. The sun is highest at 12.</param>
/// <param name="Season">Autumn 0, winter 1, spring 2, summer 3: how high the sun goes. It changes at night, see <see cref="Year.Sun"/>.</param>
internal readonly record struct Sight(Vector3 Eye, Vector3 Ahead, float Seconds, float Hour, float Season = 0)
{
    public Spell Spell { get; init; } = Spell.Clear;
    /// <summary>Where the fog of the parade lies: on the road ahead, not on the eye, or a road that goes down would lead into a wall.</summary>
    public float? Low { get; init; }
    /// <summary>Who parts the mist.</summary>
    public MistWake[] Wakes { get; init; } = [];
    /// <summary>One picture for review, which has no frames before it.</summary>
    public bool Still { get; init; }
    /// <summary>For a night in which somebody moves the moon: another compass for the sky, in radians.</summary>
    public float? Compass { get; init; }
    /// <summary>How many stops brighter the picture is than its hour.</summary>
    public float Bright { get; init; }
    /// <summary>How many days the moon is ahead of that of the first evening, see <see cref="Skies.Moon"/>, and how much of a ring thin ice draws around it.</summary>
    public float Moons { get; init; } public float Lit { get; init; } = 1; public float Halo { get; init; }
    /// <summary>How much of a rainbow there is.</summary>
    public float Bow { get; init; }
    /// <summary>How much of the sign stands over the teacher's hut.</summary>
    public float Sign { get; init; }
    /// <summary>The size of the moon under another compass, and how much of the haze and the clouds is swept away.</summary>
    public float Moon { get; init; } = 3.2f; public float Swept { get; init; }
    /// <summary>How far the wind has blown the haze out of the valley for somebody who stands high above it.</summary>
    public float Wide { get; init; }
    public float Free { get; init; }
    /// <summary>How close the trees stand around the eye, from 0 to 1.</summary>
    public float Under { get; init; }
}

/// <summary>The weather of a moment. Each number runs from 0 to 1.</summary>
internal readonly record struct Spell(float Clouds, float Mist, float Rain, float Snow, float Storm, Vector2 Wind)
{
    /// <summary>How wet the ground is, how much snow lies on it, and the light of a flash.</summary>
    public float Wet { get; init; } public float White { get; init; } public float Flash { get; init; }
    /// <summary>A storm of snow: one sees a few steps far, the wind carries it under the trees too, and no moon throws a shadow.</summary>
    public float Thick { get; init; }
    /// <summary>The mist of the parade: it lies knee-high on the road, and what is two rows away is only dark before a light.</summary>
    public float Row { get; init; }
    /// <summary>What the moonlight of this land has more or less of red, green and blue, as shares.</summary>
    public Vector3 Silver { get; init; }
    public static readonly Spell Clear = new(.25f, .6f, 0, 0, 0, new(.7f, .3f));
    public static Spell Mix(Spell a, Spell b, float t) => new(float.Lerp(a.Clouds, b.Clouds, t), float.Lerp(a.Mist, b.Mist, t), float.Lerp(a.Rain, b.Rain, t), float.Lerp(a.Snow, b.Snow, t), float.Lerp(a.Storm, b.Storm, t), Vector2.Lerp(a.Wind, b.Wind, t)) { Wet = float.Lerp(a.Wet, b.Wet, t), White = float.Lerp(a.White, b.White, t), Flash = float.Lerp(a.Flash, b.Flash, t), Row = float.Lerp(a.Row, b.Row, t), Thick = float.Lerp(a.Thick, b.Thick, t), Silver = Vector3.Lerp(a.Silver, b.Silver, t) };
}

/// <summary>Sun, moon, sky, mist and the finish of the picture, for every hour. One for the whole game.</summary>
internal sealed class Heaven
{
    // The compass of the sky is turned, so that the moon of the first hunt stands ahead of whoever follows the trail north, the sun
    // rises behind the ridge above the den, and the moon goes down over the dark mountain.
    private const float Turn = 1.3f;
    private const float Glade = 2.7f;
    // The moon of the first night is a little past full. It stands in the east when it gets dark and in the west at dawn. Moon.cs tells where it is later.
    private static readonly float[] Days = [300, 20, 100, 195];
    private readonly DaySky?[] _skies = new DaySky?[16]; private readonly Dictionary<(float, float), Task<DaySky>> _own = [];

    public GroundMist Mist { get; }

    public Heaven(GroundMist mist) => Mist = mist;

    /// <summary>
    /// Where mist lies on this land: deep in the hollows, which fill to the height of the land around them, and thin to the ankles on
    /// everything else that is level. Steep ground sheds it.
    /// </summary>
    public static GroundMist Lay(Func<float, float, float> height, Vector2 corner, float spacing, int side, float sea = -1e6f)
    {
        // The bottom of a bay is no hollow: its mist lies on the water, and thin, or one would not see what the water shows.
        var pools = GroundMist.Over((x, z) => MathF.Max(height(x, z), sea), corner, spacing, side, 46, .9f);
        return new(corner, spacing, side, p =>
        {
            float land = MathF.Max(height(p.X, p.Y), sea), pool = pools.At(p.X, p.Y).Surface; if (pool == 0) pool = land;
            float x = height(p.X + 3, p.Y) - height(p.X - 3, p.Y), z = height(p.X, p.Y + 3) - height(p.X, p.Y - 3), steep = MathF.Sqrt(x * x + z * z) / 6;
            // Its top stays below the eyes of whoever stands in it, but for a few deep hollows like the den. At dawn it rises over them.
            float deep = pool - land;
            return (land + Math.Clamp(deep, .7f, 1.35f) + Math.Clamp(1.4f * (deep - 4.5f), 0, 6), (1 - .8f * Easing.Smooth((steep - .3f) / .4f)) * (1 - .8f * Easing.Smooth((sea - height(p.X, p.Y)) / 1.5f)) * (.3f + .7f * Easing.Smooth((Coast.Bay.Off(p.X, p.Y) - 20) / 60)));
        });
    }

    /// <param name="white">How much snow lies, from 0 to 3. The ground throws the light of the sky back from below: soil hardly any and brown, snow nearly all of it.</param>
    private DaySky Of(int season, int white, double hour, SkyWeather weather, float ahead)
    {
        int which = season + 4 * white; if (Volatile.Read(ref _skies[which]) is { } made) { _last = made; return made; }
        // One walks from the red leaves into the snow, and no picture waits for the new sky: the old one stays until it is there.
        if (_last == null || Show.Still || OperatingSystem.IsBrowser()) return _last = _skies[which] = New(season, white);
        if (_coming[which] is not { } task) _coming[which] = Backstage.Run(() => { var sky = New(season, white); sky.At(hour, weather, ahead); Volatile.Write(ref _skies[which], sky); }); else if (task.IsFaulted) task.GetAwaiter().GetResult();
        return _last;
    }
    private DaySky? _last; private readonly Task?[] _coming = new Task?[16];
    /// <summary>The sky of whoever moves the moon. Until it is there, the old one stays.</summary>
    private DaySky Own(float compass, float moon, double hour, SkyWeather weather)
    {
        if (_last == null || Show.Still || OperatingSystem.IsBrowser()) { if (!_own.TryGetValue((compass, moon), out var now)) _own[(compass, moon)] = now = Task.FromResult(New(0, 0, compass, moon)); if (now.IsCompleted) return _last = now.GetAwaiter().GetResult(); }
        if (!_own.TryGetValue((compass, moon), out var task)) _own[(compass, moon)] = task = Backstage.Run(() => { var sky = New(0, 0, compass, moon); sky.At(hour, weather); return sky; });
        return task.IsCompleted ? _last = task.GetAwaiter().GetResult() : _last!;
    }
    private static DaySky New(int season, int white, float turn = Turn, float moon = 3.2f) => new(new() { DayOfYear = Days[season], Latitude = 36, Ground = Vector3.Lerp(new(.30f, .235f, .165f), new(.44f, .49f, .58f), white / 3f), North = turn, MoonAge = 15.7f, MoonIntensity = .024f, MoonSize = moon, MaxExposure = 7, Stars = .75f, MilkyWay = .35f, MoonColor = new(.70f, .83f, 1), Adaptation = .72f, SunSize = 1.6f });

    /// <summary>The look of an hour. They are blended around the clock.</summary>
    private readonly record struct Tone(float Hour, float Stops, float Fog, float Thin, float Reach, float Shafts, float Lean, float Mist, float Rise, float Warm, float Contrast, float Colour, Vector3 Lift, Vector3 Gain);

    private static readonly Tone[] Tones =
    [
        new(0,     -.10f, .0100f, .030f, 140, 2.9f, .45f, .10f, 0, -.10f, 1.10f, .92f, new(.003f, .008f, .020f), new(.93f, 1, 1.09f)),
        new(4.6f,  .35f, .0070f, .030f, 170, 2.4f, .70f, .100f, 1.3f, -.10f, 1.06f, .90f, new(.003f, .008f, .018f), new(.95f, 1, 1.07f)),
        new(5.4f,  1.15f, .0045f, .026f, 240, 1.8f, .72f, .080f, 2.2f, -.04f, 1.08f, .92f, new(.002f, .006f, .013f), new(.98f, 1, 1.03f)),
        new(6.1f,  -.35f, .0022f, .020f, 330, 1.25f, .74f, .060f, 3f, .02f, 1.10f, 1.02f, new(.004f, .003f, .013f), new(1.01f, .985f, 1.03f)),
        new(7.6f,  -.15f, .0022f, .018f, 420, 1.25f, .72f, .055f, 1.4f, .04f, 1.08f, 1.05f, new(.003f, .002f, .010f), new(1.02f, .99f, 1.01f)),
        new(8.5f,  .00f, .0022f, .015f, 700, 1.2f, .66f, .050f, .2f, .04f, 1.05f, 1.05f, default, Vector3.One),
        new(12,    -.10f, .0012f, .012f, 900, 1.0f, .60f, .015f, -.8f, .02f, 1.06f, 1.04f, default, Vector3.One),
        new(16,    -.05f, .0018f, .014f, 800, 1.3f, .68f, .020f, -.6f, .08f, 1.06f, 1.06f, default, new(1.02f, 1, .98f)),
        new(16.8f, -.60f, .0018f, .018f, 600, 1.0f, .60f, .040f, -.2f, .03f, 1.09f, .92f, new(.0005f, .001f, .003f), new(1.01f, 1, .99f)),
        new(17.4f, -.70f, .0024f, .020f, 420, 1.0f, .58f, .060f, .2f, -.02f, 1.12f, .80f, new(.001f, .003f, .009f), new(1, 1, 1)),
        new(18.0f, 2.70f, .0040f, .024f, 300, 1.6f, .64f, .060f, .25f, -.03f, 1.10f, .92f, new(.002f, .004f, .010f), new(1, 1, 1.04f)),
        new(18.3f, 2.35f, .0050f, .026f, 250, 2.0f, .68f, .065f, .3f, -.05f, 1.09f, .95f, new(.003f, .006f, .015f), new(.96f, 1, 1.07f)),
        new(18.5f, 1.85f, .0060f, .028f, 200, 2.4f, .72f, .070f, .3f, -.05f, 1.08f, .95f, new(.003f, .007f, .018f), new(.95f, 1, 1.07f)),
        new(19.3f, -.85f, .0035f, .028f, 200, 1.6f, .60f, .12f, .3f, -.05f, 1.08f, .86f, new(.003f, .007f, .018f), new(.95f, 1, 1.07f)),
        new(20.4f, -.65f, .0035f, .028f, 200, 1.6f, .60f, .12f, .3f, -.05f, 1.08f, .86f, new(.003f, .007f, .018f), new(.95f, 1, 1.07f)),
        new(24,    -.10f, .0100f, .030f, 140, 2.9f, .45f, .10f, 0, -.10f, 1.10f, .92f, new(.003f, .008f, .020f), new(.93f, 1, 1.09f)),
    ];

    private static Tone At(float hour)
    {
        hour -= 24 * MathF.Floor(hour / 24);
        int i = 0; while (i + 2 < Tones.Length && Tones[i + 1].Hour <= hour) i++;
        Tone a = Tones[i], b = Tones[i + 1]; float t = Easing.Smooth((hour - a.Hour) / (b.Hour - a.Hour));
        float M(float x, float y) => float.Lerp(x, y, t);
        return new(hour, M(a.Stops, b.Stops), M(a.Fog, b.Fog), M(a.Thin, b.Thin), M(a.Reach, b.Reach), M(a.Shafts, b.Shafts), M(a.Lean, b.Lean), M(a.Mist, b.Mist), M(a.Rise, b.Rise), M(a.Warm, b.Warm), M(a.Contrast, b.Contrast), M(a.Colour, b.Colour), Vector3.Lerp(a.Lift, b.Lift, t), Vector3.Lerp(a.Gain, b.Gain, t));
    }

    /// <summary>
    /// Called first, when the camera is set: the light, the air and the sky. Lamps and everything solid come afterwards.
    /// Returns the sky's frame, which knows where sun and moon stand.
    /// </summary>
    public DaySky.Frame Light(Scene scene, in Sight sight)
    {
        var air = sight.Spell; var tone = At(sight.Hour);
        // The sun moves in steps, so that shadows are not drawn again for every frame.
        // The sun of autumn is up when a hunt ends, and then it takes its time: the ridge, the road of lanterns and the town lie in one light.
        float late = (sight.Hour - 17.2f) / .8f, slow = sight.Hour is < 3.5f or > 9.5f ? sight.Hour : sight.Hour < 6 ? float.Lerp(3.5f, 6.84f, (sight.Hour - 3.5f) / 2.5f) : sight.Hour < 7.8f ? float.Lerp(6.84f, 7.36f, (sight.Hour - 6) / 1.8f) : float.Lerp(7.36f, 9.5f, (sight.Hour - 7.8f) / 1.7f);
        double hour = Math.Floor((slow - .5f * MathF.Exp(-late * late)) * 120.0) / 120;
        var weather = new SkyWeather(air.Clouds * .4f + .45f * MathF.Max(.55f * air.Rain, float.Lerp(.30f, 1, air.Thick) * air.Snow), (sight.Hour is > 5 and < 18.6f ? float.Lerp(.25f, .06f, Easing.Smooth((sight.Hour - 14.5f) / 2)) * air.Mist : 0) + .05f * air.Rain) { Storm = air.Storm };
        var sky = (sight.Compass is { } own ? Own(own, sight.Moon, hour, weather) : Of((int)MathF.Round(sight.Season) % 4, (int)MathF.Round(Math.Clamp(air.White * 1.1f, 0, 1) * 3), hour, weather, sight.Moons)).At(hour, weather, sight.Compass == null ? sight.Moons : 0);
        scene.Lighting = new(Lighting.DirectionalShadow(sight.Eye + sight.Ahead * 14, sky.LightDirection, 60), new(sight.Eye, sight.Seconds), new(Vector3.UnitY, 1), default, default);
        scene.LocalShadowSize = 512;
        scene.SunShadows = new SunShadows { Cascades = 4, Distance = 140, Resolution = 2048, Softness = .05f, ContactLength = 0, CasterReach = 160, SplitBlend = .84f };
        // Pebbles let the rain through, so hardly a puddle stands on the shore of the bay.
        float bay = 1 - Easing.Smooth((Coast.Bay.Off(sight.Eye.X, sight.Eye.Z) - 60) / 90);
        // What lies has fallen in many winds, so a roof keeps the ground bare close to its wall and not ten metres into the lee of this one.
        scene.Weather = air.Rain + air.Snow + air.Wet + air.White + air.Flash <= 0 ? null : new Weather
        {
            // Rain and snow themselves are hardly a haze: behind it the clouds and the light at the horizon would be gone.
            Rain = .15f * air.Rain, Streaks = air.Rain, Ripples = air.Rain, Snow = air.Snow * (.14f + .86f * air.Thick), Wetness = air.Wet, Puddles = air.Wet * air.Wet * .8f * (1 - (sky.Moonlit ? .30f : .85f) * bay), SnowCover = air.White, ShelteredSnow = MathF.Min(.96f, 4 * air.Thick) * air.White, Wind = air.Wind * 1.4f, SteadyWind = air.Wind * float.Lerp(1.4f, .4f, air.White), StreakWeight = .3f * air.Rain, StreakDepth = 1, FlakeVariety = 1, Strokes = 1 - .5f * MathF.Min(1, 3 * air.Rain), Flakes = air.Snow * .5f, Lightning = air.Flash, DropColor = (sky.Moonlit ? 1.8f : float.Lerp(1.2f, .65f, air.Rain)) * Vector3.Lerp(Vector3.One, new(.84f, .94f, 1.06f), MathF.Min(1, 3 * air.Rain))
        };
        var travel = air.Wind * sight.Seconds;
        // From a height one looks over a whole night, and that is dark: a few warm points in it count for more than the trees.
        // On the mountain one stands over a sea of cloud instead, and the moon shines on it.
        float open_ = 1 - .85f * Mountain.Cloud.Above(sight.Eye, sight.Hour), bare = sight.Swept, over = (1 - bare) * open_ * Easing.Smooth((sight.Eye.Y - 24) / 16) * Easing.Smooth((MathF.Abs(sight.Hour - 12) - 7) / 1.5f);
        // The thick haze of midnight belongs to the wood of the first hunt. Over open land the night is clear, and one sees from the ridge to the mountain.
        float wood = 1 - Easing.Smooth((new Vector2(sight.Eye.X, sight.Eye.Z + 115).Length() - 150) / 60) * Easing.Smooth((MathF.Abs(sight.Hour - 12) - 7) / 1.5f) * .82f;
        // On the plain between the wood and the village no lamp burns but one's own. The night there is as dark as from the ridge, so that it counts.
        // Between the hills of the bay it is dark an hour sooner, because the calm of its nights begins early.
        float dark = Easing.Smooth((MathF.Abs(sight.Hour - 12) - 7.6f + 1.0f * bay) / 1.2f), plain = open_ * dark * (1 - wood) / .82f * (1 - over) * (.35f + .65f * Easing.Smooth((new Vector2(sight.Eye.X + 331, sight.Eye.Z + 300).Length() - 30) / 45));
        // The den is open to the moon, and its mist would stand there like a white wall with black trunks cut out of it.
        float den = 1 - Easing.Smooth((Vector2.Distance(new(sight.Eye.X, sight.Eye.Z), new(Valley.Den.X, Valley.Den.Z)) - 30) / 30);
        // Behind the lanterns the wood is black against black. A little moonlit mist between the trunks parts them.
        var lanterns = Isle.Of("lanterns").At; float road = dark * (1 - Easing.Smooth((Vector2.Distance(new(sight.Eye.X, sight.Eye.Z), new(lanterns.X, lanterns.Z)) - 45) / 50));
        scene.Atmosphere = new Atmosphere
        {
            Density = MathF.Max(tone.Fog * wood, .0056f * road) * (.6f + .8f * air.Mist) * (1 - .6f * air.Rain) + .0006f * air.Rain + .15f * air.Thick, Height = sight.Eye.Y - 12, Falloff = tone.Thin, Distance = tone.Reach, Anisotropy = tone.Lean * (1 - .6f * air.Rain), SunIntensity = tone.Shafts * (1 - .4f * dark * den) * (1 - .75f * air.Rain) * (sky.Moonlit ? 1 - .7f * MathF.Min(1, air.Rain + .6f * air.Snow) : 1), Albedo = new(.90f, .94f, .98f), HalfResolution = true, Steps = sight.Still ? 72 : 20, LocalLights = .4f,
            Clouds = new CloudLayer { Base = 700, Thickness = 1500, FeatureSize = 1700, Density = sky.Moonlit ? .0045f - .0021f * plain : .018f, Towers = .72f, Wind = air.Wind * 9, Shadow = .65f, Strokes = Stroke },
            Mist = new MistLayer(Mist) { Density = (tone.Mist * (1 + .8f * road) + .06f * air.Rain) * (.3f + 1.2f * air.Mist), Rise = float.Lerp(tone.Rise, MathF.Max(tone.Rise, .1f), air.Rain) + .9f * road, Softness = .8f + .35f * MathF.Max(0, tone.Rise), Billows = 1, FeatureSize = 9, Travel = travel * .55f, Churn = sight.Seconds * .025f, Wakes = sight.Wakes }
        };
        // The dark mountain wears a cloud. One walks into it behind the first gate and climbs out of it before the hut, and then it lies there like a sea.
        float cloud = Mountain.Cloud.Near(sight.Eye), inside = Mountain.Cloud.Inside(sight.Eye, sight.Hour), above = Mountain.Cloud.Above(sight.Eye, sight.Hour);
        if (cloud > 0) { var o = scene.Atmosphere; scene.Atmosphere = o with { Density = MathF.Max(o.Density * (1 - .9f * above * dark), Mountain.Cloud.Density(sight.Eye) * (1 - .62f * dark)), Height = float.Lerp(o.Height, Mountain.Cloud.Top(sight.Eye, sight.Hour), cloud), Falloff = float.Lerp(o.Falloff, Mountain.Cloud.Thins(sight.Eye, sight.Hour), cloud), Distance = float.Lerp(float.Lerp(o.Distance, 220, inside), MathF.Max(o.Distance, 1100), above), Albedo = Vector3.Lerp(o.Albedo, new(.76f, .92f, .93f), MathF.Max(inside, Mountain.Cloud.Summit(sight.Eye, sight.Hour))), SunIntensity = o.SunIntensity * (1 - .8f * inside), LocalLights = float.Lerp(o.LocalLights, 1, inside) }; }
        if (air.Row > 0) { var o = scene.Atmosphere; scene.Atmosphere = o with { Density = float.Lerp(o.Density, float.Lerp(sight.Low == null ? .27f : .13f, .022f, sight.Wide), air.Row), Height = float.Lerp(o.Height, sight.Low ?? sight.Eye.Y - 1.45f, air.Row), Falloff = float.Lerp(o.Falloff, float.Lerp(sight.Low == null ? 1.05f : .34f, .10f, sight.Wide), air.Row), Distance = float.Lerp(o.Distance, sight.Low == null ? 60 : 46, air.Row), Steps = sight.Low == null || air.Row < .5f ? o.Steps : 36, LocalLights = float.Lerp(o.LocalLights, .75f, air.Row), SunIntensity = o.SunIntensity * (1 - .6f * air.Row), Ambient = Vector3.Lerp(o.Ambient, o.Ambient * .5f, air.Row) }; }
        // Under a swept sky nothing hangs before the moon. What was in the air lies below, like the leaves.
        if (bare > 0) { var o = scene.Atmosphere; scene.Atmosphere = o with { Density = float.Lerp(o.Density, .030f, bare), Height = float.Lerp(o.Height, sight.Eye.Y - 6, bare), Falloff = float.Lerp(o.Falloff, .16f, bare), Clouds = bare > .9f ? null : o.Clouds }; }
        if (sight.Free > 0) { var o = scene.Atmosphere; scene.Atmosphere = o with { Density = o.Density * (1 - .80f * sight.Free) }; }
        // Long enough for the crowns on the other side of a pond.
        scene.Reflections = new ScreenReflections(MaxDistance: 70, Thickness: .8f) { VarySteps = true };
        scene.AmbientOcclusion = new AmbientOcclusion(.8f, 1.6f) { HalfResolution = true };
        scene.Bloom = new Bloom(1.05f, .30f, .74f, .55f);
        // Weather has its own colours by day: rain is dark and green, snow is blue and leaves room for its white. While it falls thick there is no sun on it, and no white to leave room for.
        float day = Easing.Smooth((6.5f - MathF.Abs(sight.Hour - 12)) / 2), wet = day * air.Rain, white = day * air.White, gray = MathF.Max(air.Rain, air.Snow);
        scene.Grading = new ColorGrading(tone.Warm * (1 - .8f * white) - MathF.Min(.15f, .34f * wet), -.05f * wet, tone.Contrast + .12f * wet + .10f * white, tone.Colour * (1 + .12f * wet) * (1 - .3f * MathF.Min(1, 3 * air.Snow)) * (1 - .30f * over - .12f * plain))
        {
            DarkHue = .75f, Lift = tone.Lift, Gain = tone.Gain * Vector3.Lerp(Vector3.Lerp(Vector3.One, new(.94f, .99f, 1.07f), wet), Vector3.Lerp(new(.95f, .985f, 1.05f), Vector3.Lerp(new(.985f, .98f, 1.06f), new(.88f, .97f, 1.13f), air.Thick), MathF.Min(1, 1.7f * air.Snow)), white)
        };
        // On the summit the day is thin and a little colder.
        if (Mountain.Cloud.Summit(sight.Eye, sight.Hour) * above is > 0 and var cold && scene.Grading is { } grade) scene.Grading = grade with { Temperature = grade.Temperature - .05f * cold, Saturation = grade.Saturation * (1 - .10f * cold) };
        scene.Temporal = new TemporalAntialiasing { ShareDepth = true, Upscale = true, Detail = Detail };
        // Walls, hills and the ground are drawn first, and what they hide of the wood is left out on the graphics card.
        scene.HierarchicalDepth = true;
        // The long exposure of dusk and dawn would fill a burning sky with stars.
        sky.Stars = Easing.Smooth((sight.Hour < 12 ? 5 - sight.Hour : sight.Hour - 18.6f) / 1.6f);
        if (sky.Moonlit) sky.Stars *= 1 + .9f * (1 - Easing.Smooth((air.Clouds - .06f) / .3f));
        sky.Stars *= 1 - MathF.Min(1, 2 * (air.Rain + air.Snow));
        // The fine dust steps back behind the painted ones.
        float dabs = MathF.Min(1, sky.Stars); sky.Stars *= .45f;
        sky.Halo = sight.Halo; // A full moon is bright, but it is no day.
        float stops = .7f * air.Rain * (1 - day) * (1 - dark) - 1.2f * (sky.Moonlit ? Moons(sight) : 0) * (1 - .6f * wood * dark) + .45f * dark * (1 - Moons(sight)) * (1 - 1.6f * air.White) + tone.Stops + sight.Bright - .60f * over - (.12f - .5f * (1 - Moons(sight))) * plain - .45f * wet - (sky.Moonlit ? .5f * Easing.Smooth((5.6f - sight.Hour) / .4f) * Easing.Smooth((sight.Hour - 3.4f) / 1.2f) * air.Rain : 0) - .85f * white * (1 - .95f * MathF.Min(1, 1.7f * air.Snow));
        // Eyes open wide at dusk, and then every flame and every hand beside a lamp would burn white. So beyond a point the sky gets stronger instead: the land looks the same, and lamps keep their colour.
        float wide = sky.Exposure + stops - Widest + .7f; sky.Gain = wide <= 0 ? 1 : MathF.Pow(2, wide - .7f * (1 - MathF.Exp(-wide / .7f))); sky.Apply(scene, stops);
        // From above it is a real cloud with hills and valleys, and the sun or the moon shines on it. It takes the place of the high clouds while one is still inside, where nobody sees a cloud.
        float summit = Mountain.Cloud.Summit(sight.Eye, sight.Hour), low = MathF.Min(1, 1.6f * air.Rain), sea = above * (1 - MathF.Min(1, 2 * summit)) * (1 - low);
        // When it rains up here the cloud has come up to the hut.
        if (above > 0 && summit < .5f && low < .8f) { var o = scene.Atmosphere; scene.Atmosphere = o with { Density = float.Lerp(o.Density, .0012f, sea), Distance = float.Lerp(o.Distance, 260, sea), Clouds = new CloudLayer { Base = Mountain.Cloud.Low - 52, Thickness = 94, FeatureSize = 230, Coverage = .93f, Towers = .45f, Density = .055f, Wind = new(2.2f, 1.1f), Shadow = 0, Strokes = Stroke } }; }
        // Where moonlight hangs in thick mist, a few long steps would show as a pattern of dots.
        if (cloud * (1 - sea) > .02f && !sight.Still) scene.Atmosphere = scene.Atmosphere with { Steps = 40, SunIntensity = scene.Atmosphere.SunIntensity * (sky.Moonlit ? .7f : 1) };
        // The mirror of a bay shows the sky without the drawn clouds, and between them one sees the same. In rain that sky is no longer blue.
        if (wet > 0) { scene.Batches[^1] = sky.Dome(MathF.Min(.35f, .9f * wet)); var glow = (sky.Radiance(new(1, .12f, 0)) + sky.Radiance(new(-1, .12f, 0)) + sky.Radiance(new(0, .12f, 1)) + sky.Radiance(new(0, .12f, -1))) / 4; scene.Batches.Add(Strip(sight.Eye, Vector3.Dot(glow, new(.25f, .65f, .10f)) * sky.Gain * 2.6f, MathF.Min(1, 1.7f * wet) * (1 - inside))); }
        // Behind falling snow the day stands low and gold in one half of the sky, or the whole land would be of one blue.
        else if (day * air.Snow * (1 - air.Thick) is > .02f and var bright) { var glow = (sky.Radiance(new(1, .12f, 0)) + sky.Radiance(new(-1, .12f, 0)) + sky.Radiance(new(0, .12f, 1)) + sky.Radiance(new(0, .12f, -1))) / 4; scene.Batches.Add(Strip(sight.Eye, Vector3.Dot(glow, new(.25f, .65f, .10f)) * sky.Gain * 1.9f, MathF.Min(.85f, 1.6f * bright) * (1 - inside))); }
        // By night haze lies over the far water, or sea and sky would meet in a line as if drawn with a ruler.
        else if (dark > 0 && inside < 1) { var low_ = sky.Radiance(new(sight.Ahead.X, .02f, sight.Ahead.Z)); scene.Batches.Add(Strip(sight.Eye, Vector3.Dot(low_, new(.25f, .65f, .10f)) * sky.Gain * .80f, 2 + dark * (1 - inside))); }
        if (sight.Sign > 0)
        {
            var way = Mountain.Sign.Foot + new Vector3(0, 90, 0) - sight.Eye; way = Vector3.Normalize(Vector3.Normalize(way with { Y = 0 }) + new Vector3(0, .15f, 0));
            float late_ = Easing.Smooth((sight.Hour < 12 ? 5.6f - sight.Hour : sight.Hour - 18.2f) / .7f); Mountain.Sign.Draw(scene, sight.Eye, sight.Seconds, sight.Sign * (1 - air.Thick) * (1 - .6f * MathF.Min(1, air.Rain)) * (1 - air.Row), Vector3.Dot(sky.Radiance(way), new(.25f, .65f, .10f)) * sky.Gain, late_, air.Wind);
        }
        if (sight.Bow > 0 && !sky.Moonlit) { var over_ = -sky.LightDirection with { Y = 0 }; Bow.Draw(scene, sight.Eye, -sky.LightDirection, Vector3.Dot(sky.Radiance(Vector3.Normalize(Vector3.Normalize(over_) + new Vector3(0, .35f, 0))), new(.25f, .65f, .10f)) * sky.Gain * 2.3f, sight.Bow * (1 - inside)); }
        Stars.Draw(scene, sky, dabs * (1 - inside) * (1 - Easing.Smooth((air.Clouds - .55f) / .35f)), sight.Seconds);
        // Moonlight on the ground is the light one walks by, so it is stronger than in the air, where it would drown the wood in white.
        // Without clouds the shadows are hard: more light from the moon and less from everything else.
        float hard = sky.Moonlit ? 1 - Easing.Smooth((air.Clouds - .06f) / .3f) : 0;
        // The moon rises red through the haze, and at dusk that would be a second sunset. Its light is silver from the first moment.
        if (sky.Moonlit) { scene.SunLight = Vector3.Lerp(new Vector3(.80f, .96f, 1.22f) * Vector3.Dot(scene.SunLight, new(.25f, .65f, .10f)), scene.SunLight, .2f); scene.SunLight *= (1 + .3f * hard) * Glade * (1 - .25f * (1 - air.White)) * (1 - .22f * plain) * new Vector3(.88f, .97f, 1.12f) * (Vector3.One + air.Silver); scene.Atmosphere = scene.Atmosphere with { SunIntensity = scene.Atmosphere.SunIntensity / Glade }; }
        // While it snows thick or rains the sun is a pale spot behind it. In a common fall it still comes through, or nothing would have a side.
        else scene.SunLight *= (1 - .9f * MathF.Min(1, 1.2f * air.Snow)) * (1 - .8f * MathF.Min(1, 1.6f * air.Rain));
        scene.SunLight *= (1 + .15f * Mountain.Cloud.Summit(sight.Eye, sight.Hour) * above) * (1 - .96f * air.Thick) * (1 - .92f * inside);
        // Under trees the air sees little of the sky. Shade stays deep, and the shafts stand out from it.
        // Once the last of the day has gone, eyes are used to the dark: the ground in the shade of the moon shows path and slope. Rooms have a light of their own.
        // Without a moon snow is still the brightest thing there is: it keeps the light of the stars, and trees and beings stand dark before it.
        float full = Moons(sight);
        float gone = Easing.Smooth((sight.Hour < 12 ? 4.3f - sight.Hour : sight.Hour - 18.4f) / .9f);
        // Snow brightens a night so much that little has to be filled. Under thick trees none lies, and there the night is as dark as in any other wood.
        float snowy = air.White * (1 - .92f * sight.Under * (1 - air.Thick));
        float fill = sky.Moonlit ? float.Lerp(2.9f - 1.0f * plain, (21 - 8 * tone.Stops - 6 * plain) * (1 - .75f * snowy * float.Lerp(-.5f, 1, full)), gone) * (1 - .25f * hard) * (1 + gone * (1 - full) * (1.1f + .9f * air.Clouds) * (1 - .8f * snowy)) : float.Lerp(3.1f, 1.5f, MathF.Max(gray * day, air.White));
        // Snow gives the light of the day back from below: whoever stands on it has no black side.
        fill *= 1 + .7f * day * air.White * (1 - air.Thick);
        // Above the cloud the sky is all around, and the white below throws light back up into the shade.
        fill *= 1 + .8f * Mountain.Cloud.Summit(sight.Eye, sight.Hour) * above;
        // The clouds are drawn over a sky that is still blue between them. Whatever mirrors a rainy sky has to show its clouds and not the blue behind them.
        if (wet > 0 && scene.Environment is { } open) scene.Environment = open with { Map = Clouded(open.Map, (sky.Radiance(Vector3.UnitY) + sky.Radiance(new(.7f, .3f, 0)) + sky.Radiance(new(-.7f, .3f, 0))) / 3, MathF.Round(MathF.Min(.8f, 2 * wet) * 16) / 16) };
        // Water and paper mirror the sky as bright as it is. Only the shade is filled.
        if (scene.Environment is { } around) scene.Environment = around with { Intensity = around.Intensity * fill * (1 + .7f * air.Thick), Reflections = 1 / fill };
        scene.Atmosphere = scene.Atmosphere with { Ambient = scene.Atmosphere.Ambient * (sky.Moonlit ? .55f + 1.6f * gone * (1 - full) * air.Clouds : .8f) * (1 + 1.4f * air.Thick) };
        // The haze of a day with snow in the air is lilac, and a storm is cold and blue.
        if (MathF.Max(wet, .8f * day * MathF.Min(1, 2 * air.Snow)) is > 0 and var cool) { var o = scene.Atmosphere; scene.Atmosphere = o with { Ambient = Vector3.Lerp(o.Ambient, Vector3.Lerp(Slate, Lilac, MathF.Min(1, 2 * air.Snow) * (1 - air.Thick)) * Vector3.Dot(o.Ambient, new(.25f, .65f, .10f)), MathF.Min(1, 1.2f * cool)) }; }
        // Where no moon shines, haze and mist are blue against the black wood.
        if (gone * (1 - full) is > 0 and var starlit) { var o = scene.Atmosphere; scene.Atmosphere = o with { Ambient = o.Ambient * Vector3.Lerp(Vector3.One, new(1.5f, 2.1f, 3.2f), starlit) }; }
        Try(scene);
        return sky;
    }

    /// <summary>How much of a moon this night has: 0 is none. By the hours of another place it is always full.</summary>
    private static float Moons(in Sight sight) => sight.Compass == null ? MathF.Sqrt(sight.Lit) : 1;

    /// <summary>Rain is never grey: what lies in its shade is of this colour, as bright as white.</summary>
    private static readonly Vector3 Slate = new(.86f, 1.0f, 1.30f);
    /// <summary>Falling snow is lit from all sides: the air is nearly as light as the ground, and warmer than the shade on it, which stays blue.</summary>
    private static readonly Vector3 Lilac = new(1.02f, 1.07f, 1.38f);
    private (EnvironmentMap From, float Share, EnvironmentMap Map)? _clouded;
    /// <summary>The same light in the colour of rain, by a share from 0 to 1. It is made anew only when the sky or the rain has changed.</summary>
    private EnvironmentMap Clouded(EnvironmentMap map, Vector3 colour, float share)
    {
        if (share <= 0) return map; if (_clouded is { } last && ReferenceEquals(last.From, map) && last.Share == share) return last.Map;
        var gray = Slate * Vector3.Dot(colour, new(.25f, .65f, .10f)) / Vector3.Max(colour, new(1e-6f)); var made = map.Tinted(Vector3.Lerp(Vector3.One, gray, share));
        _clouded = (map, share, made); return made;
    }

    private static Mesh? _strip;
    /// <summary>From 2 on the share is that of a night, when it is low and blue. Rain clouds end somewhere. Under them stands a strip of light all round the horizon, behind the last hills and widest over the open sea.</summary>
    private static Batch Strip(Vector3 eye, float light, float share)
    {
        const int Round = 96; const float Away = 2500, High = 400; if (_strip == null)
        {
            var points = new Vertex[(Round + 1) * 2]; var corners = new List<uint>(); for (int i = 0; i <= Round; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / Round); for (int k = 0; k < 2; k++) points[i * 2 + k] = new(new(c * Away, k * High - 45, s * Away), new(-c, 0, -s), Vector4.One, new(i / (float)Round, k)); }
            for (uint i = 0; i < Round; i++) corners.AddRange([i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 1, i * 2 + 3, i * 2 + 2]);
            _strip = new(points, [.. corners]) { Shading = Mantis.Game.Assets.Load(typeof(Heaven).Assembly).Surface("sky_clearing").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None, Fog = false }) };
        }
        return new(_strip, [new(Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(eye with { Y = MathF.Min(eye.Y, 60) }), new(light, light, light, share))]) { Passes = RenderPass.Transparent, Id = "clearing" };
    }

    /// <summary>The longest exposure, in stops.</summary>
    private const float Widest = 5;
    /// <summary>How wide the brush strokes of the clouds are, in radians: about as wide as those on the hills below them.</summary>
    private const float Stroke = .020f;
    /// <summary>The painting is as wide as several pixels, so the world beneath it needs only three of four on each side. Single pictures ask for all with NIGHT_DETAIL=1.</summary>
    private static readonly float Detail = float.TryParse(Environment.GetEnvironmentVariable("NIGHT_DETAIL"), System.Globalization.CultureInfo.InvariantCulture, out float all) ? all : .75f;
    internal static string[] Tries = (Environment.GetEnvironmentVariable("NIGHT_TRY") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
    /// <summary>For measuring: NIGHT_TRY=s20,lamps leaves parts of the air and of the picture out, so that a benchmark tells what each one costs.</summary>
    private static void Try(Scene scene)
    {
        foreach (string t in Tries)
        {
            if (scene.Atmosphere is { } air) scene.Atmosphere = t switch { "s40" => air with { Steps = 40 }, "s10" => air with { Steps = 10 }, "lamps" => air with { LocalLights = 0 }, "clouds" => air with { Clouds = null }, "strokes" => air with { Clouds = air.Clouds is { } drawn ? drawn with { Strokes = 0 } : null }, "mist" => air with { Mist = null }, "air" => null, _ => air };
            if (t == "upscale") scene.Temporal = new TemporalAntialiasing { ShareDepth = true };
            if (t == "hidden") scene.HierarchicalDepth = false;
            if (t == "temporal") scene.Temporal = null;
            if (t == "blur") scene.MotionBlur = null; if (t == "bloom") scene.Bloom = null; if (t == "mirror") scene.Reflections = null; if (t == "corners") scene.AmbientOcclusion = null;
        }
    }

    /// <summary>
    /// Called when all lamps are lit. Eyes that stand in the light of a fire see less of the dark around it, so the picture closes a
    /// little. It depends on where one stands and not on time.
    /// </summary>
    public static void Adapt(Scene scene, Vector3 eye, Vector3 ahead, IReadOnlyList<LocalLight> lamps)
    {
        float light = 0;
        foreach (var lamp in lamps)
        {
            var to = lamp.Position + ahead * -1.5f - eye; float far = to.Length(); if (far > lamp.Range) continue;
            float seen = .35f + .65f * Easing.Smooth((Vector3.Dot(to / MathF.Max(far, .01f), ahead) + .3f) / .8f), fade = 1 - far / lamp.Range;
            light += Vector3.Dot(lamp.Intensity, new(.3f, .6f, .1f)) * seen * fade * fade / (1 + .12f * far * far);
        }
        if (scene.HdrExposure is { } stops && stops > 1) scene.HdrExposure = stops - MathF.Min(1.1f, .6f * MathF.Log2(1 + 9 * light)) - .7f * (scene.Weather?.SnowCover ?? 0); // Snow gives the light of the moon back, and night is still to be night.
    }
}
