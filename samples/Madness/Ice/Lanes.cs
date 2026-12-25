using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// The ways through the pressure ridges of chapter 2. Three times the way forks. In one arm the wind blows, and it has swept the snow off the hard ice. In the other the
/// air stands still, and there the snow lies as deep as the dogs' chests. Whoever watches where the snow smokes finds the way.
/// </summary>
internal static class Lanes
{
    /// <summary>One arm: its points, half its width, and whether the wind goes through.</summary>
    public sealed record Arm(string Name, float Half, bool Blows, params Vector2[] Points);
    /// <summary>Where the ridges begin and end along the way.</summary>
    public const float South_ = -128, North = -462;
    /// <summary>Where new ice comes up across the way, and which way the way goes there.</summary>
    public static readonly Vector2 Birth = new(35, -312);
    public static readonly Arm[] All =
    [
        new("in", 4.6f, true, new(12, -112), new(13, -138), new(8, -166)),
        new("west-1", 3.7f, true, new(8, -166), new(-12, -182), new(-23, -206), new(-19, -232), new(3, -256)),
        new("east-1", 3.3f, false, new(8, -166), new(27, -180), new(36, -204), new(27, -234), new(3, -256)),
        new("east-2", 4.0f, true, new(3, -256), new(24, -270), new(35, -294), new(35, -326), new(25, -350), new(6, -364)),
        new("across", 3.0f, false, new(33, -297), new(10, -311), new(-20, -304)),
        new("west-2", 3.4f, false, new(3, -256), new(-15, -276), new(-23, -304), new(-17, -338), new(6, -364)),
        new("west-3", 3.6f, true, new(6, -364), new(-14, -380), new(-19, -404), new(-6, -428), new(14, -446)),
        new("east-3", 3.3f, false, new(6, -364), new(26, -382), new(31, -408), new(24, -432), new(14, -446)),
        new("out", 4.6f, true, new(14, -446), new(20, -466), new(28, -486)),
    ];

    /// <summary>The nearest arm: metres to its rim, less than nothing inside it, how far along it in points, and which one.</summary>
    public static (float Off, float Along, int Arm) Find(float x, float z)
    {
        var best = (Off: 999f, Along: 0f, Arm: 0); for (int a = 0; a < All.Length; a++)
        {
            var p = All[a].Points; for (int i = 1; i < p.Length; i++)
            {
                float dx = p[i].X - p[i - 1].X, dz = p[i].Y - p[i - 1].Y, t = Math.Clamp(((x - p[i - 1].X) * dx + (z - p[i - 1].Y) * dz) / (dx * dx + dz * dz), 0, 1), ex = p[i - 1].X + dx * t - x, ez = p[i - 1].Y + dz * t - z, off = MathF.Sqrt(ex * ex + ez * ez) - All[a].Half; if (off < best.Off) best = (off, i - 1 + t, a);
            }
        }
        return best;
    }
    private static float Field(float x, float z) => South.Smooth(South_ + 6, South_ - 3, z) * South.Smooth(North - 6, North + 3, z) * South.Smooth(280, 200, MathF.Abs(x));
    /// <summary>How high the broken ice lies over the snow, in metres.</summary>
    public static float Rise(float x, float z)
    {
        float field = z is > South_ + 8 or < North - 8 ? 0 : Field(x, z); if (field <= 0) return 0; var (off, _, _) = Find(x, z); if (off < .2f) return 0; float heap = 2.9f + 2.2f * SeededNoise.Fractal(new Vector2(x / 19, z / 13), 3, 951) + .7f * SeededNoise.Fractal(new Vector2(x, z) / 4, 2, 952); return field * MathF.Max(.8f, heap) * South.Smooth(.2f, 3.4f, off);
    }
    /// <summary>How deep the snow is for dogs and runners: 0 where the wind sweeps, up to 1 where the air stands still.</summary>
    public static float Soft(Vector3 at)
    {
        if (at.Z is > South_ or < North) return .12f; var (off, along, arm) = Find(at.X, at.Z); if (off > 1.5f) return 1; if (All[arm].Blows) return 0; float last = All[arm].Points.Length - 1; return .85f * South.Smooth(.10f, .55f, along) * South.Smooth(last - .05f, last - .5f, along);
    }
}
