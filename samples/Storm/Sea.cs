using System.Numerics;

namespace MantisProject;

/// <summary>
/// A single wall of water. It runs along Way with its crest at Crest from the origin and its middle at Middle to the
/// side, and it dies away over Length before and behind and over Width to both sides.
/// </summary>
public readonly record struct Rogue(Vector2 Way, float Wavelength, float Height, float Crest, float Middle, float Length, float Width)
{
    public float Speed => MathF.Sqrt(Sea.Gravity * Wavelength / Sea.Turn);
    public Rogue After(float seconds) => this with { Crest = Crest + Speed * seconds };
    public Vector4 Shape => Height <= 0 ? new(1, 0, 1, 0) : new(Way, Sea.Turn / Wavelength, Height);
    public Vector4 Where => Height <= 0 ? default : new(Crest, Middle, 1 / (Length * Length), 1 / (Width * Width));
}

/// <summary>What the sea is doing at one moment. Waves are as high as Strength says, and Lee is the share of them that gets behind the breakwaters.</summary>
public readonly record struct SeaState(float Time, float Strength, float Lee, Rogue First, Rogue Second);

/// <summary>
/// The long waves, as Art/swell.glsl draws them. The ship floats on these numbers, so the bow goes under where the
/// picture shows it. Sines are polynomials, and every host computes the same sea.
/// </summary>
public static class Sea
{
    public const float Gravity = 9.81f, Turn = 6.2831853f;
    /// <summary>The breakwaters keep the waves out over this stretch of the map, down to this share.</summary>
    public const float ShelterFrom = 4010, ShelterTo = 4350, Sheltered = .045f;

    /// <summary>Wave vector, amplitude and phase.</summary>
    public static readonly Vector4[] Waves =
    [
// waves
    new(-0.018461f, -0.002979f, 2.500f, 6.1633f), new(-0.021121f, 0.002119f, 3.600f, 1.2850f), new(-0.024349f, -0.000487f, 3.900f, 3.4792f), new(-0.027132f, 0.006067f, 3.000f, 3.0387f),
    new(0.010774f, -0.028694f, 1.800f, 2.2197f), new(-0.036119f, 0.012777f, 1.500f, 3.7171f), new(-0.046585f, 0.005331f, 1.150f, 1.4784f), new(-0.057104f, -0.001345f, 0.950f, 5.0404f),
    new(-0.066406f, 0.021542f, 0.780f, 5.4496f), new(-0.067357f, -0.053584f, 0.630f, 0.8090f), new(-0.033253f, 0.101170f, 0.510f, 2.9347f), new(-0.130510f, -0.010088f, 0.420f, 1.7414f),
    new(-0.137825f, 0.083425f, 0.340f, 0.5222f), new(-0.198277f, -0.021749f, 0.275f, 5.6294f), new(-0.235154f, -0.073587f, 0.225f, 2.7014f), new(-0.278899f, 0.108331f, 0.186f, 0.9280f),
    new(-0.288672f, 0.223860f, 0.152f, 4.2309f), new(-0.442921f, -0.072398f, 0.124f, 1.2706f), new(-0.547045f, -0.067200f, 0.100f, 5.6639f), new(-0.576484f, 0.352303f, 0.082f, 1.3644f)
// end
    ];

    public static Vector4 Settings(in SeaState sea) => new(sea.Strength, ShelterFrom, ShelterTo, sea.Lee);

    public static float Smooth(float from, float to, float x)
    {
        x = Math.Clamp((x - from) / (to - from), 0, 1);
        return x * x * (3 - 2 * x);
    }

    public static (float Sin, float Cos) SinCos(float x) => (Sin(x), Sin(x + Turn / 4));
    public static float Cos(float x) => Sin(x + Turn / 4);

    public static float Sin(float x)
    {
        x -= Turn * MathF.Floor(x / Turn + .5f);
        // Fold into a quarter turn, where the series is off by less than four millionths.
        if (x > Turn / 4) x = Turn / 2 - x;
        else if (x < -Turn / 4) x = -Turn / 2 - x;
        float s = x * x;
        return x * (1 + s * (-1 / 6f + s * (1 / 120f + s * (-1 / 5040f + s * (1 / 362880f)))));
    }

    /// <summary>The angle of a direction, from the same divisions on every host. It is off by less than a thousandth.</summary>
    public static float Angle(float y, float x)
    {
        float a = MathF.Abs(x), b = MathF.Abs(y), high = MathF.Max(a, b);
        if (high < 1e-9f) return 0;
        float q = MathF.Min(a, b) / high, s = q * q;
        float r = q * (.99997726f + s * (-.3326235f + s * (.1935435f + s * (-.1164329f + s * (.0526533f - s * .0118188f)))));
        if (b > a) r = Turn / 4 - r;
        if (x < 0) r = Turn / 2 - r;
        return y < 0 ? -r : r;
    }

    /// <summary>The same angle between minus and plus half a turn.</summary>
    public static float Wrap(float angle) => angle - Turn * MathF.Floor(angle / Turn + .5f);

    /// <summary>Where the water that rests at a point is now, relative to that point.</summary>
    public static Vector3 Displacement(Vector2 at, in SeaState sea)
    {
        float calm = sea.Strength * float.Lerp(1, sea.Lee, Smooth(ShelterFrom, ShelterTo, at.X));
        Vector3 moved = default;
        foreach (var wave in Waves)
        {
            float k = MathF.Sqrt(wave.X * wave.X + wave.Y * wave.Y), a = wave.Z * calm;
            var (s, c) = SinCos(wave.X * at.X + wave.Y * at.Y - MathF.Sqrt(Gravity * k) * sea.Time + wave.W);
            moved += new Vector3(-wave.X / k * a * s, a * c, -wave.Y / k * a * s);
        }
        return moved + Wall(sea.First, at, calm) + Wall(sea.Second, at, calm);
    }

    private static Vector3 Wall(in Rogue wall, Vector2 at, float calm)
    {
        if (wall.Height <= 0) return default;
        float along = Vector2.Dot(wall.Way, at) - wall.Crest, across = wall.Way.X * at.Y - wall.Way.Y * at.X - wall.Middle;
        float a = wall.Height * calm * Fade(across / wall.Width) * Fade(along / wall.Length);
        var (s, c) = SinCos(Turn / wall.Wavelength * along);
        return new(-wall.Way.X * a * s, a * c, -wall.Way.Y * a * s);
    }

    /// <summary>exp(-x²) from products and one division, the same on every host.</summary>
    private static float Fade(float x)
    {
        x = MathF.Min(x * x, 30) / 32;
        float e = 1 + x * (1 + x * (.5f + x * (1 / 6f + x * (1 / 24f))));
        for (int i = 0; i < 5; i++) e *= e;
        return 1 / e;
    }

    /// <summary>The height of the surface above a place. The water there has come from the side, so search for it.</summary>
    public static float Height(Vector2 at, in SeaState sea)
    {
        var from = at;
        for (int i = 0; ; i++)
        {
            var moved = Displacement(from, sea);
            if (i == 3) return moved.Y;
            from = at - new Vector2(moved.X, moved.Z);
        }
    }
}
