using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The drowned valley of Amagaura: the sea reaches into the land between steep hills, so its water lies still while there are waves outside. Fishers live at its head,
/// where the shore is flat. The land asks <see cref="Dig"/> after it has made its hills.
/// </summary>
internal static class Bay
{
    /// <summary>The middle of the village, and the way out to sea from there.</summary>
    public static readonly Vector3 Village = new(-282, 0, 577), Out = new(.55f, 0, .8351647f);
    /// <summary>From the middle of the village to the edge of the water.</summary>
    public const float Shore = 22;

    // The middle of the water and half its width, from the beach to the open sea. It bends, so that one never sees the horizon from the village.
    private static readonly (float X, float Z, float Wide)[] Way = [(-247.9f, 628.8f, 40), (-200, 688, 58), (-138, 748, 50), (-78, 812, 36), (0, 880, 62), (100, 970, 130)];

    /// <summary>Metres from the edge of the water, less than zero in the bay. Far away it only says that it is far.</summary>
    public static float Off(float x, float z)
    {
        if (x < -470 || z < 440 || x > 420 || z > 1290) return 999;
        var p = new Vector3(x, 0, z); float best = 999;
        for (int i = 0; i + 1 < Way.Length; i++)
        {
            Vector3 a = new(Way[i].X, 0, Way[i].Z), b = new(Way[i + 1].X, 0, Way[i + 1].Z); var d = b - a; float t = Math.Clamp(((x - a.X) * d.X + (z - a.Z) * d.Z) / (d.X * d.X + d.Z * d.Z), 0, 1);
            best = MathF.Min(best, Far(p, a + Scale(d, t)) - Mix(Way[i].Wide, Way[i + 1].Wide, t));
        }
        // Capes and small coves, but none at the beach.
        float wild = 1 - At(x, z); return best + wild * ((SeededNoise.Value(new Vector2(x / 38, z / 38), 61) - .5f) * 34 + (SeededNoise.Value(new Vector2(x / 13, z / 13), 62) - .5f) * 9);
    }

    /// <summary>How much a point belongs to the flat shore of the village, from 0 to 1.</summary>
    public static float At(float x, float z) => 1 - Easing.Smooth((Far(new(x, 0, z), Village) - 62) / 50);

    /// <summary>Metres from the trodden earth where people work: in and before the two huts of the salt pans, and before the umbrella maker's. The bottom of the drowned temple is mud.</summary>
    public static float Trodden(float x, float z)
    {
        if (Coast.Sunken.Near(new(x, 0, z))) return Coast.Sunken.Mud(x, z);
        if (MathF.Abs(x + 430) < 26 && MathF.Abs(z - 530) < 26) return MathF.Max(0, MathF.Max(MathF.Abs(x + 430) - 9.8f + .10f * (z - 530), MathF.Max(521 - z, z - 541)));
        x -= -226; z -= 566; if (MathF.Abs(x) > 24 || MathF.Abs(z) > 24) return 99; float along = .9798f * x + .2f * z, out_ = -.2f * x + .9798f * z;
        float huts = MathF.Max(MathF.Abs(MathF.Abs(along) - 4.6f) - 2.5f, MathF.Max(-10.9f - out_, out_ + 4.5f)), lane = MathF.Max(MathF.Abs(along) - 4.6f, MathF.Max(-7.2f - out_, out_ + 4.5f)), front = MathF.Max(MathF.Abs(along) - 7.4f, MathF.Max(4.9f - out_, out_ - 6.9f)); return MathF.Max(0, MathF.Min(huts, MathF.Min(lane, front)));
    }

    /// <summary>The summer meadows of the coast are never one green: straw on the dry humps, dark fern in the hollows, pale beds of clover, and bare earth where it is steep and rain has run.</summary>
    public static Vector3 Grown(Vector3 p, Vector3 n, Vector3 green, float summer)
    {
        if (summer <= 0) return green; float N(float size, uint own) => SeededNoise.Value(new Vector2(p.X / size, p.Z / size), own); float wide = .6f * N(58, 1501) + .4f * N(19, 1502), mid = .6f * N(26, 1503) + .4f * N(7.5f, 1504), small = N(3.1f, 1505);
        static float Step(float a, float b, float v) => Easing.Smooth(Math.Clamp((v - a) / (b - a), 0, 1)); var c = green * (.80f + .40f * small);
        c = Vector3.Lerp(c, new Vector3(.034f, .070f, .030f) * (.8f + .5f * small), .85f * Step(.50f, .36f, wide + .12f * (small - .5f)));
        c = Vector3.Lerp(c, new Vector3(.185f, .165f, .068f) * (.75f + .5f * small), .80f * Step(.53f, .68f, wide + .16f * (small - .5f)));
        c = Vector3.Lerp(c, new Vector3(.125f, .165f, .092f), .7f * Step(.60f, .72f, mid + .10f * (small - .5f)));
        c = Vector3.Lerp(c, new Vector3(.125f, .092f, .058f), .8f * Step(.93f, .84f, n.Y + .16f * (mid - .5f)) * Step(.40f, .62f, .5f * mid + .5f * small)); return Vector3.Lerp(green, c, summer);
    }

    /// <summary>The land with the bay in it. It only ever takes away.</summary>
    public static float Dig(float x, float z, float high)
    {
        float off = Off(x, z); if (off > 150) return high;
        float beach = off < 0 ? MathF.Max(-6.5f, .13f * off) : MathF.Min(.16f * off, 2.2f + .03f * (off - 14)) + .30f * MathF.Max(0, off - 62);
        float cliff = off < 0 ? MathF.Max(-9, .40f * off) : .62f * off + 2.4f * Easing.Smooth(off / 5);
        float most = Isle.Sea + Mix(cliff, beach, At(x, z)), over = high - most;
        // Where the two meet there is no corner.
        return over <= -1 ? high : over >= 1 ? most : MathF.Min(high, most) - .25f * (1 - MathF.Abs(over)) * (1 - MathF.Abs(over));
    }
}
