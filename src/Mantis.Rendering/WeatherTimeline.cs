using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Conditions from a tick on: falling rain and snow in [0, 1], thunderstorm strength in [0, 1], mean
/// wind in units per second, gust strength in [0, 1], air temperature in degrees Celsius and the share
/// of direct sun that reaches the ground for drying and melting. A timeline blends linearly from one
/// key to the next, so a key a minute after another makes a one-minute transition.
/// </summary>
public readonly record struct WeatherKey(int Tick)
{
    public float Rain { get; init; }
    public float Snow { get; init; }
    public float Storm { get; init; }
    public Vector2 Wind { get; init; }
    public float Gusts { get; init; }
    public float Temperature { get; init; } = 12;
    public float Sun { get; init; } = 1;
}

/// <summary>Conditions at one tick after blending keys and adding the seeded gusts.</summary>
public readonly record struct WeatherConditions(float Rain, float Snow, float Storm, Vector2 Wind, float Temperature,
    float Sun);

/// <summary>
/// Water and snow on surfaces at one tick, each in [0, 1]: open-air wetness, puddles and snow, and the
/// wetness and snow under a shelter, which only wind-driven precipitation reaches.
/// </summary>
public readonly record struct WeatherSurfaces(float Wetness, float Puddles, float Snow, float ShelteredWetness,
    float ShelteredSnow);

public enum WeatherEventKind { Lightning, Thunder }

/// <summary>
/// A lightning strike or the arrival of its thunder. Strike numbers the strike, and its thunder carries
/// the same number. Direction is the unit vector from the listener toward the strike, Distance is in
/// world units (taken as meters) and Strength in (0, 1] falls with distance.
/// </summary>
public readonly record struct WeatherEvent(int Tick, WeatherEventKind Kind, long Strike, Vector3 Direction,
    float Distance, float Strength);

/// <summary>
/// How quickly surfaces respond, in seconds of steady full-strength weather: wetting in rain, drying in
/// full sun at 12 degrees, puddles filling on soaked ground and draining, snow settling and melting at
/// 5 degrees. Shelter is the share of rain or snow a 10 unit/s wind drives under cover.
/// </summary>
public sealed record WeatherRates
{
    public float WetSeconds { get; init; } = 20;
    public float DrySeconds { get; init; } = 240;
    public float PuddleSeconds { get; init; } = 90;
    public float DrainSeconds { get; init; } = 900;
    public float SnowSeconds { get; init; } = 150;
    public float MeltSeconds { get; init; } = 300;
    public float Shelter { get; init; } = .3f;

    internal void Validate()
    {
        ReadOnlySpan<float> rates = [WetSeconds, DrySeconds, PuddleSeconds, DrainSeconds, SnowSeconds, MeltSeconds];
        foreach (float s in rates)
            if (!(s is > 0 and <= 1e7f))
                throw new ArgumentOutOfRangeException(nameof(WetSeconds), "Expected rates in (0, 1e7] seconds.");
        if (!(Shelter is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Shelter), "Expected a shelter share in [0, 1].");
    }
}

/// <summary>
/// A seeded, seekable weather schedule for a simulation at a fixed 60 ticks per second. Conditions, wind and lightning
/// are pure functions of the seed and tick. Surface water and snow integrate tick by tick from tick
/// zero, with cached checkpoints, so a seek and an uninterrupted run report the same state. Gameplay
/// reads it in Tick, plays thunder on its event tick and passes <see cref="Render"/> to the scene.
/// </summary>
public sealed class WeatherTimeline
{
    public const int TicksPerSecond = 60;
    /// <summary>Lightning is drawn once per window of this many ticks.</summary>
    public const int StrikeWindow = 60;
    /// <summary>Speed of sound in world units per second, which delays thunder after its flash.</summary>
    public const float SoundSpeed = 343;
    public const float NearestStrike = 300, FarthestStrike = 5000;
    /// <summary>Most strikes per second in a full thunderstorm.</summary>
    public const float StrikeRate = .15f;
    /// <summary>Ticks that a flash flickers after its strike.</summary>
    public const int FlashTicks = 24;
    private const int Checkpoint = 600;
    private static readonly int ThunderTicks = (int)MathF.Ceiling(FarthestStrike / SoundSpeed * TicksPerSecond);
    private const float Dt = 1f / TicksPerSecond;

    private readonly WeatherKey[] _keys;
    private readonly List<WeatherSurfaces> _checkpoints = [default];
    private readonly List<double> _renewed = [0];
    private readonly uint _seed;
    private readonly (double X, double Z)[] _travel;
    private (int Tick, WeatherSurfaces State) _surfaceCursor;
    private (int Tick, double Sum) _snowCursor;
    private static readonly IComparer<WeatherEvent> EventOrder = Comparer<WeatherEvent>.Create(static (a, b) =>
        a.Tick != b.Tick ? a.Tick.CompareTo(b.Tick) : a.Strike != b.Strike ? a.Strike.CompareTo(b.Strike) : a.Kind.CompareTo(b.Kind));

    public WeatherTimeline(int seed, WeatherRates? rates, params WeatherKey[] keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (keys.Length == 0) throw new ArgumentException("Expected at least one weather key.", nameof(keys));
        for (int i = 0; i < keys.Length; i++)
        {
            var k = keys[i];
            if (k.Tick < 0 || i > 0 && k.Tick <= keys[i - 1].Tick)
                throw new ArgumentException("Expected keys at nonnegative, increasing ticks.", nameof(keys));
            if (!(k.Rain is >= 0 and <= 1) || !(k.Snow is >= 0 and <= 1) || !(k.Storm is >= 0 and <= 1) ||
                !(k.Gusts is >= 0 and <= 1) || !(k.Sun is >= 0 and <= 1))
                throw new ArgumentOutOfRangeException(nameof(keys), "Expected rain, snow, storm, gusts and sun in [0, 1].");
            if (!float.IsFinite(k.Wind.X) || !float.IsFinite(k.Wind.Y) || k.Wind.Length() > 60 ||
                !(k.Temperature is >= -60 and <= 60))
                throw new ArgumentOutOfRangeException(nameof(keys), "Expected wind up to 60 and a temperature in [-60, 60].");
        }
        Rates = rates ?? new WeatherRates();
        Rates.Validate();
        _keys = keys.ToArray();
        _travel = new (double, double)[keys.Length];
        _travel[0] = Advance(default, _keys[0].Wind, _keys[0].Wind, _keys[0].Tick);
        for (int i = 1; i < keys.Length; i++)
        {
            var previous = _keys[i - 1];
            var next = _keys[i];
            // Keep the original rounding at the end of each completed interval.
            _travel[i] = Advance(_travel[i - 1], previous.Wind, Lerp(previous.Wind, next.Wind, 1), next.Tick - previous.Tick);
        }
        _seed = (uint)seed;
        Seed = seed;
    }

    public WeatherTimeline(int seed, params WeatherKey[] keys) : this(seed, null, keys) { }

    public int Seed { get; }
    public WeatherRates Rates { get; }
    public ReadOnlySpan<WeatherKey> Keys => _keys;

    /// <summary>
    /// The wind at a tick, which may lie between two ticks when drawing: the blended mean and gusts that travel with it.
    /// Assign it to <see cref="Scene.Wind"/>. See docs/wind.md.
    /// </summary>
    public WindField Wind(double tick)
    {
        if (!(tick >= 0 && tick <= int.MaxValue)) throw new ArgumentOutOfRangeException(nameof(tick));
        var (index, next, t) = Span(tick);
        ref readonly var a = ref _keys[index];
        ref readonly var b = ref _keys[next];
        var velocity = Lerp(a.Wind, b.Wind, t);
        var (x, z) = Blown(tick, index, velocity);
        return new()
        {
            Velocity = velocity, Gusts = Lerp(a.Gusts, b.Gusts, t), GustSize = GustSize, Seed = Seed,
            Travel = WindField.Wrap(x, z, GustSize),
        };
    }

    // A seek integrates only the partial interval after the last key. Before the first key its wind is constant.
    private (double X, double Z) Blown(double tick, int index, Vector2 velocity)
    {
        ref readonly var key = ref _keys[index];
        if (tick <= _keys[0].Tick) return Advance(default, key.Wind, key.Wind, tick);
        return Advance(_travel[index], key.Wind, velocity, tick - key.Tick);
    }

    private static (double X, double Z) Advance((double X, double Z) start, Vector2 from, Vector2 to, double ticks) =>
        (start.X + ((double)from.X + to.X) / 2 * ticks / TicksPerSecond,
         start.Z + ((double)from.Y + to.Y) / 2 * ticks / TicksPerSecond);

    /// <summary>Typical distance between two gusts in world units.</summary>
    public float GustSize { get; init => field = value is >= .1f and <= 10000 ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = 16;

    /// <summary>Blended conditions with the wind of <see cref="Wind"/> at the world origin.</summary>
    public WeatherConditions Conditions(int tick) => Conditions(tick, Vector3.Zero);

    /// <summary>Blended conditions with the wind of <see cref="Wind"/> at a position, such as the eye.</summary>
    public WeatherConditions Conditions(int tick, Vector3 position)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        return Conditions(tick, position, Span(tick));
    }

    private WeatherConditions Conditions(int tick, Vector3 position, (int Index, int Next, float T) span)
    {
        var (index, next, t) = span;
        ref readonly var a = ref _keys[index];
        ref readonly var b = ref _keys[next];
        Vector2 wind = default;
        if (a.Wind != default || b.Wind != default)
        {
            wind = Lerp(a.Wind, b.Wind, t);
            var (x, z) = Blown(tick, index, wind);
            float gust = WindField.Gust(position, WindField.Wrap(x, z, GustSize), GustSize, Seed);
            wind *= 1 + Lerp(a.Gusts, b.Gusts, t) * (gust - .5f);
        }
        return new(Lerp(a.Rain, b.Rain, t), Lerp(a.Snow, b.Snow, t), Lerp(a.Storm, b.Storm, t), wind,
            Lerp(a.Temperature, b.Temperature, t), Lerp(a.Sun, b.Sun, t));
    }

    /// <summary>Surface water and snow at the start of the given tick, after all earlier steps.</summary>
    public WeatherSurfaces Surfaces(int tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        lock (_checkpoints)
        {
            int index = Math.Min(tick / Checkpoint, _checkpoints.Count - 1);
            var (start, state) = _surfaceCursor;
            if (start > tick || start < index * Checkpoint) (start, state) = (index * Checkpoint, _checkpoints[index]);
            for (int t = start; t < tick; t++)
            {
                state = Step(state, Conditions(t));
                if ((t + 1) % Checkpoint == 0 && (t + 1) / Checkpoint == _checkpoints.Count) _checkpoints.Add(state);
            }
            _surfaceCursor = (tick, state);
            return state;
        }
    }

    private float Settle(float temperature, float snow) => temperature < 1 ? snow / Rates.SnowSeconds : 0;

    private float Melt(float temperature, float sun, float rain) =>
        temperature > 0 ? (.2f * temperature + .6f * sun + 1.5f * rain) / Rates.MeltSeconds : 0;

    /// <summary>
    /// How much snow has settled or melted in open air since tick zero, in full covers. Both make a track in the snow
    /// shallower: new snow fills it, and melting takes the snow around it.
    /// </summary>
    internal double SnowRenewed(int tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        lock (_renewed)
        {
            int index = Math.Min(tick / Checkpoint, _renewed.Count - 1);
            var (start, sum) = _snowCursor;
            if (start > tick || start < index * Checkpoint) (start, sum) = (index * Checkpoint, _renewed[index]);
            for (int t = start; t < tick; t++)
            {
                var (left, right, share) = Span(t);
                ref readonly var a = ref _keys[left];
                ref readonly var b = ref _keys[right];
                float temperature = Lerp(a.Temperature, b.Temperature, share);
                sum += (double)Dt * (Settle(temperature, Lerp(a.Snow, b.Snow, share))
                    + Melt(temperature, Lerp(a.Sun, b.Sun, share), Lerp(a.Rain, b.Rain, share)));
                if ((t + 1) % Checkpoint == 0 && (t + 1) / Checkpoint == _renewed.Count) _renewed.Add(sum);
            }
            _snowCursor = (tick, sum);
            return sum;
        }
    }

    /// <summary>One fixed step of the surface model under the given conditions.</summary>
    public WeatherSurfaces Step(WeatherSurfaces s, WeatherConditions c)
    {
        var r = Rates;
        float wind = c.Wind.Length();
        float warm = MathF.Max(c.Temperature, 0);
        // Evaporation grows with sun, wind and warmth. Cold air dries slowly. Falling rain stops it.
        float evaporation = (.25f + .75f * c.Sun) * (1 + .05f * wind) * (c.Temperature > 0 ? 1 + .03f * warm : .4f)
            / r.DrySeconds * (1 - c.Rain);
        float shade = .25f * (1 + .05f * wind) * (c.Temperature > 0 ? 1 + .03f * warm : .4f) / r.DrySeconds * (1 - c.Rain);
        float driven = r.Shelter * MathF.Min(wind / 10, 1);
        // Snow settles below 1 degree and melts above 0. Sun and rain speed melting in open air.
        float settle = Settle(c.Temperature, c.Snow);
        float melt = Melt(c.Temperature, c.Sun, c.Rain);
        float coveredMelt = c.Temperature > 0 ? .2f * warm / r.MeltSeconds : 0;

        float snow = Clamp(s.Snow + Dt * (settle - melt * (s.Snow > 0 ? 1 : 0)));
        float meltWater = s.Snow > 0 ? MathF.Min(melt * Dt, s.Snow) : 0;
        float wetness = Clamp(s.Wetness + Dt * c.Rain * (1 - s.Wetness) / r.WetSeconds + 4 * meltWater * (1 - s.Wetness)
            - Dt * evaporation * s.Wetness);
        float soaked = Smooth(.7f, 1, wetness);
        float puddles = Clamp(s.Puddles + Dt * c.Rain * soaked / r.PuddleSeconds + 2 * meltWater
            - Dt * (.25f + .75f * c.Sun) * (1 - c.Rain) * (c.Temperature > 0 ? 1 : .3f) / r.DrainSeconds);

        float coveredSnow = Clamp(s.ShelteredSnow + Dt * (settle * driven - coveredMelt * (s.ShelteredSnow > 0 ? 1 : 0)));
        float coveredMeltWater = s.ShelteredSnow > 0 ? MathF.Min(coveredMelt * Dt, s.ShelteredSnow) : 0;
        float coveredWet = Clamp(s.ShelteredWetness + Dt * c.Rain * driven * (1 - s.ShelteredWetness) / r.WetSeconds
            + 4 * coveredMeltWater * (1 - s.ShelteredWetness) - Dt * shade * s.ShelteredWetness);
        return new(wetness, puddles, snow, coveredWet, coveredSnow);
    }

    /// <summary>Lightning strikes and thunder arrivals in the ticks (from, to], in tick order.</summary>
    public void Events(int from, int to, List<WeatherEvent> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (to <= from || to < 0) return;
        int start = output.Count;
        long first = Math.Max(0, ((long)from - ThunderTicks) / StrikeWindow - 1), last = to / StrikeWindow;
        for (long w = first; w <= last; w++)
        {
            if (Strike(w) is not { } strike) continue;
            if (strike.Tick > from && strike.Tick <= to) output.Add(strike);
            long arrival = (long)strike.Tick + (int)MathF.Round(strike.Distance / SoundSpeed * TicksPerSecond);
            if (arrival > from && arrival <= to)
                output.Add(strike with { Tick = (int)arrival, Kind = WeatherEventKind.Thunder });
        }
        if (output.Count - start > 1) output.Sort(start, output.Count - start, EventOrder);
    }

    /// <summary>Events on exactly one tick.</summary>
    public List<WeatherEvent> Events(int tick)
    {
        var list = new List<WeatherEvent>();
        Events(tick - 1, tick, list);
        return list;
    }

    /// <summary>The strike drawn for one window, if any. Thunderstorm strength at the window's start sets the odds.</summary>
    public WeatherEvent? Strike(long window)
    {
        if (window < 0 || window > int.MaxValue / StrikeWindow) return null;
        int start = (int)window * StrikeWindow;
        var (index, next, t) = Span(start);
        ref readonly var a = ref _keys[index];
        ref readonly var b = ref _keys[next];
        float storm = Lerp(a.Storm, b.Storm, t);
        uint w = (uint)window;
        if (storm <= 0 || Hash(1, w) >= storm * StrikeRate * StrikeWindow / TicksPerSecond) return null;
        int offset = (int)(Hash(2, w) * StrikeWindow);
        if (offset > int.MaxValue - start) return null;
        int tick = start + offset;
        float distance = NearestStrike + (FarthestStrike - NearestStrike) * Hash(3, w) * Hash(3, w);
        float azimuth = 2 * MathF.PI * Hash(4, w), elevation = .15f + .5f * Hash(5, w);
        var direction = Vector3.Normalize(new(MathF.Cos(azimuth), elevation, MathF.Sin(azimuth)));
        float strength = (.6f + .4f * Hash(6, w)) / (1 + distance / 1500);
        return new(tick, WeatherEventKind.Lightning, window, direction, distance, strength);
    }

    /// <summary>Linear flash brightness at a tick: each strike flickers in three pulses over FlashTicks.</summary>
    public float Flash(int tick)
    {
        float sum = 0;
        for (long w = Math.Max(0, (tick - FlashTicks) / StrikeWindow - 1); w <= tick / StrikeWindow; w++)
        {
            if (Strike(w) is not { } s) continue;
            int d = tick - s.Tick;
            if (d < 0 || d >= FlashTicks) continue;
            sum += 1.5f * s.Strength * Glow(d);
        }
        return sum;
    }

    /// <summary>
    /// How bright a strike glows some ticks after it began, from 0 to 1: a flash and two weaker ones through the same
    /// channel, over 24 ticks.
    /// </summary>
    public static float Glow(double age) => !(age >= 0 && age < FlashTicks) ? 0 : (float)(Math.Exp(-age / 1.5)
        + (age >= 5 ? .7 * Math.Exp(-(age - 5) / 2) : 0) + (age >= 11 ? .45 * Math.Exp(-(age - 11) / 3) : 0));

    /// <summary>Scene weather for a tick: falling precipitation, surface state, wind and flash.</summary>
    public Weather Render(int tick, WeatherShelter[]? shelters = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        var span = Span(tick);
        var c = Conditions(tick, Vector3.Zero, span);
        var s = Surfaces(tick);
        var (index, next, t) = span;
        ref readonly var a = ref _keys[index];
        ref readonly var b = ref _keys[next];
        return new Weather
        {
            Rain = c.Rain, Snow = c.Snow, Wind = c.Wind, SteadyWind = Vector2.Lerp(a.Wind, b.Wind, t), Lightning = Flash(tick),
            Wetness = s.Wetness, Puddles = s.Puddles, SnowCover = s.Snow,
            ShelteredWetness = s.ShelteredWetness, ShelteredSnow = s.ShelteredSnow,
            Shelters = shelters ?? []
        };
    }

    /// <summary>
    /// The layer of clouds at a tick, which may lie between two ticks when drawing: carried by the mean wind since tick
    /// zero, so that a change of wind bends their path. <paramref name="aloft"/> scales the wind near the ground to that
    /// at the height of the clouds. Its cover and growth come from <see cref="CloudLayer.Under"/>, which
    /// <see cref="DaySky.Frame.Apply"/> calls.
    /// </summary>
    public CloudLayer Clouds(double tick, CloudLayer layer, float aloft = 2)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (!(tick >= 0 && tick <= int.MaxValue)) throw new ArgumentOutOfRangeException(nameof(tick));
        var (index, next, t) = Span(tick);
        ref readonly var a = ref _keys[index];
        ref readonly var b = ref _keys[next];
        var velocity = Lerp(a.Wind, b.Wind, t);
        var (x, z) = Blown(tick, index, velocity);
        return layer with { Wind = velocity * aloft, Travel = new((float)(x * aloft), (float)(z * aloft)) };
    }

    private (int Index, int Next, float T) Span(double tick)
    {
        if (tick <= _keys[0].Tick) return (0, 0, 0);
        int low = 0, high = _keys.Length - 1;
        if (tick >= _keys[high].Tick) return (high, high, 0);
        while (high - low > 1)
        {
            int mid = low + (high - low) / 2;
            if (tick < _keys[mid].Tick) high = mid;
            else low = mid;
        }
        int start = _keys[low].Tick;
        return (low, high, (float)((tick - start) / (_keys[high].Tick - start)));
    }

    // A 32-bit integer hash of the seed, a stream and a counter, mapped to [0, 1).
    private float Hash(uint stream, uint n)
    {
        uint h = _seed * 0x9E3779B1u ^ stream * 0x85EBCA77u ^ n * 0xC2B2AE3Du;
        h ^= h >> 16;
        h *= 0x7FEB352Du;
        h ^= h >> 15;
        h *= 0x846CA68Bu;
        h ^= h >> 16;
        return (h >> 8) / 16777216f;
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    // Vector2.Lerp may fuse its steps, which rounds differently on another platform.
    private static Vector2 Lerp(Vector2 a, Vector2 b, float t) => new(Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t));
    private static float Clamp(float v) => Math.Clamp(v, 0, 1);
    private static float Smooth(float a, float b, float x) => WeatherShelter.SmoothStep(a, b, x);
}
