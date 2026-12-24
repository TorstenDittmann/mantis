using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>The pond behind the mill: a round basin with a shelf of mud, and its water, which can rise.</summary>
internal static class MillPond
{
    public const float Wide = 8.5f, Level = 10.7f, Flood = .40f;
    public static readonly Vector3 Middle = new(-262 - 11, Level, -416 - 10);

    /// <summary>The land with the pond dug into it. The island asks for it.</summary>
    public static float Dig(float x, float z, float land)
    {
        float far = Far(Middle, new(x, 0, z)); if (far > Wide + 7) return land; far += (SeededNoise.Value(new Vector2(x / 4.5f, z / 4.5f), 77) - .5f) * 2.4f;
        return far > Wide ? Mix(Level + .22f, land, Easing.Smooth(Math.Clamp((far - Wide) / 6, 0, 1))) : Level + .22f - 1.25f * Easing.Smooth(Math.Clamp((Wide - far) / 5, 0, 1));
    }
    /// <summary>How deep the water is at a point, when the pond has risen by so much.</summary>
    public static float Depth(Vector3 p, float risen) => Far(p, Middle) > 26 ? 0 : Math.Max(0, Level + risen - Ground.Height(p.X, p.Z));
}
