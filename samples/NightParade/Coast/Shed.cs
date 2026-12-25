using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The boat shed: one long roof of reed on seven frames, under a net with stones, open to the sea. It has room for six boats, and five lie in it. In the sixth place
/// the sand is raked every evening, the rollers lie ready, and a lamp burns. X runs along the ridge, Z out to sea, and Y is 0 on the ground in the middle.
/// </summary>
internal static class Shed
{
    public const float Bay = 2.55f, Half = 3 * Bay, Deep = 3.75f;
    /// <summary>The place that is kept, counted from 0.</summary>
    public const int Kept = 3;
    private const float Plate = 2.95f;
    public static float Middle(int bay) => (bay - 2.5f) * Bay;
    /// <summary>Where its lamp hangs.</summary>
    public static readonly Vector3 Lamp = new(Middle(Kept), 1.92f, .35f);

    private static readonly Look Post = new("cedar", new Wear(.7f, .5f, .2f, .7f) { Uneven = 1, Relief = 1.3f, Tint = new(.60f, .54f, .47f, 1) }), Tar = new("smoked", new Wear(.5f, .3f, .05f, .7f) { Uneven = 1, Tint = new(.55f, .52f, .50f, 1) }), Board = new("cedar", new Wear(.75f, .3f, .2f, .7f) { Uneven = 1, Tint = new(.50f, .46f, .42f, 1) });
    private static readonly Look Cords = new("rope", new Wear(.5f, 0) { Uneven = .8f, Tint = new(.34f, .26f, .19f, .7f) }), Sand = new("loam", new Wear(.05f, 0) { Uneven = .25f, Tint = new(1.65f, 1.42f, 1.10f, .5f) }), Bleached = new("hinoki", new Wear(.4f, .4f) { Uneven = .8f, Tint = new(.62f, .56f, .48f, 1) });
    private static float Dice(int k) => Maker.Dice(k, 940);

    /// <param name="ground">How high the ground lies at a point of the shed.</param>
    public static House Made(Func<float, float, float> ground) => new("coast-shed", (m, fine, _) => { Frames(m, fine, ground); Walls(m, ground); Roof(m, fine); Place(m, fine, ground); Things_(m, fine, ground); }, 10) { Plain = 21, Within = Shades.Rooms };

    private static void Frames(Maker m, Maker fine, Func<float, float, float> ground)
    {
        for (int i = 0; i <= 6; i++)
        {
            float x = -Half + i * Bay;
            foreach (float z in (float[])[-Deep + .15f, 0, Deep - .15f])
            {
                int k = i * 7 + (int)(z * 2) + 20; float low = ground(x, z), lean = .05f * (Dice(k) - .5f);
                // Each stands on a stone, and is black up to where the highest tide came.
                m.Stone(Looks.Field, new(x, low + .02f, z), new(.62f, .34f, .56f), Dice(k + 1) * 6, .7f, new(.62f, .62f, .60f), 14);
                m.Log(Post, new(x + lean, low + .14f, z), new(x, Plate, z), .125f, .105f, new(.03f * (Dice(k + 2) - .5f), 0, .03f * (Dice(k + 3) - .5f)), new Vector3(1, .97f, .93f) * (.8f + .35f * Dice(k + 4)), .08f, 12);
                m.Log(Tar, new(x + lean, low + .15f, z), new(x + lean * .6f, low + .85f + .06f * Dice(k + 5), z), .143f, .136f, default, null, .02f, 12);
            }
            m.Timber(Post, new(x, Plate - .10f, -Deep - .15f), new(x, Plate - .10f, Deep + .15f), .16f, .19f, Vector3.UnitX, null, .010f, new(0, .05f, 0), .016f);
            m.Log(Post, new(x, Plate, 0), new(x, Plate + 2.55f, 0), .085f, .075f, default, new(.8f, .76f, .72f), .06f, 9);
            foreach (int s in (int[])[-1, 1]) { m.Log(Post, new(x, Plate - .02f, s * (Deep + .05f)), new(x, Plate + 2.62f, s * .05f), .070f, .060f, default, new(.72f, .68f, .64f), .07f, 9); fine.Lash(Looks.Rope, new(x, Plate + .03f, s * (Deep - .02f)), new(0, .5f, -s), .10f, .011f, 5); }
        }
        foreach (float z in (float[])[-Deep + .15f, 0, Deep - .15f]) for (int i = 0; i < 3; i++) m.Log(Post, new(-Half - .35f + i * Bay * 2, Plate + .06f, z), new(-Half + .35f + (i + 1) * Bay * 2, Plate + .05f, z), .095f, .085f, new(0, .03f, 0), new(.85f, .8f, .76f), .06f, 10);
        foreach (int s in (int[])[-1, 1]) for (int i = 1; i < 4; i++) m.Bamboo(Looks.Bamboo, new(-Half - .2f, Plate + 2.6f * i / 4 + .06f, s * (Deep + .05f) * (1 - i / 4f)), new(Half + .2f, Plate + 2.6f * i / 4 + .04f, s * (Deep + .05f) * (1 - i / 4f)), .034f, new(.5f, .44f, .36f));
    }

    private static void Walls(Maker m, Func<float, float, float> ground)
    {
        // Broad boards that stand, with light between them. At the sides they reach only as far as the wind that matters.
        int k = 0;
        void Wall(Vector3 a, Vector3 b, Vector3 side, float top)
        {
            float length = Vector3.Distance(a, b); var way = (b - a) / length;
            for (float at = 0; at < length - .05f; k++)
            {
                float w = Min(.17f + .14f * Dice(k + 100), length - at); var p = a + way * (at + w / 2); at += w + .008f + .022f * Dice(k + 200); if (Dice(k + 300) > .965f) continue;
                float low = ground(p.X, p.Z) + .10f + .07f * Dice(k + 400), high = top - .10f * Dice(k + 500); var tone = Vector3.One * (.72f + .5f * Dice(k + 600));
                m.Timber(Board, p with { Y = low + .55f }, p + new Vector3(0, high - p.Y, 0) + way * .02f * (Dice(k + 700) - .5f), w, .026f, side, tone, .004f, default, .005f); m.Timber(Tar, p with { Y = low }, p with { Y = low + .56f }, w, .027f, side, tone, .004f, default, .005f);
            }
        }
        Wall(new(-Half - .1f, 0, -Deep), new(Half + .1f, 0, -Deep), Vector3.UnitX, Plate); foreach (int s in (int[])[-1, 1]) Wall(new(s * (Half + .14f), 0, -Deep), new(s * (Half + .14f), 0, .1f), Vector3.UnitZ, Plate - .25f);
        foreach (float y in (float[])[.9f, 2.1f]) m.Timber(Post, new(-Half, y, -Deep + .06f), new(Half, y, -Deep + .06f), .09f, .06f, Vector3.UnitY, null, .006f);
    }

    /// <summary>Reed that rain and salt have turned grey.</summary>
    public static readonly Look Salted = new("thatch", new Wear(.30f, .1f, .26f) { Uneven = 1, Relief = 1.3f, Tint = new(1.22f, 1.06f, .84f, .8f) });
    private static readonly ThatchRoof Reed = new() { Long = Half + .95f, Deep = Deep + 1.0f, Eave = Plate + .16f, Ridge = Plate + 3.45f, Gable = Plate + 2.35f, Top = Half - 1.1f, Thick = .42f, Straw = Salted };

    private static void Roof(Maker m, Maker fine)
    {
        Reed.Build(m, fine, 2600);
        Net(m, fine, Reed, 15, 0);
    }

    /// <summary>The wind from the sea takes a roof in one piece. An old net lies over it, and stones hang from its edge.</summary>
    public static void Net(Maker m, Maker fine, ThatchRoof Reed, int many, int seed)
    {
        foreach (int z in (int[])[-1, 1])
        {
            Vector3 Over(float t, float s) => Reed.Slope(z, t, s) + new Vector3(0, .030f, z * .022f);
            for (int i = 0; i <= many; i++)
            {
                float t = -.90f + 1.80f * i / many + .03f * (Dice(i + z * 20 + 820 + seed) - .5f); var line = new Vector3[17]; for (int q = 0; q <= 16; q++) line[q] = Over(t + .012f * Sin(q * 1.7f + i), q / 16f * .90f); m.Tube(Cords, line, _ => .017f, null, 5, null, i, false, .06f);
                float drop = .62f + .28f * Dice(i + z * 30 + 860 + seed); var edge = Over(t, 0) + new Vector3(0, -.02f, z * .05f); m.Tube(Cords, [edge, edge + new Vector3(0, -.2f, z * .015f), edge + new Vector3(.01f, -drop, 0)], _ => .012f, null, 5, null, i, false, .06f);
                float r = .20f + .10f * Dice(i + z * 40 + 900 + seed); m.Stone(Looks.Field, edge + new Vector3(.01f, -drop - r * .42f, 0), new Vector3(r, r * .85f, r * .9f), Dice(i + 910 + seed) * 6, .4f, new Vector3(.85f, .84f, .80f) * (.6f + .5f * Dice(i + 930 + seed)), 12); fine.Lash(Cords, edge + new Vector3(.01f, -drop - r * .35f, 0), Vector3.UnitZ, r * .50f, .009f, 2, false);
            }
            foreach (float s in (float[])[.10f, .30f, .50f, .70f]) { var line = new Vector3[61]; for (int q = 0; q <= 60; q++) line[q] = Over(-.93f + 1.86f * q / 60, s + .012f * Sin(q * .9f)) + new Vector3(0, .012f, 0); m.Tube(Cords, line, _ => .017f, null, 5, null, 40, false, .06f); }
        }
    }

    /// <summary>The sixth place.</summary>
    private static void Place(Maker m, Maker fine, Func<float, float, float> ground)
    {
        float x = Middle(Kept); const float wide = Bay - .42f;
        // Raked from the back to the sea, and nobody has stepped on it since.
        fine.Sheet(Sand, (u, v) =>
        {
            float dx = (u - .5f) * wide, z = float.Lerp(-Deep + .35f, Deep + .25f, v), fray = .055f * Maker.Wave(z * 1.7f, u < .5f ? 3 : 9, 941) + .03f * Maker.Wave(z * 6, u < .5f ? 5 : 11, 942), off = Min(1, (Min(u, 1 - u) * wide + fray) * 7) * Min(1, Min(v, 1 - v) * 9 + .4f * fray); off = Max(off, -.4f);
            float line = dx * 62 + 2.4f * Maker.Wave(dx * .7f, z * .55f, 943) + .5f * Maker.Wave(dx * 5, z * 5, 944); return new(x + dx, ground(x + dx, z) - .020f + .052f * off + off * (.0050f * Sin(line) * (.6f + .5f * Maker.Wave(dx * 3, z * 2, 945)) + .010f * Maker.Wave(dx * 1.6f, z * 1.6f, 946)), z);
        }, 190, 90, Vector3.UnitY, (u, v) => new(u * wide, v * Deep * 2), (u, v) => new(Vector3.One * (.90f + .16f * Maker.Wave(u * 3, v * 9, 947)), 1));
        // Two rollers, straight and clean, where a bow would come to lie.
        foreach (float z in (float[])[-1.5f, 1.35f]) m.Log(Bleached, new(x - .82f, ground(x, z) + .125f, z), new(x + .82f, ground(x, z) + .125f, z), .075f, .073f, default, new(1.15f, 1.08f, .98f), .015f, 16);
        // A rope that has never been wet, in a round nobody has to look for in the dark, and the broom.
        var coil = new Vector3[230]; float cz = -Deep + .95f, low = ground(x + .55f, cz) + .06f; for (int i = 0; i < coil.Length; i++) { float a = i * .21f, r = .26f - .0002f * i; coil[i] = new(x + .55f + r * Cos(a), low + .022f * (a / Tau) * .62f, cz + r * Sin(a)); } fine.Tube(Looks.Rope, coil, _ => .0125f, new(1.15f, 1.08f, .95f), 7, null, 0, true, .06f);
        Things.Put(fine, new(x - Bay / 2 + .22f, ground(x - 1, -Deep + .5f) + .04f, -Deep + .48f), 1.2f, Things.Broom, -.14f);
        // Its lamp hangs from the beam: a frame of sticks, paper, and a small roof of bark.
        var at = Lamp; float top = Plate - .02f; m.Timber(Post, new(x - Bay / 2, top, at.Z), new(x + Bay / 2, top, at.Z), .08f, .07f, Vector3.UnitZ, null, .006f); fine.Cord(Looks.Rope, .007f, new(at.X, top, at.Z), at + new Vector3(0, .25f, 0));
        foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) m.Timber(Looks.Smoked, at + new Vector3(a * .105f, -.17f, b * .105f), at + new Vector3(a * .105f, .16f, b * .105f), .018f, .018f, Vector3.UnitX, null, .001f);
        foreach (float y in (float[])[-.165f, .155f]) foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Smoked, at + new Vector3(-.115f, y, s * .105f), at + new Vector3(.115f, y, s * .105f), .016f, .016f, Vector3.UnitY, null, .001f); m.Timber(Looks.Smoked, at + new Vector3(s * .105f, y, -.115f), at + new Vector3(s * .105f, y, .115f), .016f, .016f, Vector3.UnitY, null, .001f); }
        m.Turned(Board, at + new Vector3(0, .165f, 0), [new(.20f, 0), new(.205f, .012f), new(.05f, .10f), new(0, .11f)], new(.8f, .75f, .7f), 4, Quaternion.CreateFromAxisAngle(Vector3.UnitY, PI / 4));
    }

    /// <summary>The paper of the lamp. It is drawn by itself, because its light leaves it out.</summary>
    public static readonly House Paper = new("coast-lamp", (m, _, _) => { foreach (int s in (int[])[-1, 1]) { m.Sheet(Looks.Lit, (u, v) => new((u - .5f) * .19f, (v - .5f) * .30f, s * .098f), 4, 8, new(0, 0, s), (u, v) => new(u * .2f, v * .3f), Flame); m.Sheet(Looks.Lit, (u, v) => new(s * .098f, (v - .5f) * .30f, (u - .5f) * .19f), 4, 8, new(s, 0, 0), (u, v) => new(u * .2f, v * .3f), Flame); } }, .3f) { Layers = 1 << 5 };
    // Brightest a little below the middle, where the wick is, and brown toward the frame.
    private static readonly Func<float, float, Vector4> Flame = (u, v) => { float near = Exp(-Pow((v - .40f) * 2.6f, 2) - Pow((u - .5f) * 1.5f, 2)); return new(Vector3.Lerp(new(.46f, .29f, .14f), new(1.75f, 1.30f, .80f), near), 1); };

    /// <summary>What lies about where boats come and go. In the kept place there is none of it.</summary>
    private static void Things_(Maker m, Maker fine, Func<float, float, float> ground)
    {
        for (int bay = 0; bay < 6; bay++)
        {
            if (bay == Kept) continue; float x = Middle(bay);
            foreach (float z in (float[])[-1.7f, 1.5f]) m.Log(Post, new(x - .95f + .1f * Dice(bay + 10), ground(x, z) + .04f, z + .2f * (Dice(bay + 20) - .5f)), new(x + .95f, ground(x, z) + .05f, z + .2f * (Dice(bay + 30) - .5f)), .080f, .070f, new(0, .02f, 0), new(.7f, .66f, .6f), .07f, 10);
        }
        // Oars stand in the corner, spare ones first.
        for (int i = 0; i < 5; i++) { float x = -Half + .35f + i * .17f; m.Log(Bleached, new(x, ground(x, -Deep + .8f) + .02f, -Deep + .85f - .05f * i), new(x + .05f, 2.55f, -Deep + .20f), .034f, .026f, default, Vector3.One * (.7f + .3f * Dice(i + 40)), .03f, 9); m.Timber(Bleached, new(x + .045f, 1.55f, -Deep + .43f), new(x + .055f, 2.72f, -Deep + .17f), .13f, .024f, Vector3.UnitX, Vector3.One * (.75f + .3f * Dice(i + 44)), .003f, default, .010f); }
        Things.Put(fine, new(Half - .55f, ground(Half - .5f, -Deep + .8f), -Deep + .75f), .5f, q => Things.Basket(q, .30f, .42f, Looks.Cane)); Things.Put(fine, new(Half - .50f, ground(Half - .5f, -2), -2.05f), 1.9f, q => Things.Basket(q, .25f, .30f, Looks.Cane)); Things.Put(fine, new(-Half + 2.45f, ground(-Half + 2.4f, 3.4f), 3.45f), 0, q => Things.Tub(q, .24f, .30f, true, .55f));
        // Floats of glass did not exist yet. These are gourds and blocks of paulownia on a line, hung up to dry.
        for (int i = 0; i < 16; i++) { float x = Half - .3f - i * .145f, y = 2.45f - .20f * Sin(PI * i / 15f); m.Box(Bleached, new(.05f, .15f, .075f), new Vector3(x, y - .10f, Deep - .12f), new Vector3(1, .92f, .82f) * (.6f + .5f * Dice(i + 60)), .015f, Dice(i + 70)); if (i > 0) fine.Tube(Looks.Rope, [new(x, y, Deep - .12f), new(x + .145f, 2.45f - .20f * Sin(PI * (i - 1) / 15f), Deep - .12f)], _ => .0055f, null, 5, null, 0, false, .05f); }
    }
}
