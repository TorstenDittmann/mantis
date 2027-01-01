using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// One wind for a whole scene: a mean velocity and gusts that travel over the ground with it. Every reader of the
/// same field at the same place and time gets the same wind, so a gust crosses grass, trees, smoke and cloth in turn.
/// Vertex functions read it with windAt and windBend. See docs/wind.md.
/// </summary>
/// <remarks>
/// A field is a value for one moment. <c>WeatherTimeline.Wind</c> gives the one for a tick, and <see cref="Steady"/>
/// one for a wind that never turns. It uses only basic arithmetic and an integer hash, so gameplay can read it in a tick.
/// </remarks>
public sealed record WindField
{
    /// <summary>The gusts repeat after this many times <see cref="GustSize"/>.</summary>
    public const int Period = 64;
    public const float MaxSpeed = 100;

    /// <summary>Mean wind on X and Z in world units per second.</summary>
    public Vector2 Velocity { get; init; }
    /// <summary>Gust strength from 0 to 1. At 1 the speed varies from half to one and a half times the mean.</summary>
    public float Gusts { get; init; }
    /// <summary>Typical distance between two gusts in world units. Keep it constant, or the gusts jump.</summary>
    public float GustSize { get; init; } = 16;
    /// <summary>How far the wind has carried the gusts since the start, on X and Z. See <see cref="Wrap"/>.</summary>
    public Vector2 Travel { get; init; }
    /// <summary>Selects the gust pattern. Only the low 24 bits count.</summary>
    public int Seed { get; init; }

    /// <summary>A wind that has kept its mean velocity for the given time.</summary>
    public static WindField Steady(Vector2 velocity, float gusts, double seconds, int seed = 0, float gustSize = 16) => new()
    {
        Velocity = velocity, Gusts = gusts, GustSize = gustSize, Seed = seed,
        Travel = Wrap(velocity.X * seconds, velocity.Y * seconds, gustSize),
    };

    /// <summary>Drop whole repeats of the pattern from a travelled distance, so that it stays precise for hours.</summary>
    public static Vector2 Wrap(double x, double z, float gustSize)
    {
        double period = Period * (double)gustSize;
        return new((float)(x - Math.Floor(x / period) * period), (float)(z - Math.Floor(z / period) * period));
    }

    /// <summary>Wind velocity at a world position, gusts included. Y is always zero.</summary>
    public Vector3 At(Vector3 position)
    {
        float speed = 1 + Gusts * (Gust(position) - .5f);
        return new(Velocity.X * speed, 0, Velocity.Y * speed);
    }

    /// <summary>The gust at a world position, from 0 in a lull to 1 at its peak.</summary>
    public float Gust(Vector3 position) => Gust(position, Travel, GustSize, Seed);

    internal static float Gust(Vector3 position, Vector2 travel, float gustSize, int seed)
    {
        // Matches mantisWindGust in src/Mantis.Graphics/Shaders/wind.glsl.
        float x = (position.X - travel.X) / gustSize, z = (position.Z - travel.Y) / gustSize;
        float n = .65f * Noise(x, z, Period - 1, seed) + .35f * Noise(2 * x + 17.25f, 2 * z + 5.75f, 2 * Period - 1, seed);
        float t = Math.Clamp((n - .2f) / .6f, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>
    /// How hard the wind loads a plant, as windBend uses it: 1 at 10 units per second, growing with the square of
    /// the speed and levelling off above it.
    /// </summary>
    public static float Load(float speed)
    {
        float x = speed * speed / 100;
        return 1.3f * x / (1 + .3f * x);
    }

    /// <summary>
    /// The farthest windBend moves a vertex with these amounts in a wind up to the given speed. Pad culling boxes with
    /// it, for example FoliageLayer.Sway. A gust reaches one and a half times the mean speed.
    /// </summary>
    public static float Reach(float trunk, float branch, float leaf, float contact, float speed)
    {
        float load = Load(speed);
        // Keeping the distance to the root can lengthen a move by up to the square root of two.
        return 1.42f * (1.02f * load * trunk + 1.5f * contact) + .95f * load * branch + 1.75f * MathF.Min(load, 1) * leaf;
    }

    /// <summary>
    /// A point of a flag without any simulation, as windFlag draws it: it streams in a wind, sinks in a lull and waves
    /// all the time. For flags that are too far away for <see cref="Cloth"/>.
    /// </summary>
    /// <param name="root">The top of the flag at its pole.</param>
    /// <param name="fly">Distance from the pole along the flag.</param>
    /// <param name="drop">Height below the top, as a negative number.</param>
    /// <param name="rate">Waves per second.</param>
    public (Vector3 Position, Vector3 Normal) Flag(Vector3 root, float fly, float drop, float rate, float seconds)
    {
        // Matches windFlag in src/Mantis.Graphics/Shaders/wind.glsl.
        float mean = MathF.Sqrt(Velocity.X * Velocity.X + Velocity.Y * Velocity.Y);
        var along = mean > 0 ? new Vector3(Velocity.X / mean, 0, Velocity.Y / mean) : Vector3.UnitX;
        var side = new Vector3(-along.Z, 0, along.X);
        float speed = mean * (1 + Gusts * (Gust(root) - .5f)), square = speed * speed;
        float lift = MathF.Max(square / (12 + square), .08f);
        var stream = RigidMath.Normalize(new Vector3(along.X * lift, lift - 1, along.Z * lift));
        float phase = .45f * fly - rate * seconds + .15f * drop + .37f * root.X + .61f * root.Z;
        phase = 2 * (phase - MathF.Floor(phase)) - 1;
        // A sine from two parabolas, and its slope.
        float wave = 4 * phase * (1 - MathF.Abs(phase)), slope = 8 * (1 - 2 * MathF.Abs(phase));
        float wide = .4f * lift * (1.4f - lift), swing = wide * fly / (1 + fly);
        var position = root + new Vector3(0, drop, 0) + RigidMath.Scale(stream, fly) + RigidMath.Scale(side, swing * wave);
        var outward = stream + RigidMath.Scale(side, wide / ((1 + fly) * (1 + fly)) * wave + swing * slope * .45f);
        var up = new Vector3(0, 1, 0) + RigidMath.Scale(side, swing * slope * .15f);
        return (position, RigidMath.Normalize(RigidMath.Cross(outward, up)));
    }

    /// <summary>Throws when a value is not finite or outside its range.</summary>
    public void Validate()
    {
        if (!float.IsFinite(Velocity.X) || !float.IsFinite(Velocity.Y) || Velocity.Length() > MaxSpeed)
            throw new ArgumentOutOfRangeException(nameof(Velocity), $"Expected a finite wind up to {MaxSpeed} units per second.");
        if (!(Gusts is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Gusts), "Expected a gust strength in [0, 1].");
        if (!(GustSize is >= .1f and <= 10000)) throw new ArgumentOutOfRangeException(nameof(GustSize), "Expected a gust size in [0.1, 10000].");
        if (!float.IsFinite(Travel.X) || !float.IsFinite(Travel.Y)) throw new ArgumentOutOfRangeException(nameof(Travel), "Expected a finite distance.");
    }

    private static float Noise(float x, float z, int mask, int seed)
    {
        float cx = MathF.Floor(x), cz = MathF.Floor(z), fx = x - cx, fz = z - cz;
        int ix = (int)cx, iz = (int)cz;
        fx = fx * fx * (3 - 2 * fx);
        fz = fz * fz * (3 - 2 * fz);
        float a = Hash(ix & mask, iz & mask, seed), b = Hash(ix + 1 & mask, iz & mask, seed);
        float c = Hash(ix & mask, iz + 1 & mask, seed), d = Hash(ix + 1 & mask, iz + 1 & mask, seed);
        float low = a + (b - a) * fx, high = c + (d - c) * fx;
        return low + (high - low) * fz;
    }

    private static float Hash(int x, int z, int seed)
    {
        uint h = (uint)(seed & 0xFFFFFF) * 0x9E3779B1u ^ (uint)x * 0x85EBCA77u ^ (uint)z * 0xC2B2AE3Du;
        h ^= h >> 16;
        h *= 0x7FEB352Du;
        h ^= h >> 15;
        h *= 0x846CA68Bu;
        h ^= h >> 16;
        return (h >> 8) / 16777216f;
    }
}
