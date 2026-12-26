using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// What one sees on a hill from the road: bushes that stand together where one of them has made it, and tussocks as high as a knee. Grass ends some steps from the eye,
/// and these go on where it ends. They come from their place alone and stop nobody.
/// </summary>
internal static class Slopes
{
    private static float Smooth(float a, float b, float at) => Easing.Smooth((at - a) / (b - a));
    private static float Patch(Vector3 p, float size, uint seed) => .5f + .65f * SeededNoise.Fractal(new Vector2(p.X, p.Z) / size, 3, seed);

    /// <summary>How thick bushes stand. One group is some ten metres wide, and between two of them is nothing.</summary>
    public static float Bushes(Vector3 p, float slope) => slope > 1.3f || Isle.At(p) == Region.Dark ? 0 : Smooth(.57f, .66f, Patch(p, 24, 201)) * (.35f + .65f * Smooth(.05f, .35f, slope));
    public static float Tussocks(Vector3 p, float slope) => slope > 1.2f ? 0 : Smooth(.36f, .60f, Patch(p, 13, 203)) * (Isle.At(p) == Region.Dark ? .25f : 1);

    public static Vector3 Leaves(ScatterPoint p)
    {
        float group = Patch(p.Position, 24, 205), light = .75f + .5f * p.Rank; var (a, b) = Isle.At(p.Position) switch
        {
            Region.Red => (new Vector3(.21f, .20f, .055f), new Vector3(.46f, .17f, .045f)), Region.Rain => (new(.075f, .125f, .045f), new(.15f, .17f, .06f)),
            Region.White => (new(.13f, .20f, .055f), new(.24f, .27f, .09f)), _ => (new(.16f, .125f, .085f), new(.21f, .18f, .13f))
        };
        return Vector3.Lerp(a, b, Smooth(.35f, .65f, group * .7f + .3f * p.Rank)) * light;
    }
    public static Vector3 Blades(ScatterPoint p)
    {
        float dry = Smooth(.35f, .65f, Patch(p.Position, 40, 207) * .75f + .25f * p.Rank); var (a, b) = Isle.At(p.Position) switch
        {
            Region.Red => (new Vector3(.25f, .22f, .075f), new Vector3(.50f, .36f, .15f)), Region.Rain => (new(.10f, .155f, .05f), new(.20f, .22f, .08f)),
            Region.White => (new(.17f, .24f, .08f), new(.29f, .32f, .115f)), _ => (new(.27f, .23f, .15f), new(.42f, .36f, .25f))
        };
        return Vector3.Lerp(a, b, dry) * (.75f + .45f * p.Rank);
    }

    /// <summary>A bush of a metre and a half: boughs that all start low and lean out, so close that one sees no wood.</summary>
    public static Mesh Bush(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var bough = new Vector4(.012f, .488f, .5155f, .9925f); var shape = new Shape(); var dice = new Dice(211); int many = level switch { 0 => 26, 1 => 13, _ => 5 }; float large = level switch { 0 => 1, 1 => 1.38f, _ => 2.25f };
        for (int k = 0; k < many; k++)
        {
            float t = (k + .5f) / many, a = k * 2.39996f + .5f * dice.Around(), lift = float.Lerp(.15f, 1.25f, t) + .15f * dice.Around(), l = dice.Between(.55f, .85f) * large; var outward = new Vector3(Cos(a), 0, Sin(a)); var way = Vector3.Normalize(outward * Cos(lift) + new Vector3(0, Sin(lift), 0));
            var root = outward * (.30f + .22f * (1 - t)) + new Vector3(0, .10f + .50f * t, 0); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); float roll = .9f * dice.Around(), tone = dice.Between(.70f, 1.1f);
            Cedar.Card(shape, root - way * .2f * l, way, side * Cos(roll) + Vector3.Cross(side, way) * Sin(roll), l, bough, 1, .10f * l, p => (Vector3.Normalize(new(p.X, .35f + p.Y * .7f, p.Z)), Math.Clamp(.22f + .55f * p.Y + .25f * new Vector2(p.X, p.Z).Length(), .2f, 1) * tone));
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>A tussock: old straw that hangs over all round, and what has grown this year upright in it.</summary>
    public static Mesh Tussock(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(223); int many = level switch { 0 => 22, 1 => 12, _ => 5 }, bits = level == 0 ? 2 : 1; float wide = level switch { 0 => .017f, 1 => .042f, _ => .085f };
        for (int k = 0; k < many; k++)
        {
            float a = k * 2.39996f + .4f * dice.Around(), t = (k + .5f) / many, lean = float.Lerp(.15f, 1.05f, t), l = dice.Between(.50f, .85f); var outward = new Vector3(Cos(a), 0, Sin(a));
            Undergrowth.Straw(shape, outward * (.05f + .16f * t) - new Vector3(0, .04f, 0), Vector3.Normalize(outward * Sin(lean) + new Vector3(0, Cos(lean), 0)), l, wide, level == 2 ? .1f : .55f, bits, new Vector4(new Vector3(.62f + .4f * dice.Next()), 1), .15f, Vector3.Normalize(outward * .45f + Vector3.UnitY));
        }
        return shape.Done(leaf, maps);
    }

    // ---------------------------------------------------------------- where the ground has broken

    private static float One(float t) => Easing.Smooth(Math.Clamp(t, 0, 1));

    /// <summary>
    /// A hill that is steep enough does not bend, it breaks: benches where one can stand, and between them faces as high as a man. Each is some steps long and ends where the next begins higher or lower. That happens in some places and not in others, so there is always a way up.
    /// </summary>
    /// <param name="bare">The land without it.</param>
    public static float Break(float x, float z, float h, Func<float, float, float> bare, Func<Vector3, float> road)
    {
        if (h < Isle.Sea + 5 || x is > -160 and < 190 && z is > -400 and < 160) return h; float some = SeededNoise.Value(new Vector2(x / 88, z / 88), 209), much = One((some - .44f) / .13f) * One((SeededNoise.Value(new Vector2(x / 27, z / 27), 219) - .44f) / .16f); if (much <= 0) return h;
        var p = new Vector3(x, 0, z); much *= One((road(p) - 20) / 16); if (much <= 0) return h;
        foreach (var place in Isle.Places) { float far = Exact.Far(p, place.At with { Y = 0 }) - place.Radius; if (far < 45) much *= One((far - 22) / 23); if (much <= 0) return h; }
        float dx = (bare(x + 3, z) - h) / 3, dz = (bare(x, z + 3) - h) / 3, slope = Sqrt(dx * dx + dz * dz); much *= One((slope - .32f) / .22f); if (much <= 0) return h;
        const float step = 2.7f; float q = h / step + 3.4f * (SeededNoise.Value(new Vector2(x / 41, z / 41), 213) - .5f) + 1.3f * (SeededNoise.Value(new Vector2(x / 15, z / 15), 223) - .5f) + .45f * (SeededNoise.Value(new Vector2(x / 7, z / 7), 215) - .5f), low = Floor(q), t = q - low; much *= One((SeededNoise.Value(new Vector2(x / 19 + low * 5.7f, z / 19 + low * 3.1f), 221) - .40f) / .22f); return h + (One((t - .52f) / .38f) - t) * step * much;
    }
}
