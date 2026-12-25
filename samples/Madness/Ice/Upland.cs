using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>Where everything lies in chapter 2, in metres. North is -Z. The plateau lies at sixty metres, and one great crack runs across it from west to east.</summary>
internal static class Upland
{
    public const float High = 60;
    /// <summary>Where the bridge of snow crosses the crack.</summary>
    public static readonly Vector2 Bridge = new(30, -520);

    private static float Smooth(float a, float b, float x) => South.Smooth(a, b, x);

    // ---- The crack

    /// <summary>Where the middle of the crack is on Z. It is straight around the bridge, and wanders off to both sides.</summary>
    public static float Middle(float x) { float off = MathF.Abs(x - 32); return Bridge.Y + Smooth(16, 44, off) * (9 * SeededNoise.Gradient(x / 41, 821) + 3 * SeededNoise.Gradient(x / 13, 822)); }
    /// <summary>Half its width at the rim. It closes a hundred and fifty metres to each side.</summary>
    public static float Half(float x) { float off = MathF.Abs(x - 32); return 3.4f * Smooth(150, 70, off) * (1 + Smooth(14, 30, off) * .35f * SeededNoise.Gradient(x / 11, 823)); }

    /// <summary>Where Pabodie drills. The snow is trodden flat around it.</summary>
    public static readonly Vector2 Bore = new(0, -14);
    /// <summary>Metres around the bore in which the ground is no part of the land, but of <see cref="Derrick"/>, because a charge opens it.</summary>
    public const float Pit = 7.9f;

    // ---- The land

    /// <summary>The snow as if there were no crack: long waves, and ridges on the way that the pressure of the ice pushed up.</summary>
    public static float Snow(float x, float z)
    {
        float off = MathF.Abs(z - Bridge.Y), calm = Smooth(18, 60, off), waves = 1.6f * SeededNoise.Fractal(new Vector2(x, z) / 60, 3, 831), fold = SeededNoise.Fractal(new Vector2(x / 70, z / 26), 3, 832), flat = Smooth(8.5f, 17, Vector2.Distance(new(x, z), Bore)), ridge = MathF.Pow(1 - MathF.Min(1, MathF.Abs(fold) * 5), 2);
        return High + .16f * flat * SeededNoise.Fractal(new Vector2(x, z) / 7, 2, 833) + flat * calm * (waves + 1.6f * ridge * Smooth(-540, -600, z) * Smooth(-850, -800, z)) + Lanes.Rise(x, z);
    }
    /// <summary>A place on the snow.</summary>
    public static Vector3 Way(float x, float z) => new(x, Snow(x, z), z);
    /// <summary>The ground as physics has it. Under the crack it falls away, a little behind the rim, and <see cref="Chasm"/> covers the gap. Below the bore it is a soft bowl, because the land is drawn as a curve through its points and swells beside a sudden drop.</summary>
    public static float Height(float x, float z) { float bore = Vector2.Distance(new(x, z), Bore); if (bore < 6.4f) return High - 4.2f * (1 - Smooth(0, 6.4f, bore)); float half = Half(x); return half > .4f && MathF.Abs(z - Middle(x)) < half + 4 ? High - 90 : Snow(x, z); }
}
