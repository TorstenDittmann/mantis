using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// What belongs to nobody's house: the gate, the channel in which the dyers rinse, their yard with cloth on high racks, the smithy, and the street as the wake
/// has left it. X runs from the maple to the gate, Z to the south, and Y up from the middle of the town.
/// </summary>
internal static class Street
{
    public const float Channel = -2.42f, Wide = .27f, From = 13.2f, To = 57, Gate = 59;
    private static float Dice(int k) => Maker.Dice(k, 460);
    /// <summary>A point of the street, with the height of the land there.</summary>
    public static Vector3 G(float s, float l, float up = 0) => new(s, Momiji.On(s, l).Y - Momiji.On(0, 0).Y + up, l);
    /// <summary>Where a slab leads over the channel.</summary>
    public static readonly float[] Bridges = [15.1f, 24.2f, 31.6f, 34.4f, 38.9f, 44.7f, 50.8f];

    // ---------------------------------------------------------------- the channel

    public static void Water(Maker m)
    {
        foreach (int s in (int[])[-1, 1]) for (float x = From; x < To;) { float l = MathF.Min(.75f + .8f * Dice((int)(x * 9) + s), To - x), high = .17f + .03f * Dice((int)(x * 13)); m.Timber(Looks.Curb, G(x + .012f, Channel + s * (Wide + .09f), high / 2 - .08f), G(x + l - .012f, Channel + s * (Wide + .09f), high / 2 - .08f), .18f, high + .16f, Vector3.UnitZ, Vector3.One * (.7f + .5f * Dice((int)(x * 17) + s)), .012f, default, .028f); x += l; }
        foreach (float x in Bridges) for (int i = 0; i < 3; i++) m.Timber(i == 1 || x is > 30 and < 32 ? Looks.Curb : Looks.Cedar, G(x - .42f + i * .42f, Channel - .72f, .215f), G(x - .42f + i * .42f, Channel + .62f, .215f), .40f, .075f, Vector3.UnitX, new Vector3(1.0f, .9f, .8f) * (.8f + .3f * Dice((int)x + i)), .006f, default, .012f);
        // At the upper end the water comes in a hollowed trunk from under the teahouse, at the lower end it goes under the gate.
        m.Timber(Looks.Damp, G(From + .10f, Channel - .95f, .42f), G(From + .16f, Channel - .10f, .30f), .30f, .22f, Vector3.UnitX, new(.7f, .66f, .6f), .01f); m.Slab(Looks.Granite, G(To + .2f, Channel, .10f), new(.7f, .36f, 1.1f)); for (int i = 0; i < 9; i++) m.Stone(Looks.Field, G(From + .1f + .3f * Dice(i), Channel + (i % 2 * 2 - 1) * (.5f + .3f * Dice(i + 20)), .03f), new Vector3(.3f, .2f, .26f) * (.7f + .7f * Dice(i + 30)), i, .5f, null, 9);
    }
    /// <summary>Its surface, for a function of its own.</summary>
    public static (Vector3[] At, Vector2[] UV, uint[] Corners) Surface()
    {
        int n = (int)((To - From) * 2); var at = new Vector3[(n + 1) * 2]; var uv = new Vector2[(n + 1) * 2]; var f = new List<uint>(); for (int i = 0; i <= n; i++) { float x = From + (To - From) * i / n; for (int k = 0; k < 2; k++) { at[i * 2 + k] = G(x, Channel + (k * 2 - 1) * (Wide + .02f), .075f); uv[i * 2 + k] = new(To - x, k); } if (i < n) { uint a = (uint)i * 2; f.AddRange([a, a + 1, a + 2, a + 1, a + 3, a + 2]); } } return (at, uv, [.. f]);
    }

    // ---------------------------------------------------------------- the gate

    public static void Doorway(Maker m)
    {
        foreach (int s in (int[])[-1, 1])
        {
            var foot = G(Gate, s * 2.65f); m.Slab(Looks.Granite, foot + new Vector3(0, .06f, 0), new(.62f, .34f, .62f)); m.Timber(Looks.Cedar, foot + new Vector3(0, .16f, 0), foot + new Vector3(0, 4.3f, 0), .30f, .30f, Vector3.UnitX, new(.66f, .58f, .50f), .010f, default, .022f); foreach (int e in (int[])[-1, 1]) m.Timber(Looks.Cedar, foot + new Vector3(e * .85f, .02f, 0), foot + new Vector3(e * .10f, 2.1f, 0), .14f, .14f, Vector3.UnitZ, new(.6f, .54f, .48f), .006f); foreach (float y in (float[])[.95f, 1.75f, 3.1f]) m.Lash(Looks.Iron, foot + new Vector3(0, y, 0), Vector3.UnitY, .185f, .012f, 2, false);
            // Fences that run to the first houses.
            for (int i = 0; i < 9; i++) m.Timber(Looks.Grime, G(Gate, s * (2.9f + i * .235f), 0), G(Gate, s * (2.9f + i * .235f), 1.85f + .05f * Dice(i + s)), .225f, .026f, Vector3.UnitZ, Vector3.One * (1.2f + .6f * Dice(i * 3 + s)), .003f); foreach (float y in (float[])[.45f, 1.5f]) m.Timber(Looks.Cedar, G(Gate - .05f, s * 2.75f, y), G(Gate - .05f, s * 4.95f, y), .07f, .07f, null, new(.55f, .5f, .44f), .003f);
        }
        float top = G(Gate, 0).Y + 4.2f; m.Log(Looks.Cedar, new(Gate, top, -3.7f), new(Gate, top + .02f, 3.7f), .19f, .17f, new(0, .10f, 0), new(.62f, .55f, .48f), .05f, 14); m.Timber(Looks.Cedar, new(Gate, top - .62f, -3.0f), new(Gate, top - .62f, 3.0f), .13f, .24f, Vector3.UnitX, new(.6f, .54f, .47f), .006f); m.Timber(Looks.Cedar, new(Gate, top - .55f, 0), new(Gate, top - .1f, 0), .12f, .34f, null, new(.6f, .54f, .47f), .004f);
        var h = new Townhouse(77, [Opening.Wall]); foreach (int e in (int[])[-1, 1]) { h.Shingles(m, new(Gate, top + .62f, -4.0f), new(0, 0, 8.0f), new(e * .95f, -.40f, 0), 4 + e); for (int i = 0; i < 9; i++) m.Timber(Looks.Cedar, new(Gate, top + .56f, -3.75f + i * .9375f), new(Gate + e * .88f, top + .18f, -3.75f + i * .9375f), .06f, .08f, Vector3.UnitZ, new(.55f, .5f, .44f), .002f); } m.Log(Looks.Bamboo, new(Gate, top + .69f, -4.0f), new(Gate, top + .69f, 4.0f), .06f, .06f, default, null, .02f, 8);
        // A straw rope with paper, new for the bride.
        m.Tube(Looks.Rope, [.. Enumerable.Range(0, 25).Select(i => { float t = i / 24f; return new Vector3(Gate - .10f, top - .78f - .42f * 4 * t * (1 - t), -2.45f + 4.9f * t); })], t => .028f + .030f * Sin(t * PI), new(1.25f, 1.12f, .9f), 9); for (int i = 0; i < 6; i++) { float t = (i + .5f) / 6; Put(m, new(Gate - .10f, top - .82f - .42f * 4 * t * (1 - t), -2.45f + 4.9f * t), -PI / 2, q => Strip(q, .27f)); }
    }

    // ---------------------------------------------------------------- the dyers' yard

    /// <summary>High racks for wet cloth, vats in the ground, and all that has been red for forty years.</summary>
    public const float Yard = 35.6f;
    public static readonly (float S, float Low, float High)[] Rails = [(33.7f, 2.5f, 7.8f), (35.7f, 3.0f, 8.4f), (37.7f, 2.5f, 7.8f)]; public const float Rail = 4.7f;
    public static void Dyers(Maker m)
    {
        foreach (var (s, a, b) in Rails) { foreach (float l in (float[])[a, (a + b) / 2, b]) { m.Log(Looks.Cedar, G(s, l, -.1f), G(s, l, Rail + .25f), .085f, .062f, new(.02f, 0, 0), new(.62f, .56f, .5f), .05f, 9); m.Lash(Looks.Rope, G(s, l, Rail - .02f), Vector3.UnitY, .068f, .009f, 4); } m.Bamboo(Looks.Bamboo, G(s + .10f, a - .4f, Rail), G(s + .10f, b + .4f, Rail + .03f), .038f, null, 9); m.Bamboo(Looks.Bamboo, G(s + .09f, a - .2f, 1.05f), G(s + .09f, b + .2f, 1.05f), .026f, null, 8); }
        for (int i = 0; i < 3; i++) { var p = G(34.7f, 4.2f + i * 1.25f); Put(m, p, i, q => Tub(q, .46f, .30f)); m.Sheet(i == 2 ? Looks.Indigo : Looks.Dyed, (u, v) => p + new Vector3(Cos(u * Tau) * v * .43f, .24f, Sin(u * Tau) * v * .43f), 24, 1, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.35f, .3f, .3f, 1)); }
        m.Timber(Looks.Floor, G(34.2f, 4.8f, .33f), G(35.2f, 4.85f, .33f), .10f, .035f, Vector3.UnitZ, new(1.2f, .45f, .35f)); m.Log(Looks.Hinoki, G(34.8f, 5.3f, .15f), G(35.3f, 5.7f, 1.35f), .02f, .018f, default, new(1.0f, .42f, .32f), .03f, 7); Put(m, G(36.7f, 3.6f), .4f, q => Tub(q, .33f, .55f, false, .85f)); Put(m, G(36.6f, 4.6f), .2f, q => Bench(q, 1.5f, .55f)); for (int i = 0; i < 6; i++) m.Tube(i % 2 == 0 ? Looks.Dyed : Looks.Linen, [G(36.2f + i * .16f, 4.48f, .60f + .01f * i), G(36.22f + i * .16f, 4.6f, .625f), G(36.2f + i * .16f, 4.72f, .60f)], _ => .055f, null, 10, (t, a) => 1 + .12f * Sin(a * 4 + t * 7), 0, true);
    }
    /// <summary>One length of cloth that hangs from its rail, .42 m wide.</summary>
    public static void Cloth(Maker m) { const float w = .42f, l = 3.35f; m.Sheet(Looks.Dyed, (u, v) => new(.045f * Sin(u * 5.4f + v * 2.5f) * (.25f + v) + .05f * v * Sin(v * 3), .045f - v * l, (u - .5f) * w * (1 - .10f * Sin(v * PI))), 7, 16, Vector3.UnitX, (u, v) => new(u * w, v * l), (u, v) => new(Vector3.Lerp(new(1.05f, 1, 1), new(1.25f, .9f, .8f), v) * (.82f + .22f * Sin(u * 5.4f + v * 2.5f + 1)), 1)); m.Tube(Looks.Bamboo, [new(.02f, -l + .02f, -w / 2 + .01f), new(.02f, -l + .02f, w / 2 - .01f)], _ => .007f, null, 6); }

    // ---------------------------------------------------------------- the smithy

    /// <summary>Genzo's lean-to: open toward the street, so that the fire is the first thing one sees at dusk. It stands from X -2.7 to 2.7, the street is at Z 1.9.</summary>
    public static readonly Vector3 Fire = new(1.35f, .98f, -.95f);
    public static void Smithy(Maker m)
    {
        const float x = 2.7f, z = 1.9f, front = 2.95f, back = 3.95f; var dark = new Vector3(.62f, .56f, .5f); var h = new Townhouse(88, [Opening.Wall]);
        foreach (float px in (float[])[-x, -.62f, x]) { m.Stone(Looks.Field, new(px, .04f, z), new(.42f, .32f, .4f), px, .7f, null, 12); m.Log(Looks.Smoked, new(px, .12f, z), new(px, front, z), .10f, .085f, new(.02f, 0, .01f), new(1.4f, 1.2f, 1.05f), .06f, 11); m.Timber(Looks.Smoked, new(px, 0, -z), new(px, back, -z), .15f, .15f, null, null, .006f); m.Timber(Looks.Smoked, new(px, back + .02f, -z - .5f), new(px, front - .16f, z + .95f), .12f, .16f, Vector3.UnitX, null, .008f); }
        m.Log(Looks.Smoked, new(-x - .5f, front - .10f, z), new(x + .5f, front - .10f, z), .11f, .10f, new(0, -.03f, 0), new(1.3f, 1.1f, 1), .06f, 11); m.Timber(Looks.Smoked, new(-x - .5f, back - .08f, -z), new(x + .5f, back - .08f, -z), .14f, .16f);
        for (float q = -x - .45f; q < x + .5f; q += .45f) m.Timber(Looks.Smoked, new(q, back + .12f, -z - .5f), new(q, front - .05f, z + .95f), .05f, .07f, Vector3.UnitX, null, .003f); m.Flat(Looks.Smoked, new(-x - .5f, back + .165f, -z - .5f), new(x * 2 + 1, 0, 0), new(0, front - back - .17f, z * 2 + 1.45f), -Vector3.UnitY, new(.5f), 4, 4); h.Shingles(m, new(-x - .5f, back + .18f, -z - .5f), new(x * 2 + 1, 0, 0), new(0, front - back - .17f, z * 2 + 1.45f), 7);
        // Back and sides of black boards, with gaps through which the day comes.
        for (int i = 0; i < 24; i++) if (i != 7) m.Timber(Looks.Sootboard, new(-x + .11f + i * .234f, .05f, -z - .02f), new(-x + .11f + i * .234f, back, -z - .02f), .222f, .024f, Vector3.UnitX, Vector3.One * (.7f + .5f * Dice(i)), .003f); foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 13; i++) { float q = -z + .13f + i * .234f; if (s > 0 && i == 9) continue; m.Timber(Looks.Sootboard, new(s * (x + .02f), .05f, q), new(s * (x + .02f), float.Lerp(back, front, (q + z) / (z * 2)), q), .225f, .024f, Vector3.UnitZ, Vector3.One * (.7f + .5f * Dice(i + s * 40)), .003f); }
        // The forge: a bank of clay and stones, the bed of coal, a hood, and the box bellows beside it.
        m.Box(Looks.Stove, new(1.35f, .84f, .95f), new Vector3(Fire.X, .42f, -1.05f), new(.62f, .52f, .44f), .07f); m.Box(Looks.Stove, new(1.30f, .55f, .22f), new Vector3(Fire.X, 1.05f, -1.52f), new(.34f, .28f, .24f), .06f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Stove, new(.20f, .22f, .80f), new Vector3(Fire.X + s * .56f, .92f, -1.02f), new(.44f, .36f, .30f), .05f); for (int i = 0; i < 90; i++) { float a = i * 2.399f, r = .40f * Sqrt((i + .5f) / 90); bool hot = r < .20f + .06f * Dice(i); m.Stone(hot ? Looks.Ember : Looks.Coal, new(Fire.X + Cos(a) * r, .86f + .10f * (1 - r * 2) + .02f * Dice(i + 90), -.98f + Sin(a) * r * .75f), new Vector3(.075f, .055f, .065f) * (.7f + .6f * Dice(i + 30)), a, .9f, new(1.1f), 6); }
        m.Sheet(Looks.Sooty, (u, v) => new(Fire.X + (u - .5f) * float.Lerp(1.5f, .5f, v), float.Lerp(1.95f, 3.35f, v), -1.88f + float.Lerp(1.05f, .30f, v) * Sin(u * PI)), 14, 6, Vector3.UnitZ, (u, v) => new(u * 1.5f, -v * 1.5f), (_, v) => new(Vector3.One * (.30f + .2f * v), 1)); m.Box(Looks.Floor, new(.95f, .48f, .36f), new Vector3(.05f, .30f, -1.25f), new(.8f, .64f, .5f), .012f); m.Tube(Looks.Hinoki, [new(-.44f, .34f, -1.25f), new(-.95f, .34f, -1.24f)], _ => .017f, new(1.0f, .8f, .62f), 9); m.Tube(Looks.Hinoki, [new(-.95f, .34f, -1.38f), new(-.95f, .34f, -1.10f)], _ => .021f, new(1.1f, .88f, .7f), 9, null, 0, true); m.Tube(Looks.Iron, [new(.50f, .25f, -1.2f), new(.80f, .45f, -1.15f)], _ => .035f, null, 9);
        // Anvil, water, hammers, a blade that he had in hand.
        m.Turned(Looks.Cedar, new(.10f, 0, .20f), [new(0, 0), new(.27f, 0), new(.28f, .03f), new(.25f, .30f), new(.255f, .46f), new(0, .46f)], new(.62f, .52f, .42f), 22, null, .03f); m.Box(Looks.Iron, new(.17f, .19f, .34f), new Vector3(.10f, .55f, .20f), new(1.15f), .012f); m.Box(Looks.Steel, new(.13f, .006f, .30f), new Vector3(.10f, .6455f, .20f), new(.8f), .002f); Put(m, new(-.72f, 0, .10f), .1f, q => { q.Box(Looks.Damp, new(.95f, .34f, .30f), new Vector3(0, .17f, 0), new(.7f, .64f, .56f), .02f); q.Flat(Looks.Water, new(-.42f, .345f, -.11f), new(.84f, 0, 0), new(0, 0, .22f), Vector3.UnitY); });
        foreach (int s in (int[])[0, 1]) { m.Log(Looks.Hinoki, new(.42f + s * .2f, .02f, .42f), new(.36f + s * .22f, .72f, .30f - .3f * s), .016f, .014f, default, new(1.0f, .82f, .66f), .02f, 8); m.Box(Looks.Iron, new(.07f, .075f, .17f), new Vector3(.42f + s * .2f, .05f, .43f), null, .008f, s); } m.Timber(Looks.Steel, new(.02f, .655f, .12f), new(-.55f, .66f, .42f), .036f, .008f, Vector3.UnitY, new(.7f, .66f, .62f), .001f); Put(m, new(2.0f, 0, .55f), .3f, q => { q.Turned(Looks.Bamboo, default, [new(0, 0), new(.24f, 0), new(.33f, .36f), new(.31f, .36f), new(0, .22f)], new(.5f, .44f, .38f), 22); for (int i = 0; i < 50; i++) { float a = i * 2.4f, r = .28f * Sqrt((i + .5f) / 50); q.Stone(Looks.Coal, new(Cos(a) * r, .30f + .08f * (1 - r * 3) + .03f * Dice(i), Sin(a) * r), new Vector3(.09f, .06f, .07f) * (.7f + .6f * Dice(i + 60)), a, .9f, null, 6); } });
        // Sickles and hoes that people have brought, and a shelf.
        for (int i = 0; i < 4; i++) Put(m, new(-2.5f, 1.35f, -1.2f + i * .34f), PI / 2, Sickle, 0, 0); Put(m, new(-2.3f, 0, -1.5f), .4f, Hoe, .1f); Put(m, new(-2.1f, 0, -1.58f), .1f, Hoe, .08f); m.Timber(Looks.Floor, new(-2.2f, 1.0f, -1.72f), new(-.6f, 1.0f, -1.72f), .28f, .035f, Vector3.UnitZ, new(.7f, .58f, .48f), .002f); for (int i = 0; i < 6; i++) m.Box(Looks.Iron, new(.05f + .03f * Dice(i), .04f, .20f), new Vector3(-2.0f + i * .22f, 1.04f, -1.70f), new(1.1f), .006f, Dice(i));
        // The blades of dead hunters hang from the beam in the order in which they came. The tag of the sixth hangs alone.
        float beam = front - .22f; m.Timber(Looks.Smoked, new(-x + .1f, beam + .03f, z - .55f), new(.45f, beam + .03f, z - .55f), .06f, .07f); for (int i = 0; i < 8; i++)
        {
            float px = -x + .32f + i * .34f; var hook = new Vector3(px, beam, z - .55f); m.Tube(Looks.Iron, [hook + new Vector3(0, .05f, .04f), hook + new Vector3(0, -.05f, .03f), hook + new Vector3(0, -.08f, 0), hook + new Vector3(0, -.05f, -.03f)], _ => .005f, null, 6); var tag = hook + new Vector3(.045f, -.10f, .02f); m.Cord(Looks.Hemp, .0016f, hook + new Vector3(0, -.075f, 0), tag); m.Box(Looks.Clean, new(.045f, .11f, .005f), tag + new Vector3(0, -.055f, 0), Vector3.Lerp(new(1, .9f, .75f), new(.45f, .40f, .34f), 1 - i / 8f), .001f, .2f * (Dice(i) - .5f)); if (i % 2 == 0) Brushed.Scrawl(m, tag + new Vector3(-.011f, -.012f, .0035f), new(.022f, 0, 0), new(0, -.022f, 0), 800 + i, 3); if (i == 5) continue;
            float l = .62f + .16f * Dice(i + 5), curve = .025f + .02f * Dice(i + 9); m.Cord(Looks.Hemp, .003f, hook + new Vector3(0, -.08f, 0), hook + new Vector3(0, -.15f, 0)); var rust = Vector3.Lerp(new(.40f, .28f, .20f), new(.85f, .82f, .80f), i / 7f); foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Steel, (u, v) => { float y = -.15f - v * l; float bend = curve * 4 * v * (1 - v), w = .032f * (v > .93f ? (1 - v) / .07f : 1); return hook + new Vector3((u - .5f) * w + bend, y, s * .0035f * (1 - u)); }, 2, 14, new(0, 0, s), (u, v) => new(v * l, u * .03f), (u, _) => new(rust * (.7f + .5f * u), 1));
        }
        Lash(m, new(-x, 2.2f, z)); static void Lash(Maker q, Vector3 p) { q.Cord(Looks.Rope, .010f, p + new Vector3(-.12f, 0, .08f), p + new Vector3(0, -.10f, .13f), p + new Vector3(.12f, .02f, .08f)); Put(q, p + new Vector3(0, -.08f, .14f), 0, w => Strip(w, .26f)); }
    }

    // ---------------------------------------------------------------- the wake

    /// <summary>Where the long tables stand, in the narrow part of the street. U runs from there toward the maple, V to the north, as in the scene that is played there.</summary>
    public const float Wake = 24.7f; private static Vector3 At(float u, float v, float up = 0) => G(Wake - u, Middle - v, up);
    /// <summary>The middle between the southern houses and the channel.</summary>
    private const float Middle = .20f;
    /// <summary>
    /// Scenes count V as if the street were ten metres wide: the tables at 1.95, the guests at 2.75, the walls at 4.87 and -4.73. This gives the place in the street as it is.
    /// </summary>
    public static float Across(float v)
    {
        ReadOnlySpan<(float V, float To)> marks = v < 0 ? [(0, 0), (1.95f, 1.24f), (2.75f, 1.92f), (4.73f, 2.55f)] : [(0, 0), (1.95f, 1.24f), (2.75f, 1.92f), (4.87f, 3.45f)]; float a = Abs(v), at = marks[^1].To + a - marks[^1].V;
        for (int i = 1; i < marks.Length; i++) if (a <= marks[i].V) { at = float.Lerp(marks[i - 1].To, marks[i].To, (a - marks[i - 1].V) / (marks[i].V - marks[i - 1].V)); break; }
        return Middle - Sign(v) * at;
    }
    /// <summary>The morning after: two rows of tables, mats, cold food, casks, and across the end of the street the board, the rice and the coffin that stayed empty.</summary>
    public static void Feast(Maker m, Maker fine)
    {
        float turn = 0; foreach (int s in (int[])[-1, 1])
        {
            for (int i = 0; i < 3; i++)
            {
                int k = i * 7 + s * 31; float u = -3.25f + i * 2.12f; var at = At(u, s * 1.24f + .05f * (Dice(k) - .5f)); float lean = .035f * (Dice(k + 1) - .5f); int own = k; Put(m, at, lean, q => Table(q, 2.02f, .34f, .62f, own)); Put(m, At(u + .1f, s * 1.80f), lean * 2, q => Mat(q, 2.0f, .74f, own));
                Put(fine, at + new Vector3(0, .336f, 0), lean, q => Spread(q, own, s));
            }
            Put(m, At(-.9f, s * .68f), .04f * s, q => Mat(q, 2.0f, .60f, 60 + s)); foreach (float u in (float[])[-3.4f, 1.9f]) Put(fine, At(u, s * .72f), u, Seat);
        }
        // Casks at the wall, one of them open, a dipper on it, and flasks that rolled away.
        Put(m, At(-5.4f, -2.05f), 1.1f, q => Cask(q, true)); Put(m, At(-4.75f, -2.16f), .8f, q => Cask(q, false)); Put(m, At(-5.05f, -2.10f, .56f), 1.0f, q => Cask(q, false)); Put(fine, At(-5.4f, -2.05f, .58f), .5f, Ladle); for (int i = 0; i < 6; i++) Put(fine, At(-4.2f + 6.4f * Dice(i + 200), (Dice(i + 210) - .5f) * 1.2f, .045f), Dice(i + 220) * Tau, q => Flask(q, .16f), PI / 2); for (int i = 0; i < 5; i++) Put(fine, At(-3.8f + 6 * Dice(i + 230), (Dice(i + 240) - .5f) * 1.5f, .014f), i, q => Cup(q), 1.9f * Dice(i + 250));
        // The end of the table: a cloth over two boxes, his name, rice with the sticks upright, a candle, incense. Behind it the tub.
        var to = PI / 2; Put(m, At(6.1f, 0), to, q =>
        {
            q.Box(Looks.Hinoki, new(1.66f, .40f, .50f), new Vector3(0, .27f, 0), new(.8f, .7f, .6f)); q.Sheet(Looks.Linen, (u, v) => { float x = (u - .5f) * 1.86f, d = (v - .5f) * 1.50f, over = Max(0, Abs(d) - .30f), end = Max(0, Abs(x) - .87f); return new(x, .474f - over * .98f - end * 1.2f + .004f * Sin(x * 9 + d * 7), Math.Clamp(d, -.30f, .30f) + Sign(d) * (.012f + .022f * Sin(x * 13) * over * 2.4f)); }, 60, 28, Vector3.UnitY, (u, v) => new(u * 1.8f, v * 1.5f), (_, v) => new(Vector3.One * (1 - .25f * Abs(v * 2 - 1)), 1), (u, v, n) => Abs(v - .5f) > .21f ? Vector3.Dot(n, new(0, .2f, v - .5f)) < 0 ? -n : n : n);
        }); Put(fine, At(6.1f, 0, .478f), to, q => { Put(q, new(.42f, 0, .10f), 0, Incense); Put(q, new(-.20f, 0, -.10f), 0, w => Flask(w, .15f, Looks.Celadon)); Put(q, new(.22f, 0, .16f), .3f, w => Dress.Five(w)); Put(q, new(-.18f, 0, .17f), 0, w => Cup(w)); });
        Put(m, At(7.3f, 1.55f), to - .5f, Bier); foreach (int s in (int[])[-1, 1]) { m.Bamboo(Looks.Bamboo, At(6.6f, s * 1.12f), At(6.6f, s * 1.12f, 2.05f), .022f, null, 8); m.Timber(Looks.Cedar, At(6.72f, s * 1.12f, 1.98f), At(6.2f, s * 1.12f, 2.02f), .03f, .03f); }
        m.Slab(Looks.Field, At(6.6f, -1.12f, .03f), new(.34f, .20f, .30f)); m.Slab(Looks.Field, At(6.6f, 1.12f, .03f), new(.30f, .20f, .34f)); _ = turn;
    }
    /// <summary>What the guest of honour can change: the board that one can take away, the rice that one can eat, and the candle, which burns down.</summary>
    public static void Named(Maker m) => Put(m, At(6.75f, 0), PI / 2, q => Board(q, "狩人", 1.62f));
    public static void RiceBowl(Maker m, bool eaten) => Put(m, At(6.1f, 0, .478f), PI / 2, q => Put(q, new(0, 0, .06f), 0, w => { if (eaten) Eaten(w); else Rice(w, true); }));
    public static void Light(Maker m, float burnt) => Put(m, At(6.1f, 0, .478f), PI / 2, q => Put(q, new(-.44f, 0, .05f), 0, w => Candle(w, .34f, burnt)));
    /// <summary>Where the lanterns of the wake hang.</summary>
    public static readonly (float U, float V, float Up, bool White)[] Lanterns = [(6.22f, 1.12f, 1.62f, true), (6.22f, -1.12f, 1.62f, true), (-2.6f, .9f, 2.46f, false), (.9f, -.9f, 2.46f, false), (3.6f, 1.0f, 2.46f, false)];
    public static Vector3 Hang(int i) { var (u, v, up, _) = Lanterns[i]; return At(u, v, up); }
    /// <summary>The tips of the incense.</summary>
    public static Vector3 Smoke => At(6.0f, .42f, .72f);
    /// <summary>The wick of the candle.</summary>
    public static Vector3 Wick => At(6.05f, -.44f, .93f);
    /// <summary>One table after a long night. X runs along it, the guests sat at Z times <paramref name="side"/>.</summary>
    private static void Spread(Maker m, int k, int side)
    {
        float Out(float z) => -side * z; for (int i = 0; i < 3; i++)
        {
            float x = -.68f + i * .68f + .1f * (Dice(k + i) - .5f), d = Dice(k * 3 + i); Put(m, new(x, 0, Out(.17f)), d, q => Bowl(q, i % 2 == 0 ? Looks.Red : Looks.Bowl, .056f, .052f), d > .75f ? 1.25f : 0); Put(m, new(x + .13f, 0, Out(.21f)), 0, q => Cup(q)); foreach (float e in (float[])[0, .012f]) m.Tube(Looks.Hinoki, [new(x - .12f, .004f, Out(.10f) + e), new(x + .06f, .004f, Out(.13f + .08f * d) + e * 2.5f)], t => .0034f - .0012f * t, new(.6f, .36f, .28f), 5, null, 0, true);
        }
        Put(m, new(-.32f + .2f * Dice(k + 9), 0, Out(-.05f)), Dice(k + 10) * 2, Bones); Put(m, new(.34f, 0, Out(-.08f)), 1, Dress.Five); Put(m, new(.02f, 0, Out(-.14f)), 0, q => Flask(q)); Put(m, new(.12f, .043f, Out(-.02f)), Dice(k + 11) * Tau, q => Flask(q, .15f, Looks.Celadon), PI / 2); Put(m, new(.78f, 0, Out(-.10f)), 0, q => Rice(q, false));
        m.Sheet(Looks.Water, (u, v) => { float a = u * Tau, r = v * (.05f + .03f * Sin(a * 3 + k)); return new(.18f + r * 1.7f * Cos(a), .0022f, Out(.02f) + r * Sin(a)); }, 20, 1, Vector3.UnitY, (u, v) => new(u, v));
    }

    /// <summary>The great cloth over the wake: old indigo, sewn from lengths, patched where it tore, tied to the houses with rope.</summary>
    public static void Awning(Maker m, bool plain = false)
    {
        const float u0 = -6, u1 = 7, v0 = -2.35f, v1 = 2.9f; int seams = 11; float Up(float u, float v) { float loose = Loose(u, v); foreach (float c in Canes) loose = Max(loose, float.Lerp(loose, 3.0f, Exp(-Pow((u - c) / .30f, 2)))); return loose; } float Loose(float u, float v) { float a = (u - u0) / (u1 - u0), b = (v - v0) / (v1 - v0), tied = .05f * Abs(Sin(a * seams * .5f * PI)); return 3.06f + .10f * Sin(a * 3) - .42f * 4 * b * (1 - b) * (.75f + .25f * Sin(a * PI)) - .05f * Sin(a * PI * 6.5f) * 4 * b * (1 - b) - tied * Pow(Abs(b * 2 - 1), 6) - .05f * 4 * a * (1 - a); }
        Vector3 On(float u, float v) => At(u, v, Up(u, v)); int Piece(float a) => (int)(a * seams);
        m.Sheet(Looks.Awning, (a, b) => On(float.Lerp(u0, u1, a), float.Lerp(v0, v1, b)), plain ? 48 : 110, plain ? 16 : 40, Vector3.UnitY, (a, b) => new(b * 5.25f, a * 13), (a, b) => { int p = Piece(Min(a, .9999f)); float f = a * seams % 1, seam = Min(f, 1 - f) < .05f ? .62f : 1, fade = .72f + .5f * Dice(p + 300) + .25f * Maker.Wave(a * 9, b * 5, 465); bool patch = Patches.Any(q => Abs(a - q.A) < q.W && Abs(b - q.B) < q.H), rim = Patches.Any(q => Abs(a - q.A) < q.W + .006f && Abs(b - q.B) < q.H + .012f); return new((patch ? new Vector3(1.10f, 1.16f, 1.06f) : rim ? new(.72f) : new Vector3(1, 1, 1)) * fade * seam, 1); });
        if (plain) return; for (int i = 0; i <= seams; i++) { float u = u0 + .06f + (u1 - u0 - .12f) * i / seams; foreach (int s in (int[])[-1, 1]) { float v = s < 0 ? v0 : v1; var p = On(u, v); m.Lash(Looks.Rope, p, Vector3.UnitY, .012f, .006f, 2); m.Cord(Looks.Rope, .006f, p, p + new Vector3(.03f, .20f, -s * .42f), p + new Vector3(.02f, .34f, -s * .92f)); } } foreach (int s in (int[])[-1, 1]) { float v = s < 0 ? v0 : v1; m.Cord(Looks.Rope, .010f, [.. Enumerable.Range(0, 12).Select(i => On(u0 + (u1 - u0) * i / 11f, v))]); }
        // Two canes under it keep the rain from standing in it, and carry the lanterns.
        foreach (float u in Canes) m.Bamboo(Looks.Bamboo, At(u, v0 - .5f, 2.95f), At(u, v1 + .5f, 2.97f), .028f, new(.8f, .74f, .66f), 8);
    }
    private static readonly float[] Canes = [-2.6f, .9f, 3.6f];
    private static readonly (float A, float B, float W, float H)[] Patches = [(.18f, .30f, .028f, .055f), (.41f, .66f, .034f, .045f), (.47f, .24f, .022f, .06f), (.73f, .52f, .036f, .07f), (.86f, .78f, .024f, .04f), (.60f, .84f, .020f, .035f)];
}
