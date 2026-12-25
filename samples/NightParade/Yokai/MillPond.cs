using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>The pond behind the mill: a round basin with a shelf of mud, and its water, which can rise.</summary>
internal static class MillPond
{
    public const float Wide = 8.5f, Level = 10.7f, Flood = .40f;
    public static readonly Vector3 Middle = new(-262 - 11, Level, -416 - 10);

    /// <summary>Around the basin lies a flat yard of mud, and around that a low dam. So far the flood can go.</summary>
    public const float Yard = 16;

    /// <summary>The land with the pond dug into it. The island asks for it.</summary>
    public static float Dig(float x, float z, float land)
    {
        float far = Far(Middle, new(x, 0, z)); if (far > Yard + 12) return far < 44 ? DryBed.Dig(x, z, land) : land; float rough = SeededNoise.Value(new Vector2(x / 4.5f, z / 4.5f), 77) - .5f, fine = SeededNoise.Value(new Vector2(x / 1.7f, z / 1.7f), 78) - .5f, off = far + rough * 2.4f;
        float mud = Level + .20f + .12f * rough + .07f * fine; if (off < Wide) return mud - 1.25f * Easing.Smooth(Math.Clamp((Wide - off) / 5, 0, 1));
        return Mix(Mix(mud, Level + .58f, Easing.Smooth(Math.Clamp((far - Yard) / 2, 0, 1))), land, Easing.Smooth(Math.Clamp((far - Yard - 2) / 9, 0, 1)));
    }
    /// <summary>How deep the water is at a point, when the pond has risen by so much.</summary>
    public static float Depth(Vector3 p, float risen) => Far(p, Middle) > Yard + 2 ? 0 : Math.Max(0, Level + risen - Ground.Height(p.X, p.Z));
}
