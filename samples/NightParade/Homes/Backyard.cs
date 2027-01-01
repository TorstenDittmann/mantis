using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// What a house of Momiji shows to the gardens behind it. Toward the street everybody is tidy, and the work hangs out here: paper that dries on boards, lengths of blue cloth, pots that have cracked in the fire, radishes in rows.
/// A back door is a board door with a bar across it, so that one sees from the garden that it is shut.
/// </summary>
internal sealed partial class Townhouse
{
    private enum Behind_ { Nothing, Window, Door, Radish, Paper, Cloth, Pots, Sieves, Rounds, Rain, Straw }
    /// <summary>What stands in each bay, counted from the left for whoever stands behind the house. Houses that keep it bare are not here.</summary>
    private Behind_[] Work => seed switch
    {
        12 => [Behind_.Pots, Behind_.Door, Behind_.Window], 11 => [Behind_.Window, Behind_.Radish, Behind_.Door], 13 => [Behind_.Paper, Behind_.Paper, Behind_.Door, Behind_.Rain], 14 => [Behind_.Rain, Behind_.Door, Behind_.Sieves, Behind_.Window],
        22 => [Behind_.Cloth, Behind_.Cloth, Behind_.Door, Behind_.Window, Behind_.Rain], 24 => [Behind_.Radish, Behind_.Window, Behind_.Door], 23 => [Behind_.Door, Behind_.Rounds, Behind_.Window], 25 => [Behind_.Straw, Behind_.Rain, Behind_.Nothing, Behind_.Sieves], _ => []
    };
    private Behind_ At_(int i) { var all = Work; return Snowy || i >= all.Length ? Behind_.Nothing : all[i]; }

    /// <summary>One bay of the back. False when the wall is a plain one behind what stands there.</summary>
    private bool Backed(Maker m, Maker day, Maker night, Farmhouse.Bay b, int i, float wall)
    {
        int k = i * 31 + 1500; switch (At_(i))
        {
            case Behind_.Window: Few(m, day, night, b, i + 40); Plaster(m, b, First - .10f, wall); Shelter(m, b, k, First - .02f); return true;
            case Behind_.Door: Leaf(m, b, k); Plaster(m, b, 2.05f, wall); Shelter(m, b, k, 2.52f); return true;
            case Behind_.Radish: Radishes(m, b, k); break; case Behind_.Paper: Papers(m, b, k); break; case Behind_.Cloth: Lengths(m, b, k); break; case Behind_.Pots: Cracked(m, b, k); break;
            case Behind_.Sieves: Sieves(m, b, k); break; case Behind_.Rounds: Rounds(m, b, k); break; case Behind_.Rain: Barrel(m, b, k); break; case Behind_.Straw: Bales(m, b, k); break;
        }
        return false;
    }

    /// <summary>Four boards on two arms: a roof as wide as the bay, against the rain.</summary>
    private void Shelter(Maker m, Farmhouse.Bay b, int k, float y)
    {
        foreach (float q in (float[])[.16f, Ken - .16f]) { m.Log(Looks.Pillar, b.On(q, y, .05f), b.On(q, y - .16f, .78f), .045f, .035f, default, Trunk * .9f, .05f, 6); m.Log(Looks.Pillar, b.On(q, y - .52f, .06f), b.On(q, y - .14f, .60f), .035f, .030f, default, Trunk * .8f, .05f, 5); }
        for (int j = 0; j < 4; j++) { float q = j * Ken / 4 + .02f, w = Ken / 4 - .01f; m.Timber(Looks.Cedar, b.On(q + w / 2, y + .07f + .02f * Roll(k + j), .02f), b.On(q + w / 2, y - .15f + .03f * Roll(k + j + 5), .88f + .08f * Roll(k + j + 9)), w, .04f, b.Along, new Vector3(.92f, .82f, .76f) * (.55f + .55f * Roll(k + j + 13)), .005f); }
    }

    /// <summary>A door of boards between two posts. A bar lies across it in two hooks of wood, and before it a stone is worn hollow.</summary>
    private void Leaf(Maker m, Farmhouse.Bay b, int k)
    {
        const float from = .38f, to = 1.42f; Planks_(m, b, 0, from, 2.05f, k); Planks_(m, b, to, Ken, 2.05f, k + 7); foreach (float q in (float[])[from, to]) m.Timber(Looks.Smoked, b.On(q, .1f, .10f), b.On(q, 2.14f, .10f), .12f, .14f, b.Along, Trunk * 1.3f, .006f); m.Log(Looks.Pillar, b.On(from - .22f, 2.13f, .11f), b.On(to + .24f, 2.11f, .11f), .085f, .075f, new(0, .03f, 0), Trunk, .07f, 7);
        for (int j = 0; j < 4; j++) { float w = (to - from - .12f) / 4, q = from + .06f + (j + .5f) * w; m.Timber(Looks.Cedar, b.On(q, .22f, .06f), b.On(q, 2.06f, .06f), w - .008f, .035f, b.Along, new Vector3(1.15f, 1.0f, .88f) * (.62f + .35f * Roll(k + 20 + j)), .004f); } foreach (float y in (float[])[.55f, 1.75f]) m.Timber(Looks.Smoked, b.On(from + .08f, y, .09f), b.On(to - .08f, y + .01f, .09f), .09f, .04f, Vector3.UnitY, Brown * 1.6f, .004f);
        foreach (float q in (float[])[from + .01f, to - .01f]) m.Timber(Looks.Hinoki, b.On(q, 1.06f, .22f), b.On(q, 1.34f, .22f), .07f, .09f, b.Along, new(.62f, .52f, .42f), .004f); m.Log(Looks.Hinoki, b.On(from - .26f, 1.19f, .21f), b.On(to + .30f, 1.17f, .21f), .050f, .042f, default, new(1.05f, .90f, .72f), .05f, 7); if (!Coarse) m.Lash(Looks.Rope, b.On(to - .01f, 1.18f, .21f), b.Along, .055f, .010f, 4);
        m.Slab(Looks.Granite, b.On((from + to) / 2, .02f, .52f), new(1.15f, .26f, .52f), .03f, new(.85f, .87f, .92f), 6);
    }
    private void Planks_(Maker m, Farmhouse.Bay b, float from, float to, float high, int k) { int n = Math.Max(1, (int)Round((to - from) / .21f)); float w = (to - from) / n; for (int j = 0; j < n; j++) m.Timber(Boards, b.On(from + (j + .5f) * w, .20f, .065f), b.On(from + (j + .5f) * w, high - .05f * Roll(k + j), .070f), w - .010f, .045f, b.Along, Silver * (.62f + .55f * Roll(k + j + 405)), .005f); }

    private void Pole(Maker m, Farmhouse.Bay b, float y, float off) { foreach (float q in (float[])[.10f, Ken - .10f]) m.Log(Looks.Pillar, b.On(q, y - .06f, .06f), b.On(q, y - .03f, off + .10f), .035f, .030f, default, Trunk * .9f, .05f, 5); m.Bamboo(Looks.Bamboo, b.On(-.06f, y, off), b.On(Ken + .06f, y + .02f, off), .024f, null, 6); }

    /// <summary>Radishes for the winter, head down, two rows of them.</summary>
    private void Radishes(Maker m, Farmhouse.Bay b, int k)
    {
        for (int row = 0; row < 2; row++)
        {
            float y = 2.28f - row * .78f, off = .36f + .10f * row; Pole(m, b, y, off); int many = Coarse ? 7 : 13; for (int j = 0; j < many; j++)
            {
                int q = k + row * 40 + j; var top = b.On(.17f + (Ken - .34f) * j / (many - 1f), y - .05f, off + .035f * (j % 2 * 2 - 1)); float l = .38f + .14f * Roll(q), r = (.040f + .012f * Roll(q + 1)) * (Coarse ? 1.5f : 1); var tone = Vector3.Lerp(new(1.25f, 1.20f, 1.05f), new(1.05f, .92f, .68f), Roll(q + 2));
                m.Turned(Looks.Sheet, top - new Vector3(0, .12f + l, 0), [new(0, 0), new(r * .45f, l * .18f), new(r * .95f, l * .55f), new(r, l * .88f), new(0, l)], tone, Coarse ? 5 : 8); m.Turned(Looks.Green, top - new Vector3(0, .14f, 0), [new(.016f, 0), new(.034f, .07f), new(.016f, .15f), new(0, .19f)], new(.75f, .85f, .45f), 5);
            }
        }
    }

    /// <summary>Boards that lean at the wall with a sheet of new paper on each. It is the brightest thing in the gardens, and nobody else in Momiji has it.</summary>
    private void Papers(Maker m, Farmhouse.Bay b, int k)
    {
        for (int j = 0; j < 3; j++)
        {
            float q = .33f + j * .60f, tip = .03f * (Roll(k + j) - .5f), high = 1.86f + .10f * Roll(k + j + 3); Vector3 a = b.On(q, .06f, .62f), c = b.On(q + tip, high, .15f), up = Vector3.Normalize(c - a), face = Vector3.Normalize(Vector3.Cross(up, b.Along)); if (Vector3.Dot(face, b.Out) < 0) face = -face;
            m.Timber(Looks.Hinoki, a, c, .53f, .030f, b.Along, new Vector3(.78f, .66f, .52f) * (.85f + .25f * Roll(k + j + 6)), .003f); float curl = Roll(k + j + 9) > .6f ? .09f : .015f; m.Sheet(Looks.Sheet, (u, v) => a + up * (.22f + v * (high - .42f)) + b.Along * ((u - .5f) * .46f) + face * (.022f + curl * Pow(v, 9)), 2, Coarse ? 2 : 8, face, (u, v) => new(u * .46f, v * 1.5f), (_, v) => new(new Vector3(1.30f, 1.26f, 1.16f) * (.94f + .06f * v), 1));
        }
    }

    /// <summary>Lengths of cloth from the vat, over a pole. Each has hung there for another number of days, so each is another blue.</summary>
    private void Lengths(Maker m, Farmhouse.Bay b, int k)
    {
        const float y = 2.34f, off = .40f; Pole(m, b, y, off); for (int j = 0; j < 3; j++)
        {
            float w = .50f, q = .09f + j * .58f, drop = 1.50f + .42f * Roll(k + j); var tone = Vector3.Lerp(new(.62f), new(2.5f, 2.3f, 1.9f), (j + i_(k)) % 3 / 2f); m.Sheet(Looks.Indigo, (u, v) => b.On(q + u * w + .012f * Sin(v * 4 + j), y + .03f - v * drop, off + .030f + .034f * Sin(u * 11 + j * 2) * (.3f + v) + .05f * v * v), Coarse ? 4 : 12, Coarse ? 2 : 7, b.Out, (u, v) => new(u * w, v * drop), (u, v) => new(tone * (1.06f - .24f * v) * (1 + .10f * Sin(u * 11 + j * 2)), 1));
        }
        static int i_(int k) => k / 31 % 3;
    }

    /// <summary>Two shelves of pots that the fire has spoiled. They are good enough for the garden.</summary>
    private void Cracked(Maker m, Farmhouse.Bay b, int k)
    {
        for (int row = 0; row < 2; row++)
        {
            float y = .46f + row * .62f; m.Timber(Looks.Cedar, b.On(-.02f, y, .36f), b.On(Ken + .02f, y + .02f, .36f), .44f, .05f, b.Out, Silver * .9f, .005f); foreach (float q in (float[])[.14f, Ken - .16f]) m.Timber(Looks.Smoked, b.On(q, row == 0 ? 0 : .5f, .36f), b.On(q, y - .02f, .36f), .09f, .36f, b.Along, Trunk * 1.1f, .006f);
            int many = 5 - row; for (int j = 0; j < many; j++) { int q = k + row * 9 + j; float r = .125f + .055f * Roll(q), high = .24f + .17f * Roll(q + 20); var tone = Vector3.Lerp(new(1.15f, .74f, .50f), new(.72f, .80f, .72f), Roll(q + 40)); m.Turned(Looks.Jar, b.On(.24f + (Ken - .48f) * j / (many - 1f), y + .025f, .36f + .05f * (Roll(q + 50) - .5f)), [new(0, 0), new(r * .62f, 0), new(r, high * .52f), new(r * .86f, high * .86f), new(r * .58f, high * .93f), new(r * .70f, high), new(r * .50f, high * .98f), new(0, high * .6f)], tone, Coarse ? 7 : 14, Quaternion.CreateFromAxisAngle(b.Along, .07f * (Roll(q + 60) - .5f))); }
        }
    }

    /// <summary>Sieves and trays of split bamboo on pegs, each one another size.</summary>
    private void Sieves(Maker m, Farmhouse.Bay b, int k)
    {
        foreach (var (q, y, r) in ((float, float, float)[])[(.48f, 1.55f, .36f), (1.22f, 1.78f, .27f), (1.18f, 1.10f, .31f)])
        {
            var face = Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, b.Out)), PI / 2 + .07f); var at = b.On(q, y, .15f); m.Turned(Looks.Mat, at, [new(0, .018f), new(r * .9f, .012f), new(r * .96f, .03f)], new Vector3(1.15f, 1.0f, .72f) * (.85f + .2f * Roll(k + (int)(r * 99))), Coarse ? 10 : 20, face);
            m.Turned(Looks.Bamboo, at, [new(r * .92f, 0), new(r * 1.04f, .01f), new(r * 1.04f, .085f), new(r * .94f, .085f), new(r * .92f, 0)], new(.82f, .66f, .46f), Coarse ? 10 : 20, face);
        }
        Put(m, b.On(.42f, 0, .34f), .3f, q => Basket(q, .27f, .36f)); Put(m, b.On(1.42f, 0, .30f), 2, Broom, .12f);
    }

    /// <summary>Slices of boxwood for combs. They lie here for ten years before anybody saws into them.</summary>
    private void Rounds(Maker m, Farmhouse.Bay b, int k) { Put(m, b.On(Ken / 2, 0, .30f), PI, q => Firewood(q, 1.6f, 1.25f, .42f)); m.Timber(Looks.Cedar, b.On(-.04f, 1.42f, .34f), b.On(Ken + .04f, 1.36f, .34f), .66f, .045f, b.Out, Silver * (.8f + .2f * Roll(k)), .006f); foreach (float q in (float[])[.4f, 1.35f]) m.Stone(Looks.Field, b.On(q, 1.46f, .36f), new(.30f, .17f, .24f), q * 5, .8f, new(.9f, .94f, 1), 7); }

    /// <summary>The water of the roof comes down through a pipe of bamboo into a barrel.</summary>
    private void Barrel(Maker m, Farmhouse.Bay b, int k)
    {
        Put(m, b.On(.62f, 0, .50f), .4f, q => Tub(q, .36f, .78f, false, .9f)); float top = Min(Plate - .2f, 3.0f); m.Bamboo(Looks.Bamboo, b.On(.62f, 1.06f, .44f), b.On(.58f, top, .30f), .045f, new(.9f, .9f, .7f), 7); m.Log(Looks.Bamboo, b.On(.10f, top + .06f, .36f), b.On(Ken, top + .16f, .40f), .055f, .050f, default, new(.9f, .9f, .7f), .02f, 7); foreach (float y in (float[])[1.5f, top - .3f]) m.Timber(Looks.Smoked, b.On(.60f, y, .05f), b.On(.60f, y, .36f), .05f, .05f, Vector3.UnitY, Trunk, .004f);
        Put(m, b.On(1.34f, 0, .34f), 1.1f + Roll(k), q => Tub(q, .21f, .30f, true)); m.Bamboo(Looks.Bamboo, b.On(1.62f, .02f, .44f), b.On(1.50f, 2.3f, .12f), .022f, null, 6); m.Bamboo(Looks.Bamboo, b.On(1.70f, .02f, .40f), b.On(1.64f, 2.5f, .12f), .022f, null, 6);
    }

    /// <summary>Bales of straw that nobody has used up, and a ladder that lies over them.</summary>
    private void Bales(Maker m, Farmhouse.Bay b, int k) { Put(m, b.On(.62f, 0, .44f), .05f, Bale); Put(m, b.On(1.30f, 0, .46f), -.08f, Bale); Put(m, b.On(.92f, .44f, .43f), .03f, Bale); }
}
