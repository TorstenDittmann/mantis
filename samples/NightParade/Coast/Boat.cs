using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// A fishing boat of the coast: a thick bottom plank, two broad strakes on each side, a stem that rises like a horn, beams that come out through the sides, and an oar over
/// the stern. The bow looks along Z, the bottom lies at 0 in the middle, and it is 6.6 metres long.
/// </summary>
internal static class Boat
{
    public const float Half = 3.3f;
    internal static readonly Look Hull = new("cedar", new Wear(.60f, .60f, .10f, .55f) { Uneven = 1, Tint = new(.50f, .43f, .37f, 1) }), Inside = new("cedar", new Wear(.5f, .75f, .05f, .7f) { Uneven = 1, Tint = new(.66f, .57f, .47f, 1) }), Tarred = new("smoked", new Wear(.4f, .35f, .08f, .6f) { Uneven = .9f, Tint = new(.62f, .58f, .54f, 1) });
    /// <summary>Rain that stands in it: brown, still, and a mirror.</summary>
    private static readonly Look Rain = new("ash", default) { Plain = new(new(.020f, .019f, .014f, 1), 0, .04f) };

    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    // T runs from the stern to the bow. The bottom, the knuckle between the strakes and the rail: half the width and the height of each.
    private static float Full(float t) => (1 - .20f * Pow(1 - t, 2.2f)) * Pow(Max(0, 1 - Pow(Max(0, (t - .42f) / .58f), 2.3f)), .85f);
    public static Vector2 Line(float t, int k)
    {
        float full = Full(t), bow = Max(0, (t - .55f) / .45f), stern = Pow(1 - t, 3);
        return k switch { 0 => new(.035f + .37f * full, .50f * Pow(bow, 2.6f) + .07f * stern), 1 => new(.04f + .66f * full, .27f + .52f * Pow(bow, 2.4f) + .09f * stern), _ => new(.045f + .79f * full, .60f + .54f * Pow(bow, 2.5f) + .15f * stern) };
    }
    /// <summary>The bow leans forward, so what is higher is further out.</summary>
    private static Vector3 At(float t, Vector2 p, int side) => new(side * p.X, p.Y, -Half + 2 * Half * t + .50f * Pow(t, 7) * p.Y - .16f * Pow(1 - t, 7) * p.Y);
    private static Vector3 Skin(float t, float v, int strake, int side, float inward) { var p = Vector2.Lerp(Line(t, strake), Line(t, strake + 1), v); return At(t, new(Max(.004f, p.X - inward), p.Y + (inward > 0 && strake == 0 ? .012f * (1 - v) : 0)), side); }

    /// <param name="rain">How high the rain stands in it, from its bottom. Zero for a dry one.</param>
    public static void Build(Maker m, Maker fine, float rain, bool oar = true, bool scoop = true)
    {
        foreach (int s in (int[])[-1, 1])
        {
            for (int k = 0; k < 2; k++)
            {
                int strake = k; var dark = strake == 0 ? new Vector3(.62f, .60f, .60f) : Vector3.One; var look = strake == 0 ? Tarred : Hull; float over = strake == 1 ? .010f : 0;
                m.Sheet(look, (u, v) => { var p = Skin(u, strake == 1 ? float.Lerp(-.045f, 1, v) : v, strake, s, 0); return p + new Vector3(s * (over + .004f * Maker.Wave(u * 7, v * 2 + strake * 5, 901)), 0, 0); }, 60, 5, new(s, .1f, 0), (u, v) => new(u * 6.6f, v * .4f + strake * .7f), (u, v) => new(dark * (.82f + .22f * Maker.Wave(u * 3 + s, v + strake * 3, 902)) * (1 - .4f * Pow(1 - v, 4)), 1), (_, _, n) => n.X * s < 0 ? -n : n);
                m.Sheet(Inside, (u, v) => Skin(u, v, strake, s, .032f), 60, 4, new(-s, .1f, 0), (u, v) => new(u * 6.6f + 2, v * .4f + strake * .7f), (u, v) => new(Vector3.One * (.62f + .30f * v + .16f * Maker.Wave(u * 4, v * 2 + strake, 903)), 1), (_, _, n) => n.X * s > 0 ? -n : n);
            }
            // The rail: a cap that is worn bright where the oar and the nets go over it.
            var rail = new Vector3[41]; for (int i = 0; i <= 40; i++) rail[i] = At(i / 40f, Line(i / 40f, 2) + new Vector2(-.012f, .006f), s);
            for (int i = 0; i < 40; i++) m.Timber(Hull, rail[i], rail[i + 1] + (rail[i + 1] - rail[i]) * .02f, .066f, .034f, Vector3.UnitX, new Vector3(1.35f, 1.25f, 1.12f) * (.8f + .25f * Smooth(.30f, .10f, Abs(i / 40f - .30f))), .0006f, default, .010f);
            // Nails sit in square holes along each seam, closed with small plugs against the salt.
            for (int i = 0; i < 34; i++) { float t = .05f + i * .026f; var p = Skin(t, .06f, 1, s, -.014f); fine.Box(Tarred, new(.008f, .020f, .034f), Matrix4x4.CreateRotationZ(-s * .25f) * Matrix4x4.CreateTranslation(p), new(.35f, .33f, .32f), .002f); }
        }
        // The bottom from outside and from inside.
        foreach (int up in (int[])[-1, 1]) m.Sheet(up > 0 ? Inside : Tarred, (u, v) => { var p = Line(u, 0); return At(u, new((v * 2 - 1) * p.X, p.Y + (up > 0 ? .045f : 0)), 1); }, 48, 6, new(0, up, 0), (u, v) => new(u * 6.6f, v * .8f), (_, _) => new(Vector3.One * .62f, 1));
        // The board that closes the stern stands a hand inside, and the sides go on behind it.
        const float back = .055f; for (int k = 0; k < 2; k++) { Vector2 a = Line(back, k), b = Line(back, k + 1); m.Timber(Hull, At(back, new(-(a.X + b.X) / 2 - .02f, (a.Y + b.Y) / 2), 1), At(back, new((a.X + b.X) / 2 + .02f, (a.Y + b.Y) / 2), 1), (b.Y - a.Y) * 1.02f, .042f, Vector3.UnitY, new(.92f, .84f, .74f), .003f); }
        // The stem.
        Vector3 foot = At(.985f, Line(.985f, 0) - new Vector2(0, .06f), 0), neck = At(1, Line(1, 2), 0); m.Tube(Hull, [foot, Vector3.Lerp(foot, neck, .5f) + new Vector3(0, -.05f, .05f), neck + new Vector3(0, .02f, .03f), neck + new Vector3(0, .22f, .16f), neck + new Vector3(0, .31f, .23f)], t => .062f - .016f * t, new(.9f, .8f, .7f), 10, (t, turn) => 1 + .18f * Abs(Cos(turn * 2)), 0, true); fine.Lash(Looks.Rope, neck + new Vector3(0, .14f, .11f), new(0, 1, .7f), .056f, .010f, 6);
        // Three beams hold the sides apart. Their ends stand out and are pegged.
        foreach (float t in (float[])[.17f, .47f, .74f]) { var p = Line(t, 2); float y = p.Y - .075f, w = p.X + .085f; m.Timber(Hull, At(t, new(-w, y), 1), At(t, new(w, y), 1), .125f, .062f, Vector3.UnitZ, new(1.1f, 1, .9f), .005f, default, .012f); }
        // Boards to stand on, in the stern and before the bow.
        for (int i = 0; i < 5; i++) { float z = .085f + i * .0215f; var p = Line(z, 1); m.Timber(Inside, At(z, new(-p.X * .93f, .235f + .09f), 1), At(z, new(p.X * .93f, .235f + .09f), 1), .135f, .022f, Vector3.UnitZ, new Vector3(1.05f, .95f, .85f) * (.8f + .3f * Maker.Dice(i, 905)), .002f); }
        for (int i = 0; i < 4; i++) { float z = .775f + i * .022f; var p = Line(z, 2); m.Timber(Inside, At(z, new(-p.X * .95f, p.Y - .10f), 1), At(z, new(p.X * .95f, p.Y - .10f), 1), .14f, .024f, Vector3.UnitZ, new Vector3(1.05f, .95f, .85f) * (.8f + .3f * Maker.Dice(i, 906)), .002f); }
        if (rain > 0) m.Sheet(Rain, (u, v) => { float t = .06f + u * .80f; Vector2 a = Line(t, 0), b = Line(t, 1), c = Line(t, 2); float y = rain, w = y < b.Y ? float.Lerp(a.X, b.X, Math.Clamp((y - a.Y) / (b.Y - a.Y), 0, 1)) : float.Lerp(b.X, c.X, Math.Clamp((y - b.Y) / (c.Y - b.Y), 0, 1)); if (a.Y > y) w = 0; return At(t, new((v * 2 - 1) * Max(0, w - .030f), y), 1); }, 40, 2, Vector3.UnitY, (u, v) => new(u, v), null, (_, _, _) => Vector3.UnitY);
        if (oar) Things.Put(m, new(-.16f, .60f, -.55f), .05f, Oar, -.035f);
        // The box with which one throws the water out.
        if (scoop) Things.Put(fine, new(.24f, Max(rain - .03f, .30f), -.42f), .7f, Scoop, .10f, .08f);
    }

    /// <summary>Loose boards to stand on between the beams, over the water that always gathers in the bottom.</summary>
    public static void Floor(Maker m)
    {
        foreach (var (from, to) in ((float, float)[])[(.20f, .455f), (.485f, .725f)]) for (int i = -2; i <= 2; i++)
        {
            float x = i * .148f, cut = .012f * Maker.Dice(i + 9, 907); m.Timber(Inside, At(from + cut, new(x, .215f), 1), At(to - cut, new(x * (to > .6f ? .92f : 1), .215f), 1), .138f, .024f, Vector3.UnitX, new Vector3(1.10f, 1.0f, .88f) * (.78f + .32f * Maker.Dice(i + 9, 908)), .003f);
        }
        foreach (float t in (float[])[.24f, .42f, .52f, .69f]) m.Timber(Inside, At(t, new(-.40f, .188f), 1), At(t, new(.40f, .188f), 1), .06f, .03f, Vector3.UnitZ, new(.8f, .74f, .66f), .002f);
    }

    /// <summary>The long oar that is sculled over the stern: a blade, and a handle that is lashed on at an angle.</summary>
    internal static void Oar(Maker m)
    {
        m.Tube(Inside, [new(0, .05f, -2.5f), new(0, .05f, -1.5f), new(0, .04f, -.2f), new(0, .03f, .55f)], t => .056f - .020f * t, new(1.2f, 1.08f, .92f), 10, (t, turn) => t < .55f ? 1 + .9f * (1 - t / .55f) * Pow(Abs(Cos(turn)), 3) - .45f * (1 - t / .55f) * Abs(Sin(turn)) : 1, 0, true);
        m.Tube(Inside, [new(0, .09f, -.1f), new(0, .15f, .8f), new(.01f, .20f, 1.75f)], t => .031f - .008f * t, new(1.3f, 1.15f, .96f), 9, null, 0, true); foreach (float z in (float[])[-.02f, .20f, .42f]) m.Lash(Looks.Rope, new(0, .075f, z), Vector3.UnitZ, .066f, .007f, 5, z > .3f);
    }

    /// <summary>A scoop of four boards with a grip across its open mouth.</summary>
    internal static void Scoop(Maker m)
    {
        var old = new Vector3(1.2f, 1.08f, .92f); m.Timber(Inside, new(-.15f, 0, 0), new(.17f, 0, 0), .19f, .014f, Vector3.UnitZ, old, .001f); foreach (int s in (int[])[-1, 1]) m.Timber(Inside, new(-.15f, .06f, s * .095f), new(.10f, .055f, s * .095f), .12f, .013f, Vector3.UnitY, old * .92f, .001f);
        m.Timber(Inside, new(-.15f, .06f, -.10f), new(-.15f, .06f, .10f), .12f, .014f, Vector3.UnitY, old * .85f, .001f); m.Tube(Inside, [new(-.02f, .105f, -.10f), new(-.02f, .105f, .10f)], _ => .012f, old * 1.15f, 8, null, 0, true);
    }
}
