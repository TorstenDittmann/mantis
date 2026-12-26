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

    /// <summary>The low knoll with the post for the horses. When the yard is under water, it is the only dry place on that side.</summary>
    public static readonly Vector3 Knoll = new(Middle.X + 1.5f, 0, Middle.Z - 12.6f);
    /// <summary>The land with the pond dug into it. The island asks for it.</summary>
    public static float Dig(float x, float z, float land)
    {
        float far = Far(Middle, new(x, 0, z)); if (far > Yard + 12) return far < 44 ? DryBed.Dig(x, z, land) : land; float rough = SeededNoise.Value(new Vector2(x / 4.5f, z / 4.5f), 77) - .5f, fine = SeededNoise.Value(new Vector2(x / 1.7f, z / 1.7f), 78) - .5f, off = far + rough * 2.4f;
        float mud = Level + .20f + .12f * rough + .07f * fine + .46f * Easing.Smooth(Math.Clamp(1.35f - Far(Knoll, new(x, 0, z)) / 2.4f, 0, 1)); if (off < Wide) return Math.Min(mud - 1.25f * Easing.Smooth(Math.Clamp((Wide - off) / 5, 0, 1)), Pit(x, z));
        return Mix(Mix(mud, Level + .58f, Easing.Smooth(Math.Clamp((far - Yard) / 2, 0, 1))), land, Easing.Smooth(Math.Clamp((far - Yard - 2) / 9, 0, 1)));
    }
    /// <summary>Before the hole in the bank the bed is deeper, and it ends there as at a wall. See <see cref="UnderDam"/>.</summary>
    private static float Pit(float x, float z) { var q = UnderDam.In(new(x, 0, z)); float wide = MathF.Abs(q.Z), near = (3.0f - q.X) / 1.2f, far = (q.X - 6.4f) / .8f, side = (wide - 1.1f) / 1.1f; return Level - 1.62f + 2.4f * Math.Max(0, Math.Max(near, Math.Max(far, side))); }
    /// <summary>How deep the water is at a point, when the pond has risen by so much.</summary>
    public static float Depth(Vector3 p, float risen) => Far(p, Middle) > Yard + 2 ? 0 : Math.Max(0, Level + risen - Ground.Height(p.X, p.Z));
}
